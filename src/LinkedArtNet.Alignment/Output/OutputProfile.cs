using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using LinkedArtNet.Alignment.Import;

namespace LinkedArtNet.Alignment.Output;

/// <summary>A concept by its address and name: the kind of a statement, an identifier or a name; a language; a role.</summary>
public sealed record Concept(string Id, string? Label = null);

/// <summary>
/// One row of a project's output profile: one field of its export (or one code within a coded field), what the description of
/// the export counted of it, and WHAT IT BECOMES in the Linked Art. The owner, 2026-12-05: nothing is lost by accident; what is
/// left out is left out by a person's decision, seen and counted, and may differ by the use the output is for.
/// A row is UNDECIDED until it has <see cref="As"/>: an undecided field is written nowhere and counted at every run.
/// </summary>
/// <param name="Field">The field as the export's description writes it ("title", "@ID", "notescsvx").</param>
/// <param name="Code">For a coded field, the code this row is for ("BIB"); null for the field whole.</param>
/// <param name="As">What it becomes: one of <see cref="OutputKinds.All"/>; "nothing" leaves it out (say why in <see cref="Reason"/>); null is undecided.</param>
/// <param name="Kind">For a name, an identifier or a statement: the concept that says which kind (an AAT address and its name).</param>
/// <param name="Label">For a statement: a display name written beside it ("Seller").</param>
/// <param name="On">"work" (what the record says) or "copy" (the thing on the shelf).</param>
/// <param name="Administrative">Housekeeping (shelving, accession, dates of cataloguing): written for the use "full", left out of any other.</param>
/// <param name="Reason">Why it is left out, or a note on the decision.</param>
/// <param name="RoleInBrackets">For makers: a bracket ending the name is the part played ("Hawkes, Dean (editor)"), looked up in the profile's roles; one not in the table is reported.</param>
public sealed record OutputRow(string Field, string? Code = null, int Records = 0, long Values = 0, string? Sample = null,
    string? As = null, Concept? Kind = null, string? Label = null, string On = "work", bool Administrative = false, string? Reason = null, bool RoleInBrackets = false);

/// <summary>A field whose one value holds several coded parts: "(BIB) Includes index || (GEN) Signed by the author".</summary>
/// <param name="Pattern">A regular expression with two groups: the code, and the text.</param>
public sealed record CodedField(string Field, string Separator, string Pattern);

/// <summary>Records that are not written at all: a field's value decides. Exactly one of <see cref="Is"/> and <see cref="StartsWith"/>.</summary>
/// <param name="Loosely">Compared in capitals with brackets taken off, as the first converter compared a class.</param>
/// <param name="AndField">A second field that must also have a value starting <paramref name="AndStartsWith"/> for the rule to hold.</param>
public sealed record LeaveOut(string Field, string? Is = null, string? StartsWith = null, bool Loosely = false, string Reason = "",
    string? AndField = null, string? AndStartsWith = null);

/// <summary>What a medium says of the work and of the copy ("Exhibition catalogue": an exhibition catalogue, a book).</summary>
public sealed record MediumPair(Concept? Work = null, Concept? Copy = null);

/// <summary>A role a name plays, and the kind of activity it is a part of: Creation (of the work), Production (of the copy), Provenance, Publication, Subject.</summary>
public sealed record OutputRole(string Id, string? Label, string Activity);

/// <summary>
/// A project's own knowledge of what its export becomes in Linked Art: a table a person reads and mends, made first from the
/// export's description (<see cref="OutputProfiles.Draft"/>) with every row undecided. File first (2026-12-05); a page of the
/// workbench later.
/// </summary>
public sealed record OutputProfile
{
    public string Export { get; init; } = "";
    public int Records { get; init; }
    /// <summary>The system the records were collected under: where the store is asked for a record's names.</summary>
    public string System { get; init; } = "library";
    /// <summary>The address of a work below the project's, and of its copies ("library/work/", "library/object/").</summary>
    public string WorkPath { get; init; } = "work/";
    public string CopyPath { get; init; } = "object/";
    public List<CodedField> Coded { get; init; } = [];
    public List<LeaveOut> LeaveOut { get; init; } = [];
    public List<OutputRow> Rows { get; init; } = [];
    public Dictionary<string, Concept> Languages { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, MediumPair> Media { get; init; } = new(StringComparer.Ordinal);
    public Dictionary<string, OutputRole> Roles { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Words in a note of accession numbers that are not numbers ("All", "Archive"): dropped before the numbers are counted.</summary>
    public List<string> AccessionNoteWords { get; init; } = [];
    /// <summary>Where the tables came from: every shipped table says its source.</summary>
    public string Credit { get; init; } = "";

    public static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = global::System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping, PropertyNameCaseInsensitive = true,
    };

    public static OutputProfile Read(string path) => JsonSerializer.Deserialize<OutputProfile>(File.ReadAllText(path), Json) ?? throw new InvalidOperationException($"{path} is not an output profile.");
    public void Write(string path) => File.WriteAllText(path, JsonSerializer.Serialize(this, Json));

    // (a table read back from JSON does not keep its way of comparing: these look up without regard to case whatever made it)
    public Concept? LanguageOf(string code) => Languages.FirstOrDefault(kv => string.Equals(kv.Key, code, StringComparison.OrdinalIgnoreCase)).Value;
    public OutputRole? RoleOf(string said) => Roles.FirstOrDefault(kv => string.Equals(kv.Key, said, StringComparison.OrdinalIgnoreCase)).Value;

    public OutputRow? Row(string field, string? code = null) => Rows.FirstOrDefault(r => string.Equals(r.Field, field, StringComparison.OrdinalIgnoreCase) && r.Code == code);
    public IEnumerable<OutputRow> Undecided => Rows.Where(r => r.As is null);
}

public static class OutputKinds
{
    public const string Id = "id", Title = "title", Name = "name", Identifier = "identifier", Statement = "statement", Language = "language", Medium = "medium",
        Maker = "maker", Publisher = "publisher", Place = "place", Subject = "subject", Year = "year", Location = "location", Accession = "accession", AccessionNote = "accession-note", Nothing = "nothing";

    /// <summary>What a field can become, each with what it means: the vocabulary of the profile's "as".</summary>
    public static readonly IReadOnlyDictionary<string, string> All = new Dictionary<string, string>
    {
        [Id] = "the record's own number: the address of its work and copies, and an identifier on the work",
        [Title] = "the title: the Primary Name of the work and of each copy",
        [Name] = "another name of the work (an alternative title, a series title): say which in kind",
        [Identifier] = "a number the work or the copy bears (ISBN, class mark): say which in kind",
        [Statement] = "a note kept in its words: say which kind of note in kind, and a display name in label if wanted",
        [Language] = "the language of the text, by a code looked up in the profile's languages",
        [Medium] = "what kind of thing the work is and the copy is, looked up in the profile's media",
        [Maker] = "names of those who made the work: the entity each was matched to, with the role written beside the name",
        [Publisher] = "who published it: the entities, on a Publishing activity",
        [Place] = "where it was published: the entities, on the Publishing activity",
        [Subject] = "what it is about: the entities",
        [Year] = "when it was published: a time span on the Publishing activity",
        [Location] = "where a copy is kept: one copy for each value",
        [Accession] = "a copy's accession number, in step with the locations",
        [AccessionNote] = "accession numbers written in a note, not beside each copy: shared out among the copies where that can be told (one copy; as many numbers as copies; one number), else counted as not placed",
        [Nothing] = "left out: say why in reason",
    };
}

public static class OutputProfiles
{
    /// <summary>
    /// The first form of a profile: every field the export's description found, with its counts and a sample, UNDECIDED; and for
    /// each coded field, a row for each code met, counted by reading the export once.
    /// </summary>
    public static OutputProfile Draft(ExportProfile described, IReadOnlyList<CodedField> coded)
    {
        // (a coded field has no row of its own: its codes are its rows)
        var rows = described.Fields.Where(f => !coded.Any(c => string.Equals(c.Field, f.Path, StringComparison.OrdinalIgnoreCase)))
            .Select(f => new OutputRow(f.Path, null, f.Records, f.Values, f.Samples.FirstOrDefault())).ToList();
        if (coded.Count > 0)
        {
            var counts = new Dictionary<(string Field, string Code), (int Values, string Sample)>();
            var patterns = coded.ToDictionary(c => c.Field, c => (c.Separator, Regex: new Regex(c.Pattern, RegexOptions.Compiled | RegexOptions.Singleline)), StringComparer.OrdinalIgnoreCase);
            foreach (var record in ExportProfiler.XmlRecordFields(described.File))
                foreach (var (path, text) in record)
                    if (patterns.TryGetValue(path, out var how))
                        foreach (var (code, value) in Parts(text, how.Separator, how.Regex))
                            counts[(path, code)] = counts.TryGetValue((path, code), out var seen) ? (seen.Values + 1, seen.Sample) : (1, value.Length > 80 ? value[..80] : value);
            foreach (var ((field, code), (values, sample)) in counts.OrderBy(kv => kv.Key.Field, StringComparer.Ordinal).ThenByDescending(kv => kv.Value.Values))
                rows.Add(new OutputRow(field, code, 0, values, sample));
        }
        return new OutputProfile { Export = described.File, Records = described.Records, Coded = [.. coded], Rows = rows };
    }

    /// <summary>The coded parts of one value; a part with no code is given the code "" (and is a row of its own).</summary>
    public static IEnumerable<(string Code, string Text)> Parts(string value, string separator, Regex pattern)
    {
        foreach (var part in value.Split(separator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            yield return pattern.Match(part) is { Success: true } m ? (m.Groups[1].Value, m.Groups[2].Value.Trim()) : ("", part);
    }

    /// <summary>The profile as a page of text: what is decided, what is left out and why, and what nobody has decided.</summary>
    public static string Text(OutputProfile p)
    {
        var w = new StringWriter();
        w.WriteLine($"OUTPUT PROFILE of {Path.GetFileName(p.Export)} ({p.Records:N0} records)");
        w.WriteLine($"records left out whole: {(p.LeaveOut.Count == 0 ? "none" : "")}");
        foreach (var l in p.LeaveOut) w.WriteLine($"  {l.Field} {(l.Is is not null ? $"is \"{l.Is}\"" : $"starts \"{l.StartsWith}\"")}{(l.AndField is null ? "" : $" and {l.AndField} starts \"{l.AndStartsWith}\"")}: {l.Reason}");
        string Line(OutputRow r) => $"  {r.Field + (r.Code is null ? "" : $" ({(r.Code.Length == 0 ? "no code" : r.Code)})"),-22} {(r.Code is null ? r.Records : r.Values),8:N0}  " +
            (r.As is null ? "UNDECIDED" : r.As == OutputKinds.Nothing ? $"left out: {r.Reason}" : $"{r.As}{(r.Kind is null ? "" : $" [{r.Kind.Label ?? r.Kind.Id}]")} on the {r.On}{(r.Administrative ? " (administrative)" : "")}{(r.Label is null ? "" : $" as \"{r.Label}\"")}{(r.Reason is null ? "" : $"  ({r.Reason})")}") +
            (r.As is null && r.Sample is not null ? $"   e.g. {r.Sample}" : "");
        foreach (var group in new[] { ("WRITTEN", p.Rows.Where(r => r.As is not null && r.As != OutputKinds.Nothing)), ("LEFT OUT", p.Rows.Where(r => r.As == OutputKinds.Nothing)), ("UNDECIDED", p.Undecided) })
        {
            w.WriteLine($"{group.Item1}: {group.Item2.Count()}");
            foreach (var r in group.Item2) w.WriteLine(Line(r));
        }
        w.WriteLine($"tables: languages {p.Languages.Count}, media {p.Media.Count}, roles {p.Roles.Count}{(p.Credit.Length > 0 ? $"; {p.Credit}" : "")}");
        return w.ToString();
    }
}
