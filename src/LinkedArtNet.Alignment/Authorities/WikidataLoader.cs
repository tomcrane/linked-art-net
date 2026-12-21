using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using LinkedArtNet.Alignment.Store;

namespace LinkedArtNet.Alignment.Authorities;

/// <param name="ClassesResolved">Instance-of classes the table did not list that the subclass walk resolved to a type, and the records typed by them.</param>
public sealed record WikidataLoadResult(long TriplesRead, long ItemsSeen, int Records, long SitelinkRows, TimeSpan Elapsed, int ClassesResolved = 0, int RecordsTyped = 0);

/// <summary>
/// A local extract of Wikidata as the <c>wikidata</c> index, from the "truthy" N-Triples dump
/// (<c>dumps.wikimedia.org/wikidatawiki/entities/latest-truthy.nt.gz</c>, about 72 GB gzipped, CC0) read in one pass: the
/// dump lists each item's statements together, so items are read one at a time and nothing is staged. An item is kept when it
/// carries one of the identifiers the other indexes use: VIAF (P214), Library of Congress (P244), ULAN (P245), TGN (P1667),
/// AAT (P1014) or GND (P227). Its English labels and aliases (and the language-neutral <c>mul</c> ones) are the labels, the
/// identifiers become <c>sameAs</c> links in the other indexes' URI forms, birth and death (P569, P570), inception and
/// dissolution (P571, P576) or the work period (P2031, P2032, as working dates) the lifespan, and the class comes from
/// <c>instance of</c> (P31) through a table of Wikidata classes, or failing that through the dump's own <c>subclass of</c>
/// (P279) edges, gathered for every item during the pass and walked upwards from each unlisted class to the nearest listed
/// one when the pass is done (a commune of France is a human settlement is a geographic location, so a place). The record's data keeps the description, the
/// instance-of ids and the identifiers. Prominence comes from a second file, the sitelinks table
/// (<c>wikidatawiki-latest-wb_items_per_site.sql.gz</c>, a MySQL dump): the number of Wikipedia and sister-project pages an
/// item has is written into each kept record's data as <c>sitelinks</c>.
/// </summary>
/// <remarks>
/// Shapes checked against the dump on 2026-10-23: subjects <c>http://www.wikidata.org/entity/Q31</c>, predicates
/// <c>http://www.wikidata.org/prop/direct/P214</c>, labels <c>rdfs:label</c> with language tags, aliases <c>skos:altLabel</c>,
/// descriptions <c>schema:description</c>, dates as <c>xsd:dateTime</c> literals ("1952-03-11T00:00:00Z"; a year-precision date is
/// written as 1 January, so only the year is read). The truthy dump does not carry sitelinks, hence the second file. The class
/// table is the assistant's own list of common Wikidata classes, not a sourced mapping. Credit: Wikidata (CC0).
/// </remarks>
public sealed partial class WikidataLoader(PostgresAlignmentStore store)
{
    public const string Source = "wikidata";
    private const string Entity = "http://www.wikidata.org/entity/";
    private const string Direct = "http://www.wikidata.org/prop/direct/";
    private const string Label = "http://www.w3.org/2000/01/rdf-schema#label";
    private const string AltLabel = "http://www.w3.org/2004/02/skos/core#altLabel";
    private const string DescriptionPredicate = "http://schema.org/description";

    /// <summary>The identifier properties that make an item worth keeping, with the key the record's data uses and the URI form the other indexes use.</summary>
    private static readonly Dictionary<string, (string Key, Func<string, string> Uri)> Identifiers = new(StringComparer.Ordinal)
    {
        ["P214"] = ("viaf", id => AuthorityUris.Viaf + id),
        ["P244"] = ("loc", AuthorityUris.Loc),
        ["P245"] = ("ulan", id => AuthorityUris.Ulan + id),
        ["P1667"] = ("tgn", id => AuthorityUris.Tgn + id),
        ["P1014"] = ("aat", id => AuthorityUris.Aat + id),
        ["P227"] = ("gnd", id => AuthorityUris.Gnd + id),
    };

    /// <summary>Common Wikidata classes and the entity class each means here. The assistant's own list (2026-10-23), not a sourced mapping; an item of any other class is kept untyped.</summary>
    private static readonly Dictionary<string, string> Classes = new(StringComparer.Ordinal)
    {
        ["Q5"] = nameof(EntityClass.Person),
        // bodies
        ["Q43229"] = nameof(EntityClass.Group), ["Q4830453"] = nameof(EntityClass.Group), ["Q783794"] = nameof(EntityClass.Group), ["Q3918"] = nameof(EntityClass.Group),
        ["Q33506"] = nameof(EntityClass.Group), ["Q207694"] = nameof(EntityClass.Group), ["Q2085381"] = nameof(EntityClass.Group), ["Q1320047"] = nameof(EntityClass.Group),
        ["Q7075"] = nameof(EntityClass.Group), ["Q166118"] = nameof(EntityClass.Group), ["Q31855"] = nameof(EntityClass.Group), ["Q484652"] = nameof(EntityClass.Group),
        ["Q163740"] = nameof(EntityClass.Group), ["Q1664720"] = nameof(EntityClass.Group), ["Q2385804"] = nameof(EntityClass.Group), ["Q215380"] = nameof(EntityClass.Group),
        ["Q327333"] = nameof(EntityClass.Group), ["Q2659904"] = nameof(EntityClass.Group), ["Q5341295"] = nameof(EntityClass.Group), ["Q16917"] = nameof(EntityClass.Group),
        ["Q11032"] = nameof(EntityClass.Group), ["Q41298"] = nameof(EntityClass.Group), ["Q1030034"] = nameof(EntityClass.Group), ["Q9826"] = nameof(EntityClass.Group),
        ["Q875538"] = nameof(EntityClass.Group), ["Q3914"] = nameof(EntityClass.Group), ["Q1371037"] = nameof(EntityClass.Group), ["Q2061186"] = nameof(EntityClass.Group),
        ["Q157031"] = nameof(EntityClass.Group), ["Q1416636"] = nameof(EntityClass.Group), ["Q4438121"] = nameof(EntityClass.Group), ["Q24354"] = nameof(EntityClass.Group),
        ["Q8436"] = nameof(EntityClass.Group), ["Q10648343"] = nameof(EntityClass.Group), ["Q17149090"] = nameof(EntityClass.Group), ["Q4504495"] = nameof(EntityClass.Group),
        // places
        ["Q515"] = nameof(EntityClass.Place), ["Q486972"] = nameof(EntityClass.Place), ["Q3957"] = nameof(EntityClass.Place), ["Q532"] = nameof(EntityClass.Place),
        ["Q6256"] = nameof(EntityClass.Place), ["Q3624078"] = nameof(EntityClass.Place), ["Q5107"] = nameof(EntityClass.Place), ["Q35657"] = nameof(EntityClass.Place),
        ["Q1549591"] = nameof(EntityClass.Place), ["Q7930989"] = nameof(EntityClass.Place), ["Q123705"] = nameof(EntityClass.Place), ["Q15284"] = nameof(EntityClass.Place),
        ["Q28575"] = nameof(EntityClass.Place), ["Q180673"] = nameof(EntityClass.Place), ["Q1136601"] = nameof(EntityClass.Place), ["Q211690"] = nameof(EntityClass.Place),
        ["Q4022"] = nameof(EntityClass.Place), ["Q8502"] = nameof(EntityClass.Place), ["Q23442"] = nameof(EntityClass.Place), ["Q39594"] = nameof(EntityClass.Place),
        ["Q5119"] = nameof(EntityClass.Place), ["Q1093829"] = nameof(EntityClass.Place), ["Q498162"] = nameof(EntityClass.Place), ["Q82794"] = nameof(EntityClass.Place),
        ["Q56061"] = nameof(EntityClass.Place), ["Q15642541"] = nameof(EntityClass.Place), ["Q1637706"] = nameof(EntityClass.Place), ["Q3024240"] = nameof(EntityClass.Place),
        ["Q2039348"] = nameof(EntityClass.Place), ["Q179049"] = nameof(EntityClass.Place), ["Q2514025"] = nameof(EntityClass.Place), ["Q1763214"] = nameof(EntityClass.Place),
        ["Q41176"] = nameof(EntityClass.Place), ["Q16970"] = nameof(EntityClass.Place), ["Q23413"] = nameof(EntityClass.Place), ["Q16560"] = nameof(EntityClass.Place),
        ["Q1802963"] = nameof(EntityClass.Place), ["Q35112127"] = nameof(EntityClass.Place), ["Q3947"] = nameof(EntityClass.Place), ["Q1497364"] = nameof(EntityClass.Place),
        ["Q22698"] = nameof(EntityClass.Place), ["Q570116"] = nameof(EntityClass.Place), ["Q24398318"] = nameof(EntityClass.Place), ["Q2977"] = nameof(EntityClass.Place),
        ["Q44613"] = nameof(EntityClass.Place), ["Q160742"] = nameof(EntityClass.Place), ["Q1021645"] = nameof(EntityClass.Place), ["Q207320"] = nameof(EntityClass.Place),
        // events
        ["Q1190554"] = nameof(EntityClass.Event), ["Q198"] = nameof(EntityClass.Event), ["Q178561"] = nameof(EntityClass.Event), ["Q1656682"] = nameof(EntityClass.Event),
        ["Q464980"] = nameof(EntityClass.Event), ["Q667276"] = nameof(EntityClass.Event), ["Q2761147"] = nameof(EntityClass.Event), ["Q1072427"] = nameof(EntityClass.Event),
        // concepts
        ["Q968159"] = nameof(EntityClass.Type), ["Q1792644"] = nameof(EntityClass.Type), ["Q11862829"] = nameof(EntityClass.Type), ["Q2198855"] = nameof(EntityClass.Type),
        ["Q1047113"] = nameof(EntityClass.Type), ["Q735"] = nameof(EntityClass.Type), ["Q15621286"] = nameof(EntityClass.Type), ["Q28640"] = nameof(EntityClass.Type),
        // the forty most frequent classes among the 519,152 records the first full load (2026-10-23) left untyped, named through the
        // Wikidata API (wbgetentities) that day; the long tail of settlement types in particular. Works (literary work Q7725634, written
        // work Q47461344, musical work Q105543609, film Q11424, dramatico-musical work Q58483083), taxon (Q16521) and ethnic group
        // (Q41710) are left untyped on purpose: none is a class the reconciler aligns
        ["Q253019"] = nameof(EntityClass.Place), ["Q484170"] = nameof(EntityClass.Place), ["Q116457956"] = nameof(EntityClass.Place), ["Q1529096"] = nameof(EntityClass.Place),
        ["Q747074"] = nameof(EntityClass.Place), ["Q17051044"] = nameof(EntityClass.Place), ["Q17343829"] = nameof(EntityClass.Place), ["Q23397"] = nameof(EntityClass.Place),
        ["Q2074737"] = nameof(EntityClass.Place), ["Q3558970"] = nameof(EntityClass.Place), ["Q15127012"] = nameof(EntityClass.Place), ["Q839954"] = nameof(EntityClass.Place),
        ["Q47521"] = nameof(EntityClass.Place), ["Q46831"] = nameof(EntityClass.Place), ["Q667509"] = nameof(EntityClass.Place), ["Q124714"] = nameof(EntityClass.Place),
        ["Q18663566"] = nameof(EntityClass.Place), ["Q820477"] = nameof(EntityClass.Place), ["Q70208"] = nameof(EntityClass.Place), ["Q39816"] = nameof(EntityClass.Place),
        ["Q3257686"] = nameof(EntityClass.Place), ["Q751876"] = nameof(EntityClass.Place),
        ["Q7278"] = nameof(EntityClass.Group), ["Q180958"] = nameof(EntityClass.Group), ["Q476028"] = nameof(EntityClass.Group), ["Q847017"] = nameof(EntityClass.Group),
        ["Q48204"] = nameof(EntityClass.Group), ["Q6881511"] = nameof(EntityClass.Group), ["Q955824"] = nameof(EntityClass.Group), ["Q47258130"] = nameof(EntityClass.Group),
        ["Q2020153"] = nameof(EntityClass.Event),
        ["Q34770"] = nameof(EntityClass.Language), ["Q1288568"] = nameof(EntityClass.Language),
        // the second forty (the same day, after the first were applied): more settlement types, landforms and waterways, buildings (a
        // building is a place here, as the project's houses and abbeys are), bands, choirs, unions, schools and societies; the
        // chemical-entity metaclass (Q113145171) gives the first Material records
        ["Q1134686"] = nameof(EntityClass.Place), ["Q12284"] = nameof(EntityClass.Place), ["Q5153359"] = nameof(EntityClass.Place), ["Q42744322"] = nameof(EntityClass.Place),
        ["Q3055118"] = nameof(EntityClass.Place), ["Q54050"] = nameof(EntityClass.Place), ["Q79007"] = nameof(EntityClass.Place), ["Q3184121"] = nameof(EntityClass.Place),
        ["Q131681"] = nameof(EntityClass.Place), ["Q473972"] = nameof(EntityClass.Place), ["Q102496"] = nameof(EntityClass.Place), ["Q6784672"] = nameof(EntityClass.Place),
        ["Q11755880"] = nameof(EntityClass.Place), ["Q811979"] = nameof(EntityClass.Place), ["Q317557"] = nameof(EntityClass.Place),
        ["Q56351315"] = nameof(EntityClass.Group), ["Q13417114"] = nameof(EntityClass.Group), ["Q15911314"] = nameof(EntityClass.Group), ["Q748019"] = nameof(EntityClass.Group),
        ["Q483242"] = nameof(EntityClass.Group), ["Q2088357"] = nameof(EntityClass.Group), ["Q1762059"] = nameof(EntityClass.Group), ["Q18127"] = nameof(EntityClass.Group),
        ["Q176799"] = nameof(EntityClass.Group), ["Q178790"] = nameof(EntityClass.Group), ["Q18706073"] = nameof(EntityClass.Group), ["Q14350"] = nameof(EntityClass.Group),
        ["Q5741069"] = nameof(EntityClass.Group), ["Q9212979"] = nameof(EntityClass.Group), ["Q4671277"] = nameof(EntityClass.Group), ["Q131186"] = nameof(EntityClass.Group),
        ["Q113145171"] = nameof(EntityClass.Material),
        // roots for the subclass walk (ResolveClasses), the assistant's choice of Wikidata's top classes for each type
        ["Q2221906"] = nameof(EntityClass.Place), ["Q618123"] = nameof(EntityClass.Place), ["Q17376908"] = nameof(EntityClass.Language),
        ["Q214609"] = nameof(EntityClass.Material), ["Q11514315"] = nameof(EntityClass.Period),
    };

    /// <summary>
    /// WHAT AN ITEM IS SAID TO BE OR DO (the owner, 2026-12-19 and 21: more to go on at the desk than a name, dates and a line of
    /// description): the statements whose value is another item, by the word the record's data keeps them under. The assistant's
    /// own choice of Wikidata's properties (2026-12-21), for people, bodies and places.
    /// </summary>
    internal static readonly string[] FactKeys =
        ["occupation", "field", "employer", "bornIn", "diedIn", "workedIn", "citizenOf", "memberOf", "educatedAt", "movement", "notableWork",
         "seat", "country", "within", "parent", "replaces", "replacedBy", "industry", "foundedBy", "genre"];

    private static readonly Dictionary<string, byte> FactProperties = new(StringComparer.Ordinal)
    {
        ["P106"] = 0, ["P101"] = 1, ["P108"] = 2, ["P19"] = 3, ["P20"] = 4, ["P937"] = 5, ["P27"] = 6, ["P463"] = 7, ["P69"] = 8, ["P135"] = 9, ["P800"] = 10,
        ["P159"] = 11, ["P17"] = 12, ["P131"] = 13, ["P749"] = 14, ["P1365"] = 15, ["P1366"] = 16, ["P452"] = 17, ["P112"] = 18, ["P136"] = 19,
    };

    /// <summary>How many values of one fact a record keeps: a person of twenty occupations is told by the first few.</summary>
    private const int FactsOfOneKind = 8;

    /// <summary>
    /// The English label of every item of the dump, held while it is read: a label asked for may be of an item that comes after the
    /// one that names it, so none can be looked up until the pass is done. Bytes in large blocks and an offset for each item's
    /// number; a label longer than forty characters is cut (a paper's title is not a label anyone here asks for).
    /// </summary>
    internal sealed class LabelStore
    {
        private const int Block = 1 << 28;
        private long[] _at = new long[150_000_000];
        private readonly List<byte[]> _blocks = [new byte[Block]];
        private int _used;
        public long Held { get; private set; }

        public void Put(long q, string label)
        {
            if (q < 0 || label.Length == 0) return;
            if (q >= _at.Length) Array.Resize(ref _at, (int)Math.Min(int.MaxValue - 64, Math.Max(q + 1, _at.Length + 50_000_000L)));
            if (q >= _at.Length) return;
            var cut = label.Length > 40 ? label[..40] : label;
            var bytes = System.Text.Encoding.UTF8.GetBytes(cut);
            if (bytes.Length > 250) return;
            if (_used + bytes.Length + 1 > Block) { _blocks.Add(new byte[Block]); _used = 0; }
            var block = _blocks[^1];
            block[_used] = (byte)bytes.Length;
            bytes.CopyTo(block, _used + 1);
            _at[q] = ((long)(_blocks.Count - 1) << 28 | (uint)_used) + 1;
            _used += bytes.Length + 1;
            Held++;
        }

        public string? Get(long q)
        {
            if (q < 0 || q >= _at.Length || _at[q] == 0) return null;
            var at = _at[q] - 1;
            var block = _blocks[(int)(at >> 28)];
            var offset = (int)(at & (Block - 1));
            return System.Text.Encoding.UTF8.GetString(block, offset + 1, block[offset]);
        }
    }

    public sealed record FactsResult(long TriplesRead, long ItemsSeen, int WithFacts, int Patched, long LabelsHeld, int ValuesUnnamed, TimeSpan Elapsed);

    public Task<FactsResult> LoadFactsAsync(string path, IProgress<string>? progress = null, CancellationToken ct = default) => LoadFactsAsync(NTriples.Read(path), progress, ct);

    /// <summary>
    /// ADDS to the records already loaded what each item is said to be or do (<see cref="FactKeys"/>), as <c>facts</c> in the record's
    /// data: each value the other item's number and its English label. One pass over the same dump; no record is replaced, retired or
    /// retyped, so it may be run after a load at any time, and run again. An item is given facts when it carries one of the identifiers
    /// that make a record (the load's own test), so the two agree on which items there are.
    /// </summary>
    public async Task<FactsResult> LoadFactsAsync(IEnumerable<Triple> triples, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        var started = DateTimeOffset.UtcNow;
        var labels = new LabelStore();
        var held = new List<(long Item, (byte Fact, long Q)[] Facts)>();
        long read = 0, seen = 0;
        Item? current = null;
        void Finish(Item item)
        {
            var label = LabelLanguages.Select(l => item.Labels.FirstOrDefault(x => x.Lang == l).Text).FirstOrDefault(x => x is not null) ?? item.Labels.FirstOrDefault().Text;
            if (label is not null) labels.Put(item.Number, label);
            if (item.Ids.Count > 0 && item.Number >= 0 && item.Facts.Count > 0) held.Add((item.Number, [.. item.Facts]));
        }
        foreach (var t in triples)
        {
            read++;
            if (read % 100_000_000 == 0) progress?.Report($"{read:N0} triples, {seen:N0} items, {held.Count:N0} with something said of them, {labels.Held:N0} labels held, {DateTimeOffset.UtcNow - started:hh\\:mm\\:ss}");
            if (read % 1_000_000 == 0) ct.ThrowIfCancellationRequested();
            if (!t.Subject.StartsWith(Entity, StringComparison.Ordinal) || t.Subject.Length <= Entity.Length || t.Subject[Entity.Length] != 'Q') continue;
            var id = t.Subject[Entity.Length..];
            if (current is null || !string.Equals(current.Id, id, StringComparison.Ordinal))
            {
                if (current is not null) Finish(current);
                current = new Item(id); seen++;
            }
            current.Take(t);
        }
        if (current is not null) Finish(current);
        progress?.Report($"read: {read:N0} triples, {seen:N0} items; {held.Count:N0} records to give facts; writing");
        var missing = new int[1];
        var patched = await store.MergeAuthorityDataAsync(Patches(), ct);
        return new FactsResult(read, seen, held.Count, patched, labels.Held, missing[0], DateTimeOffset.UtcNow - started);

        async IAsyncEnumerable<(string Uri, string DataJson)> Patches()
        {
            await Task.CompletedTask;
            foreach (var (item, facts) in held)
                if (FactsJson(facts, labels.Get, missing) is { } json) yield return (Entity + "Q" + item.ToString(CultureInfo.InvariantCulture), json);
        }
    }

    /// <summary>The patch for one record: <c>{"facts":{"occupation":[{"q":"Q1028181","l":"painter"}]}}</c>; a value whose item has no English label is left out and counted.</summary>
    internal static string? FactsJson((byte Fact, long Q)[] facts, Func<long, string?> labelOf, int[] unnamed)
    {
        var byKey = new SortedDictionary<string, List<Dictionary<string, string>>>(StringComparer.Ordinal);
        foreach (var (fact, q) in facts.Distinct())
        {
            if (labelOf(q) is not { } label) { unnamed[0]++; continue; }
            var key = FactKeys[fact];
            if (!byKey.TryGetValue(key, out var list)) byKey[key] = list = [];
            if (list.Count < FactsOfOneKind) list.Add(new() { ["q"] = "Q" + q.ToString(CultureInfo.InvariantCulture), ["l"] = label });
        }
        return byKey.Count == 0 ? null : JsonSerializer.Serialize(new Dictionary<string, object> { ["facts"] = byKey });
    }

    /// <summary>The record's class: the first instance-of value the table knows, else none (the record is kept untyped until the subclass walk).</summary>
    internal static string? ClassOf(IEnumerable<string> instanceOf) => instanceOf.Select(q => Classes.GetValueOrDefault(q)).FirstOrDefault(c => c is not null);

    /// <summary>
    /// Resolves classes the table does not list by walking their subclass-of edges upwards, breadth first, to the nearest listed class;
    /// the roots the table carries for the purpose are organization (Q43229), geographic location (Q2221906), occurrence (Q1190554), languoid
    /// (Q17376908), material (Q214609) and historical period (Q11514315). A class with no listed ancestor within twelve steps (a literary
    /// work, a taxon) stays unresolved and its records untyped. The walk is the full fix for the long tail of settlement and body types that
    /// the first load (2026-10-23) left untyped; the table's entries still decide first, so a hand correction wins over the hierarchy.
    /// </summary>
    internal static Dictionary<string, string> ResolveClasses(IEnumerable<string> unlisted, IReadOnlyDictionary<string, List<string>> subclassOf, int maxDepth = 12)
    {
        var resolved = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var start in unlisted)
        {
            if (Classes.ContainsKey(start) || resolved.ContainsKey(start)) continue;
            var seen = new HashSet<string>(StringComparer.Ordinal) { start };
            var frontier = new List<string> { start };
            string? found = null;
            for (var depth = 0; depth < maxDepth && frontier.Count > 0 && found is null; depth++)
            {
                var next = new List<string>();
                foreach (var q in frontier)
                {
                    if (!subclassOf.TryGetValue(q, out var parents)) continue;
                    foreach (var parent in parents)
                    {
                        if (Classes.TryGetValue(parent, out var type)) { found = type; break; }
                        if (seen.Add(parent)) next.Add(parent);
                    }
                    if (found is not null) break;
                }
                frontier = next;
            }
            if (found is not null) resolved[start] = found;
        }
        return resolved;
    }

    private static readonly string[] LabelLanguages = ["en", "mul", "en-gb", "en-ca", "en-us", "en-au", "en-ie", "en-nz", "simple"];

    public Task<WikidataLoadResult> LoadAsync(string path, string? sitelinksPath = null, string? sourceVersion = null, IProgress<string>? progress = null, CancellationToken ct = default) =>
        LoadAsync(NTriples.Read(path), sitelinksPath is null ? null : () => new StreamReader(NTriples.Open(sitelinksPath)), sourceVersion ?? File.GetLastWriteTimeUtc(path).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), progress, ct);

    public async Task<WikidataLoadResult> LoadAsync(IEnumerable<Triple> triples, Func<TextReader>? sitelinks = null, string? sourceVersion = null, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        var started = DateTimeOffset.UtcNow;
        var kept = new HashSet<long>();
        var subclassOf = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var unlisted = new HashSet<string>(StringComparer.Ordinal);
        long read = 0, seen = 0;
        var records = await store.PutAuthoritiesAsync(ReadRecordsAsync(ct), ct);
        if (records > 0) await store.RetireAuthoritiesAsync(Source, started, ct);
        progress?.Report($"{read:N0} triples read, {seen:N0} items seen, {records:N0} records written");
        // the subclass walk: the classes kept records carry that the table does not list, resolved through the edges gathered in the pass
        var classes = ResolveClasses(unlisted, subclassOf);
        var typed = 0;
        if (classes.Count > 0)
        {
            progress?.Report($"{unlisted.Count:N0} unlisted classes among the kept records, {classes.Count:N0} resolved through {subclassOf.Count:N0} subclass edges");
            typed = await store.SetAuthorityTypesByClassAsync(Source, classes, ct);
            progress?.Report($"{typed:N0} records typed by the walk");
        }
        long rows = 0;
        if (sitelinks is not null && kept.Count > 0)
        {
            progress?.Report("counting sitelinks");
            using var reader = sitelinks();
            var counts = CountSitelinks(reader, kept, out rows);
            var patched = await store.MergeAuthorityDataAsync(Patches(counts), ct);
            progress?.Report($"{rows:N0} sitelink rows read, {patched:N0} records given a count");
        }
        return new WikidataLoadResult(read, seen, records, rows, DateTimeOffset.UtcNow - started, classes.Count, typed);

        async IAsyncEnumerable<AuthorityRecord> ReadRecordsAsync([EnumeratorCancellation] CancellationToken c)
        {
            var now = DateTimeOffset.UtcNow;
            Item? current = null;
            foreach (var t in triples)
            {
                read++;
                if (read % 20_000_000 == 0) progress?.Report($"{read:N0} triples, {seen:N0} items, {kept.Count:N0} kept, {DateTimeOffset.UtcNow - started:hh\\:mm\\:ss}");
                c.ThrowIfCancellationRequested();
                if (!t.Subject.StartsWith(Entity, StringComparison.Ordinal) || t.Subject.Length <= Entity.Length || t.Subject[Entity.Length] != 'Q') continue;
                var id = t.Subject[Entity.Length..];
                if (current is null || !string.Equals(current.Id, id, StringComparison.Ordinal))
                {
                    if (current is not null && Finish(current) is { } done) { kept.Add(current.Number); yield return done; }
                    current = new Item(id); seen++;
                }
                current.Take(t);
                if (read % 1_000_000 == 0) await Task.Yield();
            }
            if (current is not null && Finish(current) is { } last) { kept.Add(current.Number); yield return last; }

            // every item's subclass-of edges are kept for the walk (a class is an item like any other, and may come after its instances in
            // the dump); a kept record's unlisted instance-of classes are noted for it
            AuthorityRecord? Finish(Item item)
            {
                if (item.SubclassOf.Count > 0) subclassOf[item.Id] = item.SubclassOf;
                var record = ToRecord(item, now, sourceVersion);
                if (record is { Type: null }) foreach (var q in item.InstanceOf) unlisted.Add(q);
                return record;
            }
        }

        static async IAsyncEnumerable<(string Uri, string DataJson)> Patches(Dictionary<long, int> counts)
        {
            await Task.CompletedTask;
            foreach (var (number, count) in counts) yield return (Entity + "Q" + number.ToString(CultureInfo.InvariantCulture), $"{{\"sitelinks\":{count}}}");
        }
    }

    /// <summary>One item's statements as the dump lists them, kept only in the parts the record needs.</summary>
    private sealed class Item(string id)
    {
        public string Id => id;
        public long Number => long.TryParse(id.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : -1;
        public readonly Dictionary<string, string> Ids = new(StringComparer.Ordinal);
        public readonly List<(string Lang, string Text)> Labels = [];
        public readonly List<(string Lang, string Text)> AltLabels = [];
        public readonly List<string> InstanceOf = [];
        public readonly List<string> SubclassOf = [];
        public string? Description, Birth, Death, Inception, Dissolution, WorkFrom, WorkTo;
        /// <summary>What the item is said to be or do, as other items: which fact (an index into <see cref="FactKeys"/>) and the item's number.</summary>
        public readonly List<(byte Fact, long Q)> Facts = [];

        public void Take(Triple t)
        {
            if (t.Predicate.StartsWith(Direct, StringComparison.Ordinal))
            {
                var p = t.Predicate[Direct.Length..];
                switch (p)
                {
                    case "P31": if (t.Object.StartsWith(Entity, StringComparison.Ordinal)) InstanceOf.Add(t.Object[Entity.Length..]); break;
                    case "P279": if (t.Object.StartsWith(Entity, StringComparison.Ordinal)) SubclassOf.Add(t.Object[Entity.Length..]); break;
                    case "P569": Birth ??= t.Object; break;
                    case "P570": Death ??= t.Object; break;
                    case "P571": Inception ??= t.Object; break;
                    case "P576": Dissolution ??= t.Object; break;
                    case "P2031": WorkFrom ??= t.Object; break;
                    case "P2032": WorkTo ??= t.Object; break;
                    default:
                        if (t.IsLiteral) { if (Identifiers.TryGetValue(p, out var identifier)) Ids.TryAdd(identifier.Key, t.Object); }
                        else if (FactProperties.TryGetValue(p, out var fact) && Facts.Count < 60 && t.Object.StartsWith(Entity, StringComparison.Ordinal)
                            && long.TryParse(t.Object.AsSpan(Entity.Length + 1), NumberStyles.None, CultureInfo.InvariantCulture, out var q)) Facts.Add((fact, q));
                        break;
                }
                return;
            }
            if (!t.IsLiteral || t.Lang is null || !Wanted(t.Lang)) return;
            if (t.Predicate == Label) Labels.Add((t.Lang, t.Object));
            else if (t.Predicate == AltLabel) { if (AltLabels.Count < 40) AltLabels.Add((t.Lang, t.Object)); }
            else if (t.Predicate == DescriptionPredicate) Description ??= t.Object;
        }

        private static bool Wanted(string lang) => lang is "en" or "mul" || (lang.StartsWith("en-", StringComparison.Ordinal)) || lang == "simple";
    }

    private static AuthorityRecord? ToRecord(Item item, DateTimeOffset now, string? sourceVersion)
    {
        if (item.Ids.Count == 0 || item.Number < 0) return null;
        var label = LabelLanguages.Select(l => item.Labels.FirstOrDefault(x => x.Lang == l).Text).FirstOrDefault(x => x is not null) ?? item.Labels.FirstOrDefault().Text;
        var labels = new List<string>();
        if (label is not null) labels.Add(label);
        labels.AddRange(item.Labels.Select(x => x.Text));
        labels.AddRange(item.AltLabels.Select(x => x.Text));
        var type = ClassOf(item.InstanceOf);
        var lifespan = LifespanOf(item, type);
        var sameAs = item.Ids.Select(kv => Identifiers.First(i => i.Value.Key == kv.Key).Value.Uri(kv.Value)).Distinct(StringComparer.Ordinal).ToArray();
        var data = new Dictionary<string, object?> { ["ids"] = item.Ids };
        if (item.Description is not null) data["description"] = item.Description;
        if (item.InstanceOf.Count > 0) data["instanceOf"] = item.InstanceOf.Distinct(StringComparer.Ordinal).ToArray();
        return new AuthorityRecord(Entity + item.Id, Source, label, labels.Distinct(StringComparer.Ordinal).ToList(), type, lifespan, sameAs, JsonSerializer.Serialize(data), now, sourceVersion);
    }

    /// <summary>Birth and death for a person, inception and dissolution for anything else that has them, else the work period as working dates (born no later than its start, died no earlier than its end).</summary>
    private static Lifespan? LifespanOf(Item item, string? type)
    {
        var (begin, end) = type == nameof(EntityClass.Person) || (item.Birth is not null || item.Death is not null) ? (item.Birth, item.Death) : (item.Inception, item.Dissolution);
        if (begin is not null || end is not null) return GettyVocabLoader.LifespanFromYears(Year(begin), Year(end));
        if (item.WorkFrom is null && item.WorkTo is null) return null;
        var from = Year(item.WorkFrom ?? item.WorkTo); var to = Year(item.WorkTo ?? item.WorkFrom);
        if (!int.TryParse(from, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var f) || !int.TryParse(to, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var e) || f < 1 || e < 1 || e > 9999 || f > 9999) return null;
        return new Lifespan(null, new DateTimeOffset(f, 12, 31, 23, 59, 59, TimeSpan.Zero), new DateTimeOffset(e, 1, 1, 0, 0, 0, TimeSpan.Zero), null, f == e ? $"active {f}" : $"active {f}-{e}");
    }

    [GeneratedRegex(@"^(?<year>-?\d{1,6})(?:-\d\d-\d\d(?:T.*)?)?$")]
    private static partial Regex DateLiteral();

    /// <summary>The year of a dump date literal ("1952-03-11T00:00:00Z" gives "1952"; a BCE year keeps its sign and is left as text by the lifespan rules).</summary>
    internal static string? Year(string? literal)
    {
        if (literal is null) return null;
        var m = DateLiteral().Match(literal.Trim());
        return m.Success ? m.Groups["year"].Value.TrimStart('+') : null;
    }

    [GeneratedRegex(@"\((?<row>\d+),(?<item>\d+),'")]
    private static partial Regex SitelinkRow();

    /// <summary>Counts the sitelinks table's rows per kept item: the MySQL dump's <c>INSERT INTO `wb_items_per_site` VALUES (row, item, 'site', 'page'),...</c> lines.</summary>
    internal static Dictionary<long, int> CountSitelinks(TextReader reader, HashSet<long> kept, out long rows)
    {
        var counts = new Dictionary<long, int>();
        rows = 0;
        while (reader.ReadLine() is { } line)
        {
            if (!line.StartsWith("INSERT INTO", StringComparison.Ordinal) && !line.StartsWith('(')) continue;
            foreach (Match m in SitelinkRow().Matches(line))
            {
                rows++;
                var item = long.Parse(m.Groups["item"].ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture);
                if (kept.Contains(item)) counts[item] = counts.GetValueOrDefault(item) + 1;
            }
        }
        return counts;
    }
}
