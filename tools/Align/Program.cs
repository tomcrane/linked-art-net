// The alignment toolkit's command line (design doc 10). Step 2 scope: the store and its importers.
//
//   dotnet run --project tools/Align -- init                                   create or upgrade the schema
//   dotnet run --project tools/Align -- stats [--dataset pmc]                  counts
//   dotnet run --project tools/Align -- evaluate --string <id>                 what the rules make of one string today, every candidate and its reason; writes nothing
//   dotnet run --project tools/Align -- import-legacy [--dataset pmc] [--base ...] [--reuse-by-equivalent] [--only-referenced] [--version legacy]
//                                                                              the owner's earlier authorities and source_string_map tables; the two
//                                                                              flags are for a second copy of them with its own identifiers
//
//   dotnet run --project tools/Align -- load-getty <file.nt[.gz] | directory>... --vocab ulan|aat|tgn [--version 2026-10]
//                                                                              a Getty full N-Triples download into the local authority index
//   dotnet run --project tools/Align -- load-loc <names.madsrdf.nt.gz> [--version 2026-10]
//   dotnet run --project tools/Align -- load-mesh <mesh.nt.gz> [--dry-run] [--version 2027]     MeSH descriptors and qualifiers (NLM); --dry-run reads and writes nothing
//   dotnet run --project tools/Align -- load-wikidata <latest-truthy.nt.gz> [--sitelinks <wb_items_per_site.sql.gz>] [--version 2026-10]
//                                                                              the LC Name Authority File (MADS/RDF N-Triples bulk download) into the local index
//   dotnet run --project tools/Align -- reconcile [--dataset pmc] [--limit n] [--accept 0.9] [--review 0.6] [--no-single-source] [--no-unique-exact] [--no-mint] [--verbose | --candidates]
//                                                                              decide undecided strings from overrides, the store and the local indexes;
//                                                                              --verbose prints a line per string, --candidates the top candidates too
//   dotnet run --project tools/Align -- load-loc-citations <names.madsrdf.nt.gz> [--dataset pmc]   the "found in" citations of the dataset's LoC candidates, from the bulk file
//   dotnet run --project tools/Align -- find-cited [--context persauthorfull]      the sixth check's list made again (after a load of citations, or a reconcile)
//   dotnet run --project tools/Align -- citations-report [--context persauthorfull,corpauthor] [--out reports]   measure: candidates whose LoC citations cite a record of the string, against what was decided
//   dotnet run --project tools/Align -- collect-archive --authorities <authorities.xml> [--descriptions <descriptions.xml>] [--collect name]   a DScribe archive's names and the records they stand in
//   dotnet run --project tools/Align -- profile-export --file <export> [--out reports]   what an export is: format, records, every field with counts, shapes, separators, identifiers and samples; no store needed
//   dotnet run --project tools/Align -- advise-export --file <export> [--calls 4] [--first <answer.json>] [--compose-only] [--out reports]   two models read the export's profile by turns until they agree; PAID CALLS (at most --calls) unless --compose-only
//   dotnet run --project tools/Align -- preview [--context c1,c2] [--out reports]    what a reconcile would do with the strings not yet decided; writes a CSV, decides nothing
//   dotnet run --project tools/Align -- shadow [--dataset pmc] [--method imported] [--context c] [--limit n | --sample n] [--out reports] [--all]
//                                                                              re-judge old decisions from scratch and compare; writes a CSV, decides nothing
//   dotnet run --project tools/Align -- audit [--dataset pmc] [--out reports]  check entities with ULAN ids against the local ULAN index; writes a CSV
//
// Connection strings come from the environment, never from arguments or files in the repository:
//   LINKEDART_PG         the store (e.g. "Host=localhost;Database=linkedart;Username=...;Password=...")
//   LINKEDART_LEGACY_PG  the earlier PMC database, for import-legacy

using LinkedArtNet.Alignment;
using LinkedArtNet.Alignment.Authorities;
using LinkedArtNet.Alignment.Import;
using LinkedArtNet.Alignment.Reconciliation;
using LinkedArtNet.Alignment.Store;
using Npgsql;

if (args.Length == 0 || args[0] is "-h" or "--help") { Usage(); return 0; }

string? Option(string name) { var i = Array.IndexOf(args, name); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
var dataset = Option("--dataset") ?? "pmc";
var scheme = Option("--base") is { } b ? new IdentifierScheme(b) : IdentifierScheme.Pmc;

if (args.Length > 0 && args[0] == "profile-export")
{
    // "what do we actually have here": an export described without being told what it is; reads the file only, needs no store
    var file = Option("--file") ?? throw new ArgumentException("--file <export> is required");
    var outDir = Option("--out") ?? "reports";
    var profile = LinkedArtNet.Alignment.Import.ExportProfiler.Profile(file, new Progress<string>(m => Console.Error.WriteLine($"  {m}")));
    Directory.CreateDirectory(outDir);
    var stem = Path.Combine(outDir, "profile-" + Path.GetFileNameWithoutExtension(file).Replace(' ', '-'));
    File.WriteAllText(stem + ".txt", profile.ToText());
    File.WriteAllText(stem + ".json", System.Text.Json.JsonSerializer.Serialize(profile, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
    Console.WriteLine($"{profile.Format}: {profile.Records:N0} records, {profile.Fields.Count:N0} fields" + (profile.RecordElement is null ? "" : $"; a record is <{profile.RecordElement}>"));
    foreach (var n in profile.Notes) Console.WriteLine($"  note: {n}");
    Console.WriteLine($"written: {stem}.txt and .json");
    // what to gather, proposed from the profile: by MARC's rules for MARC; otherwise the fields worth a look
    var proposal = LinkedArtNet.Alignment.Import.ExportProposer.Propose(profile);
    var proposed = Path.Combine(outDir, "proposal-" + Path.GetFileNameWithoutExtension(file).Replace(' ', '-') + ".txt");
    File.WriteAllText(proposed, proposal.ToText());
    Console.WriteLine($"proposal: {proposal.Readings.Count} readings into {proposal.Contexts.Count} contexts; {proposal.ForAPerson.Count} fields for a person to say; {proposal.NotRead.Count} not read; written: {proposed}");
    return 0;
}

if (args.Length > 0 && args[0] == "advise-export")
{
    // a model's reading of an export's profile: which fields to gather and how each is written. ONE PAID CALL each time it is
    // run without --compose-only, which writes the message and the schema and asks no one. Needs no store
    var file = Option("--file") ?? throw new ArgumentException("--file <export> is required");
    var outDir = Option("--out") ?? "reports";
    var model = Option("--model") ?? Align.ExportAdviser.DefaultModel;
    var profile = LinkedArtNet.Alignment.Import.ExportProfiler.Profile(file, new Progress<string>(m => Console.Error.WriteLine($"  {m}")));
    Directory.CreateDirectory(outDir);
    var stem = Path.Combine(outDir, "advice-" + Path.GetFileNameWithoutExtension(file).Replace(' ', '-'));
    var message = LinkedArtNet.Alignment.Import.ExportAdvice.Compose(profile);
    File.WriteAllText(stem + "-message.txt", LinkedArtNet.Alignment.Import.ExportAdvice.Instructions + "\n\n----\n\n" + message);
    if (args.Contains("--compose-only")) { Console.WriteLine($"the message ({message.Length:N0} characters) written: {stem}-message.txt; no one was asked"); return 0; }
    Align.ExportAdviser.LoadEnv();
    if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY"))) { Console.Error.WriteLine("No ANTHROPIC_API_KEY (deploy/workbench/.env serves)."); return 2; }
    // one model answers, the other checks it, and so by turns until two answers running agree in what software would act on, or
    // the calls allowed are spent (the owner, 2026-12-03: "so much will rest on it ... possibly more (within limits) until they
    // reach agreement"). --first takes an answer already paid for as the first, and begins with its check
    var calls = int.TryParse(Option("--calls"), out var most) ? Math.Clamp(most, 1, 6) : 4;
    LinkedArtNet.Alignment.Import.ExportAdvice? last = null; string? lastJson = null;
    if (Option("--first") is { } firstPath)
    {
        lastJson = File.ReadAllText(firstPath);
        last = LinkedArtNet.Alignment.Import.ExportAdvice.Parse(lastJson, Option("--first-model") ?? model);
        model = Align.ExportAdviser.Other(last.Model);
        Console.WriteLine($"1: {last.Model} (taken from {firstPath}): {last.Gather.Count} fields to gather");
    }
    var spent = 0.0; var agreed = false;
    for (var n = last is null ? 1 : 2; n <= calls && !agreed; n++, model = Align.ExportAdviser.Other(model))
    {
        Console.Error.WriteLine($"  call {n} of at most {calls}: asking {model}{(last is null ? "" : $" to check {last.Model}")} ...");
        var (advice, failed, raw) = await Align.ExportAdviser.AskAsync(profile, model, lastJson);
        File.WriteAllText($"{stem}-{n}-{model}.json", raw);
        if (advice is null) { Console.Error.WriteLine(failed); return 1; }
        File.WriteAllText($"{stem}-{n}-{model}.txt", advice.ToText());
        spent += Align.ExportAdviser.Dollars(advice) ?? 0;
        Console.WriteLine($"{n}: {model}: {advice.Gather.Count} fields to gather, {advice.Changes.Count} changes said; {advice.InputTokens:N0} tokens in, {advice.OutputTokens:N0} out, {advice.Seconds} s");
        if (last is not null)
        {
            var differences = advice.Differences(last);
            agreed = differences.Count == 0;
            foreach (var d in differences) Console.WriteLine($"     differs: {d}");
            foreach (var c in advice.Changes) Console.WriteLine($"     its reason: {c}");
        }
        last = advice; lastJson = raw;
    }
    File.WriteAllText(stem + ".json", lastJson!);
    File.WriteAllText(stem + ".txt", last!.ToText());
    Console.WriteLine(agreed ? $"AGREED: the last two answers would have software do the same. The answer that stands: {stem}.txt" : $"NOT AGREED within {calls} calls: the last answer is in {stem}.txt, for a person to settle with the differences above.");
    Console.WriteLine($"about ${spent:0.00} spent in these calls");
    return agreed ? 0 : 4;
}

if (args.Length > 0 && args[0] == "rules-from-advice")
{
    // the helper's answer for an export (advise-export's .json) made into the rules a project of it would be built by, for a person
    // to read, mend and confirm: nothing is asked of anyone and nothing is built; needs no store
    var file = Option("--file") ?? throw new ArgumentException("--file <export> is required");
    var advicePath = Option("--advice") ?? throw new ArgumentException("--advice <the answer's .json> is required");
    var outPath = Option("--out") ?? Path.Combine(Path.GetDirectoryName(Path.GetFullPath(advicePath))!, "rules-" + Path.GetFileNameWithoutExtension(file).Replace(' ', '-') + ".json");
    var profile = LinkedArtNet.Alignment.Import.ExportProfiler.Profile(file, new Progress<string>(m => Console.Error.WriteLine($"  {m}")));
    var (rules, notes) = LinkedArtNet.Alignment.Import.ExportAdvice.Parse(File.ReadAllText(advicePath), "saved").ToRules(profile);
    File.WriteAllText(outPath, rules.ToJson());
    Console.WriteLine($"rules for {Path.GetFileName(file)}: a record is named by {rules.Record!.Id}; {rules.Readings.Count} fields gathered into {rules.Contexts.Count} contexts: {string.Join(", ", rules.Readings.Select(r => r.From))}");
    foreach (var n in notes) Console.WriteLine($"  TO READ: {n}");
    Console.WriteLine($"written: {outPath}   (a person reads and mends it; then: build-project --export <file> --rules <this file>)");
    return 0;
}

if (args.Length > 0 && args[0] == "job")
{
    // WORK HANDED TO THE BACK END (the API split, 2026-12-08): asked for through its API as any client asks, taken in turn by its
    // runner (which keeps "no build beside a load"), and followed here by its lines. Needs no store: the back end has it.
    //   job kinds                                              the kinds of job the back end does, with their arguments
    //   job ask --kind K [--dataset X] [--arg name=value]... [--follow]
    //   job show <id> | job follow <id> | job stop <id> | job list [--dataset X] [--state s]
    // LINKEDART_API is the back end's address, LINKEDART_API_KEY this client's key (never on the line), and the person asked
    // for is --as <login> or LINKEDART_API_AS.
    var address = Environment.GetEnvironmentVariable("LINKEDART_API");
    var key = Environment.GetEnvironmentVariable("LINKEDART_API_KEY");
    if (string.IsNullOrWhiteSpace(address) || string.IsNullOrWhiteSpace(key)) { Console.Error.WriteLine("Set LINKEDART_API to the back end's address and LINKEDART_API_KEY to this client's key."); return 2; }
    var who = Option("--as") ?? Environment.GetEnvironmentVariable("LINKEDART_API_AS");
    var verb = args.Length > 1 ? args[1] : "";
    if (string.IsNullOrWhiteSpace(who) && verb != "kinds") { Console.Error.WriteLine("Say whose work it is: --as <login>, or set LINKEDART_API_AS."); return 2; }
    var api = LinkedArtNet.Alignment.Client.AlignmentClient.Create(address, key);
    string? Id() => args.Length > 2 && !args[2].StartsWith("--", StringComparison.Ordinal) ? args[2] : null;
    static string Line(LinkedArtNet.Alignment.Client.Job j) =>
        $"{j.Id}  {j.State,-11} {j.Kind}{(j.Project is null ? "" : " of " + j.Project)}, asked by {j.AskedBy} {j.AskedAt.ToLocalTime():yyyy-MM-dd HH:mm:ss}{(j.Step is null ? "" : $"; step \"{j.Step}\"{(j.Progress?.StepNumber is { } sn ? $" ({sn} of {j.Progress.StepCount})" : "")}")}; {j.Lines:N0} lines{Progress(j)}{(j.Error is null ? "" : "; " + j.Error)}";
    // how far a running job has got and when it is expected to end, where the back end can say
    static string Progress(LinkedArtNet.Alignment.Client.Job j)
    {
        var text = "";
        if (j.Progress is { Done: { } done } p)
            text += $"; {done:N0}{(p.Total is { } total and > 0 ? $" of {total:N0} ({100.0 * done / total:0}%)" : "")}{(p.Unit is null ? "" : " " + p.Unit)}{(p.PerSecond is { } rate ? $", {rate:#,0.#} a second" : "")}";
        if (j.Estimate is { } e)
        {
            if (e.End is { } end) text += $"; expected to end about {end.ToLocalTime():HH:mm:ss}{(end.ToLocalTime().Date != DateTime.Now.Date ? end.ToLocalTime().ToString(" 'on' d MMM") : "")} (by {e.Basis})";
            else if (e.StepEnd is { } stepEnd) text += $"; this step expected to end about {stepEnd.ToLocalTime():HH:mm:ss} (by {e.Basis})";
            else if (e.TypicalSeconds is { } typical) text += $"; jobs like it have taken about {TimeSpan.FromSeconds(typical):hh\\:mm\\:ss}";
        }
        return text;
    }
    async Task<int> FollowAsync(string id)
    {
        var seen = 0;
        while (true)
        {
            var job = await api.JobAsync(who!, id);
            foreach (var line in await api.LinesAsync(who!, id, seen))
            {
                Console.WriteLine(line.Step is null ? $"  {line.At.ToLocalTime():HH:mm:ss} {line.Text}" : $"{line.At.ToLocalTime():HH:mm:ss} STEP {line.Step}");
                seen = line.Number;
            }
            if (job.Ended && seen >= job.Lines)
            {
                Console.WriteLine(Line(job));
                if (job.Result is { } result) Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(result, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
                return job.State == "done" ? 0 : 1;
            }
            await Task.Delay(1000);
        }
    }
    try
    {
        switch (verb)
        {
            case "kinds":
                foreach (var kind in await api.JobKindsAsync())
                {
                    Console.WriteLine($"{kind.Kind}   ({kind.Nature}; needs the role \"{kind.Role}\"{(kind.NeedsProject ? "; of a project" : "")}; steps: {string.Join(", ", kind.Steps)})");
                    Console.WriteLine($"  {kind.About}");
                    foreach (var a in kind.Arguments) Console.WriteLine($"    {a.Name,-10} {a.Type,-8} {(a.Required ? "needed  " : "optional")} {a.About}");
                }
                return 0;
            case "ask":
            {
                if (Option("--kind") is not { } kind) { Console.Error.WriteLine("Give --kind <a kind of job> (job kinds lists them)."); return 2; }
                var given = new Dictionary<string, object>(StringComparer.Ordinal);
                for (var i = 2; i < args.Length - 1; i++)
                    if (args[i] == "--arg" && args[i + 1].Split('=', 2) is { Length: 2 } pair)
                        given[pair[0]] = pair[1] is "true" or "false" ? pair[1] == "true" : int.TryParse(pair[1], out var number) && pair[1].All(char.IsAsciiDigit) ? number : pair[1];
                var asked = await api.AskAsync(who!, new(kind, Option("--dataset"), System.Text.Json.JsonSerializer.SerializeToElement(given)));
                Console.WriteLine(Line(asked));
                return args.Contains("--follow") ? await FollowAsync(asked.Id) : 0;
            }
            case "show" when Id() is { } id: Console.WriteLine(Line(await api.JobAsync(who!, id))); return 0;
            case "follow" when Id() is { } id: return await FollowAsync(id);
            case "stop" when Id() is { } id: Console.WriteLine(Line(await api.StopAsync(who!, id))); return 0;
            case "list":
                foreach (var job in (await api.JobsAsync(who!, Option("--dataset"), Option("--state"))).Items) Console.WriteLine(Line(job));
                return 0;
            default:
                Console.Error.WriteLine("job kinds | job ask --kind K [--dataset X] [--arg name=value]... [--follow] | job show <id> | job follow <id> | job stop <id> | job list [--dataset X] [--state s]");
                return 2;
        }
    }
    catch (LinkedArtNet.Alignment.Client.AlignmentApiException said) { Console.Error.WriteLine(said.Unreachable ? $"{said.Message} ({address})" : $"The back end says ({(int)said.Status}): {said.Message}"); return said.Unreachable ? 3 : 1; }
}

var connection = Environment.GetEnvironmentVariable("LINKEDART_PG");
if (string.IsNullOrWhiteSpace(connection)) { Console.Error.WriteLine("Set LINKEDART_PG to the store's connection string."); return 2; }
await using var store = new PostgresAlignmentStore(connection);
store.SlowLookupReported = m => Console.Error.WriteLine("  " + m);
// a project's entities are minted under the project's own address: its saved one where none is given, and for a project other than
// the first none is assumed (two projects in one store that minted under one address would take each other's entities for their own)
if (Option("--base") is null && args[0] is not ("init" or "stats" or "vacuum" or "make-training" or "load-mesh" or "load-getty" or "load-loc" or "load-wikidata" or "load-loc-citations" or "date-loc-through-wikidata"))
{
    Project? saved = null;
    try { saved = await store.GetProjectAsync(dataset); } catch (Npgsql.PostgresException) { }
    if (saved is not null) scheme = ProjectManifest.FromJson(saved.ManifestJson).Scheme(saved.IdentifierBase);
    else if (dataset != "pmc") { Console.Error.WriteLine($"Project {dataset} is not in the store yet: give --base <the address its entities are minted under> the first time (manifest --use-default --dataset {dataset} --base ... makes it)."); return 2; }
}
// an address given on the line is still shaped by the project's own rules where it has saved them (build-project gives --base to
// every step: without this a project's "addresses" held only for a step run by hand)
else if (Option("--base") is { } given && args[0] is not ("init" or "stats" or "vacuum" or "make-training" or "load-mesh" or "load-getty" or "load-loc" or "load-wikidata" or "load-loc-citations" or "date-loc-through-wikidata"))
{
    try { if (await store.GetProjectAsync(dataset) is { ManifestJson: not null } saved) scheme = ProjectManifest.FromJson(saved.ManifestJson).Scheme(given); } catch (Npgsql.PostgresException) { }
}

switch (args[0])
{
    case "init":
        await store.InitialiseAsync();
        Console.WriteLine("Schema is current.");
        return 0;

    // write-entities --dataset X --out <folder> [--limit N]: the project's entities as Linked Art documents, one file each under
    // the folder by the entity's address (person/abc12345.json). Reads the store; writes nothing to it. Step 4's first kind of
    // document (the records' documents come from the export read again).
    case "write-entities":
    {
        await store.InitialiseAsync();
        if (await store.GetProjectAsync(dataset) is not { } project) { Console.Error.WriteLine($"No project {dataset}."); return 2; }
        if (Option("--out") is not { } folder) { Console.Error.WriteLine("Give --out <folder>: where the documents are written."); return 2; }
        var progress = new Progress<string>(m => Console.Error.WriteLine($"  {m}"));
        // --entities named: only the entities the records written into this folder named (and those their documents point at);
        // "all": every entity of the project. A use for discovery wants the first (the owner, 2026-12-05). --no-waiting: do not
        // say in a document that its entity waits for a person. The relations a person kept of the families are always said.
        // The run itself is the library's (OutputRuns), which a job of the back end calls too.
        var which = Option("--entities") ?? (Option("--use") == "discovery" ? "named" : "all");
        try
        {
            var written = await LinkedArtNet.Alignment.Output.OutputRuns.WriteEntitiesAsync(store, project, folder, which, !args.Contains("--no-waiting"), int.TryParse(Option("--limit"), out var most) ? most : null, progress);
            foreach (var line in written.Summary) Console.WriteLine(line);
            return 0;
        }
        catch (LinkedArtNet.Alignment.Jobs.JobRefusalException refused) { Console.Error.WriteLine(refused.Message); return 2; }
    }

    // keep-output --dataset X --folder <output folder> --keep <folder of versions> [--note "..."]: A KEPT VERSION of the output:
    // a file with a mark for every document of the folder and what the writers recorded of their runs; refused when a run in
    // the folder was of a part only (a look). The folder itself is not copied. Reads only.
    // compare-output --from <version file> --to <version file> [--dataset X]: what was added, gone and changed between two
    // kept versions, and which entities gained their first identifier; with --dataset, what the store says became of those gone.
    // make-training --folder training [--ordinary 400] [--seed 1894]: the training catalogue's files (docs/20) made from the
    // sources and lessons in the folder: library.marcxml and key.json. Reads no store; the same seed makes the same files.
    case "make-training":
    {
        var training = Option("--folder") ?? "training";
        var made = LinkedArtNet.Alignment.Training.TrainingSet.Make(training, int.Parse(Option("--ordinary") ?? "400"), int.Parse(Option("--seed") ?? "1894"));
        Console.WriteLine($"{training}: {made.Ordinary:N0} ordinary records and {made.Planted:N0} planted; {made.Names:N0} names in the key, {made.Alone:N0} expected to be settled with no person.");
        Console.WriteLine($"{training}: the archive, {made.Descriptions:N0} descriptions with {made.ArchiveNames:N0} names in its key.");
        Console.WriteLine($"{training}: the photographs, {made.Photographs:N0} rows with {made.PhotographNames:N0} names in their key.");
        return 0;
    }

    case "keep-output":
    {
        if (Option("--folder") is not { } kept || Option("--keep") is not { } versions) { Console.Error.WriteLine("Give --folder <output folder> --keep <folder of versions>."); return 2; }
        try
        {
            foreach (var line in LinkedArtNet.Alignment.Output.OutputRuns.Keep(kept, versions, dataset, Option("--note"), new Progress<string>(m => Console.Error.WriteLine($"  {m}"))).Summary) Console.WriteLine(line);
            return 0;
        }
        catch (LinkedArtNet.Alignment.Jobs.JobRefusalException refused) { Console.Error.WriteLine(refused.Message); return 2; }
    }

    // validate-output --folder <output folder> [--schema local|1.0] [--schemas <repository's schemas/linked-art>] [--write-schema <folder>]
    // [--sample N]: EVERY DOCUMENT of an output folder checked against the Linked Art 1.0 JSON schemas, or (the default) against
    // the LOCAL schema: those with the changes of schemas/linked-art/local/changes.json applied, which admit the shapes this
    // toolkit writes that the published schema refuses. Says how many documents of each type pass and fail, and the kinds of
    // failure with an example of each. Reads only.
    // index-output --dataset X --folder <output folder>: reads every document of a written output and writes the index of the
    // links between them beside them (_index.tsv), which the back end answers the workbench's "Output" page from. Reads only.
    case "index-output":
    {
        await store.InitialiseAsync();
        if (await store.GetProjectAsync(dataset) is not { } indexed) { Console.Error.WriteLine($"No project {dataset}."); return 2; }
        if (Option("--folder") is not { } indexFolder || !Directory.Exists(indexFolder)) { Console.Error.WriteLine("Give --folder <a written output folder>."); return 2; }
        var made = LinkedArtNet.Alignment.Output.OutputIndex.Build(indexFolder, indexed.IdentifierBase, new Progress<string>(m => Console.Error.WriteLine($"  {m}")));
        Console.WriteLine($"{made.Documents:N0} documents indexed, {made.Links:N0} links between them; {made.Missing:N0} links to an address of the project's with no document; {made.NotDocuments:N0} files passed over.");
        return 0;
    }

    case "validate-output":
    {
        if (Option("--folder") is not { } checkedFolder || !Directory.Exists(checkedFolder)) { Console.Error.WriteLine("Give --folder <output folder>."); return 2; }
        var schemasAt = Option("--schemas");
        for (var up = new DirectoryInfo(Directory.GetCurrentDirectory()); schemasAt is null && up is not null; up = up.Parent)
            if (Directory.Exists(Path.Combine(up.FullName, "schemas", "linked-art", "1.0"))) schemasAt = Path.Combine(up.FullName, "schemas", "linked-art");
        if (schemasAt is null || !Directory.Exists(Path.Combine(schemasAt, "1.0"))) { Console.Error.WriteLine("The schemas were not found: give --schemas <the repository's schemas/linked-art folder>."); return 2; }
        var which = Option("--schema") ?? "local";
        LinkedArtNet.Examples.SchemaValidation validator;
        if (which == "1.0") { validator = LinkedArtNet.Examples.SchemaValidation.Load(Path.Combine(schemasAt, "1.0")); Console.WriteLine("Against the Linked Art 1.0 schemas as published."); }
        else if (which == "local")
        {
            var (local, changes) = LinkedArtNet.Examples.SchemaValidation.LoadLocal(Path.Combine(schemasAt, "1.0"), Path.Combine(schemasAt, "local", "changes.json"), Option("--write-schema"));
            validator = local;
            Console.WriteLine($"Against the local schema: Linked Art 1.0 with {changes.Count} change{(changes.Count == 1 ? "" : "s")} of our own:");
            foreach (var c in changes) Console.WriteLine($"  - {c.Name} ({c.File} {c.Pointer})");
        }
        else { Console.Error.WriteLine("--schema is \"local\" or \"1.0\"."); return 2; }
        var sample = int.TryParse(Option("--sample"), out var everyNth) && everyNth > 1 ? everyNth : 1;
        var byType = new SortedDictionary<string, (int Passed, int Failed)>(StringComparer.Ordinal);
        var shapes = new Dictionary<string, (int Count, string Example)>(StringComparer.Ordinal);
        int read = 0, unreadable = 0, seen = 0;
        foreach (var file in Directory.EnumerateFiles(checkedFolder, "*.json", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            if (Path.GetFileName(file).StartsWith('_')) continue;
            if (seen++ % sample != 0) continue;
            read++;
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(file));
                var type = doc.RootElement.TryGetProperty("type", out var t) ? t.GetString() ?? "(no type)" : "(no type)";
                var errors = validator.Errors(doc.RootElement);
                var leaves = errors.Where(e => !errors.Any(o => o != e && o.SchemaLocation.StartsWith(e.SchemaLocation + "/", StringComparison.Ordinal) && o.InstanceLocation.StartsWith(e.InstanceLocation, StringComparison.Ordinal))).ToList();
                var was = byType.GetValueOrDefault(type);
                byType[type] = errors.Count == 0 ? (was.Passed + 1, was.Failed) : (was.Passed, was.Failed + 1);
                foreach (var shape in leaves.Select(e => $"{type} {e.Shape}: {e.Message}").Distinct())
                    shapes[shape] = shapes.TryGetValue(shape, out var had) ? (had.Count + 1, had.Example) : (1, Path.GetRelativePath(checkedFolder, file));
            }
            catch (Exception wrong) when (wrong is System.Text.Json.JsonException or InvalidDataException) { unreadable++; shapes[$"not read: {wrong.Message}"] = (1, Path.GetRelativePath(checkedFolder, file)); }
            if (read % 20000 == 0) Console.Error.WriteLine($"  {read:N0} checked");
        }
        Console.WriteLine($"{read:N0} document{(read == 1 ? "" : "s")} checked{(sample > 1 ? $" (one in {sample})" : "")}: {byType.Values.Sum(x => x.Passed):N0} pass, {byType.Values.Sum(x => x.Failed):N0} fail{(unreadable > 0 ? $", {unreadable:N0} could not be read" : "")}.");
        foreach (var (type, (passed, failed)) in byType) Console.WriteLine($"  {type,-22} {passed,9:N0} pass {failed,7:N0} fail");
        if (shapes.Count > 0)
        {
            Console.WriteLine("What fails, by kind (documents, then one to look at):");
            foreach (var (shape, (count, example)) in shapes.OrderByDescending(s => s.Value.Count).Take(40)) Console.WriteLine($"  {count,7:N0}  {shape}\n           {example}");
        }
        return byType.Values.Sum(x => x.Failed) + unreadable == 0 ? 0 : 1;
    }

    case "compare-output":
    {
        if (Option("--from") is not { } fromFile || Option("--to") is not { } toFile) { Console.Error.WriteLine("Give --from <version file> --to <version file>."); return 2; }
        var (before, after) = (LinkedArtNet.Alignment.Output.OutputVersion.Read(fromFile), LinkedArtNet.Alignment.Output.OutputVersion.Read(toFile));
        var change = LinkedArtNet.Alignment.Output.VersionChange.Between(before, after);
        Dictionary<string, string>? went = null;
        if (args.Contains("--dataset") && change.GoneDocuments.Count > 0)
        {
            await store.InitialiseAsync();
            if (await store.GetProjectAsync(dataset) is { } compared)
            {
                went = [];
                var root = compared.IdentifierBase.TrimEnd('/') + "/";
                foreach (var path in change.GoneDocuments.Take(5000))
                    if (await store.GetEntityAsync(root + path) is { MergedInto: { } into }) went[path] = into.StartsWith(root, StringComparison.Ordinal) ? into[root.Length..] : into;
            }
        }
        Console.Write(change.Text(before, after, went));
        return 0;
    }

    // output-profile --file <export.xml> --out <profile.json> [--coded "field|separator|pattern" ...]: the first form of a
    // project's OUTPUT PROFILE: every field of the export with its counts and a sample, each UNDECIDED, for a person to say
    // what it becomes in the Linked Art (or that it is left out, and why). A coded field (one value holding "(BIB) ... || (GEN)
    // ...") gets a row for each code. An existing file is not written over. With --show <profile.json>: the profile as a page.
    case "output-profile":
    {
        if (Option("--show") is { } shown) { Console.Write(LinkedArtNet.Alignment.Output.OutputProfiles.Text(LinkedArtNet.Alignment.Output.OutputProfile.Read(shown))); return 0; }
        // --put <profile.json> --dataset X: the file becomes the project's saved profile for the profile's system (in the store,
        // with the project's other rules); --take <file> --dataset X [--system S]: the saved profile written out, to work on.
        if (Option("--put") is { } put)
        {
            await store.InitialiseAsync();
            if (await store.GetProjectAsync(dataset) is not { ManifestJson: not null } putInto) { Console.Error.WriteLine($"No project {dataset} with saved rules: a profile is kept with a project's rules."); return 2; }
            var toPut = LinkedArtNet.Alignment.Output.OutputProfile.Read(put);
            var rulesNow = ProjectManifest.FromJson(putInto.ManifestJson);
            var had = rulesNow.Output.ContainsKey(toPut.System);
            var profiles = new Dictionary<string, LinkedArtNet.Alignment.Output.OutputProfile>(rulesNow.Output, StringComparer.OrdinalIgnoreCase) { [toPut.System] = toPut };
            await store.UpsertProjectAsync(putInto with { ManifestJson = (rulesNow with { Output = profiles }).ToJson(), UpdatedAt = DateTimeOffset.UtcNow });
            Console.WriteLine($"project {dataset}: the output profile for \"{toPut.System}\" {(had ? "replaced" : "saved")}: {toPut.Rows.Count} rows, {toPut.Undecided.Count()} undecided.");
            return 0;
        }
        // --for-project --file <export> --dataset X [--system S] [--export-name <name below the back end's folder of exports>]:
        // the project's FIRST profile drafted from the export and saved with its rules (MARC's defaults filled in for a MARC
        // export), as a build does; a project that has one for the system keeps it, and only the export's name is recorded.
        if (args.Contains("--for-project"))
        {
            await store.InitialiseAsync();
            if (Option("--file") is not { } forFile) { Console.Error.WriteLine("Give --file <the export the project was built from>."); return 2; }
            try
            {
                var done = await LinkedArtNet.Alignment.Output.OutputRuns.DraftForProjectAsync(store, dataset, forFile, Option("--system") ?? "library", Option("--export-name"), new Progress<string>(m => Console.Error.WriteLine($"  {m}")));
                foreach (var line in done.Summary) Console.WriteLine(line);
                return 0;
            }
            catch (LinkedArtNet.Alignment.Jobs.JobRefusalException refused) { Console.Error.WriteLine(refused.Message); return 2; }
        }
        if (Option("--take") is { } take)
        {
            await store.InitialiseAsync();
            var saved = ProjectManifest.FromJson((await store.GetProjectAsync(dataset))?.ManifestJson).Output;
            var which = Option("--system") ?? (saved.Count == 1 ? saved.Keys.Single() : null);
            if (which is null || !saved.TryGetValue(which, out var taken)) { Console.Error.WriteLine($"project {dataset} has {(saved.Count == 0 ? "no saved output profile" : $"profiles for {string.Join(", ", saved.Keys)}: say which with --system")}."); return 2; }
            if (File.Exists(take)) { Console.Error.WriteLine($"{take} is there already: not written over."); return 2; }
            taken.Write(take);
            Console.WriteLine($"written: {take}: the saved profile for \"{which}\", {taken.Rows.Count} rows.");
            return 0;
        }
        if (Option("--file") is not { } exportFile || Option("--out") is not { } profileOut) { Console.Error.WriteLine("Give --file <export.xml> --out <profile.json>, or --show <profile.json>."); return 2; }
        if (File.Exists(profileOut)) { Console.Error.WriteLine($"{profileOut} is there already: a profile a person has worked on is not written over."); return 2; }
        var codedFields = new List<LinkedArtNet.Alignment.Output.CodedField>();
        for (var i = 0; i < args.Length - 1; i++)
            if (args[i] == "--coded" && args[i + 1].Split('|', 3) is { Length: 3 } c3) codedFields.Add(new(c3[0], c3[1].Replace("\\p", "|"), c3[2]));
        var described = LinkedArtNet.Alignment.Import.ExportProfiler.Profile(exportFile, new Progress<string>(m => Console.Error.WriteLine($"  {m}")));
        var drafted = LinkedArtNet.Alignment.Output.OutputProfiles.Draft(described, codedFields);
        // --marc-defaults [--dataset X]: what MARC itself settles filled in, with the project's own readings of names beside the standard ones
        if (args.Contains("--marc-defaults"))
        {
            await store.InitialiseAsync();
            var own = ProjectManifest.FromJson((await store.GetProjectAsync(dataset))?.ManifestJson).Readings;
            drafted = LinkedArtNet.Alignment.Output.OutputProfiles.MarcDefaults(drafted, [.. LinkedArtNet.Alignment.Import.MarcKnowledge.Readings.Select(r => r.Reading), .. own]);
        }
        drafted.Write(profileOut);
        Console.WriteLine($"written: {profileOut}: {drafted.Rows.Count} rows, {drafted.Undecided.Count()} undecided ({drafted.Records:N0} records)");
        return 0;
    }

    // write-records --dataset X --file <export.xml> --profile <profile.json> --out <folder> [--use full|discovery] [--limit N]:
    // the export's records as Linked Art documents by the project's output profile: a work and its copies a record, the names
    // each the entity the store decided. Reads the store; writes nothing to it. Says what it did not place.
    case "write-records":
    {
        await store.InitialiseAsync();
        if (await store.GetProjectAsync(dataset) is not { } project) { Console.Error.WriteLine($"No project {dataset}."); return 2; }
        if (Option("--file") is not { } exportFile || Option("--out") is not { } folder) { Console.Error.WriteLine("Give --file <export.xml> --out <folder> [--profile <profile.json>: else the project's saved one]."); return 2; }
        try
        {
            LinkedArtNet.Alignment.Output.OutputProfile profile;
            if (Option("--profile") is { } profileFile) profile = LinkedArtNet.Alignment.Output.OutputProfile.Read(profileFile);
            else
            {
                profile = LinkedArtNet.Alignment.Output.OutputRuns.SavedProfile(project, Option("--system"));
                Console.Error.WriteLine($"  the project's saved profile for \"{profile.System}\"");
            }
            // a profile with a row that is a link: the project's other records, their exports looked for beside this one
            var said = new List<string>();
            var linked = await LinkedArtNet.Alignment.Output.OutputRuns.LinkTargetsAsync(store, project, profile, folder,
                named => Path.Combine(Path.GetDirectoryName(Path.GetFullPath(exportFile))!, named), null, said);
            foreach (var line in said) Console.WriteLine(line);
            var written = await LinkedArtNet.Alignment.Output.OutputRuns.WriteRecordsAsync(store, project, profile, exportFile, folder, Option("--use") ?? "full",
                int.TryParse(Option("--limit"), out var most) ? most : null, int.TryParse(Option("--top"), out var top) ? top : 40, new Progress<string>(m => Console.Error.WriteLine($"  {m}")), linked: linked);
            foreach (var line in written.Summary) Console.WriteLine(line);
            return 0;
        }
        catch (LinkedArtNet.Alignment.Jobs.JobRefusalException refused) { Console.Error.WriteLine(refused.Message); return 2; }
    }

    // write-archive --dataset X --file <archive descriptions export> --out <folder> [--limit N] [--under <reference number>]
    // [--links-to <system> --works <path>] [--written <folder of the written work documents>]: the
    // descriptions of an ARCHIVE as Linked Art: every level above an item a Set, an item an object, each a member of the level
    // above it; the names the store decided as what a level is about. Says what it placed, what it left out and what it could
    // not place. Reads only.
    // archive-leave-out --dataset X [--put <rules.json>]: the project's rules for archive descriptions that are not written in the
    // output (a JSON list of {field, is | isNot | startsWith | blank, reason}); with no --put, the saved rules are shown
    case "archive-leave-out":
    {
        await store.InitialiseAsync();
        if (await store.GetProjectAsync(dataset) is not { ManifestJson: not null } ruled) { Console.Error.WriteLine($"No project {dataset} with saved rules."); return 2; }
        var manifestNow = ProjectManifest.FromJson(ruled.ManifestJson);
        if (Option("--put") is { } rulesFile)
        {
            var given = System.Text.Json.JsonSerializer.Deserialize<List<LinkedArtNet.Alignment.Output.LeaveOut>>(File.ReadAllText(rulesFile), new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web)) ?? [];
            foreach (var rule in given)
                if (string.IsNullOrWhiteSpace(rule.Field) || new[] { rule.Is is not null, rule.IsNot is not null, rule.StartsWith is not null, rule.Blank }.Count(b => b) != 1 || string.IsNullOrWhiteSpace(rule.Reason))
                { Console.Error.WriteLine($"Not a rule: {System.Text.Json.JsonSerializer.Serialize(rule)}. A rule has a field, a reason, and exactly one of is, isNot, startsWith, blank."); return 2; }
            Console.WriteLine($"{dataset}: {manifestNow.ArchiveLeaveOut.Count} rules before, {given.Count} now.");
            await store.UpsertProjectAsync(ruled with { ManifestJson = (manifestNow with { ArchiveLeaveOut = given }).ToJson(), UpdatedAt = DateTimeOffset.UtcNow });
            manifestNow = manifestNow with { ArchiveLeaveOut = given };
        }
        Console.WriteLine($"archive descriptions left out of the output: {(manifestNow.ArchiveLeaveOut.Count == 0 ? "none" : "")}");
        foreach (var rule in manifestNow.ArchiveLeaveOut) Console.WriteLine($"  {rule.Text()}");
        return 0;
    }

    case "write-archive":
    {
        await store.InitialiseAsync();
        if (await store.GetProjectAsync(dataset) is not { } archiveProject) { Console.Error.WriteLine($"No project {dataset}."); return 2; }
        if (Option("--file") is not { } descriptions || Option("--out") is not { } archiveFolder) { Console.Error.WriteLine("Give --file <archive descriptions export> --out <folder>."); return 2; }
        // the library's records by number, with the address their documents have by the project's saved profile: a description's
        // address that searches the catalogue for one of them becomes a link between the two documents
        // (--links-to <system> --works <path below the project's address>: said here when the project has no saved profile to say it)
        string? otherSystem = Option("--links-to"), workPath = Option("--works");
        if (otherSystem is null || workPath is null)
            try
            {
                var libraryProfile = LinkedArtNet.Alignment.Output.OutputRuns.SavedProfile(archiveProject, Option("--system"));
                (otherSystem, workPath) = (libraryProfile.System, libraryProfile.WorkPath);
            }
            catch (LinkedArtNet.Alignment.Jobs.JobRefusalException) { Console.Error.WriteLine("  the project has no saved output profile for other records (and none was named with --links-to and --works): every address is written as a web page"); }
        var archive = await LinkedArtNet.Alignment.Output.OutputRuns.WriteArchiveAsync(store, archiveProject, descriptions, archiveFolder, otherSystem, workPath, Option("--written"),
            int.TryParse(Option("--limit"), out var some) ? some : null, Option("--under"), new Progress<string>(m => Console.Error.WriteLine($"  {m}")),
            // --archive-system <name>: the project's name for the source the descriptions are of (EAD: the name it was added under)
            archiveSystem: Option("--archive-system"));
        foreach (var line in archive.Summary) Console.WriteLine(line);
        return 0;
    }

    case "stats":
    {
        var c = await store.CountsAsync(dataset == "all" ? null : dataset);
        Console.WriteLine($"dataset {dataset}: entities {c.Entities}, source strings {c.SourceStrings} (decided {c.Decided}, unresolved {c.Unresolved}), overrides {c.Overrides}, authority records {c.AuthorityRecords}, runs {c.Runs}");
        return 0;
    }

    case "import-legacy":
    {
        var legacy = Environment.GetEnvironmentVariable("LINKEDART_LEGACY_PG");
        if (string.IsNullOrWhiteSpace(legacy)) { Console.Error.WriteLine("Set LINKEDART_LEGACY_PG to the earlier PMC database's connection string."); return 2; }
        await store.InitialiseAsync();
        await using var source = NpgsqlDataSource.Create(legacy);
        var options = new LegacyImportOptions(ReuseByEquivalent: args.Contains("--reuse-by-equivalent"), OnlyReferenced: args.Contains("--only-referenced"), DatasetVersion: Option("--version") ?? "legacy");
        var result = await new LegacyPmcImporter(source).ImportAsync(store, scheme, options, dataset);
        Console.WriteLine($"entities added {result.EntitiesAdded}, already present {result.EntitiesExisting}, reused through a shared authority id {result.EntitiesReused}, skipped for unknown type {result.SkippedForType}; equivalents {result.Equivalents}");
        Console.WriteLine($"strings {result.Strings}: decided {result.Decided}, unresolved {result.Unresolved} (of which pointing at a missing authority {result.DanglingAuthority})");
        return 0;
    }

    case "load-getty":
    {
        var optionValues = new HashSet<string>(new[] { Option("--vocab"), Option("--version"), Option("--dataset"), Option("--base"), Option("--languages") }.OfType<string>(), StringComparer.Ordinal);
        var files = args.Skip(1).Where(a => !a.StartsWith("--", StringComparison.Ordinal) && !optionValues.Contains(a)).SelectMany(GettyVocabLoader.Files).ToList();
        if (files.Count == 0) { Console.Error.WriteLine("Give Getty N-Triples files (.nt or .nt.gz) or the directory a Getty zip unpacked to."); return 2; }
        if (!Enum.TryParse<GettyVocabulary>(Option("--vocab"), true, out var vocab)) { Console.Error.WriteLine("Say which vocabulary: --vocab ulan|aat|tgn"); return 2; }
        await store.InitialiseAsync();
        var progress = new Progress<string>(m => Console.Error.WriteLine($"  {m}"));
        Console.Error.WriteLine($"  {files.Count} file(s)");
        // --languages en: only the labels in those languages (and the untagged) are kept; for AAT, whose terms are in a dozen
        var result = await new GettyVocabLoader(store) { Languages = Option("--languages")?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) }.LoadAsync(files, vocab, Option("--version"), progress);
        Console.WriteLine($"{result.Vocabulary}: {result.TriplesRead:N0} triples read, {result.TriplesKept:N0} used, {result.Records:N0} records in {result.Elapsed:hh\\:mm\\:ss}");
        return 0;
    }

    case "load-loc":
    {
        var path = args.Skip(1).FirstOrDefault(a => !a.StartsWith("--", StringComparison.Ordinal) && a != Option("--version"));
        if (path is null || !(File.Exists(path) || Directory.Exists(path))) { Console.Error.WriteLine("Give the LC Name Authority File MADS/RDF N-Triples download (.nt or .nt.gz)."); return 2; }
        await store.InitialiseAsync();
        var progress = new Progress<string>(m => Console.Error.WriteLine($"  {DateTime.Now:HH:mm:ss} {m}"));
        var file = Option("--vocab")?.ToLowerInvariant() switch { "subjects" => LocFile.Subjects, "genreforms" => LocFile.GenreForms, null or "names" => LocFile.Names, var other => throw new ArgumentException($"--vocab {other}: names, subjects or genreforms") };
        var result = await new LocNamesLoader(store).LoadAsync(path, file, Option("--version"), progress);
        Console.WriteLine($"{file switch { LocFile.Subjects => "LoC subjects", LocFile.GenreForms => "LoC genre/form terms", _ => "LoC names" }}: {result.TriplesRead:N0} triples read, {result.TriplesKept:N0} used, {result.Records:N0} records in {result.Elapsed:hh\\:mm\\:ss}");
        return 0;
    }

    case "load-fast":
    {
        // FAST's MARCXML authority files (a folder of them, or one): OCLC, ODC-By; see FastLoader for the credit
        var path = args.Skip(1).FirstOrDefault(a => !a.StartsWith("--", StringComparison.Ordinal) && a != Option("--version"));
        if (path is null || !(File.Exists(path) || Directory.Exists(path))) { Console.Error.WriteLine("Give the folder of FAST MARCXML files (FASTTopical.marcxml and the rest), or one of them."); return 2; }
        await store.InitialiseAsync();
        var result = await new FastLoader(store).LoadAsync(path, Option("--version"), new Progress<string>(m => Console.Error.WriteLine($"  {DateTime.Now:HH:mm:ss} {m}")));
        foreach (var (file, n) in result.ByFile) Console.WriteLine($"  {file,-28} {n,10:N0}");
        Console.WriteLine($"FAST: {result.Read:N0} records read, {result.Records:N0} written, {result.WithLibraryOfCongressLink:N0} of them naming a Library of Congress heading, in {result.Elapsed:hh\\:mm\\:ss}");
        return 0;
    }

    case "load-mesh":
    {
        // MeSH's N-Triples file (mesh.nt.gz): the National Library of Medicine; see MeshLoader for the credit and what is left out
        var path = args.Skip(1).FirstOrDefault(a => !a.StartsWith("--", StringComparison.Ordinal) && a != Option("--version"));
        if (path is null || !File.Exists(path)) { Console.Error.WriteLine("Give the MeSH N-Triples file (mesh.nt.gz)."); return 2; }
        var progress = new Progress<string>(m => Console.Error.WriteLine($"  {DateTime.Now:HH:mm:ss} {m}"));
        if (args.Contains("--dry-run"))
        {
            // reads the file and writes nothing: what a load would put in the store
            var (records, triples, leftOut, edition) = MeshLoader.Read(NTriples.Read(path), DateTimeOffset.UtcNow, Option("--version"));
            foreach (var g in records.GroupBy(r => r.Type).OrderByDescending(g => g.Count())) Console.WriteLine($"  {g.Key,-8} {g.Count(),10:N0}");
            Console.WriteLine($"MeSH {edition}: {triples:N0} triples read, {records.Count:N0} records would be written with {records.Sum(r => r.Labels.Count):N0} labels, {leftOut:N0} supplementary records left out. Nothing written.");
            foreach (var r in records.Where(r => r.Label is "Genetics" or "Eugenics" or "London" or "history")) Console.WriteLine($"  {r.Uri}  {r.Type}  {r.Label}  [{string.Join(" | ", r.Labels.Skip(1).Take(8))}]");
            return 0;
        }
        await store.InitialiseAsync();
        var result = await new MeshLoader(store).LoadAsync(path, Option("--version"), progress);
        foreach (var (kind, n) in result.ByKind.OrderByDescending(x => x.Value)) Console.WriteLine($"  {kind,-28} {n,10:N0}");
        Console.WriteLine($"MeSH {result.Edition}: {result.TriplesRead:N0} triples read, {result.Records:N0} records written, {result.LeftOut:N0} supplementary records left out, in {result.Elapsed:hh\\:mm\\:ss}");
        return 0;
    }

    case "date-loc-through-wikidata":
    {
        // the step a load of LoC names ends with, by itself: for after a load of Wikidata, or a load made before the step was the loader's
        await store.InitialiseAsync();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var dated = await store.DateLocPersonsThroughWikidataAsync();
        Console.WriteLine($"{dated:N0} undated LoC persons dated through the one Wikidata item that names each, in {sw.Elapsed:hh\\:mm\\:ss}; run vacuum next");
        return 0;
    }

    case "load-loc-citations":
    {
        // the source citations ("found in") of the LoC name records this project's strings have as candidates, from the bulk file
        var path = args.Skip(1).FirstOrDefault(a => !a.StartsWith("--", StringComparison.Ordinal) && a != Option("--dataset"));
        if (path is null || !File.Exists(path)) { Console.Error.WriteLine("Give the LC Name Authority File MADS/RDF N-Triples download (.nt or .nt.gz)."); return 2; }
        await store.InitialiseAsync();
        var progress = new Progress<string>(m => Console.Error.WriteLine($"  {DateTime.Now:HH:mm:ss} {m}"));
        var wanted = new HashSet<string>(await store.CandidateUrisAsync(dataset, "loc"), StringComparer.Ordinal);
        Console.Error.WriteLine($"  {wanted.Count:N0} LoC records are candidates or identifiers in {dataset}");
        // --namesakes persauthorfull: and every LoC record of the name of each decided string of the field, so that a measure can ask
        // whether a namesake that was NOT chosen cites the string's records too
        if (Option("--namesakes") is { } fields)
        {
            var reader = new Reconciler(store, scheme, await SourcesAsync(store, dataset), (await ManifestAsync(store, dataset)).ToOptions());
            foreach (var field in fields.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                long after = 0;
                while (await store.DecidedStringsAsync(dataset, null, field, after, 500) is { Count: > 0 } page)
                    foreach (var item in page)
                    {
                        after = item.String.Id;
                        foreach (var r in await store.FindAuthoritiesByLabelsAsync(reader.Read(item.String).Keys, "loc", null, 30)) wanted.Add(r.Uri);
                    }
                Console.Error.WriteLine($"  {wanted.Count:N0} with the namesakes of the strings of {field}");
            }
        }
        var result = await new LocCitationsLoader(store).LoadAsync(path, wanted, progress);
        Console.WriteLine($"LoC citations: {result.TriplesRead:N0} triples read; {result.Records:N0} of {result.Wanted:N0} records given {result.Citations:N0} citations in {result.Elapsed:hh\\:mm\\:ss}; {result.Unplaced:N0} citations passed out of the window unclaimed");
        return 0;
    }

    // load-wikidata-facts <latest-truthy.nt.gz>: one pass over the same dump that ADDS to the Wikidata records already loaded what each
    // item is said to be or do (occupation, field, employer, places, a body's seat, what it replaced), as "facts" in the record's
    // data. Replaces no record. An authority load: nothing else heavy beside it.
    case "load-wikidata-facts":
    {
        var dump = args.Length > 1 && !args[1].StartsWith("--", StringComparison.Ordinal) ? args[1] : null;
        if (dump is null || !File.Exists(dump)) { Console.Error.WriteLine("Give the Wikidata truthy N-Triples dump (latest-truthy.nt.gz)."); return 2; }
        await store.InitialiseAsync();
        var facts = await new WikidataLoader(store).LoadFactsAsync(dump, new Progress<string>(m => Console.Error.WriteLine($"  {m}")));
        Console.WriteLine($"Wikidata facts: {facts.TriplesRead:N0} triples read, {facts.ItemsSeen:N0} items seen, {facts.WithFacts:N0} records with something said of them, {facts.Patched:N0} patches written, {facts.LabelsHeld:N0} labels held, {facts.ValuesUnnamed:N0} values left out for want of an English label, in {facts.Elapsed:hh\\:mm\\:ss}; run vacuum next");
        return 0;
    }

    case "load-wikidata":
    {
        var optionValues = new HashSet<string>(new[] { Option("--sitelinks"), Option("--version") }.OfType<string>(), StringComparer.Ordinal);
        var path = args.Skip(1).FirstOrDefault(a => !a.StartsWith("--", StringComparison.Ordinal) && !optionValues.Contains(a));
        if (path is null || !File.Exists(path)) { Console.Error.WriteLine("Give the Wikidata truthy N-Triples dump (latest-truthy.nt.gz)."); return 2; }
        var sitelinks = Option("--sitelinks");
        if (sitelinks is not null && !File.Exists(sitelinks)) { Console.Error.WriteLine($"No sitelinks file at {sitelinks}."); return 2; }
        await store.InitialiseAsync();
        var progress = new Progress<string>(m => Console.Error.WriteLine($"  {DateTime.Now:HH:mm:ss} {m}"));
        var result = await new WikidataLoader(store).LoadAsync(path, sitelinks, Option("--version"), progress);
        Console.WriteLine($"Wikidata: {result.TriplesRead:N0} triples read, {result.ItemsSeen:N0} items seen, {result.Records:N0} records, {result.SitelinkRows:N0} sitelink rows in {result.Elapsed:hh\\:mm\\:ss}");
        return 0;
    }

    case "reconcile":
    {
        await store.InitialiseAsync();
        var limit = int.TryParse(Option("--limit"), out var l) ? l : 0; // no limit: every undecided string
        var manifestOptions = (await ManifestAsync(store, dataset)).ToOptions();
        // the manifest's options whole, the command line over them: built field by field, the options had only the contexts and the home
        // place of the manifest, so a run knew neither its trades (finding 109) nor its strings that are not names (found 2026-11-24,
        // reading the command before a run)
        var options = manifestOptions with
        {
            AcceptScore = double.TryParse(Option("--accept"), System.Globalization.CultureInfo.InvariantCulture, out var a) ? a : 0.9,
            ReviewScore = double.TryParse(Option("--review"), System.Globalization.CultureInfo.InvariantCulture, out var rv) ? rv : 0.6,
            AcceptSingleSourceWithDates = !args.Contains("--no-single-source"), AcceptUniqueExactSingleSource = !args.Contains("--no-unique-exact"),
            MintWhenNothingFound = !args.Contains("--no-mint"),
        };
        var sources = await SourcesAsync(store, dataset);
        var progress = new Progress<string>(m => Console.Error.WriteLine($"  {m}"));
        // --verbose: one line per string as it is decided (what carried it); --candidates: the top groups' members too, as the
        // decisions command prints them. The lines go to standard output; the progress counts stay on standard error
        var verbose = args.Contains("--verbose") || args.Contains("--candidates");
        var withCandidates = args.Contains("--candidates");
        var done = await LinkedArtNet.Alignment.Jobs.ProjectRuns.ReconcileAsync(store, dataset, scheme, sources, options, limit, progress, verbose ? (e, n, total) => Console.Write(EvaluationText.Narrate(e, withCandidates, prefix: $"{n}/{total} ")) : null);
        Console.WriteLine($"run {done.Run}: {done.Report}");
        Console.WriteLine($"time by stage: {done.Timings}");
        return 0;
    }

    case "decisions":
    {
        var runId = Option("--run");
        if (runId is null) { Console.Error.WriteLine("Give the run: --run run-..."); return 2; }
        var limit = int.TryParse(Option("--limit"), out var l) ? l : 20;
        Console.WriteLine("by context and method:");
        foreach (var row in await store.RunBreakdownAsync(runId)) Console.WriteLine($"  {row.Context,-16} {row.Method,-12} {row.Count}");
        Console.WriteLine();
        foreach (var item in await store.DecisionsForRunAsync(runId, Option("--method"), limit, Option("--context")))
        {
            Console.WriteLine($"[{item.String.Context}] {item.String.Raw}");
            Console.WriteLine($"   -> {item.Decision.Method}  {item.Decision.EntityId}");
            if (item.Decision.EvidenceJson is { } ev)
            {
                using var doc = System.Text.Json.JsonDocument.Parse(ev);
                var root = doc.RootElement;
                if (root.TryGetProperty("reading", out var reading)) Console.WriteLine($"   read as: {reading.GetProperty("text").GetString()}" + (reading.TryGetProperty("lifespan", out var ls) && ls.ValueKind == System.Text.Json.JsonValueKind.String ? $" [{ls.GetString()}]" : "") + $" ({string.Join("/", reading.GetProperty("classes").EnumerateArray().Select(c => c.GetString()))})");
                if (root.TryGetProperty("groups", out var groups))
                    foreach (var g in groups.EnumerateArray().Take(3))
                        foreach (var m in g.GetProperty("members").EnumerateArray().Take(3))
                            Console.WriteLine($"   {m.GetProperty("score").GetDouble():0.00} {m.GetProperty("source").GetString(),-6} {m.GetProperty("label").GetString()}  <{m.GetProperty("uri").GetString()}>  {m.GetProperty("reason").GetString()}");
            }
        }
        return 0;
    }

    case "shadow":
    {
        await store.InitialiseAsync();
        var shadowManifest = (await ManifestAsync(store, dataset)).ToOptions();
        // the manifest's options whole, as a reconcile reads them (its trades, its strings that are not names), the command line over them
        var options = shadowManifest with { AcceptSingleSourceWithDates = !args.Contains("--no-single-source"), AcceptUniqueExactSingleSource = !args.Contains("--no-unique-exact") };
        // --all: every string's line, not the disagreements only: a dry run of the rules over the queue (--method queued), whose old
        // answer is a placeholder with nothing to compare, is read by what the rules would now do
        var everyLine = args.Contains("--all");
        var sources = await SourcesAsync(store, dataset);
        var reconciler = new Reconciler(store, scheme, sources, options);
        var sample = int.TryParse(Option("--sample"), out var sn) ? sn : 0;
        var limit = sample > 0 ? sample : int.TryParse(Option("--limit"), out var l) ? l : 100_000;
        var method = Option("--method") ?? DecisionMethod.Imported;
        var run = await store.StartRunAsync(dataset, System.Text.Json.JsonSerializer.Serialize(new { shadow = true, method, context = Option("--context"), limit, sample = sample > 0 }));
        var outDir = Option("--out") ?? "reports";
        Directory.CreateDirectory(outDir);
        var csvPath = Path.Combine(outDir, $"shadow-{run.Id}.csv");
        await using var csv = new StreamWriter(csvPath, false, new System.Text.UTF8Encoding(true));
        await csv.WriteLineAsync(ShadowRun.CsvHeader);
        var progress = new Progress<string>(m => Console.Error.WriteLine($"  {m}"));
        var report = await new ShadowRun(store, reconciler).RunAsync(dataset, method, Option("--context"), limit, sample > 0,
            onItem: item => !everyLine && item.Verdict is Verdict.Agree or Verdict.OldLocal ? Task.CompletedTask : csv.WriteLineAsync(ShadowRun.CsvLine(item)), progress: progress, withStore: args.Contains("--with-store"));
        await csv.FlushAsync();
        var text = report.ToString() + "\n" + string.Join("\n", report.ByContext.Select(x => $"  {x.Context,-16} {x.Verdict,-18} {x.Count}"));
        await store.FinishRunAsync(run.Id, System.Text.Json.JsonSerializer.Serialize(report.Totals.ToDictionary(kv => kv.Key.ToString(), kv => kv.Value)), text);
        Console.WriteLine($"shadow run {run.Id}: {text}");
        Console.WriteLine($"disagreements and the rest written to {Path.GetFullPath(csvPath)}");
        return 0;
    }

    case "audit":
    {
        await store.InitialiseAsync();
        var outDir = Option("--out") ?? "reports";
        Directory.CreateDirectory(outDir);
        var csvPath = Path.Combine(outDir, $"audit-{dataset}-{DateTime.UtcNow:yyyyMMdd-HHmmss}.csv");
        await using var csv = new StreamWriter(csvPath, false, new System.Text.UTF8Encoding(true));
        await csv.WriteLineAsync(IndexAudit.CsvHeader);
        var progress = new Progress<string>(m => Console.Error.WriteLine($"  {m}"));
        var report = await new IndexAudit(store).RunAsync(dataset, item => item.Flags.All(f => f is AuditFlag.LinkGain or AuditFlag.UlanViaLink) && !args.Contains("--all") ? Task.CompletedTask : csv.WriteLineAsync(IndexAudit.CsvLine(item)), progress);
        await csv.FlushAsync();
        Console.WriteLine(report);
        Console.WriteLine($"flagged entities written to {Path.GetFullPath(csvPath)}");
        return 0;
    }

    case "find-cited":
    {
        // the sixth check's list made again: strings on an entity none of whose records cites their books, where another of the name does
        await store.InitialiseAsync();
        var contexts = (Option("--context") ?? "persauthorfull").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var progress = new Progress<string>(m => Console.Error.WriteLine($"  {m}"));
        var cited = await LinkedArtNet.Alignment.Jobs.FamilyRuns.FindCitedAsync(store, dataset, new Reconciler(store, scheme, await SourcesAsync(store, dataset), (await ManifestAsync(store, dataset)).ToOptions()), contexts, progress);
        Console.WriteLine($"find-cited: {cited.Rows:N0} rows found for {cited.Strings:N0} strings of {string.Join(", ", contexts)}; {cited.Written:N0} written (a row a reviewer dismissed is kept as it was)");
        return 0;
    }

    case "citations-report":
    {
        // a measure, nothing decided: for each decided string of a field, the LoC candidates (its evidence's, and its entity's own
        // identifiers) whose source citations cite a record the string stands in, and whether that candidate is the one decided on
        await store.InitialiseAsync();
        var outDir = Option("--out") ?? "reports";
        Directory.CreateDirectory(outDir);
        var contexts = (Option("--context") ?? "persauthorfull").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var csvPath = Path.Combine(outDir, $"citations-{dataset}-{DateTime.UtcNow:yyyyMMdd-HHmmss}.csv");
        await using var csv = new StreamWriter(csvPath, false, new System.Text.UTF8Encoding(true));
        await csv.WriteLineAsync("context,string_id,string,method,entity,entity_label,records,cited_uri,cited_label,title,citation,chosen,citing_candidates");
        static string Q(string? x) => x is null ? "" : "\"" + x.Replace("\"", "\"\"") + "\"";
        var tally = new SortedDictionary<string, int[]>(StringComparer.Ordinal);   // context|method -> strings, with a candidate, citing, citing the chosen, citing another, several citing
        // --namesakes: every LoC record of the string's name is a candidate, not only those the evidence kept
        var namesakes = args.Contains("--namesakes") ? new Reconciler(store, scheme, await SourcesAsync(store, dataset), (await ManifestAsync(store, dataset)).ToOptions()) : null;
        var records = new Dictionary<string, AuthorityRecord?>(StringComparer.Ordinal);
        foreach (var context in contexts)
        {
            long after = 0;
            while (true)
            {
                var page = await store.DecidedStringsAsync(dataset, null, context, after, 500);
                if (page.Count == 0) break;
                foreach (var item in page)
                {
                    after = item.String.Id;
                    var key = context + "|" + item.Decision.Method;
                    if (!tally.TryGetValue(key, out var t)) tally[key] = t = new int[6];
                    t[0]++;
                    var uris = new List<string>();
                    if (item.Decision.EvidenceJson is { } ev)
                    {
                        using var doc = System.Text.Json.JsonDocument.Parse(ev);
                        if (doc.RootElement.TryGetProperty("groups", out var groups) && groups.ValueKind == System.Text.Json.JsonValueKind.Array)
                            foreach (var g in groups.EnumerateArray())
                                foreach (var m in g.GetProperty("members").EnumerateArray())
                                    if (m.TryGetProperty("source", out var src) && src.GetString() == "loc" && m.GetProperty("uri").GetString() is { } u) uris.Add(u);
                    }
                    var entity = item.Decision.EntityId is { } eid ? await store.ResolveEntityAsync(eid) : null;
                    var own = entity?.Equivalents.Where(q => q.Source == "loc").Select(q => q.Uri).ToHashSet(StringComparer.Ordinal) ?? [];
                    if (namesakes is not null) uris.AddRange((await store.FindAuthoritiesByLabelsAsync(namesakes.Read(item.String).Keys, "loc", null, 30)).Select(r => r.Uri));
                    uris = uris.Concat(own).Distinct(StringComparer.Ordinal).ToList();
                    if (uris.Count == 0) continue;
                    t[1]++;
                    var titles = (await store.ExamplesForAsync(item.String.Id, 41)).Where(x => x.StringId == item.String.Id).Select(x => x.Title).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                    if (titles.Count == 0) continue;
                    var citing = new List<(string Uri, string? Label, string Title, string Citation)>();
                    foreach (var uri in uris)
                    {
                        if (!records.TryGetValue(uri, out var rec)) { if (records.Count > 200_000) records.Clear(); records[uri] = rec = await store.GetAuthorityAsync(uri); }
                        if (SourcePull.Read(rec) is not { } pulled) continue;
                        foreach (var f in pulled.Facts.Where(f => f.Key == "Found in"))
                            if (titles.FirstOrDefault(x => TitleCitation.Cites(f.Value, x, item.String.Raw)) is { } title) { citing.Add((uri, rec!.Label, title, f.Value)); break; }
                    }
                    if (citing.Count == 0) continue;
                    t[2]++;
                    var decided = entity is not null && own.Count > 0;
                    if (citing.Any(c => own.Contains(c.Uri))) t[3]++; else if (decided) t[4]++;
                    if (citing.Count > 1) t[5]++;
                    foreach (var c in citing)
                        await csv.WriteLineAsync(string.Join(",", context, item.String.Id, Q(item.String.Raw), item.Decision.Method, Q(entity?.Id), Q(entity?.Label), titles.Count, Q(c.Uri), Q(c.Label), Q(c.Title), Q(c.Citation.Length > 240 ? c.Citation[..240] : c.Citation),
                            !decided ? "" : own.Contains(c.Uri) ? "yes" : "NO", citing.Count));
                }
                Console.Error.WriteLine($"  {context}: through string {after}");
            }
        }
        await csv.FlushAsync();
        Console.WriteLine($"{"context|method",-30} {"strings",8} {"with LoC",9} {"cited",7} {"= chosen",9} {"another",8} {"several",8}");
        foreach (var (k, t) in tally) Console.WriteLine($"{k,-30} {t[0],8} {t[1],9} {t[2],7} {t[3],9} {t[4],8} {t[5],8}");
        Console.WriteLine($"rows written to {Path.GetFullPath(csvPath)}");
        return 0;
    }

    case "merge-duplicates":
    {
        // the one-off pass over the earlier pipeline's duplicate entities (plan, resume point decision 5): a dry run unless --apply
        var classes = (Option("--class") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => Enum.TryParse<EntityClass>(c, true, out var cls) ? cls : throw new ArgumentException($"Unknown class {c}")).ToList();
        var merger = new DuplicateMerger(store);
        var plan = await merger.PlanAsync(dataset, classes);
        var text = plan.ToString();
        if (Option("--out") is { } outFile) { await File.WriteAllTextAsync(outFile, text); Console.WriteLine($"plan written to {Path.GetFullPath(outFile)}"); }
        else Console.Write(text);
        if (!args.Contains("--apply")) { Console.WriteLine($"dry run: {plan.Merges} entities would merge, {plan.KeptApart} kept apart; add --apply to carry it out"); return 0; }
        var merged = await merger.ApplyAsync(plan, Option("--reviewer") ?? "merge-duplicates");
        Console.WriteLine($"dataset {dataset}: {merged} entities merged into their twins ({plan.KeptApart} kept apart)");
        return 0;
    }

    case "collect-records":
    case "collect-examples": // the name it had while it kept three records a string
    {
        // one collect of one source system (design doc 12 section 14.1 and 14.2): every record and every occurrence of a string the
        // store knows. The system's occurrences are replaced; its records are kept, and those this export no longer has are marked gone
        var file = Option("--file") ?? throw new ArgumentException("--file <library export .xml> is required");
        var system = Option("--system") ?? Option("--source") ?? "library";
        var collect = Option("--collect") ?? Path.GetFileNameWithoutExtension(file);
        var perString = int.TryParse(Option("--per-string"), out var per) ? per : int.MaxValue;
        await store.InitialiseAsync();
        var cleared = await store.ClearExamplesAsync(dataset, system);
        var progress = new Progress<string>(m => Console.Error.WriteLine($"  {m}"));
        var cleaned = Option("--keywords") is { } keywordsPath ? LinkedArtNet.Alignment.Import.HeritageExampleCollector.ReadCleanedKeywords(keywordsPath) : null;
        if (cleaned is not null) Console.Error.WriteLine($"  {cleaned.Count:N0} cleaned keywords read");
        var collector = new LinkedArtNet.Alignment.Import.HeritageExampleCollector(store, cleaned, await ManifestAsync(store, dataset));
        var report = await collector.CollectAsync(dataset, file, system, perString, progress, collect: collect, create: args.Contains("--create"));
        if (args.Contains("--create")) Console.WriteLine($"system {system}: {collector.Created:N0} strings made that the project did not have"
            + (collector.LeftOut.Count == 0 ? "" : "; records the manifest leaves out: " + string.Join(", ", collector.LeftOut.OrderByDescending(kv => kv.Value).Select(kv => $"{kv.Value:N0} {kv.Key}")))
            + (collector.NotMade == 0 ? "" : $"; {collector.NotMade:N0} values no string is made of (a publisher that is a statement, a role not made)"));
        Console.WriteLine($"system {system}, collect {collect}: {report.Records:N0} records read, {report.Examples:N0} occurrences written for {report.StringsCovered:N0} strings" + (cleared > 0 ? $" ({cleared:N0} earlier occurrences of this system replaced)" : "") + (collector.Gone > 0 ? $"; {collector.Gone:N0} records of the system are no longer in the export and are marked gone" : ""));
        foreach (var (context, (coveredCount, total)) in report.ByContext.OrderByDescending(kv => kv.Value.Strings))
            Console.WriteLine($"  {context,-16} {coveredCount,7:N0} of {total,7:N0} strings have a record");
        return 0;
    }

    case "collect-marc":
    {
        // one collect of a MARC export (binary or MARCXML) by the project's contexts and MARC's readings; --create makes the strings
        var file = Option("--file") ?? throw new ArgumentException("--file <export .mrc or MARCXML> is required");
        var system = Option("--system") ?? "library";
        var collect = Option("--collect") ?? Path.GetFileNameWithoutExtension(file);
        await store.InitialiseAsync();
        try
        {
            var done = await LinkedArtNet.Alignment.Jobs.ProjectRuns.CollectAsync(store, dataset, await ManifestAsync(store, dataset), file, system, collect, args.Contains("--create"), new Progress<string>(m => Console.Error.WriteLine($"  {m}")));
            foreach (var line in LinkedArtNet.Alignment.Jobs.ProjectRuns.Summary(done, system, collect)) Console.WriteLine(line);
        }
        catch (LinkedArtNet.Alignment.Jobs.JobRefusalException refused) { Console.Error.WriteLine(refused.Message); return 2; }
        return 0;
    }

    case "collect-export":
    {
        // one collect of an export that is not MARC (XML of any make) by the project's OWN rules: which field names a record and
        // which fields are gathered into which contexts are in its manifest (manifest --use-rules); --create makes the strings.
        // An archive's descriptions as EAD are read by what is known of EAD, whatever the rules say (--system archive)
        var file = Option("--file") ?? throw new ArgumentException("--file <export .xml> is required");
        var system = Option("--system") ?? "library";
        var collect = Option("--collect") ?? Path.GetFileNameWithoutExtension(file);
        await store.InitialiseAsync();
        try
        {
            var done = await LinkedArtNet.Alignment.Jobs.ProjectRuns.CollectAsync(store, dataset, await ManifestAsync(store, dataset), file, system, collect, args.Contains("--create"), new Progress<string>(m => Console.Error.WriteLine($"  {m}")));
            foreach (var line in LinkedArtNet.Alignment.Jobs.ProjectRuns.Summary(done, system, collect)) Console.WriteLine(line);
        }
        catch (LinkedArtNet.Alignment.Jobs.JobRefusalException refused) { Console.Error.WriteLine(refused.Message); return 2; }
        return 0;
    }

    case "collect-archive":
    {
        // the collect of a DScribe archive: its authority file (which makes the strings) and its descriptions (their records)
        var authorities = Option("--authorities") ?? throw new ArgumentException("--authorities <archive authorities .xml> is required");
        var descriptions = Option("--descriptions");
        var collect = Option("--collect") ?? Path.GetFileNameWithoutExtension(authorities);
        await store.InitialiseAsync();
        var cleared = await store.ClearExamplesAsync(dataset, LinkedArtNet.Alignment.Import.DScribeArchiveCollector.AuthoritySystem) + await store.ClearExamplesAsync(dataset, LinkedArtNet.Alignment.Import.DScribeArchiveCollector.DescriptionSystem);
        var progress = new Progress<string>(m => Console.Error.WriteLine($"  {m}"));
        var report = await new LinkedArtNet.Alignment.Import.DScribeArchiveCollector(store).CollectAsync(dataset, authorities, descriptions, collect, progress);
        Console.WriteLine($"archive, collect {collect}: {report.Creators:N0} creators named; {report.Authorities:N0} authority records ({report.NewStrings:N0} new strings), {report.Descriptions:N0} descriptions, {report.Related:N0} of them related to an authority ({report.UnknownCodes:N0} codes the authority file does not have); {report.Occurrences:N0} occurrences written" + (cleared > 0 ? $" ({cleared:N0} earlier ones replaced)" : "") + $"; gone since the last collect: {report.GoneAuthorities} authorities, {report.GoneDescriptions} descriptions");
        return 0;
    }

    case "evaluate":
    {
        // what the rules make of ONE string today, every candidate with its reason, written to the console and not to the store:
        // for tracing why a candidate is or is not on a card (evaluate --string 2705467 [--dataset pmc-2026])
        // --no-store: from the authority files alone, as the string was first decided, without the project's own entities
        if (!long.TryParse(Option("--string"), out var one) || await store.GetSourceStringAsync(one) is not { } s) { Console.Error.WriteLine("evaluate --string <id>: no such string"); return 1; }
        var reconciler = new Reconciler(store, scheme, await SourcesAsync(store, s.Dataset), (await ManifestAsync(store, s.Dataset)).ToOptions());
        var e = await reconciler.EvaluateAsync(s.Dataset, s, includeStore: !args.Contains("--no-store"));
        Console.WriteLine($"{s.Id} {s.Context} \"{s.Raw}\": {e.Outcome} {e.AcceptedMethod}{(e.Truncated ? " (the lookup was cut short)" : "")}; {e.Groups.Count} groups");
        foreach (var g in e.Groups)
            foreach (var m in g.Members)
                Console.WriteLine($"  {g.Score:0.00} {(m.Veto ? "VETO " : "")}{m.Candidate.Label} <{m.Candidate.Uri}> {(m.CitesRecord is null ? "" : "CITES ")}{m.Reason}");
        return 0;
    }
    case "profile":
    {
        // the profile of one string's records as the desk shows it, to the console: for reading what "stands apart" flags
        // (profile --string 2709651)
        if (!long.TryParse(Option("--string"), out var one) || await store.GetSourceStringAsync(one) is not { } s) { Console.Error.WriteLine("profile --string <id>: no such string"); return 1; }
        var all = await store.RecordsToProfileAsync(one);
        if (RecordProfile.Of(all, all.Count, s.Context) is not { } p) { Console.WriteLine($"{s.Id} \"{s.Raw}\": {all.Count} records, too few to profile"); return 0; }
        Console.WriteLine($"{s.Id} {s.Context} \"{s.Raw}\": {p.Read} records, {p.From} to {p.To} ({p.Dated} dated)");
        foreach (var f in p.Fields) Console.WriteLine($"  {f.Field} ({f.Distinct} values, {f.Without} without): {string.Join(" · ", f.Top.Select(t => $"{t.Value} ({t.Records})"))}");
        foreach (var a in p.Apart) Console.WriteLine($"  APART {a.Title} ({a.Date}): {a.Why}");
        if (p.ApartInAll > p.Apart.Count) Console.WriteLine($"  and {p.ApartInAll - p.Apart.Count} more apart");
        return 0;
    }
    case "preview":
    {
        // what a reconcile would do with the strings no run has decided yet (a source just collected), written to a file and not to
        // the store: outcome, rule, the candidate taken or first offered, its reason, and the evaluation's own note
        await store.InitialiseAsync();
        var only = Option("--context")?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var outDir = Option("--out") ?? "reports";
        Directory.CreateDirectory(outDir);
        var reconciler = new Reconciler(store, scheme, await SourcesAsync(store, dataset), (await ManifestAsync(store, dataset)).ToOptions());
        var csvPath = Path.Combine(outDir, $"preview-{dataset}-{DateTime.UtcNow:yyyyMMdd-HHmmss}.csv");
        await using var csv = new StreamWriter(csvPath, false, new System.Text.UTF8Encoding(true));
        await csv.WriteLineAsync("context,string_id,string,outcome,method,label,uri,sources,reason,note");
        static string Q(string? x) => x is null ? "" : "\"" + x.Replace("\"", "\"\"") + "\"";
        var tally = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var n = 0;
        foreach (var s in (await store.UndecidedAsync(dataset, int.MaxValue)).Where(s => only is null || only.Contains(s.Context, StringComparer.OrdinalIgnoreCase)))
        {
            var e = await reconciler.EvaluateAsync(dataset, s);
            var top = e.Accepted ?? e.Groups.FirstOrDefault();
            var label = e.Outcome == Outcome.MatchedStore ? e.StoreMatch?.Label : top?.Best.Candidate.Label;
            var key = $"{s.Context,-16} {e.Outcome,-13} {e.AcceptedMethod}";
            tally[key] = tally.GetValueOrDefault(key) + 1;
            await csv.WriteLineAsync(string.Join(",", s.Context, s.Id, Q(s.Raw), e.Outcome, e.AcceptedMethod, Q(label), Q(e.Outcome == Outcome.MatchedStore ? e.StoreMatch?.Id : top?.Best.Candidate.Uri), Q(top is null ? null : string.Join(" ", top.Sources)), Q(top?.Best.Reason), Q(e.Note)));
            if (++n % 500 == 0) Console.Error.WriteLine($"  {n:N0} strings");
        }
        await csv.FlushAsync();
        foreach (var (k, v) in tally) Console.WriteLine($"{k,-48} {v,6}");
        Console.WriteLine($"{n:N0} undecided strings previewed; rows written to {Path.GetFullPath(csvPath)}");
        return 0;
    }

    case "resplit-headings":
    {
        // finding 112: the dry run lists every compound heading whose split changes under the hyphen rules, old parts and new; nothing is written
        var progress = new Progress<string>(m => Console.Error.WriteLine("  " + m));
        if (!args.Contains("--apply"))
        {
            var report = await new HeadingResplit(store).DryRunAsync(dataset, progress);
            foreach (var c in report.Changes)
                Console.WriteLine($"  [{c.Rule}] {c.Heading.Raw}" + Environment.NewLine + $"        was: {string.Join(" | ", c.OldParts)}" + Environment.NewLine + $"        now: {string.Join(" | ", c.NewParts)}");
            Console.WriteLine($"dataset {dataset}: {report}");
            return 0;
        }
        // --apply: a run of its own, the reconciler with the project's indexes, so the new parts and the headings read whole are decided now
        var manifestOptions = (await ManifestAsync(store, dataset)).ToOptions();
        var sources = await SourcesAsync(store, dataset);
        var run = await store.StartRunAsync(dataset, null, "{\"pass\":\"resplit-headings\"}");
        var reconciler = new Reconciler(store, scheme, sources, manifestOptions);
        var applied = await new HeadingResplit(store).ApplyAsync(dataset, reconciler, run.Id, progress);
        foreach (var o in applied.Orphans) Console.WriteLine($"  no heading carries {o} now");
        await store.FinishRunAsync(run.Id, null, applied.ToString());
        Console.WriteLine($"run {run.Id}: {applied}");
        return 0;
    }

    case "cleanup-parts":
    {
        // finding 112's fragments: strings of the part contexts no heading carries (listed; --apply deletes them with their decisions and placeholders)
        var options = (await ManifestAsync(store, dataset)).ToOptions();
        var contexts = HeadingResplit.PartContexts(options);
        var (orphans, deleted, placeholders) = await new HeadingResplit(store).RemoveOrphanPartsAsync(dataset, contexts, args.Contains("--apply"));
        foreach (var o in orphans) Console.WriteLine($"  {o.Context,-14} {o.Raw}");
        Console.WriteLine(args.Contains("--apply")
            ? $"dataset {dataset}: {deleted} fragment strings deleted with their decisions, {placeholders} placeholders removed"
            : $"dataset {dataset}: {orphans.Count} strings of {string.Join(", ", contexts)} that no heading carries; add --apply to delete them with their decisions and placeholders");
        return 0;
    }

    // count-records --dataset X: sets each string's count to the number of records it stands in, as a collect now does at its end
    // (no collector kept it before 2026-12-23). Changes no decision.
    case "count-records":
    {
        Console.WriteLine($"dataset {dataset}: the count of records corrected for {await store.CountStringRecordsAsync(dataset):N0} strings");
        return 0;
    }

    // places-abroad --dataset X [--home "United Kingdom"]: the list of the check "places matched outside the home country", read
    // only. --home tries a home place the project's rules do not name (a count before the rules say it).
    case "places-abroad":
    {
        var project = await store.GetProjectAsync(dataset);
        var manifest = project is null ? ProjectManifest.PmcDefault : ProjectManifest.FromJson(project.ManifestJson);
        var home = Option("--home") ?? manifest.HomePlace;
        if (string.IsNullOrWhiteSpace(home)) { Console.WriteLine($"dataset {dataset}: its rules name no home place, so nothing is listed; give --home to count for one"); return 0; }
        var curation = new CurationService(store, scheme, new Reconciler(store, scheme, [], manifest.ToOptions()));
        var listed = await curation.PlacesMatchedAbroadAsync(dataset, home);
        foreach (var x in listed)
            Console.WriteLine($"  {x.Label,-22} {x.Strings.Sum(t => t.Records),5} records  matched in {x.MatchedChain}  |  at home: {string.Join("; ", x.Homes.Take(3).Select(h => h.Chain))}{(x.Homes.Count > 3 ? $" and {x.Homes.Count - 3} more" : "")}");
        Console.WriteLine($"dataset {dataset}: {listed.Count} places the rules matched outside {home} where a place of the name is in it ({listed.Count(x => x.Homes.Count == 1)} with one such place)");
        return 0;
    }

    // dead-before --dataset X: the list of the check "authors who had died before the book", read only: each person the rules stood
    // a maker's or an agent's string on who had died before a record of that string, where the Library of Congress has another
    // person of the name alive and adult at the record; the list's own order, and how long the reading took
    case "dead-before":
    {
        var project = await store.GetProjectAsync(dataset);
        var manifest = project is null ? ProjectManifest.PmcDefault : ProjectManifest.FromJson(project.ManifestJson);
        var curation = new CurationService(store, scheme, new Reconciler(store, scheme, [], manifest.ToOptions()));
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var listed = await curation.DeadBeforeAsync(dataset, show: 2);
        clock.Stop();
        foreach (var x in listed)
            Console.WriteLine($"  {x.Sort}  {x.Label,-44} d. {x.Died}  {x.Waiting,3} later record{(x.Waiting == 1 ? " " : "s")}  {x.Namesakes.Count,2} of the name alive then"
                + $"  |  {string.Join("; ", x.Records.Select(r => $"{r.Year} \"{r.Raw}\" {(r.Record.Title is { Length: > 48 } t ? t[..48] + "…" : r.Record.Title)}"))}"
                + $"  |  {string.Join("; ", x.Namesakes.Take(2).Select(n => n.Label + (n.HolderId is null ? "" : " (in the project)")))}");
        Console.WriteLine($"dataset {dataset}: {listed.Count} people the rules matched who had died before a record of theirs, with another of the name alive then; {listed.Sum(x => x.Waiting)} records"
            + $" (in the list's order: {listed.Count(x => x.Sort == 0)} where a title does not name them and the string gives a role, {listed.Count(x => x.Sort == 1)} where a title does not name them,"
            + $" {listed.Count(x => x.Sort == 2)} where every title names them, {listed.Count(x => x.Sort == 3)} whose string carries the year of death); read in {clock.Elapsed.TotalSeconds:0.0} s");
        return 0;
    }

    case "settle-merged":
    {
        var project = await store.GetProjectAsync(dataset);
        var curation = new CurationService(store, scheme, new Reconciler(store, scheme, [], (project is null ? ProjectManifest.PmcDefault : ProjectManifest.FromJson(project.ManifestJson)).ToOptions()));
        var apply = args.Contains("--apply");
        var settled = await curation.SettleResolvedAsync(dataset, Option("--reviewer") ?? "settle-merged", apply);
        foreach (var (s, e) in settled) Console.WriteLine($"  {s.Decision.Method,-7} {s.String.Context,-16} {s.String.Raw}  ->  {e.Label} ({e.Status.ToString().ToLowerInvariant()}, {e.Id})");
        Console.WriteLine(apply ? $"dataset {dataset}: {settled.Count} strings decided as human onto the entity their placeholder was merged into"
            : $"dataset {dataset}: {settled.Count} strings whose queued or minted decision points at an entity that is no longer a placeholder; add --apply to decide them as human");
        return 0;
    }

    case "cleanup-orphans":
    {
        var removed = await store.RemoveOrphanProvisionalsAsync(dataset);
        Console.WriteLine($"dataset {dataset}: {removed} orphaned provisional entities removed");
        return 0;
    }

    case "build-project":
    {
        // a project built from its sources end to end (doc 10's pipeline runner, step 4; the clean slate's third prerequisite,
        // 2026-11-29): the project made under its own address, its strings collected (or imported first), one reconcile, the
        // records collected again for the parts the reconcile made, and the sixth check's list. Each step is this tool run again
        // with that step's arguments, its output to a file of its own; the first step to fail stops the build.
        var address = Option("--base");
        var library = Option("--library"); var keywords = Option("--keywords");
        var archiveAuthorities = Option("--archive-authorities"); var archiveDescriptions = Option("--archive-descriptions");
        var collect = Option("--collect") ?? DateTime.Now.ToString("yyyy-MM-dd");
        var marc = Option("--marc");
        var export = Option("--export");
        if (export is not null && (marc is not null || library is not null || archiveAuthorities is not null || Option("--rules") is null))
        { Console.Error.WriteLine("--export <file> builds a project by its OWN rules: give --rules <rules.json> (rules-from-advice writes its first form; a person confirms it), and not --marc, --library or --archive-authorities."); return 2; }
        if (library is null && archiveAuthorities is null && marc is null && export is null) { Console.Error.WriteLine("Give --library <export.xml>, --archive-authorities <authorities.xml>, --marc <export.mrc> or --export <export.xml> --rules <rules.json>."); return 2; }
        if (marc is not null && (library is not null || archiveAuthorities is not null)) { Console.Error.WriteLine("--marc builds a project of MARC records by MARC's rules: not with --library or --archive-authorities, whose rules are another project's."); return 2; }
        if (await store.GetProjectAsync(dataset) is null && address is null) { Console.Error.WriteLine($"Project {dataset} is new: give --base <the address its entities are minted under>."); return 2; }
        if (dataset == "pmc" && !args.Contains("--yes")) { Console.Error.WriteLine("That is the working project. A build takes back nothing but adds strings and runs a reconcile: say --yes if it is meant."); return 2; }
        var log = Path.Combine(Option("--out") ?? "reports", $"build-{dataset}-{DateTime.Now:yyyyMMdd-HHmmss}");
        Directory.CreateDirectory(log);
        var self = Environment.GetCommandLineArgs()[0];
        var steps = new List<(string Name, string[] Args)>();
        var common = new[] { "--dataset", dataset }.Concat(address is null ? [] : new[] { "--base", address }).ToArray();
        if (Option("--rules") is { } ownRules && ((marc is null && export is null) || !File.Exists(ownRules))) { Console.Error.WriteLine(marc is null && export is null ? "--rules goes with --marc or --export." : $"No file {ownRules}."); return 2; }
        string[] projectStep = export is not null ? ["manifest", "--use-rules", Option("--rules")!, .. common] : ["manifest", marc is null ? "--use-default" : "--use-marc", .. Option("--rules") is { } rf ? new[] { "--rules", rf } : [], .. common];
        // where home is (the owner, 2026-12-23, after a trial's bare "Boston" went to Massachusetts): the rules prefer a place of
        // the name at home, and the check of places matched abroad needs it; a build is where a new project is first asked
        if (Option("--home") is { } homeGiven) projectStep = [.. projectStep, "--home", homeGiven];
        else if (marc is not null || export is not null) Console.WriteLine("NO HOME PLACE given (--home \"United Kingdom\"): a place name that several countries have will not prefer the one at home, and the check of places matched abroad will list nothing. It can be said later: manifest --home, or the workbench's Settings page.");
        steps.Add(("project", projectStep));
        string[] Marc(bool create) => ["collect-marc", "--file", marc!, "--system", "library", "--collect", collect, .. create ? new[] { "--create" } : [], .. common];
        string[] Export(bool create) => ["collect-export", "--file", export!, "--system", "library", "--collect", collect, .. create ? new[] { "--create" } : [], .. common];
        if (marc is not null) steps.Add(("collect-marc", Marc(create: true)));
        if (export is not null) steps.Add(("collect-export", Export(create: true)));
        // THE OUTPUT PROFILE AND THE EXPORT FOR THE WRITING (the owner, 2026-12-23): the project's first output profile is drafted
        // from the file it is built from, and the file is left where the back end reads exports, under the project's name, so
        // that the workbench can write the output with no terminal. The folder is the back end's own (--exports, or the
        // Api__Folders__Exports its environment gives it): there is no second place for files. Without it the profile is still
        // drafted, and the build says plainly that the output will have to be asked for with the export's name.
        if ((marc ?? export) is { } built)
        {
            var exports = Option("--exports") ?? Environment.GetEnvironmentVariable("Api__Folders__Exports");
            string? exportName = null;
            if (string.IsNullOrWhiteSpace(exports))
                Console.WriteLine("NO FOLDER OF EXPORTS given (--exports <the back end's folder of exports>, or Api__Folders__Exports): the output profile is drafted, but the workbench's \"Write the output\" cannot find the file. Copy it there and build again with --exports, or ask the job \"write-output\" with the export's name.");
            else if (!File.Exists(built)) { Console.Error.WriteLine($"No file {built}."); return 2; }
            else
            {
                exportName = $"{dataset}-{Path.GetFileName(built)}";
                var into = Path.Combine(exports, exportName);
                Directory.CreateDirectory(exports);
                // the project's own copy, written again at each build: a newer export replaces the one before
                if (!string.Equals(Path.GetFullPath(into), Path.GetFullPath(built), StringComparison.OrdinalIgnoreCase)) File.Copy(built, into, overwrite: true);
                Console.WriteLine($"the export is left for the writing of the output as \"{exportName}\", in the back end's folder of exports");
            }
            steps.Add(("output-profile", ["output-profile", "--for-project", "--file", built, "--system", "library", .. exportName is null ? [] : new[] { "--export-name", exportName }, .. common]));
        }
        if (args.Contains("--import-legacy")) steps.Add(("import", ["import-legacy", .. common]));
        string[] Library(bool create) => ["collect-records", "--file", library!, "--system", "library", "--collect", collect, .. keywords is null ? [] : new[] { "--keywords", keywords }, .. create ? new[] { "--create" } : [], .. common];
        string[] Archive() => ["collect-archive", "--authorities", archiveAuthorities!, .. archiveDescriptions is null ? [] : new[] { "--descriptions", archiveDescriptions }, "--collect", collect, .. common];
        if (library is not null) steps.Add(("collect-library", Library(create: true)));
        if (archiveAuthorities is not null) steps.Add(("collect-archive", Archive()));
        // THE FAMILIES, BEFORE THE RECONCILE (the owner, 2026-12-01: "before the reconcile"): what a person said of the families
        // of names is read by the reconcile (names kept as different are not decided together) and carried out after it (the names
        // of one thing on one entity). A project of which nothing has been said yet STOPS here for a person, its strings collected:
        // the Families page is where a project learns its recurring names, and `--from reconcile` takes the build up again.
        // `--families-from <project>` brings another project's kept families instead (a clean slate, to measure them);
        // `--no-families` builds without.
        if (Option("--families-from") is { } familiesFrom) steps.Add(("families-from", ["manifest", "--families-from", familiesFrom, .. common]));
        if (!args.Contains("--no-families")) steps.Add(("families-kept", ["families-kept", .. common]));
        steps.Add(("reconcile", ["reconcile", .. common]));
        if (!args.Contains("--no-families"))
        {
            steps.Add(("house-rules", ["house-rules", "--apply", .. common]));
            steps.Add(("families-divide", ["families-divide", "--apply", .. common]));
            steps.Add(("families-join", ["families-apply", "--apply", .. common]));
            // a second pass: the divide's strings, decided again, and the names the join freed may now follow their thing
            steps.Add(("families-join-again", ["families-apply", "--apply", .. common]));
            steps.Add(("families-check", ["families-check", .. common]));
        }
        if (marc is not null) steps.Add(("collect-marc-again", Marc(create: false)));
        if (export is not null) steps.Add(("collect-export-again", Export(create: false)));
        if (library is not null) steps.Add(("collect-library-again", Library(create: false)));
        if (archiveAuthorities is not null) steps.Add(("collect-archive-again", Archive()));
        // (an export read by its own rules has no field known to name the makers: the step is passed over for it)
        if (export is null) steps.Add(("find-cited", ["find-cited", "--context", marc is null ? "persauthorfull" : "person", .. common]));
        steps.Add(("stats", ["stats", .. common]));
        var n = 0;
        // --from <step>: the steps before it are passed over (a build that stopped for the families, or failed, taken up again)
        var from = Option("--from");
        if (from is not null && steps.All(x => x.Name != from)) { Console.Error.WriteLine($"No step \"{from}\": the steps are {string.Join(", ", steps.Select(x => x.Name))}."); return 2; }
        var skipping = from is not null;
        foreach (var (name, stepArgs) in steps)
        {
            n++;
            if (skipping && name != from) { Console.WriteLine($"         {n} of {steps.Count}: {name} passed over (--from {from})"); continue; }
            skipping = false;
            var file = Path.Combine(log, $"{n}-{name}.txt");
            var started = DateTime.Now;
            Console.WriteLine($"{started:HH:mm:ss} {n} of {steps.Count}: {name}");
            using var p = new System.Diagnostics.Process { StartInfo = new System.Diagnostics.ProcessStartInfo("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false } };
            p.StartInfo.ArgumentList.Add(self);
            foreach (var a in stepArgs) p.StartInfo.ArgumentList.Add(a);
            await using var writer = new StreamWriter(file) { AutoFlush = true };
            string? last = null;
            p.OutputDataReceived += (_, e) => { if (e.Data is not null) { lock (writer) writer.WriteLine(e.Data); last = e.Data; } };
            p.ErrorDataReceived += (_, e) => { if (e.Data is not null) lock (writer) writer.WriteLine(e.Data); };
            p.Start(); p.BeginOutputReadLine(); p.BeginErrorReadLine();
            await p.WaitForExitAsync();
            p.WaitForExit();
            Console.WriteLine($"{DateTime.Now:HH:mm:ss}   {(p.ExitCode == 0 ? "done" : "FAILED")} in {DateTime.Now - started:hh\\:mm\\:ss}: {(last is null ? "" : last.Length > 220 ? last[..220] : last)}");
            if (name == "families-kept" && p.ExitCode == 3)
            {
                Console.WriteLine($"THE BUILD STOPS FOR A PERSON: {last}");
                Console.WriteLine($"Open the workbench's Families page for {dataset}, keep the families that matter, then: build-project ... --from reconcile   (or --no-families to build without)");
                return 0;
            }
            if (p.ExitCode != 0) { Console.Error.WriteLine($"The build stopped at {name}: see {Path.GetFullPath(file)}"); return 1; }
        }
        Console.WriteLine($"project {dataset} built; each step's output is in {Path.GetFullPath(log)}");
        return 0;
    }

    case "match-published":
    {
        // the addresses another project published the same things under, given to this project's entities
        var from = Option("--from");
        if (from is null) { Console.Error.WriteLine("Give --from <the project whose addresses are published>."); return 2; }
        await store.InitialiseAsync();
        var m = await store.MatchPublishedAsync(dataset, from);
        Console.WriteLine($"dataset {dataset}, against {from}: {m.ByIdentifier + m.ByStrings:N0} entities take a published address ({m.ByIdentifier:N0} sharing an identifier of a source, {m.ByStrings:N0} by their strings where one has none); {m.Differs:N0} pairs share strings and are aligned to different things (nothing carried); {m.EntitiesWithout:N0} of this project's entities in use have no published address; {m.AddressesUnclaimed:N0} of {from}'s entities in use are claimed by none.");
        return 0;
    }

    case "export-decisions":
    {
        // what people decided at the desk, said by field and text and by what each entity is, for another project to replay
        var project = await store.GetProjectAsync(dataset);
        var hand = new HandDecisions(store, scheme, new Reconciler(store, scheme, [], (project is null ? ProjectManifest.PmcDefault : ProjectManifest.FromJson(project.ManifestJson)).ToOptions()));
        var file = await hand.ExportAsync(dataset);
        var outPath = Option("--out") ?? Path.Combine("reports", $"hand-{dataset}-{DateTime.Now:yyyyMMdd-HHmmss}.json");
        await File.WriteAllTextAsync(outPath, System.Text.Json.JsonSerializer.Serialize(file, HandDecisions.Json));
        Console.WriteLine($"dataset {dataset}: {file.Decisions.Count:N0} decisions ({string.Join(", ", file.Decisions.GroupBy(d => d.Kind).Select(g => $"{g.Key} {g.Count():N0}"))}; {file.Decisions.Sum(d => d.Records.Count):N0} records decided for themselves), {file.Overrides.Count:N0} overrides, {file.HyphenatedNames.Count:N0} hyphenated names, {file.Notes.Count:N0} notes on strings; written to {Path.GetFullPath(outPath)}");
        return 0;
    }

    case "replay-decisions":
    {
        // the file's decisions set beside this project's own; --apply makes those that do not already agree
        var path = Option("--file");
        if (path is null || !File.Exists(path)) { Console.Error.WriteLine("Give --file <the json export-decisions wrote>."); return 2; }
        var file = System.Text.Json.JsonSerializer.Deserialize<HandFile>(await File.ReadAllTextAsync(path), HandDecisions.Json)!;
        if (file.Dataset == dataset) { Console.Error.WriteLine($"The file is {dataset}'s own decisions: replay them onto another project (--dataset)."); return 2; }
        var project = await store.GetProjectAsync(dataset);
        var manifest = project is null ? ProjectManifest.PmcDefault : ProjectManifest.FromJson(project.ManifestJson);
        var hand = new HandDecisions(store, scheme, new Reconciler(store, scheme, await SourcesAsync(store, dataset), manifest.ToOptions()));
        var apply = args.Contains("--apply");
        var report = await hand.ReplayAsync(dataset, file, apply, new Progress<string>(m => Console.Error.WriteLine("  " + m)));
        Console.WriteLine(apply ? $"dataset {dataset}: the decisions of {file.Dataset} replayed" : $"dataset {dataset}: the decisions of {file.Dataset} compared, nothing written (--apply writes)");
        foreach (var (context, standing, count) in report.ByStanding()) Console.WriteLine($"  {context,-16} {standing,-16} {count,6:N0}");
        Console.WriteLine($"  overrides: {report.OverridesApplied:N0} applied, {report.OverridesMissing:N0} without a string or a source identifier; records decided for themselves: {report.RecordsApplied:N0} applied, {report.RecordsMissing:N0} not; hyphenated names: {report.HyphensApplied:N0}; notes: {report.NotesApplied:N0} applied, {report.NotesMissing:N0} without a string");
        var outPath = Path.Combine(Option("--out") ?? "reports", $"replay-{dataset}-{DateTime.Now:yyyyMMdd-HHmmss}.csv");
        static string Csv(string? v) => v is null ? "" : "\"" + v.Replace("\"", "\"\"") + "\"";
        await File.WriteAllLinesAsync(outPath, new[] { "context,raw,standing,rule_method,rule_label,hand_label,applied" }.Concat(report.Outcomes.Select(o => string.Join(",", Csv(o.Context), Csv(o.Raw), Csv(o.Standing), Csv(o.RuleMethod), Csv(o.RuleLabel), Csv(o.HandLabel), Csv(o.Applied)))));
        Console.WriteLine($"  each string: {Path.GetFullPath(outPath)}");
        return 0;
    }

    case "export-overrides":
    {
        var project = await store.GetProjectAsync(dataset);
        var curation = new CurationService(store, scheme, new Reconciler(store, scheme, [], (project is null ? ProjectManifest.PmcDefault : ProjectManifest.FromJson(project.ManifestJson)).ToOptions()));
        var json = await curation.ExportOverridesJsonAsync(dataset);
        var outPath = Option("--out");
        if (outPath is null) Console.WriteLine(json); else { await File.WriteAllTextAsync(outPath, json); Console.WriteLine($"written to {Path.GetFullPath(outPath)}"); }
        return 0;
    }

    case "reindex-labels":
    {
        await store.InitialiseAsync();
        var progress = new Progress<string>(m => Console.Error.WriteLine($"  {m}"));
        var (entities, records) = await store.ReindexLabelsAsync(Option("--source"), progress);
        Console.WriteLine($"lookup keys rewritten for {entities:N0} entities and {records:N0} authority records" + (Option("--source") is { } src ? $" of source {src}" : "") + " (rows already current were left alone)");
        return 0;
    }

    // a trial (2026-12-01): the words of a source's labels indexed, and a search by words to try it
    case "index-words":
    {
        var src = Option("--source") ?? throw new ArgumentException("--source <ulan|loc|...> is required");
        await store.InitialiseAsync();
        var (took, size) = await store.EnsureWordIndexAsync(src);
        Console.WriteLine($"source {src}: the words of its labels are indexed; {took.TotalSeconds:N0} s, {size}");
        return 0;
    }

    case "search-words":
    {
        var src = Option("--source") ?? throw new ArgumentException("--source is required");
        var q = Option("--q") ?? throw new ArgumentException("--q \"words\" is required");
        await store.InitialiseAsync();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var found = await store.FindAuthoritiesByWordsAsync(q.Split(' ', StringSplitOptions.RemoveEmptyEntries), src, Option("--type"), 25, args.Contains("--prefix"));
        Console.WriteLine($"\"{q}\" in {src}: {found.Count} found in {sw.ElapsedMilliseconds} ms");
        foreach (var r in found) Console.WriteLine($"  {r.Label}  [{r.Type}]  {r.Uri}");
        return 0;
    }

    // the sources' records of WORKS asked about the records of the strings still undecided, a few a string, three seconds between
    // calls: hours for a project, once, the answers kept (the owner, 2026-12-01: his 2024 run was rate-limited so, "at the expense
    // of a run taking hours or even days. This is not necessarily a bad thing if it reduces human work later"). It decides nothing:
    // what a work names is shown on the string's card. Safe to stop and to run again: a record asked is not asked twice.
    // works-report --dataset X [--context persauthorfull]: what the lookup through the works found, counted as a list of the desk
    // would hold it (step 6 (g), 2026-12-11). Reads only: asks no one, decides nothing.
    case "works-report":
    {
        await store.InitialiseAsync();
        var only = Option("--context") ?? "persauthorfull";
        var reconciler = new Reconciler(store, scheme, [], (await ManifestAsync(store, dataset)).ToOptions());
        var lookup = new WorkLookup(store);
        var counts = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var examples = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        void Count(string what, string example) { counts[what] = counts.GetValueOrDefault(what) + 1; if (!examples.TryGetValue(what, out var l)) examples[what] = l = []; if (l.Count < 6) l.Add(example); }
        foreach (var method in new[] { DecisionMethod.Queued, DecisionMethod.Minted })
        {
            long after = 0;
            while (true)
            {
                var page = await store.DecidedStringsAsync(dataset, method, only, after, 500);
                if (page.Count == 0) break;
                foreach (var item in page)
                {
                    after = item.String.Id;
                    var readAs = reconciler.Read(item.String).Text;
                    var (says, asked, records) = await lookup.ForAsync(item.String, readAs);
                    if (!readAs.Contains(',')) says = [];   // as the card and the lists: only a name written "surname, forename" is judged
                    if (asked == 0) { Count($"{method}: none of its records asked", item.String.Raw); continue; }
                    var mayBe = says.Where(x => x.MayBe).ToList();
                    if (mayBe.Count == 0) { Count($"{method}: asked, " + (says.Count == 0 ? "the works name no one" : "the works name only others"), item.String.Raw); continue; }
                    // the part the desk's list would put it in (WorksNames.Part: the list's own condition)
                    var part = WorksNames.Part(mayBe.Select(x => x.Agent.AgentUri).Distinct(StringComparer.Ordinal).ToList(), item.Decision.EvidenceJson)!;
                    var what = method == DecisionMethod.Minted && part == WorksNames.Absent ? "one who may be the person, and the card has no such candidate (minted: in no list of the desk yet)" : WorksNames.Lists.First(l => l.Key == part).Title;
                    Count($"{method}: {what}", $"{item.String.Raw}  ->  {mayBe[0].Agent.AgentLabel}  [{asked} of {records} records asked]");
                }
            }
        }
        // THE TEST THE STORE HOLDS: strings a person has since decided, where the works name exactly one who may be the person.
        // Did the person choose that one? (An entity is followed through its merges.)
        {
            long after = 0;
            while (true)
            {
                var page = await store.DecidedStringsAsync(dataset, DecisionMethod.Human, only, after, 500);
                if (page.Count == 0) break;
                foreach (var item in page)
                {
                    after = item.String.Id;
                    var (says, asked, _) = await lookup.ForAsync(item.String, reconciler.Read(item.String).Text);
                    var mayBe = says.Where(x => x.MayBe).ToList();
                    if (asked == 0 || mayBe.Count != 1 || item.Decision.EntityId is null) continue;
                    var entity = await store.GetEntityAsync(item.Decision.EntityId);
                    for (var hops = 0; entity?.MergedInto is { } into && hops < 10; hops++) entity = await store.GetEntityAsync(into);
                    var what = entity is null ? "decided by a person: the entity is gone"
                        : entity.Equivalents.Any(q => q.Uri == mayBe[0].Agent.AgentUri) ? "decided by a person: AS THE ONE THE WORKS NAME"
                        : entity.Equivalents.Any(q => q.Source == WorkLookup.Source) ? "decided by a person: as ANOTHER Library of Congress record than the one the works name"
                        : entity.Equivalents.Count > 0 ? "decided by a person: as something with other identifiers and no Library of Congress one"
                        : "decided by a person: kept as the project's own, with no identifier";
                    Count(what, $"{item.String.Raw}  ->  works: {mayBe[0].Agent.AgentLabel}; the person chose: {entity?.Label}");
                }
            }
        }
        Console.WriteLine($"dataset {dataset}, {only}: the lookup through the works beside the cards as the last run left them. Nothing asked, nothing decided.");
        foreach (var (what, n) in counts)
        {
            Console.WriteLine($"{n,7:N0}  {what}");
            if (!what.Contains("the works name") && !what.Contains("none of its records") && !what.Contains("AS THE ONE")) foreach (var x in examples[what]) Console.WriteLine($"           {x}");
        }
        return 0;
    }

    // works-rule --dataset X [--context persauthorfull] [--out file.tsv] [--apply | --take-back]: A DRY RUN unless --apply of the rule for the one a work's record names
    // (WorkRule, which says what it asks). What it would decide, record by record, and why it leaves the rest; and, for the names a
    // person has decided, whether the rule would have chosen as they did. Reads only: asks no one, decides nothing.
    case "works-rule":
    {
        await store.InitialiseAsync();
        var only = Option("--context") ?? "persauthorfull";
        var reconciler = new Reconciler(store, scheme, [], (await ManifestAsync(store, dataset)).ToOptions());
        var rule = new WorkRule(store, reconciler);
        // --take-back: everything that stands by the rule in the project is given back as it stood before; a person's decisions are not touched
        if (args.Contains("--take-back"))
        {
            var (names, records) = await rule.TakeBackAsync(dataset);
            Console.WriteLine($"project {dataset}: taken back, {names:N0} names the rule had decided whole and {records:N0} records' own decisions.");
            return 0;
        }
        // --apply: what the dry run shows is decided. The owner's word first, each time.
        if (args.Contains("--apply"))
        {
            var done = (await rule.RunAsync(dataset, only, apply: true)).Where(o => o.Applied > 0).ToList();
            Console.WriteLine($"project {dataset}, {only}: decided by a work's record, {done.Count:N0} names ({done.Count(o => o.Whole):N0} whole), {done.Sum(o => o.Applied):N0} records. Listed among the checks (\"work\"); works-rule --take-back gives them all back.");
            return 0;
        }
        var counts = new SortedDictionary<string, (int Strings, int Records)>(StringComparer.Ordinal);
        var rows = new List<string> { "standing\tstring\traw\theading\twould\trecords decided\tof records\ttitles" };
        void Count(string what, int records) { var c = counts.GetValueOrDefault(what); counts[what] = (c.Strings + 1, c.Records + records); }
        foreach (var o in await rule.RunAsync(dataset, only, apply: false))
        {
            var would = o.Condition is null ? "LEFT: " + o.Left : (o.Whole ? "decide the name" : "decide some records") + " (" + o.Condition + ")";
            Count($"{o.Standing,-7} {would}", o.Records.Select(r => (r.System, r.RecordId)).Distinct().Count());
            rows.Add($"{o.Standing}\t{o.String.Id}\t{o.String.Raw}\t{o.HeadingLabel}\t{would}\t{o.Records.Select(r => (r.System, r.RecordId)).Distinct().Count()}\t{o.AllRecords}\t{string.Join(" | ", o.Records.Select(r => r.RecordTitle).Distinct().Take(3))}");
        }
        // the names a person decided: would the rule have decided, and as they did?
        long after = 0;
        while (true)
        {
            var page = await store.DecidedStringsAsync(dataset, DecisionMethod.Human, only, after, 500);
            if (page.Count == 0) break;
            foreach (var item in page)
            {
                after = item.String.Id;
                if (item.Decision.EntityId is null || await rule.JudgeAsync(item) is not { Condition: not null } o) continue;
                var entity = await store.GetEntityAsync(item.Decision.EntityId);
                for (var hops = 0; entity?.MergedInto is { } into && hops < 10; hops++) entity = await store.GetEntityAsync(into);
                var chose = entity is not null && entity.Equivalents.Any(q => q.Uri == o.HeadingUri);
                Count($"a person ({item.Decision.Reviewer}) decided, and the rule would have: {(chose ? "the SAME" : "ANOTHER")}", o.Records.Count);
                rows.Add($"human {item.Decision.Reviewer} {(chose ? "same" : "OTHER")}\t{item.String.Id}\t{item.String.Raw}\t{o.HeadingLabel}\t{o.Condition}\t{o.Records.Count}\t{o.AllRecords}\tchose: {entity?.Label}");
            }
        }
        Console.WriteLine($"dataset {dataset}, {only}: the rule for the one a work's record names, a dry run. Nothing asked, nothing decided.");
        Console.WriteLine("strings  records");
        foreach (var (what, c) in counts) Console.WriteLine($"{c.Strings,7:N0}  {c.Records,7:N0}  {what}");
        if (Option("--out") is { } file) { await File.WriteAllLinesAsync(file, rows); Console.WriteLine($"{rows.Count - 1:N0} rows written to {file}"); }
        return 0;
    }

    // publisher-rule --dataset X [--context publisher] [--out file.tsv] [--apply | --take-back [--method publisher-place|publisher-body]]:
    // A DRY RUN unless --apply of the two rules for a publisher that waits with exactly one body among its candidates
    // (PublisherRule: the heading names the place of its records; or a firm ahead of people of the name, for names of two words
    // or more). It reads the candidates each waiting name already has; nothing is asked of any source. --take-back gives every
    // name the rules decided back as it stood. Read 2026-12-23: the first rule none plainly wrong of 40; the second 4 wrong and
    // 5 that could not be told of 40 before the limit of two words.
    case "publisher-rule":
    {
        await store.InitialiseAsync();
        var only = Option("--context") ?? "publisher";
        var manifest = await ManifestAsync(store, dataset);
        var rule = new PublisherRule(store, new Reconciler(store, scheme, [], manifest.ToOptions()), manifest);
        if (args.Contains("--take-back"))
        {
            var taken = await rule.TakeBackAsync(dataset, Option("--method"));
            Console.WriteLine($"project {dataset}: taken back, {taken:N0} names the publishers' rules had decided; each waits again as it did.");
            return 0;
        }
        var apply = args.Contains("--apply");
        var outcomes = await rule.RunAsync(dataset, only, apply);
        var rows = new List<string> { "rule\trecords\tname as written\tthe body\tits record\twhy, or why it is left\tplaces of its records\tstring" };
        foreach (var o in outcomes.OrderBy(o => o.Method is null ? 1 : 0).ThenBy(o => o.Method, StringComparer.Ordinal).ThenByDescending(o => o.Records).ThenBy(o => o.String.Raw, StringComparer.Ordinal))
            rows.Add($"{o.Method ?? "LEFT"}\t{o.Records}\t{o.String.Raw}\t{o.BodyLabel}\t{o.BodyUri}\t{o.Reason ?? o.Left}\t{string.Join(" / ", o.Places.Take(6).Select(p => $"{p.Place} ({p.Records})"))}\t{o.String.Id}");
        Console.WriteLine($"project {dataset}, field {only} (its place: {rule.PlaceField(only)}): the publishers' rules, " + (apply ? "APPLIED." : "a dry run. Nothing asked, nothing decided."));
        Console.WriteLine("  names  records");
        foreach (var g in outcomes.GroupBy(o => o.Method is null ? "left: " + o.Left : (apply ? "decided, " : "would decide, ") + o.Method).OrderBy(g => g.Key.StartsWith("left", StringComparison.Ordinal) ? 1 : 0).ThenBy(g => g.Key, StringComparer.Ordinal))
            Console.WriteLine($"{g.Count(),7:N0}  {g.Sum(o => o.Records),7:N0}  {g.Key}");
        if (apply) Console.WriteLine("publisher-rule --take-back gives them all back (or one rule's, with --method).");
        if (Option("--out") is { } file) { await File.WriteAllLinesAsync(file, rows); Console.WriteLine($"{rows.Count - 1:N0} rows written to {file}"); }
        return 0;
    }

    // unreferenced-entities --dataset X --since <time> [--apply]: the entities made since a time that nothing refers to (the
    // leavings of decisions taken back before Undo removed them itself). Lists them; removes them only with --apply.
    case "unreferenced-entities":
    {
        await store.InitialiseAsync();
        if (Option("--since") is not { } sinceText || !DateTimeOffset.TryParse(sinceText, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal, out var since))
        { Console.Error.WriteLine("unreferenced-entities: --since <time, UTC unless it says> is required."); return 2; }
        var apply = args.Contains("--apply");
        var found = await store.UnreferencedEntitiesAsync(dataset, since, null, apply);
        foreach (var (id, label) in found) Console.WriteLine($"  {id}  {label}");
        Console.WriteLine($"project {dataset}: {found.Count:N0} entities made since {since:u} that nothing refers to{(apply ? ", REMOVED" : "; --apply removes them")}.");
        return 0;
    }

    case "lookup-works":
    {
        await store.InitialiseAsync();
        var only = Option("--context") ?? "persauthorfull";
        var limit = int.TryParse(Option("--limit"), out var lw) ? lw : int.MaxValue;
        var reconciler = new Reconciler(store, scheme, [], (await ManifestAsync(store, dataset)).ToOptions());
        var lookup = new WorkLookup(store);
        int strings = 0, asked = 0, named = 0, mayBe = 0;
        var started = DateTime.Now;
        foreach (var method in new[] { DecisionMethod.Queued, DecisionMethod.Minted })
        {
            long after = 0;
            while (strings < limit)
            {
                var page = await store.DecidedStringsAsync(dataset, method, only, after, 200);
                if (page.Count == 0) break;
                foreach (var item in page)
                {
                    after = item.String.Id;
                    if (strings >= limit) break;
                    var now = await lookup.AskAsync(item.String);
                    if (now == 0) continue; // asked on an earlier run
                    strings++; asked += now;
                    var (says, _, _) = await lookup.ForAsync(item.String, reconciler.Read(item.String).Text);
                    if (says.Count > 0) named++;
                    if (says.Any(x => x.MayBe)) mayBe++;
                    if (strings % 25 == 0) Console.Error.WriteLine($"  {strings:N0} strings, {asked:N0} records asked; a work names someone for {named:N0}, one who may be the string's for {mayBe:N0}; {(DateTime.Now - started).TotalMinutes:N0} min");
                }
            }
        }
        Console.WriteLine($"dataset {dataset}, {only}: {strings:N0} undecided strings, {asked:N0} of their records asked of the Library of Congress's works; a work names someone for {named:N0} strings, and someone who may be the string's person for {mayBe:N0}. Shown on their cards; nothing decided.");
        return 0;
    }

    // the project's house rules read against its records, and with --apply each record decided by its place (the owner,
    // 2026-12-01: the auction houses are several entities and several branches)
    // member --dataset X [--login L [--role reviewer|operator|owner] | --login L --remove]: who may open the project, and one
    // added, changed or taken off. A project made by build-project has no members, so nobody can open it in the workbench until
    // one is named here (or by an owner on its Members page).
    case "member":
    {
        await store.InitialiseAsync();
        if (!args.Contains("--dataset")) throw new ArgumentException("--dataset <project> is required");
        if (await store.GetProjectAsync(dataset) is null) { Console.Error.WriteLine($"No project {dataset}."); return 2; }
        if (Option("--login") is { } login)
        {
            if (args.Contains("--remove")) { await store.RemoveMembershipAsync(dataset, login); Console.WriteLine($"project {dataset}: {login} is no longer a member."); }
            else
            {
                var role = Option("--role") ?? ProjectRole.Reviewer;
                await store.UpsertUserAsync(login, null);
                await store.SetMembershipAsync(dataset, login, role);
                Console.WriteLine($"project {dataset}: {login} is a member, as {role}.");
            }
        }
        var members = await store.MembershipsAsync(dataset);
        Console.WriteLine(members.Count == 0 ? $"project {dataset} has no members: nobody can open it in the workbench." : $"project {dataset}: " + string.Join(", ", members.Select(m => $"{m.Login} ({m.Role})")));
        return 0;
    }

    // remove-project --dataset X: what the project holds, table by table, and nothing removed. With --remove --confirm X (the
    // name said a second time) all of it goes, in one transaction. The sources' records are no project's and stay.
    case "remove-project":
    {
        await store.InitialiseAsync();
        if (!args.Contains("--dataset")) throw new ArgumentException("--dataset <project> is required: there is no default project to remove");
        var confirm = Option("--confirm");
        var remove = args.Contains("--remove");
        if (remove && confirm != dataset) { Console.WriteLine($"nothing removed: --remove needs --confirm {dataset} (the project's name, said again)."); return 1; }
        // the project's own files in the back end's folder of exports (those the back end named "<project>-...": what it was
        // started from in the workbench, and what was added since) go with it: read from its rules BEFORE they are removed
        var exportsFolder = Option("--exports") ?? Environment.GetEnvironmentVariable("Api__Folders__Exports");
        var ownFiles = (await store.GetProjectAsync(dataset))?.ManifestJson is { } savedRules
            ? LinkedArtNet.Alignment.Jobs.ProjectRuns.OwnExportFiles(dataset, ProjectManifest.FromJson(savedRules), exportsFolder) : [];
        var removal = await store.RemoveProjectAsync(dataset, remove);
        Console.WriteLine($"project {dataset} {(removal.Removed ? "held, and all of it is now removed" : "holds")}:");
        foreach (var (table, rows) in removal.Holds) Console.WriteLine($"  {rows,12:N0}  {table}");
        if (exportsFolder is null) Console.WriteLine("  its files in the back end's folder of exports: not looked for (--exports <folder>, or Api__Folders__Exports, says where)");
        else
        {
            foreach (var file in ownFiles)
            {
                var gone = false;
                if (removal.Removed) try { File.Delete(file); gone = true; } catch (IOException) { }
                Console.WriteLine($"  {new FileInfo(file).Name}: its own file in the folder of exports{(gone ? ", removed" : removal.Removed ? ", NOT removed (it could not be)" : "")}");
            }
            if (ownFiles.Count == 0) Console.WriteLine("  no file of its own in the folder of exports");
        }
        if (removal.PointedAtByOthers > 0) { Console.WriteLine($"REFUSED: {removal.PointedAtByOthers:N0} decisions or entities of OTHER projects point at this project's entities; nothing removed."); return 1; }
        if (!removal.Removed) Console.WriteLine($"nothing removed (--remove --confirm {dataset} removes it; it cannot be undone).");
        return 0;
    }

    // families-subjects --dataset X: the strings of the SUBJECT fields (those that may name a body among other things) that name a
    // body of a kept family: their text, or their text without a final bracket, is a name of the family. Counted, to decide how a
    // kept family should speak for a body named as a subject (the owner, 2026-12-02: "yes, I think so"). Reads only.
    case "families-subjects":
    {
        await store.InitialiseAsync();
        var manifest = await ManifestAsync(store, dataset);
        var subjects = FamilyFields.Subjects(manifest);
        Console.WriteLine($"subject fields: {string.Join(", ", subjects)}");
        var strings = await store.StringsWithRecordsAsync(dataset, subjects);
        Console.WriteLine($"{strings.Count:N0} strings in them");
        int all = 0, exact = 0, bracket = 0;
        foreach (var rule in manifest.Families.Where(f => !f.Left))
        {
            var found = FamilyFields.SubjectNames(rule.Names, strings).ToList();
            if (found.Count == 0) continue;
            Console.WriteLine($"\n== {rule.Key}: {found.Count} subject strings");
            foreach (var x in found.OrderByDescending(x => x.Records))
            {
                var same = x.Folded == x.Base;
                all++; if (same) exact++; else bracket++;
                var known = rule.Names.Contains(x.Folded, StringComparer.Ordinal);
                Console.WriteLine($"   {x.Records,6:N0}  \"{x.Raw}\" in {x.Field}  {(same ? "IS the name" : $"with its bracket off is \"{x.Base}\"")}; that name is {(rule.ThingOf(x.Base) is { } t ? $"of the thing \"{t.Name}\"" : "apart")}{(known && !same ? "; the whole text is itself a name of the family" : "")}");
            }
        }
        Console.WriteLine($"\nIN ALL: {all} subject strings name a body of a kept family: {exact} by the very name, {bracket} with a bracket added.");
        return 0;
    }

    // families --dataset X [--top 30] [--seed "national gallery"]: the names of bodies that hold the same core word or phrase, found
    // from the strings alone (no authority asked, no decision read), the family of most records first. Reads only.
    case "families":
    {
        await store.InitialiseAsync();
        var manifest = await ManifestAsync(store, dataset);
        var (bodies, others) = FamilyFields.Of(manifest);
        var found = Families.Find(FamilyFields.Names(manifest, await store.StringsWithRecordsAsync(dataset, bodies)), await store.StringTextsAsync(dataset, others));
        var seed = Option("--seed") is { } wanted ? string.Join(' ', Families.Fold(wanted)) : null;
        var top = int.TryParse(Option("--top"), out var n) ? n : 30;
        Console.WriteLine($"project {dataset}: {found.Count:N0} families among the names in {string.Join(", ", bodies)}");
        // --ids: one line a family (its key, its records, the ids of its names' strings), for a count made outside
        if (args.Contains("--ids")) { foreach (var f in found) Console.WriteLine($"FAMILY\t{string.Join("+", f.Seeds)}\t{f.Records}\t{string.Join(',', f.Names.SelectMany(x => x.StringIds))}"); return 0; }
        foreach (var f in seed is null ? found.Take(top) : found.Where(f => f.Seeds.Contains(seed)))
        {
            Console.WriteLine($"\n{string.Join(" + ", f.Seeds.Take(5))}{(f.Seeds.Count > 5 ? " ..." : "")}: {f.Names.Count:N0} names in {f.Records:N0} records");
            foreach (var name in f.Names.Take(seed is null ? 7 : 40)) Console.WriteLine($"    {name.Records,7:N0}  {name.Raw}{(name.Bare ? "   (the name alone)" : "")}");
        }
        return 0;
    }

    // families-check --dataset X: what was said of the families (the workbench's Families page, kept in the manifest) held against
    // how the strings stand now: the things said to be one that stand on several entities, the names of a thing still waiting, and
    // the names kept apart that stand on one entity. Reads only.
    case "families-check":
    {
        await store.InitialiseAsync();
        var manifest = await ManifestAsync(store, dataset);
        var checks = await FamilyCheck.RunAsync(store, dataset, manifest);
        if (checks.Count == 0) { Console.WriteLine($"project {dataset}: nothing has been said of any family."); return 0; }
        // --rules: every string of a kept family read again under the rules as they are, the store's entities with them: which the
        // rule "kept apart" would send to the desk, and what each of the others comes out as. Reads only.
        if (args.Contains("--rules"))
        {
            var rr = new Reconciler(store, scheme, await SourcesAsync(store, dataset), manifest.ToOptions());
            int read = 0, held = 0; var outcomes = new Dictionary<string, int>();
            foreach (var c in checks)
                foreach (var st in c.Standing.Values.SelectMany(v => v).DistinctBy(v => v.String.Id))
                {
                    if (await store.GetSourceStringAsync(st.String.Id) is not { } whole) continue;
                    var ev = await rr.EvaluateAsync(dataset, whole);
                    read++; outcomes[ev.Outcome.ToString()] = outcomes.GetValueOrDefault(ev.Outcome.ToString()) + 1;
                    if (ev.Note is { } note && note.Contains("family", StringComparison.Ordinal)) { held++; Console.WriteLine($"  KEPT APART  [{c.Rule.Key}] \"{whole.Raw}\" in {whole.Context} ({st.Records:N0} records; stands by {st.Method} on {st.Entity?.Label ?? "nothing"}): {note}"); }
                }
            Console.WriteLine($"\n{read} strings of the kept families read again: {held} the rules would now send to the desk as kept apart; outcomes {string.Join(", ", outcomes.OrderByDescending(kv => kv.Value).Select(kv => $"{kv.Key} {kv.Value}"))}. Nothing changed.");
            return 0;
        }
        LinkedArtNet.Alignment.Jobs.FamilyRuns.CheckSummary(checks, Console.WriteLine);
        return 0;
    }

    // families-apply --dataset X [--family christie] [--apply]: JOIN and DECIDE for the things kept on the Families page. Without
    // --apply it says what it would do and changes nothing. A thing's entity is the one holding most of its records, or a house
    // rule's own default; an entity holding nothing but the thing's names is merged into it; from an entity that holds other names
    // too only the thing's strings move; waiting strings follow; a name a house rule decides by record is left to the rule.
    case "families-apply":
    {
        await store.InitialiseAsync();
        var manifest = await ManifestAsync(store, dataset);
        var project = await store.GetProjectAsync(dataset);
        var own = project?.IdentifierBase is { Length: > 0 } ib ? ProjectManifest.FromJson(project.ManifestJson).Scheme(ib) : scheme;
        var reconciler = new Reconciler(store, own, [], manifest.ToOptions());
        await LinkedArtNet.Alignment.Jobs.FamilyRuns.JoinAsync(store, dataset, manifest, own, reconciler, Option("--family"), args.Contains("--apply"), Console.WriteLine);
        return 0;
    }

    // families-part --dataset X [--family K] [--apply]: PART for the families: an entity that holds two things a person kept as
    // different, or a thing and a name apart. The side the entity's identifiers are named as keeps it; the others' strings are
    // taken off and decided again without it; an entity whose identifiers are named as two sides is held for a person. Without
    // --apply it changes nothing.
    case "families-part":
    {
        await store.InitialiseAsync();
        var manifest = await ManifestAsync(store, dataset);
        var project = await store.GetProjectAsync(dataset);
        var own = project?.IdentifierBase is { Length: > 0 } ib ? ProjectManifest.FromJson(project.ManifestJson).Scheme(ib) : scheme;
        var reconciler = new Reconciler(store, own, await SourcesAsync(store, dataset), manifest.ToOptions());
        var applier = new FamilyApply(store, reconciler, new ReviewService(store, own, reconciler), new CurationService(store, own, reconciler));
        var only = Option("--family");
        var plans = (await applier.PlanPartAsync(dataset, manifest)).Where(pl => only is null || pl.Family == only).ToList();
        if (plans.Count == 0) { Console.WriteLine($"project {dataset}: no entity holds what was kept as different."); return 0; }
        foreach (var family in plans.GroupBy(pl => pl.Family))
        {
            Console.WriteLine($"\n== {family.Key}");
            foreach (var pl in family)
            {
                Console.WriteLine($"  {pl.Entity.Label}  [{pl.Entity.Class}]  {pl.Entity.Id[(pl.Entity.Id.LastIndexOf('/') + 1)..]}");
                foreach (var (uri, label) in pl.Identifiers) Console.WriteLine($"      identifier  {uri}  \"{label ?? "(no record loaded)"}\"");
                foreach (var side in pl.Sides) Console.WriteLine($"      {(side == pl.Keeper ? "KEEPS IT " : pl.Keeper is null ? "         " : "LEAVES   ")} {(side.IsThing ? "thing" : "apart")} \"{side.Name}\": {side.Strings.Count} strings, {side.Records:N0} records{(side.Claims.Count > 0 ? $"; named by {side.Claims.Count} identifier(s)" : "")}: {string.Join("; ", side.Strings.OrderByDescending(x => x.Records).Take(4).Select(x => $"\"{x.String.Raw}\" in {x.String.Context} {x.Records:N0}"))}");
                Console.WriteLine(pl.Held is not null ? $"      HELD: {pl.Held}" : $"      because {pl.Why}");
            }
        }
        Console.WriteLine($"\nIN ALL: {plans.Count} entities hold what was kept as different; {plans.Count(pl => pl.Keeper is not null)} can be parted ({plans.Sum(pl => pl.Leaving.Count)} strings, {plans.Sum(pl => pl.Leaving.Sum(x => x.Records)):N0} records, would leave and be decided again); {plans.Count(pl => pl.Keeper is null)} held for a person.");
        if (!args.Contains("--apply")) { Console.WriteLine("nothing changed (--apply does it)."); return 0; }
        Console.WriteLine($"DONE: {await applier.ApplyPartAsync(dataset, manifest, plans)} strings taken off and decided again.");
        return 0;
    }

    // families-divide --dataset X [--family K] [--apply]: DIVIDE the entities that hold what was kept as different: each identifier
    // follows the thing its own record is named as, to that thing's entity or a new one; the leaving sides' strings follow.
    // Without --apply it changes nothing.
    case "families-divide":
    {
        await store.InitialiseAsync();
        var manifest = await ManifestAsync(store, dataset);
        var project = await store.GetProjectAsync(dataset);
        var own = project?.IdentifierBase is { Length: > 0 } ib ? ProjectManifest.FromJson(project.ManifestJson).Scheme(ib) : scheme;
        var reconciler = new Reconciler(store, own, await SourcesAsync(store, dataset), manifest.ToOptions());
        await LinkedArtNet.Alignment.Jobs.FamilyRuns.DivideAsync(store, dataset, manifest, own, reconciler, Option("--family"), args.Contains("--apply"), Console.WriteLine);
        return 0;
    }

    // overrides-retire --dataset X [--apply]: the overrides (the 2024 lookup table's rows, replayed) that a KEPT FAMILY now covers:
    // the family says what the name is, so the row that said it before is redundant (the owner, 2026-12-02: the families "are
    // essentially a mechanism for creating the equivalent of that table in advance rather than through iterative observation").
    // Without --apply it lists them, and those no kept family covers yet, and removes nothing. With it the covered rows are
    // removed; the strings stay decided as they are, and a later reconcile no longer forces them.
    case "overrides-retire":
    {
        await store.InitialiseAsync();
        var manifest = await ManifestAsync(store, dataset);
        var sides = manifest.Families.Where(f => !f.Left).SelectMany(f => f.Names.Select(n => (Name: n, Family: f.Key, Thing: f.ThingOf(n)?.Name)))
            .GroupBy(x => x.Name, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        var overrides = await store.OverridesAsync(dataset);
        var covered = overrides.Select(o => (Override: o, Side: sides.GetValueOrDefault(string.Join(' ', Families.Fold(o.Normalised))))).ToList();
        foreach (var family in covered.Where(c => c.Side.Family is not null).GroupBy(c => c.Side.Family))
        {
            Console.WriteLine($"\n== {family.Key}: {family.Count()} overrides the family now covers");
            foreach (var thing in family.GroupBy(c => c.Side.Thing ?? "(kept apart)"))
                Console.WriteLine($"   {(thing.Key == "(kept apart)" ? "KEPT APART, though the override sends it to an entity" : "of the thing \"" + thing.Key + "\"")}: {string.Join("; ", thing.Select(c => "\"" + c.Override.Normalised + "\""))}");
        }
        var left = covered.Where(c => c.Side.Family is null).ToList();
        Console.WriteLine($"\nNOT COVERED by any kept family, and left alone: {left.Count} overrides to {left.Select(c => c.Override.Target).Distinct().Count()} entities:");
        foreach (var target in left.GroupBy(c => c.Override.Target).OrderByDescending(g => g.Count()))
            Console.WriteLine($"   {(await store.ResolveEntityAsync(target.Key))?.Label ?? target.Key}: {string.Join("; ", target.Select(c => "\"" + c.Override.Normalised + "\""))}");
        var retire = covered.Where(c => c.Side.Family is not null).Select(c => c.Override).ToList();
        Console.WriteLine($"\nIN ALL: {overrides.Count} overrides; {retire.Count} covered by a kept family; {left.Count} not yet.");
        if (!args.Contains("--apply")) { Console.WriteLine("nothing removed (--apply retires the covered ones)."); return 0; }
        var gone = 0;
        foreach (var o in retire) if (await store.RemoveOverrideAsync(dataset, o.Context, o.Normalised)) gone++;
        Console.WriteLine($"DONE: {gone} overrides retired. The strings stand as they stood.");
        return 0;
    }

    case "house-rules":
    {
        await store.InitialiseAsync();
        var manifest = await ManifestAsync(store, dataset);
        if (manifest.Houses.Count == 0) { Console.WriteLine($"project {dataset} has no house rules in its manifest."); return 0; }
        var apply = args.Contains("--apply");
        var reconciler = new Reconciler(store, scheme, await SourcesAsync(store, dataset), manifest.ToOptions());
        // --take-back: what the rules decided is undone, record by record; a person's own decisions for a record are not touched
        if (args.Contains("--take-back"))
        {
            Console.WriteLine($"project {dataset}: {await new HouseRules(store, reconciler).TakeBackAsync(dataset, manifest.Houses):N0} records' decisions by a house rule taken back.");
            return 0;
        }
        await LinkedArtNet.Alignment.Jobs.FamilyRuns.HouseRulesAsync(store, dataset, manifest, reconciler, apply, Console.WriteLine);
        return 0;
    }

    // families-kept --dataset X: how many families a person has spoken of. Exit 3 when none: the build stops there for a person.
    case "families-kept":
    {
        await store.InitialiseAsync();
        var manifest = await ManifestAsync(store, dataset);
        var kept = manifest.Families.Count(f => !f.Left);
        if (kept == 0) { Console.WriteLine($"project {dataset}: nothing has been said of its families of names yet."); return 3; }
        Console.WriteLine($"project {dataset}: {kept} families kept ({manifest.Families.Sum(f => f.Things.Count)} things of several names, {manifest.Families.Sum(f => f.Relations?.Count ?? 0)} relations); {manifest.Families.Count(f => f.Left)} left.");
        return 0;
    }

    case "manifest":
    {
        // --families-from <project>: what was said of another project's families becomes this project's (its own are replaced).
        // The families are a project's own knowledge; this is for a second project of the same library, or a clean slate.
        if (Option("--families-from") is { } source)
        {
            var project = await store.GetProjectAsync(dataset) ?? throw new InvalidOperationException($"No project {dataset}.");
            var theirs = (await ManifestAsync(store, source)).Families;
            var mine = ProjectManifest.FromJson(project.ManifestJson);
            await store.UpsertProjectAsync(project with { ManifestJson = (mine with { Families = [.. theirs] }).ToJson(), UpdatedAt = DateTimeOffset.UtcNow });
            Console.WriteLine($"project {dataset}: {theirs.Count} families brought from {source}{(mine.Families.Count > 0 ? $", in place of its own {mine.Families.Count}" : "")}.");
            return 0;
        }
        if (Option("--home") is { } homeOnly && Option("--use-rules") is null && !args.Contains("--use-marc") && !args.Contains("--use-default"))
        {
            // where home is, by itself, for a project that stands: nothing else of its rules is touched; "" takes it away
            var project = await store.GetProjectAsync(dataset) ?? throw new InvalidOperationException($"No project {dataset}.");
            var mine = ProjectManifest.FromJson(project.ManifestJson);
            var home = string.IsNullOrWhiteSpace(homeOnly) ? null : homeOnly.Trim();
            await store.UpsertProjectAsync(project with { ManifestJson = (mine with { HomePlace = home }).ToJson(), UpdatedAt = DateTimeOffset.UtcNow });
            Console.WriteLine($"project {dataset}: its home place is {(home is null ? "not said" : "\"" + home + "\"")}{(mine.HomePlace is { } was && was != home ? $" (it was \"{was}\")" : "")}. Strings already decided are not read again by this: the next reconcile reads with it, and the check of places matched abroad lists by it now.");
            return 0;
        }
        if (Option("--use-rules") is { } useRules)
        {
            // the rules of a project whose export is not MARC: a file a person has read and confirmed (rules-from-advice writes its first form)
            var project = await store.GetProjectAsync(dataset);
            var now = DateTimeOffset.UtcNow;
            var before = project?.ManifestJson is null ? null : ProjectManifest.FromJson(project.ManifestJson);
            var kept = before?.Families ?? [];
            var rules = ProjectManifest.FromJson(File.ReadAllText(useRules)) with { Families = kept };
            // where home is: given on the line, else what the file says, else what the project had said
            rules = rules with { HomePlace = Option("--home") ?? rules.HomePlace ?? before?.HomePlace };
            if (before?.Output.Count > 0 && rules.Output.Count == 0) rules = rules with { Output = before.Output };
            if (rules.Record is null || rules.Readings.Count == 0) { Console.Error.WriteLine("--use-rules: the file must say which field names a record (\"record\") and have at least one reading."); return 2; }
            if (rules.Readings.FirstOrDefault(r => !rules.Contexts.ContainsKey(r.Context)) is { } lost) { Console.Error.WriteLine($"--use-rules: the reading of {lost.From} names the context \"{lost.Context}\", which is not defined."); return 2; }
            var json = rules.ToJson();
            await store.UpsertProjectAsync(project is null ? new Project(dataset, dataset, null, scheme.Base, json, now, now) : project with { ManifestJson = json, UpdatedAt = now });
            Console.WriteLine($"project {dataset}: the rules of {Path.GetFileName(useRules)} are now its saved manifest: {rules.Readings.Count} readings into {rules.Contexts.Count} contexts{(kept.Count > 0 ? $"; what was said of {kept.Count} families is kept" : "")}");
            return 0;
        }
        if (args.Contains("--use-marc"))
        {
            // the rules a project of MARC records starts with (MarcKnowledge.Manifest): nothing of any one collection
            var project = await store.GetProjectAsync(dataset);
            var now = DateTimeOffset.UtcNow;
            var before = project?.ManifestJson is null ? null : ProjectManifest.FromJson(project.ManifestJson);
            var kept = before?.Families ?? [];
            // what the project has said of its own output and of the shape of its addresses is not MARC's to replace: it stays
            var rules = LinkedArtNet.Alignment.Import.MarcKnowledge.Manifest() with { Families = kept, Addresses = before?.Addresses, HomePlace = Option("--home") ?? before?.HomePlace };
            if (before?.Output.Count > 0) rules = rules with { Output = before.Output };
            // --rules <file>: what THIS project says of its own records on top of MARC's rules: contexts of its own and the fields
            // read into them (a JSON file of "contexts" and "readings", as a manifest writes them). Until the workbench has a
            // page for it, the file is how a project's own knowledge of a field is given; MARC's own contexts are not replaced.
            var own = Option("--rules") is { } rulesFile ? ProjectManifest.FromJson(File.ReadAllText(rulesFile)) : null;
            if (own is not null)
            {
                if (own.Contexts.Keys.FirstOrDefault(rules.Contexts.ContainsKey) is { } taken) { Console.Error.WriteLine($"--rules: the context \"{taken}\" is one of MARC's own; a project's context needs a name of its own."); return 2; }
                if (own.Readings.FirstOrDefault(r => !own.Contexts.ContainsKey(r.Context) && !rules.Contexts.ContainsKey(r.Context)) is { } lost) { Console.Error.WriteLine($"--rules: the reading of {lost.From} names the context \"{lost.Context}\", which is not defined."); return 2; }
                rules = rules with { Contexts = new Dictionary<string, ContextRuleJson>(rules.Contexts.Concat(own.Contexts), StringComparer.OrdinalIgnoreCase), Readings = own.Readings };
                // the shape of the project's addresses ("addresses" in the file) is its own to say; it holds for entities minted from then on
                if (own.Addresses is { Count: > 0 }) rules = rules with { Addresses = own.Addresses };
                if (own.Output.Count > 0) rules = rules with { Output = own.Output };
            }
            var json = rules.ToJson();
            await store.UpsertProjectAsync(project is null ? new Project(dataset, dataset, null, scheme.Base, json, now, now) : project with { ManifestJson = json, UpdatedAt = now });
            Console.WriteLine($"project {dataset}: the rules for MARC records are now its saved manifest{(own is null ? "" : $", with {own.Readings.Count} readings and {own.Contexts.Count} contexts of its own")}{(kept.Count > 0 ? $"; what was said of {kept.Count} families is kept" : "")}{(rules.Addresses is { Count: > 0 } ? $"; addresses of its own shape ({string.Join(", ", rules.Addresses.Select(a => $"{a.Key}: {a.Value}"))})" : "")}{(rules.Output.Count > 0 ? $"; {rules.Output.Count} output profiles kept" : "")}");
            return 0;
        }
        if (args.Contains("--use-default"))
        {
            var project = await store.GetProjectAsync(dataset);
            var now = DateTimeOffset.UtcNow;
            // what a person said of the families is the project's own knowledge, not the library's rules: it stays
            var kept = project?.ManifestJson is null ? [] : ProjectManifest.FromJson(project.ManifestJson).Families;
            var json = (ProjectManifest.PmcDefault with { Families = kept }).ToJson();
            // say what is being replaced before it goes (the owner, 2026-11-06, told the command would print the drift and shown only that it saved)
            var replaced = project?.ManifestJson is null ? ["no saved manifest"] : ProjectManifest.FromJson(project.ManifestJson).Differences(ProjectManifest.PmcDefault, "the saved manifest", "the library rules");
            Console.WriteLine(replaced.Count == 0 ? $"project {dataset}: the saved manifest already equals the PMC library rules; saved again unchanged" : $"project {dataset}: replacing {string.Join("; ", replaced)}");
            await store.UpsertProjectAsync(project is null ? new Project(dataset, dataset, null, scheme.Base, json, now, now) : project with { ManifestJson = json, UpdatedAt = now });
            Console.WriteLine($"project {dataset}: the PMC library rules are now its saved manifest{(kept.Count > 0 ? $"; what was said of {kept.Count} families is kept" : "")}");
            return 0;
        }
        Console.WriteLine((await ManifestAsync(store, dataset)).ToJson());
        return 0;
    }

    case "align-through-wikidata":
    {
        // the pass over the legacy alignments (2026-11-06): aligned entities with a Wikidata item and no local record gain the TGN,
        // LoC, ULAN and AAT records their item names, one per source, as a run of its own (undo-run takes it back)
        var run = await store.StartRunAsync(dataset, null, "{\"pass\":\"through-wikidata\"}");
        Console.Error.WriteLine($"run {run.Id}: through wikidata over {dataset}");
        var progress = new Progress<string>(m => Console.Error.WriteLine($"  {DateTime.Now:HH:mm:ss} {m}"));
        var report = await new ThroughWikidata(store).RunAsync(dataset, run.Id, progress);
        await store.FinishRunAsync(run.Id, System.Text.Json.JsonSerializer.Serialize(report), report.ToString());
        Console.WriteLine($"run {run.Id}: {report}");
        foreach (var a in report.Ambiguous) Console.WriteLine($"  left alone: {a}");
        return 0;
    }

    case "align-through-headings":
    {
        // the pass over the thin places (2026-11-24): a place with a library heading and no gazetteer's or Wikidata's identifier gains
        // the one item that names its heading, and the item's one TGN record. Without --apply it writes nothing and lists what it would do
        var apply = args.Contains("--apply");
        var run = apply ? await store.StartRunAsync(dataset, null, "{\"pass\":\"through-headings\"}") : null;
        Console.Error.WriteLine(apply ? $"run {run!.Id}: through headings over {dataset}" : $"through headings over {dataset}: a dry run, nothing is written (--apply writes)");
        var progress = new Progress<string>(m => Console.Error.WriteLine($"  {DateTime.Now:HH:mm:ss} {m}"));
        var report = await new ThroughHeadings(store).RunAsync(dataset, run?.Id, progress);
        if (run is not null) await store.FinishRunAsync(run.Id, System.Text.Json.JsonSerializer.Serialize(new { report.Read, report.Given, report.AddedBySource, report.NoHeading, report.NoItem, leftAlone = report.LeftAlone.Count }), report.ToString());
        Console.WriteLine($"{(run is null ? "dry run" : "run " + run.Id)}: {report}");
        foreach (var g in report.Gave) Console.WriteLine($"  {(apply ? "given" : "would give")}: {g}");
        foreach (var a in report.LeftAlone) Console.WriteLine($"  left alone: {a}");
        return 0;
    }

    case "vacuum":
    {
        // the store's housekeeping, said as it goes; no row changes, only the space and the planner's statistics
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var done = await store.VacuumAsync(new Progress<string>(Console.WriteLine));
        Console.WriteLine($"vacuumed and analysed {done.Count} tables ({string.Join(", ", done.Select(d => d.Table))}) in {sw.Elapsed.TotalSeconds:0}s");
        return 0;
    }

    // the strings standing by their name on an entity that states no years, where the string states years and a source has a record of
    // the name with them: listed, and with --apply the ones the rules now accept are decided again (the rest are the desk's and stand)
    case "redecide-dated":
    {
        await store.InitialiseAsync();
        var apply = args.Contains("--apply");
        var reconciler = new Reconciler(store, scheme, await SourcesAsync(store, dataset), (await ManifestAsync(store, dataset)).ToOptions());
        var outDir = Option("--out") ?? "reports";
        Directory.CreateDirectory(outDir);
        var path = Path.Combine(outDir, $"redecide-dated-{dataset}-{DateTime.Now:yyyyMMdd-HHmmss}.csv");
        await using var csv = new StreamWriter(path, false, new System.Text.UTF8Encoding(true));
        static string Q(string? v) => "\"" + (v ?? "").Replace("\"", "\"\"") + "\"";
        await csv.WriteLineAsync("context,string,stands_on,rules_now,would_choose,done");
        int read = 0, found = 0, accepted = 0, moved = 0;
        long after = 0;
        while (true)
        {
            var page = await store.DecidedStringsAsync(dataset, DecisionMethod.ExactName, null, after, 500);
            if (page.Count == 0) break;
            foreach (var item in page)
            {
                after = item.String.Id;
                if (!reconciler.Read(item.String).HasLifespan) continue;
                read++;
                var e = await reconciler.EvaluateAsync(dataset, item.String);
                var old = await store.ResolveEntityAsync(item.Decision.EntityId!);
                // or the rules now take it by its name onto ANOTHER entity, a dated one a sibling string made when it was decided again
                // (the first --apply, 2026-11-29: twelve strings fell off the list this way and stood where they were)
                var toDated = old is not null && old.Lifespan is not { IsEmpty: false } && e.Outcome is Outcome.MatchedStore or Outcome.Accepted && ShadowRun.Judge(old, e) is not (Verdict.Agree or Verdict.OldLocal)
                    && (e.StoreChoice ?? (e.Accepted ?? e.Groups.FirstOrDefault(g => !g.Vetoed))?.Best) is { DatesAgree: true };
                if (!toDated && !e.Groups.SelectMany(g => g.Members).Any(m => m.Reason.Contains("which states no years", StringComparison.Ordinal))) continue;
                found++;
                var best = (e.Accepted ?? e.Groups.FirstOrDefault(g => !g.Vetoed))?.Best.Candidate;
                var done = "";
                if (e.Outcome == Outcome.Accepted || toDated)
                {
                    accepted++;
                    if (apply) { await store.ReopenStringAsync(item.String.Id); await reconciler.ReconcileOneAsync(dataset, item.String); moved++; done = "decided again"; }
                }
                await csv.WriteLineAsync(string.Join(",", Q(item.String.Context), Q(item.String.Raw), Q(old?.Label), Q(e.Outcome.ToString()), Q(best?.Label), Q(done)));
            }
        }
        await csv.FlushAsync();
        Console.WriteLine($"dataset {dataset}: {read:N0} strings that state years stand by their name on an entity; {found:N0} of them on one that states none while a source has the dated record; the rules would now accept {accepted:N0} and leave {found - accepted:N0} to the desk; " + (apply ? $"{moved:N0} decided again" : "nothing changed (--apply decides the accepted ones again)") + $". Listed in {path}");
        return 0;
    }

    // the standing decisions of one rule read again under the rules as they now are, and with --apply the ones that come out
    // otherwise decided again (a string a rule changed after it was decided stands where it was until this is run: a reconcile
    // does not reconsider a decision). Never a person's decision, an override or the import's.
    case "redecide":
    {
        var method = Option("--method");
        string[] rules = [DecisionMethod.ExactName, DecisionMethod.Minted, DecisionMethod.Vote, DecisionMethod.Single, DecisionMethod.ExactSingle, DecisionMethod.Cited, DecisionMethod.Queued];
        if (method is null || !rules.Contains(method)) { Console.Error.WriteLine($"Give --method, one of: {string.Join(", ", rules)}."); return 2; }
        await store.InitialiseAsync();
        var apply = args.Contains("--apply");
        var only = Option("--context");
        var reconciler = new Reconciler(store, scheme, await SourcesAsync(store, dataset), (await ManifestAsync(store, dataset)).ToOptions());
        var outDir = Option("--out") ?? "reports";
        Directory.CreateDirectory(outDir);
        var path = Path.Combine(outDir, $"redecide-{dataset}-{method}-{DateTime.Now:yyyyMMdd-HHmmss}.csv");
        await using var csv = new StreamWriter(path, false, new System.Text.UTF8Encoding(true));
        static string Q(string? v) => "\"" + (v ?? "").Replace("\"", "\"\"") + "\"";
        await csv.WriteLineAsync("context,string,stood_on,rules_now,by,would_choose,became");
        int read = 0, changed = 0;
        var became = new Dictionary<string, int>(StringComparer.Ordinal);
        long after = 0;
        while (true)
        {
            var page = await store.DecidedStringsAsync(dataset, method, only, after, 500);
            if (page.Count == 0) break;
            foreach (var item in page)
            {
                after = item.String.Id;
                read++;
                // a queued string is looked at as a run's second pass looks at it: settled where the rules now decide it, its card left
                // exactly as it is where they do not
                if (method == DecisionMethod.Queued)
                {
                    var q = apply ? await reconciler.ReconsiderQueuedAsync(dataset, item.String) : await reconciler.EvaluateAsync(dataset, item.String);
                    if (q.Outcome is not (Outcome.MatchedStore or Outcome.Accepted)) continue;
                    changed++;
                    var chosen = (q.StoreChoice ?? q.Accepted?.Best)?.Candidate;
                    var how = apply ? q.Outcome.ToString() : "";
                    if (apply) became[how] = became.GetValueOrDefault(how) + 1;
                    await csv.WriteLineAsync(string.Join(",", Q(item.String.Context), Q(item.String.Raw), Q("(at the desk)"), Q(q.Outcome.ToString()), Q(q.Outcome == Outcome.Accepted ? q.AcceptedMethod : ""), Q(chosen?.Label), Q(how)));
                    if (changed % 100 == 0) Console.Error.WriteLine($"  {read:N0} read, {changed:N0} come out otherwise");
                    continue;
                }
                var e = await reconciler.EvaluateAsync(dataset, item.String);
                var old = await store.ResolveEntityAsync(item.Decision.EntityId!);
                // a minted string's own entity answers for it by its name: what the sources now say is asked without the project's
                // entities, and such a string is then decided afresh, from the sources alone
                var afresh = false;
                if (method == DecisionMethod.Minted && old is not null && e.Outcome == Outcome.MatchedStore && e.StoreMatch?.Id == old.Id)
                {
                    e = await reconciler.EvaluateAsync(dataset, item.String, includeStore: false);
                    afresh = true;
                }
                var same = method == DecisionMethod.Minted ? e.Outcome == Outcome.Minted
                    : old is not null && (e.Outcome == Outcome.MatchedStore && e.StoreMatch?.Id == old.Id
                        || e.Outcome is Outcome.Accepted or Outcome.Overridden && e.TargetUris.Any(u => u == old.Id || old.Equivalents.Any(q => q.Uri == u)));
                if (same) continue;
                changed++;
                var best = (e.StoreChoice ?? (e.Accepted ?? e.Groups.FirstOrDefault(g => !g.Vetoed))?.Best)?.Candidate;
                var now = "";
                if (apply)
                {
                    await store.ReopenStringAsync(item.String.Id);
                    now = afresh ? (await reconciler.ReconcileOneAfreshAsync(dataset, item.String)).Outcome.ToString() : (await reconciler.ReconcileOneAsync(dataset, item.String)).ToString();
                    became[now] = became.GetValueOrDefault(now) + 1;
                }
                await csv.WriteLineAsync(string.Join(",", Q(item.String.Context), Q(item.String.Raw), Q(old?.Label), Q(e.Outcome.ToString()), Q(e.Outcome == Outcome.Accepted ? e.AcceptedMethod : ""), Q(best?.Label), Q(now)));
                if (changed % 100 == 0) Console.Error.WriteLine($"  {read:N0} read, {changed:N0} come out otherwise");
            }
        }
        await csv.FlushAsync();
        Console.WriteLine($"dataset {dataset}, decisions by {method}{(only is null ? "" : " in " + only)}: {read:N0} read again, {changed:N0} come out otherwise under the rules as they are; "
            + (apply ? "decided again: " + string.Join(", ", became.OrderByDescending(kv => kv.Value).Select(kv => $"{kv.Value:N0} {kv.Key}")) : "nothing changed (--apply decides them again)") + $". Listed in {path}");
        return 0;
    }

    // joined-names --dataset X [--context publisher] [--out list.tsv] [--apply]: the values of a list field that name several bodies
    // in a phrase ("X in association with Y", "Published for X by Y"). A dry run unless --apply: what each would become, nothing
    // written. --apply saves the rule on the field, states each cut at "and", and decides those values afresh in one run (undo-run
    // takes the decisions back; --take-back takes the rule off the field). The owner's word first.
    case "joined-names":
    {
        await store.InitialiseAsync();
        if (await store.GetProjectAsync(dataset) is not { ManifestJson: not null } joinedProject) { Console.Error.WriteLine($"No project {dataset} with saved rules."); return 2; }
        var joinedRules = ProjectManifest.FromJson(joinedProject.ManifestJson);
        var joinedField = Option("--context") ?? "publisher";
        if (!joinedRules.Contexts.ContainsKey(joinedField)) { Console.Error.WriteLine($"The project's rules have no field \"{joinedField}\"."); return 2; }
        if (args.Contains("--take-back"))
        {
            var field = joinedRules.Contexts[joinedField];
            if (field.Parts is not { Joined: true } on) { Console.WriteLine($"{joinedField}: the rule is not on."); return 0; }
            var off = new Dictionary<string, ContextRuleJson>(joinedRules.Contexts, StringComparer.OrdinalIgnoreCase) { [joinedField] = field with { Parts = on with { Joined = null, ForBy = null, Stated = null } } };
            await store.UpsertProjectAsync(joinedProject with { ManifestJson = (joinedRules with { Contexts = off }).ToJson(), UpdatedAt = DateTimeOffset.UtcNow });
            Console.WriteLine($"{joinedField}: the rule taken off the field ({on.Stated?.Count ?? 0} stated values with it). The decisions made under it stand until their run is undone (undo-run).");
            return 0;
        }
        var joinedProgress = new Progress<string>(m => Console.Error.WriteLine($"  {m}"));
        var joined = await new JoinedNames(store).DryRunAsync(dataset, joinedField, joinedRules, joinedProgress);
        foreach (var line in joined.Summary()) Console.WriteLine(line);
        if (Option("--out") is { } joinedOut) { await File.WriteAllLinesAsync(joinedOut, joined.Lines()); Console.WriteLine($"the list: {joinedOut}"); }
        if (!args.Contains("--apply")) { Console.WriteLine("a dry run: nothing is written (--apply writes)."); return 0; }
        var ruled = JoinedNames.WithRule(joinedRules, joinedField, joined);
        await store.UpsertProjectAsync(joinedProject with { ManifestJson = ruled.ToJson(), UpdatedAt = DateTimeOffset.UtcNow });
        var joinedRun = await store.StartRunAsync(dataset, null, System.Text.Json.JsonSerializer.Serialize(new { pass = "joined-names", field = joinedField }));
        var again = new Reconciler(store, scheme, await SourcesAsync(store, dataset), ruled.ToOptions());
        var done = 0;
        // what a person decided stands: it is listed, and theirs to decide again at the desk
        var byHand = joined.Names.Count(n => n.Method == DecisionMethod.Human);
        if (byHand > 0) Console.WriteLine($"{byHand:N0} values a person decided are left as they are.");
        foreach (var name in joined.Names.Where(n => n.Method is not (DecisionMethod.List or DecisionMethod.Human)))
        {
            // the members no one has decided wait for a reconcile, on the owner's word (2026-12-21)
            await again.ReconcileOneAfreshAsync(dataset, name.String, joinedRun.Id, decideParts: false);
            if (++done % 100 == 0) Console.Error.WriteLine($"  {done:N0} decided afresh");
        }
        await store.FinishRunAsync(joinedRun.Id, null, $"joined names in {joinedField}: {done} values decided afresh as their members");
        Console.WriteLine($"run {joinedRun.Id}: the rule saved on {joinedField}, {done:N0} values decided afresh as their members; the members not seen before wait undecided for a reconcile. Collect the records again for the members to have their records; `undo-run --run {joinedRun.Id}` takes the decisions back.");
        return 0;
    }

    case "undo-run":
    {
        var runId = Option("--run");
        if (runId is null) { Console.Error.WriteLine("Give the run: --run run-..."); return 2; }
        var undone = await store.UndoRunAsync(runId);
        Console.WriteLine($"run {runId} undone: {undone.DecisionsInvalidated} decisions invalidated, {undone.ProvisionalEntitiesRemoved} provisional entities removed");
        return 0;
    }

    default:
        Usage();
        return 2;
}

// The manifest in force: the project's saved one, the PMC default when the project has none. Says so, and says when the
// saved one has drifted from the library's default, which grows with the toolkit (manifest --use-default brings it up to date).
static Task<ProjectManifest> ManifestAsync(IAlignmentStore store, string dataset) =>
    LinkedArtNet.Alignment.Jobs.ProjectRuns.ManifestAsync(store, dataset, line => Console.Error.WriteLine("  " + line));

// The local indexes to ask: the project's manifest names them (the default list when the project has none), and only
// those with records loaded are asked. The 2026-10-19 corpus run never asked lcsh because this list was written by hand.
static Task<IAuthoritySource[]> SourcesAsync(IAlignmentStore store, string dataset) =>
    LinkedArtNet.Alignment.Jobs.ProjectRuns.SourcesAsync(store, dataset, line => Console.Error.WriteLine("  " + line));

static void Usage() => Console.WriteLine(
    """
    Align: the alignment store.
      init                                   create or upgrade the schema (LINKEDART_PG)
      stats [--dataset pmc|all]              counts
      load-getty <file|dir>... --vocab ulan|aat|tgn [--version v]
                                             load a Getty full N-Triples download into the local authority index
      load-loc <file.madsrdf.nt.gz> [--vocab names|subjects] [--version v]
                                             a Library of Congress MADS/RDF file: the Name Authority File (default, index loc)
                                             or the Subject Headings (index lcsh)
                                             load the LC Name Authority File (MADS/RDF N-Triples) into the local authority index
      load-wikidata <latest-truthy.nt.gz> [--sitelinks <wb_items_per_site.sql.gz>] [--version v]
                                             the Wikidata truthy dump, one pass: items carrying a VIAF, LoC, ULAN, TGN, AAT or GND id become
                                             the wikidata index, with English labels, dates and the ids as links; the sitelinks table
                                             gives each a page count for prominence
      reconcile [--dataset] [--limit n] (all undecided strings unless limited) [--accept 0.9] [--review 0.6] [--no-single-source] [--no-unique-exact] [--no-mint]
                [--verbose | --candidates]   decide undecided strings from overrides, the store and the local indexes; --verbose prints a
                                             line per string as it is decided, --candidates the top candidates under each as well
      decisions --run <id> [--method m] [--context c] [--limit 20]
                                             a run's decisions by context and method, then a sample with evidence
      shadow [--dataset] [--method imported] [--context c] [--limit n | --sample n] [--out reports]
                                             re-judge old decisions from scratch (store entities hidden) and compare; CSV of the differences
      audit [--dataset] [--out reports] [--all]
                                             check entities against the local ULAN index, by their ULAN id or through LoC/Wikidata/VIAF links; CSV of the
                                             flagged ones (--all includes the clean gains too)
      manifest [--dataset] [--use-default]   print the manifest in force and whether it matches the PMC library rules;
                                             --use-default saves the library rules as the project's manifest
      align-through-wikidata [--dataset]     the legacy alignments: an aligned entity with a Wikidata item and no record of the local
                                             indexes gains the TGN, LoC, ULAN and AAT records its item names, one per source, as a run
                                             of its own; an item naming two records of one source is listed and left alone
      align-through-headings [--dataset] [--apply]  the thin places: a place with a library heading and no gazetteer's or Wikidata's
                                             identifier gains the one item that names its heading and the item's one TGN record;
                                             lists what it would do, and writes, as a run of its own, only with --apply
      undo-run --run <id>                    take a run back: its decisions, equivalents and unreferenced entities removed
      vacuum                                 vacuum and analyse the store's tables (after pulls, undone runs, or when a page is slow); changes no row
      collect-records --file <export.xml> [--system library] [--collect name] [--per-string n] [--keywords <pmc_subjects_csv.sql>] [--dataset]
                                             the records behind the strings, for the desk: reads a Heritage library export and keeps up
                                             to three example records per string the store knows; a source collected again is replaced;
                                             --keywords reads the cleaned keywords (Yale's work for the project) so the cleaned forms match too
      reindex-labels [--source s]            recompute lookup keys after the key rules change; --source limits the records to one
                                             index (ulan, loc, aat, tgn); rows already current are not rewritten
      merge-duplicates [--dataset] [--class Place,Type] [--apply] [--reviewer r] [--out f]
                                             the one-off pass over duplicate entities of one class and label: a dry run listing every
                                             label with what would merge and what is kept apart; --apply carries it out
      cleanup-orphans [--dataset]            remove provisional entities nothing points at any more
      resplit-headings [--dataset] [--apply] finding 112: the compound headings whose split would change under the hyphen rules
                                             (lower-case after "--" is a hyphen; a bound prefix joins; a one-word head whose join is
                                             a label LCSH or LoC holds with the hyphen), each with its parts as stored and under the
                                             rule, and the leftover rows of an earlier re-split; --apply splits them again as a run of
                                             its own (the old rows removed, the new parts collected and reconciled, the composite
                                             decision written again; a heading with one part left is reconciled whole)
      cleanup-parts [--dataset] [--apply]    the fragments a repaired split leaves behind: strings of the manifest's part contexts
                                             (keywords:head, keywords:sub) that no heading carries, listed; --apply deletes them with
                                             their decisions and examples and removes their placeholders
      settle-merged [--dataset] [--apply] [--reviewer r]
                                             strings whose queued or minted decision points at an entity that is no longer a placeholder
                                             (a person merged their placeholder into it before merges settled strings): listed; --apply
                                             decides them as human, the earlier method kept in the evidence
      export-overrides [--dataset] [--out f] the project's overrides in the pmc-lux JSON shape
      import-legacy [--dataset] [--base]     import the earlier PMC tables (LINKEDART_LEGACY_PG)
        [--reuse-by-equivalent] [--only-referenced] [--version v]
                                             for a second copy of those tables: map authorities onto entities that share
                                             an authority id, add only authorities a new decision needs, tag the version
    """);
