using System.Text;
using System.Text.Json;
using LinkedArtNet.Agents;
using LinkedArtNet.Dates;
using LinkedArtNet.Dates.Llm;

namespace LinkedArtNet.ExamplesSite.Services;

/// <summary>
/// "Ask an AI of your own": the playgrounds call no model, so each offers the prompt to copy into whatever assistant the visitor
/// uses, and takes the JSON answer pasted back. The answer is never trusted with a date: a date comes back as a canonical
/// expression (or, for an agent, as the date words as written) and is realised here, as the trainer does.
/// </summary>
public static class OwnAi
{
    /// <summary>The prompt for one date: the trainer's own instructions and grammar, then the text.</summary>
    public static string DatePrompt(string input, string profile, string intent)
    {
        var sb = new StringBuilder(InterpreterPrompt.System(TimeSpanParser.Version).Trim());
        sb.AppendLine().AppendLine().AppendLine("---").AppendLine();
        sb.AppendLine("Text, exactly as written between the markers:").AppendLine("<<<").AppendLine(input).AppendLine(">>>").AppendLine();
        sb.Append("Profile: ").AppendLine(profile);
        sb.Append("Intent requested by the caller: ").AppendLine(intent).AppendLine();
        sb.AppendLine("Answer with one JSON object and nothing else, with exactly these members:");
        sb.AppendLine("""{ "canonical": "<the canonical expression>", "confidence": <0 to 1>, "rationale": "<one sentence>", "intent": "single" | "pair" | "auto" }""");
        return sb.ToString();
    }

    /// <summary>The prompt for one agent string: what the parts are, and the shape of the answer.</summary>
    public static string AgentPrompt(string input, AgentProfile profile)
    {
        var sb = new StringBuilder();
        sb.AppendLine("""
            You read the strings that library, archive and museum records use for a person or a body: a name, often with life or
            activity dates, an honorific, a role, a nationality, or a qualifier such as "attributed to". Take the string apart;
            do not identify who it is, and add nothing the string does not say.

            Rules
            - "kind" is "person", "group" (a body: a firm, a society, a gallery, a family) or "unknown".
            - "name" is the name as written once dates, honorifics, roles and qualifiers are removed, in the order written.
              When the name is inverted ("Family, Given"), give "familyName" and "givenNames" too, and "displayName" in the
              natural order; for a body, or a name you cannot split, leave those null.
            - "honorifics" are titles and post-nominals as written ("Sir", "R.A.", "Jr.").
            - "dates" is the date part exactly as written ("1866-1960", "active 1640-1660", "b. 1958"), or null. Do not
              rewrite or complete it: the caller reads it with a date parser.
            - "roles" are the role or occupation phrases as written; "occupation" is true for what the person is (painter)
              and false for what they did for this record (editor, preface by, ill.).
            - "nationalities" are nationality adjectives as written ("Dutch").
            - "qualifiers" are any of: attributedTo, after, circleOf, workshopOf, followerOf, schoolOf, styleOf, possibly,
              formerly, andOthers, pseudonym, anonymous, unknown.
            - "unplaced" is any text you could not assign, or null.
            - "confidence" from 0 to 1, and "rationale" one sentence saying what in the string led to the reading.
            """.Trim());
        sb.AppendLine().Append("The source's convention (profile '").Append(profile.Name).Append("'): ").AppendLine(profile.Description ?? "no particular convention.").AppendLine();
        sb.AppendLine("String, exactly as written between the markers:").AppendLine("<<<").AppendLine(input).AppendLine(">>>").AppendLine();
        sb.AppendLine("Answer with one JSON object and nothing else, with exactly these members:");
        sb.AppendLine("""
            {
              "kind": "person" | "group" | "unknown",
              "name": "...", "familyName": null, "givenNames": null, "displayName": null,
              "honorifics": [], "dates": null,
              "roles": [ { "text": "...", "occupation": true } ],
              "nationalities": [], "qualifiers": [], "unplaced": null,
              "confidence": 0.0, "rationale": "..."
            }
            """.Trim());
        return sb.ToString();
    }

    /// <summary>
    /// The JSON object in a pasted answer: assistants wrap an answer in a sentence or a code fence, so the text from the first
    /// brace to the last is what is read. Null, with why, when there is none or it is not JSON.
    /// </summary>
    public static (JsonElement? Json, string? Error) Read(string? pasted)
    {
        if (string.IsNullOrWhiteSpace(pasted)) return (null, null);
        var from = pasted.IndexOf('{'); var to = pasted.LastIndexOf('}');
        if (from < 0 || to <= from) return (null, "No JSON object was found in what was pasted: the answer should be one object in braces.");
        try
        {
            using var doc = JsonDocument.Parse(pasted[from..(to + 1)], new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
            return doc.RootElement.ValueKind == JsonValueKind.Object ? (doc.RootElement.Clone(), null) : (null, "The answer should be one JSON object.");
        }
        catch (JsonException e) { return (null, "What was pasted is not valid JSON: " + e.Message); }
    }

    public static string? Text(JsonElement json, string member) =>
        json.TryGetProperty(member, out var v) && v.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(v.GetString()) ? v.GetString()!.Trim() : null;

    public static double? Number(JsonElement json, string member) =>
        json.TryGetProperty(member, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetDouble(out var d) ? Math.Clamp(d, 0, 1) : null;

    /// <summary>A member that is a list of strings, or of objects with a "text"; a single string counts as a list of one.</summary>
    public static IReadOnlyList<string> Texts(JsonElement json, string member)
    {
        if (!json.TryGetProperty(member, out var v)) return [];
        if (v.ValueKind == JsonValueKind.String) return string.IsNullOrWhiteSpace(v.GetString()) ? [] : [v.GetString()!.Trim()];
        if (v.ValueKind != JsonValueKind.Array) return [];
        var list = new List<string>();
        foreach (var item in v.EnumerateArray().Take(20))
        {
            var text = item.ValueKind == JsonValueKind.String ? item.GetString() : item.ValueKind == JsonValueKind.Object ? Text(item, "text") : null;
            if (!string.IsNullOrWhiteSpace(text)) list.Add(text.Trim());
        }
        return list;
    }
}

/// <summary>One stretch of an agent string and the part it was read as (<c>family</c>, <c>given</c>, <c>name</c>, <c>dates</c>, <c>honorific</c>, <c>role</c>, <c>nationality</c>, <c>unplaced</c>), or null for punctuation and words the reading does not keep as written.</summary>
public sealed record AnatomyPart(string Text, string? Part);

/// <summary>
/// The string as it was written, cut into the stretches the parser read as each part, for showing the reading on the string itself.
/// The parser reports its parts as text, not positions, so each part is found again in the string: longest parts first, each in
/// text no other part has claimed. A part the parser normalised beyond finding is simply not marked.
/// </summary>
public static class AgentAnatomy
{
    public static readonly IReadOnlyList<(string Part, string Word)> Key =
        [("family", "family name"), ("given", "given names"), ("name", "name"), ("dates", "dates"), ("honorific", "honorific"), ("role", "role"), ("nationality", "nationality"), ("unplaced", "not placed")];

    public static IReadOnlyList<AnatomyPart> Of(ParsedAgent a)
    {
        var input = a.Input;
        var claimed = new string?[input.Length];
        var wanted = new List<(string Text, string Part)>();
        void Want(string? text, string part) { if (!string.IsNullOrWhiteSpace(text)) wanted.Add((text.Trim(), part)); }
        Want(a.DateText, "dates");
        foreach (var role in a.Roles) Want(role.Text, "role");
        foreach (var n in a.Nationalities) Want(n.Text, "nationality");
        foreach (var h in a.Honorifics) Want(h, "honorific");
        Want(a.FullerForm, "given");
        if (a.FamilyName is not null || a.GivenNames is not null) { Want(a.FamilyName, "family"); Want(a.GivenNames, "given"); }
        else Want(a.Name, "name");
        Want(a.Unconsumed, "unplaced");
        foreach (var (text, part) in wanted.OrderByDescending(w => w.Text.Length))
        {
            for (var at = input.IndexOf(text, StringComparison.OrdinalIgnoreCase); at >= 0; at = input.IndexOf(text, at + 1, StringComparison.OrdinalIgnoreCase))
            {
                if (Enumerable.Range(at, text.Length).Any(i => claimed[i] is not null)) continue;
                // a short part must stand as a word of its own: "ed" is not found inside "Edward"
                if (text.Length < 4 && ((at > 0 && char.IsLetterOrDigit(input[at - 1])) || (at + text.Length < input.Length && char.IsLetterOrDigit(input[at + text.Length])))) continue;
                for (var i = at; i < at + text.Length; i++) claimed[i] = part;
                break;
            }
        }
        var parts = new List<AnatomyPart>();
        for (var i = 0; i < input.Length;)
        {
            var j = i;
            while (j < input.Length && claimed[j] == claimed[i]) j++;
            parts.Add(new AnatomyPart(input[i..j], claimed[i]));
            i = j;
        }
        return parts;
    }
}
