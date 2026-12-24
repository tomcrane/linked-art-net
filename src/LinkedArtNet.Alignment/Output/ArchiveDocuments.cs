using System.Xml.Linq;
using LinkedArtNet.Alignment.Import;
using LinkedArtNet.Alignment.Store;
using LinkedArtNet.Dates;
using LinkedArtNet.Serialization;
using LinkedArtNet.Vocabulary;

namespace LinkedArtNet.Alignment.Output;

/// <summary>
/// The descriptions of an ARCHIVE as Linked Art documents, by linked.art/model/archives (read 2026-12-20): the hierarchy is
/// conceptual, every level above an item a <c>Set</c> that is a <c>member_of</c> the level above it, an item a
/// <c>HumanMadeObject</c> that is a member of its file or series. The top level is classified an Archival Grouping, the levels
/// below it Archival SubGroupings; the archive's own word for a level ("Series", "File") is a second classification with an
/// address of the project's (the page gives no term for a level). The dates of a level are the dates of what it holds, so they
/// are said of an exemplar of its members (<c>members_exemplified_by</c>, the page's "range of dates of creation of objects"); an
/// item's are its own production. What the archive says in prose goes as statements, each named with the archive's own heading.
/// A name the record points at in the archive's authority file, once decided, is what a level is <c>about</c>: the export does
/// not say how the name is related, and nothing more is claimed.
/// <para>
/// WHAT AN ITEM INHERITS. An item's own description may be a word ("letter"); who it concerns is said levels above it. The page
/// does not say a member inherits anything. So that nothing is asserted that the archive did not write, an item or level with no
/// name of its own gets a NOTE naming the nearest level above that has names, and those names: text, marked as drawn from above,
/// not an <c>about</c> of its own. This is this tool's choice, to be argued with.
/// </para>
/// <para>
/// WHAT A DESCRIPTION IS is apart from where it is read (<see cref="ArchiveDescription"/>): a reference, the description it is
/// a part of, and its fields by name. HOW AN EXPORT OF ONE MAKE NAMES THEM is an <see cref="ArchiveMake"/>: the first archive
/// system read (its XML export, a record an element of fields, the level above found by cutting the reference), and EAD
/// (read by <see cref="EadReader"/>, which gives each description the one it is part of).
/// </para>
/// </summary>
public sealed class ArchiveOutput(Func<string, string, string, CancellationToken, Task<IReadOnlyList<RecordName>>> namesOf)
{
    public ArchiveOutput(IAlignmentStore store) : this(store.RecordNamesAsync) { }

    public sealed record Report(int Read, int Sets, int Items, IReadOnlyDictionary<string, int> Levels, IReadOnlyDictionary<string, int> Placed,
        IReadOnlyDictionary<string, int> LeftOut, IReadOnlyDictionary<string, (int Count, string Example)> NotPlaced, int NoParent, int AboutOwn, int AboutFromAbove, int DatesRead, int DatesNotRead, int Texts = 0, int Related = 0,
        IReadOnlyDictionary<string, int>? LeftOutWhole = null, int AboveLeftOut = 0)
    {
        /// <summary>Descriptions not written: by a rule of the project's, or because they sit under one a rule leaves out.</summary>
        public int LeftOutCount => (LeftOutWhole?.Values.Sum() ?? 0) + AboveLeftOut;

        public IEnumerable<string> Summary()
        {
            if (LeftOutWhole is { Count: > 0 })
            {
                yield return $"descriptions left out whole by the project's rules: {LeftOutWhole.Values.Sum() + AboveLeftOut:N0}";
                foreach (var (k, v) in LeftOutWhole.OrderByDescending(p => p.Value)) yield return $"  {v,7:N0}  {k}";
                if (AboveLeftOut > 0) yield return $"  {AboveLeftOut,7:N0}  under a description that is left out, and left out with it";
            }
            yield return $"{Read:N0} descriptions read: {Sets:N0} written as sets, {Items:N0} as objects{(Texts > 0 ? $" ({Texts:N0} of them with a document for their text, which is what says who it is about)" : "")}.";
            yield return "  by the archive's level: " + string.Join(", ", Levels.OrderByDescending(l => l.Value).Select(l => $"{l.Key} {l.Value:N0}"));
            yield return $"  {NoParent:N0} with no level above them (the tops, and any whose parent the export does not hold).";
            yield return $"  names: {AboutOwn:N0} descriptions say who or what they are about themselves; {AboutFromAbove:N0} more carry a note of the names of a level above.";
            yield return $"  links to the project's other records (a library's): {Related:N0}.";
            yield return $"  dates: {DatesRead:N0} read as a span of time, {DatesNotRead:N0} kept as written only.";
            yield return "Placed (a field, how many values):";
            foreach (var (k, v) in Placed.OrderByDescending(p => p.Value)) yield return $"  {v,7:N0}  {k}";
            yield return "Left out on purpose (the catalogue's own housekeeping):";
            foreach (var (k, v) in LeftOut.OrderByDescending(p => p.Value)) yield return $"  {v,7:N0}  {k}";
            if (NotPlaced.Count > 0) yield return "NOT placed (in the export, and not in the documents):";
            foreach (var (k, v) in NotPlaced.OrderByDescending(p => p.Value.Count)) yield return $"  {v.Count,7:N0}  {k}   e.g. {v.Example}";
        }
    }

    // a statement for each prose field, named with the archive's own heading (ISAD(G)'s where it has one)
    private static readonly (string Field, Func<LinkedArtNet.Type> Kind, string Heading)[] DScribeProse =
    [
        ("Description", () => Aat.Description, "Scope and content"),
        ("AdminHistory", () => Aat.BiographyStatement, "Administrative or biographical history"),
        ("CustodialHistory", () => Aat.ProvenanceStatement, "Custodial history"),
        ("AcquisitionSource", () => Aat.ProvenanceStatement, "Immediate source of acquisition"),
        ("Extent", () => Aat.DimensionsStatement, "Extent"),
        ("PhysicalDescription", () => Aat.Description, "Physical description"),
        ("AccessConditions", () => Aat.AccessStatement, "Conditions governing access"),
        ("AccessStatus", () => Aat.AccessStatement, "Access status"),
        ("Copyright", () => Aat.RightsStatement, "Copyright"),
        ("Condition", () => Aat.ConditionStatement, "Condition"),
        ("ConditionNote", () => Aat.ConditionStatement, "Condition"),
        ("Arrangement", () => Aat.Note, "System of arrangement"),
        ("Appraisal", () => Aat.Note, "Appraisal"),
        ("Accruals", () => Aat.Note, "Accruals"),
        ("Originals", () => Aat.Note, "Existence and location of originals"),
        ("Copies", () => Aat.Note, "Existence and location of copies"),
        ("RelatedMaterial", () => Aat.Note, "Related material"),
        ("PublnNote", () => Aat.BibliographyStatement, "Publication note"),
        ("ArchNote", () => Aat.Note, "Archivist's note"),
        ("DatingMethod", () => Aat.Note, "How it was dated"),
        ("Language", () => Aat.Note, "Language"),
        // who made or gathered the collection, as the archive wrote the name: a name the tool has not identified, so said in words
        ("CreatorName", () => Aat.ProductionStatement, "Creator"),
    ];

    // the catalogue's housekeeping: who typed the record and when, its codes for itself, where on the shelves
    private static readonly HashSet<string> DScribeHousekeeping = new(StringComparer.OrdinalIgnoreCase)
    {
        "RecordType", "Creator", "Created", "Modifier", "Modified", "RCN", "CatalogueStatus", "Rules", "CountryCode", "RepositoryCode",
        "MgtSubGroup", "Location", "DescDate", "AccNo", "ConservationPriority",
    };

    private static readonly HashSet<string> DScribeHandled = new(StringComparer.OrdinalIgnoreCase) { "RefNo", "AltRefNo", "Title", "Date", "Level", "RecordID", "RelatedNameCode", "URL", "Repository" };

    /// <summary>
    /// How an export of one make names what a description holds: which field is the title, the date, the level; which fields
    /// are prose and under what heading; which are the catalogue's housekeeping; where the level above is found.
    /// </summary>
    /// <param name="Reference">What the reference is called in the report of what was placed.</param>
    /// <param name="DateNormal">The field that gives the date as a machine reads it, where the make has one: read before the date as written.</param>
    /// <param name="Addresses">The field of web addresses, one of which may look a record of the project's up.</param>
    /// <param name="Related">The field of numbers of the project's other records that a description points at.</param>
    /// <param name="Pointed">The fields that hold the names a description points at, each value one name or a list divided by | or a new line: more of them than names decided is said in the report.</param>
    /// <param name="ParentByReference">The level above is the nearest description whose reference is this one's cut at a slash; otherwise it is the one the description itself names.</param>
    /// <param name="ItemMakers">A creator named on an item is who made it; otherwise only a level's creator is linked.</param>
    public sealed record ArchiveMake(string Reference, string Title, string Date, string? DateNormal, string Level, string? Repository, string? AlternativeReference, string? SystemNumber,
        string? Addresses, string? Related, IReadOnlyList<string> Pointed, string Creator, string CreatorPlaced, string NamesPlaced,
        IReadOnlyList<(string Field, Func<LinkedArtNet.Type> Kind, string Heading)> Prose, IReadOnlySet<string> Housekeeping, IReadOnlySet<string> Handled, bool ParentByReference, bool ItemMakers);

    /// <summary>The first archive system read: its export's element names.</summary>
    public static readonly ArchiveMake DScribe = new("RefNo", "Title", "Date", null, "Level", "Repository", "AltRefNo", "RecordID", "URL", null, ["RelatedNameCode"],
        DScribeArchiveCollector.CreatorField, "CreatorName, as a link", "RelatedNameCode", DScribeProse, DScribeHousekeeping, DScribeHandled, ParentByReference: true, ItemMakers: false);

    /// <summary>EAD, by the names <see cref="EadReader"/> gives a description's fields. The headings are ISAD(G)'s.</summary>
    public static readonly ArchiveMake Ead = new("reference", "title", "date", "datenormal", "level", "repository", null, null, null, "related", [EadKnowledge.Names, EadKnowledge.Text],
        EadKnowledge.Creator, "creator, as a link", "names",
        [
            ("abstract", () => Aat.Description, "Abstract"),
            ("scope", () => Aat.Description, "Scope and content"),
            ("bioghist", () => Aat.BiographyStatement, "Administrative or biographical history"),
            ("custodhist", () => Aat.ProvenanceStatement, "Custodial history"),
            ("acqinfo", () => Aat.ProvenanceStatement, "Immediate source of acquisition"),
            ("extent", () => Aat.DimensionsStatement, "Extent"),
            ("accessrestrict", () => Aat.AccessStatement, "Conditions governing access"),
            ("userestrict", () => Aat.RightsStatement, "Conditions governing reproduction"),
            ("arrangement", () => Aat.Note, "System of arrangement"),
            ("relatedmaterial", () => Aat.Note, "Related material"),
            ("container", () => Aat.Note, "Container"),
            ("note", () => Aat.Note, "Note"),
        ],
        new HashSet<string>(StringComparer.OrdinalIgnoreCase),
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "title", "date", "datenormal", "level", "parent", "repository", "related", EadKnowledge.Creator, EadKnowledge.Names, EadKnowledge.Text, "role", "identifiers" },
        ParentByReference: false, ItemMakers: true);

    /// <summary>The source system the descriptions are of, by the name the project has for it: the decided names are asked for under it.</summary>
    public string SourceSystem { get; init; } = DScribeArchiveCollector.DescriptionSystem;

    /// <summary>
    /// The records of the project's OTHER systems (a library's) by their number in capitals, each with the address of its document
    /// and its title: an address in a description that searches a catalogue for one of these numbers is a link to that record,
    /// and is written as one between the two documents. Null: every address is written as a web page.
    /// </summary>
    public IReadOnlyDictionary<string, (string Address, string? Title)>? OtherRecords { get; init; }

    /// <summary>The project's rules for descriptions that are not written (a draft, one not open): a field of the description decides. None, every description is written.</summary>
    public IReadOnlyList<LeaveOut> LeaveOut { get; init; } = [];

    private static readonly global::System.Text.RegularExpressions.Regex Web = new(@"https?://[^\s""'<>|]+", System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>The order of a reference number among its fellows as text that sorts: each run of digits made six long ("APO/1/000004/000007").</summary>
    public static string SortValue(string refNo) => global::System.Text.RegularExpressions.Regex.Replace(refNo, "[0-9]+", m => m.Value.PadLeft(6, '0'));

    private readonly TimeSpanParser _dates = new();

    private static string Key(string refNo) => string.Concat(refNo.Select(c => char.IsLetterOrDigit(c) || c is '-' or '.' ? c : '_'));

    /// <summary>The descriptions of the first archive system's export, in its order: a record with no reference is none.</summary>
    public static async IAsyncEnumerable<ArchiveDescription> OfDScribeAsync(string exportPath, [global::System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        await foreach (var record in DScribeArchiveCollector.RecordsAsync(exportPath, ct))
        {
            var fields = record.Elements().Select(e => new KeyValuePair<string, string>(e.Name.LocalName, e.Value)).ToList();
            if (fields.Where(f => f.Key.Equals("RefNo", StringComparison.OrdinalIgnoreCase)).Select(f => f.Value.Trim()).FirstOrDefault(v => v.Length > 0) is { } refNo)
                yield return new(refNo, fields);
        }
    }

    /// <summary>The descriptions of an EAD file (or a set of them), as <see cref="EadReader"/> reads them: each with the one it is part of.</summary>
    public static IEnumerable<ArchiveDescription> OfEad(string exportPath)
    {
        foreach (var read in EadReader.Records(exportPath))
        {
            var fields = new List<KeyValuePair<string, string>>();
            using (var doc = global::System.Text.Json.JsonDocument.Parse(read.FieldsJson))
                foreach (var field in doc.RootElement.EnumerateObject())
                    foreach (var value in field.Value.EnumerateArray())
                        if (value.GetString() is { } text) fields.Add(new(field.Name, text));
            yield return new(read.Id, fields, fields.Where(f => f.Key == "parent").Select(f => f.Value).FirstOrDefault());
        }
    }

    /// <summary>The descriptions of an export and the make it is of: EAD where the file is EAD, otherwise the first archive system's export.</summary>
    public static async Task<(IReadOnlyList<ArchiveDescription> Descriptions, ArchiveMake Make)> ReadAsync(string exportPath, CancellationToken ct = default)
    {
        if (ExportProfiler.IsEad(exportPath)) return (OfEad(exportPath).ToList(), Ead);
        var read = new List<ArchiveDescription>();
        await foreach (var description in OfDScribeAsync(exportPath, ct)) read.Add(description);
        return (read, DScribe);
    }

    /// <summary>Writes the descriptions of an export: EAD where the file is EAD, otherwise the first archive system's export.</summary>
    public async Task<Report> WriteAsync(string dataset, string identifierBase, string exportPath, string folder, int? limit = null, string? under = null,
        IProgress<string>? progress = null, CancellationToken ct = default)
    {
        var (read, make) = await ReadAsync(exportPath, ct);
        return await WriteAsync(dataset, identifierBase, read, make, folder, limit, under, progress, ct);
    }

    /// <summary>A description that is not written.</summary>
    /// <param name="Rule">The rule that leaves it out, by its place among the rules: the first that holds for it, or for a description beneath one left out, the rule of that one.</param>
    /// <param name="Under">Null where a rule holds for the description itself; otherwise the nearest description above it that a rule leaves out, with which it goes.</param>
    public sealed record LeftOutDescription(string Reference, int Rule, string? Under);

    /// <summary>The descriptions as the writer holds them: each reference once (the last read stands), in the order first met.</summary>
    public static (Dictionary<string, ArchiveDescription> Records, List<string> Order) Once(IEnumerable<ArchiveDescription> descriptions)
    {
        var records = new Dictionary<string, ArchiveDescription>(StringComparer.OrdinalIgnoreCase);
        var order = new List<string>();
        foreach (var record in descriptions) { var refNo = record.Reference; if (!records.ContainsKey(refNo)) order.Add(refNo); records[refNo] = record; }
        return (records, order);
    }

    /// <summary>The levels above a description, the nearest first, as the make finds them: every reference this one's is cut from; or the one it names, and those above that.</summary>
    public static IEnumerable<string> Above(string refNo, IReadOnlyDictionary<string, ArchiveDescription> records, ArchiveMake make)
    {
        if (make.ParentByReference) { for (var cut = refNo.LastIndexOf('/'); cut > 0; cut = refNo.LastIndexOf('/', cut - 1)) yield return refNo[..cut]; yield break; }
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { refNo };
        for (var up = records.GetValueOrDefault(refNo)?.Parent; up is not null && seen.Add(up); up = records.GetValueOrDefault(up)?.Parent) yield return up;
    }

    /// <summary>
    /// WHAT THE PROJECT'S RULES LEAVE OUT, which is what the writer does not write and what a page shows before a rule is
    /// saved: the descriptions a rule holds for, and everything that sits under one of them (the owner, 2026-12-21, of a
    /// catalogued file under a draft). In the order the descriptions were read, those a rule holds for first.
    /// </summary>
    public static IReadOnlyList<LeftOutDescription> LeftOutOf(IReadOnlyDictionary<string, ArchiveDescription> records, IReadOnlyList<string> order, ArchiveMake make, IReadOnlyList<LeaveOut> rules)
    {
        if (rules.Count == 0) return [];
        var byRule = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var left = new List<LeftOutDescription>();
        foreach (var refNo in order)
            if (Output.LeaveOut.FirstOf(rules, field => Values(records[refNo], field)) is { } rule) { byRule[refNo] = rule; left.Add(new(refNo, rule, null)); }
        if (byRule.Count == 0) return left;
        foreach (var refNo in order)
            if (!byRule.ContainsKey(refNo) && Above(refNo, records, make).FirstOrDefault(byRule.ContainsKey) is { } above) left.Add(new(refNo, byRule[above], above));
        return left;
    }

    /// <summary>A field of a description by the heading a person knows it under, where the make gives it one.</summary>
    public static string? HeadingOf(ArchiveMake make, string field)
    {
        bool Is(string? name) => name is not null && name.Equals(field, StringComparison.OrdinalIgnoreCase);
        if (make.Prose.FirstOrDefault(p => Is(p.Field)) is { Heading: { } heading }) return heading;
        return Is(make.Title) ? "Title" : Is(make.Date) ? "Date" : Is(make.DateNormal) ? "Date, as a machine reads it" : Is(make.Level) ? "Level" : Is(make.Repository) ? "Repository"
            : Is(make.AlternativeReference) ? "Alternative reference" : Is(make.Reference) ? "Reference" : null;
    }

    /// <summary>The values a description has of a field, by the field's name in any case, none of them empty.</summary>
    public static IEnumerable<string> ValuesOf(ArchiveDescription record, string field) => Values(record, field);

    /// <summary>Writes descriptions, however they were read, as documents: the names of their fields are the make's.</summary>
    public async Task<Report> WriteAsync(string dataset, string identifierBase, IEnumerable<ArchiveDescription> descriptions, ArchiveMake make, string folder, int? limit = null, string? under = null,
        IProgress<string>? progress = null, CancellationToken ct = default)
    {
        var @base = identifierBase.TrimEnd('/') + "/";
        var (records, order) = Once(descriptions);
        // the level above, as the make finds it. The chain is read from every description read, those left out among them:
        // a description under one that is left out is found by it
        var everyRead = new Dictionary<string, ArchiveDescription>(records, StringComparer.OrdinalIgnoreCase);
        IEnumerable<string> Above(string refNo) => ArchiveOutput.Above(refNo, everyRead, make);

        // what the project leaves out is as if the export did not hold it: it is no document and no level above another
        var leftOutWhole = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var aboveLeftOut = 0;
        if (LeaveOut.Count > 0)
        {
            var gone = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var left in LeftOutOf(records, order, make, LeaveOut))
            {
                gone.Add(left.Reference);
                if (left.Under is not null) { aboveLeftOut++; continue; }
                var why = LeaveOut[left.Rule].Reason;
                var reason = why.Length == 0 ? "(no reason given)" : why;
                leftOutWhole[reason] = leftOutWhole.GetValueOrDefault(reason) + 1;
            }
            foreach (var refNo in gone) records.Remove(refNo);
            order.RemoveAll(gone.Contains);
        }

        bool IsItem(ArchiveDescription r) => ArchiveOutput.IsItem(r, make);
        string Address(string refNo) => AddressOf(@base, refNo, records[refNo], make);
        string? ParentOf(string refNo) => Above(refNo).FirstOrDefault(records.ContainsKey);

        var names = new Dictionary<string, IReadOnlyList<RecordName>>(StringComparer.OrdinalIgnoreCase);
        async Task<IReadOnlyList<RecordName>> Names(string refNo)
        {
            if (names.TryGetValue(refNo, out var had)) return had;
            var decided = (await namesOf(dataset, SourceSystem, refNo, ct)).Where(n => n.EntityId is not null && n.Class is not null).ToList();
            return names[refNo] = decided;
        }

        var levels = new SortedDictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var levelWords = new SortedDictionary<string, string>(StringComparer.Ordinal);
        var placed = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var leftOut = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var notPlaced = new SortedDictionary<string, (int, string)>(StringComparer.Ordinal);
        void Did(string what) => placed[what] = placed.GetValueOrDefault(what) + 1;
        void Not(string what, string example) => notPlaced[what] = notPlaced.TryGetValue(what, out var seen) ? (seen.Item1 + 1, seen.Item2) : (1, example.Length > 80 ? example[..80] : example);
        string? whole = null;
        int read = 0, sets = 0, items = 0, texts = 0, related = 0, noParent = 0, aboutOwn = 0, aboutAbove = 0, datesRead = 0, datesNot = 0;

        foreach (var refNo in order)
        {
            if (under is not null && !(refNo.Equals(under, StringComparison.OrdinalIgnoreCase) || refNo.StartsWith(under + "/", StringComparison.OrdinalIgnoreCase))) continue;
            if (limit is { } most && read >= most) break;
            ct.ThrowIfCancellationRequested();
            read++;
            var record = records[refNo];
            var item = IsItem(record);
            var level = First(record, make.Level) is { } l ? char.ToUpperInvariant(l[0]) + l[1..] : "(no level)";
            levels[level] = levels.GetValueOrDefault(level) + 1;
            var parent = ParentOf(refNo);
            var title = First(record, make.Title) ?? refNo;

            LinkedArtEntity doc = item ? new HumanMadeObject() : new Set();
            doc.WithContext().WithId(Address(refNo)).WithLabel(title);
            doc.WithName(title, n => n.AsPrimaryName()); Did(make.Title);
            doc.WithIdentifier(refNo, i => i.WithClassifiedAs(Aat.LocalNumber).WithName("Reference number", n => n.WithClassifiedAs(Aat.DisplayName))); Did(make.Reference);
            foreach (var alt in make.AlternativeReference is null ? [] : Values(record, make.AlternativeReference)) { doc.WithIdentifier(alt, i => i.WithClassifiedAs(Aat.LocalNumber).WithName("Alternative reference number", n => n.WithClassifiedAs(Aat.DisplayName))); Did(make.AlternativeReference!); }
            foreach (var id in make.SystemNumber is null ? [] : Values(record, make.SystemNumber)) { doc.WithIdentifier(id, i => i.AsSystemAssignedNumber()); Did(make.SystemNumber!); }
            // its place among its fellows: the reference number as text that sorts (the first converter's way)
            doc.WithIdentifier(SortValue(refNo), i => i.WithClassifiedAs(Aat.SortValue));

            // the addresses it gives: one that looks a record of the project's up by its number is a link to that record's
            // document; any other is a web page about it
            foreach (var address in (make.Addresses is null ? [] : Values(record, make.Addresses)).SelectMany(v => Web.Matches(v).Select(m => m.Value)).Distinct(StringComparer.Ordinal))
            {
                (string Address, string? Title)? other = null;
                if (OtherRecords is not null && Uri.TryCreate(address, UriKind.Absolute, out var parsed))
                    foreach (var value in global::System.Web.HttpUtility.ParseQueryString(parsed.Query) is var query ? query.AllKeys.SelectMany(k => query.GetValues(k) ?? []) : [])
                        if (OtherRecords.TryGetValue(value.Trim().ToUpperInvariant(), out var found)) { other = found; break; }
                if (other is { } there)
                {
                    Relate(doc, there);
                    related++; Did("URL (a record of the library's)");
                }
                else
                {
                    var page = new DigitalObject { AccessPoint = [new DigitalObject().WithId(address)] };
                    page.WithClassifiedAs(Aat.WebPage);
                    (doc.SubjectOf ??= []).Add(new LinguisticObject { DigitallyCarriedBy = [page] });
                    Did("URL (a web page)");
                }
            }

            // the numbers it gives of the project's other records: each one that is such a record's is a link to that record's document
            if (make.Related is not null && OtherRecords is not null)
                foreach (var number in Values(record, make.Related).Distinct(StringComparer.OrdinalIgnoreCase))
                    if (OtherRecords.TryGetValue(number.ToUpperInvariant(), out var there)) { Relate(doc, there); related++; Did(make.Related + " (a record of the library's)"); }

            // the level: the model's two terms, and the archive's own word for it
            var levelKey = Key(level.ToLowerInvariant().Replace(' ', '-'));
            var levelType = new LinkedArtNet.Type($"{@base}archive/level/{levelKey}", level);
            // a description that names no level has no word of the archive's to carry: only the model's term
            var named = First(record, make.Level) is not null;
            if (named) levelWords[levelKey] = level;
            if (item) { if (named) doc.WithClassifiedAs(levelType); }
            else { doc.WithClassifiedAs(parent is null ? Aat.ArchivalGrouping : Aat.ArchivalSubGrouping); if (named) (doc.ClassifiedAs ??= []).Add(levelType); }
            Did("Level");

            if (parent is null)
            {
                noParent++;
                // the tops are members of one set for the whole archive, named for who keeps it
                if (make.Repository is not null && First(record, make.Repository) is { } keeper && doc is Set top)
                {
                    whole ??= keeper;
                    top.MemberOf = [new Set().WithId($"{@base}archive").WithLabel("Archives: " + whole)];
                    Did(make.Repository);
                }
            }
            else
            {
                var above = new Set().WithId(Address(parent)).WithLabel(First(records[parent], make.Title) ?? parent);
                if (doc is Set set) (set.MemberOf ??= []).Add(above); else ((HumanMadeObject)doc).MemberOf = [above];
            }

            // the dates: an item's are its own making; a level's are those of what it holds
            if (First(record, make.Date) is { } date)
            {
                Did(make.Date);
                // the date as a machine reads it, where the description gives one, before the date as written
                var span = (make.DateNormal is not null && First(record, make.DateNormal) is { } normal ? Normal(normal) : null) ?? _dates.Parse(date).TimeSpan;
                if (span is null) { datesNot++; doc.WithStatement(Aat.Note, date, s => s.WithName("Dates", n => n.WithClassifiedAs(Aat.DisplayName))); }
                else
                {
                    datesRead++;
                    span.WithName(date, n => n.WithClassifiedAs(Aat.DisplayName));
                    if (doc is HumanMadeObject made) made.ProducedBy = new Production { TimeSpan = span };
                    else ((Set)doc).MembersExemplifiedBy = [new HumanMadeObject { Label = "What this level holds", ProducedBy = new Production { TimeSpan = span } }];
                }
            }

            foreach (var (field, kind, heading) in make.Prose)
                foreach (var value in Values(record, field))
                {
                    doc.WithStatement(kind(), value, s => s.WithName(heading, n => n.WithClassifiedAs(Aat.DisplayName)));
                    Did(field);
                }

            // who or what it is about: its own names; else, as a note only, those of the nearest level above that has any
            var allNames = await Names(refNo);
            // who created it (a collection's creator): a link where the name is decided; the name as written stays as a statement
            var makers = allNames.Where(n => n.Field == make.Creator).DistinctBy(n => n.EntityId)
                .Select(n => EntityDocument.Reference(n.EntityId!, n.Class!.Value, n.Label)).OfType<Actor>().ToList();
            if (makers.Count > 0 && doc is Set created) { created.CreatedBy = new Creation { CarriedOutBy = makers }; foreach (var _ in makers) Did(make.CreatorPlaced); }
            else if (makers.Count > 0 && make.ItemMakers && doc is HumanMadeObject madeBy) { (madeBy.ProducedBy ??= new Production()).CarriedOutBy = makers; foreach (var _ in makers) Did(make.CreatorPlaced); }
            var own = allNames.Where(n => n.Field != make.Creator).ToList();
            var pointed = make.Pointed.SelectMany(f => Values(record, f)).SelectMany(c => c.Split(['|', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)).Distinct(StringComparer.OrdinalIgnoreCase).Count();
            if (pointed > own.Count) Not($"{make.NamesPlaced}: a name not decided yet, or not in the authority file", refNo);
            if (own.Count > 0)
            {
                aboutOwn++;
                var about = own.DistinctBy(n => n.EntityId).Select(n => (LinkedArtObject)EntityDocument.Reference(n.EntityId!, n.Class!.Value, n.Label)).ToList();
                if (doc is Set set) set.About = about;
                else
                {
                    // an object is not about anything: what it carries is. An object's document only points at what it carries, so
                    // the item's text is a document of its own, written for this alone: its title and who it is about
                    var text = new LinguisticObject().WithContext().WithId($"{@base}archive/text/{Key(refNo)}").WithLabel(title);
                    text.WithName(title, n => n.AsPrimaryName());
                    text.About = about;
                    await WriteAsync(folder, "archive/text/" + Key(refNo), text, ct);
                    texts++;
                    ((HumanMadeObject)doc).Carries = [new LinguisticObject().WithId(text.Id).WithLabel(title)];
                }
                foreach (var _ in own) Did(make.NamesPlaced);
            }
            else
            {
                for (var up = parent; up is not null; up = ParentOf(up))
                {
                    var theirs = (await Names(up)).Where(n => n.Field != make.Creator).ToList();
                    if (theirs.Count == 0) continue;
                    aboutAbove++;
                    doc.WithStatement(Aat.Note, $"{string.Join("; ", theirs.DistinctBy(n => n.EntityId).Select(n => n.Label ?? n.Raw))} (from {up}, {First(records[up], make.Title) ?? up})",
                        s => s.WithName("Names given at a level above this one", n => n.WithClassifiedAs(Aat.DisplayName)));
                    break;
                }
            }

            foreach (var field in record.Fields.Where(e => e.Value.Trim().Length > 0).Select(e => e.Key))
            {
                if (make.Handled.Contains(field) || make.Prose.Any(p => p.Field.Equals(field, StringComparison.OrdinalIgnoreCase))) continue;
                if (make.Housekeeping.Contains(field)) leftOut[field] = leftOut.GetValueOrDefault(field) + 1;
                else Not(field, $"{refNo}: {First(record, field)}");
            }

            await WriteAsync(folder, (item ? "archive/item/" : "archive/set/") + Key(refNo), doc, ct);
            if (item) items++; else sets++;
            if (read % 2000 == 0) progress?.Report($"{read:N0} descriptions written");
        }
        // each level's own word is a Type at an address of the project's: it has a document, so that the address leads somewhere
        // and everything of that level can be found from it
        foreach (var (key, word) in levelWords)
        {
            var type = new LinkedArtNet.Type($"{@base}archive/level/{key}", word).WithContext();
            type.WithName(word, n => n.AsPrimaryName());
            type.WithStatement(Aat.Description, "A level of description, as the catalogue of this archive names it.");
            await WriteAsync(folder, "archive/level/" + key, type, ct);
        }
        if (whole is not null && under is null)
        {
            var all = new Set().WithContext().WithId($"{@base}archive").WithLabel("Archives: " + whole);
            all.WithName("Archives: " + whole, n => n.AsPrimaryName());
            all.WithClassifiedAs(Aat.Collection);
            await WriteAsync(folder, "archive", all, ct);
        }
        return new(read, sets, items, levels, placed, leftOut, notPlaced, noParent, aboutOwn, aboutAbove, datesRead, datesNot, texts, related, leftOutWhole, aboveLeftOut);
    }

    private static async Task WriteAsync(string folder, string relative, LinkedArtObject doc, CancellationToken ct)
    {
        var path = Path.Combine(folder, relative.Replace('/', Path.DirectorySeparatorChar) + ".json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(path, LinkedArtJson.Serialize(doc), ct);
    }

    private static IEnumerable<string> Values(ArchiveDescription record, string field) =>
        record.Fields.Where(e => e.Key.Equals(field, StringComparison.OrdinalIgnoreCase)).Select(e => e.Value.Trim()).Where(v => v.Length > 0);

    private static string? First(ArchiveDescription record, string field) => Values(record, field).FirstOrDefault();

    private static void Relate(LinkedArtEntity doc, (string Address, string? Title) there) =>
        Relate(doc, new LinguisticObject().WithId(there.Address).WithLabel(there.Title), "Related library record");

    /// <summary>
    /// One document related to another of the project's, with no more said than that they are: an assignment that names the
    /// other, under a display name ("Related library record" of an archive's description; "Related record" of a record
    /// whose field gave the other's number).
    /// </summary>
    internal static void Relate(LinkedArtEntity doc, LinkedArtObject there, string name)
    {
        var assignment = new AttributeAssignment { Assigned = [there] };
        assignment.WithName(name, n => n.WithClassifiedAs(Aat.DisplayName));
        (doc.AttributedBy ??= []).Add(assignment);
    }

    /// <summary>Whether a description is an item (a thing), not a level that holds others: by the make's field for the level.</summary>
    public static bool IsItem(ArchiveDescription record, ArchiveMake make) => string.Equals(First(record, make.Level), "Item", StringComparison.OrdinalIgnoreCase);

    /// <summary>The address of a description's document below the project's (which ends "/"): an item's among the items, any other level's among the sets, by its reference.</summary>
    public static string AddressOf(string @base, string refNo, ArchiveDescription record, ArchiveMake make) => $"{@base}{(IsItem(record, make) ? "archive/item/" : "archive/set/")}{Key(refNo)}";

    /// <summary>
    /// WHERE EACH DESCRIPTION OF AN ARCHIVE IS WRITTEN, found from the descriptions alone and nothing written: by reference in
    /// capitals, the address of its document, its title, and whether it is a set or a thing. What the project's rules leave
    /// out (<see cref="LeftOutOf"/>) is not among them: it has no document. For whoever links another record to a description.
    /// </summary>
    public static Dictionary<string, LinkTarget> Addresses(string identifierBase, IEnumerable<ArchiveDescription> descriptions, ArchiveMake make, IReadOnlyList<LeaveOut> leaveOut)
    {
        var @base = identifierBase.TrimEnd('/') + "/";
        var (records, order) = Once(descriptions);
        var gone = LeftOutOf(records, order, make, leaveOut).Select(l => l.Reference).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var found = new Dictionary<string, LinkTarget>(StringComparer.Ordinal);
        foreach (var refNo in order.Where(r => !gone.Contains(r)))
            found[refNo.ToUpperInvariant()] = new(AddressOf(@base, refNo, records[refNo], make), First(records[refNo], make.Title) ?? refNo, IsItem(records[refNo], make) ? LinkTarget.Thing : LinkTarget.Set);
        return found;
    }

    private static readonly global::System.Text.RegularExpressions.Regex IsoDate = new(@"^(?<y>\d{4})(-(?<m>\d{2})(-(?<d>\d{2}))?)?$", global::System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>
    /// A date as a machine reads it (ISO 8601: a year, a month or a day, or two of them with a slash between) as a span of time:
    /// from the start of the first to the end of the last. Null for anything else, and the date as written is read instead.
    /// </summary>
    public static LinkedArtTimeSpan? Normal(string normal)
    {
        static LinkedArtTimeSpan? One(string text)
        {
            if (IsoDate.Match(text.Trim()) is not { Success: true } m) return null;
            var year = long.Parse(m.Groups["y"].Value, global::System.Globalization.CultureInfo.InvariantCulture);
            int? month = m.Groups["m"].Success ? int.Parse(m.Groups["m"].Value, global::System.Globalization.CultureInfo.InvariantCulture) : null;
            int? day = m.Groups["d"].Success ? int.Parse(m.Groups["d"].Value, global::System.Globalization.CultureInfo.InvariantCulture) : null;
            if (month is < 1 or > 12 || (day is { } d && (d < 1 || d > DateTime.DaysInMonth((int)Math.Clamp(year, 1, 9999), month!.Value)))) return null;
            return day is not null ? LinkedArtTimeSpan.FromDay(year, month!.Value, day.Value) : month is not null ? LinkedArtTimeSpan.FromMonth(year, month.Value) : LinkedArtTimeSpan.FromYear(year);
        }
        var parts = normal.Split('/');
        if (parts.Length == 1) return One(parts[0]);
        if (parts.Length != 2 || One(parts[0]) is not { } from || One(parts[1]) is not { } to) return null;
        var span = new LinkedArtTimeSpan { BeginOfTheBegin = from.BeginOfTheBegin, EndOfTheEnd = to.EndOfTheEnd };
        return span.IsOrdered() ? span : null;
    }
}

/// <summary>
/// A description of an archive, whatever export it was read from: its reference, its fields by the names its make of export
/// gives them (a field may be there more than once), and the reference of the description it is a part of where the export
/// says so itself.
/// </summary>
public sealed record ArchiveDescription(string Reference, IReadOnlyList<KeyValuePair<string, string>> Fields, string? Parent = null);

/// <summary>
/// A record of the project that another record's field may give the number of: where its document is, its title, and what
/// kind of document that is (a library's record is a text; an archive's description a set, or a thing where it is an item).
/// </summary>
public sealed record LinkTarget(string Address, string? Title, string Type = LinkTarget.Text)
{
    public const string Text = "LinguisticObject", Set = "Set", Thing = "HumanMadeObject";

    /// <summary>The record as another document points at it: its address and title, as the kind of thing it is.</summary>
    public LinkedArtObject Reference() => Type switch
    {
        Set => new Set().WithId(Address).WithLabel(Title),
        Thing => new HumanMadeObject().WithId(Address).WithLabel(Title),
        _ => new LinguisticObject().WithId(Address).WithLabel(Title),
    };
}
