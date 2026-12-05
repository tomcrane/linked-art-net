using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using LinkedArtNet.Alignment.Store;
using Npgsql;

namespace LinkedArtNet.Alignment.Authorities;

public sealed record LocLoadResult(long TriplesRead, long TriplesKept, int Records, TimeSpan Elapsed);

/// <summary>Which Library of Congress bulk file is being read: the Name Authority File (index <c>loc</c>) or the Subject Headings (index <c>lcsh</c>).</summary>
public enum LocFile { Names, Subjects, GenreForms }

/// <summary>
/// Loads the Library of Congress Name Authority File (the MADS/RDF N-Triples bulk download at id.loc.gov/download,
/// about 7 GB gzipped, read without unpacking) into the store's authority records as the <c>loc</c> index.
/// </summary>
/// <remarks>
/// Shapes read from the MADS/RDF export (checked against a 2024 record on 2026-10-18): the authority
/// <c>http://id.loc.gov/authorities/names/n…</c> is typed <c>madsrdf:PersonalName</c>, <c>CorporateName</c>,
/// <c>ConferenceName</c>, <c>FamilyName</c> or <c>Geographic</c> (titles and name-title headings are left out),
/// carries <c>madsrdf:authoritativeLabel</c>, <c>madsrdf:hasVariant</c> to blank nodes with
/// <c>madsrdf:variantLabel</c>, <c>madsrdf:hasExactExternalAuthority</c>/<c>hasCloseExternalAuthority</c> and
/// <c>skos:exactMatch</c>/<c>closeMatch</c> to VIAF, Wikidata and others, and <c>madsrdf:identifiesRWO</c> to the
/// real-world-object node whose <c>madsrdf:birthDate</c>/<c>deathDate</c> and <c>madsrdf:occupation</c> describe
/// the person. Personal headings embed dates ("Dürer, Albrecht, 1471-1528"); the loader also indexes the heading
/// without them and takes a lifespan from them when the RWO has none. VIAF links in the <c>sourceID</c> form are
/// not cluster ids and are dropped. The data are in the public domain in the United States; LoC asks for credit to
/// the Library of Congress Name Authority File.
/// <para>
/// The Subject Headings file (<see cref="LocFile.Subjects"/>, checked against the 2026 export on 2026-10-19) uses the
/// same MADS shapes under <c>http://id.loc.gov/authorities/subjects/</c>, with the classes <c>Topic</c>,
/// <c>Geographic</c>, <c>HierarchicalGeographic</c>, <c>GenreForm</c>, <c>Temporal</c>, <c>ComplexSubject</c> and a
/// few name classes; <c>madsrdf:hasBroaderAuthority</c> gives the hierarchy, and a <c>ComplexSubject</c> (a
/// precoordinated heading such as "Angiotensin II--Antagonists") has a <c>madsrdf:componentList</c>, an RDF list of
/// the component headings' URIs, kept in the record's data as <c>components</c> for the compound-subjects work.
/// A subject record's <c>madsrdf:isMemberOfMADSCollection</c> memberships are kept as <c>collections</c>, by their
/// short names (<c>LCSHAuthorizedHeadings</c>, <c>Subdivisions</c>, <c>GenreFormSubdivisions</c>, <c>TopicSubdivisions</c>,
/// <c>TemporalSubdivisions</c>, the pattern-heading lists; checked against id.loc.gov records on 2026-10-20): LCSH holds
/// "Catalogs" three times, as a topic heading, a topical subdivision and a form subdivision, and a context rule's
/// <c>collections</c> says which of them its strings mean. Subject headings carry no RWO dates and their embedded
/// numbers are not lifespans, so only personal-name headings are split for dates.
/// </para>
/// </remarks>
public sealed partial class LocNamesLoader(PostgresAlignmentStore store)
{
    private const string Mads = "http://www.loc.gov/mads/rdf/v1#";
    private const string Skos = "http://www.w3.org/2004/02/skos/core#";
    private const string RdfType = "http://www.w3.org/1999/02/22-rdf-syntax-ns#type";
    private const string RdfFirst = "http://www.w3.org/1999/02/22-rdf-syntax-ns#first";
    private const string RdfRest = "http://www.w3.org/1999/02/22-rdf-syntax-ns#rest";
    private const string RdfNil = "http://www.w3.org/1999/02/22-rdf-syntax-ns#nil";

    /// <summary>What differs between the two files: where the headings live, which classes they take, which index they fill, and whether personal headings carry dates to split off.</summary>
    /// <param name="Citations">Whether each record's source citations are kept (see <see cref="WantedForCitations"/>).</param>
    private sealed record Profile(string Prefix, Dictionary<string, string> Types, string Source, bool Components, bool Collections = false, bool Citations = false);

    private static readonly Profile Names = new("http://id.loc.gov/authorities/names/", new(StringComparer.Ordinal)
    {
        [Mads + "PersonalName"] = nameof(EntityClass.Person),
        [Mads + "CorporateName"] = nameof(EntityClass.Group),
        [Mads + "ConferenceName"] = nameof(EntityClass.Event),
        [Mads + "FamilyName"] = nameof(EntityClass.Group),
        [Mads + "Geographic"] = nameof(EntityClass.Place),
    }, "loc", Components: false, Citations: true);

    private static readonly Profile Subjects = new("http://id.loc.gov/authorities/subjects/", new(StringComparer.Ordinal)
    {
        [Mads + "Topic"] = nameof(EntityClass.Type),
        [Mads + "GenreForm"] = nameof(EntityClass.Type),
        [Mads + "ComplexSubject"] = nameof(EntityClass.Type),
        [Mads + "Temporal"] = nameof(EntityClass.Period),
        [Mads + "Geographic"] = nameof(EntityClass.Place),
        [Mads + "HierarchicalGeographic"] = nameof(EntityClass.Place),
        [Mads + "PersonalName"] = nameof(EntityClass.Person),
        [Mads + "CorporateName"] = nameof(EntityClass.Group),
        [Mads + "ConferenceName"] = nameof(EntityClass.Event),
        [Mads + "FamilyName"] = nameof(EntityClass.Group),
    }, "lcsh", Components: true, Collections: true);

    /// <summary>
    /// The Genre/Form Terms (LCGFT, "gf2014026098": what a thing IS, "Exhibition catalogs", where a subject heading says what it
    /// is about): a third file of the same make, a source of its own ("lcgft") so that a load of it retires nothing of the
    /// subjects. Loaded so that a record's genre given by its LoC number, and a FAST genre heading's link to its source, reach
    /// a record (the owner, 2026-12-03). The file's shape was looked at (9,226 headings typed GenreForm) and NOT yet loaded.
    /// </summary>
    public const string GenreFormsSource = "lcgft";
    private static readonly Profile GenreForms = new(AuthorityUris.LocGenreForms, new(StringComparer.Ordinal)
    {
        [Mads + "GenreForm"] = nameof(EntityClass.Type),
    }, GenreFormsSource, Components: false);

    private static Profile For(LocFile file) => file switch { LocFile.Subjects => Subjects, LocFile.GenreForms => GenreForms, _ => Names };

    private static readonly HashSet<string> WantedAlways = new(StringComparer.Ordinal)
    {
        RdfType, Mads + "authoritativeLabel", Mads + "hasVariant", Mads + "variantLabel",
        Mads + "hasExactExternalAuthority", Mads + "hasCloseExternalAuthority", Skos + "exactMatch", Skos + "closeMatch",
        Mads + "identifiesRWO", Mads + "birthDate", Mads + "deathDate", Mads + "occupation", Mads + "hasBroaderAuthority",
    };
    // the subjects file's component lists are RDF lists; the names file has lists too (element lists on every heading), not wanted there
    /// <summary>
    /// A name record's source citations (MARC 670, "found in"): <c>madsrdf:hasSource</c> to blank nodes carrying
    /// <c>citationSource</c> ("Smith, Lindsay. Pre-Raphaelitism, 2013:") and <c>citationNote</c> ("title page (Lindsay Smith) back
    /// cover (she is Professor of English at the University of Sussex)"). The works a heading was made from are what tells
    /// namesakes apart, and a heading made from a book a project's string stands in is the best evidence there is for an author.
    /// Kept for every name record as <c>sources</c> (<see cref="SourcePull.SourcesKey"/>), forty at most (the famous have
    /// hundreds), so that no project has to ask for its own (the owner, 2026-11-28: about 19 million citations, some 3 GB,
    /// sized and agreed). Not for subject headings, whose citations are of reference works.
    /// </summary>
    private static readonly HashSet<string> WantedForCitations = new(StringComparer.Ordinal) { Mads + "hasSource", Mads + "citationSource", Mads + "citationNote" };
    /// <summary>The most citations kept for one record.</summary>
    public const int MostCitations = 40;
    private static readonly HashSet<string> WantedForComponents = new(StringComparer.Ordinal) { Mads + "componentList", RdfFirst, RdfRest };

    public Task<LocLoadResult> LoadAsync(string path, string? sourceVersion = null, IProgress<string>? progress = null, CancellationToken ct = default) =>
        LoadAsync(path, LocFile.Names, sourceVersion, progress, ct);

    public Task<LocLoadResult> LoadAsync(string path, LocFile file, string? sourceVersion = null, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        var files = TripleStaging.Files(path);
        if (files.Count == 0) throw new FileNotFoundException("No N-Triples file at " + path);
        return LoadAsync(TripleStaging.ReadAll(files, progress), file, sourceVersion ?? TripleStaging.VersionFor(files), progress, ct);
    }

    public Task<LocLoadResult> LoadAsync(IEnumerable<Triple> triples, string? sourceVersion = null, IProgress<string>? progress = null, CancellationToken ct = default) =>
        LoadAsync(triples, LocFile.Names, sourceVersion, progress, ct);

    public async Task<LocLoadResult> LoadAsync(IEnumerable<Triple> triples, LocFile file, string? sourceVersion = null, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        var profile = For(file);
        var started = DateTimeOffset.UtcNow;
        var table = TripleStaging.NewTable();
        try
        {
            // types are kept only for headings under the file's prefix (variants are typed too, as blank nodes); labels of
            // headings and variants, the links, the RWO's dates and occupations, and for subjects the component lists
            var (read, kept) = await TripleStaging.StageAsync(store, table, triples,
                t => (WantedAlways.Contains(t.Predicate) || (profile.Components && WantedForComponents.Contains(t.Predicate)) || (profile.Collections && t.Predicate == Mads + "isMemberOfMADSCollection")
                      || (profile.Citations && WantedForCitations.Contains(t.Predicate)))
                     && (t.Predicate != RdfType || (profile.Types.ContainsKey(t.Object) && t.Subject.StartsWith(profile.Prefix, StringComparison.Ordinal))),
                progress, ct);
            progress?.Report("building records");
            var records = await store.PutAuthoritiesAsync(ReadRecordsAsync(store.DataSource, table, profile, sourceVersion, ct), ct);
            if (records > 0) await store.RetireAuthoritiesAsync(profile.Source, started, ct);
            // a load writes each record afresh, and with it goes what was written onto the record since: the dates an undated
            // person takes from the Wikidata item that names it are given again
            if (records > 0 && file == LocFile.Names)
            {
                progress?.Report("dating undated persons through Wikidata");
                progress?.Report($"{await store.DateLocPersonsThroughWikidataAsync(ct):N0} undated persons dated through Wikidata");
            }
            return new LocLoadResult(read, kept, records, DateTimeOffset.UtcNow - started);
        }
        finally { await TripleStaging.DropAsync(store, table, ct); }
    }

    private static string RecordsSql(string table, Profile profile) => $"""
        with recursive headings as (
            -- a "-781" resource is a geographic heading's form as a subdivision (MARC field 781), a twin of the heading under
            -- its own URI with the same label and type (2,392 in the names file, 2026-10-21): it is not a record of its own
            -- and would make LoC's one heading two exact records (doc 10 section 7.6 finding 23)
            select s as uri, min(o) as type from {table} where p = '{RdfType}' and s like '{profile.Prefix}%' and s not like '%-781' group by s
        ),
        -- a record may have SEVERAL authoritative labels (the heading in other scripts beside the Latin one): all are taken,
        -- and the one the record is called by is chosen in PreferredLabel (min() of them once made an Arabic-script form the
        -- label of "Schimmel, Annemarie, 1922-2003" and lost the Latin heading altogether)
        auth as (select s as uri, array_agg(distinct o) as labels from {table} where p = '{Mads}authoritativeLabel' and s like '{profile.Prefix}%' group by s),
        broader as (select s as uri, array_agg(distinct o) as broader from {table} where p = '{Mads}hasBroaderAuthority' group by s),
        collections as (select s as uri, array_agg(distinct o) as collections from {table} where p = '{Mads}isMemberOfMADSCollection' group by s),
        listwalk as (
            select cl.s as uri, cl.o as node, 0 as pos from {table} cl where cl.p = '{Mads}componentList'
            union all
            select l.uri, r.o, l.pos + 1 from listwalk l join {table} r on r.s = l.node and r.p = '{RdfRest}' where r.o <> '{RdfNil}' and l.pos < 20
        ),
        components as (
            select l.uri, array_agg(f.o order by l.pos) as components from listwalk l join {table} f on f.s = l.node and f.p = '{RdfFirst}' group by l.uri
        ),
        variants as (
            select hv.s as uri, array_agg(distinct vl.o) as labels
            from {table} hv join {table} vl on vl.s = hv.o and vl.p = '{Mads}variantLabel'
            where hv.p = '{Mads}hasVariant' group by hv.s
        ),
        links as (
            select s as uri, array_agg(distinct o) as same_as from {table}
            where p in ('{Mads}hasExactExternalAuthority', '{Mads}hasCloseExternalAuthority', '{Skos}exactMatch', '{Skos}closeMatch') group by s
        ),
        citations as (
            -- one text a citation, its source and its note together, in the file's order of its nodes
            select hs.s as uri, array_agg(trim(coalesce(cs.o, '') || ' ' || coalesce(cn.o, '')) order by hs.o) as sources
            from {table} hs
            left join {table} cs on cs.s = hs.o and cs.p = '{Mads}citationSource'
            left join {table} cn on cn.s = hs.o and cn.p = '{Mads}citationNote'
            where hs.p = '{Mads}hasSource' group by hs.s
        ),
        rwo as (select s as uri, min(o) as rwo from {table} where p = '{Mads}identifiesRWO' group by s),
        rwoinfo as (
            select rwo.uri,
                   max(case when x.p = '{Mads}birthDate' then x.o end) as birth,
                   max(case when x.p = '{Mads}deathDate' then x.o end) as death,
                   array_remove(array_agg(distinct case when x.p = '{Mads}occupation' then x.o end), null) as occupations
            from rwo join {table} x on x.s = rwo.rwo group by rwo.uri
        )
        select h.uri, h.type, auth.labels, variants.labels, links.same_as, rwoinfo.birth, rwoinfo.death, rwoinfo.occupations, broader.broader, components.components, collections.collections, citations.sources
        from headings h
        left join citations on citations.uri = h.uri
        left join auth on auth.uri = h.uri
        left join variants on variants.uri = h.uri
        left join links on links.uri = h.uri
        left join rwoinfo on rwoinfo.uri = h.uri
        left join broader on broader.uri = h.uri
        left join components on components.uri = h.uri
        left join collections on collections.uri = h.uri
        """;

    private static async IAsyncEnumerable<AuthorityRecord> ReadRecordsAsync(NpgsqlDataSource db, string table, Profile profile, string? sourceVersion, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        // the joins over tens of millions of staged rows need room: a session with generous working memory, or they spill to disk for hours
        await using var conn = await db.OpenConnectionAsync(ct);
        await using (var tune = new NpgsqlCommand("set work_mem = '512MB'", conn)) await tune.ExecuteNonQueryAsync(ct);
        await using var cmd = new NpgsqlCommand(RecordsSql(table, profile), conn);
        cmd.CommandTimeout = 0;
        await using var r = await cmd.ExecuteReaderAsync(System.Data.CommandBehavior.SequentialAccess, ct);
        while (await r.ReadAsync(ct))
        {
            var uri = r.GetString(0);
            var madsClass = r.GetString(1);
            var type = profile.Types.GetValueOrDefault(madsClass);
            if (type is null) continue;
            var headings = r.IsDBNull(2) ? [] : r.GetFieldValue<string[]>(2);
            var label = PreferredLabel(headings);
            var variants = r.IsDBNull(3) ? [] : r.GetFieldValue<string[]>(3);
            var links = r.IsDBNull(4) ? [] : r.GetFieldValue<string[]>(4);
            var birth = r.IsDBNull(5) ? null : r.GetString(5);
            var death = r.IsDBNull(6) ? null : r.GetString(6);
            var occupations = r.IsDBNull(7) ? [] : r.GetFieldValue<string[]>(7);
            var broader = r.IsDBNull(8) ? [] : r.GetFieldValue<string[]>(8);
            var components = r.IsDBNull(9) ? [] : r.GetFieldValue<string[]>(9);
            var collections = r.IsDBNull(10) ? [] : r.GetFieldValue<string[]>(10);
            var citations = r.IsDBNull(11) ? [] : r.GetFieldValue<string[]>(11);
            if (label is null) continue;

            // only a personal-name heading embeds dates; a subject heading's numbers ("Great Britain--History--1800-1837") are not a lifespan
            var splitDates = madsClass == Mads + "PersonalName";
            var heading = splitDates ? SplitHeading(label) : (Name: label, Dates: (string?)null, Lifespan: (Lifespan?)null);
            var labels = new List<string>(variants.Length + 2) { label };
            if (heading.Name != label) labels.Add(heading.Name);
            // the record's other authoritative labels (other scripts) are forms it is found under
            foreach (var other in headings) if (other != label) { labels.Add(other); if (splitDates) { var so = SplitHeading(other).Name; if (so != other) labels.Add(so); } }
            foreach (var v in variants) { labels.Add(v); if (splitDates) { var sv = SplitHeading(v).Name; if (sv != v) labels.Add(sv); } }
            var sameAs = links.Select(GettyVocabLoader.CanonicalSameAs).Where(UsableLink).Distinct(StringComparer.Ordinal).ToArray();
            var lifespan = LifespanFrom(birth, death) ?? heading.Lifespan;
            var data = new Dictionary<string, object?>();
            if (occupations.Length > 0) data["occupations"] = occupations;
            if (heading.Dates is not null) data["headingDates"] = heading.Dates;
            if (broader.Length > 0) data["broader"] = broader;
            if (components.Length > 0) data["components"] = components;
            if (collections.Length > 0) data["collections"] = collections.Select(CollectionName).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
            if (citations.Where(c => c.Length > 0).Distinct(StringComparer.Ordinal).Take(MostCitations).ToArray() is { Length: > 0 } sources) data[SourcePull.SourcesKey] = sources;
            data["madsClass"] = madsClass[Mads.Length..];
            yield return new AuthorityRecord(uri, profile.Source, label, labels.Distinct(StringComparer.Ordinal).ToList(), type, lifespan, sameAs, data.Count == 0 ? null : JsonSerializer.Serialize(data), now, sourceVersion);
        }
    }

    /// <summary>The short name of a MADS collection: "LCSHAuthorizedHeadings" from <c>http://id.loc.gov/authorities/subjects/collection_LCSHAuthorizedHeadings</c>.</summary>
    internal static string CollectionName(string uri)
    {
        var i = uri.LastIndexOf("collection_", StringComparison.Ordinal);
        return i >= 0 ? uri[(i + "collection_".Length)..] : uri[(uri.LastIndexOf('/') + 1)..];
    }

    /// <summary>A link worth keeping: a VIAF cluster, a Wikidata entity, a Getty or ISNI id; not VIAF's <c>sourceID</c> form, which is LoC's own id reflected back.</summary>
    internal static bool UsableLink(string uri) =>
        !uri.Contains("/viaf/sourceID/", StringComparison.Ordinal) && !uri.Contains("#skos:Concept", StringComparison.Ordinal)
        && (uri.StartsWith(AuthorityUris.Viaf, StringComparison.Ordinal) || uri.StartsWith(AuthorityUris.Wikidata, StringComparison.Ordinal)
            || uri.StartsWith("http://vocab.getty.edu/", StringComparison.Ordinal) || uri.StartsWith("http://isni.org/", StringComparison.Ordinal) || uri.StartsWith("https://isni.org/", StringComparison.Ordinal));

    [GeneratedRegex(@"^(?<name>.+?),\s*(?<dates>(approximately |ca\. |b\. |d\. |fl\. |active |flourished )?-?\d{3,4}(\??)[-–]?(\s*(approximately |ca\. )?\d{3,4}\??)?\.?|(?<dates2>-\d{3,4}))$")]
    private static partial Regex TrailingDates();

    // LoC writes a few personal headings with no comma before the dates ("Green, Lara 1991-"): only a plain range of years
    // after a name of one comma is read so ("Xu, Wei, jin shi 1541-" is a degree's year, and has two)
    [GeneratedRegex(@"^(?<name>[^,]+,[^,]+?)\s+(?<dates>\d{4}-(\d{4})?)$")]
    private static partial Regex DatesWithNoComma();

    /// <summary>
    /// The label a record is called by, of its authoritative labels: one in Latin script where there is one (the others are the
    /// heading in other scripts), and of several the first in order, so the choice is the same at every load.
    /// </summary>
    internal static string? PreferredLabel(IReadOnlyList<string> labels)
    {
        if (labels.Count == 0) return null;
        static bool Latin(string s) => s.All(c => !char.IsLetter(c) || c < '\u0250' || (c >= '\u1E00' && c <= '\u1EFF') || (c >= '\u02B0' && c <= '\u036F'));
        return labels.OrderBy(l => Latin(l) ? 0 : 1).ThenBy(l => l, StringComparer.Ordinal).First();
    }

    [GeneratedRegex(@"\d{1,3}[Xx]{1,3}|\d{1,3}[Uu]{1,3}|-?\d{3,4}")] // the unspecified-digit forms first, or "185X" would match as "185"
    private static partial Regex Year();

    /// <summary>A year from a heading or an EDTF date: "1471" is exact; "185X" is 1850 to 1859 and "18XX" 1800 to 1899 (EDTF unspecified digits); a negative year is BCE and stays text only.</summary>
    internal static (int? From, int? To) ParseYear(string token)
    {
        token = token.Trim();
        if (token.StartsWith('-')) return (null, null);
        var unspecified = token.Count(c => c is 'X' or 'x' or 'U' or 'u');
        if (unspecified == 0) return int.TryParse(token, NumberStyles.None, CultureInfo.InvariantCulture, out var y) && y > 0 ? (y, y) : (null, null);
        var digits = token[..^unspecified];
        if (!int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var lead)) return (null, null);
        var scale = (int)Math.Pow(10, unspecified);
        return (lead * scale, lead * scale + scale - 1);
    }

    private static DateTimeOffset? Day(int? y, bool last) => y is null || y < 1 || y > 9999 ? null : last ? new DateTimeOffset(y.Value, 12, 31, 23, 59, 59, TimeSpan.Zero) : new DateTimeOffset(y.Value, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static Lifespan? LifespanFromRanges((int? From, int? To) start, (int? From, int? To) end, string text)
    {
        var l = new Lifespan(Day(start.From, false), Day(start.To, true), Day(end.From, false), Day(end.To, true), text);
        return l.IsEmpty ? new Lifespan(null, null, null, null, text) : l;
    }

    /// <summary>Working dates: the latest day of the start year (or decade, "185X") and the earliest day of the end year, no outer edges.</summary>
    private static Lifespan? WorkingFromRanges((int? From, int? To) start, (int? From, int? To) end, string text)
    {
        var l = new Lifespan(null, Day(start.To, true), Day(end.From, false), null, text);
        return l.IsWorking ? l : new Lifespan(null, null, null, null, text);
    }

    /// <summary>Splits a personal heading into the name and its date segment: "Dürer, Albrecht, 1471-1528" gives the name "Dürer, Albrecht" and a lifespan 1471 to 1528; "Smith, John, 1900-" an open one; "approximately 1500" a start only.</summary>
    internal static (string Name, string? Dates, Lifespan? Lifespan) SplitHeading(string label)
    {
        var m = TrailingDates().Match(label);
        if (!m.Success) m = DatesWithNoComma().Match(label);
        if (!m.Success) return (label, null, null);
        var name = m.Groups["name"].Value.TrimEnd(',', ' ');
        var dates = m.Groups["dates"].Success ? m.Groups["dates"].Value : m.Groups["dates2"].Value;
        var years = Year().Matches(dates).Select(y => y.Value.TrimStart('-')).Where(y => y.Length >= 3).ToList();
        if (years.Count == 0 || name.Length == 0) return (label, null, null);
        var startsWithDash = dates.TrimStart().StartsWith('-') || dates.StartsWith("d. ", StringComparison.Ordinal);
        (int?, int?) start = (null, null), end = (null, null);
        if (dates.StartsWith("d. ", StringComparison.Ordinal) || (startsWithDash && years.Count == 1)) end = ParseYear(years[0]);
        else { start = ParseYear(years[0]); if (years.Count > 1) end = ParseYear(years[1]); }
        // "active 1640-1660" is working dates: born no later than 1640, died no earlier than 1660, and "active 1635" both in one year
        // (finding 26, 2026-10-23; before it the loader dropped them)
        if (dates.StartsWith("fl. ", StringComparison.Ordinal) || dates.StartsWith("active ", StringComparison.Ordinal) || dates.StartsWith("flourished ", StringComparison.Ordinal))
            return (name, dates, WorkingFromRanges(start, end.Item1 is null ? start : end, dates));
        return (name, dates, LifespanFromRanges(start, end, dates));
    }

    /// <summary>A lifespan from the RWO's birth and death dates, which are years or ISO dates, sometimes with "approximately".</summary>
    internal static Lifespan? LifespanFrom(string? birth, string? death)
    {
        static (int?, int?) FirstYear(string? s) => s is null ? (null, null) : Year().Match(s) is { Success: true } m ? ParseYear(m.Value) : (null, null);
        if (birth is null && death is null) return null;
        var text = birth is not null && death is not null ? $"{birth}-{death}" : (birth ?? death)!;
        return LifespanFromRanges(FirstYear(birth), FirstYear(death), text);
    }
}
