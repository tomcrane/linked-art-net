using LinkedArtNet.Alignment.Store;

namespace LinkedArtNet.Alignment.Reconciliation;

/// <summary>How one string of a family's name stands in the project now.</summary>
public sealed record FamilyStanding(SourceString String, int Records, string Method, Entity? Entity);

/// <summary>A thing a person said is one, beside how its names stand: on how many entities, and which wait.</summary>
/// <param name="Entities">The project's entities the thing's decided strings stand on, each with its strings and records.</param>
public sealed record ThingCheck(FamilyThing Thing, IReadOnlyList<FamilyStanding> Strings, IReadOnlyList<(Entity Entity, int Strings, int Records)> Entities, IReadOnlyList<FamilyStanding> Waiting);

/// <summary>Two names a person kept apart (in different things, or one in none) that stand on the same entity now.</summary>
public sealed record ApartTogether(Entity Entity, IReadOnlyList<(string Name, string? Thing, int Records)> Names);

/// <param name="Standing">Every name of the family with the strings that are it and how each stands.</param>
public sealed record FamilyCheckResult(FamilyRule Rule, IReadOnlyList<ThingCheck> Things, IReadOnlyList<ApartTogether> Together, int NamesWithNoString)
{
    public IReadOnlyDictionary<string, IReadOnlyList<FamilyStanding>> Standing { get; init; } = new Dictionary<string, IReadOnlyList<FamilyStanding>>();
}

/// <summary>
/// What a person said of the families, held against how the project's strings stand now: nothing is changed. For each thing
/// said to be one, the entities its names stand on (more than one is what the saying would join) and the names still waiting at
/// the desk (which the saying would decide); and the names kept apart that stand on one entity (what the saying would part). The
/// first reading of "what a reconcile does with the families" (the owner, 2026-12-01): the measure of the work before the rules
/// are taught to do it. A name is matched to the strings whose own text folds to it, in the fields that name bodies.
/// </summary>
public static class FamilyCheck
{
    public const string ByRecord = "by-record";
    public static async Task<IReadOnlyList<FamilyCheckResult>> RunAsync(IAlignmentStore store, string dataset, ProjectManifest manifest, CancellationToken ct = default)
    {
        var (bodies, _) = FamilyFields.Of(manifest);
        // and the subject fields: a kept family speaks for its bodies where a record is ABOUT them too (the owner, 2026-12-02).
        // Only by a name the family holds: a subject string with a bracket added is a name once a person has placed it.
        var byName = (await store.StringsWithRecordsAsync(dataset, [.. bodies, .. FamilyFields.Subjects(manifest)], ct)).ToLookup(s => string.Join(' ', Families.Fold(s.Raw)), StringComparer.Ordinal);
        var subjects = FamilyFields.Subjects(manifest).ToHashSet(StringComparer.Ordinal);
        var entities = new Dictionary<string, Entity?>(StringComparer.Ordinal);
        async Task<IReadOnlyList<FamilyStanding>> StandingAsync(string name)
        {
            var list = new List<FamilyStanding>();
            foreach (var s in byName[name])
            {
                var decision = await store.DecisionForAsync(s.Id, ct);
                Entity? entity = null;
                if (decision?.EntityId is { } id && !entities.TryGetValue(id, out entity)) entities[id] = entity = await store.ResolveEntityAsync(id, ct);
                // a subject field names places, people and topics by the same words ("Marlborough" the town): its string is the
                // family's only where it already stands on a body. One that waits, or stands on something else, is the desk's.
                if (subjects.Contains(s.Field) && entity?.Class != EntityClass.Group) continue;
                list.Add(new FamilyStanding(new SourceString(s.Id, dataset, s.Field, s.Raw, StringKey.Normalise(s.Raw), null, default, default, 1), s.Records, decision?.Method ?? "undecided", entity));
            }
            return list;
        }
        // a string decided record by record (a house rule) stands on no one entity and does not wait: it is told apart
        static bool Waits(FamilyStanding s) => s.Method != FamilyCheck.ByRecord && (s.Method is DecisionMethod.Queued or DecisionMethod.Minted or "undecided" || s.Entity is null);

        var results = new List<FamilyCheckResult>();
        foreach (var rule in manifest.Families.Where(f => !f.Left))
        {
            var standing = new Dictionary<string, IReadOnlyList<FamilyStanding>>(StringComparer.Ordinal);
            foreach (var name in rule.Names) standing[name] = await StandingAsync(name);
            var things = rule.Things.Select(t =>
            {
                var strings = t.Names.SelectMany(n => standing.GetValueOrDefault(n) ?? []).ToList();
                var on = strings.Where(s => !Waits(s) && s.Entity is not null).GroupBy(s => s.Entity!.Id, StringComparer.Ordinal)
                    .Select(g => (g.First().Entity!, g.Count(), g.Sum(x => x.Records))).OrderByDescending(x => x.Item3).ToList();
                return new ThingCheck(t, strings, on, strings.Where(Waits).ToList());
            }).ToList();
            // names in different things, or one in a thing and one in none, or both in none: standing on one entity
            var together = rule.Names.SelectMany(n => (standing[n]).Where(s => !Waits(s) && s.Entity is not null).Select(s => (Name: n, Thing: rule.ThingOf(n)?.Name, s.Entity, s.Records)))
                .GroupBy(x => x.Entity!.Id, StringComparer.Ordinal)
                .Select(g => (Entity: g.First().Entity!, Names: g.GroupBy(x => x.Name, StringComparer.Ordinal).Select(n => (n.Key, n.First().Thing, n.Sum(x => x.Records))).ToList()))
                .Where(g => g.Names.Count > 1 && (g.Names.Select(n => n.Thing).Distinct().Count() > 1 || g.Names.Any(n => n.Thing is null)))
                .Select(g => new ApartTogether(g.Entity, g.Names.OrderByDescending(n => n.Item3).ToList())).ToList();
            results.Add(new FamilyCheckResult(rule, things, together, rule.Names.Count(n => standing[n].Count == 0)) { Standing = standing });
        }
        return results;
    }
}
