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
    IReadOnlyList<(Entity Entity, int Strings, int Records)> Merge, IReadOnlyList<FamilyStanding> Housed, string? Held)
{
    /// <summary>The thing's strings that wait for a person (a house rule's left out): for a held thing, where the desk can decide the first.</summary>
    public IReadOnlyList<FamilyStanding> Waiting { get; init; } = [];

    /// <summary>
    /// The thing's strings no matching has yet read: they have no decision at all, and a decision here needs one to stand on. They
    /// are no part of <see cref="Decide"/>: the next matching decides them, or the desk.
    /// </summary>
    public IReadOnlyList<FamilyStanding> NotMatched { get; init; } = [];
}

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

/// <summary>Where one identifier of a mixed entity would go.</summary>
/// <param name="Owner">The thing, or the name standing apart, that the identifier's own record is named as; null where it is named as none.</param>
/// <param name="To">The entity it would go to: the one that owner already stands on elsewhere; null with <paramref name="New"/> where a new entity is made for it; null without, where it stays.</param>
public sealed record IdentifierMove(string Uri, string? Label, string? Owner, Entity? To, bool New);

/// <summary>Where the strings of one side of a mixed entity would go.</summary>
public sealed record SideMove(PartSide Side, Entity? To, bool New, bool Reopened);

/// <summary>
/// What would be done with an entity whose identifiers belong to more than one thing a person kept as different, or to a thing
/// that no longer stands on it: the entity keeps its biggest side and that side's identifiers; each other identifier follows the
/// thing it is named as, to that thing's entity or to a new one; each other side's strings follow.
/// </summary>
/// <param name="Relabel">The label the entity would take, where its own is a name of a side that leaves.</param>
public sealed record DividePlan(string Family, Entity Entity, PartSide Keeper, IReadOnlyList<IdentifierMove> Identifiers, IReadOnlyList<SideMove> Sides, string? Relabel);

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
                // a house string's OWN decision is only what a record falls back to, and the rule leaves no record to it; but it is
                // what the entity's page and the check count, and an old one may stand on another body (a 2024 override on the
                // holding company). It is brought to the thing's entity with the rest: deciding a string again touches no record
                // decision (they are closed only by a later decision of the same record, or by undoing).
                var standing = t.Strings.Where(s => s.Entity is not null && !t.Waiting.Contains(s) && s.Method != FamilyCheck.ByRecord).ToList();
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
                // a string no matching has read has no decision to stand another on: it is said apart, not counted as work to be done here
                // (the plan used to count it and the carrying out passed it over in silence; found by a test, 2026-12-16)
                var notMatched = waiting.Where(s => s.Method == "undecided").ToList();
                plans.Add(new ThingPlan(check.Rule.Key, t.Thing, target, why, target is null ? [] : [.. waiting.Except(notMatched)], move, merge, byRecord, held) { Waiting = waiting, NotMatched = notMatched });
            }
        // two things a person kept as different, to stand on one entity: nothing is added to that entity until they are parted.
        // Only the things of ONE family were kept as different: two families say nothing of each other (a body and its
        // abbreviation come out as two families, and their things may rightly share an entity).
        foreach (var shared in plans.Where(p => p.Target is not null).GroupBy(p => (p.Family, p.Target!.Id)).Where(g => g.Count() > 1).ToList())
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
            // a house rule's string is left to the rule, but for one case: where it stands on the rule's own DEFAULT body, it is that
            // body's side here, so that an entity holding the default house's identifier and another house's is seen as two things
            // (the London house and the New York one on one entity: every record of either place fell on the same body)
            bool OnItsDefault(FamilyStanding s) => housed.TryGetValue(string.Join(' ', Families.Fold(s.String.Raw)), out var h) && (h.NoPlace ?? h.Otherwise) is { } uri
                && s.Entity is not null && s.Entity.Equivalents.Any(q => q.Uri == uri);
            var onEntities = rule.Names.SelectMany(n => check.Standing[n].Where(s => !Waits(s) && (!Housed(s) || OnItsDefault(s))).Select(s => (Name: n, Standing: s)))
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

    /// <summary>
    /// DIVIDE: for each entity that holds what was kept as different, every identifier follows the thing it is named as (the
    /// owner, 2026-12-02: "yes go ahead"). The entity is kept by its side of most records. An identifier named as another thing
    /// of the family goes to the entity that thing stands on elsewhere, or to a new entity made for it where it stands nowhere
    /// else; an identifier named as nothing in the family stays. A leaving side's strings go with its identifiers; a leaving side
    /// that no identifier is named as is taken off and decided again. Nothing is changed here.
    /// </summary>
    public async Task<IReadOnlyList<DividePlan>> PlanDivideAsync(string dataset, ProjectManifest manifest, CancellationToken ct = default)
    {
        var parts = await PlanPartAsync(dataset, manifest, ct);
        var checks = (await FamilyCheck.RunAsync(store, dataset, manifest, ct)).ToDictionary(c => c.Rule.Key, StringComparer.Ordinal);
        var plans = new List<DividePlan>();
        foreach (var part in parts)
        {
            var check = checks[part.Family];
            var rule = check.Rule;
            // the entity is kept by the side a house rule's default identifier is named as, where there is one (the rule sends its
            // records there, and its strings are not moved); otherwise by the side of most records
            var defaults = manifest.Houses.Select(h => h.NoPlace ?? h.Otherwise).Where(u => u is not null).ToHashSet(StringComparer.Ordinal);
            var keeper = part.Sides.FirstOrDefault(s => s.Claims.Any(defaults.Contains)) ?? part.Sides.OrderByDescending(s => s.Records).First();
            // every owner the family offers: its things, and its names that stand apart
            var owners = rule.Things.Select(t => (Name: t.Name, Names: t.Names.ToHashSet(StringComparer.Ordinal), IsThing: true))
                .Concat(rule.Names.Where(n => rule.ThingOf(n) is null).Select(n => (Name: check.Standing[n].FirstOrDefault()?.String.Raw ?? n, Names: new HashSet<string>(StringComparer.Ordinal) { n }, IsThing: false))).ToList();
            (string Name, HashSet<string> Names, bool IsThing)? OwnerOf(string? label)
            {
                if (label is null) return null;
                var plain = string.Join(' ', Families.Fold(label));
                var bare = string.Join(' ', Families.Fold(System.Text.RegularExpressions.Regex.Replace(label, @"\s*\([^)]*\)", "")));
                foreach (var o in owners) if (o.Names.Contains(plain) || o.Names.Contains(bare)) return o;
                return null;
            }
            // where an owner stands apart from this entity: the entity holding most of its records elsewhere
            Entity? Elsewhere(HashSet<string> names) => names.SelectMany(n => check.Standing.GetValueOrDefault(n) ?? [])
                .Where(s => s.Entity is not null && s.Entity.Id != part.Entity.Id && s.Method is not (DecisionMethod.Queued or DecisionMethod.Minted or FamilyCheck.ByRecord))
                .GroupBy(s => s.Entity!.Id, StringComparer.Ordinal).OrderByDescending(g => g.Sum(s => s.Records)).Select(g => g.First().Entity).FirstOrDefault();

            var identifiers = new List<IdentifierMove>();
            foreach (var (uri, label) in part.Identifiers)
            {
                var owner = OwnerOf(label);
                if (owner is null || owner.Value.Name == keeper.Name) { identifiers.Add(new IdentifierMove(uri, label, owner?.Name, null, false)); continue; }
                var to = Elsewhere(owner.Value.Names);
                identifiers.Add(new IdentifierMove(uri, label, owner.Value.Name, to, to is null));
            }
            var sides = new List<SideMove>();
            foreach (var side in part.Sides.Where(s => s != keeper))
            {
                var its = identifiers.Where(i => i.Owner == side.Name).ToList();
                if (its.Count > 0) sides.Add(new SideMove(side, its[0].To, its[0].New, false));
                else sides.Add(new SideMove(side, null, false, true));
            }
            if (identifiers.All(i => i.To is null && !i.New) && sides.Count == 0) continue;
            // its label is a leaving side's name: it takes the name its own first identifier is known by
            var labelKey = part.Entity.Label is null ? "" : string.Join(' ', Families.Fold(part.Entity.Label));
            var leavingNames = identifiers.Where(i => i.To is not null || i.New).Select(i => i.Label is null ? "" : string.Join(' ', Families.Fold(System.Text.RegularExpressions.Regex.Replace(i.Label, @"\s*\([^)]*\)", "")))).ToHashSet(StringComparer.Ordinal);
            var relabel = leavingNames.Contains(labelKey) ? identifiers.FirstOrDefault(i => i.To is null && !i.New && i.Owner == keeper.Name)?.Label ?? keeper.Name : null;
            plans.Add(new DividePlan(part.Family, part.Entity, keeper, identifiers, sides, relabel));
        }
        return plans;
    }

    /// <summary>
    /// Carries the dividing out, an entity at a time: identifiers taken off and put on the entity they belong to (a new one made
    /// from the first of them where there is none), the leaving sides' strings decided onto it, those with nowhere to go taken
    /// off and decided again, the entity relabelled where its label left with a side, and a note on the entity of what was done.
    /// </summary>
    public async Task<(int Identifiers, int Strings, int Reopened, int Made)> ApplyDivideAsync(string dataset, ProjectManifest manifest, IReadOnlyList<DividePlan> plans, CancellationToken ct = default)
    {
        int identifiers = 0, strings = 0, reopened = 0, made = 0;
        foreach (var plan in plans)
        {
            var by = manifest.Families.LastOrDefault(f => f.Key == plan.Family)?.By ?? "families";
            var home = new Dictionary<string, Entity>(StringComparer.Ordinal);   // owner name to the entity its identifiers and strings go to
            var said = new List<string>();
            foreach (var group in plan.Identifiers.Where(i => i.To is not null || i.New).GroupBy(i => i.Owner!, StringComparer.Ordinal))
            {
                var held = plan.Entity.Equivalents.ToDictionary(q => q.Uri, StringComparer.Ordinal);
                Entity? target = group.First().To;
                foreach (var i in group)
                {
                    if (!await store.RemoveEquivalentAsync(plan.Entity.Id, i.Uri, ct)) continue;
                    if (target is null)
                    {
                        // a new entity, made from this identifier as any accepted record makes one; read as one of the side's own strings is
                        var side = plan.Sides.FirstOrDefault(s => s.Side.Name == group.Key)?.Side;
                        var reading = side is not null ? reconciler.Read(side.Strings[0].String)
                            : reconciler.Read(new SourceString(0, dataset, plan.Keeper.Strings[0].String.Context, i.Label ?? group.Key, StringKey.Normalise(i.Label ?? group.Key), null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, 1));
                        target = await reconciler.EntityForUriAsync(dataset, i.Uri, reading, null, ct);
                        made++;
                    }
                    else await store.AddEquivalentAsync(target.Id, held[i.Uri], ct);
                    identifiers++;
                }
                if (target is null) continue;
                home[group.Key] = target;
                said.Add($"{group.Count()} identifier{(group.Count() == 1 ? "" : "s")} named as \"{group.Key}\" moved to {target.Label} ({target.Id})");
            }
            foreach (var move in plan.Sides)
            {
                var ids = move.Side.Strings.Select(s => s.String.Id).ToList();
                if (home.TryGetValue(move.Side.Name, out var target))
                {
                    foreach (var id in ids)
                    {
                        try { await desk.SameAsAsync(dataset, id, target.Id, by, $"\"{move.Side.Name}\" is its own thing, as kept on the Families page (family \"{plan.Family}\"): taken off {plan.Entity.Label}", ct); strings++; }
                        catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException or ArgumentException) { }
                    }
                }
                else reopened += await curation.ReopenAsync(dataset, ids, by, plan.Entity.Id, ct, decideAfresh: true);
            }
            if (plan.Relabel is { Length: > 0 } label)
            {
                try { await curation.SetLabelAsync(dataset, plan.Entity.Id, label, by, ct); said.Add($"relabelled \"{label}\" (it was \"{plan.Entity.Label}\", a name that left with a side)"); }
                catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException or ArgumentException) { }
            }
            if (said.Count > 0) await store.AddNoteAsync(dataset, plan.Entity.Id, by, $"Divided by what was kept on the Families page (family \"{plan.Family}\"): {string.Join("; ", said)}.", ct);
        }
        return (identifiers, strings, reopened, made);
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
    /// <summary>How the note begins that says an entity was made one from several by what a person kept of a family.</summary>
    public const string MergedByFamily = "Its names were said to be one thing on the Families page";

    public async Task<(int Decided, int Moved, int Merged)> ApplyAsync(string dataset, ProjectManifest manifest, IReadOnlyList<ThingPlan> plans, CancellationToken ct = default)
    {
        int decided = 0, moved = 0, merged = 0;
        foreach (var plan in plans.Where(p => p.Target is not null))
        {
            var by = manifest.Families.LastOrDefault(f => f.Key == plan.Family)?.By ?? "families";
            var note = $"one thing with \"{plan.Thing.Name}\", as kept on the Families page (family \"{plan.Family}\")";
            var mergedHere = 0;
            foreach (var (entity, _, _) in plan.Merge)
            {
                try { await curation.MergeAsync(dataset, entity.Id, plan.Target!.Id, by, ct: ct); merged++; mergedHere++; }
                catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException or ArgumentException) { }
            }
            // why the entity now holds the records of several names: said once, where its page is read (a usability run, 2026-12-23:
            // one firm with eight records of one authority, "is one firm eight authority records?")
            if (mergedHere > 0)
                await store.AddNoteAsync(dataset, plan.Target!.Id, by, $"{MergedByFamily} (family \"{plan.Family}\"): {mergedHere} entit{(mergedHere == 1 ? "y" : "ies")} merged in, each with the authority records of its own name.", ct);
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
