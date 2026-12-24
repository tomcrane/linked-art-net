using System.Text.RegularExpressions;
using LinkedArtNet.Alignment.Reconciliation;

namespace LinkedArtNet.Alignment.Import;

/// <summary>
/// What a person said ONE field of a file is, when confirming how the file is read.
/// </summary>
/// <param name="Field">The field as the file's description names it: a column's name, or an XML path below the record.</param>
/// <param name="Is">One of <see cref="SourceReadings.Kinds"/>: "number", "title", "date", "person", "body", "place", "subject", "genre", "note", "reference" (the number of another record of the project); and, of what Linked Art has a place for beside those: "other-number" (another number of the record), "material" and "technique" (what an image or another object is made of, and how it was made: names, gathered and matched), "location" (where it is kept), "collection" (the collection or series it belongs to), "language" (of a text), and a web address of the record's digital form: "iiif-manifest", "iiif-image" (a IIIF image service), "image-file", "web-page". A field that is not read has no choice.</param>
/// <param name="Names">For a person or a body: how names are written, "plain" (as spoken: "Ada Fenn") or "surname-first" ("Fenn, Ada"). Plain where not said.</param>
/// <param name="Separator">For a field of names, of other records' numbers, of web addresses, of collections or of languages: the mark that divides several in one value (";", "|", ",", " and ", or "\n" for a line break); none where a value is one.</param>
/// <param name="Role">For a field of people, bodies, places or subjects: what they are to the record, one of <see cref="SourceReadings.Roles"/>: "maker" (made it), "shown" (shown in it: of a record that is an image), "about" (what it is about), "made-at" (a place: where it was made). Which may be said depends on the kind and on what a record of the file is (<see cref="SourceReadings.RolesFor"/>). Not said in a reading saved before this was asked: people and bodies are then its makers, places and subjects what it is about.</param>
public sealed record FieldChoice(string Field, string Is, string? Names = null, string? Separator = null, string? Role = null);

/// <summary>
/// THE RULES ONE SOURCE SYSTEM'S FILE IS READ BY (a file that is neither MARC nor EAD), as a project's rules keep them
/// (<see cref="ProjectManifest.SourceRules"/>). <paramref name="Record"/> and <paramref name="Readings"/> are what the
/// collect reads by, in the same words as the project's one older slot; <paramref name="Fields"/> is what the person
/// confirmed, field by field, kept so that the reading can be shown again and changed. Rules written by hand may have no
/// <paramref name="Fields"/>: they are read all the same. <paramref name="RecordIs"/> is what a record of the file IS, as
/// the person said: "text" (a book, a document), "image" (a photograph, a print, a drawing) or "object" (another thing);
/// not said (a reading saved before it was asked, rules written by hand), a record is a text.
/// </summary>
public sealed record SourceRulesJson(RecordReading Record, List<FieldReading> Readings, List<FieldChoice>? Fields = null, string? RecordIs = null);

/// <summary>One field of a file as it is described to the person who says what it is.</summary>
/// <param name="Records">Records with a value of the field.</param>
/// <param name="Distinct">Different values; at least so many when <paramref name="DistinctCapped"/>.</param>
/// <param name="Marks">Marks that may divide a list in one value, each with the number of values that contain it.</param>
public sealed record DescribedField(string Name, int Records, int Distinct, bool DistinctCapped, IReadOnlyList<string> Samples, IReadOnlyDictionary<string, int> Marks);

/// <summary>A file that is neither MARC nor EAD, described for the person who confirms its reading.</summary>
/// <param name="Format">"delimited" (text with a header row, its fields divided by commas or tabs) or "xml".</param>
/// <param name="RecordElement">XML: the element taken to be one record.</param>
/// <param name="Preset">"dublin-core" where the fields' names were recognised as Dublin Core; "guess" where something was guessed from the names alone; "none".</param>
/// <param name="Suggested">The choices offered to start from: the preset's, or the guess's. A person confirms or changes each.</param>
public sealed record DescribedFile(string Format, int Records, IReadOnlyList<DescribedField> Fields, string? RecordElement, IReadOnlyList<string> Notes, string Preset, IReadOnlyList<FieldChoice> Suggested);

/// <summary>The names of one kind a record would yield, with what they are to it (<see cref="FieldChoice.Role"/>).</summary>
public sealed record TrialNames(string Kind, IReadOnlyList<string> Values, string? Role = null);
/// <summary>One record as a reading would read it.</summary>
/// <param name="Date">The date as the file writes it; <paramref name="Year"/> the four-figure year read from it, if one was.</param>
public sealed record TrialRecord(string Number, string? Title, string? Date, string? Year, IReadOnlyList<TrialNames> Names);
/// <summary>The names of one kind, and of one thing to the record (<see cref="FieldChoice.Role"/>), a reading would gather: how many different names, and how many times a record names one.</summary>
public sealed record TrialKind(string Kind, int Distinct, int Occurrences, string? Role = null);
/// <summary>The longest values of one field of names, each as it would be read after the field's mark has divided it: a wrong mark shows here.</summary>
public sealed record TrialLongest(string Field, string Kind, IReadOnlyList<string> Values);
/// <summary>
/// One field said to hold the numbers of other records of the project, as a reading would read it. Nothing here says the
/// numbers ARE records': the file is described before, or apart from, the sources it points at. Where the project's
/// records were looked in (<see cref="SourceReadings.Looked"/>), <paramref name="Found"/> and <paramref name="NotFound"/> say.
/// </summary>
/// <param name="Records">Records read that have a number in the field.</param>
/// <param name="Distinct">Different numbers, a capital and a small letter being one.</param>
/// <param name="Examples">The first few of them.</param>
/// <param name="Found">Null where the project's records were not looked in; else how many of the different numbers are the number of a record the project has.</param>
/// <param name="NotFound">Where they were looked in: the first ten that are no record's number.</param>
public sealed record TrialReference(string Field, int Records, int Distinct, IReadOnlyList<string> Examples, int? Found = null, IReadOnlyList<string>? NotFound = null)
{
    /// <summary>Every different number, as first written: for whoever looks them up. Not part of what is shown.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public IReadOnlyList<string> Numbers { get; init; } = [];
}

/// <summary>
/// WHAT A READING WOULD GIVE, with nothing saved: the dry run a person looks at before the file is read.
/// </summary>
/// <param name="Rows">Records in the file.</param>
/// <param name="Records">Records that would be read: those with a number that no earlier record has.</param>
/// <param name="NoNumber">Records with nothing in the number's field: not read. <paramref name="NoNumberExamples"/> says where the first of them are ("row 14", the header being row 1; "record 14" of XML).</param>
/// <param name="Repeated">Records whose number an earlier record has: the first stands, these are passed over. <paramref name="RepeatedExamples"/> the first such numbers.</param>
/// <param name="NoYear">Where a field is the date: records read whose date holds no four-figure year, with the first such dates.</param>
/// <param name="First">The first twenty records as read.</param>
/// <param name="References">Each field said to hold the numbers of other records of the project.</param>
/// <summary>
/// One field said to hold a web address of the record's digital form, as a reading would read it. NO ADDRESS IS ASKED
/// FOR: the values are only looked at.
/// </summary>
/// <param name="Kind">Which the person said it is: "iiif-manifest", "iiif-image", "image-file" or "web-page".</param>
/// <param name="Records">Records read that have a value in the field.</param>
/// <param name="Values">Values, each counted after the field's mark has divided it.</param>
/// <param name="NotAddresses">Values that are not an address on the web as they stand (absolute, http or https): each is kept as a note when the output is written. <paramref name="NotAddressExamples"/> the first ten.</param>
public sealed record TrialAddress(string Field, string Kind, int Records, int Values, int NotAddresses, IReadOnlyList<string> NotAddressExamples);

public sealed record ReadingTrial(int Rows, int Records, int NoNumber, IReadOnlyList<string> NoNumberExamples, int Repeated, IReadOnlyList<string> RepeatedExamples,
    int NoYear, IReadOnlyList<string> NoYearExamples, IReadOnlyList<TrialKind> Names, IReadOnlyList<TrialRecord> First, IReadOnlyList<TrialLongest> Longest)
{
    public IReadOnlyList<TrialReference> References { get; init; } = [];
    /// <summary>Each field said to hold a web address of the record's digital form.</summary>
    public IReadOnlyList<TrialAddress> Addresses { get; init; } = [];
}

/// <summary>
/// HOW IS THIS FILE READ? (the owner, 2026-12-24). A file that is neither MARC nor EAD (delimited text with a header row, or
/// XML of any make) says nothing of what its fields are; a PERSON says, field by field, on a page: which one is the record's
/// number, which its title and date, which hold people, bodies, places, subjects, kinds of thing, which a note, and which
/// the number of ANOTHER record of the project (a photograph's row that gives the reference of the archive's file its
/// print is in): that one gathers no names, and is written in the output as a link between the two records. Nothing is
/// collected until that reading is confirmed; before it is, the reading is tried and its result shown (<see cref="Try"/>).
/// Confirmed, it becomes the source system's own rules (<see cref="AddTo"/>): how its records are named and read, and
/// contexts of its own for its names. No model is asked anything here, and no value is guessed to be a name.
///
/// DUBLIN CORE is a preset: fields named as its elements are (identifier, title, date or created, creator, contributor,
/// publisher, subject, coverage or spatial, type, description; with "dc:" or "dcterms:" before the name or without, in any
/// case; the elements of an oai_dc record) arrive chosen, for the person to confirm or change. Otherwise a little is guessed
/// from the names alone ("Title" is the title, "Date" the date, a column named like a number whose every value is short and
/// its own is the number), and said to be a guess.
/// </summary>
/// <remarks>
/// Which Dublin Core element is offered as what is my own reading (Claude, 2026-12-24) of the fifteen elements of the Dublin
/// Core Metadata Element Set (https://www.dublincore.org/specifications/dublin-core/dces/) and of two DCMI Metadata Terms
/// (created, spatial; https://www.dublincore.org/specifications/dublin-core/dcmi-terms/), not copied from a crosswalk. Dublin
/// Core does not say whether a creator is a person or a body: creator and contributor are offered as people and publisher as
/// a body, which is the commoner case and is the person's to change.
/// </remarks>
public static class SourceReadings
{
    public const string Number = "number", Title = "title", Date = "date", Person = "person", Body = "body", Place = "place", Subject = "subject", Genre = "genre", Note = "note", Reference = "reference";
    public const string OtherNumber = "other-number", Material = "material", Technique = "technique", Location = "location", Collection = "collection", Language = "language";
    public const string Manifest = "iiif-manifest", ImageService = "iiif-image", ImageFile = "image-file", WebPage = "web-page";
    public const string Plain = "plain", SurnameFirst = "surname-first";
    public const string Text = "text", Image = "image", Object = "object";
    public const string Maker = "maker", Shown = "shown", About = "about", MadeAt = "made-at";

    /// <summary>What a record of a file can be said to be, each in the words a person chooses it by.</summary>
    public static readonly IReadOnlyList<(string Is, string Says)> RecordKinds =
        [(Text, "a text (a book, a document, a letter)"), (Image, "an image (a photograph, a print, a drawing)"), (Object, "another object")];

    /// <summary>What a name can be to a record, each in the words a person chooses it by.</summary>
    public static readonly IReadOnlyList<(string Role, string Says)> Roles =
        [(Maker, "made it"), (Shown, "is shown in it"), (About, "is what it is about"), (MadeAt, "is where it was made")];

    public static string RoleSays(string role) => Roles.FirstOrDefault(r => r.Role == role).Says ?? role;

    /// <summary>
    /// What names of a kind may be to a record, by what a record is. Of a TEXT: a person or a body made it or is what it is
    /// about; a place or a subject is what it is about. Of an IMAGE, what it shows and what it is about are two things: a
    /// person or a body made it, is shown in it, or is what it is about; a place is shown in it, is what it is about, or is
    /// where it was made; a subject is shown in it or is what it is about. Of another OBJECT only what the model has a place
    /// for without a work the object shows or carries: a person or a body made it, a place is where it was made, and a
    /// subject has no place (so none is offered). A kind of thing classifies the record, and is asked nothing.
    /// </summary>
    public static IReadOnlyList<string> RolesFor(string kind, string? recordIs) => (recordIs ?? Text, kind) switch
    {
        (Text, Person or Body) => [Maker, About],
        (Text, Place or Subject) => [About],
        (Image, Person or Body) => [Maker, Shown, About],
        (Image, Place) => [Shown, About, MadeAt],
        (Image, Subject) => [Shown, About],
        (Object, Person or Body) => [Maker],
        (Object, Place) => [MadeAt],
        _ => [],
    };

    /// <summary>What a field's names are to a record: as said; where not said (a reading saved before it was asked), people and bodies made it, places and subjects are what it is about. Null for a kind that is asked nothing.</summary>
    public static string? RoleOf(FieldChoice choice) => choice.Is switch
    {
        Person or Body => choice.Role ?? Maker,
        Place or Subject => choice.Role ?? About,
        _ => null,
    };
    public const string Delimited = "delimited", Xml = "xml";
    public const string DublinCore = "dublin-core", Guess = "guess", None = "none";

    /// <summary>What a field can be said to be, each in the words a person chooses it by. A field with no choice is not read.</summary>
    public static readonly IReadOnlyList<(string Is, string Says)> Kinds =
    [
        (Number, "the record's number"), (Title, "its title"), (Date, "its date"), (Person, "a person"), (Body, "a body"), (Place, "a place"),
        (Subject, "a subject"), (Genre, "a kind of thing (genre)"), (Note, "a note"), (Reference, "the number of another record in this project"),
        (OtherNumber, "another number of the record (an accession number, an old number)"),
        (Material, "what it is made of (materials)"), (Technique, "how it was made (technique)"),
        (Location, "where it is kept (a place, a room, a box)"), (Collection, "the collection or series it belongs to"), (Language, "the language of a text"),
        (Manifest, "a web address: a IIIF manifest of it"), (ImageService, "a web address: a IIIF image service of it"), (ImageFile, "a web address: an image file of it"), (WebPage, "a web address: a web page about it"),
    ];

    /// <summary>
    /// The heading a kind is listed under where the kinds are set out for a person to choose from: what the record is known
    /// by, the names that are gathered and matched, what is kept as it is written, and where the record is on the web.
    /// </summary>
    public static string GroupOf(string kind) => kind switch
    {
        Number or Title or Date or OtherNumber => "The record itself",
        Person or Body or Place or Subject or Genre or Material or Technique => "Names, gathered and matched",
        Manifest or ImageService or ImageFile or WebPage => "On the web",
        _ => "Kept as written",
    };

    /// <summary>
    /// The kinds of record a kind of field may be said of; null where it may be said of any. The LANGUAGE is a text's.
    /// What a thing is MADE OF and HOW it was made are an image's or another object's: a text is a work, and the model says
    /// those of a thing.
    /// </summary>
    public static IReadOnlyList<string>? RecordsFor(string kind) => kind switch
    {
        Language => [Text],
        Material or Technique => [Image, Object],
        _ => null,
    };

    /// <summary>Whether a field of the kind holds a web address of the record's digital form.</summary>
    public static bool IsAddress(string kind) => kind is Manifest or ImageService or ImageFile or WebPage;

    /// <summary>Whether a value is an address on the web as it stands: absolute, and http or https. Nothing is asked of the address.</summary>
    public static bool IsWebAddress(string value) => !value.Any(char.IsWhiteSpace) && Uri.TryCreate(value, UriKind.Absolute, out var address) && address.Scheme is "http" or "https";

    /// <summary>Whether fields of the kind hold names that are gathered and matched.</summary>
    public static bool IsName(string kind) => kind is Person or Body or Place or Subject or Genre or Material or Technique;
    /// <summary>Whether names of the kind are written one of two ways, which the person says.</summary>
    public static bool HasManner(string kind) => kind is Person or Body;
    /// <summary>Whether a value of a field of the kind may hold several, divided by a mark the person says: names, the numbers of other records, web addresses, collections and languages. ("Oil on canvas" is one value unless the person says a mark: nothing is divided unasked.)</summary>
    public static bool MayHoldSeveral(string kind) => IsName(kind) || kind is Reference or Collection or Language || IsAddress(kind);
    public static string Says(string kind) => Kinds.FirstOrDefault(k => k.Is == kind).Says ?? kind;

    /// <summary>
    /// A mark as it is kept: nothing typed is no mark; a line break is "\n"; a word ("and") is kept with a space each side, so
    /// that it divides names and not a name that holds it ("Sandy"); anything else with the space round it taken off.
    /// </summary>
    public static string? Mark(string? typed)
    {
        if (string.IsNullOrEmpty(typed)) return null;
        if (typed is "\n" or "\r\n" or "\r") return "\n";
        var mark = typed.Trim();
        if (mark.Length == 0) return null;
        return mark.Any(char.IsLetterOrDigit) ? $" {mark} " : mark;
    }

    /// <summary>What a record is said to be, as it is kept: trimmed, in small letters; null where nothing is said.</summary>
    public static string? TidyRecord(string? recordIs) => string.IsNullOrWhiteSpace(recordIs) ? null : recordIs.Trim().ToLowerInvariant();

    /// <summary>
    /// The choices as they are kept: fields that are not read dropped, names trimmed, what a kind has no use for left out.
    /// Told what a record is, what a field's names are to it is filled in where only one thing may be said (it is then not
    /// asked), and left out of a kind that is asked nothing.
    /// </summary>
    public static List<FieldChoice> Tidy(IEnumerable<FieldChoice>? choices, string? recordIs = null) =>
    [
        .. (choices ?? []).Where(c => c is not null && !string.IsNullOrWhiteSpace(c.Field) && !string.IsNullOrWhiteSpace(c.Is) && c.Is.Trim() != None)
            .Select(c =>
            {
                var kind = c.Is.Trim().ToLowerInvariant();
                var role = string.IsNullOrWhiteSpace(c.Role) ? null : c.Role.Trim().ToLowerInvariant();
                var may = TidyRecord(recordIs) is { } record ? RolesFor(kind, record) : null;
                role = kind is not (Person or Body or Place or Subject) ? null : may is { Count: 1 } ? may[0] : role;
                return new FieldChoice(c.Field.Trim(), kind, HasManner(kind) ? (string.IsNullOrWhiteSpace(c.Names) ? Plain : c.Names.Trim().ToLowerInvariant()) : null, MayHoldSeveral(kind) ? Mark(c.Separator) : null, role);
            }),
    ];

    /// <summary>
    /// What is wrong with a reading, in words for the person who made it; null when it can stand. Exactly one field is the
    /// record's number; at most one its title and one its date; each field is one the file has, said once. What a record of
    /// the file is has been said, and of each field of people, bodies, places or subjects, what they are to the record,
    /// wherever more than one thing may be said: NOTHING IS ASSUMED of either.
    /// </summary>
    /// <param name="recordIs">What a record of the file is, as said (<see cref="RecordKinds"/>); null where it was not.</param>
    public static string? Wrong(IReadOnlyList<FieldChoice> choices, IEnumerable<string> fields, string? recordIs)
    {
        if (Wrong(choices, fields) is { } wrong) return wrong;
        if (recordIs is null) return "Say what a record of the file is: a text, an image, or another object. It decides how each record is written, and nothing is assumed.";
        if (RecordKinds.All(k => k.Is != recordIs)) return $"A record of the file is one of {string.Join(", ", RecordKinds.Select(k => $"\"{k.Is}\""))}: \"{recordIs}\" is none of them.";
        foreach (var c in choices.Where(c => RecordsFor(c.Is) is { } only && !only.Contains(recordIs)))
            return c.Is == Language
                ? $"\"{c.Field}\": a language is said of a text, and a record of this file is {RecordKinds.First(k => k.Is == recordIs).Says}. Make \"{c.Field}\" a note, or leave it unread."
                : $"\"{c.Field}\": what a thing is made of, and how it was made, are said of an image or another object, and a record of this file is {RecordKinds.First(k => k.Is == recordIs).Says}. Make \"{c.Field}\" a note, or leave it unread.";
        foreach (var c in choices.Where(c => c.Is is Person or Body or Place or Subject))
        {
            var may = RolesFor(c.Is, recordIs);
            var noun = c.Is switch { Person => "the people", Body => "the bodies", Place => "the places", _ => "the subjects" };
            if (may.Count == 0)
                return $"\"{c.Field}\": a record that is an object with no image and no text has nowhere to say what it is about. Say that the records are images or texts, or make \"{c.Field}\" a note, or leave it unread.";
            if (c.Role is null) return $"\"{c.Field}\": say what {noun} in it are to a record: {string.Join(", or ", may.Select(RoleSays))}. Nothing is assumed.";
            if (!may.Contains(c.Role))
                return $"\"{c.Field}\": of a record that is {RecordKinds.First(k => k.Is == recordIs).Says}, {noun} can be said to be: {string.Join("; ", may.Select(r => $"\"{r}\" ({RoleSays(r)})"))}. \"{c.Role}\" is none of them.";
        }
        return null;
    }

    /// <summary>What is wrong with the fields' choices alone, whatever a record is and whatever the names are to it.</summary>
    public static string? Wrong(IReadOnlyList<FieldChoice> choices, IEnumerable<string> fields)
    {
        var has = fields.ToHashSet(StringComparer.Ordinal);
        var said = new HashSet<string>(StringComparer.Ordinal);
        foreach (var c in choices)
        {
            if (!has.Contains(c.Field)) return $"The file has no field \"{c.Field}\".";
            if (!said.Add(c.Field)) return $"\"{c.Field}\" is said twice: a field is one thing.";
            if (Kinds.All(k => k.Is != c.Is)) return $"\"{c.Field}\": \"{c.Is}\" is not one of {string.Join(", ", Kinds.Select(k => k.Is))}.";
            if (c.Names is not (null or Plain or SurnameFirst)) return $"\"{c.Field}\": names are written \"{Plain}\" or \"{SurnameFirst}\".";
        }
        var numbers = choices.Where(c => c.Is == Number).Select(c => c.Field).ToList();
        if (numbers.Count == 0) return "Say which field is the record's number: each record is known by it, and one with none is not read.";
        if (numbers.Count > 1) return $"One field is the record's number, and {numbers.Count} are said to be ({string.Join(", ", numbers.Select(n => $"\"{n}\""))}).";
        foreach (var (kind, what) in new[] { (Title, "title"), (Date, "date") })
            if (choices.Count(c => c.Is == kind) > 1) return $"At most one field is the record's {what}: {string.Join(", ", choices.Where(c => c.Is == kind).Select(c => $"\"{c.Field}\""))} are each said to be. Make the others a note, or leave them unread.";
        return null;
    }

    // ---- describing a file, and what is offered to start from ----

    /// <summary>
    /// The file described: its records counted, and each field with how many records fill it, how many different values it
    /// has, a few of them, and the marks that may divide a list in one. With the choices offered to start from.
    /// </summary>
    public static DescribedFile Describe(string path)
    {
        var profile = ExportProfiler.Profile(path);
        if (profile.Format is not (ExportProfiler.Delimited or ExportProfiler.Xml)) throw new NotSupportedException("MARC and EAD are read without telling: only a file that is neither is described for a person to say how it is read.");
        var delimited = profile.Format == ExportProfiler.Delimited;
        var (preset, suggested) = Offered(profile, delimited || !HeadNamesDublinCore(path) ? null : true);
        return new(delimited ? Delimited : Xml, profile.Records,
            [.. profile.Fields.Select(f => new DescribedField(f.Path, f.Records, f.Distinct, f.DistinctCapped, [.. f.Samples.Take(4).Select(Short)], f.Separators))],
            profile.RecordElement, profile.Notes, preset, suggested);
    }

    private static string Short(string v) => v.Length > 120 ? v[..120] + "…" : v;

    private static bool HeadNamesDublinCore(string path)
    {
        var head = new byte[1 << 14];
        int read;
        using (var f = File.OpenRead(path)) read = f.ReadAtLeast(head, head.Length, throwOnEndOfStream: false);
        return System.Text.Encoding.UTF8.GetString(head, 0, read).Contains("purl.org/dc/", StringComparison.OrdinalIgnoreCase);
    }

    private static readonly Regex DcPrefix = new(@"^(?:dc|dcterms)[:.]", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>What a Dublin Core name is offered as; null for a name that is not one offered.</summary>
    private static string? DublinCoreKind(string name) => name.ToLowerInvariant() switch
    {
        "identifier" => Number, "title" => Title, "date" or "created" => Date, "creator" or "contributor" => Person, "publisher" => Body,
        "subject" => Subject, "coverage" or "spatial" => Place, "type" => Genre, "description" => Note, _ => null,
    };

    private static readonly Regex LikeANumber = new(@"(?<![a-z])(?:id|identifier|number|no|num|ref|reference|accession)(?![a-z])", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>
    /// The choices offered for a described export: Dublin Core's where its names are recognised (a name with "dc:" or
    /// "dcterms:" before it; an XML file that names Dublin Core's namespace; or three or more fields named as its elements
    /// are, one of them a name few lists would use otherwise: "identifier", "creator", "contributor" or "coverage". A list
    /// with a "Title", a "Date" and a "Subject" is any list); else what little the names alone suggest. Of several fields that could be the number, the title or the date, the
    /// first is offered and the rest left unread.
    /// </summary>
    public static (string Preset, IReadOnlyList<FieldChoice> Suggested) Offered(ExportProfile profile, bool? namesDublinCore = null)
    {
        // a field's own name: of an XML path its last element; an attribute is no element of Dublin Core
        var paths = profile.Format != ExportProfiler.Delimited;
        (string Name, bool Prefixed)? Own(string path)
        {
            var name = (paths ? path[(path.LastIndexOf('/') + 1)..] : path).Trim();
            if (name.StartsWith('@')) return null;
            var prefixed = DcPrefix.IsMatch(name);
            return (prefixed ? DcPrefix.Replace(name, "") : name, prefixed);
        }
        var named = profile.Fields.Select(f => (Field: f, Own: Own(f.Path))).Where(x => x.Own is not null).Select(x => (x.Field, x.Own!.Value.Name, x.Own.Value.Prefixed, Kind: DublinCoreKind(x.Own.Value.Name))).ToList();
        var elements = named.Where(x => x.Kind is not null).ToList();
        var once = new HashSet<string>(StringComparer.Ordinal);
        if (elements.Count > 0 && (namesDublinCore == true || elements.Any(x => x.Prefixed)
            || (elements.Select(x => x.Name.ToLowerInvariant()).Distinct().Count() >= 3 && elements.Any(x => x.Name.ToLowerInvariant() is "identifier" or "creator" or "contributor" or "coverage"))))
        {
            var chosen = new List<FieldChoice>();
            foreach (var x in elements)
            {
                if (x.Kind is Number or Title or Date && !once.Add(x.Kind!)) continue;
                // a creator, a contributor and a publisher made it: Dublin Core's own meaning of the elements. What a record IS is not guessed.
                chosen.Add(new(x.Field.Path, x.Kind!, HasManner(x.Kind!) ? Plain : null, Role: x.Name.ToLowerInvariant() is "creator" or "contributor" or "publisher" ? Maker : null));
            }
            return (DublinCore, chosen);
        }
        var guessed = new List<FieldChoice>();
        foreach (var (field, name, _, _) in named)
        {
            if (name.Equals("title", StringComparison.OrdinalIgnoreCase) && once.Add(Title)) guessed.Add(new(field.Path, Title));
            else if (name.ToLowerInvariant() is "date" or "year" && once.Add(Date)) guessed.Add(new(field.Path, Date));
            else if (field.EveryRecordItsOwn && field.Longest <= 40 && LikeANumber.IsMatch(name) && once.Add(Number)) guessed.Add(new(field.Path, Number));
        }
        return guessed.Count == 0 ? (None, []) : (Guess, guessed);
    }

    // ---- the rules a confirmed reading becomes ----

    /// <summary>A source system's name as the first part of its contexts' names: its letters alone, lower case ("photographs-2" gives "photographs").</summary>
    public static string Letters(string system) => new string([.. system.ToLowerInvariant().Where(c => c is >= 'a' and <= 'z')]) is { Length: > 0 } letters ? letters : "source";

    /// <summary>
    /// The rules and the contexts a confirmed reading becomes. The names of each kind are gathered in a context of the
    /// source's own, named from the source's name and the kind, in letters alone ("photographsperson"). Where fields of
    /// people (or of bodies) are written both ways, those written as the first such field is share that context, and those
    /// written the other way have a second, named with the way ("photographspersonsurnamefirst"). WHAT THE NAMES ARE TO A
    /// RECORD keeps them apart too, so that one row of the output's table never answers for two things: those who made it
    /// (and the places and subjects it is about) are in the context named so far, and each other thing has its own, named
    /// with it ("photographspersonshown", "photographsplacemadeat"). One person named in two of them is still one entity:
    /// a context says how a name is read and what it is to a record, not who it is.
    /// </summary>
    /// <param name="columns">The file's fields are columns (delimited text): said so in the sentences made here.</param>
    /// <param name="recordIs">What a record of the file is, as said; kept with the rules.</param>
    public static (SourceRulesJson Rules, Dictionary<string, ContextRuleJson> Contexts) Rules(string system, IReadOnlyList<FieldChoice> choices, bool columns, string? recordIs = null)
    {
        var letters = Letters(system);
        var readings = new List<FieldReading>();
        var byContext = new List<(string Context, string Kind, string? Role, string? Manner, bool Second, List<string> Fields)>();
        var firstManner = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var c in choices.Where(c => IsName(c.Is)))
        {
            var manner = HasManner(c.Is) ? c.Names ?? Plain : null;
            // the names said so far (makers; of places and subjects, what a record is about) keep the context they had
            var role = RoleOf(c);
            var apart = role is null || role == (c.Is is Person or Body ? Maker : About) ? "" : new string([.. role.Where(char.IsLetter)]);
            var second = !firstManner.TryAdd(c.Is + apart, manner) && firstManner[c.Is + apart] != manner;
            var context = letters + c.Is + apart + (second ? new string([.. manner!.Where(char.IsLetter)]) : "");
            if (byContext.FirstOrDefault(x => x.Context == context).Fields is { } fields) fields.Add(c.Field); else byContext.Add((context, c.Is, apart.Length == 0 ? null : role, manner, second, [c.Field]));
            readings.Add(new FieldReading(c.Field, context, Separator: c.Separator));
        }
        var contexts = new Dictionary<string, ContextRuleJson>(StringComparer.OrdinalIgnoreCase);
        foreach (var (context, kind, role, manner, second, fields) in byContext)
        {
            var noun = columns ? "column" : "field";
            var where = $"the {noun}{(fields.Count == 1 ? "" : "s")} {Listed(fields)} of the source \"{system}\"";
            var written = manner == SurnameFirst ? " Names are written surname first." : manner == Plain ? " Names are written as they are spoken, forename first." : "";
            var as_ = role switch { Shown => " shown", About => " a record is about", MadeAt => " of making", _ => "" };
            var label = $"{kind switch { Genre => "kind of thing", _ => kind }}{as_}{(second ? manner == SurnameFirst ? ", surname first" : ", forename first" : "")} ({system})";
            var profile = manner == SurnameFirst ? "marc" : manner == Plain ? "default" : null;
            var what = role switch { Shown => " shown in a record,", About => " a record is about,", MadeAt => " where a record's thing was made,", _ => "" };
            contexts[context] = kind switch
            {
                Person => new([EntityClass.Person], profile, Label: label, About: $"A person{what} named in {where}.{written}"),
                Body => new([EntityClass.Group], profile, Label: label, About: $"An organisation{what} named in {where}.{written}"),
                Place => new([EntityClass.Place], Qualified: true, Label: label, About: $"A place{what} named in {where}."),
                Subject => new([EntityClass.Type, EntityClass.Person, EntityClass.Group, EntityClass.Place, EntityClass.Event], Home: "lcsh", Label: label, About: role == Shown ? $"What a record shows, as {where} says." : $"What a record is about, as {where} says."),
                // what a thing is made of and how it was made: terms, gathered and matched as a kind of thing is
                Material => new([EntityClass.Type], Label: label, About: $"What the thing a record describes is made of, as {where} says."),
                Technique => new([EntityClass.Type], Label: label, About: $"How the thing a record describes was made, as {where} says."),
                _ => new([EntityClass.Type], Label: label, About: $"What kind of thing a record describes, as {where} says."),
            };
        }
        var record = new RecordReading(choices.First(c => c.Is == Number).Field, choices.FirstOrDefault(c => c.Is == Title)?.Field, choices.FirstOrDefault(c => c.Is == Date)?.Field);
        return (new SourceRulesJson(record, readings, [.. choices], recordIs), contexts);

        static string Listed(List<string> names) => names.Count == 1 ? $"\"{names[0]}\"" : string.Join(", ", names.Take(names.Count - 1).Select(n => $"\"{n}\"")) + $" and \"{names[^1]}\"";
    }

    /// <summary>
    /// A project's rules with a source's confirmed reading: the source's own rules, its contexts, and the source system's
    /// entry where the rules do not describe it. A context the source had by an earlier reading and has no more STAYS: the
    /// names gathered in it, and what was decided of them, are still the project's. Refused, in words, where a context the
    /// source needs is one the project already has for something else.
    /// </summary>
    public static (ProjectManifest? Rules, string? Refusal) AddTo(ProjectManifest manifest, string system, IReadOnlyList<FieldChoice> choices, bool columns, string? recordIs = null)
    {
        var (rules, needed) = Rules(system, choices, columns, recordIs);
        var before = manifest.RulesOf(system)?.Readings.Select(r => r.Context).ToHashSet(StringComparer.OrdinalIgnoreCase) ?? [];
        var contexts = new Dictionary<string, ContextRuleJson>(manifest.Contexts, StringComparer.OrdinalIgnoreCase);
        foreach (var (name, rule) in needed)
        {
            if (contexts.TryGetValue(name, out var had))
            {
                if (!before.Contains(name)) return (null, $"The project already has a kind of name called \"{name}\", which the source \"{system}\" would need for its own names. Give the source another name.");
                // what the reading says of the context is said again; what a person has set on it beside (how its strings are grouped at the desk) stays
                contexts[name] = had with { Classes = rule.Classes, AgentProfile = rule.AgentProfile, Qualified = rule.Qualified, Home = rule.Home, Label = rule.Label, About = rule.About };
            }
            else contexts[name] = rule;
        }
        var all = new Dictionary<string, SourceRulesJson>(manifest.SourceRules ?? [], StringComparer.OrdinalIgnoreCase) { [system] = rules };
        var systems = new Dictionary<string, SourceSystemJson>(manifest.Systems, StringComparer.OrdinalIgnoreCase);
        var identifier = $"the {(columns ? "column" : "field")} \"{rules.Record.Id}\"";
        if (!systems.TryGetValue(system, out var described)) systems[system] = new SourceSystemJson(null, identifier);
        else if (described.Name is null && described.RecordUrl is null) systems[system] = described with { Identifier = identifier };
        return (manifest with { Contexts = contexts, SourceRules = all, Systems = systems }, null);
    }

    // ---- trying a reading ----

    /// <summary>
    /// What the reading would give, read from the file as a collect would read it and nothing saved: the records that would
    /// be read, those with no number and those whose number repeats, the names of each kind, the first twenty records as
    /// read, and the ten longest values of each field of names.
    /// </summary>
    public static ReadingTrial Try(string path, string system, IReadOnlyList<FieldChoice> choices)
    {
        var columns = !ExportProfiler.BeginsAsXml(path);
        var (rules, contexts) = Rules(system, choices, columns);
        // names are counted and listed by their kind and what they are to a record: a maker and a sitter are not one list
        var kindOf = new Dictionary<string, (string Kind, string? Role)>(StringComparer.OrdinalIgnoreCase);
        foreach (var c in choices.Where(c => IsName(c.Is))) kindOf[rules.Readings.First(r => r.From == c.Field).Context] = (c.Is, c.Role);
        static string Of((string Kind, string? Role) k) => k.Kind + "|" + k.Role;
        var nameFields = choices.Where(c => IsName(c.Is)).ToDictionary(c => c.Field, c => c, StringComparer.OrdinalIgnoreCase);
        var longest = nameFields.Keys.ToDictionary(f => f, _ => new SortedSet<string>(Comparer<string>.Create((a, b) => a.Length != b.Length ? b.Length.CompareTo(a.Length) : string.CompareOrdinal(a, b))), StringComparer.OrdinalIgnoreCase);
        var distinct = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        var occurrences = new Dictionary<string, int>(StringComparer.Ordinal);
        var numbers = new HashSet<string>(StringComparer.Ordinal);
        // the fields of other records' numbers: counted, and kept for whoever looks them up; no name is gathered from them
        var referenceFields = choices.Where(c => c.Is == Reference).ToDictionary(c => c.Field, c => c, StringComparer.OrdinalIgnoreCase);
        var pointed = referenceFields.Keys.ToDictionary(f => f, _ => (Records: 0, Seen: new HashSet<string>(StringComparer.OrdinalIgnoreCase), Order: new List<string>()), StringComparer.OrdinalIgnoreCase);
        // the fields of web addresses: counted, and those that are no address listed; nothing is asked of any address
        var addressFields = choices.Where(c => IsAddress(c.Is)).ToDictionary(c => c.Field, c => c, StringComparer.OrdinalIgnoreCase);
        var addressed = addressFields.Keys.ToDictionary(f => f, _ => (Records: 0, Values: 0, Not: 0, Examples: new List<string>()), StringComparer.OrdinalIgnoreCase);
        var noNumberAt = new List<string>(); var repeatedNumbers = new List<string>(); var noYearDates = new List<string>(); var first = new List<TrialRecord>();
        int rows = 0, records = 0, noNumber = 0, repeated = 0, noYear = 0;
        foreach (var record in ExportProfiler.RecordFields(path))
        {
            rows++;
            if (ExportCollector.ReadRecord(record, rules.Record, rules.Readings, contexts) is not { } read)
            {
                noNumber++;
                if (noNumberAt.Count < 5) noNumberAt.Add(columns ? $"row {rows + 1}" : $"record {rows}");
                continue;
            }
            if (!numbers.Add(read.Id)) { repeated++; if (repeatedNumbers.Count < 5 && !repeatedNumbers.Contains(read.Id)) repeatedNumbers.Add(read.Id); continue; }
            records++;
            string? dated = null;
            if (rules.Record.Year is { } dateField)
            {
                dated = record.Where(f => string.Equals(f.Path, dateField, StringComparison.OrdinalIgnoreCase)).Select(f => f.Text.Trim()).FirstOrDefault(t => t.Length > 0);
                if (dated is not null && read.Year is null) { noYear++; if (noYearDates.Count < 5 && !noYearDates.Contains(dated)) noYearDates.Add(dated); }
            }
            // a record names a name once, however many times it writes it: as the collect counts
            var mine = new HashSet<(string, string)>();
            var byKind = new List<((string Kind, string? Role) Kind, List<string> Values)>();
            foreach (var n in read.Names)
            {
                if (n.Whole is not null || !kindOf.TryGetValue(n.Context, out var kind) || StringKey.Normalise(n.Text) is not { Length: > 0 } key) continue;
                if (!mine.Add((n.Context, key))) continue;
                if (!distinct.TryGetValue(Of(kind), out var set)) distinct[Of(kind)] = set = new(StringComparer.Ordinal);
                set.Add(n.Context + "|" + key);
                occurrences[Of(kind)] = occurrences.GetValueOrDefault(Of(kind)) + 1;
                if (first.Count < 20) { if (byKind.FirstOrDefault(k => k.Kind == kind).Values is { } values) values.Add(n.Text); else byKind.Add((kind, [n.Text])); }
            }
            foreach (var field in referenceFields.Keys)
            {
                var given = record.Where(f => string.Equals(f.Path, field, StringComparison.OrdinalIgnoreCase)).SelectMany(f => ExportCollector.Divided(f.Text, referenceFields[field].Separator)).Select(v => v.Trim()).Where(v => v.Length > 0).ToList();
                if (given.Count == 0) continue;
                var (had, seen, order) = pointed[field];
                foreach (var number in given) if (seen.Add(number)) order.Add(number);
                pointed[field] = (had + 1, seen, order);
            }
            foreach (var field in addressFields.Keys)
            {
                var given = record.Where(f => string.Equals(f.Path, field, StringComparison.OrdinalIgnoreCase)).SelectMany(f => ExportCollector.Divided(f.Text, addressFields[field].Separator)).Select(v => v.Trim()).Where(v => v.Length > 0).ToList();
                if (given.Count == 0) continue;
                var (had, values, not, examples) = addressed[field];
                foreach (var value in given.Where(v => !IsWebAddress(v))) { not++; if (examples.Count < 10 && !examples.Contains(Short(value))) examples.Add(Short(value)); }
                addressed[field] = (had + 1, values + given.Count, not, examples);
            }
            foreach (var (field, text) in record)
                if (nameFields.TryGetValue(field, out var choice))
                    foreach (var part in ExportCollector.Divided(text, choice.Separator))
                    {
                        var value = string.Join(' ', part.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
                        if (value.Length == 0) continue;
                        var kept = longest[field];
                        kept.Add(value);
                        if (kept.Count > 10) kept.Remove(kept.Max!);
                    }
            if (first.Count < 20) first.Add(new(read.Id, read.Title, dated, read.Year, [.. byKind.Select(k => new TrialNames(k.Kind.Kind, k.Values, k.Kind.Role))]));
        }
        return new(rows, records, noNumber, noNumberAt, repeated, repeatedNumbers, noYear, noYearDates,
            [.. Kinds.Where(k => IsName(k.Is)).SelectMany(k => choices.Where(c => c.Is == k.Is).Select(c => (c.Is, c.Role)).Distinct()
                .OrderBy(x => x.Role is null ? -1 : Roles.ToList().FindIndex(r => r.Role == x.Role))
                .Select(x => new TrialKind(x.Is, distinct.GetValueOrDefault(Of(x))?.Count ?? 0, occurrences.GetValueOrDefault(Of(x)), x.Role)))],
            first,
            [.. choices.Where(c => IsName(c.Is)).Select(c => new TrialLongest(c.Field, c.Is, [.. longest[c.Field].Select(Short)]))])
        {
            References = [.. choices.Where(c => c.Is == Reference).Select(c => new TrialReference(c.Field, pointed[c.Field].Records, pointed[c.Field].Order.Count, [.. pointed[c.Field].Order.Take(5).Select(Short)]) { Numbers = pointed[c.Field].Order })],
            Addresses = [.. choices.Where(c => IsAddress(c.Is)).Select(c => new TrialAddress(c.Field, c.Is, addressed[c.Field].Records, addressed[c.Field].Values, addressed[c.Field].Not, addressed[c.Field].Examples))],
        };
    }

    /// <summary>
    /// A trial with its fields of other records' numbers LOOKED UP among the numbers of the records a project has
    /// (<paramref name="has"/>: whether a number, in any case, is one of them): how many of each field's different numbers
    /// are a record's, and the first ten that are not.
    /// </summary>
    public static ReadingTrial Looked(ReadingTrial trial, Func<string, bool> has) => trial.References.Count == 0 ? trial : trial with
    {
        References = [.. trial.References.Select(r => r with { Found = r.Numbers.Count(has), NotFound = [.. r.Numbers.Where(n => !has(n)).Take(10).Select(Short)] })],
    };
}
