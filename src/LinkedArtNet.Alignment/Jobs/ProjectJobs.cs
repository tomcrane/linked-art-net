using System.Text.Json;
using LinkedArtNet.Alignment.Authorities;
using LinkedArtNet.Alignment.Import;
using LinkedArtNet.Alignment.Reconciliation;
using LinkedArtNet.Alignment.Store;

namespace LinkedArtNet.Alignment.Jobs;

/// <summary>
/// A project's long runs, each written once: the terminal's commands and the back end's jobs both call these (the API split,
/// piece 2, 2026-12-08). What a run says as it goes is given to <c>say</c>; nothing here writes to a console.
/// </summary>
public static class ProjectRuns
{
    /// <summary>The manifest in force: the project's saved one, the PMC default when the project has none. Says which, and says when the saved one has drifted from the library's default, which grows with the toolkit.</summary>
    public static async Task<ProjectManifest> ManifestAsync(IAlignmentStore store, string dataset, Action<string>? say = null, CancellationToken ct = default)
    {
        var project = await store.GetProjectAsync(dataset, ct);
        if (project?.ManifestJson is null) { say?.Invoke("manifest: none saved; the PMC library rules apply"); return ProjectManifest.PmcDefault; }
        var manifest = ProjectManifest.FromJson(project.ManifestJson);
        var differences = manifest.Differences(ProjectManifest.PmcDefault, "the saved manifest", "the library rules");
        say?.Invoke(differences.Count == 0
            ? "manifest: the project's saved manifest, equal to the PMC library rules"
            : $"manifest: the project's saved manifest, which differs from the PMC library rules: {string.Join("; ", differences)} (manifest --use-default replaces it)");
        return manifest;
    }

    /// <summary>The local indexes to ask: the project's manifest names them (the default list when the project has none), and only those with records loaded are asked.</summary>
    public static async Task<IAuthoritySource[]> SourcesAsync(IAlignmentStore store, string dataset, Action<string>? say = null, CancellationToken ct = default)
    {
        var project = await store.GetProjectAsync(dataset, ct);
        var manifest = project is null ? ProjectManifest.PmcDefault : ProjectManifest.FromJson(project.ManifestJson);
        var loaded = (await store.AuthoritySourcesAsync(ct)).Where(x => x.Records > 0).Select(x => x.Source).ToHashSet(StringComparer.Ordinal);
        var asked = manifest.Sources.Where(loaded.Contains).ToList();
        var missing = manifest.Sources.Where(x => !loaded.Contains(x)).ToList();
        var unused = loaded.Where(x => !manifest.Sources.Contains(x, StringComparer.Ordinal)).OrderBy(x => x, StringComparer.Ordinal).ToList();
        say?.Invoke($"sources: {string.Join(", ", asked)}" + (missing.Count > 0 ? $" (in the manifest but not loaded: {string.Join(", ", missing)})" : "") + (unused.Count > 0 ? $" (loaded but not in the manifest: {string.Join(", ", unused)})" : ""));
        return asked.Select(x => (IAuthoritySource)new LocalIndexSource(store, x)).ToArray();
    }

    /// <summary>The project as saved, and the scheme its entities are minted by: its own address shaped by its own rules. Refuses a project that is not in the store.</summary>
    public static async Task<(Project Project, ProjectManifest Manifest, IdentifierScheme Scheme)> SavedAsync(IAlignmentStore store, string dataset, CancellationToken ct = default)
    {
        if (await store.GetProjectAsync(dataset, ct) is not { } project) throw new JobRefusalException($"No project {dataset}.");
        if (string.IsNullOrWhiteSpace(project.IdentifierBase)) throw new JobRefusalException($"Project {dataset} has no address its entities are minted under.");
        var manifest = ProjectManifest.FromJson(project.ManifestJson);
        return (project, manifest, manifest.Scheme(project.IdentifierBase));
    }

    /// <summary>What one reconcile did.</summary>
    public sealed record Reconciled(string Run, ReconcileReport Report, string Timings);

    /// <summary>
    /// One reconcile of a project's undecided strings, recorded as a run. A run stopped before its end is recorded as stopped;
    /// what it had decided by then stands.
    /// </summary>
    /// <param name="limit">Decide only this many strings; 0 for every undecided string.</param>
    public static async Task<Reconciled> ReconcileAsync(IAlignmentStore store, string dataset, IdentifierScheme scheme, IReadOnlyList<IAuthoritySource> sources, ReconcilerOptions options, int limit,
        IProgress<string>? progress = null, Action<Evaluation, int, int>? onDecided = null, CancellationToken ct = default)
    {
        var run = await store.StartRunAsync(dataset, JsonSerializer.Serialize(options), ct: ct);
        var reconciler = new Reconciler(store, scheme, sources, options);
        try
        {
            var report = await reconciler.RunAsync(dataset, limit, run.Id, progress, onDecided, ct);
            await store.FinishRunAsync(run.Id, JsonSerializer.Serialize(report), report.ToString(), CancellationToken.None);
            return new(run.Id, report, reconciler.TimingsText);
        }
        catch (OperationCanceledException)
        {
            await store.FinishRunAsync(run.Id, null, "stopped before its end; what it had decided by then stands", CancellationToken.None);
            throw;
        }
    }

    /// <summary>What one collect did.</summary>
    /// <param name="Rules">"marc" (MARC's own readings), "ead" (an archive's descriptions, by what is known of EAD), "source" (the source system's own rules: a reading a person confirmed of a file that is neither) or "own" (the project's one older slot of rules, for such a file of a source with none of its own).</param>
    /// <param name="Cleared">Occurrences of the system removed before it was read again.</param>
    public sealed record Collected(string Rules, int Cleared, MarcCollector.Report Report);

    /// <summary>
    /// One collect of an export: the system's occurrences are cleared and the export read again. A MARC export (binary or
    /// MARCXML) is read by MARC's readings and the project's own beside them; an archive's descriptions (EAD) by what is
    /// known of EAD, the project's saved rules first given the contexts and the source system such a reading needs where
    /// they lack them (<see cref="EadKnowledge.AddTo"/>); any other (delimited text, other XML) by the rules of its source
    /// system, as a person confirmed them (<see cref="ProjectManifest.SourceRules"/>), else by the project's one older slot,
    /// which must then say which field names a record.
    /// </summary>
    /// <param name="create">Make the strings the export yields that the store lacks; without it only known strings gain their records, as when collecting again after a reconcile.</param>
    public static async Task<Collected> CollectAsync(IAlignmentStore store, string dataset, ProjectManifest manifest, string file, string system, string collect, bool create,
        IProgress<string>? progress = null, CancellationToken ct = default)
    {
        if (!File.Exists(file)) throw new JobRefusalException("There is no such export file.");
        if (CannotRead(manifest, file, system) is { } why) throw new JobRefusalException(why);
        var marc = ExportProfiler.IsMarc(file);
        var ead = !marc && ExportProfiler.IsEad(file);
        if (ead) await ArchiveRulesAsync(store, dataset, system, ct);
        var cleared = await store.ClearExamplesAsync(dataset, system, ct);
        var collector = new MarcCollector(store);
        var report = marc
            ? await collector.CollectAsync(dataset, file, system, collect, manifest.Contexts, create,
                readings: manifest.Readings.Count == 0 ? null : [.. MarcKnowledge.Readings.Select(r => r.Reading), .. manifest.Readings], progress: progress, ct: ct)
            : ead ? await collector.CollectReadsAsync(dataset, EadReader.Records(file), system, collect, create, progress, ct)
            : await ExportCollector.CollectAsync(collector, dataset, file, system, collect, manifest, create, progress, ct);
        return new(marc ? "marc" : ead ? "ead" : manifest.RulesOf(system) is null ? "own" : "source", cleared, report);
    }

    /// <summary>
    /// A project's SAVED rules given what reading an archive's descriptions needs, where they lack it: the archive's contexts
    /// and the source system's entry. Nothing else of the rules changes; rules that lack nothing are not written, and a
    /// project with no saved rules is left without.
    /// </summary>
    public static async Task ArchiveRulesAsync(IAlignmentStore store, string dataset, string system, CancellationToken ct = default)
    {
        if (await store.GetProjectAsync(dataset, ct) is not { ManifestJson: not null } project) return;
        var rules = ProjectManifest.FromJson(project.ManifestJson);
        var with = EadKnowledge.AddTo(rules, system);
        if (!ReferenceEquals(with, rules)) await store.UpsertProjectAsync(project with { ManifestJson = with.ToJson(), UpdatedAt = DateTimeOffset.UtcNow }, ct);
    }

    /// <summary>
    /// Why an export cannot be read by a project's rules; null when it can. A MARC export (one file or a set of them) is read
    /// by MARC's own readings, whatever the rules, and an archive's descriptions as EAD (one file or a set) by what is known
    /// of EAD. Any other is read by the rules of its SOURCE SYSTEM where it has them (a reading a person confirmed), else by
    /// the project's one older slot, which must say which field names a record and which fields are gathered; and several
    /// files are read together as one export only where each is MARC, or each is EAD.
    /// The one test, for the collect and for whoever takes a file before a collect is asked for.
    /// </summary>
    public static string? CannotRead(ProjectManifest manifest, string file, string? system = null)
    {
        if (ExportProfiler.IsMarc(file) || ExportProfiler.IsEad(file)) return null;
        if (ExportProfiler.IsSet(file)) return "Several files are read together as one export only where each is MARC (binary MARC, or MARCXML), or each is an archive's descriptions as EAD: these are not all of one kind.";
        if (system is not null && manifest.RulesOf(system) is not null) return null;
        if (manifest.Record is null) return "The export is neither MARC nor EAD, and the project's rules do not say how to read it (which field names a record, and which fields are gathered).";
        if (manifest.Readings.Count == 0) return "The export is neither MARC nor EAD, and the project's rules have no readings: nothing says which fields to gather.";
        return null;
    }

    /// <summary>The source systems of a project as its rules name them: lower-case letters, digits and hyphens, 31 characters at most.</summary>
    public static readonly System.Text.RegularExpressions.Regex SystemName = new("^[a-z0-9][a-z0-9-]{0,30}$", System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>
    /// The further systems of a build, as the argument "more" writes them: "system=export" for each, with "|" between
    /// ("archive=x-archive.xml|slides=x-slides.exports"). A system named twice, or a part that is not so written, is refused.
    /// </summary>
    public static IReadOnlyList<(string System, string Export)> More(string? more)
    {
        var found = new List<(string, string)>();
        foreach (var part in (more ?? "").Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var at = part.IndexOf('=');
            if (at < 1 || at == part.Length - 1 || !SystemName.IsMatch(part[..at])) throw new JobRefusalException($"\"more\" names each further system as system=export, with \"|\" between: \"{part}\" is not so written.");
            if (found.Any(f => f.Item1 == part[..at])) throw new JobRefusalException($"\"more\" names the system \"{part[..at]}\" twice: the files of one system are one export (a set of them, where they are several).");
            found.Add((part[..at], part[(at + 1)..]));
        }
        return found;
    }

    /// <summary>"more", written from its parts.</summary>
    public static string? More(IEnumerable<(string System, string Export)> systems) => string.Join('|', systems.Select(x => $"{x.System}={x.Export}")) is { Length: > 0 } text ? text : null;

    /// <summary>
    /// The export a system is read from NOW: the name its output profile keeps (a file added later makes the system's export a
    /// set, and the profile is told), else the one asked for. So a build taken up again after a file was added does not read
    /// the system from the older, lesser export and clear what the added file brought.
    /// </summary>
    public static string ExportNow(ProjectManifest manifest, string system, string asked, string? exportsFolder)
    {
        if (manifest.Output.FirstOrDefault(kv => string.Equals(kv.Key, system, StringComparison.OrdinalIgnoreCase)).Value?.ExportName is not { Length: > 0 } kept || kept == asked) return asked;
        try { return File.Exists(JobFolders.Below(exportsFolder, "exports", kept)) ? kept : asked; } catch (JobRefusalException) { return asked; }
    }

    /// <summary>
    /// The files in the folder of exports that are a project's OWN: those its systems' output profiles name (a set's files and
    /// the set), where the back end named them for the project ("&lt;project&gt;-..."). A file under another name was put there
    /// by a person and is not counted the project's. For whoever removes a project: its files go with it.
    /// </summary>
    public static IReadOnlyList<string> OwnExportFiles(string dataset, ProjectManifest manifest, string? exportsFolder)
    {
        var files = new List<string>();
        if (string.IsNullOrWhiteSpace(exportsFolder)) return files;
        foreach (var name in manifest.Output.Values.Select(p => p.ExportName).Where(n => !string.IsNullOrWhiteSpace(n)).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                var path = JobFolders.Below(exportsFolder, "exports", name!);
                if (!File.Exists(path)) continue;
                files.AddRange(ExportProfiler.IsSet(path) ? [.. ExportProfiler.SetFiles(path), path] : [path]);
            }
            catch (Exception notRead) when (notRead is JobRefusalException or IOException or InvalidDataException) { }
        }
        return [.. files.Where(f => Path.GetFileName(f).StartsWith(dataset + "-", StringComparison.OrdinalIgnoreCase) && File.Exists(f)).Distinct(StringComparer.OrdinalIgnoreCase)];
    }

    /// <summary>The lines a collect ends with, for a person.</summary>
    public static IEnumerable<string> Summary(Collected done, string system, string collect)
    {
        foreach (var (context, n) in done.Report.ByContext.OrderByDescending(kv => kv.Value)) yield return $"  {context,-16} {n,7:N0} strings made";
        var r = done.Report;
        yield return $"system {system}, collect {collect}: {r.Records:N0} records read{(r.Repeated > 0 ? $" ({r.Repeated:N0} more passed over: an identifier already read)" : "")}, {r.Created:N0} strings made, " +
            $"{r.Occurrences:N0} occurrences written for {r.StringsCovered:N0} strings, {r.NamesWithIdentifier:N0} names carrying an identifier; {done.Cleared:N0} occurrences of the system cleared first";
    }
}

/// <summary>
/// The job "load-authority": one authority file loaded into the store. It runs ALONE, and the back end is in maintenance while
/// it does: a load rewrites the tables every match reads, so nothing matches or builds beside it.
/// </summary>
public sealed class LoadAuthorityOperation : IJobOperation
{
    /// <summary>The sources a load may be of, with what each is called for a person.</summary>
    public static readonly IReadOnlyDictionary<string, string> Sources = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["ulan"] = "the Getty Union List of Artist Names",
        ["aat"] = "the Getty Art & Architecture Thesaurus",
        ["tgn"] = "the Getty Thesaurus of Geographic Names",
        ["loc-names"] = "the Library of Congress names",
        ["loc-subjects"] = "the Library of Congress subject headings",
        ["loc-genreforms"] = "the Library of Congress genre/form terms",
        ["fast"] = "FAST (OCLC's subject headings)",
        ["mesh"] = "MeSH (the National Library of Medicine's subject headings)",
        ["wikidata"] = "Wikidata",
    };

    public string Kind => "load-authority";
    public string About => "Loads one authority file into the store from a download kept on the back end's machine: a Getty vocabulary, a Library of Congress file, FAST or Wikidata. It replaces what was loaded of that source before. It runs alone: it waits for every running job to end, nothing else starts until it has ended, and the back end says it is in maintenance while it runs. A large file takes hours.";
    public JobNature Nature => JobNature.Loads;
    public string RequiredRole => ProjectRole.Owner;
    public bool NeedsProject => false;
    public IReadOnlyList<string> Steps { get; } = ["load"];
    public IReadOnlyList<JobArgument> Arguments { get; } =
    [
        new("source", "string", true, $"which authority file: {string.Join(", ", Sources.Keys.Select(k => $"\"{k}\""))}"),
        new("file", "string", true, "the download to read, by its name below the back end's folder of authority files: an N-Triples file (.nt or .nt.gz) for the Getty vocabularies, the Library of Congress and Wikidata, or the folder a Getty zip was unpacked to; for FAST, the folder of its MARCXML files or one of them"),
        new("version", "string", false, "what to record as the version of the source loaded (its date of issue, usually)"),
        new("languages", "string", false, "for a Getty vocabulary: keep only the labels in these languages (and those with no language), as a list with commas (\"en,fr\"); every language when left out"),
        new("sitelinks", "string", false, "for Wikidata: the file of sitelinks to count for each item, by its name below the folder of authority files"),
    ];

    public string Doing(JsonElement arguments) =>
        arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty("source", out var s) && s.ValueKind == JsonValueKind.String && Sources.TryGetValue(s.GetString()!, out var name)
            ? $"Loading {name}" : "Loading an authority file";

    public async Task<object?> RunAsync(JobRun run, CancellationToken ct)
    {
        var source = run.Text("source")!;
        if (!Sources.ContainsKey(source)) throw new JobRefusalException($"\"{source}\" is not an authority file this back end loads (it loads: {string.Join(", ", Sources.Keys)}).");
        if (run.Store is not PostgresAlignmentStore store) throw new JobRefusalException("Authority files are loaded only into a PostgreSQL store.");
        var path = JobFolders.Below(run.Folders.Authorities, "authority files", run.Text("file")!);
        if (!File.Exists(path) && !Directory.Exists(path)) throw new JobRefusalException($"There is no \"{run.Text("file")}\" in the folder of authority files.");
        string? sitelinks = null;
        if (run.Text("sitelinks") is { } named)
        {
            if (source != "wikidata") throw new JobRefusalException("\"sitelinks\" goes with Wikidata only.");
            sitelinks = JobFolders.Below(run.Folders.Authorities, "authority files", named);
            if (!File.Exists(sitelinks)) throw new JobRefusalException($"There is no \"{named}\" in the folder of authority files.");
        }
        if (run.Text("languages") is not null && source is not ("ulan" or "aat" or "tgn")) throw new JobRefusalException("\"languages\" goes with a Getty vocabulary only.");
        var version = run.Text("version");
        // a job's lines are read elsewhere: they name a file as it was asked for, never a path of this machine
        var root = Path.GetFullPath(run.Folders.Authorities!).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var progress = new Told(line => run.Say(line.Replace(root, "", StringComparison.OrdinalIgnoreCase)));

        run.Step("load");
        run.Say($"{Sources[source]}, from {run.Text("file")}");
        switch (source)
        {
            case "ulan" or "aat" or "tgn":
            {
                var files = GettyVocabLoader.Files(path);
                if (files.Count == 0) throw new JobRefusalException("No N-Triples files (.nt or .nt.gz) there.");
                var vocabulary = source switch { "ulan" => GettyVocabulary.Ulan, "aat" => GettyVocabulary.Aat, _ => GettyVocabulary.Tgn };
                var done = await new GettyVocabLoader(store) { Languages = run.Text("languages")?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) }.LoadAsync(files, vocabulary, version, progress, ct);
                run.Say($"{done.Vocabulary}: {done.TriplesRead:N0} triples read, {done.TriplesKept:N0} used, {done.Records:N0} records in {done.Elapsed:hh\\:mm\\:ss}");
                return new { source, records = done.Records, triplesRead = done.TriplesRead, triplesUsed = done.TriplesKept, seconds = (int)done.Elapsed.TotalSeconds };
            }
            case "loc-names" or "loc-subjects" or "loc-genreforms":
            {
                var file = source switch { "loc-subjects" => LocFile.Subjects, "loc-genreforms" => LocFile.GenreForms, _ => LocFile.Names };
                var done = await new LocNamesLoader(store).LoadAsync(path, file, version, progress, ct);
                run.Say($"{Sources[source]}: {done.TriplesRead:N0} triples read, {done.TriplesKept:N0} used, {done.Records:N0} records in {done.Elapsed:hh\\:mm\\:ss}");
                return new { source, records = done.Records, triplesRead = done.TriplesRead, triplesUsed = done.TriplesKept, seconds = (int)done.Elapsed.TotalSeconds };
            }
            case "fast":
            {
                var done = await new FastLoader(store).LoadAsync(path, version, progress, ct);
                foreach (var (file, n) in done.ByFile) run.Say($"  {file,-28} {n,10:N0}");
                run.Say($"FAST: {done.Read:N0} records read, {done.Records:N0} written, {done.WithLibraryOfCongressLink:N0} of them naming a Library of Congress heading, in {done.Elapsed:hh\\:mm\\:ss}");
                return new { source, records = done.Records, recordsRead = done.Read, withLibraryOfCongressLink = done.WithLibraryOfCongressLink, seconds = (int)done.Elapsed.TotalSeconds };
            }
            case "mesh":
            {
                if (!File.Exists(path)) throw new JobRefusalException("Give the MeSH N-Triples file (mesh.nt.gz), a file.");
                var done = await new MeshLoader(store).LoadAsync(path, version, progress, ct);
                foreach (var (kind, n) in done.ByKind.OrderByDescending(x => x.Value)) run.Say($"  {kind,-28} {n,10:N0}");
                run.Say($"MeSH {done.Edition}: {done.TriplesRead:N0} triples read, {done.Records:N0} records written, {done.LeftOut:N0} supplementary records left out, in {done.Elapsed:hh\\:mm\\:ss}");
                return new { source, records = done.Records, triplesRead = done.TriplesRead, leftOut = done.LeftOut, edition = done.Edition, seconds = (int)done.Elapsed.TotalSeconds };
            }
            default:
            {
                if (!File.Exists(path)) throw new JobRefusalException("Give the Wikidata truthy N-Triples dump, a file.");
                var done = await new WikidataLoader(store).LoadAsync(path, sitelinks, version, progress, ct);
                run.Say($"Wikidata: {done.TriplesRead:N0} triples read, {done.ItemsSeen:N0} items seen, {done.Records:N0} records, {done.SitelinkRows:N0} sitelink rows in {done.Elapsed:hh\\:mm\\:ss}");
                return new { source, records = done.Records, triplesRead = done.TriplesRead, itemsSeen = done.ItemsSeen, sitelinkRows = done.SitelinkRows, seconds = (int)done.Elapsed.TotalSeconds };
            }
        }
    }

    private sealed class Told(Action<string> say) : IProgress<string>
    {
        public void Report(string value) => say(value);
    }
}

/// <summary>The job "collect": an export read into a project, its strings and the records they are found in.</summary>
public sealed class CollectOperation : IJobOperation
{
    public string Kind => "collect";
    public string About => "Reads an export into a project: the names, places and subjects its records carry become the project's strings, each with the records it is found in. A MARC export (binary or MARCXML) is read by MARC's own rules and the project's beside them; an archive's descriptions as EAD by what is known of EAD (each description, at every level, a record; the names it tags its strings); any other export by the project's own rules. What was collected of the same system before is cleared and read again; decisions already made are not touched.";
    public JobNature Nature => JobNature.Writes;
    public string RequiredRole => ProjectRole.Operator;
    public bool NeedsProject => true;
    public IReadOnlyList<string> Steps { get; } = ["collect"];
    public IReadOnlyList<JobArgument> Arguments { get; } =
    [
        new("export", "string", true, "the export file to read, by its name below the back end's folder of exports"),
        new("system", "string", false, "the source system the export is of, as the project names it; \"library\" when left out"),
        new("collect", "string", false, "a name for this reading of the export, kept with each record; the export's file name when left out"),
        new("create", "boolean", false, "make the strings the export yields that the project lacks (a first collect, or a newer export). Without it only strings the project already has gain their records, as when collecting again after a reconcile"),
    ];

    public async Task<object?> RunAsync(JobRun run, CancellationToken ct)
    {
        var dataset = run.Job.Dataset!;
        var (_, manifest, _) = await ProjectRuns.SavedAsync(run.Store, dataset, ct);
        var name = run.Text("export")!;
        var file = JobFolders.Below(run.Folders.Exports, "exports", name);
        var system = run.Text("system") ?? "library";
        var collect = run.Text("collect") ?? Path.GetFileNameWithoutExtension(file);
        run.Step("collect");
        var done = await ProjectRuns.CollectAsync(run.Store, dataset, manifest, file, system, collect, run.Flag("create"), run.Progress, ct);
        foreach (var line in ProjectRuns.Summary(done, system, collect)) run.Say(line);
        var r = done.Report;
        return new
        {
            system, collect, rules = done.Rules, cleared = done.Cleared, records = r.Records, repeated = r.Repeated, stringsMade = r.Created, occurrences = r.Occurrences,
            stringsCovered = r.StringsCovered, namesWithIdentifier = r.NamesWithIdentifier, byContext = r.ByContext,
        };
    }
}

/// <summary>The job "reconcile": a project's undecided strings decided against the authority files loaded, by the project's rules.</summary>
public sealed class ReconcileOperation : IJobOperation
{
    public string Kind => "reconcile";
    public string About => "Decides a project's undecided strings: each is matched against the authority files loaded and the project's own entities, by the project's rules, and is accepted, left for a person, or given an entity of its own. Recorded as a run, which can be looked at and taken back. On a whole library it takes hours; it can be stopped, and what it had decided by then stands.";
    public JobNature Nature => JobNature.Writes;
    public string RequiredRole => ProjectRole.Operator;
    public bool NeedsProject => true;
    public IReadOnlyList<string> Steps { get; } = ["reconcile"];
    public IReadOnlyList<JobArgument> Arguments { get; } =
    [
        new("limit", "integer", false, "decide only this many strings: a run to look at; every undecided string when left out"),
    ];

    public async Task<object?> RunAsync(JobRun run, CancellationToken ct)
    {
        var dataset = run.Job.Dataset!;
        var (_, manifest, scheme) = await ProjectRuns.SavedAsync(run.Store, dataset, ct);
        var limit = run.Number("limit") ?? 0;
        if (limit < 0) throw new JobRefusalException("\"limit\" is a number of strings: not less than nothing.");
        run.Step("reconcile");
        var sources = await ProjectRuns.SourcesAsync(run.Store, dataset, run.Say, ct);
        var done = await ProjectRuns.ReconcileAsync(run.Store, dataset, scheme, sources, manifest.ToOptions(), limit, run.Progress, null, ct);
        run.Say($"run {done.Run}: {done.Report}");
        run.Say($"time by stage: {done.Timings}");
        var r = done.Report;
        return new
        {
            run = done.Run, sources = sources.Length, considered = r.Considered, overridden = r.Overridden, matchedInStore = r.MatchedStore, accepted = r.Accepted, queued = r.Queued,
            minted = r.Minted, deferred = r.Deferred, skipped = r.Skipped, partStrings = r.Parts, reconsidered = r.Reconsidered, settled = r.Settled,
        };
    }
}

/// <summary>
/// The job "add-export": A FILE ADDED TO A BUILT PROJECT (the owner, 2026-12-23): more of a source system the project
/// already has, or a system new to it. The system is read WHOLE from its export, which for more of a system is the set of
/// its earlier files and the new one (a collect clears a system's records before it reads), and the names the project
/// lacked are made, undecided. No name is matched and no decision is touched: matching the new names is asked for after
/// ("match-new"). The system's output profile is drafted where it has none, and told the export's name either way.
/// </summary>
public sealed class AddExportOperation : IJobOperation
{
    public string Kind => "add-export";
    public string About => "Reads one source system of a project whole from its export, after a file was added to it or as a system new to the project: the records of every file of the system are read (a record whose number an earlier one had is passed over and counted), and the names, places and subjects the project did not have are made, undecided. No name is matched and no decision already made is touched. The system's output profile is drafted where it has none, and keeps the export's name either way. Asked for by the back end when a file is added to a project; \"match-new\" then decides the new names.";
    public JobNature Nature => JobNature.Writes;
    public string RequiredRole => ProjectRole.Operator;
    public bool NeedsProject => true;
    public IReadOnlyList<string> Steps { get; } = ["collect", "output-profile", "counts"];
    public IReadOnlyList<JobArgument> Arguments { get; } =
    [
        new("export", "string", true, "the system's export, by its name below the back end's folder of exports: one file, or a set of them (a file ending \".exports\" that names them, one to a line; all MARC, or all EAD)"),
        new("system", "string", false, "the source system the export is of, as the project names it; \"library\" when left out"),
        new("collect", "string", false, "a name for this reading of the export, kept with each record; today's date when left out"),
    ];

    public async Task<object?> RunAsync(JobRun run, CancellationToken ct)
    {
        var dataset = run.Job.Dataset!;
        var store = run.Store;
        var (_, manifest, _) = await ProjectRuns.SavedAsync(store, dataset, ct);
        var name = run.Text("export")!;
        var file = JobFolders.Below(run.Folders.Exports, "exports", name);
        var system = run.Text("system") ?? "library";
        var collect = run.Text("collect") ?? DateTime.Now.ToString("yyyy-MM-dd");
        var before = await store.CountsAsync(dataset, ct);
        // how many records the project held before: what was ADDED is said, not only what the system holds now (a usability run,
        // 2026-12-23: no page said which records, or how many, a late file had brought)
        var recordsBefore = (await store.StandingAsync(dataset, 1, ct)).Records;
        run.Step("collect");
        var done = await ProjectRuns.CollectAsync(store, dataset, manifest, file, system, collect, create: true, run.Progress, ct);
        foreach (var line in ProjectRuns.Summary(done, system, collect)) run.Say(line);
        if (done.Rules == "ead") run.Say("an archive's descriptions (EAD): each description, at every level, is a record, and the names it tags are its names");
        run.Step("output-profile");
        var profiled = await Output.OutputRuns.DraftForProjectAsync(store, dataset, file, system, name, run.Progress, ct);
        foreach (var line in profiled.Summary) run.Say(line);
        run.Step("counts");
        var after = await store.CountsAsync(dataset, ct);
        run.Say($"strings {after.SourceStrings:N0} ({after.SourceStrings - before.SourceStrings:N0} new, none of them decided yet); on an entity {after.Decided:N0}, as before {before.Decided:N0}");
        var recordsAdded = Math.Max(0, (await store.StandingAsync(dataset, 1, ct)).Records - recordsBefore);
        run.Say($"records new to the project: {recordsAdded:N0}");
        var r = done.Report;
        return new
        {
            recordsAdded,
            system, export = name, files = ExportProfiler.SetFiles(file).Count, rules = done.Rules, cleared = done.Cleared, records = r.Records, repeated = r.Repeated, stringsMade = r.Created,
            occurrences = r.Occurrences, profileDrafted = profiled.WasDrafted, strings = after.SourceStrings, onAnEntity = after.Decided,
        };
    }
}

/// <summary>
/// The job "match-new": THE NAMES NOT YET DECIDED, MATCHED (after a file was added to a built project). One reconcile, which
/// takes only strings with no decision, so nothing decided is touched; then each system's records are collected again from
/// the export its output profile names, for the strings the reconcile made (the parts of a name it divided). The families,
/// the house rules and the checks are not run again here: they are the project's pages, or a build.
/// </summary>
public sealed class MatchNewOperation : IJobOperation
{
    public string Kind => "match-new";
    public string About => "Decides the names of a project that have no decision yet, as after a file was added to it: one reconcile, which takes only undecided strings and touches nothing already decided, then the records of each source system are collected again from the export its output profile names, so that the strings the reconcile made have their records. Recorded as a run, which can be looked at and taken back. The families of names are not carried out again and the checks' lists are not found again.";
    public JobNature Nature => JobNature.Writes;
    public string RequiredRole => ProjectRole.Operator;
    public bool NeedsProject => true;
    public IReadOnlyList<string> Steps { get; } = ["reconcile", "collect-again", "counts"];
    public IReadOnlyList<JobArgument> Arguments { get; } = [];

    public async Task<object?> RunAsync(JobRun run, CancellationToken ct)
    {
        var dataset = run.Job.Dataset!;
        var store = run.Store;
        var (_, manifest, scheme) = await ProjectRuns.SavedAsync(store, dataset, ct);
        run.Step("reconcile");
        var sources = await ProjectRuns.SourcesAsync(store, dataset, run.Say, ct);
        var done = await ProjectRuns.ReconcileAsync(store, dataset, scheme, sources, manifest.ToOptions(), 0, run.Progress, null, ct);
        run.Say($"run {done.Run}: {done.Report}");
        run.Step("collect-again");
        var again = 0;
        foreach (var (system, profile) in manifest.Output)
        {
            if (profile.ExportName is not { Length: > 0 } name) { run.Say($"system {system}: passed over, the project does not say which export it is read from"); continue; }
            var file = JobFolders.Below(run.Folders.Exports, "exports", name);
            if (!File.Exists(file)) { run.Say($"system {system}: passed over, its export \"{name}\" is not in the folder of exports"); continue; }
            var collected = await ProjectRuns.CollectAsync(store, dataset, manifest, file, system, DateTime.Now.ToString("yyyy-MM-dd"), create: false, run.Progress, ct);
            foreach (var line in ProjectRuns.Summary(collected, system, "again")) run.Say(line);
            again++;
        }
        run.Step("counts");
        var c = await store.CountsAsync(dataset, ct);
        run.Say($"entities {c.Entities:N0}, strings {c.SourceStrings:N0} (on an entity {c.Decided:N0}, on none {c.Unresolved:N0}), runs {c.Runs:N0}");
        var r = done.Report;
        return new
        {
            run = done.Run, considered = r.Considered, matchedInStore = r.MatchedStore, accepted = r.Accepted, queued = r.Queued, minted = r.Minted, deferred = r.Deferred, skipped = r.Skipped,
            systemsCollectedAgain = again, strings = c.SourceStrings, onAnEntity = c.Decided,
        };
    }
}

/// <summary>
/// The job "build-project": a project built from an export end to end, by its own saved rules: its strings collected, what a
/// person said of its families of names read, one reconcile, the families carried out, the records collected again for the
/// strings the reconcile made, the sixth check's list, the counts. A project of which nothing has been said of its families
/// yet STOPS after the collect for a person (the owner, 2026-12-01: the families "before the reconcile"), and is taken up
/// again from the reconcile.
/// </summary>
public sealed class BuildProjectOperation : IJobOperation
{
    public string Kind => "build-project";
    public string About => "Builds a project from an export end to end, by the project's saved rules: its names are collected, what a person has said of its families of names is read, a first output profile is drafted from the export where the project has none, the names are reconciled, the families are carried out (names kept as one brought onto one entity, those kept apart divided), the records are collected again for the names the reconcile made, and the checks are made. A project of which nothing has yet been said of its families stops after the collect, for a person to say it; it is then asked for again from \"reconcile\".";
    public JobNature Nature => JobNature.Writes;
    public string RequiredRole => ProjectRole.Operator;
    public bool NeedsProject => true;
    public IReadOnlyList<string> Steps { get; } = ["collect", "output-profile", "families", "reconcile", "house-rules", "families-divide", "families-join", "families-join-again", "families-check", "work-records", "collect-again", "find-cited", "counts"];
    public IReadOnlyList<JobArgument> Arguments { get; } =
    [
        new("export", "string", true, "the export file to read, by its name below the back end's folder of exports"),
        new("system", "string", false, "the source system the export is of, as the project names it; \"library\" when left out"),
        new("collect", "string", false, "a name for this reading of the export, kept with each record; today's date when left out"),
        new("more", "string", false, "the project's further source systems, each read from an export of its own in the same build: \"system=export\" for each, with \"|\" between. Several files of ONE system are one export: a set of them (a file ending \".exports\" that names them, one to a line)"),
        new("families", "string", false, "\"kept\" (the default): what a person has said of the project's families of names is carried out, and a project of which nothing has been said stops after the collect for a person. \"none\": build without the families"),
        new("from", "string", false, "take the build up again from this step, passing over those before it: \"reconcile\" after the families have been said, or the step a build failed at"),
    ];

    public async Task<object?> RunAsync(JobRun run, CancellationToken ct)
    {
        var dataset = run.Job.Dataset!;
        var store = run.Store;
        var (_, manifest, scheme) = await ProjectRuns.SavedAsync(store, dataset, ct);
        var name = run.Text("export")!;
        var file = JobFolders.Below(run.Folders.Exports, "exports", name);
        if (!File.Exists(file)) throw new JobRefusalException("There is no such export file.");
        var system = run.Text("system") ?? "library";
        var collect = run.Text("collect") ?? DateTime.Now.ToString("yyyy-MM-dd");
        var families = run.Text("families") ?? "kept";
        if (families is not ("kept" or "none")) throw new JobRefusalException("\"families\" is \"kept\" or \"none\".");
        var withFamilies = families == "kept";
        var steps = Steps.Where(s => withFamilies || s is not ("families" or "house-rules" or "families-divide" or "families-join" or "families-join-again" or "families-check")).ToList();
        var from = run.Text("from");
        if (from is not null && !steps.Contains(from)) throw new JobRefusalException($"No step \"{from}\": the steps are {string.Join(", ", steps)}.");
        // every system of the build and the export it is read from: the first as asked, then those of "more"
        var systems = new List<(string System, string Name, string File)> { (system, name, file) };
        foreach (var (further, export) in ProjectRuns.More(run.Text("more")))
        {
            if (string.Equals(further, system, StringComparison.OrdinalIgnoreCase)) throw new JobRefusalException($"\"more\" names the system \"{further}\", which \"export\" is already read as.");
            var path = JobFolders.Below(run.Folders.Exports, "exports", export);
            if (!File.Exists(path)) throw new JobRefusalException($"There is no such export file for the system \"{further}\".");
            systems.Add((further, export, path));
        }
        // an export of MARC names its makers in fields MARC knows; the check of cited books is for those
        var marc = systems.Any(x => ExportProfiler.IsMarc(x.File));

        // a step's own lines, some of which the terminal began with an empty line
        void Say(string text) { foreach (var line in text.Split('\n')) if (line.Trim().Length > 0) run.Say(line.TrimEnd('\r')); }
        var passing = from is not null;
        bool Begin(string step)
        {
            ct.ThrowIfCancellationRequested();
            if (!steps.Contains(step)) return false;
            if (passing && step != from) return false;
            passing = false;
            run.Step(step);
            return true;
        }

        object? collected = null, reconciled = null, byWork = null, housed = null, divided = null, joined = null, checkedNow = null, collectedAgain = null, cited = null;
        // a collect's figures; of several systems, their sums, with each system's own beside
        static object Of(IReadOnlyList<(string System, ProjectRuns.Collected Done)> all) => new
        {
            rules = all[0].Done.Rules, cleared = all.Sum(x => x.Done.Cleared), records = all.Sum(x => x.Done.Report.Records), repeated = all.Sum(x => x.Done.Report.Repeated),
            stringsMade = all.Sum(x => x.Done.Report.Created), occurrences = all.Sum(x => x.Done.Report.Occurrences),
            // a string two systems both name is counted for each: the sum is of strings in a system, not of the project's strings
            stringsCovered = all.Sum(x => x.Done.Report.StringsCovered),
            systems = all.Select(x => new { system = x.System, rules = x.Done.Rules, records = x.Done.Report.Records, repeated = x.Done.Report.Repeated, stringsMade = x.Done.Report.Created }).ToList(),
        };
        // a build taken up again reads each system from the export it has NOW (a file added since makes it a set)
        (string System, string Name, string File) Now((string System, string Name, string File) x)
        {
            var now = ProjectRuns.ExportNow(manifest, x.System, x.Name, run.Folders.Exports);
            return now == x.Name ? x : (x.System, now, JobFolders.Below(run.Folders.Exports, "exports", now));
        }

        if (Begin("collect"))
        {
            var all = new List<(string, ProjectRuns.Collected)>();
            foreach (var x in systems)
            {
                var done = await ProjectRuns.CollectAsync(store, dataset, manifest, x.File, x.System, collect, create: true, run.Progress, ct);
                foreach (var line in ProjectRuns.Summary(done, x.System, collect)) Say(line);
                all.Add((x.System, done));
            }
            collected = Of(all);
            // the collect of an archive's descriptions gives the saved rules its contexts: what follows reads the rules as they now stand
            if (all.Any(x => x.Item2.Rules == "ead")) (_, manifest, scheme) = await ProjectRuns.SavedAsync(store, dataset, ct);
        }
        object? profiled = null;
        if (Begin("output-profile"))
        {
            // the project's first output profile, drafted from the export it was built from (the owner, 2026-12-23), and the
            // export's name kept with it for the writing; a profile the project already has is a person's work and stays.
            // One for each system: each is written from its own export
            foreach (var x in systems)
            {
                var done = await Output.OutputRuns.DraftForProjectAsync(store, dataset, x.File, x.System, x.Name, run.Progress, ct);
                foreach (var line in done.Summary) Say(line);
                profiled ??= new { drafted = done.WasDrafted, system = done.System, rows = done.Rows, undecided = done.Undecided };
            }
            // the rules as they now stand, with the profile: what follows reads them, and must not save an older copy over it
            (_, manifest, scheme) = await ProjectRuns.SavedAsync(store, dataset, ct);
        }
        if (Begin("families"))
        {
            var kept = manifest.Families.Count(f => !f.Left);
            if (kept == 0)
            {
                Say("Nothing has been said of this project's families of names yet: the build stops here for a person. When the families that matter are kept, ask for the build again from \"reconcile\" (or with families \"none\", to build without).");
                return new { completed = false, waitingFor = "families", next = "reconcile", collect = collected, outputProfile = profiled };
            }
            Say($"{kept} families kept ({manifest.Families.Sum(f => f.Things.Count)} things of several names, {manifest.Families.Sum(f => f.Relations?.Count ?? 0)} relations); {manifest.Families.Count(f => f.Left)} left.");
        }
        IAuthoritySource[]? sources = null;
        async Task<IAuthoritySource[]> SourcesAsync() => sources ??= await ProjectRuns.SourcesAsync(store, dataset, Say, ct);
        if (Begin("reconcile"))
        {
            var done = await ProjectRuns.ReconcileAsync(store, dataset, scheme, await SourcesAsync(), manifest.ToOptions(), 0, run.Progress, null, ct);
            Say($"run {done.Run}: {done.Report}");
            Say($"time by stage: {done.Timings}");
            var r = done.Report;
            reconciled = new { run = done.Run, considered = r.Considered, matchedInStore = r.MatchedStore, accepted = r.Accepted, queued = r.Queued, minted = r.Minted, deferred = r.Deferred, skipped = r.Skipped };
        }
        if (Begin("house-rules"))
        {
            if (manifest.Houses.Count == 0) Say("The project has no house rules.");
            else
            {
                var outcomes = await FamilyRuns.HouseRulesAsync(store, dataset, manifest, new Reconciler(store, scheme, await SourcesAsync(), manifest.ToOptions()), apply: true, Say, ct);
                housed = new { strings = outcomes.Count, recordsDecided = outcomes.Sum(o => o.Decided) };
            }
        }
        if (Begin("families-divide"))
        {
            var reconciler = new Reconciler(store, scheme, await SourcesAsync(), manifest.ToOptions());
            var done = await FamilyRuns.DivideAsync(store, dataset, manifest, scheme, reconciler, null, apply: true, Say, ct);
            divided = new { identifiersMoved = done?.Identifiers ?? 0, entitiesMade = done?.Made ?? 0, stringsFollowed = done?.Strings ?? 0, decidedAgain = done?.Reopened ?? 0 };
        }
        foreach (var step in new[] { "families-join", "families-join-again" })
            if (Begin(step))
            {
                // the second pass: the divide's strings, decided again, and the names the first join freed may now follow their thing
                var done = await FamilyRuns.JoinAsync(store, dataset, manifest, scheme, new Reconciler(store, scheme, [], manifest.ToOptions()), null, apply: true, Say, ct);
                var now = (Merged: done?.Merged ?? 0, Moved: done?.Moved ?? 0, Decided: done?.Decided ?? 0);
                joined = joined is ValueTuple<int, int, int> before ? (before.Item1 + now.Merged, before.Item2 + now.Moved, before.Item3 + now.Decided) : (now.Merged, now.Moved, now.Decided);
            }
        if (joined is ValueTuple<int, int, int> j) joined = new { entitiesMerged = j.Item1, stringsMoved = j.Item2, stringsDecided = j.Item3 };
        if (Begin("families-check"))
        {
            var checks = await FamilyCheck.RunAsync(store, dataset, manifest, ct);
            var (join, decide, part) = FamilyRuns.CheckSummary(checks, Say);
            checkedNow = new { toJoin = join, toDecide = decide, toPart = part };
        }
        if (Begin("work-records"))
        {
            if (manifest.ByWorkRecord.Count == 0) Say("The project does not ask for names to be decided by a work's record.");
            else
            {
                var rule = new WorkRule(store, new Reconciler(store, scheme, [], manifest.ToOptions()));
                int names = 0, whole = 0, records = 0;
                foreach (var field in manifest.ByWorkRecord)
                    foreach (var o in (await rule.RunAsync(dataset, field, apply: true, null, ct)).Where(o => o.Applied > 0)) { names++; if (o.Whole) whole++; records += o.Applied; }
                Say($"Decided by a work's record: {names:N0} names ({whole:N0} whole, {names - whole:N0} for some of their records), {records:N0} records. They are listed among the checks, to be read and taken back where wrong.");
                byWork = new { names, whole, records };
            }
        }
        if (Begin("collect-again"))
        {
            var all = new List<(string, ProjectRuns.Collected)>();
            foreach (var x in systems.Select(Now))
            {
                var done = await ProjectRuns.CollectAsync(store, dataset, manifest, x.File, x.System, collect, create: false, run.Progress, ct);
                foreach (var line in ProjectRuns.Summary(done, x.System, collect)) Say(line);
                all.Add((x.System, done));
            }
            collectedAgain = Of(all);
        }
        if (Begin("find-cited"))
        {
            // an export read by a project's own rules has no field known to name the makers: the check is passed over for it
            if (!marc) Say("Passed over: no export of the project is MARC, whose fields say who made an item.");
            else
            {
                var done = await FamilyRuns.FindCitedAsync(store, dataset, new Reconciler(store, scheme, await SourcesAsync(), manifest.ToOptions()), ["person"], run.Progress, ct);
                Say($"{done.Rows:N0} rows found for {done.Strings:N0} strings; {done.Written:N0} written (a row a reviewer dismissed is kept as it was)");
                cited = new { rows = done.Rows, strings = done.Strings, written = done.Written };
            }
        }
        object? counts = null;
        if (Begin("counts"))
        {
            var c = await store.CountsAsync(dataset, ct);
            Say($"entities {c.Entities:N0}, strings {c.SourceStrings:N0} (on an entity {c.Decided:N0}, on none {c.Unresolved:N0}), runs {c.Runs:N0}");
            counts = new { entities = c.Entities, strings = c.SourceStrings, onAnEntity = c.Decided, onNone = c.Unresolved, runs = c.Runs };
        }
        return new
        {
            completed = true, waitingFor = (string?)null, next = (string?)null, collect = collected, outputProfile = profiled, reconcile = reconciled,
            byWorkRecord = byWork,
            families = withFamilies ? new { houseRules = housed, divide = divided, join = joined, check = checkedNow } : null,
            collectAgain = collectedAgain, cited, counts,
        };
    }
}
