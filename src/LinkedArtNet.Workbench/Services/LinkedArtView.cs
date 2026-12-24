using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Html;

namespace LinkedArtNet.Workbench.Services;

/// <summary>
/// A LINKED ART DOCUMENT FOR A PERSON TO READ (the Output page, 2026-12-21). Two ways: the JSON as it was written, every
/// address in it a link (one of the project's to its page here, any other out to where it lives); and a reading, which knows
/// only the model's general shapes (names, statements, links to other things, spans of time) and nothing of any one
/// project's data. Everything it writes is encoded here: the documents are data, never markup.
/// </summary>
public sealed class LinkedArtView(string identifierBase, string own, Func<string, string> pageOf, IReadOnlySet<string> missing)
{
    private static string E(string? text) => WebUtility.HtmlEncode(text ?? "");

    /// <summary>The point of a place: Linked Art's <c>defined_by</c>, "POINT(longitude latitude)". Null for any other shape.</summary>
    public static (double Latitude, double Longitude)? Point(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("defined_by", out var v) || v.ValueKind != JsonValueKind.String || v.GetString() is not { } wkt
            || !wkt.StartsWith("POINT", StringComparison.OrdinalIgnoreCase) || wkt.IndexOf('(') < 0) return null;
        var numbers = wkt[(wkt.IndexOf('(') + 1)..].TrimEnd(')', ' ').Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        return numbers.Length == 2 && double.TryParse(numbers[0], System.Globalization.NumberStyles.Float, inv, out var lng) && double.TryParse(numbers[1], System.Globalization.NumberStyles.Float, inv, out var lat)
            && lat is >= -90 and <= 90 && lng is >= -180 and <= 180 ? (lat, lng) : null;
    }

    /// <summary>The kinds of the model in plain words; the model's own word is kept beside it where shown.</summary>
    public static string KindWord(string type) => type switch
    {
        "HumanMadeObject" => "object", "LinguisticObject" => "text", "Set" => "set", "Person" => "person", "Group" => "group", "Place" => "place",
        "Type" => "concept", "DigitalObject" => "digital object", "VisualItem" => "image", "Period" => "period", "Event" => "event", "Activity" => "activity",
        "Language" => "language", "Material" => "material", "Currency" => "currency", "MeasurementUnit" => "unit", _ => type,
    };

    /// <summary>A property in words: the model's own name with its underscores opened, but for the few a reader meets on every page.</summary>
    public static string PropertyWord(string name) => name switch
    {
        "member_of" => "is in", "part_of" => "is part of", "produced_by" => "made", "created_by" => "created", "carried_out_by" => "by", "timespan" => "when",
        "took_place_at" => "where", "represents" => "depicts", "equivalent" => "the same as, elsewhere", "about" => "is about", "carries" => "carries the text", "shows" => "shows",
        "subject_of" => "written of in", "attributed_by" => "said of it", "assigned" => "namely", "classified_as" => "of the kind", "formed_by" => "formed",
        "dissolved_by" => "dissolved", "born" => "born", "died" => "died", "caused_by" => "following from", "used_specific_object" => "using",
        "digitally_carried_by" => "carried by", "access_point" => "at", "members_exemplified_by" => "its members are like", "residence" => "lived or worked at",
        "current_owner" => "owned by", "current_location" => "kept at", "language" => "in the language", "referred_to_by" => "said of it", "identified_by" => "known as",
        _ => name.Replace('_', ' '),
    };

    /// <summary>What a group of pointing documents is to the one pointed at, by the path of properties that points.</summary>
    public static string PointingWord(string by) => by switch
    {
        "member_of" => "Contents: in this", "part_of" => "Parts of this",
        "used_for/carried_out_by" => "Published or issued by this", "used_for/took_place_at" => "Published or issued here",
        "created_by/carried_out_by" or "created_by/part/carried_out_by" => "Written or created by this",
        "produced_by/carried_out_by" or "produced_by/part/carried_out_by" => "Made by this",
        "formed_by/caused_by" => "Formed following this", "created_by/influenced_by" => "Headings that include this",
        "attributed_by/assigned" => "Said to be related to this", "current_location" => "Kept here", "about" => "About this", "carries" => "Carried by", "classified_as" => "Of this kind",
        "subject_of" => "This is written of them", "equivalent" => "Said to be the same as this",
        "represents" => "Pictures that show this", "shows" => "Objects that show this", "produced_by/took_place_at" => "Made here",
        _ when by.EndsWith("carried_out_by", StringComparison.Ordinal) => "Made or done by this (" + Words(by) + ")",
        _ when by.EndsWith("took_place_at", StringComparison.Ordinal) => "Happened here (" + Words(by) + ")",
        _ when by.EndsWith("/about", StringComparison.Ordinal) => "With a text about this (" + Words(by) + ")",
        _ when by.EndsWith("language", StringComparison.Ordinal) => "In this language",
        _ when by.EndsWith("caused_by", StringComparison.Ordinal) => "Came about from this (" + Words(by) + ")",
        _ when by.EndsWith("assigned", StringComparison.Ordinal) => "Said to be related to this (" + Words(by) + ")",
        _ => "Pointing here by: " + Words(by),
    };

    /// <summary>A kind, said a little more fully for someone who does not know the model.</summary>
    public static string KindGloss(string type) => type switch
    {
        "LinguisticObject" => "a work as a text: what a book or a letter says, apart from any one copy of it",
        "HumanMadeObject" => "a physical thing: a copy of a book, an item of an archive",
        "Set" => "a gathering of things: a level of an archive, a collection",
        "Type" => "a subject, a kind, or another term things are classified by",
        "Group" => "a body of people: a firm, an institution, a family",
        "DigitalObject" => "something digital: a web page, a file",
        "VisualItem" => "what a picture shows: who and what is in it, and what it is about, apart from the object it is on",
        _ => "",
    };

    private static string Words(string path) => string.Join(" › ", path.Split('/').Select(p => p.Replace('_', ' ')));

    private bool IsOwn(string address) => address.StartsWith(identifierBase, StringComparison.Ordinal);

    private static bool IsWeb(string address) => address.StartsWith("http://", StringComparison.Ordinal) || address.StartsWith("https://", StringComparison.Ordinal);

    /// <summary>An address as a link: one of the project's to its page here (marked when it has no document), any other out to where it lives.</summary>
    private string Link(string address, string text)
    {
        // an address just below the document's own names a part written inside it (a group's formation): it has no page of its own
        if (address.StartsWith(own + "/", StringComparison.Ordinal)) return $"<span class=\"muted small\" title=\"{E(address)}\">{E(text == address ? "written here" : text)}</span>";
        if (IsOwn(address))
            return missing.Contains(address)
                ? $"<span class=\"la-missing\" title=\"An address of this project's that has no document in this output\">{E(text)}</span>"
                : $"<a href=\"{E(pageOf(address))}\">{E(text)}</a>";
        return IsWeb(address) ? $"<a class=\"la-out\" href=\"{E(address)}\" target=\"_blank\" rel=\"noopener\" title=\"{E(address)}\">{E(text)}</a>" : E(text);
    }

    private static string? Text(JsonElement e, string name) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static IEnumerable<JsonElement> Items(JsonElement e, string name)
    {
        if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(name, out var v)) yield break;
        if (v.ValueKind == JsonValueKind.Array) { foreach (var item in v.EnumerateArray()) yield return item; }
        else if (v.ValueKind == JsonValueKind.Object) yield return v;
    }

    // ---- the JSON as it was written ---------------------------------------------------------------------------------------

    public IHtmlContent Json(JsonElement root)
    {
        var b = new StringBuilder();
        WriteJson(b, root, 0, null);
        return new HtmlString(b.ToString());
    }

    private void WriteJson(StringBuilder b, JsonElement e, int depth, string? property)
    {
        var pad = new string(' ', depth * 2);
        switch (e.ValueKind)
        {
            case JsonValueKind.Object:
                b.Append("{\n");
                var properties = e.EnumerateObject().ToList();
                for (var i = 0; i < properties.Count; i++)
                {
                    b.Append(pad).Append("  <span class=\"la-k\">").Append(E(JsonSerializer.Serialize(properties[i].Name))).Append("</span>: ");
                    WriteJson(b, properties[i].Value, depth + 1, properties[i].Name);
                    b.Append(i < properties.Count - 1 ? ",\n" : "\n");
                }
                b.Append(pad).Append('}');
                break;
            case JsonValueKind.Array:
                b.Append("[\n");
                var n = e.GetArrayLength(); var k = 0;
                foreach (var item in e.EnumerateArray())
                {
                    b.Append(pad).Append("  ");
                    WriteJson(b, item, depth + 1, null);
                    b.Append(++k < n ? ",\n" : "\n");
                }
                b.Append(pad).Append(']');
                break;
            case JsonValueKind.String:
                var text = e.GetString()!;
                var quoted = JsonSerializer.Serialize(text, Relaxed);
                b.Append(property is "id" or "@context" && (IsOwn(text) || IsWeb(text)) ? Link(text, quoted) : "<span class=\"la-s\">" + E(quoted) + "</span>");
                break;
            default:
                b.Append(E(e.GetRawText()));
                break;
        }
    }

    private static readonly JsonSerializerOptions Relaxed = new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    // ---- a reading ----------------------------------------------------------------------------------------------------------

    /// <summary>The labels of what something is classified as, each a link.</summary>
    private string Kinds(JsonElement e) => string.Join(", ", Items(e, "classified_as").Select(Ref).Where(r => r.Length > 0));

    /// <summary>A thing named by its address: a link with its label (its address where it has none).</summary>
    private string Ref(JsonElement e)
    {
        if (Text(e, "id") is not { } id) return E(Text(e, "_label") ?? Text(e, "content") ?? "");
        return Link(id, Text(e, "_label") is { Length: > 0 } label ? label : id);
    }

    /// <summary>The first name or title that says what a name or statement is ("Reference number", "Source").</summary>
    private static string? Heading(JsonElement e) => Items(e, "identified_by").Select(n => Text(n, "content")).FirstOrDefault(c => !string.IsNullOrWhiteSpace(c));

    /// <summary>The names and identifiers: what each is, and what kind.</summary>
    public IHtmlContent Names(JsonElement root)
    {
        var b = new StringBuilder();
        foreach (var n in Items(root, "identified_by"))
        {
            if (Text(n, "content") is not { } content) continue;
            var what = Heading(n) ?? StripTags(Kinds(n));
            b.Append("<tr><td class=\"la-what\">").Append(what.Length > 0 ? E(what) : E(Text(n, "type") == "Identifier" ? "Identifier" : "Name")).Append("</td><td>").Append(E(content));
            if (Heading(n) is not null && Kinds(n) is { Length: > 0 } kinds) b.Append(" <span class=\"muted small\">").Append(kinds).Append("</span>");
            foreach (var language in Items(n, "language")) b.Append(" <span class=\"muted small\">").Append(Ref(language)).Append("</span>");
            b.Append("</td></tr>");
        }
        return new HtmlString(b.Length == 0 ? "" : "<table class=\"la-facts\"><tbody>" + b + "</tbody></table>");
    }

    private static string StripTags(string html) => WebUtility.HtmlDecode(System.Text.RegularExpressions.Regex.Replace(html, "<[^>]+>", ""));

    /// <summary>What is said of it in words: each statement under what it is, with its source beside it where it has one.</summary>
    public IHtmlContent Statements(JsonElement root)
    {
        var b = new StringBuilder();
        foreach (var s in Items(root, "referred_to_by"))
        {
            if (Text(s, "content") is not { } content) { if (Text(s, "id") is not null) b.Append("<div class=\"la-statement\"><p>").Append(Ref(s)).Append("</p></div>"); continue; }
            var what = Heading(s) ?? StripTags(Kinds(s));
            b.Append("<div class=\"la-statement\">");
            if (what.Length > 0) b.Append("<h3>").Append(E(what)).Append("</h3>");
            b.Append("<p>").Append(E(content).Replace("\n", "<br>")).Append("</p>");
            foreach (var note in Items(s, "referred_to_by"))
                if (Text(note, "content") is { } said)
                    b.Append("<p class=\"muted small la-source\">").Append(E(Heading(note) ?? StripTags(Kinds(note)))).Append(": ").Append(E(said)).Append("</p>");
            b.Append("</div>");
        }
        return new HtmlString(b.ToString());
    }

    private static readonly HashSet<string> Shown = new(StringComparer.Ordinal) { "@context", "id", "type", "_label", "identified_by", "referred_to_by", "classified_as" };
    private static readonly HashSet<string> Inner = new(StringComparer.Ordinal) { "id", "type", "_label", "content", "value", "begin_of_the_begin", "end_of_the_end", "end_of_the_begin", "begin_of_the_end" };

    /// <summary>Everything else the document says: each property in words, with what it leads to.</summary>
    public IHtmlContent Rest(JsonElement root)
    {
        var b = new StringBuilder();
        foreach (var p in root.EnumerateObject())
        {
            if (Shown.Contains(p.Name)) continue;
            // the model says when a set's contents were made by an example of them: here, simply the dates of what it holds
            if (p.Name == "members_exemplified_by" && Items(root, p.Name).SelectMany(m => Items(m, "produced_by").Concat(Items(m, "created_by"))).SelectMany(m => Items(m, "timespan")).ToList() is { Count: > 0 } spans)
            {
                b.Append("<tr><td class=\"la-what\" title=\"members_exemplified_by\">dates of what it holds</td><td>");
                foreach (var span in spans) Value(b, span, 0);
                b.Append("</td></tr>");
                continue;
            }
            b.Append("<tr><td class=\"la-what\" title=\"").Append(E(p.Name)).Append("\">").Append(E(PropertyWord(p.Name))).Append("</td><td>");
            Value(b, p.Value, 0);
            b.Append("</td></tr>");
        }
        return new HtmlString(b.Length == 0 ? "" : "<table class=\"la-facts\"><tbody>" + b + "</tbody></table>");
    }

    private static string Day(string? moment) => moment is null ? "" : moment.Length >= 10 ? moment[..10] : moment;

    private void Value(StringBuilder b, JsonElement e, int depth)
    {
        switch (e.ValueKind)
        {
            case JsonValueKind.Array:
                var items = e.EnumerateArray().ToList();
                if (items.Count == 1) { Value(b, items[0], depth); break; }
                b.Append("<ul class=\"la-list\">");
                foreach (var item in items) { b.Append("<li>"); Value(b, item, depth); b.Append("</li>"); }
                b.Append("</ul>");
                break;
            case JsonValueKind.Object:
                var id = Text(e, "id");
                if (id is not null) b.Append(Ref(e));
                else if (Text(e, "type") == "TimeSpan")
                {
                    var (from, to) = (Day(Text(e, "begin_of_the_begin")), Day(Text(e, "end_of_the_end")));
                    // whole years are said as years
                    if (from.EndsWith("-01-01", StringComparison.Ordinal) && to.EndsWith("-12-31", StringComparison.Ordinal)) (from, to) = (from[..^6], to[..^6]);
                    b.Append(E(Heading(e) ?? (from == to ? from : $"{from} to {to}")));
                    if (Heading(e) is not null && (from.Length > 0 || to.Length > 0)) b.Append(" <span class=\"muted small\">(").Append(E(from)).Append(" to ").Append(E(to)).Append(")</span>");
                }
                else
                {
                    var said = Text(e, "content") ?? (e.TryGetProperty("value", out var v) ? v.ToString() : null) ?? Text(e, "_label");
                    var what = Heading(e) ?? StripTags(Kinds(e));
                    if (said is not null) b.Append(what.Length > 0 ? "<span class=\"muted\">" + E(what) + ":</span> " : "").Append(E(said));
                    else if (what.Length > 0) b.Append(E(what));
                    else if (Text(e, "type") is { } type) b.Append("<span class=\"muted small\" title=\"").Append(E(type)).Append("\">").Append(E(KindWord(type))).Append("</span>");
                }
                if (depth > 6) break;
                // what else it holds: for a thing named by its address only when the document says more of it than its name
                var more = e.EnumerateObject().Where(p => !Inner.Contains(p.Name) && !(id is null && p.Name is "identified_by" or "classified_as")).ToList();
                if (id is not null) more = [.. more.Where(p => p.Name is not ("classified_as" or "identified_by"))];
                if (more.Count == 0) break;
                b.Append("<dl class=\"la-in\">");
                foreach (var p in more)
                {
                    b.Append("<dt title=\"").Append(E(p.Name)).Append("\">").Append(E(PropertyWord(p.Name))).Append("</dt><dd>");
                    Value(b, p.Value, depth + 1);
                    b.Append("</dd>");
                }
                b.Append("</dl>");
                break;
            case JsonValueKind.String:
                var text = e.GetString()!;
                b.Append(IsWeb(text) ? Link(text, text) : E(text));
                break;
            default:
                b.Append(E(e.ToString()));
                break;
        }
    }

    /// <summary>What kind of thing the document is, beyond the model's class: its classifications, each a link.</summary>
    public IHtmlContent KindsOf(JsonElement root) => new HtmlString(Kinds(root));
}
