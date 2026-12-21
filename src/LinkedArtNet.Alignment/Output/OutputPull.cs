using System.Globalization;
using System.Text.Json;

namespace LinkedArtNet.Alignment.Output;

/// <summary>
/// "Pull" on a written document (the owner, 2026-12-21: more from "known and understood immediate links", and a map on a
/// place; both show a mistake sooner): the addresses a Linked Art document points at, one step out, and what a document says
/// of itself in a few lines, so the reader of one document sees the people, places and concepts around it without opening each.
/// It reads JSON only; whoever calls it finds the documents and the authority records.
/// </summary>
public static class OutputPull
{
    /// <summary>One address the document points at: the property it is first reached by from the top, and the label the document gives it.</summary>
    public sealed record Link(string By, string Address, string? Label, string? Type);

    /// <summary>What a document says of itself, briefly; and where it is, if it is a place with a point.</summary>
    public sealed record Said(IReadOnlyList<string> Lines, double? Latitude, double? Longitude);

    /// <summary>
    /// Every address the document points at other than its own and its context, each once, in the order met. Not the words that
    /// only say what kind a name or a statement is, or its language ("preferred terms", "brief texts"): they are the model's
    /// furniture, the same on every document, and tell a reader nothing of this one.
    /// </summary>
    public static IReadOnlyList<Link> Links(JsonElement root, string own)
    {
        var found = new List<Link>();
        var seen = new HashSet<string>(StringComparer.Ordinal) { own };
        void Walk(JsonElement e, string? by, string? last = null)
        {
            if (by is "identified_by" or "referred_to_by" && last is "classified_as" or "language") return;
            if (e.ValueKind == JsonValueKind.Array) { foreach (var x in e.EnumerateArray()) Walk(x, by, last); return; }
            if (e.ValueKind != JsonValueKind.Object) return;
            if (e.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.String && id.GetString() is { } address
                && address.StartsWith("http", StringComparison.Ordinal) && by is not null && seen.Add(address))
                found.Add(new(by, address, Text(e, "_label"), Text(e, "type")));
            foreach (var p in e.EnumerateObject())
                if (p.Name != "@context" && p.Value.ValueKind is JsonValueKind.Object or JsonValueKind.Array) Walk(p.Value, by ?? p.Name, by is null ? null : p.Name);
        }
        Walk(root, null);
        return found;
    }

    /// <summary>The point of a place: Linked Art's <c>defined_by</c>, "POINT(longitude latitude)".</summary>
    public static (double Latitude, double Longitude)? Point(JsonElement root)
    {
        if (Text(root, "defined_by") is not { } wkt || !wkt.StartsWith("POINT", StringComparison.OrdinalIgnoreCase)) return null;
        var numbers = wkt[(wkt.IndexOf('(') + 1)..].TrimEnd(')', ' ').Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return numbers.Length == 2 && double.TryParse(numbers[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var lng) && double.TryParse(numbers[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var lat)
            && lat is >= -90 and <= 90 && lng is >= -180 and <= 180 ? (lat, lng) : null;
    }

    /// <summary>A written document in a few lines: its other names, its dates, what it is part of, where it is the same as, and the first thing said of it in words.</summary>
    public static Said Says(JsonElement root)
    {
        var lines = new List<string>();
        var names = Each(root, "identified_by").Where(n => Text(n, "type") == "Name").Select(n => Text(n, "content")).OfType<string>().Distinct(StringComparer.Ordinal).ToList();
        if (names.Count > 1) lines.Add("also: " + string.Join(" · ", names.Skip(1).Take(4)) + (names.Count > 5 ? $" (and {names.Count - 5} more)" : ""));
        string? Year(string property) => root.TryGetProperty(property, out var act) && act.ValueKind == JsonValueKind.Object && act.TryGetProperty("timespan", out var span) && span.ValueKind == JsonValueKind.Object
            ? Each(span, "identified_by").Select(n => Text(n, "content")).FirstOrDefault(c => c is not null) ?? (Text(span, "begin_of_the_begin") is { Length: >= 4 } b ? b[..(b.StartsWith('-') ? 5 : 4)] : null) : null;
        foreach (var (property, word) in new[] { ("born", "born"), ("died", "died"), ("formed_by", "formed"), ("dissolved_by", "ended") })
            if (Year(property) is { } when) lines.Add($"{word} {when}");
        foreach (var (property, word) in new[] { ("part_of", "part of"), ("member_of", "in"), ("broader", "broader") })
            if (Each(root, property).Select(x => Text(x, "_label")).OfType<string>().Take(3).ToList() is { Count: > 0 } of) lines.Add($"{word} {string.Join(" · ", of)}");
        var same = Each(root, "equivalent").Select(x => Text(x, "id")).OfType<string>().ToList();
        if (same.Count > 0) lines.Add("the same as " + string.Join(", ", same.Take(4)) + (same.Count > 4 ? $" (and {same.Count - 4} more)" : ""));
        if (Each(root, "referred_to_by").Select(s => Text(s, "content")).FirstOrDefault(c => !string.IsNullOrWhiteSpace(c)) is { } said)
            lines.Add(said.Length > 220 ? said[..220].TrimEnd() + "…" : said);
        var point = Point(root);
        return new(lines, point?.Latitude, point?.Longitude);
    }

    private static IEnumerable<JsonElement> Each(JsonElement e, string property) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(property, out var v)
            ? v.ValueKind == JsonValueKind.Array ? v.EnumerateArray() : v.ValueKind == JsonValueKind.Object ? [v] : [] : [];

    private static string? Text(JsonElement e, string property) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(property, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
}
