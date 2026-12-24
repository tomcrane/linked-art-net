using System.Text.RegularExpressions;
using LinkedArtNet.Alignment.Reconciliation;

namespace LinkedArtNet.Alignment.Import;

/// <summary>
/// What a person said ONE field of a file is, when confirming how the file is read.
/// </summary>
/// <param name="Field">The field as the file's description names it: a column's name, or an XML path below the record.</param>
/// <param name="Is">One of <see cref="SourceReadings.Kinds"/>: "number", "title", "date", "person", "body", "place", "subject", "genre", "note". A field that is not read has no choice.</param>
/// <param name="Names">For a person or a body: how names are written, "plain" (as spoken: "Ada Fenn") or "surname-first" ("Fenn, Ada"). Plain where not said.</param>
/// <param name="Separator">For a field of names: the mark that divides several names in one value (";", "|", ",", " and ", or "\n" for a line break); none where a value is one name.</param>
public sealed record FieldChoice(string Field, string Is, string? Names = null, string? Separator = null);

/// <summary>
/// THE RULES ONE SOURCE SYSTEM'S FILE IS READ BY (a file that is neither MARC nor EAD), as a project's rules keep them
/// (<see cref="ProjectManifest.SourceRules"/>). <paramref name="Record"/> and <paramref name="Readings"/> are what the
/// collect reads by, in the same words as the project's one older slot; <paramref name="Fields"/> is what the person
/// confirmed, field by field, kept so that the reading can be shown again and changed. Rules written by hand may have no
/// <paramref name="Fields"/>: they are read all the same.
/// </summary>
public sealed record SourceRulesJson(RecordReading Record, List<FieldReading> Readings, List<FieldChoice>? Fields = null);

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

/// <summary>The names of one kind a record would yield.</summary>
public sealed record TrialNames(string Kind, IReadOnlyList<string> Values);
/// <summary>One record as a reading would read it.</summary>
/// <param name="Date">The date as the file writes it; <paramref name="Year"/> the four-figure year read from it, if one was.</param>
public sealed record TrialRecord(string Number, string? Title, string? Date, string? Year, IReadOnlyList<TrialNames> Names);
/// <summary>The names of one kind a reading would gather: how many different names, and how many times a record names one.</summary>
public sealed record TrialKind(string Kind, int Distinct, int Occurrences);
/// <summary>The longest values of one field of names, each as it would be read after the field's mark has divided it: a wrong mark shows here.</summary>
public sealed record TrialLongest(string Field, string Kind, IReadOnlyList<string> Values);

/// <summary>
/// WHAT A READING WOULD GIVE, with nothing saved: the dry run a person looks at before the file is read.
/// </summary>
/// <param name="Rows">Records in the file.</param>
/// <param name="Records">Records that would be read: those with a number that no earlier record has.</param>
/// <param name="NoNumber">Records with nothing in the number's field: not read. <paramref name="NoNumberExamples"/> says where the first of them are ("row 14", the header being row 1; "record 14" of XML).</param>
/// <param name="Repeated">Records whose number an earlier record has: the first stands, these are passed over. <paramref name="RepeatedExamples"/> the first such numbers.</param>
/// <param name="NoYear">Where a field is the date: records read whose date holds no four-figure year, with the first such dates.</param>
/// <param name="First">The first twenty records as read.</param>
public sealed record ReadingTrial(int Rows, int Records, int NoNumber, IReadOnlyList<string> NoNumberExamples, int Repeated, IReadOnlyList<string> RepeatedExamples,
    int NoYear, IReadOnlyList<string> NoYearExamples, IReadOnlyList<TrialKind> Names, IReadOnlyList<TrialRecord> First, IReadOnlyList<TrialLongest> Longest);

/// <summary>
/// HOW IS THIS FILE READ? (the owner, 2026-12-24). A file that is neither MARC nor EAD (delimited text with a header row, or
/// XML of any make) says nothing of what its fields are; a PERSON says, field by field, on a page: which one is the record's
/// number, which its title and date, which hold people, bodies, places, subjects, kinds of thing, which a note. Nothing is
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
    public const string Number = "number", Title = "title", Date = "date", Person = "person", Body = "body", Place = "place", Subject = "subject", Genre = "genre", Note = "note";
    public const string Plain = "plain", SurnameFirst = "surname-first";
    public const string Delimited = "delimited", Xml = "xml";
    public const string DublinCore = "dublin-core", Guess = "guess", None = "none";

    /// <summary>What a field can be said to be, each in the words a person chooses it by. A field with no choice is not read.</summary>
    public static readonly IReadOnlyList<(string Is, string Says)> Kinds =
    [
        (Number, "the record's number"), (Title, "its title"), (Date, "its date"), (Person, "a person"), (Body, "a body"), (Place, "a place"),
        (Subject, "a subject"), (Genre, "a kind of thing (genre)"), (Note, "a note"),
    ];

    /// <summary>Whether fields of the kind hold names that are gathered and matched.</summary>
    public static bool IsName(string kind) => kind is Person or Body or Place or Subject or Genre;
    /// <summary>Whether names of the kind are written one of two ways, which the person says.</summary>
    public static bool HasManner(string kind) => kind is Person or Body;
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

    /// <summary>The choices as they are kept: fields that are not read dropped, names trimmed, what a kind has no use for left out.</summary>
    public static List<FieldChoice> Tidy(IEnumerable<FieldChoice>? choices) =>
    [
        .. (choices ?? []).Where(c => c is not null && !string.IsNullOrWhiteSpace(c.Field) && !string.IsNullOrWhiteSpace(c.Is) && c.Is.Trim() != None)
            .Select(c =>
            {
                var kind = c.Is.Trim().ToLowerInvariant();
                return new FieldChoice(c.Field.Trim(), kind, HasManner(kind) ? (string.IsNullOrWhiteSpace(c.Names) ? Plain : c.Names.Trim().ToLowerInvariant()) : null, IsName(kind) ? Mark(c.Separator) : null);
            }),
    ];

    /// <summary>
    /// What is wrong with a reading, in words for the person who made it; null when it can stand. Exactly one field is the
    /// record's number; at most one its title and one its date; each field is one the file has, said once.
    /// </summary>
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
                chosen.Add(new(x.Field.Path, x.Kind!, HasManner(x.Kind!) ? Plain : null));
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
    /// written the other way have a second, named with the way ("photographspersonsurnamefirst").
    /// </summary>
    /// <param name="columns">The file's fields are columns (delimited text): said so in the sentences made here.</param>
    public static (SourceRulesJson Rules, Dictionary<string, ContextRuleJson> Contexts) Rules(string system, IReadOnlyList<FieldChoice> choices, bool columns)
    {
        var letters = Letters(system);
        var readings = new List<FieldReading>();
        var byContext = new List<(string Context, string Kind, string? Manner, bool Second, List<string> Fields)>();
        var firstManner = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var c in choices.Where(c => IsName(c.Is)))
        {
            var manner = HasManner(c.Is) ? c.Names ?? Plain : null;
            var second = !firstManner.TryAdd(c.Is, manner) && firstManner[c.Is] != manner;
            var context = letters + c.Is + (second ? new string([.. manner!.Where(char.IsLetter)]) : "");
            if (byContext.FirstOrDefault(x => x.Context == context).Fields is { } fields) fields.Add(c.Field); else byContext.Add((context, c.Is, manner, second, [c.Field]));
            readings.Add(new FieldReading(c.Field, context, Separator: c.Separator));
        }
        var contexts = new Dictionary<string, ContextRuleJson>(StringComparer.OrdinalIgnoreCase);
        foreach (var (context, kind, manner, second, fields) in byContext)
        {
            var noun = columns ? "column" : "field";
            var where = $"the {noun}{(fields.Count == 1 ? "" : "s")} {Listed(fields)} of the source \"{system}\"";
            var written = manner == SurnameFirst ? " Names are written surname first." : manner == Plain ? " Names are written as they are spoken, forename first." : "";
            var label = $"{kind switch { Genre => "kind of thing", _ => kind }}{(second ? manner == SurnameFirst ? ", surname first" : ", forename first" : "")} ({system})";
            var profile = manner == SurnameFirst ? "marc" : manner == Plain ? "default" : null;
            contexts[context] = kind switch
            {
                Person => new([EntityClass.Person], profile, Label: label, About: $"A person named in {where}.{written}"),
                Body => new([EntityClass.Group], profile, Label: label, About: $"An organisation named in {where}.{written}"),
                Place => new([EntityClass.Place], Qualified: true, Label: label, About: $"A place named in {where}."),
                Subject => new([EntityClass.Type, EntityClass.Person, EntityClass.Group, EntityClass.Place, EntityClass.Event], Home: "lcsh", Label: label, About: $"What a record is about, as {where} says."),
                _ => new([EntityClass.Type], Label: label, About: $"What kind of thing a record describes, as {where} says."),
            };
        }
        var record = new RecordReading(choices.First(c => c.Is == Number).Field, choices.FirstOrDefault(c => c.Is == Title)?.Field, choices.FirstOrDefault(c => c.Is == Date)?.Field);
        return (new SourceRulesJson(record, readings, [.. choices]), contexts);

        static string Listed(List<string> names) => names.Count == 1 ? $"\"{names[0]}\"" : string.Join(", ", names.Take(names.Count - 1).Select(n => $"\"{n}\"")) + $" and \"{names[^1]}\"";
    }

    /// <summary>
    /// A project's rules with a source's confirmed reading: the source's own rules, its contexts, and the source system's
    /// entry where the rules do not describe it. A context the source had by an earlier reading and has no more STAYS: the
    /// names gathered in it, and what was decided of them, are still the project's. Refused, in words, where a context the
    /// source needs is one the project already has for something else.
    /// </summary>
    public static (ProjectManifest? Rules, string? Refusal) AddTo(ProjectManifest manifest, string system, IReadOnlyList<FieldChoice> choices, bool columns)
    {
        var (rules, needed) = Rules(system, choices, columns);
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
        var kindOf = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var c in choices.Where(c => IsName(c.Is))) kindOf[rules.Readings.First(r => r.From == c.Field).Context] = c.Is;
        var nameFields = choices.Where(c => IsName(c.Is)).ToDictionary(c => c.Field, c => c, StringComparer.OrdinalIgnoreCase);
        var longest = nameFields.Keys.ToDictionary(f => f, _ => new SortedSet<string>(Comparer<string>.Create((a, b) => a.Length != b.Length ? b.Length.CompareTo(a.Length) : string.CompareOrdinal(a, b))), StringComparer.OrdinalIgnoreCase);
        var distinct = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        var occurrences = new Dictionary<string, int>(StringComparer.Ordinal);
        var numbers = new HashSet<string>(StringComparer.Ordinal);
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
            var byKind = new List<(string Kind, List<string> Values)>();
            foreach (var n in read.Names)
            {
                if (n.Whole is not null || !kindOf.TryGetValue(n.Context, out var kind) || StringKey.Normalise(n.Text) is not { Length: > 0 } key) continue;
                if (!mine.Add((n.Context, key))) continue;
                if (!distinct.TryGetValue(kind, out var set)) distinct[kind] = set = new(StringComparer.Ordinal);
                set.Add(n.Context + "|" + key);
                occurrences[kind] = occurrences.GetValueOrDefault(kind) + 1;
                if (first.Count < 20) { if (byKind.FirstOrDefault(k => k.Kind == kind).Values is { } values) values.Add(n.Text); else byKind.Add((kind, [n.Text])); }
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
            if (first.Count < 20) first.Add(new(read.Id, read.Title, dated, read.Year, [.. byKind.Select(k => new TrialNames(k.Kind, k.Values))]));
        }
        return new(rows, records, noNumber, noNumberAt, repeated, repeatedNumbers, noYear, noYearDates,
            [.. Kinds.Where(k => IsName(k.Is) && choices.Any(c => c.Is == k.Is)).Select(k => new TrialKind(k.Is, distinct.GetValueOrDefault(k.Is)?.Count ?? 0, occurrences.GetValueOrDefault(k.Is)))],
            first,
            [.. choices.Where(c => IsName(c.Is)).Select(c => new TrialLongest(c.Field, c.Is, [.. longest[c.Field].Select(Short)]))]);
    }
}
