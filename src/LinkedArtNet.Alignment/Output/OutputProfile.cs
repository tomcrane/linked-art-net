using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using LinkedArtNet.Alignment.Import;
using LinkedArtNet.Vocabulary;

namespace LinkedArtNet.Alignment.Output;

/// <summary>A concept by its address and name: the kind of a statement, an identifier or a name; a language; a role.</summary>
public sealed record Concept(string Id, string? Label = null);

/// <summary>An ISBN told by its form and its check digit, with nothing looked up.</summary>
public static class Isbn
{
    /// <summary>The digits (and a final X) of a number written with hyphens or spaces.</summary>
    public static string Plain(string text) => new string([.. text.Where(c => char.IsAsciiDigit(c) || c is 'X' or 'x')]).ToUpperInvariant();

    /// <summary>Ten characters, nine digits and a digit or X: the form of an ISBN-10, whether or not the check digit agrees.</summary>
    public static bool HasForm10(string s) => s.Length == 10 && s[..9].All(char.IsAsciiDigit) && (char.IsAsciiDigit(s[9]) || s[9] == 'X');

    public static bool Valid10(string s) => HasForm10(s) && s.Select((c, i) => (10 - i) * (c == 'X' ? 10 : c - '0')).Sum() % 11 == 0;

    public static bool Valid13(string s) => s.Length == 13 && s.All(char.IsAsciiDigit) && (s.StartsWith("978", StringComparison.Ordinal) || s.StartsWith("979", StringComparison.Ordinal))
        && s.Select((c, i) => (c - '0') * (i % 2 == 0 ? 1 : 3)).Sum() % 10 == 0;

    /// <summary>The 13-digit form of a valid ISBN-10.</summary>
    public static string To13(string ten)
    {
        var body = "978" + ten[..9];
        return body + (10 - body.Select((c, i) => (c - '0') * (i % 2 == 0 ? 1 : 3)).Sum() % 10) % 10;
    }
}

/// <summary>
/// One row of a project's output profile: one field of its export (or one code within a coded field), what the description of
/// the export counted of it, and WHAT IT BECOMES in the Linked Art. The owner, 2026-12-05: nothing is lost by accident; what is
/// left out is left out by a person's decision, seen and counted, and may differ by the use the output is for.
/// A row is UNDECIDED until it has <see cref="As"/>: an undecided field is written nowhere and counted at every run.
/// </summary>
/// <param name="Field">The field as the export's description writes it ("title", "@ID", "notescsvx"; a MARC tag, "245"); or, for
/// names, the field the alignment gathered them under ("publisher", "subject"): their row says what they are to the record.</param>
/// <param name="Code">For a coded field, the code this row is for ("BIB"); null for the field whole. For a MARC field, the
/// subfields the row takes: one letter, each occurrence a value of its own ("a"); several, written together as one value ("abnp").</param>
/// <param name="As">What it becomes: one of <see cref="OutputKinds.All"/>; "nothing" leaves it out (say why in <see cref="Reason"/>); null is undecided.</param>
/// <param name="Kind">For a name, an identifier or a statement: the concept that says which kind (an AAT address and its name).</param>
/// <param name="Label">For a statement: a display name written beside it ("Seller"). For an identifier: what the number is called where it came from (the column's name), written as the identifier's label.</param>
/// <param name="On">"work" (what the record says) or "copy" (the thing on the shelf).</param>
/// <param name="Administrative">Housekeeping (shelving, accession, dates of cataloguing): written for the use "full", left out of any other.</param>
/// <param name="Reason">Why it is left out, or a note on the decision.</param>
/// <param name="Matches">For a field whose values are of several kinds (a class mark, a size, a housekeeping word in one field): a
/// regular expression; the row is for the values it matches. Rows of a field are tried in the order written, those with an
/// expression first; a row with none takes the rest.</param>
/// <param name="Then">Two fields written as one. On the row that is written: the field whose value in the same record is put
/// after this one's ("series" then "seriesno"). On a row "as": "joined": the field this one is written with.</param>
/// <param name="ThenWith">What stands between the two (", number "); a space where not said.</param>
/// <param name="RoleInBrackets">For makers: a bracket ending the name is the part played ("Hawkes, Dean (editor)"), looked up in the profile's roles; one not in the table is reported.</param>
public sealed record OutputRow(string Field, string? Code = null, int Records = 0, long Values = 0, string? Sample = null,
    string? As = null, Concept? Kind = null, string? Label = null, string On = "work", bool Administrative = false, string? Reason = null, bool RoleInBrackets = false, string? Matches = null, string? Then = null, string? ThenWith = null);

/// <summary>A field whose one value holds several coded parts: "(BIB) Includes index || (GEN) Signed by the author".</summary>
/// <param name="Pattern">A regular expression with two groups: the code, and the text.</param>
public sealed record CodedField(string Field, string Separator, string Pattern);

/// <summary>Records that are not written at all: a field's value decides. Exactly one of <see cref="Is"/>, <see cref="StartsWith"/>,
/// <see cref="IsNot"/> and <see cref="Blank"/>.</summary>
/// <param name="IsNot">The rule holds when no value of the field is this one: a record without the field is left out too ("status" is not "Catalogued").</param>
/// <param name="Blank">The rule holds when the record has no value of the field.</param>
/// <param name="Loosely">Compared in capitals with brackets taken off, as the first converter compared a class.</param>
/// <param name="AndField">A second field that must also have a value starting <paramref name="AndStartsWith"/> for the rule to hold.</param>
public sealed record LeaveOut(string Field, string? Is = null, string? StartsWith = null, bool Loosely = false, string Reason = "",
    string? AndField = null, string? AndStartsWith = null, string? IsNot = null, bool Blank = false)
{
    private static string Loose(string v) => v.ToUpperInvariant().Replace("(", "").Replace(")", "");

    /// <summary>The reason a record is not written, by the first of the rules that holds; null when none does. <paramref name="valuesOf"/> gives the record's values of a field.</summary>
    public static string? ReasonOf(IReadOnlyList<LeaveOut> rules, Func<string, IEnumerable<string>> valuesOf) =>
        FirstOf(rules, valuesOf) is { } first ? rules[first].Reason : null;

    /// <summary>The first of the rules that holds for a record, by its place among them; null when none does.</summary>
    public static int? FirstOf(IReadOnlyList<LeaveOut> rules, Func<string, IEnumerable<string>> valuesOf)
    {
        for (var i = 0; i < rules.Count; i++)
        {
            var rule = rules[i];
            var values = valuesOf(rule.Field).Select(v => rule.Loosely ? Loose(v.Trim()) : v.Trim()).Where(v => v.Length > 0).ToList();
            var holds = rule.Blank ? values.Count == 0
                : rule.IsNot is { } not ? !values.Contains(not, StringComparer.Ordinal)
                : values.Any(v => rule.Is is { } exactly ? v == exactly : rule.StartsWith is { } start && v.StartsWith(start, StringComparison.Ordinal));
            if (!holds) continue;
            if (rule.AndField is null || valuesOf(rule.AndField).Any(v => v.Trim().StartsWith(rule.AndStartsWith ?? "", StringComparison.Ordinal))) return i;
        }
        return null;
    }

    /// <summary>The rule in words: "CatalogueStatus is not "Catalogued": a draft".</summary>
    public string Text() => $"{Words()}: {Reason}";

    /// <summary>The rule in words without its reason: "accessrestrict starts \"Closed\"".</summary>
    public string Words() => $"{Field} {(Blank ? "has no value" : IsNot is not null ? $"is not \"{IsNot}\"" : Is is not null ? $"is \"{Is}\"" : $"starts \"{StartsWith}\"")}{(AndField is null ? "" : $" and {AndField} starts \"{AndStartsWith}\"")}";
}

/// <summary>What a medium says of the work and of the copy ("Exhibition catalogue": an exhibition catalogue, a book).</summary>
public sealed record MediumPair(Concept? Work = null, Concept? Copy = null);

/// <summary>A place a copy is kept, as the export's code for it names it: its address below the project's, and its name.</summary>
public sealed record OutputPlace(string Path, string Label);

/// <summary>(The kinds of activity of a role, and where each is written: "Creation" a part of the work's making; "Production" a
/// part of each copy's making (printer, binder); "Provenance" a provenance statement on each copy (former owner, donor);
/// "Activity" the publishing itself (a publisher said among the makers); "Publication" a part of the publishing (bookseller);
/// "Other" what the work is about (addressee). The names are the first converter's.)</summary>
/// <summary>A role a name plays, and the kind of activity it is a part of: Creation (of the work), Production (of the copy), Provenance, Publication, Subject.</summary>
/// <param name="AboutIfAlsoSubject">
/// For a role of the activity Creation: one named in it whom the SAME record's subjects also name is what the work is ABOUT,
/// not one of its makers (the owner, 2026-12-22: "Constable, John (artist)" in an exhibition catalogue whose subject heading is
/// "Constable, John, 1776-1837--Exhibitions"; a catalogue in the artist's lifetime the same). The cataloguer said it, so the
/// rule needs no dates and nothing of the collection. A project turns it on role by role.
/// </param>
public sealed record OutputRole(string Id, string? Label, string Activity, bool AboutIfAlsoSubject = false);

/// <summary>
/// A project's own knowledge of what its export becomes in Linked Art: a table a person reads and mends, made first from the
/// export's description (<see cref="OutputProfiles.Draft"/>) with every row undecided. File first (2026-12-05); a page of the
/// workbench later.
/// </summary>
public sealed record OutputProfile
{
    public string Export { get; init; } = "";
    /// <summary>
    /// The export by its NAME below the back end's folder of exports, where a build left it: what the job "write-output" is
    /// asked to read when a person presses "Write the output". Null where no build said (a profile made by hand from a file
    /// elsewhere): the output is then written by a job asked for with the export's name.
    /// </summary>
    public string? ExportName { get; init; }
    /// <summary>
    /// <see cref="ArchiveFormat"/> where the system is an archive's descriptions (EAD): such a system is written by its
    /// levels and not by a table of fields, so its profile has no rows and nothing to decide; it keeps the export's name, from
    /// which the system is read again. Null for a catalogue of records, written by the rows.
    /// </summary>
    public string? Format { get; init; }
    public const string ArchiveFormat = "ead";
    [System.Text.Json.Serialization.JsonIgnore] public bool IsArchive => Format == ArchiveFormat;
    public int Records { get; init; }
    /// <summary>The system the records were collected under: where the store is asked for a record's names.</summary>
    public string System { get; init; } = "library";
    /// <summary>The address of a work below the project's, and of its copies ("library/work/", "library/object/").</summary>
    public string WorkPath { get; init; } = "work/";
    public string CopyPath { get; init; } = "object/";
    /// <summary>The address of a series below the project's: a text of its own, which the works in it are parts of.</summary>
    public string SeriesPath { get; init; } = "series/";
    /// <summary>The address of a record's online copies below the project's.</summary>
    public string DigitalPath { get; init; } = "digital/";
    public List<CodedField> Coded { get; init; } = [];
    /// <summary>
    /// The catalogue used a book's ISBN as its record number where it had one: a record number that has an ISBN's form AND passes
    /// its check digit is written as an ISBN too (beside the record number, which stays), unless the record states that ISBN
    /// already. The check digit is what makes it safe: one number in eleven passes by chance. Each run counts those written,
    /// those that have the form and fail the check, and those whose record states another ISBN.
    /// </summary>
    public bool RecordNumberMayBeIsbn { get; init; }
    public List<LeaveOut> LeaveOut { get; init; } = [];
    public List<OutputRow> Rows { get; init; } = [];
    public Dictionary<string, Concept> Languages { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, MediumPair> Media { get; init; } = new(StringComparer.Ordinal);
    public Dictionary<string, OutputRole> Roles { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>
    /// What a person has said of ONE entity in a role, over the table and its rule: by the entity's address, then the role as the
    /// records write it, the activity ("Creation": it made the work; "Other": the work is about it). The third layer of three: the
    /// role's activity in <see cref="Roles"/> is the default, <see cref="OutputRole.AboutIfAlsoSubject"/> the rule, and this the word
    /// of someone who knows (an artist's own book that is also catalogued under their name). No workbench page sets it yet: the profile file does.
    /// </summary>
    public Dictionary<string, Dictionary<string, string>> RolesOfEntities { get; init; } = new(StringComparer.Ordinal);
    /// <summary>The places copies are kept, by the export's code ("LS1"): a copy's current location. A code not here is counted.</summary>
    public Dictionary<string, OutputPlace> Locations { get; init; } = new(StringComparer.Ordinal);
    /// <summary>The place all of those lie within (the institution's building), if said.</summary>
    public OutputPlace? LocationsWithin { get; init; }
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

    /// <summary>What a person said of this entity in this role, if anything.</summary>
    public string? SaidOf(string entityId, string role) =>
        RolesOfEntities.TryGetValue(entityId, out var roles) ? roles.FirstOrDefault(kv => string.Equals(kv.Key, role, StringComparison.OrdinalIgnoreCase)).Value : null;

    /// <summary>
    /// How one entity named in a role is written on one work, and which of the three layers said so ("entity", "rule", "table"):
    /// what a person said of the entity; else the rule of one the record's own subjects also name; else the role's own activity.
    /// </summary>
    public (string Activity, string By) ActivityOf(OutputRole role, string said, string entityId, bool alsoSubject)
    {
        if (SaidOf(entityId, said) is { } set) return (set, "entity");
        if (role is { Activity: "Creation", AboutIfAlsoSubject: true } && alsoSubject) return ("Other", "rule");
        return (role.Activity, "table");
    }

    private static readonly global::System.Collections.Concurrent.ConcurrentDictionary<string, Regex> Expressions = new();

    /// <summary>The row for one value of a field: the first whose expression the value matches, else the row with none.</summary>
    public OutputRow? RowFor(string field, string? code, string value)
    {
        OutputRow? rest = null;
        foreach (var r in Rows)
        {
            if (!string.Equals(r.Field, field, StringComparison.OrdinalIgnoreCase) || r.Code != code) continue;
            if (r.Matches is null) rest ??= r;
            else if (Expressions.GetOrAdd(r.Matches, m => new Regex(m, RegexOptions.Compiled | RegexOptions.CultureInvariant)).IsMatch(value)) return r;
        }
        return rest;
    }

    /// <summary>Whether a value is one a row's expression is for (a row with none: every value).</summary>
    public static bool Fits(OutputRow row, string value) => row.Matches is null || Expressions.GetOrAdd(row.Matches, m => new Regex(m, RegexOptions.Compiled | RegexOptions.CultureInvariant)).IsMatch(value);

    public OutputRow? Row(string field, string? code = null) => Rows.FirstOrDefault(r => string.Equals(r.Field, field, StringComparison.OrdinalIgnoreCase) && r.Code == code);
    public IEnumerable<OutputRow> Undecided => Rows.Where(r => r.As is null);
}

public static class OutputKinds
{
    public const string Id = "id", Title = "title", Name = "name", Identifier = "identifier", Statement = "statement", Language = "language", Medium = "medium",
        Maker = "maker", Publisher = "publisher", Place = "place", Subject = "subject", Year = "year", Location = "location", Accession = "accession", AccessionNote = "accession-note", Genre = "genre", Names = "names", Joined = "joined", Series = "series", Access = "access", Link = "link", Shown = "shown", MadeAt = "made-at", Nothing = "nothing",
        Material = "material", Technique = "technique", Manifest = "iiif-manifest", ImageService = "iiif-image", ImageFile = "image-file", WebPage = "web-page";

    /// <summary>What a field can become, each with what it means: the vocabulary of the profile's "as".</summary>
    public static readonly IReadOnlyDictionary<string, string> All = new Dictionary<string, string>
    {
        [Id] = "the record's own number: the address of its work and copies, and an identifier on the work",
        [Title] = "the title: the Primary Name of the work and of each copy",
        [Name] = "another name of the work (an alternative title, a series title): say which in kind",
        [Identifier] = "a number the work or the copy bears (ISBN, class mark): say which in kind",
        [Statement] = "a note kept in its words: say which kind of note in kind, and a display name in label if wanted",
        [Language] = "the language of the text: by a code looked up in the profile's languages; of a source read as a person confirmed, a value not in that table is looked up, by its name or its code, among the languages linked.art publishes terms for; one found in neither is counted as not placed (of a record that is an image or another object, counted as not placed)",
        [Medium] = "what kind of thing the work is and the copy is, looked up in the profile's media",
        [Maker] = "names of those who made the work: the entity each was matched to, with the role written beside the name; of a record that is an image or another object, those who carried out its production",
        [Publisher] = "who published it: the entities, on a Publishing activity",
        [Place] = "where it was published: the entities, on the Publishing activity",
        [Subject] = "what it is about: the entities; of a record that is an image, what its visual content is about, which need not be shown in it",
        [Shown] = "what a picture shows: the entities, which the image's visual content represents (of a record that is an image; of any other, counted as not placed)",
        [MadeAt] = "where it was made: the entities, on its production (of a record that is an image or another object; of a text, counted as not placed)",
        [Year] = "when it was published: a time span on the Publishing activity; of a record that is an image or another object, when it was made: the time span of its production",
        [Location] = "where it is kept: of a text, one copy for each value, at the place the profile's table of places gives for the value; of a source read as a person confirmed, a value not in that table names the place itself, and a place is written for it; of a record that is an image or another object, the object's current location (one: a second value is counted as not placed)",
        [Accession] = "a copy's accession number, in step with the locations",
        [AccessionNote] = "accession numbers written in a note, not beside each copy: shared out among the copies where that can be told (one copy; as many numbers as copies; one number), else counted as not placed",
        [Genre] = "what kind of thing the work is, as an entity the alignment decided: the work is classified as it",
        [Names] = "names the alignment reads from this field: written from what was decided of them, by the row of the field they were gathered under",
        [Link] = "a link to another record of the project: the value is that record's number (a library's record, a description of an archive), and the two documents are linked; a number no record of the project has is kept as a note",
        [Nothing] = "left out: say why in reason",
        [Series] = "the collection or series it belongs to: of a text, the series is a text of its own and the work a part of it; then names the field that holds the work's number in it (MARC: the first subfield of the code is the title, the others the number); of a record that is an image or another object, the collection is a set of its own and the object a member of it",
        [Material] = "what it is made of: the entities, each a material the object is made of (of a record that is an image or another object; of a text, counted as not placed)",
        [Technique] = "how it was made: the entities, each a technique of its production (of a record that is an image or another object; of a text, counted as not placed)",
        [Manifest] = "a IIIF manifest of it: the value is the manifest's address on the web; said of the object (of a text, of each copy)",
        [ImageService] = "a IIIF image service of it: the value is the service's address on the web; a picture of the object, to be had through the service (of a text, of each copy)",
        [ImageFile] = "an image file of it: the value is the file's address on the web; a picture of the object (of a text, of each copy)",
        [WebPage] = "a web page about it: the value is the page's address on the web; said of the object (of a text, of each copy)",
        [Access] = "an address where the text itself can be read online: an online copy of the work with this as its access point (a link to something else, a price list or a page about visiting, is a statement); MARC: the first subfield of the code is the address, the others a note on it",
        [Joined] = "written with another field's value as one, on that field's row (then names it): not by itself",
    };
}

/// <summary>One row's decision as a person makes it on a page: what the row becomes, and the little that goes with that.</summary>
/// <param name="Index">The row's place in the profile's rows, counted from 0.</param>
/// <param name="Field">The row's field, and <paramref name="Code"/> its code: given back so that a change made against an older reading of the profile is refused, not put on another row.</param>
/// <param name="As">One of <see cref="OutputProfiles.Offered"/>; null to make the row undecided again.</param>
/// <param name="Kind">For a statement, an identifier or another name: the address of the concept that says which kind, one of <see cref="OutputProfiles.ConceptsFor"/>.</param>
public sealed record RowDecision(int Index, string Field, string? Code, string? As, string? Kind = null, string? Label = null, string? On = null, bool? Administrative = null, string? Reason = null);

public static class OutputProfiles
{
    /// <summary>
    /// What a person may make a row on the profile's page, of <see cref="OutputKinds.All"/>: those that need nothing more than a
    /// kind, a display name, work or copy, and a reason. The rest need a table (languages, media, places copies are kept) or a
    /// second field (joined, a series and its number, an online copy and its note), or are the alignment's own reading of a field
    /// (names): those are shown on the page as they are and are changed in the profile's file. Where it is kept, the
    /// collection or series, and the language ARE offered: each is written without its table or second field where it has
    /// none (see <see cref="OutputKinds.All"/>), and a row of one that has a second field stays the file's.
    /// </summary>
    public static readonly IReadOnlyList<string> Offered =
        [OutputKinds.Title, OutputKinds.Name, OutputKinds.Identifier, OutputKinds.Statement, OutputKinds.Year, OutputKinds.Maker, OutputKinds.Publisher, OutputKinds.Place, OutputKinds.Subject, OutputKinds.Shown, OutputKinds.MadeAt, OutputKinds.Genre,
         OutputKinds.Material, OutputKinds.Technique, OutputKinds.Location, OutputKinds.Series, OutputKinds.Language, OutputKinds.Manifest, OutputKinds.ImageService, OutputKinds.ImageFile, OutputKinds.WebPage, OutputKinds.Link, OutputKinds.Nothing];

    /// <summary>Whether a row is one the page changes: undecided, or decided as one of <see cref="Offered"/>, and with none of what only the file says (an expression its values must match, a second field written with it).</summary>
    public static bool Changeable(OutputRow row) => (row.As is null || Offered.Contains(row.As)) && row.Matches is null && row.Then is null;

    /// <summary>
    /// The concepts a person chooses a kind from, for a statement, an identifier or another name: linked.art's published terms,
    /// as this library's vocabulary has them. Empty for what needs no kind.
    /// </summary>
    public static IReadOnlyList<Concept> ConceptsFor(string? @as)
    {
        static Concept C(LinkedArtNet.Type t) => new(t.Id!, t.Label);
        return @as switch
        {
            OutputKinds.Statement =>
            [
                C(Aat.Note), C(Aat.Description), C(Aat.Summary), C(Aat.EditionStatement), C(Aat.PhysicalStatement), C(Aat.DimensionsStatement), C(Aat.PaginationStatement),
                C(Aat.BibliographyStatement), C(Aat.LanguageStatement), C(Aat.ProvenanceStatement), C(Aat.AccessStatement), C(Aat.RightsStatement), C(Aat.CreditLine),
                C(Aat.ExhibitionStatement), C(Aat.InscriptionStatement), C(Aat.ConditionStatement), C(Aat.ContextStatement), C(Aat.ProductionStatement), C(Aat.MaterialsStatement),
            ],
            OutputKinds.Identifier => [C(Aat.Isbn), C(Aat.Issn), C(Aat.Doi), C(Aat.CallNumber), C(Aat.AccessionNumber), C(Aat.LocalNumber), C(Aat.SystemNumber), C(Aat.StockNumber)],
            OutputKinds.Name => [C(Aat.AlternateName), C(Aat.TranslatedTitle), C(Aat.SubTitle), C(Aat.FormerName)],
            _ => [],
        };
    }

    /// <summary>
    /// The profile with the rows a person decided changed; refuses, in words for that person, a decision that cannot stand: a
    /// row that is not where the decision says (the profile changed since it was read), a row the page does not change, a kind
    /// of thing not offered, a statement with no kind (it would be written nowhere), a row left out with no reason (the owner,
    /// 2026-12-05: what is left out is left out by a person's decision, seen and counted).
    /// </summary>
    public static OutputProfile Decide(OutputProfile profile, IReadOnlyList<RowDecision> decisions)
    {
        var rows = profile.Rows.ToList();
        foreach (var d in decisions)
        {
            if (d.Index < 0 || d.Index >= rows.Count || !string.Equals(rows[d.Index].Field, d.Field, StringComparison.Ordinal) || rows[d.Index].Code != d.Code)
                throw new LinkedArtNet.Alignment.Jobs.JobRefusalException($"The profile has changed since it was read: row {d.Index + 1} is not {d.Field}{(d.Code is null ? "" : $" ({d.Code})")}. Read it again.");
            var row = rows[d.Index];
            var named = row.Field + (row.Code is null ? "" : $" ({row.Code})");
            if (!Changeable(row)) throw new LinkedArtNet.Alignment.Jobs.JobRefusalException($"{named} is written by a rule this page does not change ({row.As}{(row.Matches is null ? "" : ", for the values an expression matches")}{(row.Then is null ? "" : ", with a second field")}): it is changed in the profile's file.");
            var @as = string.IsNullOrWhiteSpace(d.As) ? null : d.As.Trim();
            if (@as is not null && !Offered.Contains(@as)) throw new LinkedArtNet.Alignment.Jobs.JobRefusalException($"{named}: \"{@as}\" is not one of {string.Join(", ", Offered)}.");
            var on = string.IsNullOrWhiteSpace(d.On) ? row.On : d.On.Trim();
            if (on is not ("work" or "copy")) throw new LinkedArtNet.Alignment.Jobs.JobRefusalException($"{named}: it is said of the \"work\" or of the \"copy\".");
            var reason = string.IsNullOrWhiteSpace(d.Reason) ? null : d.Reason.Trim();
            if (@as == OutputKinds.Nothing && reason is null) throw new LinkedArtNet.Alignment.Jobs.JobRefusalException($"{named}: say why it is left out.");
            // what needs no kind chosen here keeps the kind its row has while it stays the same thing (a series' kind, given in the file)
            Concept? kind = @as is not null && @as == row.As && ConceptsFor(@as).Count == 0 ? row.Kind : null;
            if (ConceptsFor(@as) is { Count: > 0 } concepts)
            {
                var asked = string.IsNullOrWhiteSpace(d.Kind) ? null : d.Kind.Trim();
                // one of the concepts offered; or the one the row already has, which the file may have given from elsewhere
                kind = asked is null ? null : concepts.FirstOrDefault(c => c.Id == asked) ?? (row.Kind?.Id == asked ? row.Kind : null);
                if (asked is not null && kind is null) throw new LinkedArtNet.Alignment.Jobs.JobRefusalException($"{named}: that kind is not one of those offered for {@as}.");
                if (kind is null && @as == OutputKinds.Statement) throw new LinkedArtNet.Alignment.Jobs.JobRefusalException($"{named}: say which kind of note it is; a statement with no kind is written nowhere.");
            }
            // an identifier's label is what its number is called where it came from: it stays while the row is an identifier
            var label = @as == OutputKinds.Statement && !string.IsNullOrWhiteSpace(d.Label) ? d.Label.Trim() : @as == OutputKinds.Identifier && row.As == OutputKinds.Identifier ? row.Label : null;
            rows[d.Index] = row with { As = @as, Kind = kind, Label = label, On = @as is null ? row.On : on, Administrative = @as is not null && (d.Administrative ?? row.Administrative), Reason = @as is null ? null : reason };
        }
        return profile with { Rows = rows };
    }

    /// <summary>
    /// The first form of a profile: every field the export's description found, with its counts and a sample, UNDECIDED; and for
    /// each coded field, a row for each code met, counted by reading the export once.
    /// </summary>
    public static OutputProfile Draft(ExportProfile described, IReadOnlyList<CodedField> coded)
    {
        if (described.Format is ExportProfiler.Marc or ExportProfiler.MarcXml)
        {
            // MARC: a control field is one row; a data field a row for each of its subfields, counted
            var marcRows = new List<OutputRow>();
            foreach (var f in described.Fields.OrderBy(f => f.Path, StringComparer.Ordinal))
                if (f.Subfields.Count == 0) marcRows.Add(new OutputRow(f.Path, null, f.Records, f.Values, f.Samples.FirstOrDefault()));
                else foreach (var (code, n) in f.Subfields.OrderBy(kv => kv.Key, StringComparer.Ordinal)) marcRows.Add(new OutputRow(f.Path, code, f.Records, n, f.Samples.FirstOrDefault()));
            return new OutputProfile { Export = described.File, Records = described.Records, Rows = marcRows };
        }
        // (a coded field has no row of its own: its codes are its rows)
        var rows = described.Fields.Where(f => !coded.Any(c => string.Equals(c.Field, f.Path, StringComparison.OrdinalIgnoreCase)))
            .Select(f => new OutputRow(f.Path, null, f.Records, f.Values, f.Samples.FirstOrDefault())).ToList();
        if (coded.Count > 0)
        {
            var counts = new Dictionary<(string Field, string Code), (int Values, string Sample)>();
            var patterns = coded.ToDictionary(c => c.Field, c => (c.Separator, Regex: new Regex(c.Pattern, RegexOptions.Compiled | RegexOptions.Singleline)), StringComparer.OrdinalIgnoreCase);
            foreach (var record in ExportProfiler.RecordFields(described.File))
                foreach (var (path, text) in record)
                    if (patterns.TryGetValue(path, out var how))
                        foreach (var (code, value) in Parts(text, how.Separator, how.Regex))
                            counts[(path, code)] = counts.TryGetValue((path, code), out var seen) ? (seen.Values + 1, seen.Sample) : (1, value.Length > 80 ? value[..80] : value);
            foreach (var ((field, code), (values, sample)) in counts.OrderBy(kv => kv.Key.Field, StringComparer.Ordinal).ThenByDescending(kv => kv.Value.Values))
                rows.Add(new OutputRow(field, code, 0, values, sample));
        }
        return new OutputProfile { Export = described.File, Records = described.Records, Coded = [.. coded], Rows = rows };
    }

    /// <summary>
    /// A drafted MARC profile with what MARC itself settles filled in: the fields the alignment reads as names (the standard
    /// readings and the project's own), the commonest fields of a description, and a row for each kind of name. What a library
    /// does of its own (local 9XX fields, a note of the date of a sale) stays undecided.
    /// </summary>
    /// <remarks>
    /// Which field is what is from my own knowledge of MARC 21 (Claude, 2026-12-05), not copied from a document; to be held
    /// against the Library of Congress's "MARC 21 Format for Bibliographic Data" (https://www.loc.gov/marc/bibliographic/).
    /// The concepts are this library's vocabulary of linked.art's published terms.
    /// </remarks>
    public static OutputProfile MarcDefaults(OutputProfile draft, IEnumerable<FieldReading> readings)
    {
        var rows = draft.Rows.ToList();
        static Concept C(LinkedArtNet.Type t) => new(t.Id!, t.Label);
        void Take(string tag, string codes, string kind, Concept? concept = null, string? reason = null, bool each = false, string on = "work")
        {
            var mine = rows.Where(r => r.Field == tag && r.As is null && r.Code is { Length: 1 } c && codes.Contains(c)).ToList();
            if (mine.Count == 0) return;
            var at = rows.IndexOf(mine[0]);
            foreach (var r in mine) rows.Remove(r);
            if (each || mine.Count == 1) rows.InsertRange(at, mine.Select(r => r with { As = kind, Kind = concept, Reason = reason, Sample = null, On = on }));
            else rows.Insert(at, mine[0] with { Code = string.Concat(codes.Where(c => mine.Any(r => r.Code == c.ToString()))), Values = mine.Max(r => r.Values), As = kind, Kind = concept, Reason = reason, Sample = null, On = on });
        }
        var contexts = new List<string>();
        foreach (var reading in readings)
        {
            Take(reading.From, (reading.Subfields ?? "") + reading.PartSubfields + reading.RoleSubfields + reading.IdentifierSubfields + "2", OutputKinds.Names, reason: $"read by the alignment as {reading.Context}", each: true);
            if (!contexts.Contains(reading.Context, StringComparer.OrdinalIgnoreCase)) contexts.Add(reading.Context);
        }
        Take("001", "", OutputKinds.Id);
        if (rows.FirstOrDefault(r => r.Field == "001" && r.Code is null && r.As is null) is { } number) rows[rows.IndexOf(number)] = number with { As = OutputKinds.Id, Sample = null };
        Take("020", "a", OutputKinds.Identifier, C(Aat.Isbn));
        Take("245", "abnp", OutputKinds.Title);
        Take("246", "abnp", OutputKinds.Name, C(Aat.AlternateName));
        Take("250", "ab", OutputKinds.Statement, C(Aat.EditionStatement));
        Take("260", "c", OutputKinds.Year); Take("264", "c", OutputKinds.Year);
        Take("300", "abce", OutputKinds.Statement, C(Aat.PhysicalStatement), on: "copy");   // pages and size are the copy's (linked.art/model/document)
        Take("041", "a", OutputKinds.Language);
        Take("500", "a", OutputKinds.Statement, C(Aat.Note));
        Take("504", "a", OutputKinds.Statement, C(Aat.BibliographyStatement));
        Take("520", "a", OutputKinds.Statement, C(Aat.Description));
        Take("546", "a", OutputKinds.Statement, C(Aat.LanguageStatement));
        Take("561", "a", OutputKinds.Statement, C(Aat.ProvenanceStatement));
        string? For(string context) => context.ToLowerInvariant() switch
        {
            "person" or "body" or "meeting" or "family" => OutputKinds.Maker, "subject" => OutputKinds.Subject, "genre" => OutputKinds.Genre,
            "place" => OutputKinds.Place, "publisher" => OutputKinds.Publisher, _ => null,
        };
        foreach (var context in contexts.Where(c => rows.All(r => !string.Equals(r.Field, c, StringComparison.OrdinalIgnoreCase))))
            rows.Add(new OutputRow(context, As: For(context), Reason: "names gathered by the alignment" + (For(context) is null ? ": the project's own kind of name, for a person to say what they are to the record" : "")));
        return draft with
        {
            Rows = rows,
            Credit = "which MARC field is what: from Claude's own knowledge of MARC 21 (2026-12-05), not copied from a document, to be held against the Library of Congress's MARC 21 Format for Bibliographic Data; concepts from linked.art's published terms",
        };
    }

    /// <summary>The reason a row has that a confirmed reading made a link: by it the reading knows the row as its own.</summary>
    public const string LinkReason = "said to be the number of another record when the file's reading was confirmed";

    /// <summary>
    /// What a confirmed reading makes of a field it says is neither the number, the title, the date, names nor a note: the
    /// thing the field becomes, and the reason its row has, by which the reading knows the row as its own.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, (string As, string Reason)> ByReading = new Dictionary<string, (string, string)>
    {
        [SourceReadings.Reference] = (OutputKinds.Link, LinkReason),
        [SourceReadings.OtherNumber] = (OutputKinds.Identifier, "said to be another number of the record when the file's reading was confirmed"),
        [SourceReadings.Location] = (OutputKinds.Location, "said to be where it is kept when the file's reading was confirmed"),
        [SourceReadings.Collection] = (OutputKinds.Series, "said to be the collection or series it belongs to when the file's reading was confirmed"),
        [SourceReadings.Language] = (OutputKinds.Language, "said to be the language of the text when the file's reading was confirmed"),
        [SourceReadings.Manifest] = (OutputKinds.Manifest, "said to be the address of a IIIF manifest of it when the file's reading was confirmed"),
        [SourceReadings.ImageService] = (OutputKinds.ImageService, "said to be the address of a IIIF image service of it when the file's reading was confirmed"),
        [SourceReadings.ImageFile] = (OutputKinds.ImageFile, "said to be the address of an image file of it when the file's reading was confirmed"),
        [SourceReadings.WebPage] = (OutputKinds.WebPage, "said to be the address of a web page about it when the file's reading was confirmed"),
    };

    /// <summary>
    /// A profile with what A CONFIRMED READING of its source settles (<see cref="SourceReadings"/>): the field the person said
    /// is the record's number is the id, the title the title, the date the year, a note a statement of the kind "note"; a
    /// field of names is written from what the alignment decided of them, and each of the source's contexts has a row that
    /// says what its names are to a record, as the person said of the fields they are read from (those who made it; what it
    /// shows; what it is about; where it was made; a kind of thing what it is classified as; of a reading that does not say,
    /// a person or a body one of its makers and a place or a subject what it is about). Those last are a first answer and are a person's to change on the table, as
    /// is everything else: a field that is not read stays undecided. A field said to hold the number of another record of
    /// the project is a link to that record. Said again after the reading changes, it resets only
    /// what a reading set (a field no longer the number is undecided again) and leaves what a person decided.
    /// </summary>
    public static OutputProfile ForReading(OutputProfile profile, SourceRulesJson rules, IReadOnlyDictionary<string, Reconciliation.ContextRuleJson> contexts)
    {
        static Concept C(LinkedArtNet.Type t) => new(t.Id!, t.Label);
        const string noteReason = "said to be a note when the file's reading was confirmed";
        var said = (rules.Fields ?? []).Where(f => ByReading.ContainsKey(f.Is)).GroupBy(f => f.Field, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => ByReading[g.First().Is], StringComparer.OrdinalIgnoreCase);
        var rows = profile.Rows.ToList();
        var named = rules.Readings.GroupBy(r => r.From, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First().Context, StringComparer.OrdinalIgnoreCase);
        var notes = (rules.Fields ?? []).Where(f => f.Is == SourceReadings.Note).Select(f => f.Field).ToHashSet(StringComparer.OrdinalIgnoreCase);
        bool Is(string? field, OutputRow row) => field is not null && string.Equals(field, row.Field, StringComparison.OrdinalIgnoreCase);
        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            // a row for a kind of name (it is of no field of the file: no record has a value of it) is not the reading's to set;
            // a column that only shares a name with one ("Subject", in a project that has MARC's "subject") is
            if (row.Code is not null || row.Matches is not null || row.Then is not null || row.Records == 0 && contexts.ContainsKey(row.Field) && !named.ContainsKey(row.Field)) continue;
            // what an earlier reading set and nothing else: a row a person decided as something else is theirs
            var byReading = row.As is null or OutputKinds.Id or OutputKinds.Title or OutputKinds.Year or OutputKinds.Names || (row.As == OutputKinds.Statement && row.Reason == noteReason) || ByReading.Values.Any(b => b.As == row.As && b.Reason == row.Reason);
            if (!byReading) continue;
            rows[i] = Is(rules.Record.Id, row) ? row with { As = OutputKinds.Id, Kind = null, Reason = null, Sample = null }
                : Is(rules.Record.Title, row) ? row with { As = OutputKinds.Title, Kind = null, Reason = null, Sample = null }
                : Is(rules.Record.Year, row) ? row with { As = OutputKinds.Year, Kind = null, Reason = null, Sample = null }
                : named.TryGetValue(row.Field, out var context) ? row with { As = OutputKinds.Names, Kind = null, Reason = $"read by the alignment as {(contexts.TryGetValue(context, out var c) && c.Label is { Length: > 0 } label ? label : context)}", Sample = null }
                : notes.Contains(row.Field) ? row with { As = OutputKinds.Statement, Kind = C(Aat.Note), Reason = noteReason, Sample = null }
                // another number is an identifier called what its column is called; which kind of number it is, is a person's to say on the table, and stays
                : said.TryGetValue(row.Field, out var becomes) ? row with { As = becomes.As, Kind = becomes.As == OutputKinds.Identifier && row.As == OutputKinds.Identifier ? row.Kind : null, Label = becomes.As == OutputKinds.Identifier ? row.Field : null, Reason = becomes.Reason, Sample = null }
                : row.As is null ? row : row with { As = null, Kind = null, Label = null, Reason = null };
        }
        foreach (var context in rules.Readings.Select(r => r.Context).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (rows.Any(r => string.Equals(r.Field, context, StringComparison.OrdinalIgnoreCase))) continue;
            var first = contexts.TryGetValue(context, out var rule) && rule.Classes.Count > 0 ? rule.Classes[0] : (EntityClass?)null;
            // what the person said the names of its fields are to a record; of rules that do not say, by the kind of name
            var from = rules.Readings.First(r => string.Equals(r.Context, context, StringComparison.OrdinalIgnoreCase)).From;
            var role = (rules.Fields ?? []).FirstOrDefault(f => string.Equals(f.Field, from, StringComparison.OrdinalIgnoreCase)) is { } choice ? SourceReadings.RoleOf(choice) : null;
            var term = (rules.Fields ?? []).FirstOrDefault(f => string.Equals(f.Field, from, StringComparison.OrdinalIgnoreCase))?.Is;
            var (kind, says) = (role, first, rule?.Classes.Count ?? 0) switch
            {
                _ when term == SourceReadings.Material => (OutputKinds.Material, "written as what the thing the record describes is made of"),
                _ when term == SourceReadings.Technique => (OutputKinds.Technique, "written as how the thing the record describes was made"),
                (SourceReadings.Shown, _, _) => (OutputKinds.Shown, "written as what the record shows"),
                (SourceReadings.MadeAt, _, _) => (OutputKinds.MadeAt, "written as where what the record describes was made"),
                (SourceReadings.About, _, _) => (OutputKinds.Subject, "written as what the record is about"),
                (_, EntityClass.Person or EntityClass.Group, 1) => (OutputKinds.Maker, "written as one of those who made what the record describes"),
                (_, EntityClass.Type, 1) => (OutputKinds.Genre, "written as what kind of thing the record describes"),
                _ => (OutputKinds.Subject, "written as what the record is about"),
            };
            rows.Add(new OutputRow(context, As: kind, Reason: $"names gathered by the alignment: {says}, until a person says otherwise here"));
        }
        return profile with { Rows = rows };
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
        if (p.RecordNumberMayBeIsbn) w.WriteLine("a record number that has an ISBN's form and passes its check digit is written as an ISBN too");
        w.WriteLine($"records left out whole: {(p.LeaveOut.Count == 0 ? "none" : "")}");
        foreach (var l in p.LeaveOut) w.WriteLine($"  {l.Text()}");
        string Line(OutputRow r) => $"  {r.Field + (r.Code is null ? "" : $" ({(r.Code.Length == 0 ? "no code" : r.Code)})") + (r.Matches is null ? "" : $" ~ {r.Matches}"),-22} {(r.Code is null ? r.Records : r.Values),8:N0}  " +
            (r.As is null ? "UNDECIDED" : r.As == OutputKinds.Nothing ? $"left out: {r.Reason}" : $"{r.As}{(r.Kind is null ? "" : $" [{r.Kind.Label ?? r.Kind.Id}]")} on the {r.On}{(r.Administrative ? " (administrative)" : "")}{(r.Label is null ? "" : $" as \"{r.Label}\"")}{(r.Reason is null ? "" : $"  ({r.Reason})")}") +
            (r.As is null && r.Sample is not null ? $"   e.g. {r.Sample}" : "");
        foreach (var group in new[] { ("WRITTEN", p.Rows.Where(r => r.As is not null && r.As != OutputKinds.Nothing)), ("LEFT OUT", p.Rows.Where(r => r.As == OutputKinds.Nothing)), ("UNDECIDED", p.Undecided) })
        {
            w.WriteLine($"{group.Item1}: {group.Item2.Count()}");
            foreach (var r in group.Item2) w.WriteLine(Line(r));
        }
        w.WriteLine($"tables: languages {p.Languages.Count}, media {p.Media.Count}, roles {p.Roles.Count}, places copies are kept {p.Locations.Count}{(p.Credit.Length > 0 ? $"; {p.Credit}" : "")}");
        return w.ToString();
    }
}
