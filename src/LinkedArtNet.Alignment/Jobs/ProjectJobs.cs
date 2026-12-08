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
    /// <param name="Rules">"marc" (MARC's own readings) or "own" (the project's own rules, for an export that is not MARC).</param>
    /// <param name="Cleared">Occurrences of the system removed before it was read again.</param>
    public sealed record Collected(string Rules, int Cleared, MarcCollector.Report Report);

    /// <summary>
    /// One collect of an export: the system's occurrences are cleared and the export read again. A MARC export (binary or
    /// MARCXML) is read by MARC's readings and the project's own beside them; any other by the project's own rules, which
    /// must then say which field names a record.
    /// </summary>
    /// <param name="create">Make the strings the export yields that the store lacks; without it only known strings gain their records, as when collecting again after a reconcile.</param>
    public static async Task<Collected> CollectAsync(IAlignmentStore store, string dataset, ProjectManifest manifest, string file, string system, string collect, bool create,
        IProgress<string>? progress = null, CancellationToken ct = default)
    {
        if (!File.Exists(file)) throw new JobRefusalException("There is no such export file.");
        var marc = ExportProfiler.IsMarc(file);
        if (!marc && manifest.Record is null) throw new JobRefusalException("The export is not MARC, and the project's rules do not say how to read it (which field names a record, and which fields are gathered).");
        if (!marc && manifest.Readings.Count == 0) throw new JobRefusalException("The export is not MARC, and the project's rules have no readings: nothing says which fields to gather.");
        var cleared = await store.ClearExamplesAsync(dataset, system, ct);
        var collector = new MarcCollector(store);
        var report = marc
            ? await collector.CollectAsync(dataset, file, system, collect, manifest.Contexts, create,
                readings: manifest.Readings.Count == 0 ? null : [.. MarcKnowledge.Readings.Select(r => r.Reading), .. manifest.Readings], progress: progress, ct: ct)
            : await ExportCollector.CollectAsync(collector, dataset, file, system, collect, manifest, create, progress, ct);
        return new(marc ? "marc" : "own", cleared, report);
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
    public string About => "Reads an export into a project: the names, places and subjects its records carry become the project's strings, each with the records it is found in. A MARC export (binary or MARCXML) is read by MARC's own rules and the project's beside them; any other export by the project's own rules. What was collected of the same system before is cleared and read again; decisions already made are not touched.";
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
