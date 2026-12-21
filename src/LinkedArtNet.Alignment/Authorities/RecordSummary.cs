using System.Text.Json;

namespace LinkedArtNet.Alignment.Authorities;

/// <summary>
/// What a record is, in a phrase, for wherever an identifier would otherwise stand as a bare number (the owner, 2026-11-13, at the two
/// Dagenhams: one entity held Wikidata's town, the other its parliamentary constituency of the same name, and the merge's confirm step
/// showed "wikidata's Q3403624" and "wikidata's Q1075299"). The record's label, then the most telling thing the store holds about it:
/// the description (Wikidata's own, or one a pull brought), TGN's first two parents, or its dates.
/// </summary>
public static class RecordSummary
{
    public static string? Says(AuthorityRecord? record)
    {
        if (record is null) return null;
        var label = string.IsNullOrWhiteSpace(record.Label) ? null : record.Label.Trim();
        string? description = null, parents = null;
        if (record.DataJson is not null)
        {
            try
            {
                using var doc = JsonDocument.Parse(record.DataJson);
                var root = doc.RootElement;
                description = Text(root, "description") ?? (root.ValueKind == JsonValueKind.Object && root.TryGetProperty(SourcePull.Key, out var pulled) ? Text(pulled, "description") : null);
                if (Text(root, "parentString") is { } p)
                    parents = string.Join(", ", p.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).Take(2));
            }
            catch (JsonException) { }
        }
        var detail = description ?? parents;
        if (label is null) return detail;
        return detail is null ? label : description is not null ? $"{label}: {description}" : $"{label}, {parents}";
    }

    /// <summary>
    /// What the record is said to be or do, in a phrase a person can weigh a namesake by: "painter, printmaker; born in Nuremberg;
    /// died in Nuremberg; worked in Venice". From the <c>facts</c> a Wikidata record's data holds (<see cref="WikidataLoader.LoadFactsAsync(string, IProgress{string}?, CancellationToken)"/>):
    /// what Wikidata states, said as stated, never an inference. Null when the record holds none.
    /// </summary>
    public static string? Told(AuthorityRecord? record)
    {
        if (record?.DataJson is null || !record.DataJson.Contains("\"facts\"", StringComparison.Ordinal)) return null;
        try
        {
            using var doc = JsonDocument.Parse(record.DataJson);
            if (doc.RootElement.ValueKind != JsonValueKind.Object || !doc.RootElement.TryGetProperty("facts", out var facts) || facts.ValueKind != JsonValueKind.Object) return null;
            List<string> Of(string key, int most)
            {
                var list = new List<string>();
                if (facts.TryGetProperty(key, out var values) && values.ValueKind == JsonValueKind.Array)
                    foreach (var v in values.EnumerateArray())
                        if (Text(v, "l") is { } label && !list.Contains(label, StringComparer.OrdinalIgnoreCase) && list.Count < most) list.Add(label);
                return list;
            }
            var said = new List<string>();
            void Say(string words, string key, int most = 3) { if (Of(key, most) is { Count: > 0 } v) said.Add((words.Length == 0 ? "" : words + " ") + string.Join(", ", v)); }
            Say("", "occupation", 4);
            Say("field:", "field");
            Say("born in", "bornIn", 1); Say("died in", "diedIn", 1); Say("worked in", "workedIn");
            if (Of("bornIn", 1).Count + Of("diedIn", 1).Count + Of("workedIn", 1).Count == 0 && Of("occupation", 1).Count > 0) Say("citizen of", "citizenOf", 2);
            Say("worked for", "employer"); Say("member of", "memberOf"); Say("studied at", "educatedAt", 2); Say("movement:", "movement", 2); Say("known for", "notableWork", 2);
            Say("industry:", "industry", 2); Say("based in", "seat", 1);
            // a place, or a body with no seat given: what it lies within, then its country when that says more
            var within = Of("within", 2); var country = Of("country", 1);
            if (Of("seat", 1).Count == 0 || within.Count > 0)
            {
                var where = within.Concat(country.Where(c => !within.Contains(c, StringComparer.OrdinalIgnoreCase))).ToList();
                if (where.Count > 0 && Of("bornIn", 1).Count == 0) said.Add("in " + string.Join(", ", where));
            }
            Say("part of", "parent", 2); Say("formerly", "replaces", 2); Say("later", "replacedBy", 2); Say("founded by", "foundedBy", 2);
            if (Of("occupation", 1).Count == 0) Say("genre:", "genre", 2);
            return said.Count == 0 ? null : string.Join("; ", said);
        }
        catch (JsonException) { return null; }
    }

    private static string? Text(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(v.GetString()) ? v.GetString()!.Trim() : null;
}
