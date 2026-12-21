using System.Text;
using System.Text.Json;

namespace LinkedArtNet.Alignment.Output;

/// <summary>
/// AN INDEX OF A WRITTEN OUTPUT (the owner, 2026-12-21: "some way of exploring what the platform has just created"): every
/// document of a folder by its address, with its kind, label and place in an order, and every link from one document of the
/// project to another, so that a document can be shown with WHAT POINTS AT IT (a set's members, the records about a person):
/// the files alone say only what each points to. Made by reading the folder once; kept beside the documents as a file of
/// lines; read whole into memory to answer. It holds nothing the documents do not.
/// </summary>
public sealed class OutputIndex
{
    /// <summary>The index's file in the folder. Its name begins with "_", as every file there that is not a document does.</summary>
    public const string FileName = "_index.tsv";
    private const string Head = "linked-art-output-index";
    private const string Version = "1";
    private const string SortValueTerm = "300456575";

    /// <summary>One document. <c>Sort</c> is what its place among others is read from: its sort value where it has one, else its label.</summary>
    public sealed record Doc(int N, string Address, string File, string Type, string Label, string Sort);

    /// <summary>The documents that point at one, of one kind and by one property: how many.</summary>
    /// <param name="By">The properties from the pointing document's top to the link, as "produced_by/carried_out_by".</param>
    public sealed record Group(string By, string Type, int Count);

    private readonly List<Doc> _docs = [];
    private readonly Dictionary<string, int> _byAddress = new(StringComparer.Ordinal);
    private readonly List<string> _paths = [];
    private readonly Dictionary<int, List<(int Other, int By)>> _in = [], _out = [];
    private readonly Dictionary<int, List<(string Address, int By)>> _missing = [];

    /// <summary>The start of every address of the project's: what makes a link one between two of its documents.</summary>
    public string IdentifierBase { get; private set; } = "";
    public DateTimeOffset Made { get; private set; }
    public IReadOnlyList<Doc> Documents => _docs;
    public int Links { get; private set; }
    /// <summary>Links to an address of the project's that no document of the folder has.</summary>
    public int MissingLinks => _missing.Values.Sum(m => m.Count);

    // ---- making ---------------------------------------------------------------------------------------------------------

    private static string Line(string? text) => (text ?? "").Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ');

    private static IEnumerable<string> DocumentFiles(string folder) =>
        Directory.EnumerateFiles(folder, "*.json", SearchOption.AllDirectories).Where(f => !Path.GetFileName(f).StartsWith('_'));

    private static bool IsTerm(JsonElement classifiedAs, string aat)
    {
        if (classifiedAs.ValueKind != JsonValueKind.Array) return false;
        foreach (var c in classifiedAs.EnumerateArray())
            if (c.ValueKind == JsonValueKind.Object && c.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.String && id.GetString()!.EndsWith("/" + aat, StringComparison.Ordinal)) return true;
        return false;
    }

    private static string? SortOf(JsonElement root)
    {
        if (!root.TryGetProperty("identified_by", out var names) || names.ValueKind != JsonValueKind.Array) return null;
        foreach (var n in names.EnumerateArray())
            if (n.ValueKind == JsonValueKind.Object && n.TryGetProperty("classified_as", out var c) && IsTerm(c, SortValueTerm) && n.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.String)
                return content.GetString();
        return null;
    }

    private static void LinksOf(JsonElement e, string path, string own, string identifierBase, List<(string Address, string By)> found)
    {
        switch (e.ValueKind)
        {
            case JsonValueKind.Array:
                foreach (var item in e.EnumerateArray()) LinksOf(item, path, own, identifierBase, found);
                break;
            case JsonValueKind.Object:
                if (path.Length > 0 && e.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.String && id.GetString() is { } address
                    && address != own && !address.StartsWith(own + "/", StringComparison.Ordinal) && address.StartsWith(identifierBase, StringComparison.Ordinal))
                    found.Add((address, path));
                foreach (var p in e.EnumerateObject())
                    if (p.Value.ValueKind is JsonValueKind.Array or JsonValueKind.Object && p.Name != "@context")
                        LinksOf(p.Value, path.Length == 0 ? p.Name : path + "/" + p.Name, own, identifierBase, found);
                break;
        }
    }

    /// <summary>Reads every document of the folder and writes the index beside them. A file that is not a document with an address is counted and passed over.</summary>
    public static (int Documents, int Links, int Missing, int NotDocuments) Build(string folder, string identifierBase, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        var root = Path.GetFullPath(folder);
        var read = new System.Collections.Concurrent.ConcurrentBag<(string Address, string File, string Type, string Label, string Sort, List<(string Address, string By)> Links)>();
        int done = 0, notDocuments = 0;
        Parallel.ForEach(DocumentFiles(root), new ParallelOptions { CancellationToken = ct }, file =>
        {
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllBytes(file));
                var top = doc.RootElement;
                if (top.ValueKind != JsonValueKind.Object || !top.TryGetProperty("id", out var id) || id.GetString() is not { Length: > 0 } address) { Interlocked.Increment(ref notDocuments); return; }
                var label = top.TryGetProperty("_label", out var l) && l.ValueKind == JsonValueKind.String ? l.GetString()! : "";
                var type = top.TryGetProperty("type", out var t) && t.ValueKind == JsonValueKind.String ? t.GetString()! : "?";
                var links = new List<(string, string)>();
                LinksOf(top, "", address, identifierBase, links);
                read.Add((address, Path.GetRelativePath(root, file).Replace('\\', '/'), type, label, SortOf(top) ?? label, [.. links.Distinct()]));
            }
            catch (JsonException) { Interlocked.Increment(ref notDocuments); }
            var n = Interlocked.Increment(ref done);
            if (n % 20000 == 0) progress?.Report($"{n:N0} documents read for the index");
        });

        var docs = read.OrderBy(d => d.File, StringComparer.Ordinal).ToList();
        var numbers = new Dictionary<string, int>(docs.Count, StringComparer.Ordinal);
        for (var i = 0; i < docs.Count; i++) numbers[docs[i].Address] = i;
        var paths = new Dictionary<string, int>(StringComparer.Ordinal);
        int links2 = 0, missing = 0;
        var temp = Path.Combine(root, FileName + ".making");
        using (var w = new StreamWriter(temp, false, new UTF8Encoding(false)))
        {
            w.Write($"{Head}\t{Version}\t{identifierBase}\t{DateTimeOffset.UtcNow:O}\n");
            foreach (var d in docs) w.Write($"D\t{d.File}\t{Line(d.Type)}\t{Line(d.Label)}\t{Line(d.Sort)}\t{d.Address}\n");
            for (var i = 0; i < docs.Count; i++)
                foreach (var (address, by) in docs[i].Links)
                {
                    if (!paths.TryGetValue(by, out var p)) { paths[by] = p = paths.Count; w.Write($"B\t{by}\n"); }
                    // an address with no document that is just below one that has: a part written inside that document (a group's
                    // formation), so the link is to the document that holds it
                    if (!numbers.TryGetValue(address, out var to) && address.LastIndexOf('/') is var cut && cut > identifierBase.Length && numbers.TryGetValue(address[..cut], out var holder)) to = holder;
                    else if (!numbers.ContainsKey(address)) to = -1;
                    if (to == i) continue;
                    if (to >= 0) { w.Write($"L\t{i}\t{to}\t{p}\n"); links2++; }
                    else { w.Write($"M\t{i}\t{p}\t{address}\n"); missing++; }
                }
        }
        File.Move(temp, Path.Combine(root, FileName), overwrite: true);
        progress?.Report($"index made: {docs.Count:N0} documents, {links2:N0} links between them, {missing:N0} links to an address with no document");
        return (docs.Count, links2, missing, notDocuments);
    }

    /// <summary>Whether the folder has an index, and whether a writer has written there since it was made.</summary>
    public static (bool Exists, bool Stale) StateOf(string folder)
    {
        var file = Path.Combine(folder, FileName);
        if (!File.Exists(file)) return (false, false);
        var made = File.GetLastWriteTimeUtc(file);
        return (true, Directory.EnumerateFiles(folder, "*.run").Any(run => File.GetLastWriteTimeUtc(run) > made));
    }

    // ---- reading --------------------------------------------------------------------------------------------------------

    public static OutputIndex Load(string folder)
    {
        var index = new OutputIndex();
        using var r = new StreamReader(Path.Combine(folder, FileName), Encoding.UTF8);
        var head = (r.ReadLine() ?? "").Split('\t');
        if (head.Length < 4 || head[0] != Head || head[1] != Version) throw new InvalidDataException("The folder's index is not one this version reads: make it again.");
        index.IdentifierBase = head[2];
        index.Made = DateTimeOffset.Parse(head[3], System.Globalization.CultureInfo.InvariantCulture);
        static List<T> ListOf<T>(Dictionary<int, List<T>> all, int key) => all.TryGetValue(key, out var list) ? list : all[key] = [];
        while (r.ReadLine() is { } line)
        {
            if (line.Length < 2) continue;
            var f = line.Split('\t');
            switch (f[0])
            {
                case "D" when f.Length >= 6:
                    index._byAddress[f[5]] = index._docs.Count;
                    index._docs.Add(new(index._docs.Count, f[5], f[1], f[2], f[3], f[4]));
                    break;
                case "B" when f.Length >= 2: index._paths.Add(f[1]); break;
                case "L" when f.Length >= 4:
                    int from = int.Parse(f[1]), to = int.Parse(f[2]), by = int.Parse(f[3]);
                    ListOf(index._in, to).Add((from, by));
                    ListOf(index._out, from).Add((to, by));
                    index.Links++;
                    break;
                case "M" when f.Length >= 4: ListOf(index._missing, int.Parse(f[1])).Add((f[3], int.Parse(f[2]))); break;
            }
        }
        return index;
    }

    /// <summary>The document at an address, or at a file's path below the folder ("person/123.json", "person/123").</summary>
    public Doc? Find(string addressOrPath)
    {
        if (_byAddress.TryGetValue(addressOrPath, out var n)) return _docs[n];
        var path = addressOrPath.Trim('/');
        if (path.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) path = path[..^5];
        if (_byAddress.TryGetValue(IdentifierBase.TrimEnd('/') + "/" + path, out n)) return _docs[n];
        // an address just below a document's names a part written inside it: the document that holds it
        return path.LastIndexOf('/') is var cut and > 0 && _byAddress.TryGetValue(IdentifierBase.TrimEnd('/') + "/" + path[..cut], out n) ? _docs[n] : null;
    }

    /// <summary>Whether an address is one of the project's, so that a link to it is a link within the output.</summary>
    public bool IsOwn(string address) => address.StartsWith(IdentifierBase, StringComparison.Ordinal);

    /// <summary>What a document is in, and what that is in, to the top: nearest first. By <c>member_of</c>, else <c>part_of</c>.</summary>
    public IReadOnlyList<Doc> Trail(Doc d)
    {
        var trail = new List<Doc>();
        var seen = new HashSet<int> { d.N };
        for (var at = d.N; trail.Count < 30;)
        {
            if (!_out.TryGetValue(at, out var links)) break;
            var up = links.Where(l => _paths[l.By] is "member_of").Select(l => (int?)l.Other).FirstOrDefault() ?? links.Where(l => _paths[l.By] is "part_of").Select(l => (int?)l.Other).FirstOrDefault();
            if (up is not { } parent || !seen.Add(parent)) break;
            trail.Add(_docs[parent]);
            at = parent;
        }
        return trail;
    }

    /// <summary>What points at a document, in groups by the property and the pointing document's kind: the largest first.</summary>
    public IReadOnlyList<Group> Inbound(Doc d) =>
        !_in.TryGetValue(d.N, out var links) ? []
            : [.. links.GroupBy(l => (By: _paths[l.By], _docs[l.Other].Type)).Select(g => new Group(g.Key.By, g.Key.Type, g.Count())).OrderByDescending(g => g.Count).ThenBy(g => g.By, StringComparer.Ordinal).ThenBy(g => g.Type, StringComparer.Ordinal)];

    /// <summary>The documents of one group that point at a document, in order (a sort value where they have one, else the label).</summary>
    public IReadOnlyList<Doc> Inbound(Doc d, string by, string type, int offset, int limit) =>
        !_in.TryGetValue(d.N, out var links) ? []
            : [.. links.Where(l => _paths[l.By] == by && _docs[l.Other].Type == type).Select(l => _docs[l.Other])
                .OrderBy(x => x.Sort, StringComparer.OrdinalIgnoreCase).ThenBy(x => x.Address, StringComparer.Ordinal).Skip(Math.Max(0, offset)).Take(limit)];

    /// <summary>The addresses of the project's a document points to that no document of the folder has.</summary>
    public IReadOnlyList<string> MissingOf(Doc d) => _missing.TryGetValue(d.N, out var m) ? [.. m.Select(x => x.Address).Distinct()] : [];

    public IReadOnlyList<(string Type, int Count)> ByType() => [.. _docs.GroupBy(d => d.Type).Select(g => (g.Key, g.Count())).OrderByDescending(g => g.Item2)];

    /// <summary>Where to begin: the sets that have members and are in nothing themselves.</summary>
    public IReadOnlyList<Doc> Tops(int limit) =>
        [.. _docs.Where(d => d.Type == "Set" && _in.TryGetValue(d.N, out var i) && i.Any(l => _paths[l.By] == "member_of") && Trail(d).Count == 0)
            .OrderBy(d => d.Sort, StringComparer.OrdinalIgnoreCase).Take(limit)];

    /// <summary>Documents whose label holds every word asked for, in any order ("John Constable" finds "Constable, John"), those that begin with what was asked first; of one kind when a kind is given.</summary>
    public IReadOnlyList<Doc> Search(string q, string? type, int limit)
    {
        q = q.Trim();
        if (q.Length == 0) return [];
        var words = q.Split((char[])[' ', ',', ';', '.', ':', '(', ')'], StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0) return [];
        return [.. _docs.Where(d => (type is null || d.Type == type) && words.All(w => d.Label.Contains(w, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(d => d.Label.StartsWith(q, StringComparison.OrdinalIgnoreCase) ? 0 : 1).ThenBy(d => d.Label.Length).ThenBy(d => d.Label, StringComparer.OrdinalIgnoreCase).Take(limit)];
    }
}
