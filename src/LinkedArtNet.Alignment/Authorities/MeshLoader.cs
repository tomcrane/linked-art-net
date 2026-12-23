using System.Runtime.CompilerServices;
using System.Text.Json;
using LinkedArtNet.Alignment.Store;

namespace LinkedArtNet.Alignment.Authorities;

public sealed record MeshLoadResult(long TriplesRead, int Records, IReadOnlyDictionary<string, int> ByKind, int LeftOut, string? Edition, TimeSpan Elapsed);

/// <summary>
/// Loads MeSH (Medical Subject Headings), the National Library of Medicine's thesaurus, from its N-Triples file
/// (<c>mesh.nt.gz</c>): one record a descriptor or qualifier, under http://id.nlm.nih.gov/mesh/{identifier}. What it is loaded
/// FOR: a medical library's catalogue gives its subjects as MeSH headings, with the identifier ("D005823") or as words, and
/// without this source they arrive as bare strings.
/// CREDIT: MeSH data, U.S. National Library of Medicine, https://www.nlm.nih.gov/databases/download/mesh.html ; free of charge,
/// its terms asking that NLM be acknowledged as the source and that a product say which MeSH version it holds (the record's
/// version here: the edition's year, read from the file's own addresses). NLM does not endorse this use. The reading of the RDF
/// below is from NLM's documentation (https://hhs.github.io/meshrdf/) and the file of 2026-12-18 as counted that day.
/// </summary>
/// <remarks>
/// What is kept: topical and geographical descriptors, publication types, check tags, and qualifiers (the subdivisions a heading
/// carries after a slash, "Genetics/history"). What is LEFT OUT: the supplementary concept records (some 322,000 chemicals,
/// organisms, diseases and protocols against 31,000 descriptors): substances and species, not the subjects a catalogue heading
/// uses; a later load can take them if a collection's headings turn out to. The file's addresses carry the edition's year
/// ("…/mesh/2027/D005823") in the yearly file and none in the current one: the record is kept under the address without a year,
/// which is the one that lasts.
/// A descriptor's label is its own; its other labels are the ENTRY TERMS, which the RDF holds two steps away: the descriptor's
/// concepts (its preferred one and the narrower ones gathered under it) and each concept's terms. A narrower concept's term is an
/// entry term of the descriptor in MeSH's own sense ("see under"), so it is kept as a label: a string that reads so is that heading.
/// </remarks>
public sealed class MeshLoader(IAlignmentStore store)
{
    public const string Source = "mesh";
    private const string V = "http://id.nlm.nih.gov/mesh/vocab#";
    private const string RdfType = "http://www.w3.org/1999/02/22-rdf-syntax-ns#type";
    private const string RdfsLabel = "http://www.w3.org/2000/01/rdf-schema#label";

    /// <summary>The kind of thing each class of MeSH record is here; a class not named is not loaded.</summary>
    private static readonly Dictionary<string, string> Kinds = new(StringComparer.Ordinal)
    {
        ["TopicalDescriptor"] = nameof(EntityClass.Type), ["GeographicalDescriptor"] = nameof(EntityClass.Place),
        ["PublicationType"] = nameof(EntityClass.Type), ["CheckTag"] = nameof(EntityClass.Type), ["Qualifier"] = nameof(EntityClass.Type),
    };

    private static readonly System.Text.RegularExpressions.Regex Address = new(@"^http://id\.nlm\.nih\.gov/mesh/(?:(\d{4})/)?([A-Z]\d+)$", System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>The identifier at the end of a MeSH address ("D005823"), with the edition's year when the address carries one; null for an address that is not a record's (a tree number, the vocabulary).</summary>
    public static (string Id, string? Edition)? IdOf(string uri) => Address.Match(uri) is { Success: true } m ? (m.Groups[2].Value, m.Groups[1].Success ? m.Groups[1].Value : null) : null;

    private sealed class Heading
    {
        public string? Class, Label;
        public readonly List<string> Concepts = [], Broader = [], Trees = [], SeeAlso = [];
        public string? PreferredConcept;
    }

    /// <summary>
    /// The records of a MeSH file. The file is not ordered so that a descriptor's concepts and their terms follow it, so the whole
    /// is read once into memory (the labels of every term, some 865,000 short strings) and the records made at the end.
    /// </summary>
    public static (IReadOnlyList<AuthorityRecord> Records, long Triples, int LeftOut, string? Edition) Read(IEnumerable<Triple> triples, DateTimeOffset now, string? version)
    {
        var headings = new Dictionary<string, Heading>(StringComparer.Ordinal);
        var conceptTerms = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var conceptNote = new Dictionary<string, string>(StringComparer.Ordinal);
        var termLabels = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        long n = 0;
        string? edition = null;
        var leftOut = 0;
        static void Put(Dictionary<string, List<string>> map, string key, string value) { if (!map.TryGetValue(key, out var list)) map[key] = list = []; list.Add(value); }
        foreach (var t in triples)
        {
            n++;
            if (IdOf(t.Subject) is not { } s) continue;
            edition ??= s.Edition;
            var kind = s.Id[0];
            if (kind is 'D' or 'Q')
            {
                if (!headings.TryGetValue(s.Id, out var h)) headings[s.Id] = h = new Heading();
                if (t.Is(RdfType)) { if (t.Object.StartsWith(V, StringComparison.Ordinal) && Kinds.ContainsKey(t.Object[V.Length..])) h.Class = t.Object[V.Length..]; }
                else if (t.Is(RdfsLabel)) h.Label ??= t.Object;
                else if (!t.Predicate.StartsWith(V, StringComparison.Ordinal) || t.IsLiteral) continue;
                else if (IdOf(t.Object) is { } o)
                    switch (t.Predicate[V.Length..])
                    {
                        case "preferredConcept": h.PreferredConcept = o.Id; h.Concepts.Add(o.Id); break;
                        case "concept": h.Concepts.Add(o.Id); break;
                        case "broaderDescriptor" or "broaderQualifier": h.Broader.Add(o.Id); break;
                        case "seeAlso": h.SeeAlso.Add(o.Id); break;
                    }
                else if (t.Predicate.EndsWith("#treeNumber", StringComparison.Ordinal)) h.Trees.Add(t.Object[(t.Object.LastIndexOf('/') + 1)..]);
            }
            else if (kind == 'M')
            {
                if (t.Predicate.EndsWith("#scopeNote", StringComparison.Ordinal) && t.IsLiteral) conceptNote[s.Id] = t.Object;
                else if ((t.Predicate.EndsWith("#term", StringComparison.Ordinal) || t.Predicate.EndsWith("#preferredTerm", StringComparison.Ordinal)) && IdOf(t.Object) is { } term) Put(conceptTerms, s.Id, term.Id);
            }
            else if (kind == 'T')
            {
                if (t.IsLiteral && (t.Predicate.EndsWith("#prefLabel", StringComparison.Ordinal) || t.Predicate.EndsWith("#altLabel", StringComparison.Ordinal))) Put(termLabels, s.Id, t.Object);
            }
            else if (kind == 'C' && t.Is(RdfType)) leftOut++;
        }
        var records = new List<AuthorityRecord>(headings.Count);
        foreach (var (id, h) in headings.OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            if (h.Class is null || string.IsNullOrWhiteSpace(h.Label)) continue;
            var labels = new List<string> { h.Label! };
            foreach (var concept in h.Concepts.Distinct(StringComparer.Ordinal))
                if (conceptTerms.TryGetValue(concept, out var terms))
                    foreach (var term in terms.Distinct(StringComparer.Ordinal))
                        if (termLabels.TryGetValue(term, out var written)) labels.AddRange(written);
            var data = new Dictionary<string, object> { ["mesh"] = id, ["kind"] = h.Class };
            if (h.Trees.Count > 0) data["treeNumbers"] = h.Trees.Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToList();
            if (h.Broader.Count > 0) data["broader"] = h.Broader.Distinct(StringComparer.Ordinal).Select(b => AuthorityUris.Mesh + b).ToList();
            if (h.SeeAlso.Count > 0) data["seeAlso"] = h.SeeAlso.Distinct(StringComparer.Ordinal).Select(b => AuthorityUris.Mesh + b).ToList();
            if (h.PreferredConcept is { } pc && conceptNote.TryGetValue(pc, out var note)) data["scopeNote"] = note.Trim();
            records.Add(new AuthorityRecord(AuthorityUris.Mesh + id, Source, h.Label, labels.Where(l => !string.IsNullOrWhiteSpace(l)).Distinct(StringComparer.Ordinal).ToList(), Kinds[h.Class], null, [], JsonSerializer.Serialize(data), now, version ?? edition));
        }
        return (records, n, leftOut, edition);
    }

    /// <summary>Loads the file, then retires the MeSH records the load did not write (a descriptor NLM withdrew).</summary>
    public async Task<MeshLoadResult> LoadAsync(string path, string? version, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        var started = DateTimeOffset.UtcNow;
        IEnumerable<Triple> Counted()
        {
            long n = 0;
            foreach (var t in NTriples.Read(path))
            {
                ct.ThrowIfCancellationRequested();
                if (++n % 2_000_000 == 0) progress?.Report($"{n:N0} triples read");
                yield return t;
            }
        }
        var (records, triples, leftOut, edition) = Read(Counted(), started.AddSeconds(1), version);
        progress?.Report($"{triples:N0} triples read; {records.Count:N0} records to write");
        async IAsyncEnumerable<AuthorityRecord> All([EnumeratorCancellation] CancellationToken token = default)
        {
            foreach (var r in records) { token.ThrowIfCancellationRequested(); yield return r; }
            await Task.CompletedTask;
        }
        var written = await store.PutAuthoritiesAsync(All(ct), ct);
        if (written > 0) await store.RetireAuthoritiesAsync(Source, started, ct);
        var byKind = records.GroupBy(r => JsonDocument.Parse(r.DataJson!).RootElement.GetProperty("kind").GetString()!).ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal);
        return new MeshLoadResult(triples, written, byKind, leftOut, version ?? edition, DateTimeOffset.UtcNow - started);
    }
}
