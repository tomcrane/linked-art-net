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

/// <summary>One side of an entity that holds what a person kept as different: a thing, or a name standing apart, with its strings there.</summary>
/// <param name="Claims">The entity's identifiers whose own record is named as one of this side's names.</param>
public sealed record PartSide(string Name, bool IsThing, IReadOnlyList<FamilyStanding> Strings, IReadOnlyList<string> Claims)
{
    public int Records => Strings.Sum(s => s.Records);
}

/// <summary>What would be done with an entity that holds two or more things a person kept as different.</summary>
/// <param name="Identifiers">The entity's identifiers, each with its source's own name for it.</param>
/// <param name="Keeper">The side the entity is; null where it cannot be told.</param>
/// <param name="Leaving">The strings of the other sides: taken off the entity and decided again without it.</param>
/// <param name="Held">Why nothing is done, where nothing is: the identifiers belong to more than one side, and a person must divide them.</param>
public sealed record PartPlan(string Family, Entity Entity, IReadOnlyList<(string Uri, string? Label)> Identifiers, IReadOnlyList<PartSide> Sides, PartSide? Keeper, string Why,
    IReadOnlyList<FamilyStanding> Leaving, string? Held);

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

    /// <summary>
    /// PART: the entities that hold what a person kept as different (two things, or a thing and a name apart). An entity IS what its
    /// identifiers say: where every identifier whose source names it as one of the family's names points to ONE side, that side
    /// keeps the entity and the others' strings leave; where none does, the side of most records keeps it, said as a guess; where
    /// the identifiers point to two sides the entity is a mixture of two bodies and is HELD for a person to divide. Strings a house
    /// rule decides are no part of this. Nothing is changed here.
    /// </summary>
    public async Task<IReadOnlyList<PartPlan>> PlanPartAsync(string dataset, ProjectManifest manifest, CancellationToken ct = default)
    {
        var housed = manifest.Houses.SelectMany(h => h.Strings.Select(s => (Name: string.Join(' ', Families.Fold(s)), House: h))).GroupBy(x => x.Name, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First().House, StringComparer.Ordinal);
        bool Housed(FamilyStanding s) => s.Method == FamilyCheck.ByRecord
            || (housed.TryGetValue(string.Join(' ', Families.Fold(s.String.Raw)), out var h) && h.Fields.Contains(s.String.Context, StringComparer.Ordinal));
        static bool Waits(FamilyStanding s) => s.Method is DecisionMethod.Queued or DecisionMethod.Minted or "undecided" || s.Entity is null;
        var plans = new List<PartPlan>();
        foreach (var check in await FamilyCheck.RunAsync(store, dataset, manifest, ct))
        {
            var rule = check.Rule;
            var onEntities = rule.Names.SelectMany(n => check.Standing[n].Where(s => !Waits(s) && !Housed(s)).Select(s => (Name: n, Standing: s)))
                .GroupBy(x => x.Standing.Entity!.Id, StringComparer.Ordinal);
            foreach (var group in onEntities)
            {
                var entity = group.First().Standing.Entity!;
                // a side is a thing, or a name that stands apart
                var sides = group.GroupBy(x => rule.ThingOf(x.Name)?.Name ?? "\u0000" + x.Name, StringComparer.Ordinal).ToList();
                if (sides.Count < 2) continue;
                var identifiers = new List<(string, string?)>();
                foreach (var q in entity.Equivalents) identifiers.Add((q.Uri, (await store.GetAuthorityAsync(q.Uri, ct))?.Label));
                var made = sides.Select(side =>
                {
                    var isThing = !side.Key.StartsWith('\u0000');
                    var names = side.Select(x => x.Name).Concat(isThing ? rule.Things.First(t => t.Name == side.Key).Names : []).ToHashSet(StringComparer.Ordinal);
                    // an identifier is this side's when its source's own name for it, with or without what stands in brackets, is one of the side's names
                    var claims = identifiers.Where(i => i.Item2 is { } label && (names.Contains(string.Join(' ', Families.Fold(label))) || names.Contains(string.Join(' ', Families.Fold(System.Text.RegularExpressions.Regex.Replace(label, @"\s*\([^)]*\)", ""))))))
                        .Select(i => i.Item1).ToList();
                    return new PartSide(isThing ? side.Key : side.First().Standing.String.Raw, isThing, side.Select(x => x.Standing).ToList(), claims);
                }).OrderByDescending(s => s.Records).ToList();
                var claiming = made.Where(s => s.Claims.Count > 0).ToList();
                PartSide? keeper = null; var why = ""; string? held = null;
                if (claiming.Count == 1) { keeper = claiming[0]; why = $"{keeper.Claims.Count} of the entity's identifiers are named as it, and none as another side"; }
                else if (claiming.Count == 0) { keeper = made[0]; why = "no identifier of the entity is named as any side: it holds most of the records here (a guess, to be looked at)"; }
                else held = $"its identifiers are named as {claiming.Count} sides ({string.Join("; ", claiming.Select(s => $"{s.Name}: {s.Claims.Count}"))}): a mixture of bodies, for a person to divide";
                plans.Add(new PartPlan(rule.Key, entity, identifiers, made, keeper, why, keeper is null ? [] : made.Where(s => s != keeper).SelectMany(s => s.Strings).ToList(), held));
            }
        }
        return plans;
    }

    /// <summary>Carries the parting out: the leaving strings are taken off the entity and decided again without it, with a note on the entity.</summary>
    public async Task<int> ApplyPartAsync(string dataset, ProjectManifest manifest, IReadOnlyList<PartPlan> plans, CancellationToken ct = default)
    {
        var left = 0;
        foreach (var plan in plans.Where(p => p.Keeper is not null && p.Leaving.Count > 0))
        {
            var by = manifest.Families.LastOrDefault(f => f.Key == plan.Family)?.By ?? "families";
            left += await curation.ReopenAsync(dataset, plan.Leaving.Select(s => s.String.Id).ToList(), by, plan.Entity.Id, ct, decideAfresh: true);
        }
        return left;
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
