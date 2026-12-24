using System.Collections.Concurrent;
using System.Text.Json;
using LinkedArtNet.Alignment.Authorities;
using LinkedArtNet.Alignment.Jobs;
using LinkedArtNet.Alignment.Output;
using LinkedArtNet.Alignment.Reconciliation;
using LinkedArtNet.Alignment.Store;
using Wire = LinkedArtNet.Alignment.Client;

namespace LinkedArtNet.Alignment.Api;

/// <summary>
/// The indexes of the output folders, held while the back end is up: read from the file beside the documents when first asked
/// for, read again when that file changes, and MADE (in the background, once) when a folder has none or was written since.
/// </summary>
public sealed class OutputIndexes(ApiOptions options, ILogger<OutputIndexes> log)
{
    private readonly ConcurrentDictionary<string, (DateTime Stamp, OutputIndex Index)> _loaded = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, Task> _making = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _reading = new();

    private static bool Named(string name) => name is not ("." or "..") && name.Length > 0 && name.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_');

    /// <summary>The project's folder of outputs, or null when the back end has not been told where output is kept.</summary>
    private string? Root(string dataset)
    {
        try { return JobFolders.Below(options.Folders.Output, "output", dataset); }
        catch (JobRefusalException) { return null; }
    }

    /// <summary>The folder of that name among the project's outputs, when there is one.</summary>
    public string? FolderOf(string dataset, string name) =>
        Named(name) && Root(dataset) is { } root && Path.Combine(root, name) is var folder && Directory.Exists(folder) ? folder : null;

    public bool Making(string folder) => _making.TryGetValue(folder, out var task) && !task.IsCompleted;

    /// <summary>The project's output folders, the latest written first.</summary>
    public IReadOnlyList<Wire.OutputFolder> Folders(string dataset)
    {
        if (Root(dataset) is not { } root || !Directory.Exists(root)) return [];
        var folders = new List<Wire.OutputFolder>();
        foreach (var folder in Directory.EnumerateDirectories(root))
        {
            var runs = Directory.EnumerateFiles(folder, "*.run").Select(File.GetLastWriteTimeUtc).ToList();
            var (exists, stale) = OutputIndex.StateOf(folder);
            folders.Add(new(Path.GetFileName(folder), runs.Count == 0 ? null : new DateTimeOffset(runs.Max(), TimeSpan.Zero), exists, stale, Making(folder)));
        }
        return [.. folders.OrderByDescending(f => f.Written ?? DateTimeOffset.MinValue).ThenBy(f => f.Name, StringComparer.Ordinal)];
    }

    /// <summary>The folder's index, or null while it is being made: the making is begun here when there is none, or the folder was written since.</summary>
    public OutputIndex? Get(string folder, string identifierBase)
    {
        if (Making(folder)) return null;
        var (exists, stale) = OutputIndex.StateOf(folder);
        if (!exists || stale)
        {
            _making[folder] = Task.Run(() =>
            {
                try { OutputIndex.Build(folder, identifierBase); }
                catch (Exception fault) { log.LogError(fault, "the index of an output folder could not be made"); }
            });
            return null;
        }
        var stamp = File.GetLastWriteTimeUtc(Path.Combine(folder, OutputIndex.FileName));
        if (_loaded.TryGetValue(folder, out var held) && held.Stamp == stamp) return held.Index;
        lock (_reading)
        {
            if (_loaded.TryGetValue(folder, out held) && held.Stamp == stamp) return held.Index;
            var index = OutputIndex.Load(folder);
            _loaded[folder] = (stamp, index);
            return index;
        }
    }
}

/// <summary>
/// WHAT WAS WRITTEN, TO LOOK THROUGH (the owner, 2026-12-21): a project's output folders, a folder's documents by kind and by
/// label, one document as it was written with what it is in and what points at it. What the workbench's Output page shows.
/// It reads the folders of the back end and nothing of the store but the project.
/// </summary>
public static class OutputEndpoints
{
    private const int FirstOfGroup = 12;
    /// <summary>What a document holds (its members, its parts) is given further than other groups: it is read as a list of contents.</summary>
    private const int FirstOfContents = 200;
    /// <summary>The links of one document that a pull reads: each is a file or a record read.</summary>
    private const int PulledAtMost = 60;

    private static Wire.OutputDocRef Ref(OutputIndex.Doc d) => new(d.Address, d.File, d.Type, d.Label);

    private static RouteHandlerBuilder Shown<T>(this RouteHandlerBuilder route, string name, string summary, string description) =>
        route.WithName(name).WithTags("Output").WithSummary(summary).WithDescription(description)
            .Produces<T>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status404NotFound);

    private static IResult NoFolder(string folder) => ProjectEndpoints.Refuse(StatusCodes.Status404NotFound, "No such output", $"The project has no output folder \"{folder}\".");
    private static IResult BeingMade() => ProjectEndpoints.Refuse(StatusCodes.Status409Conflict, "The index is being made", "The folder's documents are being read for the links between them; ask again shortly.");

    /// <summary>The profile as a page shows it, with whether the export it is written from is where the back end reads exports.</summary>
    private static Wire.OutputProfileView ViewOf(Project project, string? system, ApiOptions options)
    {
        var manifest = ProjectManifest.FromJson(project.ManifestJson);
        var saved = manifest.Output;
        var systems = saved.Keys.OrderBy(k => k, StringComparer.OrdinalIgnoreCase).ToList();
        var kinds = OutputKinds.All.Select(k => new Wire.OutputProfileKind(k.Key, k.Value, OutputProfiles.Offered.Contains(k.Key), [.. OutputProfiles.ConceptsFor(k.Key).Select(c => new Wire.OutputConcept(c.Id, c.Label))])).ToList();
        // an archive's descriptions have no table of fields: where no system is named, one that is written by its fields comes first
        var archives = systems.Where(k => saved[k].IsArchive).ToList();
        var byFields = systems.Except(archives).ToList();
        var which = system ?? (saved.Count == 1 ? saved.Keys.Single() : byFields.Count == 1 ? byFields[0] : byFields.FirstOrDefault(k => string.Equals(k, "library", StringComparison.OrdinalIgnoreCase)) ?? byFields.FirstOrDefault() ?? systems.FirstOrDefault());
        if (which is null || saved.FirstOrDefault(kv => string.Equals(kv.Key, which, StringComparison.OrdinalIgnoreCase)).Value is not { } profile)
            return new(false, system, systems, null, "none", 0, 0, [], kinds, null, false, archives);
        string state;
        if (string.IsNullOrWhiteSpace(profile.ExportName)) state = "no-name";
        else if (string.IsNullOrWhiteSpace(options.Folders.Exports)) state = "no-folder";
        else
        {
            try { state = File.Exists(JobFolders.Below(options.Folders.Exports, "exports", profile.ExportName)) ? "ready" : "missing"; }
            catch (JobRefusalException) { state = "missing"; }
        }
        // a MARC tag is three digits: its plain name is MARC's; a row of names gathered by the alignment says what it is in its reason
        static string? NameOf(OutputRow r) => r.Field.Length == 3 && r.Field.All(char.IsAsciiDigit) ? Import.MarcKnowledge.NameOf(r.Field, r.Code) : null;
        return new(true, profile.System, systems, profile.ExportName, state, profile.Records, profile.Undecided.Count(),
            [.. profile.Rows.Select((r, i) => new Wire.OutputProfileRow(i, r.Field, r.Code, NameOf(r), r.Records, r.Values, r.Sample, r.As, r.Kind is null ? null : new Wire.OutputConcept(r.Kind.Id, r.Kind.Label), r.Label,
                r.On, r.Administrative, r.Reason, OutputProfiles.Changeable(r), r.Matches, r.Then))],
            kinds, profile.Credit.Length == 0 ? null : profile.Credit, profile.IsArchive, archives,
            manifest.RulesOf(profile.System) is { } confirmed ? confirmed.RecordIs ?? Import.SourceReadings.Text : null,
            // the other sources a writing of this one writes too: as the job "write-output" takes them (none beside an archive's own writing)
            profile.IsArchive ? [] : [.. saved.Where(kv => !kv.Value.IsArchive && !string.Equals(kv.Key, profile.System, StringComparison.OrdinalIgnoreCase) && manifest.RulesOf(kv.Key) is not null)
                .OrderBy(kv => kv.Key, StringComparer.Ordinal)
                .Select(kv => new Wire.OutputOtherSource(kv.Key, manifest.RulesOf(kv.Key)!.RecordIs ?? Import.SourceReadings.Text, kv.Value.Rows.Count, kv.Value.Undecided.Count()))]);
    }

    /// <summary>The project's archive sources as the writer reads them: each source that is an archive's descriptions with its descriptions and the make of its export; and those that could not be read.</summary>
    private static async Task<(List<(string System, Dictionary<string, ArchiveDescription> Records, List<string> Order, ArchiveOutput.ArchiveMake Make)> Read, List<string> Unread)> ArchivesAsync(ProjectManifest rules, ApiOptions options, CancellationToken ct)
    {
        var read = new List<(string, Dictionary<string, ArchiveDescription>, List<string>, ArchiveOutput.ArchiveMake)>();
        var unread = new List<string>();
        foreach (var (system, profile) in rules.Output.Where(kv => kv.Value.IsArchive).OrderBy(kv => kv.Key, StringComparer.Ordinal))
        {
            try
            {
                if (string.IsNullOrWhiteSpace(profile.ExportName)) { unread.Add(system); continue; }
                var file = JobFolders.Below(options.Folders.Exports, "exports", profile.ExportName);
                if (!File.Exists(file)) { unread.Add(system); continue; }
                var (descriptions, make) = await ArchiveOutput.ReadAsync(file, ct);
                var (records, order) = ArchiveOutput.Once(descriptions);
                read.Add((system, records, order, make));
            }
            catch (Exception e) when (e is JobRefusalException or IOException or System.Xml.XmlException) { unread.Add(system); }
        }
        return (read, unread);
    }

    private static string? Wording(LeaveOut rule) => rule.Blank ? "blank" : rule.IsNot is not null ? "is-not" : rule.Is is not null ? "is" : rule.StartsWith is not null ? "starts" : null;

    /// <summary>A rule as a page gives it, made the project's; null with the reason where it cannot stand.</summary>
    private static (LeaveOut? Rule, string? Refused) RuleOf(Wire.ArchiveLeaveOutRule? given)
    {
        if (given is null || string.IsNullOrWhiteSpace(given.Field)) return (null, "Give the rule's \"field\".");
        var field = given.Field.Trim();
        var reason = (given.Reason ?? "").Trim();
        if (reason.Length == 0) return (null, "Give the rule's \"reason\": the report of a writing counts the descriptions left out under it.");
        var value = given.Value?.Trim();
        if (given.Test is not "blank" && string.IsNullOrEmpty(value)) return (null, "Give the \"value\" the field is compared with.");
        return given.Test switch
        {
            "is" => (new LeaveOut(field, Is: value, Reason: reason), null),
            "starts" => (new LeaveOut(field, StartsWith: value, Reason: reason), null),
            "is-not" => (new LeaveOut(field, IsNot: value, Reason: reason), null),
            "blank" => (new LeaveOut(field, Blank: true, Reason: reason), null),
            _ => (null, "The rule's \"test\" is one of \"is\", \"starts\", \"blank\" and \"is-not\"."),
        };
    }

    /// <summary>The rule in words without its reason, the field under the heading a person knows where it has one.</summary>
    private static string InWords(LeaveOut rule, string? heading)
    {
        var words = rule.Words();
        return heading is null ? words : $"{heading} ({rule.Field}){words[rule.Field.Length..]}";
    }

    private static async Task<Wire.ArchiveLeaveOutView> LeaveOutViewAsync(Project project, ApiOptions options, CancellationToken ct)
    {
        var rules = ProjectManifest.FromJson(project.ManifestJson);
        var (archives, unread) = await ArchivesAsync(rules, options, ct);
        var saved = rules.ArchiveLeaveOut;
        var itself = new int[saved.Count];
        var beneath = new int[saved.Count];
        foreach (var a in archives)
            foreach (var left in ArchiveOutput.LeftOutOf(a.Records, a.Order, a.Make, saved))
                if (left.Under is null) itself[left.Rule]++; else beneath[left.Rule]++;
        string? Heading(string field) => archives.Select(a => ArchiveOutput.HeadingOf(a.Make, field)).FirstOrDefault(h => h is not null);
        var fields = archives.SelectMany(a => a.Order.SelectMany(r => a.Records[r].Fields.Where(f => !string.IsNullOrWhiteSpace(f.Value)).Select(f => f.Key).Distinct(StringComparer.OrdinalIgnoreCase)))
            .GroupBy(f => f, StringComparer.OrdinalIgnoreCase)
            .Select(g => new Wire.ArchiveLeaveOutField(g.First(), Heading(g.Key), g.Count()))
            .OrderByDescending(f => f.Descriptions).ThenBy(f => f.Field, StringComparer.OrdinalIgnoreCase).ToList();
        var any = archives.Count > 0;
        return new([.. archives.Select(a => a.System)], unread, archives.Sum(a => a.Order.Count), any ? itself.Sum() + beneath.Sum() : null,
            [.. saved.Select((r, i) => new Wire.ArchiveLeaveOutRuleNow(i,
                r.AndField is null && !r.Loosely && Wording(r) is { } test ? new Wire.ArchiveLeaveOutRule(r.Field, test, r.Is ?? r.StartsWith ?? r.IsNot, r.Reason) : null,
                r.Field, r.Words(), Heading(r.Field), r.Reason, any ? itself[i] : null, any ? beneath[i] : null))],
            fields);
    }

    public static void Map(RouteGroupBuilder v1)
    {
        v1.MapGet("/projects/{project}/output-leave-out", async (string project, HttpContext http, Access access, IAlignmentStore store, ApiOptions options, CancellationToken ct) =>
        {
            var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Reviewer, ct);
            return refused ?? Results.Ok(await LeaveOutViewAsync(p!, options, ct));
        })
        .Shown<Wire.ArchiveLeaveOutView>("GetArchiveLeaveOut", "The descriptions of an archive that are not written", "The project's rules for descriptions of an archive that are left out of its Linked Art (a file that is closed, a draft), in their order, each in words with its reason and with how many descriptions it leaves out NOW: those it holds for, and those that go with them because they sit beneath one. The counts are made by the code that writes the output, over the export of each of the project's sources that is an archive's descriptions, read again. One list serves every archive source of the project. \"fields\" are the fields those descriptions have, for choosing a rule's field. A project whose archive's export the back end cannot read has its rules listed without counts.");

        v1.MapPost("/projects/{project}/output-leave-out/try", async (string project, Wire.ArchiveLeaveOutRule rule, HttpContext http, Access access, IAlignmentStore store, ApiOptions options, CancellationToken ct) =>
        {
            var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Reviewer, ct);
            if (refused is not null) return refused;
            var (proposed, why) = RuleOf(rule);
            if (proposed is null) return ProjectEndpoints.Refuse(StatusCodes.Status400BadRequest, "Not a rule", why!);
            var rules = ProjectManifest.FromJson(p!.ManifestJson);
            var (archives, _) = await ArchivesAsync(rules, options, ct);
            if (archives.Count == 0) return ProjectEndpoints.Refuse(StatusCodes.Status400BadRequest, "No archive to read", "The project has no source that is an archive's descriptions whose export the back end can read: there is nothing to try the rule on.");
            const int listed = 200;
            var rows = new List<Wire.ArchiveLeaveOutRow>();
            int itself = 0, beneath = 0, already = 0;
            var top = false;
            foreach (var a in archives)
            {
                var inForce = ArchiveOutput.LeftOutOf(a.Records, a.Order, a.Make, rules.ArchiveLeaveOut).Select(l => l.Reference).ToHashSet(StringComparer.OrdinalIgnoreCase);
                foreach (var left in ArchiveOutput.LeftOutOf(a.Records, a.Order, a.Make, [proposed]))
                {
                    var d = a.Records[left.Reference];
                    if (left.Under is null) { itself++; if (!ArchiveOutput.Above(left.Reference, a.Records, a.Make).Any(a.Records.ContainsKey)) top = true; } else beneath++;
                    if (inForce.Contains(left.Reference)) already++;
                    if (rows.Count < listed)
                        rows.Add(new(a.System, d.Reference, ArchiveOutput.ValuesOf(d, a.Make.Level).FirstOrDefault(), ArchiveOutput.ValuesOf(d, a.Make.Title).FirstOrDefault(),
                            left.Under is null ? ArchiveOutput.ValuesOf(d, proposed.Field).FirstOrDefault(v => proposed.Is is { } exactly ? v == exactly : proposed.StartsWith is { } start ? v.StartsWith(start, StringComparison.Ordinal) : proposed.IsNot is not null) : null,
                            left.Under));
                }
            }
            var all = archives.Sum(a => a.Order.Count);
            var heading = archives.Select(a => ArchiveOutput.HeadingOf(a.Make, proposed.Field)).FirstOrDefault(h => h is not null);
            return Results.Ok(new Wire.ArchiveLeaveOutTrial(rule with { Field = proposed.Field, Value = proposed.Is ?? proposed.StartsWith ?? proposed.IsNot, Reason = proposed.Reason }, InWords(proposed, heading),
                [.. archives.Select(a => a.System)], all, itself, beneath, already, top, (itself + beneath) * 2 > all, rows, itself + beneath - rows.Count));
        })
        .Shown<Wire.ArchiveLeaveOutTrial>("TryArchiveLeaveOut", "What a rule would leave out", "A dry run: NOTHING IS SAVED. The rule given is tried, as the project's only rule, over the descriptions of every source of the project that is an archive's, by the code that writes the output: how many descriptions it holds for, how many more go because they sit beneath one of those, how many of all those the rules in force leave out already, and the descriptions themselves (the first 200: reference, level, title, the value the rule held for, and for one that goes with another, which). \"top\" says the rule holds for a description with no level above it, and \"moreThanHalf\" that over half of the descriptions would go: neither is refused.");

        v1.MapPut("/projects/{project}/output-leave-out", async (string project, Wire.ArchiveLeaveOutChange change, HttpContext http, Access access, IAlignmentStore store, ApiOptions options, CancellationToken ct) =>
        {
            var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Operator, ct);
            if (refused is not null) return refused;
            var rules = ProjectManifest.FromJson(p!.ManifestJson);
            var now = rules.ArchiveLeaveOut.ToList();
            if ((change.Add is null) == (change.Remove is null)) return ProjectEndpoints.Refuse(StatusCodes.Status400BadRequest, "One change", "Give \"add\" (a rule) or \"remove\" (a rule's place, with \"removing\", its words as read): one of the two.");
            if (change.Add is not null)
            {
                var (added, why) = RuleOf(change.Add);
                if (added is null) return ProjectEndpoints.Refuse(StatusCodes.Status400BadRequest, "Not a rule", why!);
                if (now.Any(r => (r with { Reason = "" }) == (added with { Reason = "" }))) return ProjectEndpoints.Refuse(StatusCodes.Status400BadRequest, "Already a rule", "The project has this rule already.");
                now.Add(added);
            }
            else
            {
                var at = change.Remove!.Value;
                if (at < 0 || at >= now.Count || now[at].Words() != change.Removing)
                    return ProjectEndpoints.Refuse(StatusCodes.Status409Conflict, "The rules have changed", "The rule at that place is not the one read: read the rules again.");
                now.RemoveAt(at);
            }
            var saved = p with { ManifestJson = (rules with { ArchiveLeaveOut = now }).ToJson(), UpdatedAt = DateTimeOffset.UtcNow };
            await store.UpsertProjectAsync(saved, ct);
            return Results.Ok(await LeaveOutViewAsync(saved, options, ct));
        })
        .Shown<Wire.ArchiveLeaveOutView>("ChangeArchiveLeaveOut", "Add or remove a rule for descriptions that are not written", "For an operator. Adds ONE rule at the end of the project's rules, or removes one by its place (with its words as read, so that a rule is not removed in place of another when the rules have changed since: 409). The other rules are left exactly as they are, those set by a command among them. A rule needs a reason. Nothing is written or removed from any output by this: the next writing of the output reads the rules as they then stand, and says in its report how many descriptions each reason left out. Removing a rule is the way to take it back. Matching is not affected. Answers the rules as they now stand, with their counts.")
        .ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status409Conflict);

        v1.MapGet("/projects/{project}/output-profile", async (string project, string? system, HttpContext http, Access access, IAlignmentStore store, ApiOptions options, CancellationToken ct) =>
        {
            var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Reviewer, ct);
            return refused ?? Results.Ok(ViewOf(p!, string.IsNullOrWhiteSpace(system) ? null : system.Trim(), options));
        })
        .Shown<Wire.OutputProfileView>("GetOutputProfile", "The project's output profile", "What each field of the project's export becomes in its Linked Art: a row for each field (for a MARC export, each subfield or group of subfields), with how many records have it, what it becomes (\"as\"), and a sample value where nobody has decided. A build drafts it, filling in what MARC itself settles; the rest is undecided, and an undecided row's values are written nowhere and counted at every writing. \"kinds\" is what a row can become. \"exportState\" says whether the output can be written from here: the export the build left, by its name below the back end's folder of exports, is there (\"ready\") or is not. With \"system\" for one of several profiles; the only one, or the library's, when left out. A system that is an archive's descriptions (\"archive\" true; \"archives\" names every such system of the project) is written by its levels and has no table of fields: it has no rows and nothing to decide, its descriptions are not written to the output yet, and it is passed over when no system is named and the project has another. \"saved\" is false where the project has no profile yet.");

        v1.MapPut("/projects/{project}/output-profile", async (string project, Wire.OutputProfileChange change, HttpContext http, Access access, IAlignmentStore store, ApiOptions options, CancellationToken ct) =>
        {
            var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Operator, ct);
            if (refused is not null) return refused;
            if (change.Rows is not { Count: > 0 }) return ProjectEndpoints.Refuse(StatusCodes.Status400BadRequest, "Nothing to decide", "Give \"rows\": the rows decided, each with its index, field and code as the profile was read.");
            var rules = ProjectManifest.FromJson(p!.ManifestJson);
            var byFields = rules.Output.Where(kv => !kv.Value.IsArchive).Select(kv => kv.Key).ToList();
            var which = string.IsNullOrWhiteSpace(change.System) ? (rules.Output.Count == 1 ? rules.Output.Keys.Single() : byFields.Count == 1 ? byFields[0] : byFields.FirstOrDefault(k => string.Equals(k, "library", StringComparison.OrdinalIgnoreCase))) : change.System.Trim();
            if (which is null || rules.Output.FirstOrDefault(kv => string.Equals(kv.Key, which, StringComparison.OrdinalIgnoreCase)) is not { Value: { } profile } found)
                return ProjectEndpoints.Refuse(StatusCodes.Status404NotFound, "No such profile", rules.Output.Count == 0 ? "The project has no output profile: a build drafts one." : $"The project has profiles for {string.Join(", ", rules.Output.Keys)}: say which system.");
            OutputProfile decided;
            try { decided = OutputProfiles.Decide(profile, [.. change.Rows.Select(r => new RowDecision(r.Index, r.Field, r.Code, r.As, r.Kind, r.Label, r.On, r.Administrative, r.Reason))]); }
            catch (JobRefusalException said) { return ProjectEndpoints.Refuse(StatusCodes.Status400BadRequest, "Not decided", said.Message); }
            var profiles = new Dictionary<string, OutputProfile>(rules.Output, StringComparer.OrdinalIgnoreCase) { [found.Key] = decided };
            var saved = p with { ManifestJson = (rules with { Output = profiles }).ToJson(), UpdatedAt = DateTimeOffset.UtcNow };
            await store.UpsertProjectAsync(saved, ct);
            return Results.Ok(ViewOf(saved, found.Key, options));
        })
        .Shown<Wire.OutputProfileView>("DecideOutputProfileRows", "Decide rows of the output profile", "For an operator. Each row given is decided: what it becomes (\"as\": one of the kinds the profile offers here; null makes it undecided again), with the kind of note, number or name where it needs one (a statement must have one), a display name for a statement, whether it is said of the work or of the copy, and a reason, which a row left out (\"nothing\") must have. Rows not given are untouched. A row is named by its index with its field and code as the profile was read; a profile that has changed since is refused, and so is a row written by a rule only the profile's file says. Nothing already written changes: the next writing of the output reads the profile as it then stands. Answers the profile.")
        .ProducesProblem(StatusCodes.Status403Forbidden);

        v1.MapGet("/projects/{project}/output", async (string project, HttpContext http, Access access, IAlignmentStore store, OutputIndexes indexes, CancellationToken ct) =>
        {
            var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Reviewer, ct);
            return refused ?? Results.Ok(indexes.Folders(p!.Dataset));
        })
        .Shown<List<Wire.OutputFolder>>("GetOutputFolders", "The project's written outputs", "Each folder a run wrote the project's Linked Art into, the latest first: when it was last written, and whether the index of the links between its documents is made, is older than the documents (\"stale\"), or is being made now.");

        v1.MapGet("/projects/{project}/entity/written", async (string project, string? id, HttpContext http, Access access, IAlignmentStore store, OutputIndexes indexes, CancellationToken ct) =>
        {
            var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Reviewer, ct);
            if (refused is not null) return refused;
            if (string.IsNullOrWhiteSpace(id)) return ProjectEndpoints.Refuse(StatusCodes.Status400BadRequest, "No entity named", "Give \"id\": the entity's identifier.");
            // the newest writing whose index stands: asking never sets an index to be made
            var none = new Wire.EntityWritten(null, null, null, 0);
            if (indexes.Folders(p!.Dataset).FirstOrDefault(f => f is { Written: not null, Indexed: true, Stale: false, Making: false }) is not { } newest
                || indexes.FolderOf(p.Dataset, newest.Name) is not { } path || indexes.Get(path, p.IdentifierBase) is not { } index) return Results.Ok(none);
            if (index.Find(id.Trim()) is not { } doc) return Results.Ok(none with { Folder = newest.Name, Written = newest.Written });
            return Results.Ok(new Wire.EntityWritten(newest.Name, newest.Written, doc.File, index.Inbound(doc).Sum(g => g.Count)));
        })
        .Shown<Wire.EntityWritten>("GetEntityWritten", "An entity's document in the newest written output", "Where the entity named by \"id\" stands in the newest folder of the project's output whose index is made: the folder and when it was written, the document's path below it (null when that writing has no document of the entity), and how many documents point at it. Every field is null when no output is written or none is indexed; asking never sets an index to be made. The writing may be older than the entity's last change: compare \"written\" with the entity's history.");

        v1.MapGet("/projects/{project}/output/{folder}", async (string project, string folder, string? q, string? type, HttpContext http, Access access, IAlignmentStore store, OutputIndexes indexes, CancellationToken ct) =>
        {
            var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Reviewer, ct);
            if (refused is not null) return refused;
            if (indexes.FolderOf(p!.Dataset, folder) is not { } path) return NoFolder(folder);
            if (indexes.Get(path, p.IdentifierBase) is not { } index) return Results.Ok(new Wire.OutputOverview(folder, "making", p.IdentifierBase, null, 0, 0, 0, [], [], []));
            return Results.Ok(new Wire.OutputOverview(folder, "ready", index.IdentifierBase, index.Made, index.Documents.Count, index.Links, index.MissingLinks,
                [.. index.ByType().Select(k => new Wire.OutputKind(k.Type, k.Count))], [.. index.Tops(40).Select(Ref)],
                string.IsNullOrWhiteSpace(q) ? [] : [.. index.Search(q, string.IsNullOrWhiteSpace(type) ? null : type, 60).Select(Ref)]));
        })
        .Shown<Wire.OutputOverview>("GetOutput", "One written output: what it holds, and a search of it", "How many documents the folder holds of each kind, how many links there are between them and how many point at an address of the project's that has no document; the sets that are in nothing themselves, as places to begin; and, with \"q\", the documents whose label holds those words (of one kind with \"type\"), 60 at most. \"state\" is \"making\" while the folder's index is being made (begun by this request when there was none, or the folder was written since): everything else is then empty; ask again shortly.");

        v1.MapGet("/projects/{project}/output/{folder}/document", async (string project, string folder, string? id, HttpContext http, Access access, IAlignmentStore store, OutputIndexes indexes, CancellationToken ct) =>
        {
            var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Reviewer, ct);
            if (refused is not null) return refused;
            if (string.IsNullOrWhiteSpace(id)) return ProjectEndpoints.Refuse(StatusCodes.Status400BadRequest, "No document named", "Give \"id\": the document's address, or its path below the folder.");
            if (indexes.FolderOf(p!.Dataset, folder) is not { } path) return NoFolder(folder);
            if (indexes.Get(path, p.IdentifierBase) is not { } index) return BeingMade();
            if (index.Find(id.Trim()) is not { } doc) return ProjectEndpoints.Refuse(StatusCodes.Status404NotFound, "No such document", $"The folder has no document \"{id}\".");
            JsonElement json;
            try
            {
                using var read = JsonDocument.Parse(await File.ReadAllBytesAsync(JobFolders.Below(path, "documents", doc.File), ct));
                json = read.RootElement.Clone();
            }
            catch (Exception gone) when (gone is IOException or JsonException or JobRefusalException)
            { return ProjectEndpoints.Refuse(StatusCodes.Status404NotFound, "No such document", $"The document \"{id}\" is in the index and cannot be read: the folder was written since."); }
            var inbound = index.Inbound(doc).Select(g => new Wire.OutputInbound(g.By, g.Type, g.Count, [.. index.Inbound(doc, g.By, g.Type, 0, g.By is "member_of" or "part_of" ? FirstOfContents : FirstOfGroup).Select(Ref)])).ToList();
            return Results.Ok(new Wire.OutputDocument(folder, index.IdentifierBase, Ref(doc), json, [.. index.Trail(doc).Select(Ref)], inbound, index.MissingOf(doc)));
        })
        .Shown<Wire.OutputDocument>("GetOutputDocument", "One document of an output, with what points at it", "The document named by \"id\" (its address, or its path below the folder) exactly as it was written (\"json\"); what it is in and what that is in, nearest first (\"trail\", by member_of or part_of); the documents that point at it, in groups by the property and the kind of the pointing document, each with its first twelve in order, or its first 200 where they are what the document holds (by member_of or part_of) (\"inbound\"); and the addresses of the project's it points to that have no document (\"missing\"). 409 while the folder's index is being made.")
        .ProducesProblem(StatusCodes.Status409Conflict);

        v1.MapGet("/projects/{project}/output/{folder}/pulled", async (string project, string folder, string? id, HttpContext http, Access access, IAlignmentStore store, OutputIndexes indexes, CancellationToken ct) =>
        {
            var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Reviewer, ct);
            if (refused is not null) return refused;
            if (string.IsNullOrWhiteSpace(id)) return ProjectEndpoints.Refuse(StatusCodes.Status400BadRequest, "No document named", "Give \"id\": the document's address, or its path below the folder.");
            if (indexes.FolderOf(p!.Dataset, folder) is not { } path) return NoFolder(folder);
            if (indexes.Get(path, p.IdentifierBase) is not { } index) return BeingMade();
            if (index.Find(id.Trim()) is not { } doc) return ProjectEndpoints.Refuse(StatusCodes.Status404NotFound, "No such document", $"The folder has no document \"{id}\".");
            async Task<JsonElement?> ReadAsync(OutputIndex.Doc d)
            {
                try { using var read = JsonDocument.Parse(await File.ReadAllBytesAsync(JobFolders.Below(path, "documents", d.File), ct)); return read.RootElement.Clone(); }
                catch (Exception gone) when (gone is IOException or JsonException or JobRefusalException) { return null; }
            }
            if (await ReadAsync(doc) is not { } json) return ProjectEndpoints.Refuse(StatusCodes.Status404NotFound, "No such document", $"The document \"{id}\" is in the index and cannot be read: the folder was written since.");
            var all = OutputPull.Links(json, doc.Address);
            var links = new List<Wire.OutputPulledLink>();
            foreach (var link in all.Take(PulledAtMost))
            {
                if (index.IsOwn(link.Address))
                {
                    var there = index.Find(link.Address);
                    var said = there is not null && await ReadAsync(there) is { } other ? OutputPull.Says(other) : null;
                    links.Add(new(link.By, link.Address, there?.Label ?? link.Label, there?.Type ?? link.Type, true, null, said is not null, said?.Lines ?? [], said?.Latitude, said?.Longitude));
                }
                else
                {
                    var record = await store.GetAuthorityAsync(link.Address, ct);
                    var lines = new List<string>();
                    if (record is not null)
                    {
                        if (RecordSummary.Says(record) is { } says && says != record.Label) lines.Add(says);
                        if (RecordSummary.Told(record) is { } told) lines.Add(told);
                        if (record.Lifespan is { IsEmpty: false, Text: { Length: > 0 } dates }) lines.Add(dates);
                    }
                    links.Add(new(link.By, link.Address, record?.Label ?? link.Label, record?.Type ?? link.Type, false, record?.Source, record is not null, lines, null, null));
                }
            }
            return Results.Ok(new Wire.OutputPulled(Ref(doc), links, Math.Max(0, all.Count - PulledAtMost),
                "A document of this output is said from what it holds. A record of an authority file (the Getty vocabularies, the Library of Congress, Wikidata) is said from the copy the workbench holds, in that source's words."));
        })
        .Shown<Wire.OutputPulled>("GetOutputPulled", "What a document of an output links to, one step out", "Every address the document named by \"id\" points at (sixty at most; \"more\" says how many were left), each under the property that first reaches it (\"by\"), with what is known of it here in a few lines: a document of this output from what it holds (its other names, its dates, what it is part of, what it is the same as, the first thing said of it, and a place's latitude and longitude), a record of an authority file from the copy the store holds. Nothing is asked of an outside service. For reading a document with the people, places and concepts around it, and for seeing a mistake: a link that brings the wrong thing.")
        .ProducesProblem(StatusCodes.Status409Conflict);

        v1.MapGet("/projects/{project}/output/{folder}/pointing", async (string project, string folder, string? id, string? by, string? type, int? offset, int? limit, HttpContext http, Access access, IAlignmentStore store, OutputIndexes indexes, CancellationToken ct) =>
        {
            var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Reviewer, ct);
            if (refused is not null) return refused;
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(by) || string.IsNullOrWhiteSpace(type)) return ProjectEndpoints.Refuse(StatusCodes.Status400BadRequest, "Not enough said", "Give \"id\" (the document pointed at), \"by\" (the property) and \"type\" (the kind of the pointing documents), as a group of the document's \"inbound\" names them.");
            if (indexes.FolderOf(p!.Dataset, folder) is not { } path) return NoFolder(folder);
            if (indexes.Get(path, p.IdentifierBase) is not { } index) return BeingMade();
            if (index.Find(id.Trim()) is not { } doc) return ProjectEndpoints.Refuse(StatusCodes.Status404NotFound, "No such document", $"The folder has no document \"{id}\".");
            var from = Math.Max(0, offset ?? 0);
            var count = index.Inbound(doc).FirstOrDefault(g => g.By == by && g.Type == type)?.Count ?? 0;
            return Results.Ok(new Wire.OutputPointing(Ref(doc), by, type, count, from, [.. index.Inbound(doc, by, type, from, Math.Clamp(limit ?? 100, 1, 500)).Select(Ref)]));
        })
        .Shown<Wire.OutputPointing>("GetOutputPointing", "The documents that point at one, a page of one group", "The documents of kind \"type\" that point at the document \"id\" by the property \"by\", in order (by a sort value where they have one, else by label), from \"offset\"; \"limit\" is 100 unless said, 500 at most. 409 while the folder's index is being made.")
        .ProducesProblem(StatusCodes.Status409Conflict);
    }
}
