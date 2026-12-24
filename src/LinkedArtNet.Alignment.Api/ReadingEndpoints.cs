using System.Text.Json;
using LinkedArtNet.Alignment.Import;
using LinkedArtNet.Alignment.Jobs;
using LinkedArtNet.Alignment.Output;
using LinkedArtNet.Alignment.Reconciliation;
using LinkedArtNet.Alignment.Store;
using Wire = LinkedArtNet.Alignment.Client;

namespace LinkedArtNet.Alignment.Api;

/// <summary>
/// HOW IS THIS FILE READ? (the owner, 2026-12-24). A file that is neither MARC nor EAD (delimited text with a header row, or
/// XML of any make) is read as a PERSON confirms: which field is the record's number, which its title and date, which hold
/// names of which kind. Here the file is described for that person (its fields, counted, with samples, and the choices
/// offered to start from: Dublin Core's where the fields are named as its elements are, else a little guessed from the names
/// alone), and a reading is TRIED, with nothing saved. A waiting file is described and tried in the asker's own incoming
/// folder; the confirmed reading is then given with the request that starts a project from the file or adds it to one
/// (<see cref="NewProjectEndpoints"/>). A source a project already reads this way is described from its export, with the
/// reading it is read by, and its reading can be changed: the source is then read again by the new one.
/// No model is asked anything here.
/// </summary>
public static class ReadingEndpoints
{
    private static IResult Refuse(int status, string title, string detail) => ProjectEndpoints.Refuse(status, title, detail);

    private static readonly IReadOnlyList<Wire.ReadingKind> Kinds = [.. SourceReadings.Kinds.Select(k => new Wire.ReadingKind(k.Is, k.Says, SourceReadings.IsName(k.Is), SourceReadings.HasManner(k.Is), SourceReadings.MayHoldSeveral(k.Is), SourceReadings.GroupOf(k.Is), SourceReadings.RecordsFor(k.Is)))];

    private static Wire.FieldChoice Wired(FieldChoice c) => new(c.Field, c.Is, c.Names, c.Separator, c.Role);

    private static readonly IReadOnlyList<Wire.RecordKind> RecordKinds = [.. SourceReadings.RecordKinds.Select(k => new Wire.RecordKind(k.Is, k.Says))];

    /// <summary>What names of each kind may be to a record of each kind, in the order offered: what the page asks, and of which fields.</summary>
    private static readonly IReadOnlyList<Wire.ReadingRole> Roles =
    [
        .. SourceReadings.RecordKinds.SelectMany(r => SourceReadings.Kinds.Where(k => SourceReadings.IsName(k.Is))
            .SelectMany(k => SourceReadings.RolesFor(k.Is, r.Is).Select(role => new Wire.ReadingRole(r.Is, k.Is, role, SourceReadings.RoleSays(role))))),
    ];

    // savedRecordIs: of a saved reading, what a record is; one saved before that was asked is a text
    private static Wire.FileReading View(string file, string system, DescribedFile described, IReadOnlyList<FieldChoice>? saved, string? savedRecordIs = null) =>
        new(file, system, described.Format, described.Records,
            [.. described.Fields.Select(f => new Wire.ReadingField(f.Name, f.Records, f.Distinct, f.DistinctCapped, f.Samples, f.Marks))],
            described.RecordElement, described.Notes, saved is null ? described.Preset : "saved",
            // a saved reading is shown with what it MEANS: what its names are to a record, said or not when it was saved
            [.. (saved?.Select(c => c with { Role = SourceReadings.RoleOf(c) }) ?? described.Suggested).Select(Wired)], saved is not null, Kinds,
            saved is null ? null : savedRecordIs ?? SourceReadings.Text, RecordKinds, Roles);

    private static Wire.ReadingTrial Wired(ReadingTrial t) => new(t.Rows, t.Records, t.NoNumber, t.NoNumberExamples, t.Repeated, t.RepeatedExamples, t.NoYear, t.NoYearExamples,
        [.. t.Names.Select(n => new Wire.TrialKind(n.Kind, n.Distinct, n.Occurrences, n.Role))],
        [.. t.First.Select(r => new Wire.TrialRecord(r.Number, r.Title, r.Date, r.Year, [.. r.Names.Select(n => new Wire.TrialNames(n.Kind, n.Values, n.Role))]))],
        [.. t.Longest.Select(l => new Wire.TrialLongest(l.Field, l.Kind, l.Values))],
        [.. t.References.Select(r => new Wire.TrialReference(r.Field, r.Records, r.Distinct, r.Examples, r.Found, r.NotFound))],
        [.. t.Addresses.Select(a => new Wire.TrialAddress(a.Field, a.Kind, a.Records, a.Values, a.NotAddresses, a.NotAddressExamples))]);

    /// <summary>
    /// A trial with its fields of other records' numbers looked up among the records the project holds of its OTHER source
    /// systems (by number as collected, a capital and a small letter one). Left as it is where the reading has no such
    /// field, or the project has no other source with records: nothing is then said of whether the numbers are records'.
    /// </summary>
    private static async Task<ReadingTrial> LookedAsync(ReadingTrial trial, IAlignmentStore store, string dataset, string system, CancellationToken ct)
    {
        if (trial.References.Count == 0) return trial;
        var numbers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var others = (await store.RecordSystemsAsync(dataset, ct)).Where(s => !string.Equals(s.System, system, StringComparison.OrdinalIgnoreCase)).ToList();
        if (others.Count == 0) return trial;
        foreach (var other in others)
            foreach (var (id, _) in await store.RecordTitlesAsync(dataset, other.System, ct)) numbers.Add(id);
        return SourceReadings.Looked(trial, numbers.Contains);
    }

    /// <summary>The source system a waiting file would be read as: as asked, "library" where not said; null where it is no system's name.</summary>
    private static string? SystemOf(string? system)
    {
        var name = string.IsNullOrWhiteSpace(system) ? "library" : system.Trim().ToLowerInvariant();
        return ProjectRuns.SystemName.IsMatch(name) ? name : null;
    }

    /// <summary>
    /// A file waiting in the asker's own incoming folder, where they may ask of it and it is of a make read as a person
    /// confirms; what to answer where not. The name alone is taken: no folder is taken from the request.
    /// </summary>
    private static async Task<(string? Path, string Name, IResult? Refused)> WaitingAsync(string? file, string? project, HttpContext http, ApiOptions options, Access access, IAlignmentStore store, CancellationToken ct)
    {
        if (ProjectEndpoints.CallerOf(http).Login is not { } login) return (null, "", ProjectEndpoints.NoPerson());
        // who may start a project, or an operator of the project the file is for: as for sending one
        if (!options.MayStartProject(login))
        {
            if (string.IsNullOrWhiteSpace(project)) return (null, "", Refuse(StatusCodes.Status403Forbidden, "Not allowed", "A waiting file is asked of by someone who may start a project, or by an operator of the project it is for (\"project\")."));
            var (_, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Operator, ct);
            if (refused is not null) return (null, "", refused);
        }
        if (string.IsNullOrWhiteSpace(options.Folders.Exports)) return (null, "", Refuse(StatusCodes.Status400BadRequest, "No folder of exports", "The back end has not been told where exports are kept (Api:Folders:Exports)."));
        var plain = NewProjectEndpoints.Plain(file ?? "");
        if (plain.Length is 0 or > 150 || !string.Equals(plain, (file ?? "").Trim(), StringComparison.Ordinal) || plain.EndsWith(NewProjectEndpoints.Arriving, StringComparison.OrdinalIgnoreCase) || ExportProfiler.IsSet(plain))
            return (null, "", Refuse(StatusCodes.Status400BadRequest, "Not a file name", "\"file\" is the name of a file in the person's own incoming folder: a name alone, with no folder."));
        string path;
        try { path = JobFolders.Below(NewProjectEndpoints.Incoming(options.Folders.Exports, login).Path, "incoming exports", plain); }
        catch (JobRefusalException said) { return (null, "", Refuse(StatusCodes.Status400BadRequest, "Not a file name", said.Message)); }
        if (!File.Exists(path)) return (null, "", Refuse(StatusCodes.Status404NotFound, "No such file", $"No file \"{plain}\" waits in the person's incoming folder."));
        return NotOfTheMake(path) is { } not ? (null, "", not) : (path, plain, null);
    }

    private static IResult? NotOfTheMake(string path)
    {
        try
        {
            if (NewProjectEndpoints.FormatOf(path) is { } format)
                return Refuse(StatusCodes.Status400BadRequest, "Read without telling", $"The file is {(format == "marc" ? "MARC" : "an archive's descriptions as EAD")}, which is read without telling: only a file that is neither is read as a person confirms.");
            return NewProjectEndpoints.OtherMake(path) is null ? Refuse(StatusCodes.Status400BadRequest, "Not an export that can be read", NewProjectEndpoints.NoneOfTheMakes) : null;
        }
        catch (IOException e) { return Refuse(StatusCodes.Status400BadRequest, "Not an export that can be read", "The file could not be read: " + e.Message); }
    }

    private static IResult Unreadable(Exception e) => Refuse(StatusCodes.Status400BadRequest, "Not an export that can be read", "The file could not be read: " + e.Message);

    /// <summary>
    /// A source system of the project that is read as a person confirmed, with its export's file; what to answer where the
    /// project has no such source, or its file is not there. A source read any other way (MARC, EAD, a reader of its own) has
    /// no reading to see or change here.
    /// </summary>
    private static (string? Path, string System, string Export, ProjectManifest Rules, SourceRulesJson? Saved, IResult? Refused) SourceOf(Project p, string system, ApiOptions options)
    {
        var rules = ProjectManifest.FromJson(p.ManifestJson);
        var found = rules.SourceRules?.FirstOrDefault(kv => string.Equals(kv.Key, system, StringComparison.OrdinalIgnoreCase));
        if (found is not { Value: { } saved } entry)
            return (null, system, "", rules, null, Refuse(StatusCodes.Status404NotFound, "No such reading", $"The project has no source system \"{system}\" that is read as a person confirmed. Such a source is made by adding a file that is neither MARC nor EAD, with its reading."));
        if (rules.Output.FirstOrDefault(kv => string.Equals(kv.Key, entry.Key, StringComparison.OrdinalIgnoreCase)).Value?.ExportName is not { Length: > 0 } export)
            return (null, entry.Key, "", rules, saved, Refuse(StatusCodes.Status409Conflict, "The source's file is not known", $"The project does not say which file its source \"{entry.Key}\" is read from: it has not been read to its end yet."));
        if (string.IsNullOrWhiteSpace(options.Folders.Exports)) return (null, entry.Key, export, rules, saved, Refuse(StatusCodes.Status400BadRequest, "No folder of exports", "The back end has not been told where exports are kept (Api:Folders:Exports)."));
        string path;
        try { path = JobFolders.Below(options.Folders.Exports, "exports", export); }
        catch (JobRefusalException said) { return (null, entry.Key, export, rules, saved, Refuse(StatusCodes.Status409Conflict, "The source's file is not there", said.Message)); }
        if (!File.Exists(path)) return (null, entry.Key, export, rules, saved, Refuse(StatusCodes.Status409Conflict, "The source's file is not there", $"The file the source \"{entry.Key}\" is read from (\"{export}\") is not in the back end's folder of exports."));
        return (path, entry.Key, export, rules, saved, null);
    }

    /// <summary>The choices a saved source is read by: as the person confirmed them; of rules written by hand, as far as the rules say.</summary>
    private static IReadOnlyList<FieldChoice> ChoicesOf(SourceRulesJson saved, ProjectManifest rules)
    {
        if (saved.Fields is { Count: > 0 } confirmed) return confirmed;
        var choices = new List<FieldChoice> { new(saved.Record.Id, SourceReadings.Number) };
        if (saved.Record.Title is { } title) choices.Add(new(title, SourceReadings.Title));
        if (saved.Record.Year is { } year) choices.Add(new(year, SourceReadings.Date));
        foreach (var r in saved.Readings.DistinctBy(r => r.From, StringComparer.OrdinalIgnoreCase))
        {
            var rule = rules.Contexts.GetValueOrDefault(r.Context);
            var kind = rule?.Classes.FirstOrDefault() switch { EntityClass.Person => SourceReadings.Person, EntityClass.Group => SourceReadings.Body, EntityClass.Place => SourceReadings.Place, _ => rule?.Classes.Count == 1 ? SourceReadings.Genre : SourceReadings.Subject };
            choices.Add(new(r.From, kind, SourceReadings.HasManner(kind) ? (rule?.AgentProfile == "marc" ? SourceReadings.SurnameFirst : SourceReadings.Plain) : null, r.Separator));
        }
        return choices;
    }

    public static void Map(RouteGroupBuilder v1)
    {
        v1.MapGet("/incoming/reading", async (string? file, string? system, string? project, HttpContext http, ApiOptions options, Access access, IAlignmentStore store, CancellationToken ct) =>
        {
            var (path, name, refused) = await WaitingAsync(file, project, http, options, access, store, ct);
            if (refused is not null) return refused;
            if (SystemOf(system) is not { } sys) return Refuse(StatusCodes.Status400BadRequest, "Not a system's name", "A source system is named in lower-case letters, digits and hyphens, beginning with a letter or digit, 31 characters at most.");
            try { return Results.Ok(View(name, sys, SourceReadings.Describe(path!), null)); }
            catch (Exception e) when (e is System.Xml.XmlException or InvalidDataException or FormatException or IOException or NotSupportedException) { return Unreadable(e); }
        })
        .WithName("DescribeIncomingFile").WithTags("Readings").WithSummary("A waiting file described, for a person to say how it is read")
        .WithDescription("For a file waiting in the person's OWN incoming folder (\"file\", its name alone) that is neither MARC nor EAD: delimited text with a header row (fields divided by commas or by tabs, quoted fields, UTF-8 or Windows-1252), each row a record and each column a field; or XML of any make, each repeated element a record and each element path a field. Answers what the file is, how many records it holds, and each field with how many records have a value, how many different values there are, a few of them, and the marks that may divide a list in one value. \"choices\" is a reading to start from and \"preset\" says where it came from: \"dublin-core\" where the fields are named as Dublin Core's elements are (with \"dc:\" or \"dcterms:\" before the name or without, in any case; the elements of an oai_dc record): identifier the record's number, title, date or created, creator and contributor people, publisher a body, subject, coverage or spatial a place, type a kind of thing, description a note; \"guess\" where a little was guessed from the names alone (\"Title\", \"Date\", a column named like a number whose every value is short and its own); \"none\". Dublin Core's creator, contributor and publisher arrive as those who made the record (\"role\": \"maker\"). Nothing is guessed from the values, and no model is asked. WHAT A RECORD OF THE FILE IS is never guessed: \"recordKinds\" lists what it can be said to be (\"text\", \"image\", \"object\"), \"roles\" what names of each kind may be to a record of each kind, in the order offered, and \"recordIs\" is null until a person has said. \"kinds\" lists what a field can be said to be, each with the heading it is listed under (\"group\") and, where it may not be said of every kind of record, those it may (\"recordKinds\"). \"system\" is the source system the file would be read as (\"library\" when left out). Asked by someone who may start a project, or by an operator of \"project\". MARC and EAD are refused here: they are read without telling.")
        .Produces<Wire.FileReading>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound);

        v1.MapPost("/incoming/reading/try", async (string? file, string? system, string? project, Wire.ReadingChoices reading, HttpContext http, ApiOptions options, Access access, IAlignmentStore store, CancellationToken ct) =>
        {
            var (path, name, refused) = await WaitingAsync(file, project, http, options, access, store, ct);
            if (refused is not null) return refused;
            if (SystemOf(system) is not { } sys) return Refuse(StatusCodes.Status400BadRequest, "Not a system's name", "A source system is named in lower-case letters, digits and hyphens, beginning with a letter or digit, 31 characters at most.");
            var (choices, wrong) = NewProjectEndpoints.Held(reading, path!);
            if (choices is null) return Refuse(StatusCodes.Status400BadRequest, "Not a reading that can stand", wrong!);
            try
            {
                var trial = SourceReadings.Try(path!, sys, choices);
                // a file for a project that exists, asked by someone of the project: its fields of other records' numbers are looked up there
                if (!string.IsNullOrWhiteSpace(project) && trial.References.Count > 0 && (await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Reviewer, ct)) is { Project: { } of, Refused: null })
                    trial = await LookedAsync(trial, store, of.Dataset, sys, ct);
                return Results.Ok(Wired(trial));
            }
            catch (Exception e) when (e is System.Xml.XmlException or InvalidDataException or FormatException or IOException or NotSupportedException) { return Unreadable(e); }
        })
        .WithName("TryIncomingReading").WithTags("Readings").WithSummary("What a reading of a waiting file would give")
        .WithDescription("A DRY RUN: the waiting file is read as the reading given says and NOTHING is saved. The reading is \"recordIs\", what a record of the file is: \"text\" (a book, a document, a letter: written as a work with its copy), \"image\" (a photograph, a print, a drawing: written as one object that shows a visual work) or \"object\" (another object: written as one object); and \"fields\": for each field that is read, \"field\" (its name as the description gives it) and \"is\": \"number\" (the record's number: exactly one field), \"title\" and \"date\" (at most one each), \"person\", \"body\", \"place\", \"subject\", \"genre\" (a kind of thing), \"note\", or \"reference\" (the number of another record of the project: no names are gathered from it, and the output links the two records). Beside those: \"other-number\" (another number of the record, an accession number or an old number: an identifier beside the record's own, called what its field is called; any number of fields; it gathers no names, and no link is looked up against it); \"material\" (what it is made of) and \"technique\" (how it was made): names, gathered and matched as a kind of thing is, each in a context of its own, said only of an image or another object (\"oil on canvas\" is one value unless a separator is given); \"location\" (where it is kept: a place, a room, a box); \"collection\" (the collection or series it belongs to); \"language\" (the language of a text: said only of a text); and a web address of the record's digital form, any number of fields: \"iiif-manifest\" (a IIIF manifest of it), \"iiif-image\" (a IIIF image service of it), \"image-file\" (an image file of it), \"web-page\" (a web page about it). A field of web addresses, of collections or of languages may hold several in a value, divided by \"separator\". For a person or a body, \"names\" says how names are written (\"plain\", as spoken, or \"surname-first\"); for any field that may hold several in a value, \"separator\" is the mark that divides several in one value (\";\", \"|\", \",\", \" and \", \"\\n\" for a line break), left out where a value is one; for a person, a body, a place or a subject, \"role\" says what they are to the record: \"maker\" (made it), \"shown\" (is shown in it), \"about\" (is what it is about), \"made-at\" (is where it was made). What may be said depends on what a record is. Of a text: a person or a body is \"maker\" or \"about\"; a place or a subject is \"about\". Of an image, what it shows and what it is about are two things: a person or a body is \"maker\", \"shown\" or \"about\"; a place is \"shown\", \"about\" or \"made-at\" (a building is given as a place); a subject is \"shown\" or \"about\". Of another object: a person or a body is \"maker\", a place \"made-at\", and a field of subjects is refused, for the model says what an object is about only through an image or a text of it. NOTHING IS ASSUMED: \"recordIs\" must be given, and \"role\" wherever more than one thing may be said; where only one may, it need not be given. Names of two roles are gathered in contexts of their own (\"photographsperson\", \"photographspersonshown\"), so that one row of the output's table never answers for both; one person named in both is still one entity. A field not listed is not read. The answer: the records in the file and those that would be read; those with no number (not read) and those whose number an earlier record has (the first stands), each counted with examples; where a field is the date, the records whose date holds no four-figure year; the names that would be gathered of each kind and each role, how many different and how many times a record names one; the first twenty records as read, each record's names listed by kind and role; and the ten longest values of each field of names, each as read after its mark has divided it, so that a wrong mark shows; and \"references\", for each field of other records' numbers, how many records have one, how many different numbers there are and the first few. Whether those numbers ARE records' is said only where there are records to look in: with \"project\" (a project the asker is in) that has other sources, \"found\" is how many of the different numbers are the number of a record the project holds of its other sources (as collected, a capital and a small letter one) and \"notFound\" the first ten that are not; otherwise both are null. And \"addresses\", for each field of web addresses: how many records have a value, how many values there are, and how many of them are not an address on the web as they stand (absolute, http or https), with the first ten; such a value is kept as a note when the output is written. NO REQUEST IS MADE to any address. A reading that cannot stand is refused in words (no number, two titles, a field the file does not have, what a record is not said, a role not said or not one that may be, a language in a file whose records are not texts, a material or a technique in a file whose records are texts).")
        .Produces<Wire.ReadingTrial>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound);

        v1.MapGet("/projects/{project}/sources/{system}/reading", async (string project, string system, HttpContext http, ApiOptions options, Access access, IAlignmentStore store, CancellationToken ct) =>
        {
            var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Reviewer, ct);
            if (refused is not null) return refused;
            var (path, sys, export, rules, saved, no) = SourceOf(p!, system, options);
            if (no is not null) return no;
            try { return Results.Ok(View(export, sys, SourceReadings.Describe(path!), ChoicesOf(saved!, rules), saved!.RecordIs)); }
            catch (Exception e) when (e is System.Xml.XmlException or InvalidDataException or FormatException or IOException or NotSupportedException) { return Unreadable(e); }
        })
        .WithName("GetSourceReading").WithTags("Readings").WithSummary("How a source of the project is read")
        .WithDescription("For a source system of the project that is read as a person confirmed (a file that is neither MARC nor EAD): its file described as a waiting file is, with \"choices\" the reading it is read by now (\"preset\": \"saved\") and \"recordIs\" what a record of it is. A reading saved before either was asked is shown with what it means: a record is a \"text\", people and bodies its makers, places and subjects what it is about. 404 for a source read any other way (MARC, EAD): there is no reading of it to see.")
        .Produces<Wire.FileReading>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status409Conflict);

        v1.MapPost("/projects/{project}/sources/{system}/reading/try", async (string project, string system, Wire.ReadingChoices reading, HttpContext http, ApiOptions options, Access access, IAlignmentStore store, CancellationToken ct) =>
        {
            var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Operator, ct);
            if (refused is not null) return refused;
            var (path, sys, _, _, _, no) = SourceOf(p!, system, options);
            if (no is not null) return no;
            var (choices, wrong) = NewProjectEndpoints.Held(reading, path!);
            if (choices is null) return Refuse(StatusCodes.Status400BadRequest, "Not a reading that can stand", wrong!);
            try { return Results.Ok(Wired(await LookedAsync(SourceReadings.Try(path!, sys, choices), store, p!.Dataset, sys, ct))); }
            catch (Exception e) when (e is System.Xml.XmlException or InvalidDataException or FormatException or IOException or NotSupportedException) { return Unreadable(e); }
        })
        .WithName("TrySourceReading").WithTags("Readings").WithSummary("What another reading of a source would give")
        .WithDescription("For an operator. A DRY RUN of a reading over the file the source is read from, as for a waiting file: nothing is saved, and the source goes on being read as it is. Fields of other records' numbers are looked up among the records the project holds of its other sources (\"found\", \"notFound\").")
        .Produces<Wire.ReadingTrial>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status409Conflict);

        v1.MapPut("/projects/{project}/sources/{system}/reading", async (string project, string system, Wire.ReadingChoices reading, HttpContext http, ApiOptions options, Access access, IAlignmentStore store, IJobStore jobs, CancellationToken ct) =>
        {
            var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Operator, ct);
            if (refused is not null) return refused;
            var caller = ProjectEndpoints.CallerOf(http);
            var (path, sys, export, rules, _, no) = SourceOf(p!, system, options);
            if (no is not null) return no;
            var (choices, wrong) = NewProjectEndpoints.Held(reading, path!);
            if (choices is null) return Refuse(StatusCodes.Status400BadRequest, "Not a reading that can stand", wrong!);
            var (changed, clash) = SourceReadings.AddTo(rules, sys, choices, NewProjectEndpoints.OtherMake(path!) == "delimited", SourceReadings.TidyRecord(reading.RecordIs));
            if (changed is null) return Refuse(StatusCodes.Status400BadRequest, "Not a system's name", clash!);
            if (await NewProjectEndpoints.BusyAsync(jobs, p!.Dataset, ct)) return Refuse(StatusCodes.Status409Conflict, "A job of the project is under way", "A job of the project waits or runs (a build, a matching, a file being read). The reading is changed when it has ended.");
            // the table of what each field becomes follows the reading where the reading set it: a field no longer the number is undecided again
            if (changed.Output.FirstOrDefault(kv => string.Equals(kv.Key, sys, StringComparison.OrdinalIgnoreCase)) is { Value: { } profile } table)
                changed = changed with { Output = new Dictionary<string, OutputProfile>(changed.Output, StringComparer.OrdinalIgnoreCase) { [table.Key] = OutputProfiles.ForReading(profile, changed.RulesOf(sys)!, changed.Contexts) } };
            await store.UpsertProjectAsync(p with { ManifestJson = changed.ToJson(), UpdatedAt = DateTimeOffset.UtcNow }, ct);
            try
            {
                // a reading of its own name: the records of the source that this reading does not yield are then marked gone,
                // which a second reading on one day under the day's name would not do
                var collect = DateTime.Now.ToString("yyyy-MM-dd") + " reading changed " + DateTime.Now.ToString("HH:mm:ss");
                var job = await jobs.AddAsync("add-export", p.Dataset, JsonSerializer.Serialize(new { export, system = sys, collect }), caller.Login!, caller.Client, ct);
                return Results.Ok(new Wire.ExportAdded(p.Dataset, sys, false, export, [export], job.Id));
            }
            catch
            {
                // no reading of the source was asked for: the rules as they were
                try { await store.UpsertProjectAsync(p, CancellationToken.None); } catch (Exception) { }
                throw;
            }
        })
        .WithName("ChangeSourceReading").WithTags("Readings").WithSummary("Change how a source of the project is read")
        .WithDescription("For an operator. The reading given (as for a dry run) becomes the source's own rules, and the job \"add-export\" is asked for: the source is read again WHOLE from its file by the new reading. The names it now yields that the project lacked are added undecided; nothing decided is touched. A name the source no longer yields (a field no longer read, a list now divided) stays in the project with what was decided of it, and is in no record of this source any more; a kind of name the source had and has no more keeps its context in the rules. Records the new reading does not yield (the number is now another field) are marked gone. The source's table of what each field becomes follows the reading where the reading set it, and keeps what a person decided; names said to be something else to a record than before are gathered in another context, which has a row of its own. A field said to be another number, where it is kept, a collection, a language or a web address is drafted in that table as what it was said to be. Matching the new names is asked for after, as when a file is added (the job \"match-new\"). 409 while a job of the project waits or runs.")
        .Produces<Wire.ExportAdded>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status409Conflict);
    }
}
