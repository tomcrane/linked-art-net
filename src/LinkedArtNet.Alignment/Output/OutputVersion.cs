using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LinkedArtNet.Alignment.Output;

/// <summary>One document of a kept version: enough to say later that it changed, and whether it gained or lost an identifier, without keeping the document.</summary>
/// <param name="Hash">The first sixteen hex digits of the SHA-256 of the file.</param>
/// <param name="Equivalents">How many <c>equivalent</c> addresses the document has at its top.</param>
public sealed record DocumentMark(string Hash, string? Type, int Equivalents);

/// <summary>
/// A KEPT VERSION of a project's output (the owner, 2026-12-05: "a distinction between a run just to see what comes out, and a
/// versioned run that can be diffed with a previous run"): made from a folder the writers filled WHOLE, it records when, what
/// the writers said of their runs, and a mark for every document. Two versions are compared by their marks alone; the folder
/// of an older one need not be kept.
/// </summary>
public sealed record OutputVersion
{
    public string Dataset { get; init; } = "";
    public DateTimeOffset Made { get; init; }
    public string? Note { get; init; }
    /// <summary>What each writer recorded of its run in the folder (its "*.run" files): the export, the profile, the use, the counts.</summary>
    public List<JsonElement> Runs { get; init; } = [];
    public SortedDictionary<string, DocumentMark> Documents { get; init; } = new(StringComparer.Ordinal);

    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = false, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    public static OutputVersion Read(string path) => JsonSerializer.Deserialize<OutputVersion>(File.ReadAllText(path), Json) ?? throw new InvalidOperationException($"{path} is not a kept version.");
    public void Write(string path) => File.WriteAllText(path, JsonSerializer.Serialize(this, Json));

    /// <summary>What a writer leaves in the folder to say what it did: read back when a version is made of the folder.</summary>
    public static void RecordRun(string folder, string name, object run) =>
        File.WriteAllText(Path.Combine(folder, name + ".run"), JsonSerializer.Serialize(run, new JsonSerializerOptions(Json) { WriteIndented = true }));

    /// <summary>The run records of a folder, and why it cannot be kept as a version, if it cannot: none, or one of only a part.</summary>
    public static (List<JsonElement> Runs, string? Refusal) RunsOf(string folder)
    {
        var runs = Directory.EnumerateFiles(folder, "*.run").Order(StringComparer.Ordinal).Select(f => JsonDocument.Parse(File.ReadAllText(f)).RootElement.Clone()).ToList();
        if (runs.Count == 0) return (runs, "no writer has recorded a run in this folder: nothing says what it holds");
        if (runs.FirstOrDefault(r => r.TryGetProperty("limit", out var l) && l.ValueKind == JsonValueKind.Number) is { ValueKind: JsonValueKind.Object } part)
            return (runs, $"the run \"{(part.TryGetProperty("command", out var c) ? c.GetString() : "?")}\" wrote only a part (a limit was given): a version is of the whole");
        return (runs, null);
    }

    public static OutputVersion Make(string folder, string dataset, string? note, IProgress<string>? progress = null)
    {
        var (runs, _) = RunsOf(folder);
        var marks = new System.Collections.Concurrent.ConcurrentDictionary<string, DocumentMark>();
        var done = 0;
        Parallel.ForEach(Directory.EnumerateFiles(folder, "*.json", SearchOption.AllDirectories), file =>
        {
            var bytes = File.ReadAllBytes(file);
            string? type = null; var equivalents = 0;
            try
            {
                using var doc = JsonDocument.Parse(bytes);
                if (doc.RootElement.TryGetProperty("type", out var t)) type = t.GetString();
                if (doc.RootElement.TryGetProperty("equivalent", out var e) && e.ValueKind == JsonValueKind.Array) equivalents = e.GetArrayLength();
            }
            catch (JsonException) { }
            marks[Path.GetRelativePath(folder, file).Replace(Path.DirectorySeparatorChar, '/')[..^5]] = new(Convert.ToHexString(SHA256.HashData(bytes), 0, 8).ToLowerInvariant(), type, equivalents);
            if (Interlocked.Increment(ref done) % 50_000 == 0) progress?.Report($"{done:N0} documents marked");
        });
        return new OutputVersion { Dataset = dataset, Made = DateTimeOffset.UtcNow, Note = note, Runs = runs, Documents = new(marks, StringComparer.Ordinal) };
    }
}

/// <summary>What differs between two kept versions, by the folder a document is in ("person", "library/work").</summary>
public sealed record VersionChange(
    IReadOnlyDictionary<string, int> Added, IReadOnlyDictionary<string, int> Gone, IReadOnlyDictionary<string, int> Changed, IReadOnlyDictionary<string, int> Same,
    IReadOnlyList<string> GainedIdentifier, IReadOnlyList<string> LostIdentifier, IReadOnlyList<string> GoneDocuments, IReadOnlyList<string> AddedDocuments, IReadOnlyList<string> ChangedDocuments)
{
    public static VersionChange Between(OutputVersion before, OutputVersion after)
    {
        // a document is counted under its first folder, or its first two where the first holds only a few ("library/work",
        // "library/object"; not "object/<a record>")
        var seconds = before.Documents.Keys.Concat(after.Documents.Keys).Select(p => p.Split('/')).Where(s => s.Length > 2).GroupBy(s => s[0]).ToDictionary(g => g.Key, g => g.Select(s => s[1]).Distinct().Take(21).Count());
        string FolderOf(string path)
        {
            var s = path.Split('/');
            return s.Length == 1 ? "" : s.Length > 2 && seconds.GetValueOrDefault(s[0]) <= 20 ? s[0] + "/" + s[1] : s[0];
        }
        var (added, gone, changed, same) = (new SortedDictionary<string, int>(), new SortedDictionary<string, int>(), new SortedDictionary<string, int>(), new SortedDictionary<string, int>());
        var (gained, lost, goneDocs, addedDocs, changedDocs) = (new List<string>(), new List<string>(), new List<string>(), new List<string>(), new List<string>());
        static void Count(SortedDictionary<string, int> d, string k) => d[k] = d.GetValueOrDefault(k) + 1;
        foreach (var (path, mark) in after.Documents)
        {
            if (!before.Documents.TryGetValue(path, out var was)) { Count(added, FolderOf(path)); addedDocs.Add(path); continue; }
            if (was.Hash == mark.Hash) { Count(same, FolderOf(path)); continue; }
            Count(changed, FolderOf(path)); changedDocs.Add(path);
            if (was.Equivalents == 0 && mark.Equivalents > 0) gained.Add(path);
            if (was.Equivalents > 0 && mark.Equivalents == 0) lost.Add(path);
        }
        foreach (var path in before.Documents.Keys) if (!after.Documents.ContainsKey(path)) { Count(gone, FolderOf(path)); goneDocs.Add(path); }
        return new(added, gone, changed, same, gained, lost, goneDocs, addedDocs, changedDocs);
    }

    /// <summary>The comparison as a page of text. <paramref name="whereItWent"/>: for a document that is gone, what the store says became of it (merged into another), if anything.</summary>
    public string Text(OutputVersion before, OutputVersion after, IReadOnlyDictionary<string, string>? whereItWent = null, int examples = 10)
    {
        var w = new StringWriter();
        w.WriteLine($"FROM the version of {before.Made:yyyy-MM-dd HH:mm} ({before.Documents.Count:N0} documents{(before.Note is null ? "" : $"; {before.Note}")})");
        w.WriteLine($"  TO the version of {after.Made:yyyy-MM-dd HH:mm} ({after.Documents.Count:N0} documents{(after.Note is null ? "" : $"; {after.Note}")})");
        foreach (var folder in Added.Keys.Concat(Gone.Keys).Concat(Changed.Keys).Concat(Same.Keys).Distinct().Order(StringComparer.Ordinal))
            w.WriteLine($"  {(folder.Length == 0 ? "(top)" : folder),-22} added {Added.GetValueOrDefault(folder),8:N0}   gone {Gone.GetValueOrDefault(folder),8:N0}   changed {Changed.GetValueOrDefault(folder),8:N0}   the same {Same.GetValueOrDefault(folder),8:N0}");
        w.WriteLine($"entities that GAINED their first identifier: {GainedIdentifier.Count:N0}{(LostIdentifier.Count > 0 ? $"; that LOST every identifier: {LostIdentifier.Count:N0}" : "")}");
        foreach (var p in GainedIdentifier.Take(examples)) w.WriteLine($"    {p}");
        if (LostIdentifier.Count > 0) { w.WriteLine("  lost:"); foreach (var p in LostIdentifier.Take(examples)) w.WriteLine($"    {p}"); }
        var merged = whereItWent is null ? [] : GoneDocuments.Where(whereItWent.ContainsKey).ToList();
        if (GoneDocuments.Count > 0)
        {
            w.WriteLine($"gone: {GoneDocuments.Count:N0}{(whereItWent is null ? "" : $", of which the store says {merged.Count:N0} were merged into another")}");
            foreach (var p in merged.Take(examples)) w.WriteLine($"    {p}  ->  {whereItWent![p]}");
            foreach (var p in GoneDocuments.Except(merged).Take(examples)) w.WriteLine($"    {p}");
        }
        if (AddedDocuments.Count > 0) { w.WriteLine($"added: {AddedDocuments.Count:N0}"); foreach (var p in AddedDocuments.Take(examples)) w.WriteLine($"    {p}"); }
        if (ChangedDocuments.Count > 0) { w.WriteLine($"changed: {ChangedDocuments.Count:N0}"); foreach (var p in ChangedDocuments.Take(examples)) w.WriteLine($"    {p}"); }
        return w.ToString();
    }
}
