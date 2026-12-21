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
/// Written for the one archive system read so far; the field names are that system's.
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
    private static readonly (string Field, Func<LinkedArtNet.Type> Kind, string Heading)[] Prose =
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
    private static readonly HashSet<string> Housekeeping = new(StringComparer.OrdinalIgnoreCase)
    {
        "RecordType", "Creator", "Created", "Modifier", "Modified", "RCN", "CatalogueStatus", "Rules", "CountryCode", "RepositoryCode",
        "MgtSubGroup", "Location", "DescDate", "AccNo", "ConservationPriority",
    };

    private static readonly HashSet<string> Handled = new(StringComparer.OrdinalIgnoreCase) { "RefNo", "AltRefNo", "Title", "Date", "Level", "RecordID", "RelatedNameCode", "URL", "Repository" };

    /// <summary>
    /// The records of the project's OTHER systems (a library's) by their number in capitals, each with the address of its document
    /// and its title: an address in a description that searches a catalogue for one of these numbers is a link to that record,
    /// and is written as one between the two documents. Null: every address is written as a web page.
    /// </summary>
    public IReadOnlyDictionary<string, (string Address, string? Title)>? OtherRecords { get; init; }

    /// <summary>The project's rules for descriptions that are not written (a draft, one not open): a field of the description decides. None, every description is written.</summary>
    public IReadOnlyList<LeaveOut> LeaveOut { get; init; } = [];

    private static readonly System.Text.RegularExpressions.Regex Web = new(@"https?://[^\s""'<>|]+", System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>The order of a reference number among its fellows as text that sorts: each run of digits made six long ("APO/1/000004/000007").</summary>
    public static string SortValue(string refNo) => System.Text.RegularExpressions.Regex.Replace(refNo, "[0-9]+", m => m.Value.PadLeft(6, '0'));

    private readonly TimeSpanParser _dates = new();

    private static string Key(string refNo) => string.Concat(refNo.Select(c => char.IsLetterOrDigit(c) || c is '-' or '.' ? c : '_'));

    public async Task<Report> WriteAsync(string dataset, string identifierBase, string exportPath, string folder, int? limit = null, string? under = null,
        IProgress<string>? progress = null, CancellationToken ct = default)
    {
        var @base = identifierBase.TrimEnd('/') + "/";
        var records = new Dictionary<string, XElement>(StringComparer.OrdinalIgnoreCase);
        var order = new List<string>();
        await foreach (var record in DScribeArchiveCollector.RecordsAsync(exportPath, ct))
            if (First(record, "RefNo") is { } refNo) { if (!records.ContainsKey(refNo)) order.Add(refNo); records[refNo] = record; }

        // what the project leaves out is as if the export did not hold it: it is no document and no level above another
        var leftOutWhole = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var aboveLeftOut = 0;
        if (LeaveOut.Count > 0)
        {
            var gone = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var refNo in order)
                if (Output.LeaveOut.ReasonOf(LeaveOut, field => Values(records[refNo], field)) is { } why)
                {
                    gone.Add(refNo);
                    var reason = why.Length == 0 ? "(no reason given)" : why;
                    leftOutWhole[reason] = leftOutWhole.GetValueOrDefault(reason) + 1;
                }
            // what sits under a description that is left out goes with it (the owner, 2026-12-21, of a catalogued file under a draft)
            foreach (var refNo in order.Where(r => !gone.Contains(r)).ToList())
                for (var cut = refNo.LastIndexOf('/'); cut > 0; cut = refNo.LastIndexOf('/', cut - 1))
                    if (gone.Contains(refNo[..cut])) { aboveLeftOut++; gone.Add(refNo); break; }
            foreach (var refNo in gone) records.Remove(refNo);
            order.RemoveAll(gone.Contains);
        }

        bool IsItem(XElement r) => string.Equals(First(r, "Level"), "Item", StringComparison.OrdinalIgnoreCase);
        string Address(string refNo) => $"{@base}{(IsItem(records[refNo]) ? "archive/item/" : "archive/set/")}{Key(refNo)}";
        string? ParentOf(string refNo)
        {
            for (var cut = refNo.LastIndexOf('/'); cut > 0; cut = refNo.LastIndexOf('/', cut - 1))
                if (records.ContainsKey(refNo[..cut])) return refNo[..cut];
            return null;
        }

        var names = new Dictionary<string, IReadOnlyList<RecordName>>(StringComparer.OrdinalIgnoreCase);
        async Task<IReadOnlyList<RecordName>> Names(string refNo)
        {
            if (names.TryGetValue(refNo, out var had)) return had;
            var decided = (await namesOf(dataset, DScribeArchiveCollector.DescriptionSystem, refNo, ct)).Where(n => n.EntityId is not null && n.Class is not null).ToList();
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
            var level = First(record, "Level") is { } l ? char.ToUpperInvariant(l[0]) + l[1..] : "(no level)";
            levels[level] = levels.GetValueOrDefault(level) + 1;
            var parent = ParentOf(refNo);
            var title = First(record, "Title") ?? refNo;

            LinkedArtEntity doc = item ? new HumanMadeObject() : new Set();
            doc.WithContext().WithId(Address(refNo)).WithLabel(title);
            doc.WithName(title, n => n.AsPrimaryName()); Did("Title");
            doc.WithIdentifier(refNo, i => i.WithClassifiedAs(Aat.LocalNumber).WithName("Reference number", n => n.WithClassifiedAs(Aat.DisplayName))); Did("RefNo");
            foreach (var alt in Values(record, "AltRefNo")) { doc.WithIdentifier(alt, i => i.WithClassifiedAs(Aat.LocalNumber).WithName("Alternative reference number", n => n.WithClassifiedAs(Aat.DisplayName))); Did("AltRefNo"); }
            foreach (var id in Values(record, "RecordID")) { doc.WithIdentifier(id, i => i.AsSystemAssignedNumber()); Did("RecordID"); }
            // its place among its fellows: the reference number as text that sorts (the first converter's way)
            doc.WithIdentifier(SortValue(refNo), i => i.WithClassifiedAs(Aat.SortValue));

            // the addresses it gives: one that looks a record of the project's up by its number is a link to that record's
            // document; any other is a web page about it
            foreach (var address in Values(record, "URL").SelectMany(v => Web.Matches(v).Select(m => m.Value)).Distinct(StringComparer.Ordinal))
            {
                (string Address, string? Title)? other = null;
                if (OtherRecords is not null && Uri.TryCreate(address, UriKind.Absolute, out var parsed))
                    foreach (var value in System.Web.HttpUtility.ParseQueryString(parsed.Query) is var query ? query.AllKeys.SelectMany(k => query.GetValues(k) ?? []) : [])
                        if (OtherRecords.TryGetValue(value.Trim().ToUpperInvariant(), out var found)) { other = found; break; }
                if (other is { } there)
                {
                    var assignment = new AttributeAssignment { Assigned = [new LinguisticObject().WithId(there.Address).WithLabel(there.Title)] };
                    assignment.WithName("Related library record", n => n.WithClassifiedAs(Aat.DisplayName));
                    (doc.AttributedBy ??= []).Add(assignment);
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

            // the level: the model's two terms, and the archive's own word for it
            var levelKey = Key(level.ToLowerInvariant().Replace(' ', '-'));
            var levelType = new LinkedArtNet.Type($"{@base}archive/level/{levelKey}", level);
            // a description that names no level has no word of the archive's to carry: only the model's term
            var named = First(record, "Level") is not null;
            if (named) levelWords[levelKey] = level;
            if (item) { if (named) doc.WithClassifiedAs(levelType); }
            else { doc.WithClassifiedAs(parent is null ? Aat.ArchivalGrouping : Aat.ArchivalSubGrouping); if (named) (doc.ClassifiedAs ??= []).Add(levelType); }
            Did("Level");

            if (parent is null)
            {
                noParent++;
                // the tops are members of one set for the whole archive, named for who keeps it
                if (First(record, "Repository") is { } keeper && doc is Set top)
                {
                    whole ??= keeper;
                    top.MemberOf = [new Set().WithId($"{@base}archive").WithLabel("Archives: " + whole)];
                    Did("Repository");
                }
            }
            else
            {
                var above = new Set().WithId(Address(parent)).WithLabel(First(records[parent], "Title") ?? parent);
                if (doc is Set set) (set.MemberOf ??= []).Add(above); else ((HumanMadeObject)doc).MemberOf = [above];
            }

            // the dates: an item's are its own making; a level's are those of what it holds
            if (First(record, "Date") is { } date)
            {
                Did("Date");
                var span = _dates.Parse(date).TimeSpan;
                if (span is null) { datesNot++; doc.WithStatement(Aat.Note, date, s => s.WithName("Dates", n => n.WithClassifiedAs(Aat.DisplayName))); }
                else
                {
                    datesRead++;
                    span.WithName(date, n => n.WithClassifiedAs(Aat.DisplayName));
                    if (doc is HumanMadeObject made) made.ProducedBy = new Production { TimeSpan = span };
                    else ((Set)doc).MembersExemplifiedBy = [new HumanMadeObject { Label = "What this level holds", ProducedBy = new Production { TimeSpan = span } }];
                }
            }

            foreach (var (field, kind, heading) in Prose)
                foreach (var value in Values(record, field))
                {
                    doc.WithStatement(kind(), value, s => s.WithName(heading, n => n.WithClassifiedAs(Aat.DisplayName)));
                    Did(field);
                }

            // who or what it is about: its own names; else, as a note only, those of the nearest level above that has any
            var allNames = await Names(refNo);
            // who created it (a collection's creator): a link where the name is decided; the name as written stays as a statement
            var makers = allNames.Where(n => n.Field == DScribeArchiveCollector.CreatorField).DistinctBy(n => n.EntityId)
                .Select(n => EntityDocument.Reference(n.EntityId!, n.Class!.Value, n.Label)).OfType<Actor>().ToList();
            if (makers.Count > 0 && doc is Set created) { created.CreatedBy = new Creation { CarriedOutBy = makers }; foreach (var _ in makers) Did("CreatorName, as a link"); }
            var own = allNames.Where(n => n.Field != DScribeArchiveCollector.CreatorField).ToList();
            var pointed = Values(record, "RelatedNameCode").SelectMany(c => c.Split(['|', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)).Distinct(StringComparer.OrdinalIgnoreCase).Count();
            if (pointed > own.Count) Not("RelatedNameCode: a name not decided yet, or not in the authority file", refNo);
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
                foreach (var _ in own) Did("RelatedNameCode");
            }
            else
            {
                for (var up = parent; up is not null; up = ParentOf(up))
                {
                    var theirs = (await Names(up)).Where(n => n.Field != DScribeArchiveCollector.CreatorField).ToList();
                    if (theirs.Count == 0) continue;
                    aboutAbove++;
                    doc.WithStatement(Aat.Note, $"{string.Join("; ", theirs.DistinctBy(n => n.EntityId).Select(n => n.Label ?? n.Raw))} (from {up}, {First(records[up], "Title") ?? up})",
                        s => s.WithName("Names given at a level above this one", n => n.WithClassifiedAs(Aat.DisplayName)));
                    break;
                }
            }

            foreach (var field in record.Elements().Where(e => e.Value.Trim().Length > 0).Select(e => e.Name.LocalName))
            {
                if (Handled.Contains(field) || Prose.Any(p => p.Field.Equals(field, StringComparison.OrdinalIgnoreCase))) continue;
                if (Housekeeping.Contains(field)) leftOut[field] = leftOut.GetValueOrDefault(field) + 1;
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

    private static IEnumerable<string> Values(XElement record, string field) =>
        record.Elements().Where(e => e.Name.LocalName.Equals(field, StringComparison.OrdinalIgnoreCase)).Select(e => e.Value.Trim()).Where(v => v.Length > 0);

    private static string? First(XElement record, string field) => Values(record, field).FirstOrDefault();
}
