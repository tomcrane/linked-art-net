using System.Text;
using System.Text.Json;
using LinkedArtNet.Alignment.Reconciliation;

namespace LinkedArtNet.Alignment.Import;

/// <summary>One field a model says should be gathered, and how it reads it. Nothing here is acted on: a person confirms.</summary>
/// <param name="Holds">person, body, person_or_body, place, subject, genre_or_form or other.</param>
/// <param name="ListSeparator">What divides several names in one value; empty when a value is one name.</param>
/// <param name="SubdivisionSeparator">What divides a heading from its subdivisions; empty when there are none.</param>
/// <param name="Role">none, brackets_at_end or other: where a value says what the named one did.</param>
public sealed record AdvisedField(string Field, string Holds, string Context, string Label, string About, string ListSeparator, string SubdivisionSeparator,
    string Role, string Habits, string Confidence, string Reason);

public sealed record AdvisedNote(string Field, string Reason);

/// <summary>
/// A model's reading of an export's profile: which fields to gather and how each is written, which only look like names, which sort
/// the records into kinds a project might leave out, which values stand for "not stated", and what it would ask the cataloguers.
/// </summary>
public sealed record ExportAdvice(string Summary, AdvisedNote RecordId, IReadOnlyList<AdvisedField> Gather, IReadOnlyList<AdvisedNote> LeaveAlone, IReadOnlyList<AdvisedNote> RecordKinds,
    IReadOnlyList<string> NotNames, IReadOnlyList<string> Questions, string Model)
{
    public long InputTokens { get; init; }
    public long OutputTokens { get; init; }
    public double Seconds { get; init; }
    /// <summary>When the answer checks another model's: each point where it differs and why; empty when it agrees.</summary>
    public IReadOnlyList<string> Changes { get; init; } = [];

    /// <summary>
    /// What software would act on, in one comparable form: the record's identifier, each gathered field with what it holds, its
    /// two dividers (spaces round them apart) and where its role is, and the fields that sort records. Two answers with the same
    /// lines agree, whatever their words; the labels, sentences, habits and questions are for people and are not compared.
    /// </summary>
    public IReadOnlyList<string> Acts() =>
    [
        $"record: {RecordId.Field}",
        .. Gather.OrderBy(f => f.Field, StringComparer.Ordinal).Select(f => $"gather {f.Field}: {f.Holds}; list \"{f.ListSeparator.Trim()}\"; subdivisions \"{f.SubdivisionSeparator.Trim()}\"; role {f.Role}"),
        .. RecordKinds.Select(n => n.Field).Distinct().Order(StringComparer.Ordinal).Select(f => $"sorts records: {f}"),
    ];

    /// <summary>The lines of <see cref="Acts"/> that one answer has and the other has not, each marked with whose it is.</summary>
    public IReadOnlyList<string> Differences(ExportAdvice other)
    {
        var mine = Acts(); var theirs = other.Acts();
        return [.. mine.Except(theirs).Select(l => $"{Model}: {l}"), .. theirs.Except(mine).Select(l => $"{other.Model}: {l}")];
    }

    /// <summary>
    /// What the model is told, whoever is asked. General: it names no project's data.
    /// </summary>
    public const string Instructions =
        """
        You are helping to set up a project that aligns the names in a library's, archive's or museum's catalogue export with authority files (Getty ULAN, AAT and TGN, the Library of Congress, Wikidata, VIAF).

        You are given a PROFILE of an export that nobody has described to us: its format, its number of records, and every field with how many records fill it, how many different values it has, observations counted mechanically (how values are written, marks that may divide a list, identifiers seen), its commonest values with their counts, and a spread of sample values. The observations are counts of surface patterns and are often wrong about meaning: a mark counted as "may divide a list" may be part of a name. Trust the samples over the observations.

        Say which fields should be gathered for alignment: fields whose values name people, organisations, families, places, subjects, or kinds of thing. For each, say how it is written, so that software can take the names out:
        - whether one value holds several names and what divides them (give the exact characters, with their spaces);
        - whether a subject heading has subdivisions and what divides them from the heading (the exact characters; a catalogue may use a single hyphen where the standard uses two);
        - whether a value says what the named one did (a role), and where;
        - any habit the software must know: square brackets round a supplied value, a value that is a statement and not a name, life dates in the name, a qualifier in round brackets, text that is two names joined by a phrase.

        Also say:
        - which field identifies a record;
        - which fields look as if they hold names and should NOT be gathered (titles, notes, physical description, shelf marks), briefly why;
        - which fields sort the records into kinds (a class, a medium, a status) that a project may want to leave out, such as records for things not held;
        - values that stand for "not stated" and are no name (for example a cataloguer's abbreviation for "no publisher named");
        - questions you would put to the cataloguers, where the profile leaves something that matters open.

        When another model's answer follows the profile, check it against the profile and do not defer to it: it may be wrong, and so may you. Give your own complete answer in the same form. In "changes" list each point where your answer differs from the other's in what software would do (a field gathered or not, what it holds, a divider, where the role is, the record's identifier, a field that sorts records), with the evidence from the profile that decides it. Where the other answer is right, keep it exactly, dividers included, so that agreement shows. Leave "changes" empty when you are answering first, or when you differ in nothing software would act on.

        Use the field's own path exactly as the profile writes it. Give each gathered field a short lower-case context name (it may be the field's own name), a label in plain words for a reviewer, and one sentence on what the field holds in this catalogue. Say how sure you are. Do not invent fields. If the export is MARC, say so in the summary and concentrate on what departs from the standard.
        """;

    /// <summary>The message: the profile as text, with its fuller samples.</summary>
    public static string Compose(ExportProfile profile, string? otherAnswerJson = null) => "The profile:\n\n" + profile.ToText(samples: 12)
        + (otherAnswerJson is null ? "" : "\n\n----\n\nAnother model's answer, to be checked:\n\n" + otherAnswerJson);

    public static Dictionary<string, JsonElement> Schema()
    {
        static object Note(string what) => new
        {
            type = "array", description = what,
            items = new { type = "object", additionalProperties = false, required = new[] { "field", "reason" }, properties = new { field = new { type = "string" }, reason = new { type = "string" } } },
        };
        var schema = new
        {
            type = "object", additionalProperties = false,
            required = new[] { "summary", "record_id", "gather", "leave_alone", "record_kinds", "not_names", "questions", "changes" },
            properties = new
            {
                summary = new { type = "string", description = "Two or three sentences: what kind of export this is and what kind of collection it describes." },
                record_id = new { type = "object", additionalProperties = false, required = new[] { "field", "reason" }, properties = new { field = new { type = "string" }, reason = new { type = "string" } } },
                gather = new
                {
                    type = "array", description = "The fields to gather for alignment.",
                    items = new
                    {
                        type = "object", additionalProperties = false,
                        required = new[] { "field", "holds", "context", "label", "about", "list_separator", "subdivision_separator", "role", "habits", "confidence", "reason" },
                        properties = new
                        {
                            field = new { type = "string", description = "The field's path exactly as the profile writes it." },
                            holds = new { type = "string", @enum = new[] { "person", "body", "person_or_body", "place", "subject", "genre_or_form", "other" } },
                            context = new { type = "string", description = "A short lower-case name for what the field's values are." },
                            label = new { type = "string", description = "The field's name in plain words, for a reviewer." },
                            about = new { type = "string", description = "One sentence on what the field holds in this catalogue." },
                            list_separator = new { type = "string", description = "The exact characters that divide several names in one value, with their spaces; empty when a value is one name." },
                            subdivision_separator = new { type = "string", description = "The exact characters that divide a heading from its subdivisions; empty when there are none." },
                            role = new { type = "string", @enum = new[] { "none", "brackets_at_end", "other" }, description = "Where a value says what the named one did." },
                            habits = new { type = "string", description = "Anything else software must know to take the names out; empty when nothing." },
                            confidence = new { type = "string", @enum = new[] { "high", "medium", "low" } },
                            reason = new { type = "string" },
                        },
                    },
                },
                leave_alone = Note("Fields that look as if they hold names and should not be gathered."),
                record_kinds = Note("Fields that sort the records into kinds a project may want to leave out."),
                not_names = new { type = "array", description = "Values that stand for 'not stated' and are no name.", items = new { type = "string" } },
                questions = new { type = "array", description = "Questions for the cataloguers.", items = new { type = "string" } },
                changes = new { type = "array", description = "When checking another answer: each point where yours differs in what software would do, with the evidence. Empty otherwise.", items = new { type = "string" } },
            },
        };
        return JsonSerializer.SerializeToElement(schema).Deserialize<Dictionary<string, JsonElement>>()!;
    }

    /// <summary>
    /// The answer as RULES a project could be built by, for a person to read, mend and confirm: a context for each field to
    /// gather (named by the field), the reading of the field into it, which field names a record, and the values that are no
    /// names. Nothing is acted on until the file made of this is given to a build. What the answer says in words only (a field's
    /// habits, the questions for the cataloguers) is not in the rules and is said in the notes, so that nothing is taken for done.
    /// The settings by kind are the ones tried on the first library (a person read by the "default" name reading; a subject as a
    /// heading with the Library of Congress Subject Headings its own vocabulary, WHICH IS AN ASSUMPTION for any other export and
    /// is said so). The title and year fields are GUESSED from the profile's field names and said so.
    /// </summary>
    public (ProjectManifest Rules, IReadOnlyList<string> Notes) ToRules(ExportProfile profile)
    {
        var contexts = new Dictionary<string, ContextRuleJson>(StringComparer.OrdinalIgnoreCase);
        var readings = new List<FieldReading>();
        var notes = new List<string>();
        foreach (var g in Gather)
        {
            var key = g.Field.TrimStart('@').Replace('/', '.');
            var (sub, list) = (g.SubdivisionSeparator.Trim(), g.ListSeparator.Trim());
            if (sub.Length > 0 && list.Length > 0) notes.Add($"{g.Field}: both a list (\"{list}\") and subdivisions (\"{sub}\") are said: a context divides one way, so the subdivisions are taken and the list is NOT divided");
            PartsRuleJson? parts = sub.Length > 0 ? new(PartsShape.Compound, sub, Context: key + ":sub", HeadContext: key + ":head") : list.Length > 0 ? new(PartsShape.List, list) : null;
            string? label = g.Label.Length > 0 ? g.Label : null, about = g.About.Length > 0 ? g.About : null;
            ContextRuleJson? rule = g.Holds switch
            {
                "person" => new([EntityClass.Person], "default", Parts: parts, Label: label, About: about),
                "body" => new([EntityClass.Group], "default", Parts: parts, Label: label, About: about),
                "person_or_body" => new([EntityClass.Group, EntityClass.Person], "default", Parts: parts, Label: label, About: about),
                "place" => new([EntityClass.Place], Qualified: true, Parts: parts, Label: label, About: about),
                "subject" => new([EntityClass.Type, EntityClass.Person, EntityClass.Group, EntityClass.Place, EntityClass.Event], "marc", Home: "lcsh", ParseDatedOnly: true, Parts: parts, Label: label, About: about),
                "genre_or_form" => new([EntityClass.Type], Parts: parts, Label: label, About: about),
                _ => null,
            };
            if (rule is null) { notes.Add($"{g.Field}: said to hold \"{g.Holds}\", which no kind of context reads: NOT in the rules; a person says what it is"); continue; }
            contexts[key] = rule;
            if (sub.Length > 0)
            {
                contexts[key + ":head"] = rule with { Parts = null, Label = (label ?? key) + ", main heading", About = null };
                contexts[key + ":sub"] = new([EntityClass.Type, EntityClass.Place, EntityClass.Period], Home: rule.Home, Label: (label ?? key) + ", subdivision");
            }
            if (g.Holds == "subject") notes.Add($"{g.Field}: read as subject headings with the Library of Congress Subject Headings as their own vocabulary: an assumption, to be changed if the catalogue uses another");
            if (sub == "-") notes.Add($"{g.Field}: the subdivisions are said to be divided by ONE hyphen: every hyphen divides, also the one inside a name (\"Burne-Jones\"): read the habits the answer gives before keeping this");
            readings.Add(new FieldReading(g.Field, key, RoleAtEnd: g.Role == "brackets_at_end"));
            if (g.Role is not ("none" or "brackets_at_end" or "")) notes.Add($"{g.Field}: its role is said to be written \"{g.Role}\", which the reader does not take out: it stays in the name");
            if (g.Habits.Length > 0) notes.Add($"{g.Field}: habits the rules do not carry: {g.Habits}");
        }
        string? Named(params string[] names) => names.Select(n => profile.Fields.FirstOrDefault(f => string.Equals(f.Path, n, StringComparison.OrdinalIgnoreCase))?.Path).FirstOrDefault(p => p is not null);
        var title = Named("title", "maintitle", "titlemain", "name");
        var year = Named("year", "date", "pubdate", "datepub", "publicationdate", "pubyear", "dateofpublication");
        notes.Add(title is null ? "no field named like a title was found: the desk will show none until a person names one" : $"the title is GUESSED to be the field \"{title}\" by its name");
        notes.Add(year is null ? "no field named like a date was found: records are undated until a person names one" : $"the year is GUESSED to be read from the field \"{year}\" by its name");
        foreach (var k in RecordKinds) notes.Add($"{k.Field} sorts the records into kinds a project might leave out: NOT in the rules ({k.Reason})");
        var rules = new ProjectManifest
        {
            Contexts = contexts, Readings = readings, Record = new(RecordId.Field, title, year), NotNames = [.. NotNames],
            Systems = new Dictionary<string, SourceSystemJson>(StringComparer.OrdinalIgnoreCase) { ["library"] = new("The export", RecordId.Field) },
        };
        return (rules, notes);
    }

    public static ExportAdvice Parse(string json, string model)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        static string Text(JsonElement e, string p) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(p, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
        IEnumerable<JsonElement> Items(string p) => root.TryGetProperty(p, out var v) && v.ValueKind == JsonValueKind.Array ? v.EnumerateArray().ToList() : [];
        List<AdvisedNote> Notes(string p) => [.. Items(p).Select(x => new AdvisedNote(Text(x, "field"), Text(x, "reason")))];
        return new(Text(root, "summary"), root.TryGetProperty("record_id", out var id) ? new(Text(id, "field"), Text(id, "reason")) : new("", ""),
            [.. Items("gather").Select(x => new AdvisedField(Text(x, "field"), Text(x, "holds"), Text(x, "context"), Text(x, "label"), Text(x, "about"), Text(x, "list_separator"),
                Text(x, "subdivision_separator"), Text(x, "role"), Text(x, "habits"), Text(x, "confidence"), Text(x, "reason")))],
            Notes("leave_alone"), Notes("record_kinds"), [.. Items("not_names").Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()!)],
            [.. Items("questions").Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()!)], model)
            { Changes = [.. Items("changes").Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()!).Where(x => x.Length > 0)] };
    }

    public string ToText()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"{Model}: {Summary}");
        sb.AppendLine();
        sb.AppendLine($"A record is named by {RecordId.Field}: {RecordId.Reason}");
        sb.AppendLine();
        sb.AppendLine("Gather:");
        foreach (var f in Gather)
        {
            sb.AppendLine($"  {f.Field} -> {f.Context} ({f.Holds}; {f.Confidence}): {f.Label}. {f.About}");
            if (f.ListSeparator.Length > 0) sb.AppendLine($"      a list, divided by \"{f.ListSeparator}\"");
            if (f.SubdivisionSeparator.Length > 0) sb.AppendLine($"      subdivisions after \"{f.SubdivisionSeparator}\"");
            if (f.Role != "none") sb.AppendLine($"      role: {f.Role}");
            if (f.Habits.Length > 0) sb.AppendLine($"      habits: {f.Habits}");
            sb.AppendLine($"      why: {f.Reason}");
        }
        void Section(string title, IEnumerable<string> lines) { var l = lines.ToList(); if (l.Count == 0) return; sb.AppendLine(); sb.AppendLine(title); foreach (var x in l) sb.AppendLine("  " + x); }
        Section("Leave alone:", LeaveAlone.Select(n => $"{n.Field}: {n.Reason}"));
        Section("Fields that sort records into kinds:", RecordKinds.Select(n => $"{n.Field}: {n.Reason}"));
        Section("Not names:", NotNames);
        Section("Questions for the cataloguers:", Questions);
        Section("Where it differs from the answer it checked:", Changes);
        return sb.ToString();
    }
}
