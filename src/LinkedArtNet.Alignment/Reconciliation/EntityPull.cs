using System.Text.Json;
using LinkedArtNet.Alignment.Output;
using LinkedArtNet.Alignment.Store;

namespace LinkedArtNet.Alignment.Reconciliation;

/// <summary>One thing a record says an entity is linked to: its name and address there, and the project's own entity for it where the project has one.</summary>
public sealed record PulledValue(string Label, string Uri, string? EntityId, string? EntityLabel);

/// <summary>One kind of statement, in words that read before its values ("born in"), and what is stated.</summary>
public sealed record PulledFact(string Kind, string Says, IReadOnlyList<PulledValue> Values);

/// <summary>
/// What an entity's identifiers link to directly. <paramref name="From"/>: the records the statements were read in.
/// <paramref name="Latitude"/>, <paramref name="Longitude"/>: where a place is, by its gazetteer record; <paramref name="Within"/>
/// the broader place that record gives.
/// </summary>
public sealed record EntityPulled(IReadOnlyList<PulledValue> From, IReadOnlyList<PulledFact> Facts, double? Latitude, double? Longitude, string? PlaceKind, PulledValue? Within, string Credit);

/// <summary>
/// "Pull" (the owner, 2026-12-21): more about an entity from what its identifiers link to at one step, so that a person sees the
/// thing whole, and a mistake shows (a painter born two centuries late, a Cambridge in the wrong country). Read from the store
/// alone: the statements a Wikidata record keeps as its facts (loaded from the dump, twenty kinds whose value is another item),
/// found through any identifier the entity holds; and for a place the coordinates of its gazetteer record. Each value that is an
/// entity of the project is given as that entity. Nothing is asked of any outside service and nothing is written.
/// </summary>
public sealed class EntityPull(IAlignmentStore store)
{
    public const string Credit = "Statements as Wikidata gives them (CC0), read from the copy this workbench holds; a place's position from the Getty Thesaurus of Geographic Names.";

    /// <summary>The kinds in the order they are shown, with the words that read before the values; the choice of kinds is the loader's.</summary>
    public static readonly IReadOnlyList<(string Kind, string Says)> Kinds =
    [
        ("occupation", "occupation"), ("field", "field of work"), ("bornIn", "born in"), ("diedIn", "died in"), ("workedIn", "worked in"), ("citizenOf", "citizen of"),
        ("educatedAt", "studied at"), ("employer", "worked for"), ("memberOf", "member of"), ("movement", "movement"), ("notableWork", "known for"), ("genre", "genre"),
        ("industry", "industry"), ("seat", "based in"), ("foundedBy", "founded by"), ("parent", "part of"), ("replaces", "formerly"), ("replacedBy", "later"),
        ("within", "lies within"), ("country", "country"),
    ];

    public async Task<EntityPulled> ForAsync(Entity e, CancellationToken ct = default)
    {
        // the Wikidata records of the entity: one it holds as an identifier, or one that gives an identifier it holds
        var items = new Dictionary<string, AuthorityRecord>(StringComparer.Ordinal);
        foreach (var q in e.Equivalents)
        {
            if (await store.GetAuthorityAsync(q.Uri, ct) is { Source: "wikidata" } own) items.TryAdd(own.Uri, own);
            foreach (var giving in await store.FindAuthoritiesBySameAsAsync(q.Uri, ct)) if (giving.Source == "wikidata") items.TryAdd(giving.Uri, giving);
        }
        var byKind = new Dictionary<string, List<(string Label, string Uri)>>(StringComparer.Ordinal);
        foreach (var item in items.Values)
        {
            if (item.DataJson is null || !item.DataJson.Contains("\"facts\"", StringComparison.Ordinal)) continue;
            try
            {
                using var doc = JsonDocument.Parse(item.DataJson);
                if (doc.RootElement.ValueKind != JsonValueKind.Object || !doc.RootElement.TryGetProperty("facts", out var facts) || facts.ValueKind != JsonValueKind.Object) continue;
                foreach (var kind in facts.EnumerateObject())
                {
                    if (kind.Value.ValueKind != JsonValueKind.Array) continue;
                    if (!byKind.TryGetValue(kind.Name, out var list)) byKind[kind.Name] = list = [];
                    foreach (var v in kind.Value.EnumerateArray())
                    {
                        if (v.ValueKind != JsonValueKind.Object || !v.TryGetProperty("q", out var q) || q.GetString() is not { Length: > 0 } id) continue;
                        var uri = "http://www.wikidata.org/entity/" + id;
                        if (list.All(x => x.Uri != uri)) list.Add((v.TryGetProperty("l", out var l) && l.GetString() is { Length: > 0 } label ? label : id, uri));
                    }
                }
            }
            catch (JsonException) { }
        }
        var mine = new Dictionary<string, Entity?>(StringComparer.Ordinal);
        async Task<PulledValue> ValueAsync(string label, string uri)
        {
            if (!mine.TryGetValue(uri, out var entity)) mine[uri] = entity = await OwnAsync(uri, e, ct);
            return new(label, uri, entity?.Id, entity?.Label);
        }
        var said = new List<PulledFact>();
        foreach (var (kind, says) in Kinds)
        {
            if (!byKind.TryGetValue(kind, out var values)) continue;
            var list = new List<PulledValue>();
            foreach (var (label, uri) in values) list.Add(await ValueAsync(label, uri));
            said.Add(new(kind, says, list));
        }
        PlaceFacts? place = e.Class == EntityClass.Place ? await new EntityOutput(store).PlaceFactsAsync(e, e.Dataset, ct) : null;
        return new([.. items.Values.Select(i => new PulledValue(i.Label ?? i.Uri, i.Uri, null, null))], said, place?.Latitude, place?.Longitude, place?.PlaceTypeLabel,
            place?.Within is { } within ? new(within.Label ?? within.Id, within.Id, within.Id.StartsWith("http://vocab.getty.edu/", StringComparison.Ordinal) ? null : within.Id, within.Label) : null, Credit);
    }

    /// <summary>The project's entity for a Wikidata item: one that holds the item, or one that holds an identifier the item gives; never the entity asked about.</summary>
    private async Task<Entity?> OwnAsync(string uri, Entity asked, CancellationToken ct)
    {
        bool Fits(Entity x) => x.Dataset == asked.Dataset && x.MergedInto is null && x.Id != asked.Id;
        if ((await store.FindEntitiesByEquivalentAsync(uri, ct)).FirstOrDefault(Fits) is { } direct) return direct;
        if (await store.GetAuthorityAsync(uri, ct) is not { } item) return null;
        foreach (var same in item.SameAs)
            if ((await store.FindEntitiesByEquivalentAsync(same, ct)).FirstOrDefault(Fits) is { } through) return through;
        return null;
    }
}
