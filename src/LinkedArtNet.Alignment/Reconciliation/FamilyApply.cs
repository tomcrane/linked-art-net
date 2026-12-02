using LinkedArtNet.Alignment.Store;

namespace LinkedArtNet.Alignment.Reconciliation;

/// <summary>What would be done for one thing a person said is one.</summary>
/// <param name="Target">The entity the thing's names are to stand on; null where none can be named yet.</param>
/// <param name="Why">Why that entity: the one of most records, or a house rule's own.</param>
/// <param name="Decide">Strings waiting or on a placeholder that would go onto the target.</param>
/// <param name="Move">Strings standing on another entity that also holds names outside the thing: they alone would move.</param>
/// <param name="Merge">Entities holding nothing but this thing's names: they would be merged into the target, their identifiers with them.</param>
/// <param name="Housed">Strings a house rule decides record by record: left to it.</param>
/// <param name="Held">What stops it, where something does.</param>
public sealed record ThingPlan(string Family, FamilyThing Thing, Entity? Target, string Why, IReadOnlyList<FamilyStanding> Decide, IReadOnlyList<(FamilyStanding String, Entity From)> Move,
    IReadOnlyList<(Entity Entity, int Strings, int Records)> Merge, IReadOnlyList<FamilyStanding> Housed, string? Held);

/// <summary>
/// The first two acts on what was said of the families: JOIN (a thing's names on one entity) and DECIDE (its waiting names follow),
/// planned without changing anything and carried out only when asked (the owner, 2026-12-02: "yes" to each as a dry run first).
/// Cautious by rule: an entity that holds ONLY the thing's names is merged into the target and its identifiers kept; an entity that
/// also holds names outside the thing is another body, or a mixture, and only the thing's own strings leave it; a name a house rule
/// decides record by record is left to the rule, and a thing with such a name takes the rule's own default as its entity; a thing
/// none of whose names is decided is left for the desk to begin. PARTING what was kept apart is not done here.
/// </summary>
public sealed class FamilyApply(IAlignmentStore store, Reconciler reconciler, ReviewService desk, CurationService curation)
{
    public async Task<IReadOnlyList<ThingPlan>> PlanAsync(string dataset, ProjectManifest manifest, CancellationToken ct = default)
    {
        var plans = new List<ThingPlan>();
        var housed = manifest.Houses.SelectMany(h => h.Strings.Select(s => (Name: string.Join(' ', Families.Fold(s)), House: h))).GroupBy(x => x.Name, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First().House, StringComparer.Ordinal);
        var strings = new Dictionary<string, IReadOnlyList<DecidedString>>(StringComparer.Ordinal);
        foreach (var check in await FamilyCheck.RunAsync(store, dataset, manifest, ct))
            foreach (var t in check.Things)
            {
                // a string a house rule covers, in a field the rule covers, is decided record by record whatever its own decision
                // says (that is only what a record falls back to): it is left to the rule, standing or waiting
                bool Housed(FamilyStanding s) => s.Method == FamilyCheck.ByRecord
                    || (housed.TryGetValue(string.Join(' ', Families.Fold(s.String.Raw)), out var h) && h.Fields.Contains(s.String.Context, StringComparer.Ordinal));
                var byRecord = t.Strings.Where(Housed).ToList();
                var waiting = t.Waiting.Where(s => !Housed(s)).ToList();
                var standing = t.Strings.Where(s => s.Entity is not null && !t.Waiting.Contains(s) && !Housed(s)).ToList();
                Entity? target = null; var why = ""; string? held = null;
                if (t.Thing.Names.Select(n => housed.GetValueOrDefault(n)).FirstOrDefault(h => h is not null) is { } house)
                {
                    // the house's own default body is this thing's entity: where a record names no other place, the rule sends it there
                    var uri = house.NoPlace ?? house.Otherwise;
                    target = uri is null ? null : (await store.FindEntitiesByEquivalentAsync(uri, ct)).FirstOrDefault(e => e.Dataset == dataset && e.MergedInto is null);
                    why = $"the house rule \"{house.Name}\" sends a record of no other place here";
                    if (target is null) held = $"the house rule \"{house.Name}\" has no entity for its default yet";
                }
                else if (t.Entities.Count > 0)
                {
                    target = t.Entities.OrderByDescending(e => e.Records).ThenByDescending(e => e.Entity.Equivalents.Count).First().Entity;
                    why = "it holds most of the thing's records";
                }
                else held = "none of its names is decided yet: the desk decides the first and the rest follow";

                var merge = new List<(Entity, int, int)>(); var move = new List<(FamilyStanding, Entity)>();
                if (target is not null)
                    foreach (var group in standing.Where(s => s.Entity!.Id != target.Id).GroupBy(s => s.Entity!.Id, StringComparer.Ordinal))
                    {
                        var entity = group.First().Entity!;
                        if (!strings.TryGetValue(entity.Id, out var all)) strings[entity.Id] = all = await store.StringsForEntityAsync(entity.Id, 2000, ct);
                        var mine = group.Select(s => s.String.Id).ToHashSet();
                        // does the entity hold anything that is not this thing's? by the strings themselves, in every field
                        var others = all.Where(x => !mine.Contains(x.String.Id) && !t.Thing.Names.Contains(string.Join(' ', Families.Fold(x.String.Raw)), StringComparer.Ordinal)).ToList();
                        if (others.Count == 0) merge.Add((entity, group.Count(), group.Sum(s => s.Records)));
                        else move.AddRange(group.Select(s => (s, entity)));
                    }
                plans.Add(new ThingPlan(check.Rule.Key, t.Thing, target, why, target is null ? [] : waiting, move, merge, byRecord, held));
            }
        // two things a person kept as different, to stand on one entity: nothing is added to that entity until they are parted
        foreach (var shared in plans.Where(p => p.Target is not null).GroupBy(p => p.Target!.Id, StringComparer.Ordinal).Where(g => g.Count() > 1).ToList())
            foreach (var p in shared.ToList())
            {
                var others = string.Join("; ", shared.Where(o => o != p).Select(o => $"\"{o.Thing.Name}\""));
                plans[plans.IndexOf(p)] = p with { Target = null, Decide = [], Move = [], Merge = [], Held = $"it would stand on \"{p.Target!.Label}\", where {others} would stand too: things kept as different, to be parted first" };
            }
        return plans;
    }

    /// <summary>Carries a plan out: the waiting and the moved strings are decided onto the target as the person who kept the family, and the entities that held nothing else are merged into it.</summary>
    public async Task<(int Decided, int Moved, int Merged)> ApplyAsync(string dataset, ProjectManifest manifest, IReadOnlyList<ThingPlan> plans, CancellationToken ct = default)
    {
        int decided = 0, moved = 0, merged = 0;
        foreach (var plan in plans.Where(p => p.Target is not null))
        {
            var by = manifest.Families.LastOrDefault(f => f.Key == plan.Family)?.By ?? "families";
            var note = $"one thing with \"{plan.Thing.Name}\", as kept on the Families page (family \"{plan.Family}\")";
            foreach (var (entity, _, _) in plan.Merge)
            {
                try { await curation.MergeAsync(dataset, entity.Id, plan.Target!.Id, by, ct: ct); merged++; }
                catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException or ArgumentException) { }
            }
            foreach (var s in plan.Decide.Select(x => (x.String.Id, Moved: false)).Concat(plan.Move.Select(x => (x.String.String.Id, Moved: true))))
            {
                try { await desk.SameAsAsync(dataset, s.Id, plan.Target!.Id, by, note, ct); if (s.Moved) moved++; else decided++; }
                catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException or ArgumentException) { }
            }
        }
        _ = reconciler;
        return (decided, moved, merged);
    }
}
