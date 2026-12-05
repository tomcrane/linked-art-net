using LinkedArtNet.Alignment.Store;

namespace LinkedArtNet.Alignment.Reconciliation;

/// <summary>A kept relation as one body sees it: what it says from this end, and the body at the other end.</summary>
/// <param name="Says">The relation in words, read from this body ("is a branch ... of", "has as a branch ...").</param>
/// <param name="OtherLabel">The other body's name as written.</param>
/// <param name="Other">The project's entity the other body's name stands on, where it stands on one.</param>
public sealed record ConnectedBody(string Family, FamilyRelation Relation, bool Outgoing, string Says, string OtherLabel, Entity? Other);

/// <summary>
/// The kept relations of the families that touch an entity, for its page (the owner, 2026-12-02: "do we need anything on entity
/// pages to allow humans to both see these new relationships"). A relation is kept between NAMES of a family; an entity is where
/// those names' strings stand: so the entity's own strings are folded to names, a name stands for the whole thing it was put in,
/// and the other end is looked for among the project's strings by the name as written. Reads only.
/// </summary>
public static class FamilyRelations
{
    /// <summary>
    /// The entity a string stands on: its decision's; or, for a name decided RECORD BY RECORD (which has no one entity), the
    /// entity most of its records were given ("Christie, Manson &amp; Woods": every record the one general Christie's).
    /// </summary>
    private static async Task<Entity?> EntityOfStringAsync(IAlignmentStore store, long stringId, CancellationToken ct)
    {
        var decision = await store.DecisionForAsync(stringId, ct);
        var id = decision?.EntityId;
        if (id is null && decision is not null)
            id = (await store.RecordDecisionsForStringAsync(stringId, ct)).Where(d => d.EntityId is not null).GroupBy(d => d.EntityId!)
                .OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).FirstOrDefault()?.Key;
        return id is null ? null : await store.ResolveEntityAsync(id, ct);
    }

    /// <summary>The kept relations of a whole project by the entity at either end, for the output, and what could not be tied to an entity.</summary>
    /// <param name="NoEntity">Relations neither of whose ends stands on an entity.</param>
    /// <param name="OtherHasNone">Relations with one end on an entity and the other only a name.</param>
    /// <param name="OneEntity">Relations both of whose ends stand on ONE entity (one body under two names: nothing to say between entities).</param>
    public sealed record OfProject(IReadOnlyDictionary<string, List<ConnectedBody>> ByEntity, int Relations, int NoEntity, int OtherHasNone, int OneEntity);

    public static async Task<OfProject> ForProjectAsync(IAlignmentStore store, string dataset, ProjectManifest manifest, CancellationToken ct = default)
    {
        var byEntity = new Dictionary<string, List<ConnectedBody>>(StringComparer.Ordinal);
        int relations = 0, noEntity = 0, otherHasNone = 0, oneEntity = 0;
        var (bodies, _) = FamilyFields.Of(manifest);
        var found = new Dictionary<string, Entity?>(StringComparer.Ordinal);
        async Task<Entity?> EntityOfAsync(string label)
        {
            if (label.Length == 0) return null;
            if (found.TryGetValue(label, out var known)) return known;
            Entity? e = null;
            foreach (var field in bodies)
            {
                if (await store.FindSourceStringAsync(dataset, field, label, ct) is not { } s) continue;
                if (await EntityOfStringAsync(store, s.Id, ct) is { } on) { e = on; break; }
            }
            return found[label] = e;
        }
        void Add(string id, ConnectedBody c)
        {
            if (!byEntity.TryGetValue(id, out var list)) byEntity[id] = list = [];
            if (!list.Any(x => x.Outgoing == c.Outgoing && x.Relation.Kind == c.Relation.Kind && (x.Other?.Id ?? x.OtherLabel.ToLowerInvariant()) == (c.Other?.Id ?? c.OtherLabel.ToLowerInvariant()))) list.Add(c);
        }
        foreach (var family in manifest.Families.Where(f => f.Relations is { Count: > 0 }))
            foreach (var r in family.Relations!)
            {
                relations++;
                var fromLabel = r.FromLabel.Length > 0 ? r.FromLabel : r.From;
                var (from, to) = (await EntityOfAsync(fromLabel), await EntityOfAsync(r.ToLabel));
                if (from is null && to is null) { noEntity++; continue; }
                if (from?.Id == to?.Id) { oneEntity++; continue; }
                if (from is null || to is null) otherHasNone++;
                if (from is not null) Add(from.Id, new ConnectedBody(family.Key, r, true, FamilyRelation.Says(r.Kind), r.ToLabel, to));
                if (to is not null) Add(to.Id, new ConnectedBody(family.Key, r, false, FamilyRelation.SaysBack(r.Kind), fromLabel, from));
            }
        return new(byEntity, relations, noEntity, otherHasNone, oneEntity);
    }

    public static async Task<IReadOnlyList<ConnectedBody>> ForEntityAsync(IAlignmentStore store, string dataset, ProjectManifest manifest, Entity entity, IEnumerable<SourceString> itsStrings, CancellationToken ct = default)
    {
        var families = manifest.Families.Where(f => f.Relations is { Count: > 0 }).ToList();
        if (families.Count == 0) return [];
        var mine = FamilyFields.Names(manifest, itsStrings.Select(s => (s.Id, s.Context, s.Raw, 0))).Select(n => string.Join(' ', Families.Fold(n.Raw))).ToHashSet(StringComparer.Ordinal);
        var (bodies, _) = FamilyFields.Of(manifest);
        var found = new Dictionary<string, Entity?>(StringComparer.Ordinal);
        async Task<Entity?> EntityOfAsync(string label)
        {
            if (label.Length == 0) return null;
            if (found.TryGetValue(label, out var known)) return known;
            Entity? e = null;
            foreach (var field in bodies)
            {
                if (await store.FindSourceStringAsync(dataset, field, label, ct) is not { } s) continue;
                if (await EntityOfStringAsync(store, s.Id, ct) is { } on) { e = on; break; }
            }
            return found[label] = e;
        }
        var list = new List<ConnectedBody>();
        foreach (var family in families)
        {
            // a name stands for its thing: a relation told of one spelling holds for the body under all of them
            IEnumerable<string> Thing(string name) => family.ThingOf(name)?.Names ?? [name];
            foreach (var r in family.Relations!)
            {
                var from = Thing(r.From).Any(mine.Contains);
                var to = r.To is not null && Thing(r.To).Any(mine.Contains);
                if (from == to) continue;   // neither end is this entity, or both are (one body under two of its names)
                var otherLabel = from ? r.ToLabel : r.FromLabel.Length > 0 ? r.FromLabel : r.From;
                var other = await EntityOfAsync(otherLabel);
                if (other?.Id == entity.Id) continue;
                list.Add(new ConnectedBody(family.Key, r, from, from ? FamilyRelation.Says(r.Kind) : FamilyRelation.SaysBack(r.Kind), otherLabel, other));
            }
        }
        return list.DistinctBy(c => (c.Outgoing, c.Relation.Kind, c.Other?.Id ?? c.OtherLabel.ToLowerInvariant())).ToList();
    }
}
