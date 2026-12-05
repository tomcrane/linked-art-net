// Browse: a thin browser over a folder of Linked Art documents written as files (one file a document, its path its address
// below the project's base): the output of Align write-entities and write-records. The addresses in the documents are the
// project's own and may not resolve anywhere yet, so every address under the base is shown as a link to the local page of
// that document; any other address is a link out. Reads the folder; writes nothing. Listens on this machine only.
//
//   dotnet run --project tools/Browse -- --folder <output folder> [--base <the project's base address>] [--port 5210]
//
// Each document is shown as a readable page with the raw JSON a click away, and WHAT POINTS HERE: the documents that name
// this one (the records about a person), from an index made by reading the folder once at the start.
using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.Json;

string? Option(string name) { var i = Array.IndexOf(args, name); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
if (Option("--folder") is not { } folderArg || !Directory.Exists(folderArg)) { Console.Error.WriteLine("Give --folder <a folder of Linked Art documents>."); return 2; }
var folder = Path.GetFullPath(folderArg);
var port = int.TryParse(Option("--port"), out var p) ? p : 5210;

string Rel(string file) => Path.GetRelativePath(folder, file).Replace(Path.DirectorySeparatorChar, '/')[..^5];
string? FileOf(string rel) => rel.Contains("..") ? null : Path.Combine(folder, rel.Replace('/', Path.DirectorySeparatorChar) + ".json") is var f && File.Exists(f) ? f : null;

// the base: given, or what the first document's own address has before its path
var @base = Option("--base");
if (@base is null && Directory.EnumerateFiles(folder, "*.json", SearchOption.AllDirectories).FirstOrDefault() is { } first)
{
    using var doc = JsonDocument.Parse(File.ReadAllText(first));
    if (doc.RootElement.TryGetProperty("id", out var id) && id.GetString() is { } address && address.EndsWith(Rel(first), StringComparison.Ordinal)) @base = address[..^Rel(first).Length];
}
if (@base is null) { Console.Error.WriteLine("The base address could not be told from the documents: give --base."); return 2; }
@base = @base.TrimEnd('/') + "/";

// the index: every document's name and type, and for each document the documents that name it
var labels = new ConcurrentDictionary<string, (string Label, string Type)>();
var pointers = new ConcurrentDictionary<string, ConcurrentBag<string>>();
var indexed = 0; var indexDone = false;
_ = Task.Run(() =>
{
    Parallel.ForEach(Directory.EnumerateFiles(folder, "*.json", SearchOption.AllDirectories), file =>
    {
        try
        {
            var rel = Rel(file);
            using var doc = JsonDocument.Parse(File.ReadAllBytes(file));
            var root = doc.RootElement;
            labels[rel] = (root.TryGetProperty("_label", out var l) ? l.GetString() ?? rel : rel, root.TryGetProperty("type", out var t) ? t.GetString() ?? "" : "");
            var seen = new HashSet<string>();
            void Walk(JsonElement e, bool top)
            {
                if (e.ValueKind == JsonValueKind.Array) { foreach (var x in e.EnumerateArray()) Walk(x, false); return; }
                if (e.ValueKind != JsonValueKind.Object) return;
                foreach (var prop in e.EnumerateObject())
                    if (prop.NameEquals("id") && prop.Value.ValueKind == JsonValueKind.String)
                    {
                        if (!top && prop.Value.GetString() is { } target && target.StartsWith(@base, StringComparison.Ordinal) && seen.Add(target[@base.Length..]))
                            pointers.GetOrAdd(target[@base.Length..], _ => []).Add(rel);
                    }
                    else Walk(prop.Value, false);
            }
            Walk(root, true);
        }
        catch (Exception ex) when (ex is JsonException or IOException) { }
        Interlocked.Increment(ref indexed);
    });
    indexDone = true;
    Console.WriteLine($"index made: {indexed:N0} documents");
});

static string H(string? s) => WebUtility.HtmlEncode(s ?? "");
string IndexNote() => indexDone ? "" : $"<p class=note>The index is still being made ({indexed:N0} documents read so far): names in lists and what points here are not complete yet. Reload in a moment.</p>";

string Page(string title, string body) => $$"""
    <!doctype html><html lang="en"><head><meta charset="utf-8"><title>{{H(title)}}</title><style>
    body{font:15px/1.45 system-ui,sans-serif;margin:0;color:#1c1c1c;background:#fafaf8}
    header{background:#fff;border-bottom:1px solid #ddd;padding:.6rem 1.2rem;display:flex;gap:1rem;align-items:center;flex-wrap:wrap}
    header a{font-weight:600} main{max-width:70rem;margin:0 auto;padding:1rem 1.2rem 4rem}
    a{color:#0b57a4;text-decoration:none} a:hover{text-decoration:underline} a.out{color:#6a4a00}
    h1{font-size:1.5rem;margin:.2rem 0} h2{font-size:1.05rem;margin:1.6rem 0 .4rem;border-bottom:1px solid #ddd;padding-bottom:.2rem}
    .type{display:inline-block;font-size:.75rem;background:#eceae4;border-radius:3px;padding:0 .4rem;margin-left:.4rem;color:#444;vertical-align:middle}
    .addr,.note{color:#666;font-size:.85rem} .note{background:#fff8dc;padding:.4rem .6rem;border-radius:4px}
    dl{margin:0;display:grid;grid-template-columns:11rem 1fr;gap:.25rem .8rem} dt{color:#555} dd{margin:0;min-width:0;overflow-wrap:anywhere}
    .obj{border-left:2px solid #e2dfd6;padding-left:.6rem;margin:.15rem 0 .4rem} .obj dl{grid-template-columns:9rem 1fr;font-size:.92rem}
    ul{margin:.2rem 0;padding-left:1.2rem} input{font:inherit;padding:.2rem .4rem;width:18rem} pre{white-space:pre-wrap;overflow-wrap:anywhere}
    </style></head><body><header><a href="/">Linked Art in {{H(Path.GetFileName(folder))}}</a>
    <form action="/" method="get"><input name="q" placeholder="find by name" aria-label="find a document by its name"> <button>Find</button></form>
    <span class=addr>addresses under {{H(@base)}} open here</span></header><main>{{body}}</main></body></html>
    """;

string Link(string address, string? label)
{
    if (address.StartsWith(@base, StringComparison.Ordinal))
    {
        var rel = address[@base.Length..];
        var name = label ?? (labels.TryGetValue(rel, out var known) ? known.Label : rel);
        return FileOf(rel) is null ? $"{H(name)} <span class=addr title=\"{H(address)}\">(no document in this folder)</span>" : $"<a href=\"/{H(Uri.EscapeDataString(rel).Replace("%2F", "/"))}\">{H(name)}</a>";
    }
    return address.StartsWith("http", StringComparison.Ordinal) ? $"<a class=out href=\"{H(address)}\" rel=noreferrer>{H(label ?? address)}</a>{(label is null ? "" : $" <span class=addr>{H(address)}</span>")}" : H(label ?? address);
}
string LinkRel(string rel) => $"<a href=\"/{H(Uri.EscapeDataString(rel).Replace("%2F", "/"))}\">{H(labels.TryGetValue(rel, out var known) ? known.Label : rel)}</a>{(labels.TryGetValue(rel, out var k) && k.Type.Length > 0 ? $"<span class=type>{H(k.Type)}</span>" : "")}";

static string Words(string property) => property.TrimStart('_', '@').Replace('_', ' ');

// a value as HTML: an object is its name (a link when it has an address), its type, then the rest of what it says
string Render(JsonElement e)
{
    switch (e.ValueKind)
    {
        case JsonValueKind.Array:
            var items = e.EnumerateArray().Select(Render).ToList();
            return items.Count == 1 ? items[0] : string.Concat(items.Select(i => $"<div>{i}</div>"));
        case JsonValueKind.Object:
            string? Str(string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
            var (id, label, type, content) = (Str("id"), Str("_label"), Str("type"), Str("content"));
            var head = new StringBuilder();
            if (content is not null) head.Append(H(content));
            else if (id is not null) head.Append(Link(id, label));
            else if (label is not null) head.Append(H(label));
            if (type is not null) head.Append($"<span class=type>{H(type)}</span>");
            if (content is not null && id is not null) head.Append(' ').Append(Link(id, label ?? "its address"));
            var rest = e.EnumerateObject().Where(p => p.Name is not ("id" or "_label" or "type" or "content" or "@context")).ToList();
            if (rest.Count > 0) head.Append("<div class=obj><dl>").Append(string.Concat(rest.Select(p => $"<dt>{H(Words(p.Name))}</dt><dd>{Render(p.Value)}</dd>"))).Append("</dl></div>");
            return head.ToString();
        case JsonValueKind.String: return e.GetString() is { } s && s.StartsWith("http", StringComparison.Ordinal) ? Link(s, null) : H(e.GetString());
        default: return H(e.GetRawText());
    }
}

var builder = WebApplication.CreateBuilder();
builder.Logging.ClearProviders();
builder.WebHost.UseUrls($"http://localhost:{port}");
var app = builder.Build();

app.MapGet("/{**path}", (string? path, string? q, int? from, string? raw) =>
{
    path = (path ?? "").Trim('/');
    if (path.Contains("..")) return Results.NotFound();

    if (!string.IsNullOrWhiteSpace(q))
    {
        var found = labels.Where(kv => kv.Value.Label.Contains(q, StringComparison.OrdinalIgnoreCase)).OrderBy(kv => kv.Value.Label.Length).ThenBy(kv => kv.Value.Label, StringComparer.OrdinalIgnoreCase).Take(300).ToList();
        return Results.Content(Page($"Find: {q}", $"{IndexNote()}<h1>Documents named like “{H(q)}”</h1><p class=addr>{found.Count}{(found.Count == 300 ? " shown, the shortest names first; there are more" : "")}</p><ul>{string.Concat(found.Select(f => $"<li>{LinkRel(f.Key)} <span class=addr>{H(f.Key)}</span></li>"))}</ul>"), "text/html; charset=utf-8");
    }

    if (FileOf(path) is { } file)
    {
        if (raw is not null) return Results.File(file, "application/json; charset=utf-8");
        using var doc = JsonDocument.Parse(File.ReadAllBytes(file));
        var root = doc.RootElement;
        string? Top(string name) => root.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
        var body = new StringBuilder(IndexNote());
        body.Append($"<h1>{H(Top("_label") ?? path)}<span class=type>{H(Top("type"))}</span></h1><p class=addr>{H(Top("id"))} · <a href=\"?raw\">the JSON</a></p><dl>");
        foreach (var prop in root.EnumerateObject().Where(pr => pr.Name is not ("id" or "_label" or "type" or "@context")))
            body.Append($"<dt>{H(Words(prop.Name))}</dt><dd>{Render(prop.Value)}</dd>");
        body.Append("</dl>");
        var here = pointers.TryGetValue(path, out var bag) ? bag.Distinct().ToList() : [];
        body.Append($"<h2>What points here: {here.Count:N0} document{(here.Count == 1 ? "" : "s")}</h2>");
        foreach (var group in here.GroupBy(r => r.Contains('/') ? r[..r.LastIndexOf('/')] : "").OrderByDescending(g => g.Count()))
        {
            var shown = group.OrderBy(r => labels.TryGetValue(r, out var k) ? k.Label : r, StringComparer.OrdinalIgnoreCase).Take(200).ToList();
            body.Append($"<p><b>{H(group.Key)}</b>: {group.Count():N0}{(group.Count() > shown.Count ? $" (the first {shown.Count} by name)" : "")}</p><ul>{string.Concat(shown.Select(r => $"<li>{LinkRel(r)}</li>"))}</ul>");
        }
        return Results.Content(Page(Top("_label") ?? path, body.ToString()), "text/html; charset=utf-8");
    }

    var dir = Path.Combine(folder, path.Replace('/', Path.DirectorySeparatorChar));
    if (!Directory.Exists(dir)) return Results.Content(Page("Not here", $"<h1>No document at {H(path)}</h1><p><a href=\"/\">The folder</a></p>"), "text/html; charset=utf-8", statusCode: 404);
    {
        var prefix = path.Length == 0 ? "" : path + "/";
        var body = new StringBuilder(IndexNote());
        body.Append($"<h1>{(path.Length == 0 ? "The folder" : H(path))}</h1>");
        var folders = Directory.EnumerateDirectories(dir).Select(Path.GetFileName).Order(StringComparer.OrdinalIgnoreCase).ToList();
        const int pageSize = 200; var start = Math.Max(0, from ?? 0);
        if (folders.Count > 0)
        {
            var shownFolders = folders.Skip(Directory.EnumerateFiles(dir, "*.json").Any() ? 0 : start).Take(pageSize).ToList();
            body.Append($"<h2>Folders: {folders.Count:N0}</h2><ul>{string.Concat(shownFolders.Select(f => $"<li><a href=\"/{H(prefix + f)}/\">{H(f)}</a>{(labels.TryGetValue(prefix + f, out var k) ? $" <span class=addr>{H(k.Label)}</span>" : "")}</li>"))}</ul>");
            if (!Directory.EnumerateFiles(dir, "*.json").Any() && folders.Count > start + pageSize) body.Append($"<p><a href=\"?from={start + pageSize}\">The next {pageSize}</a></p>");
        }
        var files = Directory.EnumerateFiles(dir, "*.json").Select(f => prefix + Path.GetFileNameWithoutExtension(f)).Order(StringComparer.OrdinalIgnoreCase).ToList();
        if (files.Count > 0)
        {
            body.Append($"<h2>Documents: {files.Count:N0}</h2><p class=addr>{start + 1:N0} to {Math.Min(files.Count, start + pageSize):N0}, in the order of their addresses</p><ul>{string.Concat(files.Skip(start).Take(pageSize).Select(r => $"<li>{LinkRel(r)}</li>"))}</ul>");
            if (files.Count > start + pageSize) body.Append($"<p><a href=\"?from={start + pageSize}\">The next {pageSize}</a></p>");
        }
        return Results.Content(Page(path.Length == 0 ? "The folder" : path, body.ToString()), "text/html; charset=utf-8");
    }
});

Console.WriteLine($"Browse: {folder}\n  addresses under {@base}\n  http://localhost:{port}/   (Ctrl+C to stop)");
app.Run();
return 0;
