using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using LinkedArtNet.Alignment.Jobs;
using LinkedArtNet.Alignment.Reconciliation;
using LinkedArtNet.Alignment.Store;

namespace LinkedArtNet.Alignment.Output;

/// <summary>
/// The output's three runs, each written once and called from the terminal (tools/Align) and from a job (the back end): the
/// records of an export written as documents, the project's entities written as documents, and a folder so filled kept as a
/// version. Each returns what it did and the lines that say it; each leaves its record in the folder (a "*.run" file).
/// What is wrong with what was asked is a <see cref="JobRefusalException"/>.
/// </summary>
public static class OutputRuns
{
    public sealed record Records(string Use, string System, RecordOutput.Report Report, IReadOnlyList<string> Summary);
    public sealed record Entities(string Which, int? Named, EntityOutput.Report Report, int RelationsKept, IReadOnlyList<string> Summary);
    public sealed record Kept(string File, OutputVersion Version, IReadOnlyList<string> Summary);
    public sealed record Archive(ArchiveOutput.Report Report, IReadOnlyList<string> Summary);

    /// <summary>
    /// An archive's descriptions as sets and objects, into the folder. A description's address that searches the catalogue for one
    /// of the project's other records (<paramref name="otherSystem"/>, whose documents are at <paramref name="workPath"/> below the
    /// project's address) becomes a link between the two documents, but only to a record that was WRITTEN: a profile leaves some
    /// out whole, and a link to one of those would lead nowhere, so the folder of the written works is looked in
    /// (<paramref name="writtenFolder"/>, or where this folder already holds them). Write the records first. The export is EAD, or
    /// the first archive system's; <paramref name="archiveSystem"/> is the source system the descriptions are of, by the
    /// project's name for it (the first archive system's own name when none is given).
    /// </summary>
    public static async Task<Archive> WriteArchiveAsync(IAlignmentStore store, Project project, string exportFile, string folder, string? otherSystem, string? workPath,
        string? writtenFolder = null, int? limit = null, string? under = null, IProgress<string>? progress = null, CancellationToken ct = default, string? archiveSystem = null)
    {
        var lines = new List<string>();
        Dictionary<string, (string, string?)>? others = null;
        if (otherSystem is not null && workPath is not null)
            others = await RecordsOfAsync(store, project, folder, otherSystem, workPath, writtenFolder, lines, "archive", "a description may point at", "an address for one stays a web page", ct);
        else lines.Add("archive: the project has no saved output profile for other records: every address is written as a web page");
        foreach (var line in lines) progress?.Report(line);
        // what the project has decided is not written (a draft, one not open): its saved rules
        var leaveOut = project.ManifestJson is null ? [] : ProjectManifest.FromJson(project.ManifestJson).ArchiveLeaveOut;
        var report = await new ArchiveOutput(store) { OtherRecords = others, LeaveOut = leaveOut, SourceSystem = archiveSystem ?? Import.DScribeArchiveCollector.DescriptionSystem }.WriteAsync(project.Dataset, project.IdentifierBase, exportFile, folder, limit, under, progress, ct);
        lines.AddRange(report.Summary());
        return new Archive(report, lines);
    }

    /// <summary>
    /// The records of one source system of the project's that another record may point at, by their number in capitals: each
    /// with the address of its document (below <paramref name="workPath"/>) and its title. Only those that were WRITTEN,
    /// where the folder of them is there to look in (<paramref name="writtenFolder"/>, or where <paramref name="folder"/>
    /// holds them): a profile leaves some out whole, and a link to one of those would lead nowhere. What was found is said in
    /// <paramref name="lines"/>, in the words of whoever asks.
    /// </summary>
    internal static async Task<Dictionary<string, (string, string?)>> RecordsOfAsync(IAlignmentStore store, Project project, string folder, string otherSystem, string workPath, string? writtenFolder,
        List<string> lines, string who, string pointedBy, string otherwise, CancellationToken ct)
    {
        var others = new Dictionary<string, (string, string?)>(StringComparer.Ordinal);
        foreach (var (id, title) in await store.RecordTitlesAsync(project.Dataset, otherSystem, ct))
            others[id.ToUpperInvariant()] = ($"{project.IdentifierBase.TrimEnd('/')}/{workPath.Trim('/')}/{id}", title);
        var known = others.Count;
        writtenFolder ??= Path.Combine(folder, workPath.Trim('/').Replace('/', Path.DirectorySeparatorChar));
        if (Directory.Exists(writtenFolder))
        {
            var written = Directory.EnumerateFiles(writtenFolder, "*.json").ToDictionary(f => Path.GetFileNameWithoutExtension(f).ToUpperInvariant(), f => f, StringComparer.Ordinal);
            foreach (var id in others.Keys.Where(k => !written.ContainsKey(k)).ToList()) others.Remove(id);
            // a written record the store does not hold (the export was written without being collected) is offered too, named by its document
            foreach (var (id, file) in written.Where(w => !others.ContainsKey(w.Key)))
            {
                string? label = null;
                try { using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(file)); label = doc.RootElement.TryGetProperty("_label", out var l) ? l.GetString() : null; }
                catch (Exception e) when (e is IOException or System.Text.Json.JsonException) { }
                others[id] = ($"{project.IdentifierBase.TrimEnd('/')}/{workPath.Trim('/')}/{Path.GetFileNameWithoutExtension(file)}", label);
                known++;
            }
            lines.Add($"{who}: of {known:N0} records of \"{otherSystem}\" {pointedBy}, {others.Count:N0} have a written document ({known - others.Count:N0} left out by the profile are not offered: {otherwise})");
        }
        else lines.Add($"{who}: NOT CHECKED which of the {known:N0} records of \"{otherSystem}\" are written (no folder of them; write the records first): a link may point at a record the profile leaves out");
        return others;
    }

    /// <summary>
    /// THE RECORDS A FIELD MAY GIVE THE NUMBER OF, for a profile with a row that is a link (<see cref="OutputKinds.Link"/>):
    /// the records of the project's OTHER sources, by number in capitals. Those of its other record sources (as an archive's
    /// description is offered them: <see cref="RecordsOfAsync"/>), and the descriptions of its archive sources, each where
    /// the archive's writer puts it (<see cref="ArchiveOutput.Addresses"/>: found from the export, the archive not having
    /// been written yet; what the project's rules leave out is not offered). Of two sources with one number, the first by
    /// name stands, records before descriptions. Null for a profile with no such row: nothing is read.
    /// </summary>
    /// <param name="exportOf">The file of an export by its saved name; null where it is not to be had.</param>
    /// <param name="archiveExport">An export of the first archive system's descriptions written in the same run, if one is.</param>
    public static async Task<IReadOnlyDictionary<string, LinkTarget>?> LinkTargetsAsync(IAlignmentStore store, Project project, OutputProfile profile, string folder, Func<string, string?> exportOf,
        string? archiveExport, List<string> lines, CancellationToken ct = default)
    {
        if (profile.Rows.All(r => r.As != OutputKinds.Link)) return null;
        var saved = ProjectManifest.FromJson(project.ManifestJson);
        var targets = new Dictionary<string, LinkTarget>(StringComparer.Ordinal);
        foreach (var (system, its) in saved.Output.Where(kv => !kv.Value.IsArchive && !string.Equals(kv.Key, profile.System, StringComparison.OrdinalIgnoreCase)).OrderBy(kv => kv.Key, StringComparer.Ordinal))
        {
            // a source whose records are images or other objects has one thing for each record, where its objects are written
            var things = saved.RulesOf(system)?.RecordIs is Import.SourceReadings.Image or Import.SourceReadings.Object;
            foreach (var (number, (address, title)) in await RecordsOfAsync(store, project, folder, system, things ? its.CopyPath : its.WorkPath, null, lines, "links", $"a field of \"{profile.System}\" may give the number of", "such a number is kept as a note", ct))
                targets.TryAdd(number, new(address, title, things ? LinkTarget.Thing : LinkTarget.Text));
        }
        var archives = saved.Output.Where(kv => kv.Value.IsArchive).OrderBy(kv => kv.Key, StringComparer.Ordinal).Select(kv => (System: kv.Key, File: kv.Value.ExportName is { Length: > 0 } name ? exportOf(name) : null)).ToList();
        if (archiveExport is not null) archives.Insert(0, (Import.DScribeArchiveCollector.DescriptionSystem, archiveExport));
        foreach (var (system, file) in archives)
        {
            if (file is null || !File.Exists(file)) { lines.Add($"links: the descriptions of \"{system}\" are NOT offered: the project does not say which export they are read from, or it is not to be had. A number of one of them is kept as a note."); continue; }
            var (read, make) = await ArchiveOutput.ReadAsync(file, ct);
            var there = ArchiveOutput.Addresses(project.IdentifierBase, read, make, saved.ArchiveLeaveOut);
            foreach (var (number, target) in there) targets.TryAdd(number, target);
            lines.Add($"links: {there.Count:N0} descriptions of \"{system}\" a field of \"{profile.System}\" may give the reference of (what the project's rules leave out is not offered)");
        }
        return targets;
    }

    /// <summary>What <see cref="DraftForProjectAsync"/> did.</summary>
    /// <param name="WasDrafted">A profile was drafted and saved; false where the project had one for the system, which is a person's work and is left as it is.</param>
    public sealed record Drafted(bool WasDrafted, string System, int Rows, int Undecided, string? ExportName, IReadOnlyList<string> Summary);

    /// <summary>
    /// A project's first output profile, made when it is built (the owner, 2026-12-23): every field of the export a row with its
    /// counts and a sample, what MARC itself settles filled in for a MARC export, and the rest UNDECIDED for a person. It is
    /// saved with the project's rules. A project that already has a profile for the system keeps it untouched: a profile is a
    /// person's work. <paramref name="exportName"/> (the export by its name below the back end's folder of exports, where the
    /// build left or found it) is recorded either way, since it is what a later writing reads.
    /// </summary>
    public static async Task<Drafted> DraftForProjectAsync(IAlignmentStore store, string dataset, string exportFile, string system, string? exportName, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        if (await store.GetProjectAsync(dataset, ct) is not { ManifestJson: not null } project) throw new JobRefusalException($"No project {dataset} with saved rules: a profile is kept with a project's rules.");
        if (!File.Exists(exportFile)) throw new JobRefusalException("There is no such export file.");
        var rules = ProjectManifest.FromJson(project.ManifestJson);
        var lines = new List<string>();
        if (rules.Output.FirstOrDefault(kv => string.Equals(kv.Key, system, StringComparison.OrdinalIgnoreCase)) is { Value: { } had })
        {
            lines.Add(had.IsArchive
                ? $"output profile: \"{system}\" is an archive's descriptions, which have no table of fields"
                : $"output profile: the project has one for \"{system}\" ({had.Rows.Count} rows, {had.Undecided.Count()} undecided): left as it is");
            if (exportName is not null && had.ExportName != exportName)
            {
                var kept = new Dictionary<string, OutputProfile>(rules.Output, StringComparer.OrdinalIgnoreCase) { [had.System] = had with { ExportName = exportName } };
                await store.UpsertProjectAsync(project with { ManifestJson = (rules with { Output = kept }).ToJson(), UpdatedAt = DateTimeOffset.UtcNow }, ct);
                lines.Add($"output profile: the export it is written from is now \"{exportName}\"");
            }
            return new(false, had.System, had.Rows.Count, had.Undecided.Count(), exportName ?? had.ExportName, lines);
        }
        if (Import.ExportProfiler.IsEad(exportFile))
        {
            // an archive is written by its levels, not by a table of fields: its entry holds the export's name and no rows
            var descriptions = Import.EadReader.Records(exportFile).Select(r => r.Id).Distinct(StringComparer.Ordinal).Count();
            var archive = new OutputProfile { System = system, Export = exportName ?? Path.GetFileName(exportFile), ExportName = exportName, Records = descriptions, Format = OutputProfile.ArchiveFormat };
            var withArchive = new Dictionary<string, OutputProfile>(rules.Output, StringComparer.OrdinalIgnoreCase) { [system] = archive };
            await store.UpsertProjectAsync(project with { ManifestJson = (rules with { Output = withArchive }).ToJson(), UpdatedAt = DateTimeOffset.UtcNow }, ct);
            lines.Add($"output profile: \"{system}\" is an archive's descriptions ({descriptions:N0}), which have no table of fields: nothing to decide. They are written by their levels.");
            return new(true, system, 0, 0, exportName, lines);
        }
        var described = Import.ExportProfiler.Profile(exportFile, progress);
        var drafted = OutputProfiles.Draft(described, []);
        var marc = described.Format is Import.ExportProfiler.Marc or Import.ExportProfiler.MarcXml;
        if (marc) drafted = OutputProfiles.MarcDefaults(drafted, [.. Import.MarcKnowledge.Readings.Select(r => r.Reading), .. rules.Readings]);
        // a source read as a person confirmed: what that reading settles is decided already, and its records have addresses
        // of the source's own below the project's, so that two sources' records never share one
        var confirmed = marc ? null : rules.RulesOf(system);
        if (confirmed is not null)
            drafted = OutputProfiles.ForReading(drafted, confirmed, rules.Contexts) with { WorkPath = $"{system}/work/", CopyPath = $"{system}/object/", SeriesPath = $"{system}/series/", DigitalPath = $"{system}/digital/" };
        // the file by its name, never by a path of the machine that built it: the profile is read by clients elsewhere
        drafted = drafted with { System = system, Export = exportName ?? Path.GetFileName(exportFile), ExportName = exportName };
        var profiles = new Dictionary<string, OutputProfile>(rules.Output, StringComparer.OrdinalIgnoreCase) { [system] = drafted };
        await store.UpsertProjectAsync(project with { ManifestJson = (rules with { Output = profiles }).ToJson(), UpdatedAt = DateTimeOffset.UtcNow }, ct);
        lines.Add($"output profile: drafted for \"{system}\" from {drafted.Records:N0} records: {drafted.Rows.Count} rows, {drafted.Undecided.Count()} undecided{(marc ? " (what MARC itself settles is filled in)" : confirmed is not null ? " (what the file's confirmed reading settles is filled in; a field that is not read waits for a person)" : " (every row: a person says what each field becomes)")}");
        lines.Add(exportName is null
            ? "output profile: NO NAME for the export below the back end's folder of exports was given, so the workbench cannot write the output by itself: the job \"write-output\" is asked for with the export's name"
            : $"output profile: the output is written from \"{exportName}\", below the back end's folder of exports");
        return new(true, system, drafted.Rows.Count, drafted.Undecided.Count(), exportName, lines);
    }

    /// <summary>The project's saved output profile for a system: when none is named, the only one, or the only one that is not an archive's descriptions.</summary>
    public static OutputProfile SavedProfile(Project project, string? system)
    {
        var saved = ProjectManifest.FromJson(project.ManifestJson).Output;
        var which = system ?? (saved.Count == 1 ? saved.Keys.Single() : saved.Count(kv => !kv.Value.IsArchive) == 1 ? saved.First(kv => !kv.Value.IsArchive).Key : null);
        if (which is null || !saved.TryGetValue(which, out var profile))
            throw new JobRefusalException($"project {project.Dataset} has {(saved.Count == 0 ? "no saved output profile: give one, or save one with output-profile --put" : $"profiles for {string.Join(", ", saved.Keys)}: say which system")}.");
        return profile;
    }

    /// <summary>
    /// A profile's languages each with a name to show. A table of languages is codes and the terms they mean; where it gives a term
    /// no label, the label is the authority's own for that term, from the index loaded here ("English (language)" is written
    /// "English": the words in brackets tell terms apart in a thesaurus and say nothing on a work). A term the index does not hold
    /// stays as it is: a link with no label.
    /// </summary>
    internal static async Task<OutputProfile> NamedLanguagesAsync(IAlignmentStore store, OutputProfile profile, CancellationToken ct = default)
    {
        if (profile.Languages.Values.All(l => l.Label is not null)) return profile;
        var named = new Dictionary<string, Concept>(StringComparer.OrdinalIgnoreCase);
        var labels = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var (code, language) in profile.Languages)
        {
            if (language.Label is null && !labels.ContainsKey(language.Id))
            {
                var label = (await store.GetAuthorityAsync(language.Id, ct))?.Label;
                if (label is not null && label.EndsWith(')') && label.LastIndexOf(" (", StringComparison.Ordinal) is > 0 and var at) label = label[..at];
                labels[language.Id] = label;
            }
            named[code] = language.Label is null && labels[language.Id] is { } found ? language with { Label = found } : language;
        }
        return profile with { Languages = named };
    }

    /// <summary>The export's records as Linked Art documents by the profile: a work and its copies a record, the names each the entity the store decided. Reads the store; writes nothing to it.</summary>
    /// <param name="top">How many kinds of value not placed are listed in the summary.</param>
    public static async Task<Records> WriteRecordsAsync(IAlignmentStore store, Project project, OutputProfile profile, string exportFile, string folder, string use = "full",
        int? limit = null, int top = 40, IProgress<string>? progress = null, CancellationToken ct = default, IReadOnlyDictionary<string, LinkTarget>? linked = null)
    {
        if (use is not ("full" or "discovery")) throw new JobRefusalException("The use is \"full\" or \"discovery\".");
        if (!File.Exists(exportFile)) throw new JobRefusalException($"No export file {Path.GetFileName(exportFile)}.");
        profile = await NamedLanguagesAsync(store, profile, ct);
        var confirmed = ProjectManifest.FromJson(project.ManifestJson).RulesOf(profile.System);
        var records = new RecordOutput(store)
        {
            FirstStands = confirmed is not null, OtherRecords = linked, RecordIs = confirmed?.RecordIs,
            // the marks of every field that is divided when it is written (names are divided when they are gathered)
            LinkMarks = confirmed?.Fields?.Where(f => !Import.SourceReadings.IsName(f.Is) && f.Separator is not null).ToDictionary(f => f.Field, f => f.Separator!, StringComparer.OrdinalIgnoreCase),
        };
        var report = await records.WriteAsync(project.Dataset, project.IdentifierBase, profile, exportFile, folder, use, limit, progress, ct);
        var lines = new List<string>
        {
            confirmed?.RecordIs is Import.SourceReadings.Image or Import.SourceReadings.Object
                ? $"use \"{use}\": {report.Read:N0} records read, {report.Written:N0} written, each as one object{(confirmed.RecordIs == Import.SourceReadings.Image ? " with what it shows" : "")}, to {Path.GetFullPath(folder)}"
                : $"use \"{use}\": {report.Read:N0} records read, {report.Written:N0} written as a work and {report.Copies:N0} copies, to {Path.GetFullPath(folder)}",
            $"left out whole: {report.LeftOut.Values.Sum():N0}",
        };
        foreach (var (why, n) in report.LeftOut.OrderByDescending(kv => kv.Value)) lines.Add($"  {n,8:N0}  {why}");
        if (profile.Rows.Any(r => r.As == OutputKinds.Link))
            lines.Add($"links to the project's other records: {report.Links:N0}; numbers no record has: {report.NoRecord:N0}{(report.NoRecordExample is null ? "" : $" (kept as a note; the first: {report.NoRecordExample})")}");
        lines.Add("placed, by row of the profile (values):");
        foreach (var (row, n) in report.Placed.OrderByDescending(kv => kv.Value)) lines.Add($"  {n,8:N0}  {row}");
        File.WriteAllLines(Path.Combine(folder, "_records-" + profile.System + ".named"), records.Named.Order(StringComparer.Ordinal));
        OutputVersion.RecordRun(folder, "_records-" + profile.System, new
        {
            command = "write-records", dataset = project.Dataset, when = DateTimeOffset.UtcNow, export = Path.GetFileName(exportFile), use, limit,
            profile = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(profile, OutputProfile.Json))), 0, 8).ToLowerInvariant(),
            read = report.Read, written = report.Written, copies = report.Copies, leftOut = report.LeftOut, notPlaced = report.NotPlaced.ToDictionary(kv => kv.Key, kv => kv.Value.Count),
        });
        lines.Add($"NOT PLACED: {report.NotPlaced.Values.Sum(v => v.Count):N0} values of {report.NotPlaced.Count} kinds");
        foreach (var (what, (n, example)) in report.NotPlaced.OrderByDescending(kv => kv.Value.Count).Take(top)) lines.Add($"  {n,8:N0}  {what}   e.g. {example}");
        return new(use, profile.System, report, lines);
    }

    /// <summary>The project's entities as Linked Art documents, one file each under the folder by the entity's address. Reads the store; writes nothing to it.</summary>
    /// <param name="which">"all": every entity of the project; "named": only those the records written into this folder named, and those their documents point at.</param>
    /// <param name="sayWaiting">Say in a document that its entity waits for a person's decision.</param>
    public static async Task<Entities> WriteEntitiesAsync(IAlignmentStore store, Project project, string folder, string which = "all", bool sayWaiting = true,
        int? limit = null, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        HashSet<string>? only = null;
        if (which == "named")
        {
            var lists = Directory.Exists(folder) ? Directory.GetFiles(folder, "*.named") : [];
            if (lists.Length == 0) throw new JobRefusalException("entities \"named\": no records have been written into this folder yet (the records first: they list the entities they name).");
            only = [.. lists.SelectMany(File.ReadLines).Where(l => l.Length > 0)];
        }
        else if (which != "all") throw new JobRefusalException("The entities written are \"all\" or \"named\".");
        var dataset = project.Dataset;
        var kept = await FamilyRelations.ForProjectAsync(store, dataset, ProjectManifest.FromJson(project.ManifestJson));
        var waiting = sayWaiting ? await store.WaitingEntitiesAsync(dataset) : null;
        // what the project's own authority file says of an entity, in its words
        var said = new Dictionary<string, List<EntityNote>>(StringComparer.Ordinal);
        foreach (var (entity, _, fields) in await store.RecordsNamingEntitiesAsync(dataset, Import.DScribeArchiveCollector.AuthoritySystem, ct))
            if (Import.DScribeArchiveCollector.SaidOf(fields) is { } text)
            {
                if (!said.TryGetValue(entity, out var notes)) said[entity] = notes = [];
                notes.Add(new(text, "The archive's authority file"));
            }
        // what a desk helper said of it in plain words, where a person then took that answer: the entity decided on is the
        // one the helper pointed at (or, for "real, and none of these", one the project keeps as its own)
        foreach (var (entity, json, equivalents) in await store.DeskAboutAsync(dataset, ct))
        {
            DeskAdvice? advice;
            try { advice = System.Text.Json.JsonSerializer.Deserialize<DeskAdvice>(json); } catch (System.Text.Json.JsonException) { continue; }
            if (advice is not { Failed: null, About.Length: > 0 }) continue;
            var taken = advice.Step == DeskAdvisor.Choose ? advice.Uris.Any(u => u == entity || equivalents.Contains(u)) : advice.Step == DeskAdvisor.Local && equivalents.Count == 0;
            if (!taken) continue;
            if (!said.TryGetValue(entity, out var notes)) said[entity] = notes = [];
            notes.Add(new(advice.About, $"Suggested by an AI helper ({advice.Model.Replace("file ", "")})", Unchecked: true));
        }
        var report = await new EntityOutput(store).WriteAsync(dataset, project.IdentifierBase, folder, limit, progress, ct, only, kept.ByEntity, waiting, said);
        var lines = new List<string>
        {
            $"entities \"{which}\"{(only is null ? "" : $" ({only.Count:N0} named by the records)")}; relations kept of the families: {kept.Relations:N0}, said in {report.Related:N0} documents (neither end an entity {kept.NoEntity:N0}; one end only a name {kept.OtherHasNone:N0}; both ends one entity {kept.OneEntity:N0}); said to be waiting for a person: {(waiting is null ? "not said" : report.Waiting.ToString("N0"))}",
            $"{report.Written:N0} entities written to {Path.GetFullPath(folder)}: {string.Join(", ", report.ByClass.Select(kv => $"{kv.Key} {kv.Value:N0}"))}",
            $"  with at least one identifier (equivalent): {report.WithEquivalents:N0}; places given coordinates, a kind or a broader place: {report.Places:N0}; subdivided headings written with their parts: {report.Compounds:N0}",
            "  not yet in these documents:",
        };
        if (report.Unstood > 0) lines.Insert(3, $"  not written: {report.Unstood:N0} of the project's own entities that no name stands on any more (a value now read as the bodies it names, a placeholder whose name went elsewhere)");
        foreach (var gap in EntityDocument.NotYetPlaced) lines.Add($"    - {gap}");
        OutputVersion.RecordRun(folder, "_entities", new
        {
            command = "write-entities", dataset, when = DateTimeOffset.UtcNow, limit,
            entities = which, saysWaiting = waiting is not null, relations = report.Related, waiting = report.Waiting,
            written = report.Written, withEquivalents = report.WithEquivalents, byClass = report.ByClass,
        });
        return new(which, only?.Count, report, kept.Relations, lines);
    }

    /// <summary>A KEPT VERSION of a folder the writers filled whole: a file with a mark for every document. Refused when a run in the folder was of a part only.</summary>
    public static Kept Keep(string folder, string versions, string dataset, string? note, IProgress<string>? progress = null)
    {
        if (!Directory.Exists(folder)) throw new JobRefusalException("There is no such output folder.");
        if (OutputVersion.RunsOf(folder).Refusal is { } refusal) throw new JobRefusalException($"Not kept: {refusal}.");
        var version = OutputVersion.Make(folder, dataset, note, progress);
        Directory.CreateDirectory(versions);
        var file = Path.Combine(versions, $"{dataset}-{version.Made:yyyyMMdd-HHmmss}.version.json");
        version.Write(file);
        var lines = new List<string> { $"kept: {file}: {version.Documents.Count:N0} documents, {version.Runs.Count} runs recorded" };
        foreach (var byType in version.Documents.Values.GroupBy(d => d.Type ?? "?").OrderByDescending(g => g.Count()))
            lines.Add($"  {byType.Count(),8:N0}  {byType.Key}{(byType.Any(d => d.Equivalents > 0) ? $"   ({byType.Count(d => d.Equivalents > 0):N0} with an identifier)" : "")}");
        return new(file, version, lines);
    }
}

/// <summary>
/// The job "write-output": a project's output written whole into a folder of the back end's (the records of an export, then the
/// entities), and kept as a version when asked. It only reads the store.
/// </summary>
public sealed class WriteOutputOperation : IJobOperation
{
    public string Kind => "write-output";
    public string About => "Writes a project's Linked Art output into a folder: the records of an export as works and their copies by the project's saved output profile, an archive's descriptions as sets and objects (each source of the project that is an archive's descriptions as EAD, and an export of the first archive system's when one is named), then the project's entities. With \"keep\", the folder is then kept as a version that a later one can be compared with. Reads the store and changes nothing in it.";
    public JobNature Nature => JobNature.Reads;
    public string RequiredRole => ProjectRole.Operator;
    public bool NeedsProject => true;
    public IReadOnlyList<string> Steps { get; } = ["records", "archive", "entities", "index", "keep"];
    public IReadOnlyList<JobArgument> Arguments { get; } =
    [
        new("export", "string", true, "the export file to read, by its name below the back end's folder of exports"),
        new("folder", "string", true, "the folder to write into, a name of letters, digits, dots and hyphens; it is made below the project's own folder of output, and what a run finds there it writes over"),
        new("archive", "string", false, "an export of an archive's descriptions to write too, as sets and objects, by its name below the back end's folder of exports; a description that points at one of the records just written is linked to it"),
        new("system", "string", false, "which of the project's saved output profiles to write by, when it has more than one (\"library\")"),
        new("use", "string", false, "\"full\" (everything the profile places; the default) or \"discovery\" (what is administrative left out, only the entities the records name, no notes of what waits for a person)"),
        new("limit", "integer", false, "write only this many records and entities: a run to look at, which cannot be kept as a version"),
        new("keep", "boolean", false, "keep the folder as a version when it is written (not with \"limit\")"),
        new("note", "string", false, "a note kept with the version"),
    ];

    public async Task<object?> RunAsync(JobRun run, CancellationToken ct)
    {
        var dataset = run.Job.Dataset!;
        if (await run.Store.GetProjectAsync(dataset, ct) is not { } project) throw new JobRefusalException($"No project {dataset}.");
        var name = run.Text("folder")!;
        if (name is "." or ".." || name.Any(c => !(char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_'))) throw new JobRefusalException("The folder's name is of letters, digits, dots and hyphens.");
        var use = run.Text("use") ?? "full";
        var limit = run.Number("limit");
        var keep = run.Flag("keep");
        if (keep && limit is not null) throw new JobRefusalException("A run of a part (a limit) cannot be kept as a version: a version is of the whole.");
        var export = JobFolders.Below(run.Folders.Exports, "exports", run.Text("export")!);
        var folder = JobFolders.Below(JobFolders.Below(run.Folders.Output, "output", dataset), "output", name);
        var versions = keep ? JobFolders.Below(run.Folders.Versions, "kept versions", dataset) : null;
        var profile = OutputRuns.SavedProfile(project, run.Text("system"));
        // the project's sources that are an archive's descriptions (EAD): each is written after the records, from its own export.
        // Where the profile asked for is itself an archive's, there are no records to write and the export named is that archive's.
        var ownArchives = profile.IsArchive
            ? [(System: profile.System, File: (string?)export)]
            : ProjectManifest.FromJson(project.ManifestJson).Output.Where(kv => kv.Value.IsArchive).OrderBy(kv => kv.Key, StringComparer.Ordinal)
                .Select(kv => (System: kv.Key, File: kv.Value.ExportName is { } its ? JobFolders.Below(run.Folders.Exports, "exports", its) : null)).ToList();
        var archiveExport = run.Text("archive") is { } named ? JobFolders.Below(run.Folders.Exports, "exports", named) : null;
        // the project's OTHER sources of records that are read as a person confirmed (delimited text, other XML): each is
        // written after the records asked for, from its own export by its own profile
        var saved = ProjectManifest.FromJson(project.ManifestJson);
        var otherRecords = profile.IsArchive ? [] : saved.Output.Where(kv => !kv.Value.IsArchive && !string.Equals(kv.Key, profile.System, StringComparison.OrdinalIgnoreCase) && saved.RulesOf(kv.Key) is not null)
            .OrderBy(kv => kv.Key, StringComparer.Ordinal).Select(kv => (System: kv.Key, Profile: kv.Value)).ToList();
        Directory.CreateDirectory(folder);

        // a job's lines are read by clients elsewhere: they name the folder as it was asked for, never a path of this machine
        void Tell(string line)
        {
            line = line.Replace(Path.GetFullPath(folder), $"{dataset}/{name}", StringComparison.OrdinalIgnoreCase);
            if (versions is not null) line = line.Replace(Path.GetFullPath(versions) + Path.DirectorySeparatorChar, "", StringComparison.OrdinalIgnoreCase);
            run.Say(line);
        }

        // the records a field of a profile may give the number of (a profile with a row that is a link): found before its records are written
        async Task<IReadOnlyDictionary<string, LinkTarget>?> Linked(OutputProfile of)
        {
            var said = new List<string>();
            string? ExportOf(string named) { try { return JobFolders.Below(run.Folders.Exports, "exports", named); } catch (JobRefusalException) { return null; } }
            var targets = await OutputRuns.LinkTargetsAsync(run.Store, project, of, folder, ExportOf, archiveExport, said, ct);
            foreach (var line in said) Tell(line);
            return targets;
        }

        OutputRuns.Records? records = null;
        if (!profile.IsArchive)
        {
            run.Step("records");
            records = await OutputRuns.WriteRecordsAsync(run.Store, project, profile, export, folder, use, limit, 40, run.Progress, ct, await Linked(profile));
            foreach (var line in records.Summary) Tell(line);
        }
        var others = new List<OutputRuns.Records>();
        foreach (var (system, its) in otherRecords)
        {
            var file = its.ExportName is { Length: > 0 } itsExport ? JobFolders.Below(run.Folders.Exports, "exports", itsExport) : null;
            if (file is null || !File.Exists(file)) { Tell($"records: those of \"{system}\" are NOT written: the project does not say which export they are read from, or it is not in the back end's folder of exports."); continue; }
            if (its.Rows.All(r => r.As != OutputKinds.Id)) { Tell($"records: those of \"{system}\" are NOT written: its table of what each field becomes does not say which field is the record's number."); continue; }
            Tell($"records: those of \"{system}\"");
            others.Add(await OutputRuns.WriteRecordsAsync(run.Store, project, its, file, folder, use, limit, 40, run.Progress, ct, await Linked(its)));
            foreach (var line in others[^1].Summary) Tell(line);
        }

        // the archive after the records, so that it links only to a record that was written
        var archives = new List<OutputRuns.Archive>();
        string? linksTo = profile.IsArchive ? null : profile.System, works = profile.IsArchive ? null : profile.WorkPath;
        if (archiveExport is not null || ownArchives.Count > 0) run.Step("archive");
        if (archiveExport is not null)
        {
            archives.Add(await OutputRuns.WriteArchiveAsync(run.Store, project, archiveExport, folder, linksTo, works, null, limit, null, run.Progress, ct));
            foreach (var line in archives[^1].Summary) Tell(line);
        }
        foreach (var (system, file) in ownArchives)
        {
            if (file is null || !File.Exists(file)) { Tell($"archive: the descriptions of \"{system}\" are NOT written: the project does not say which export they are read from, or it is not in the back end's folder of exports."); continue; }
            Tell($"archive: the descriptions of \"{system}\"");
            archives.Add(await OutputRuns.WriteArchiveAsync(run.Store, project, file, folder, linksTo, works, null, limit, null, run.Progress, ct, system));
            foreach (var line in archives[^1].Summary) Tell(line);
        }

        run.Step("entities");
        var entities = await OutputRuns.WriteEntitiesAsync(run.Store, project, folder, use == "discovery" ? "named" : "all", sayWaiting: use != "discovery", limit, run.Progress, ct);
        foreach (var line in entities.Summary) Tell(line);

        // the index of the links between the documents, for whoever looks through what was written
        run.Step("index");
        var index = OutputIndex.Build(folder, project.IdentifierBase, run.Progress, ct);
        Tell($"index: {index.Documents:N0} documents, {index.Links:N0} links between them, {index.Missing:N0} links to an address of the project's with no document");

        string? version = null;
        if (keep)
        {
            run.Step("keep");
            var kept = OutputRuns.Keep(folder, versions!, dataset, run.Text("note"), run.Progress);
            foreach (var line in kept.Summary) Tell(line);
            version = Path.GetFileName(kept.File);
        }
        return new
        {
            folder = name, use, system = records?.System ?? profile.System,
            records = records is null ? null : new { read = records.Report.Read, written = records.Report.Written, copies = records.Report.Copies, leftOut = records.Report.LeftOut.Values.Sum(), notPlaced = records.Report.NotPlaced.Values.Sum(v => v.Count), links = records.Report.Links, noRecord = records.Report.NoRecord },
            otherRecords = others.Count == 0 ? null : others.Select(o => new { system = o.System, read = o.Report.Read, written = o.Report.Written, copies = o.Report.Copies, leftOut = o.Report.LeftOut.Values.Sum(), notPlaced = o.Report.NotPlaced.Values.Sum(v => v.Count), links = o.Report.Links, noRecord = o.Report.NoRecord }).ToList(),
            archive = archives.Count == 0 ? null : new { read = archives.Sum(a => a.Report.Read), sets = archives.Sum(a => a.Report.Sets), items = archives.Sum(a => a.Report.Items), leftOut = archives.Sum(a => a.Report.LeftOutCount) },
            entities = new { written = entities.Report.Written, withIdentifier = entities.Report.WithEquivalents, byClass = entities.Report.ByClass, relations = entities.Report.Related, waiting = entities.Report.Waiting },
            version,
        };
    }
}
