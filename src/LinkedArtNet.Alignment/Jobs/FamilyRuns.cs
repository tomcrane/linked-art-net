using LinkedArtNet.Alignment.Reconciliation;
using LinkedArtNet.Alignment.Store;

namespace LinkedArtNet.Alignment.Jobs;

/// <summary>
/// The steps that carry out what a person said of a project's families of names, and the sixth check's list: each written once,
/// for the terminal's commands and the job that builds a project (the API split, piece 2, 2026-12-08). The bodies were Align's;
/// what they said to the console they now say to <c>say</c>.
/// </summary>
public static class FamilyRuns
{
    /// <summary>The house rules of the manifest: what each decides, record by record; with <paramref name="apply"/> the records are decided.</summary>
    public static async Task<IReadOnlyList<HouseOutcome>> HouseRulesAsync(IAlignmentStore store, string dataset, ProjectManifest manifest, Reconciler reconciler, bool apply, Action<string> say, CancellationToken ct = default)
    {
        var outcomes = await new HouseRules(store, reconciler).RunAsync(dataset, manifest.Houses, apply, ct);
        foreach (var o in outcomes)
        {
            var standing = await store.DecisionForAsync(o.String.Id);
            say($"{o.House}: \"{o.String.Raw}\" in {o.String.Context} (stands by {standing?.Method ?? "nothing"}): {o.ByTarget.Values.Sum():N0} records the rule decides, {o.PlacesLeft.Values.Sum():N0} it leaves, {o.ByAPerson:N0} a person has decided" + (apply ? $"; {o.Decided:N0} decided now" : ""));
            foreach (var (target, n) in o.ByTarget.OrderByDescending(kv => kv.Value))
                say($"    {n,6:N0}  {(await store.GetAuthorityAsync(target))?.Label ?? target}");
            foreach (var (place, n) in o.PlacesLeft.OrderByDescending(kv => kv.Value).Take(12))
                say($"    {n,6:N0}  LEFT, the place \"{place}\" is not in the rule");
        }
        if (!apply) say("nothing changed (--apply decides the records).");
        return outcomes;
    }

    /// <summary>DIVIDE for the families: an entity that holds two things a person kept as different. Null when there was nothing to divide, or nothing was changed (no <paramref name="apply"/>).</summary>
    public static async Task<(int Identifiers, int Strings, int Reopened, int Made)?> DivideAsync(IAlignmentStore store, string dataset, ProjectManifest manifest, IdentifierScheme own, Reconciler reconciler, string? only, bool apply, Action<string> say, CancellationToken ct = default)
    {
        var applier = new FamilyApply(store, reconciler, new ReviewService(store, own, reconciler), new CurationService(store, own, reconciler));
        var plans = (await applier.PlanDivideAsync(dataset, manifest)).Where(pl => only is null || pl.Family == only).ToList();
        if (plans.Count == 0) { say($"project {dataset}: no entity to divide."); return null; }
        string Id(Entity e) => e.Id[(e.Id.LastIndexOf('/') + 1)..];
        foreach (var pl in plans)
        {
            say($"\n== {pl.Family}: {pl.Entity.Label}  [{pl.Entity.Class}]  {Id(pl.Entity)}{(pl.Relabel is null ? "" : $"   TO BE RELABELLED \"{pl.Relabel}\"")}");
            say($"   KEPT BY {(pl.Keeper.IsThing ? "thing" : "apart")} \"{pl.Keeper.Name}\": {pl.Keeper.Strings.Count} strings, {pl.Keeper.Records:N0} records stay");
            foreach (var i in pl.Identifiers)
                say($"   identifier {i.Uri}  \"{i.Label ?? "(no record loaded)"}\"  {(i.New ? $"-> A NEW ENTITY for \"{i.Owner}\"" : i.To is not null ? $"-> {i.To.Label} {Id(i.To)}, where \"{i.Owner}\" stands" : i.Owner is null ? "stays (named as nothing of the family)" : "stays (the keeper's)")}");
            foreach (var m in pl.Sides)
                say($"   {(m.Side.IsThing ? "thing" : "apart")} \"{m.Side.Name}\": {m.Side.Strings.Count} strings, {m.Side.Records:N0} records {(m.Reopened ? "TAKEN OFF AND DECIDED AGAIN (no identifier here is named as it)" : m.New ? "-> the new entity" : $"-> {m.To!.Label} {Id(m.To)}")}");
        }
        say($"\nIN ALL: {plans.Count} entities; {plans.Sum(pl => pl.Identifiers.Count(i => i.To is not null || i.New))} identifiers to move ({plans.Sum(pl => pl.Identifiers.Where(i => i.New).Select(i => i.Owner).Distinct().Count())} new entities); {plans.Sum(pl => pl.Sides.Where(m => !m.Reopened).Sum(m => m.Side.Strings.Count))} strings to follow them; {plans.Sum(pl => pl.Sides.Where(m => m.Reopened).Sum(m => m.Side.Strings.Count))} strings to be decided again.");
        if (!apply) { say("nothing changed (--apply does it)."); return null; }
        var done = await applier.ApplyDivideAsync(dataset, manifest, plans);
        say($"DONE: {done.Identifiers} identifiers moved, {done.Made} entities made, {done.Strings} strings followed, {done.Reopened} decided again.");
        return done;
    }

    /// <summary>JOIN and DECIDE for the things kept as one: their names brought onto one entity. Null when no thing is kept, or nothing was changed (no <paramref name="apply"/>).</summary>
    public static async Task<(int Decided, int Moved, int Merged)?> JoinAsync(IAlignmentStore store, string dataset, ProjectManifest manifest, IdentifierScheme own, Reconciler reconciler, string? only, bool apply, Action<string> say, CancellationToken ct = default)
    {
        var applier = new FamilyApply(store, reconciler, new ReviewService(store, own, reconciler), new CurationService(store, own, reconciler));
        var plans = (await applier.PlanAsync(dataset, manifest)).Where(pl => only is null || pl.Family == only).ToList();
        if (plans.Count == 0) { say($"project {dataset}: no thing kept{(only is null ? "" : $" in the family \"{only}\"")}."); return null; }
        string Id(Entity e) => e.Id[(e.Id.LastIndexOf('/') + 1)..];
        foreach (var family in plans.GroupBy(pl => pl.Family))
        {
            say($"\n== {family.Key}");
            foreach (var pl in family)
            {
                say($"  {pl.Thing.Name} ({pl.Thing.Names.Count} names)");
                if (pl.Target is null) { say($"      HELD: {pl.Held}"); continue; }
                say($"      ON  {pl.Target.Label}  [{pl.Target.Class}; {pl.Target.Equivalents.Count} identifiers]  {Id(pl.Target)}  ({pl.Why})");
                foreach (var (entity, n, records) in pl.Merge) say($"      MERGE INTO IT  {entity.Label}  [{entity.Equivalents.Count} identifiers]  {Id(entity)}: it holds only this thing's names ({n} strings, {records:N0} records)");
                foreach (var g in pl.Move.GroupBy(x => x.From.Id)) say($"      MOVE {g.Count()} strings ({g.Sum(x => x.String.Records):N0} records) OFF  {g.First().From.Label}  {Id(g.First().From)}, which holds other names too: {string.Join("; ", g.Take(4).Select(x => $"\"{x.String.String.Raw}\" in {x.String.String.Context}"))}");
                if (pl.Decide.Count > 0) say($"      DECIDE {pl.Decide.Count} waiting strings ({pl.Decide.Sum(x => x.Records):N0} records): {string.Join("; ", pl.Decide.OrderByDescending(x => x.Records).Take(5).Select(x => $"\"{x.String.Raw}\" in {x.String.Context} {x.Records:N0}"))}");
                if (pl.Housed.Count > 0) say($"      LEFT TO THE HOUSE RULE: {pl.Housed.Count} strings decided record by record ({pl.Housed.Sum(x => x.Records):N0} records)");
                if (pl.Merge.Count + pl.Move.Count + pl.Decide.Count == 0) say("      nothing to do: its names already stand together");
            }
        }
        var totals = (Merge: plans.Sum(pl => pl.Merge.Count), Move: plans.Sum(pl => pl.Move.Count), Decide: plans.Sum(pl => pl.Decide.Count), Held: plans.Count(pl => pl.Target is null));
        say($"\nIN ALL: {totals.Merge} entities to merge, {totals.Move} strings to move off entities that hold other names, {totals.Decide} waiting strings to decide ({plans.Sum(pl => pl.Decide.Sum(x => x.Records)):N0} records); {totals.Held} things held.");
        if (!apply) { say("nothing changed (--apply does it)."); return null; }
        var done = await applier.ApplyAsync(dataset, manifest, plans);
        say($"DONE: {done.Merged} entities merged, {done.Moved} strings moved, {done.Decided} waiting strings decided.");
        return done;
    }

    /// <summary>Where the families stand, said family by family: what is still to join, to decide and to part. Changes nothing.</summary>
    public static (int Join, int Decide, int Part) CheckSummary(IReadOnlyList<FamilyCheckResult> checks, Action<string> say)
    {
        int join = 0, decide = 0, part = 0;
        foreach (var c in checks)
        {
            say($"\n== {c.Rule.Key}: {c.Rule.Things.Count} things said to be one, {c.Rule.Names.Count} names{(c.NamesWithNoString > 0 ? $" ({c.NamesWithNoString} of them only ever part of a longer string)" : "")}");
            foreach (var t in c.Things)
            {
                var state = t.Entities.Count == 0 ? "on NO entity yet" : t.Entities.Count == 1 ? "on ONE entity already" : $"on {t.Entities.Count} ENTITIES: would be joined";
                say($"  {t.Thing.Name}: {t.Thing.Names.Count} names, {t.Strings.Count} strings in {t.Strings.Sum(x => x.Records):N0} records; {state}{(t.Waiting.Count > 0 ? $"; {t.Waiting.Count} strings waiting or on a placeholder ({t.Waiting.Sum(x => x.Records):N0} records): would be decided" : "")}");
                foreach (var (entity, strings, records) in t.Entities) say($"      {records,7:N0} records, {strings} strings on  {entity.Label}  [{entity.Class}; {entity.Equivalents.Count} identifiers]  {entity.Id[(entity.Id.LastIndexOf('/') + 1)..]}");
                if (t.Strings.Where(x => x.Method == FamilyCheck.ByRecord).ToList() is { Count: > 0 } housed) say($"      {housed.Sum(x => x.Records),7:N0} records, {housed.Count} strings decided RECORD BY RECORD by a house rule (by each record's place, to several entities): {string.Join("; ", housed.Select(x => $"\"{x.String.Raw}\" in {x.String.Context}").Take(5))}");
                foreach (var w in t.Waiting.OrderByDescending(x => x.Records).Take(6)) say($"      {w.Records,7:N0} records  WAITING ({w.Method})  \"{w.String.Raw}\" in {w.String.Context}");
                if (t.Entities.Count > 1) join++;
                decide += t.Waiting.Count;
            }
            foreach (var g in c.Together)
            {
                part++;
                say($"  KEPT APART, STANDING TOGETHER on  {g.Entity.Label}  {g.Entity.Id[(g.Entity.Id.LastIndexOf('/') + 1)..]}:");
                foreach (var (name, thing, records) in g.Names) say($"      {records,7:N0} records  \"{name}\"  {(thing is null ? "(apart)" : "(of " + thing + ")")}");
            }
        }
        say($"\nIN ALL: {join} things stand on more than one entity (to join); {decide} strings of a thing wait or stand on a placeholder (to decide); {part} entities hold names that were kept apart (to part). Nothing changed.");
        return (join, decide, part);
    }

    /// <summary>The sixth check's list made again: strings on an entity none of whose records cites their books, where another of the name does.</summary>
    public static async Task<(int Rows, int Strings, int Written)> FindCitedAsync(IAlignmentStore store, string dataset, Reconciler reconciler, IReadOnlyList<string> contexts, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        var rows = await new CitedElsewhereFinder(store, reconciler).FindAsync(dataset, contexts, progress, ct);
        var written = await store.ReplaceCitedElsewhereAsync(dataset, rows, ct);
        return (rows.Count, rows.Select(r => r.StringId).Distinct().Count(), written);
    }
}
