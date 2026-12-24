using System.Text;
using LinkedArtNet.Alignment.Reconciliation;

namespace LinkedArtNet.Alignment.Import;

/// <summary>
/// Where one context's strings are read from in a source system's records: the part of a project's rules that says where in a
/// record a name is found, as <see cref="ContextRuleJson"/> says what the name means and how it is matched.
/// </summary>
/// <param name="From">The field: an XML path below the record ("corpauthor"), or a MARC tag ("100").</param>
/// <param name="Context">The context its values become.</param>
/// <param name="Subfields">MARC: the subfields that make the name, written in the order the record has them.</param>
/// <param name="PartSubfields">MARC subject headings: the subdivisions, each joined to the heading with "--".</param>
/// <param name="RoleSubfields">MARC: the subfields that say what the named one did ("e", "4"); kept beside the name, not in it.</param>
/// <param name="IdentifierSubfields">MARC: the subfields that carry an authority's identifier for the name ("0", "1").</param>
/// <param name="Indicator1">MARC: the first indicators the reading holds for, as a string of them; null for any.</param>
/// <param name="Indicator2">MARC: the second indicators the reading holds for; null for any.</param>
/// <param name="Each">MARC: each occurrence of a subfield is a value of its own (the places of an imprint), not part of one name.</param>
/// <param name="RoleAtEnd">Not MARC: a value may end with what the named one did, in round brackets ("Smith, John (editor)"): kept beside the name, not in it.</param>
/// <param name="Around">
/// Phrases this catalogue writes ROUND a name in the field, the name's place marked by a star ("Estate of *", "* Collection"): the
/// name within is what is matched, and the phrase is kept as a role beside it, so that "Estate of Jane Doe" and "Jane Doe" are one
/// name (the owner, 2026-12-04). A project's own knowledge of one of its fields: none of MARC's readings has any.
/// </param>
/// <param name="Separator">
/// Not MARC: one value of the field may hold SEVERAL names, divided by this mark (";", "|", " and "; a line feed for names
/// written one to a line): each is read as a value of its own, as if the field were repeated. A person says so of a column
/// when confirming how a file is read (<see cref="SourceReadings"/>). None: a value is one name.
/// </param>
public sealed record FieldReading(string From, string Context, string? Subfields = null, string? PartSubfields = null, string? RoleSubfields = null,
    string? IdentifierSubfields = null, string? Indicator1 = null, string? Indicator2 = null, bool Each = false, IReadOnlyList<string>? Around = null, bool RoleAtEnd = false,
    string? Separator = null)
{
    public bool Holds(string? indicators) => indicators is not { Length: >= 2 } i || ((Indicator1 is null || Indicator1.Contains(i[0])) && (Indicator2 is null || Indicator2.Contains(i[1])));
}

/// <summary>A name as a reading takes it from one field: its text, what the record says the named one did, and the identifiers the record carries for it.</summary>
public sealed record ReadValue(string Text, IReadOnlyList<string> Roles, IReadOnlyList<string> Identifiers);

/// <summary>One reading proposed, with what the export has of it and a few values as written and as they would be read.</summary>
public sealed record ProposedReading(FieldReading Reading, string What, long Fields, int WithIdentifier, IReadOnlyList<(string Written, IReadOnlyList<ReadValue> Read)> Samples);

/// <summary>
/// What to gather from an export, proposed from its profile for a person to confirm: the readings, the contexts they need, the
/// fields that name something and are left for a person to say, and the fields deliberately not read with the reason.
/// </summary>
public sealed record ExportProposal(string Format, string? RecordId, IReadOnlyList<ProposedReading> Readings, IReadOnlyDictionary<string, ContextRuleJson> Contexts,
    IReadOnlyList<string> ForAPerson, IReadOnlyList<string> NotRead, IReadOnlyList<string> Notes)
{
    public string ToText()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"{Format}: {Readings.Count} readings proposed into {Contexts.Count} contexts" + (RecordId is null ? "" : $"; a record is named by {RecordId}"));
        foreach (var n in Notes) sb.AppendLine($"  note: {n}");
        foreach (var r in Readings)
        {
            var f = r.Reading;
            sb.AppendLine();
            sb.AppendLine($"{f.From} -> {f.Context}: {r.What}; {r.Fields:N0} fields" + (r.WithIdentifier > 0 ? $", {r.WithIdentifier:N0} carrying an identifier" : ""));
            sb.AppendLine("  read: " + string.Join(", ", new[] { f.Subfields is null ? null : $"name from ${string.Join(" $", f.Subfields.ToCharArray())}" + (f.Each ? " (each its own value)" : ""),
                f.PartSubfields is null ? null : $"subdivisions ${string.Join(" $", f.PartSubfields.ToCharArray())} joined with \"--\"", f.RoleSubfields is null ? null : $"role from ${string.Join(" $", f.RoleSubfields.ToCharArray())}",
                f.IdentifierSubfields is null ? null : $"identifier from ${string.Join(" $", f.IdentifierSubfields.ToCharArray())}",
                f.Indicator1 is null ? null : $"first indicator {Quote(f.Indicator1)}", f.Indicator2 is null ? null : $"second indicator {Quote(f.Indicator2)}" }.Where(x => x is not null)));
            foreach (var (written, read) in r.Samples)
            {
                sb.AppendLine($"    {written}");
                foreach (var v in read) sb.AppendLine($"      = {v.Text}" + (v.Roles.Count > 0 ? $"   [role: {string.Join(", ", v.Roles)}]" : "") + (v.Identifiers.Count > 0 ? $"   [{string.Join(", ", v.Identifiers)}]" : ""));
                if (read.Count == 0) sb.AppendLine("      = (nothing)");
            }
        }
        if (ForAPerson.Count > 0) { sb.AppendLine(); sb.AppendLine("For a person to say:"); foreach (var x in ForAPerson) sb.AppendLine("  " + x); }
        if (NotRead.Count > 0) { sb.AppendLine(); sb.AppendLine("Not read:"); foreach (var x in NotRead) sb.AppendLine("  " + x); }
        return sb.ToString();
        static string Quote(string s) => string.Join(" or ", s.Select(c => c == ' ' ? "blank" : c.ToString()));
    }
}

/// <summary>
/// What is known of MARC 21 bibliographic records before any export is seen: which fields name people, bodies, meetings, places and
/// subjects, which subfields make the name and which say a role or carry an identifier, and how a field's value is read into the
/// string the reconcile is given. A library's local habits on top of the standard are not here: they show in its profile.
/// </summary>
/// <remarks>
/// From my own knowledge of MARC 21 and of ISBD punctuation, not copied from a document; to be held against the Library of
/// Congress's "MARC 21 Format for Bibliographic Data" (https://www.loc.gov/marc/bibliographic/): X00, X10, X11 and their subfields;
/// 6XX and the subdivisions $v $x $y $z; 260 and 264 ($a place, $b name; 264's second indicator 1 for publication); 752; $e and $4
/// for a relator; $0 and $1 for an authority record's number or address.
/// </remarks>
public static class MarcKnowledge
{
    private const string Subdivisions = "vxyz";

    /// <summary>The readings MARC allows, in the order a report shows them. A reading is proposed only where the export has the field.</summary>
    public static readonly IReadOnlyList<(FieldReading Reading, string What)> Readings =
    [
        (new("100", "person", "abcqd", RoleSubfields: "e4", IdentifierSubfields: "01", Indicator1: "01"), "the main author, a person"),
        (new("100", "family", "acd", RoleSubfields: "e4", IdentifierSubfields: "01", Indicator1: "3"), "the main author, a family"),
        (new("700", "person", "abcqd", RoleSubfields: "e4", IdentifierSubfields: "01", Indicator1: "01"), "a further person: joint author, editor, illustrator"),
        (new("700", "family", "acd", RoleSubfields: "e4", IdentifierSubfields: "01", Indicator1: "3"), "a further family"),
        (new("110", "body", "ab", RoleSubfields: "e4", IdentifierSubfields: "01"), "the main author, a body"),
        (new("710", "body", "ab", RoleSubfields: "e4", IdentifierSubfields: "01"), "a further body"),
        (new("111", "meeting", "aendc", RoleSubfields: "j4", IdentifierSubfields: "01"), "the main entry, a meeting or exhibition"),
        (new("711", "meeting", "aendc", RoleSubfields: "j4", IdentifierSubfields: "01"), "a further meeting or exhibition"),
        (new("260", "place", "a", Each: true), "place of publication (older records)"),
        (new("260", "publisher", "b", Each: true), "publisher (older records)"),
        (new("264", "place", "a", Indicator2: "1", Each: true), "place of publication"),
        (new("264", "publisher", "b", Indicator2: "1", Each: true), "publisher"),
        (new("752", "place", "abcdfgh", IdentifierSubfields: "01"), "a place given in full, largest first"),
        (new("600", "subject", "abcqd", Subdivisions, IdentifierSubfields: "01"), "a person as subject"),
        (new("610", "subject", "ab", Subdivisions, IdentifierSubfields: "01"), "a body as subject"),
        (new("611", "subject", "aendc", Subdivisions, IdentifierSubfields: "01"), "a meeting as subject"),
        (new("650", "subject", "a", Subdivisions, IdentifierSubfields: "01"), "a topic"),
        (new("651", "subject", "a", Subdivisions, IdentifierSubfields: "01"), "a place as subject"),
        (new("655", "genre", "a", Subdivisions, IdentifierSubfields: "01"), "what kind of thing the item is"),
    ];

    /// <summary>Fields that name something and that MARC itself cannot settle: a person decides whether each is gathered.</summary>
    public static readonly IReadOnlyDictionary<string, string> ForAPerson = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["653"] = "subject words under no vocabulary: free text; read the samples before gathering it",
        ["654"] = "faceted subject terms: rare; read the samples",
        ["648"] = "a period as subject: no reading yet",
        ["656"] = "an occupation as subject", ["657"] = "a function as subject", ["662"] = "a place as subject, in full",
        ["720"] = "a name not checked against any authority: person or body unknown",
        ["751"] = "a place name as an added entry",
        ["880"] = "the same fields in another script: not read, so names in the original script are missed",
    };

    /// <summary>Fields with names in them that are deliberately not read, and why.</summary>
    public static readonly IReadOnlyDictionary<string, string> NotRead = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["130"] = "a title, not a name", ["630"] = "a title as subject", ["730"] = "a title", ["740"] = "a title", ["830"] = "a series title",
        ["800"] = "a series entered under a person: the series, not the item's maker", ["810"] = "a series entered under a body", ["811"] = "a series entered under a meeting",
        ["773"] = "the item this one is part of", ["776"] = "another form of the same item", ["856"] = "a web address",
    };

    /// <summary>
    /// What a field of a description is called in plain words, by its tag and, where a subfield has a name of its own, the tag and
    /// the subfield's letter ("245c"): for a page a cataloguer reads beside the tag. The fields that name something are in
    /// <see cref="Readings"/>, <see cref="ForAPerson"/> and <see cref="NotRead"/>; these are the rest most records have.
    /// </summary>
    /// <remarks>
    /// The wording is this project's own, in plain words, written from my knowledge of MARC 21 (Claude, 2026-12-23) and then
    /// held against the Library of Congress's "MARC 21 Format for Bibliographic Data: Field List"
    /// (https://www.loc.gov/marc/bibliographic/ecbdlist.html, 1999 edition through Update No. 43, November 2026), read
    /// 2026-12-23: every tag and subfield here is in that list and means what is said here (its own names are the formal ones:
    /// 245 $c "Statement of responsibility, etc.", 561 "Ownership and custodial history", 035 "System control number").
    /// 590 is a local field, which that list marks obsolete.
    /// </remarks>
    public static readonly IReadOnlyDictionary<string, string> FieldNames = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["001"] = "the record's number", ["003"] = "whose record number it is", ["005"] = "when the record was last changed",
        ["008"] = "coded details: dates, country of publication, language", ["010"] = "Library of Congress control number",
        ["020"] = "ISBN", ["022"] = "ISSN", ["035"] = "another system's number for the record", ["040"] = "who catalogued it",
        ["041"] = "language codes", ["050"] = "Library of Congress class mark", ["082"] = "Dewey class mark",
        ["245"] = "title statement", ["245a"] = "title", ["245b"] = "the rest of the title", ["245c"] = "statement of responsibility: who it says it is by",
        ["245n"] = "number of a part", ["245p"] = "name of a part", ["246"] = "another form of the title", ["250"] = "edition",
        ["260"] = "imprint (older records)", ["260a"] = "place of publication", ["260b"] = "publisher", ["260c"] = "date of publication",
        ["264"] = "imprint", ["264a"] = "place of publication", ["264b"] = "publisher", ["264c"] = "date of publication",
        ["300"] = "physical description", ["300a"] = "extent: pages, volumes", ["300b"] = "illustrations and other details", ["300c"] = "size",
        ["490"] = "series statement", ["500"] = "general note", ["502"] = "dissertation note", ["504"] = "bibliography note", ["505"] = "contents",
        ["520"] = "summary", ["546"] = "language note", ["561"] = "provenance", ["590"] = "a local note", ["856"] = "web address",
    };

    /// <summary>A field in plain words, for its tag and subfield where it is known: a subfield's own name, else the field's, else what a reading or a note of this class says of the tag; null where nothing does.</summary>
    public static string? NameOf(string tag, string? code)
    {
        if (code is { Length: 1 } && FieldNames.TryGetValue(tag + code, out var sub)) return sub;
        if (FieldNames.TryGetValue(tag, out var field)) return field;
        if (Readings.Where(r => r.Reading.From == tag).Select(r => r.What).Distinct(StringComparer.Ordinal).ToList() is { Count: > 0 } read) return string.Join("; or ", read);
        return ForAPerson.TryGetValue(tag, out var person) ? person : NotRead.TryGetValue(tag, out var not) ? not : null;
    }

    /// <summary>The contexts the readings need, as a new project's rules would have them. The matching settings follow those tried on the first library's subject headings.</summary>
    public static IReadOnlyDictionary<string, ContextRuleJson> Contexts => new Dictionary<string, ContextRuleJson>(StringComparer.OrdinalIgnoreCase)
    {
        ["person"] = new([EntityClass.Person], "marc", NamesMakers: true, AssertedField: "identifiers", Label: "person", About: "A person the record names as author, editor or other contributor (MARC 100 and 700)."),
        ["family"] = new([EntityClass.Group], "marc", AssertedField: "identifiers", Label: "family", About: "A family the record names as author or contributor (MARC 100 and 700, first indicator 3)."),
        ["body"] = new([EntityClass.Group], "marc", NamesAgents: true, AssertedField: "identifiers", Label: "body", About: "An organisation the record names as author or contributor (MARC 110 and 710)."),
        ["meeting"] = new([EntityClass.Group, EntityClass.Event], "marc", AssertedField: "identifiers", Label: "meeting or exhibition", About: "A conference, exhibition or other event the record is entered under (MARC 111 and 711)."),
        ["publisher"] = new([EntityClass.Group, EntityClass.Person], "default", NamesAgents: true, Label: "publisher", About: "Who published the item, as the imprint gives it (MARC 260 and 264, subfield b)."),
        ["place"] = new([EntityClass.Place], Qualified: true, Label: "place of publication", About: "Where the item was published, as the imprint gives it (MARC 260 and 264, subfield a; 752)."),
        ["subject"] = new([EntityClass.Type, EntityClass.Person, EntityClass.Group, EntityClass.Place, EntityClass.Event], "marc", Home: "lcsh", ParseDatedOnly: true,
            Parts: new(PartsShape.Compound, "--", Context: "subject:sub", HeadContext: "subject:head"), AssertedField: "identifiers", Label: "subject heading", About: "What the item is about: a subject heading with its subdivisions (MARC 600 to 651)."),
        ["subject:head"] = new([EntityClass.Type, EntityClass.Person, EntityClass.Group, EntityClass.Place, EntityClass.Event], "marc", Home: "lcsh", ParseDatedOnly: true, Label: "subject, main heading", About: "The first part of a subject heading that has subdivisions."),
        ["subject:sub"] = new([EntityClass.Type, EntityClass.Place, EntityClass.Period], Home: "lcsh", Label: "subject subdivision", About: "A later part of a subject heading: a form, a place, a period or a narrower topic."),
        ["genre"] = new([EntityClass.Type], AssertedField: "identifiers", Label: "genre or form", About: "What kind of thing the item is (MARC 655)."),
    };

    /// <summary>
    /// The rules a project of MARC records starts with: the contexts above, one source system, and the forms cataloguing rules
    /// give for "not stated" (AACR2's "s.n." and "s.l.", RDA's phrases), which are conventions of the format's users and no one
    /// library's. Nothing of any one collection: no home place, no trades, no words for bodies, no families.
    /// </summary>
    public static ProjectManifest Manifest() => new()
    {
        Contexts = new Dictionary<string, ContextRuleJson>(Contexts, StringComparer.OrdinalIgnoreCase),
        Systems = new Dictionary<string, SourceSystemJson>(StringComparer.OrdinalIgnoreCase) { ["library"] = new("Library catalogue", "control number (MARC 001)") },
        NotNames = ["s.n.", "s.l.", "publisher not identified", "place of publication not identified"],
    };

    /// <summary>A data field as the profile writes it ("$a Hodgkin, Eliot, $d 1905-1987") taken back into its subfields. A sample may have been cut short; a value that itself holds " $x " is misread.</summary>
    public static List<(char Code, string Text)> Subfields(string written)
    {
        var subs = new List<(char, string)>();
        if (written.Length < 2 || written[0] != '$') return subs;
        int Next(int from)
        {
            for (var i = written.IndexOf(" $", from, StringComparison.Ordinal); i >= 0; i = written.IndexOf(" $", i + 1, StringComparison.Ordinal))
                if (i + 3 < written.Length && written[i + 3] == ' ') return i;
            return -1;
        }
        for (var at = 0; at >= 0 && at + 1 < written.Length;)
        {
            var end = Next(at + 2);
            subs.Add((written[at + 1], (end < 0 ? written[(at + 2)..] : written[(at + 2)..end]).Trim()));
            at = end < 0 ? -1 : end + 1;
        }
        return subs;
    }

    /// <summary>
    /// The names a reading takes from one field. The name's subfields are joined in the record's order with a space, the punctuation
    /// that ISBD puts between elements taken off the end; a subject's subdivisions follow, each after "--".
    /// </summary>
    public static IReadOnlyList<ReadValue> Read(FieldReading reading, IReadOnlyList<(char Code, string Text)> subfields)
    {
        var roles = reading.RoleSubfields is null ? [] : subfields.Where(s => reading.RoleSubfields.Contains(s.Code)).Select(s => Tidy(s.Text)).Where(t => t.Length > 0).Distinct().ToList();
        var identifiers = reading.IdentifierSubfields is null ? [] : subfields.Where(s => reading.IdentifierSubfields.Contains(s.Code)).Select(s => s.Text.TrimEnd('.', ' ')).Where(t => t.Length > 0).Distinct().ToList();
        // a name followed by a title ($t) is a heading for a WORK, and the field's identifier is the work's, not the name's (the first
        // trial, 2026-12-03: six of the fifteen names decided against the record's identifier were these, "Handel ... $t Messiah")
        if (reading.Subfields is not null && !reading.Subfields.Contains('t') && subfields.Any(s => s.Code == 't')) identifiers = [];
        var names = subfields.Where(s => reading.Subfields is null || reading.Subfields.Contains(s.Code)).ToList();
        ReadValue Value(string text)
        {
            var (plain, supplied) = Supplied(text);
            var (inner, phrase) = Within(plain, reading.Around);
            return new ReadValue(inner, supplied is null && phrase is null ? roles : [.. roles, .. new[] { supplied, phrase }.OfType<string>()], identifiers);
        }
        if (reading.Each) return [.. names.Select(s => Tidy(s.Text)).Where(t => t.Length > 0).Select(Value)];
        var name = Tidy(string.Join(' ', names.Select(s => s.Text)));
        if (name.Length == 0) return [];
        if (reading.PartSubfields is null) return [Value(name)];
        if (reading.PartSubfields is not null)
            foreach (var part in subfields.Where(s => reading.PartSubfields.Contains(s.Code)).Select(s => Tidy(s.Text)).Where(t => t.Length > 0)) name += "--" + part;
        return [new ReadValue(name, roles, identifiers)];
    }

    /// <summary>What is said beside a value the cataloguer supplied.</summary>
    public const string SuppliedNote = "supplied by the cataloguer", SuppliedInDoubtNote = "supplied by the cataloguer, in doubt";

    /// <summary>
    /// A value WHOLLY in square brackets is one the cataloguer supplied, not found on the item ("[London]", "[New York?]",
    /// "[The Gilliss Press]": ISBD's convention, kept by AACR2 and by most catalogues not in MARC): the name is what is within, a
    /// question mark at its end is the cataloguer's doubt, and both are said beside the name, not kept in it (the owner,
    /// 2026-12-04; a library's publications had 61 such places and publishers, 18 of them beside the same name unbracketed, and
    /// the first library's export 978 publishers). Brackets round a PART of a value ("Smith, John [1850-1920]") are not this.
    /// From my own knowledge of ISBD's area 4 and its general rule on supplied data; not checked against its text.
    /// </summary>
    public static (string Value, string? Note) Supplied(string value)
    {
        if (value.Length < 3 || value[0] != '[' || value[^1] != ']' || value.AsSpan(1, value.Length - 2).IndexOfAny('[', ']') >= 0) return (value, null);
        var inner = value[1..^1].Trim();
        var doubt = inner.EndsWith('?');
        inner = Tidy(doubt ? inner[..^1] : inner);
        return inner.Length == 0 ? (value, null) : (inner, doubt ? SuppliedInDoubtNote : SuppliedNote);
    }

    /// <summary>
    /// The name within a phrase a catalogue writes round it, and the phrase as a role ("Estate of *" on "Estate of Jane Doe": "Jane
    /// Doe", "estate of"); the value itself and no role when none of the phrases fits. The first phrase that fits is taken, case
    /// ignored; a phrase must leave a name.
    /// </summary>
    public static (string Name, string? Phrase) Within(string value, IReadOnlyList<string>? around)
    {
        foreach (var phrase in around ?? [])
        {
            var star = phrase.IndexOf('*');
            if (star < 0) continue;
            var (before, after) = (phrase[..star], phrase[(star + 1)..]);
            if (value.Length <= before.Length + after.Length || !value.StartsWith(before, StringComparison.OrdinalIgnoreCase) || !value.EndsWith(after, StringComparison.OrdinalIgnoreCase)) continue;
            var inner = Tidy(value[before.Length..(value.Length - after.Length)]);
            if (inner.Length > 0) return (inner, string.Join(' ', (before + " " + after).ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries)));
        }
        return (value, null);
    }

    private static readonly string[] KeepsItsStop = ["Inc.", "Ltd.", "Co.", "Corp.", "Jr.", "Sr.", "Bros.", "etc.", "S.A.", "N.V.", "B.V.", "Dept.", "St.", "Mfg.", "Assn.", "Assoc.", "ca.", "fl.", "b.", "d.", "cent."];

    /// <summary>A value without the punctuation that ends an element in a record (" :", " ;", ",", " /", and the full stop that closes a field), keeping the stop of an initial or an abbreviation.</summary>
    public static string Tidy(string v)
    {
        v = v.Trim();
        while (v.Length > 0 && v[^1] is ',' or ':' or ';' or '/' or '=') v = v[..^1].TrimEnd();
        if (v.EndsWith('.') && !v.EndsWith("..", StringComparison.Ordinal))
        {
            var last = v[(v.LastIndexOf(' ') + 1)..];
            var initial = last.Length == 2 && char.IsUpper(last[0]);
            if (!initial && !KeepsItsStop.Contains(last, StringComparer.OrdinalIgnoreCase) && last.Count(c => c == '.') == 1) v = v[..^1].TrimEnd();
        }
        return string.Join(' ', v.Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }
}

/// <summary>Makes a proposal from a profile: by MARC's rules for a MARC export; for any other, the fields worth a person's (or the helper's) look, with why.</summary>
public static class ExportProposer
{
    public static ExportProposal Propose(ExportProfile profile, int samples = 4)
    {
        var byPath = profile.Fields.ToDictionary(f => f.Path, StringComparer.Ordinal);
        var own = profile.Fields.Where(f => f.EveryRecordItsOwn).Select(f => f.Path).ToList();
        if (profile.Format is ExportProfiler.Marc or ExportProfiler.MarcXml)
        {
            var readings = new List<ProposedReading>();
            foreach (var (reading, what) in MarcKnowledge.Readings)
            {
                if (!byPath.TryGetValue(reading.From, out var f) || reading.Subfields is { } wanted && !f.Subfields.Keys.Any(k => wanted.Contains(k))) continue;
                var fields = f.Indicators.Where(kv => reading.Holds(kv.Key)).Sum(kv => (long)kv.Value);
                if (fields == 0) continue;
                var shown = f.Commonest.Select(c => c.Value).Concat(f.Samples).Distinct()
                    .Select(w => (Written: w, Read: MarcKnowledge.Read(reading, MarcKnowledge.Subfields(w)))).Where(x => x.Read.Count > 0 || !reading.Each).Take(samples).ToList();
                var identified = reading.IdentifierSubfields is null ? 0 : reading.IdentifierSubfields.Max(c => f.Subfields.GetValueOrDefault(c.ToString()));
                readings.Add(new(reading, what, fields, identified, shown));
            }
            var used = readings.Select(r => r.Reading.Context).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var contexts = MarcKnowledge.Contexts.Where(kv => used.Contains(kv.Key.Split(':')[0])).ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.OrdinalIgnoreCase);
            string Seen(FieldProfile f) => $"in {f.Records:N0} records, e.g. {string.Join(" | ", f.Samples.Take(2).Select(s => s.Length > 70 ? s[..70] + "…" : s))}";
            var notes = new List<string>();
            var linked = readings.Where(r => r.WithIdentifier > 0).ToList();
            if (linked.Count > 0) notes.Add($"the records carry identifiers for some names ({string.Join(", ", linked.Select(r => $"{r.Reading.From}: {r.WithIdentifier:N0} of {r.Fields:N0}").Distinct())}): evidence to follow and check, not the end of the matching");
            var read = MarcKnowledge.Readings.Select(r => r.Reading.From).ToHashSet(StringComparer.Ordinal);
            var unknown = profile.Fields.Where(f => f.Path.Length == 3 && f.Path[0] is '1' or '6' or '7' && !read.Contains(f.Path) && !MarcKnowledge.ForAPerson.ContainsKey(f.Path) && !MarcKnowledge.NotRead.ContainsKey(f.Path)
                || f.Path.Length == 3 && f.Path[0] == '9' || f.Path.Length == 3 && f.Path.Contains('9') && f.Path[0] is '6' or '7').Select(f => f.Path).Distinct().ToList();
            return new(profile.Format, byPath.ContainsKey("001") ? "001" : own.FirstOrDefault(), readings, contexts,
                [.. profile.Fields.Where(f => MarcKnowledge.ForAPerson.ContainsKey(f.Path)).Select(f => $"{f.Path}: {MarcKnowledge.ForAPerson[f.Path]}; {Seen(f)}"),
                 .. unknown.Select(p => $"{p}: a field MARC leaves to the library, or one not known here; {Seen(byPath[p])}")],
                [.. profile.Fields.Where(f => MarcKnowledge.NotRead.ContainsKey(f.Path)).Select(f => $"{f.Path}: {MarcKnowledge.NotRead[f.Path]} (in {f.Records:N0} records)")], notes);
        }

        // not MARC: nothing is known of the fields but what the profile counted. The fields whose values look like names, lists or
        // identifiers are set out for a person, or for the helper, to say what each is; nothing is proposed as a reading
        var look = new List<string>();
        foreach (var f in profile.Fields.Where(f => f.Values > 0))
        {
            var why = new List<string>();
            int Share(IReadOnlyDictionary<string, int> d, string k) => (int)(100L * d.GetValueOrDefault(k) / f.Values);
            if (Share(f.Shapes, "a name, surname first") is >= 30 and var n) why.Add($"{n}% written surname first");
            if (Share(f.Shapes, "with a span of years or a life date") is >= 10 and var y) why.Add($"{y}% with life dates");
            if (Share(f.Shapes, "ends with lower-case words in brackets (a role?)") is >= 10 and var r) why.Add($"{r}% end with a role in brackets");
            if (Share(f.Shapes, "with a capitalised word in brackets (a qualifier?)") is >= 5 and var q) why.Add($"{q}% with a qualifier in brackets");
            foreach (var (name, count) in f.Identifiers) why.Add($"{count:N0} carry a {name} identifier");
            foreach (var (mark, count) in f.Separators.Where(kv => kv.Value * 10L >= f.Values)) why.Add($"\"{mark}\" in {100L * count / f.Values}%: a list?");
            if (f.MostInARecord > 1 && why.Count > 0) why.Add($"repeats, up to {f.MostInARecord} in a record");
            if (why.Count > 0) look.Add($"{f.Path}: {string.Join("; ", why)}; {f.Distinct:N0}{(f.DistinctCapped ? "+" : "")} different in {f.Records:N0} records; commonest {string.Join(" | ", f.Commonest.Take(3).Select(c => c.Value.Length > 50 ? c.Value[..50] + "…" : c.Value))}");
        }
        return new(profile.Format, own.FirstOrDefault(p => p.StartsWith('@')) ?? own.FirstOrDefault(), [], new Dictionary<string, ContextRuleJson>(), look, [],
            ["not MARC: no reading is proposed by rule; the fields below look as if they name something, and what each is waits for a person or the helper"]);
    }
}
