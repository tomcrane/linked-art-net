using LinkedArtNet.Alignment.Store;

namespace LinkedArtNet.Alignment.Reconciliation;

/// <summary>What a house rule does to one string: the records it decides, by the entity each goes to, and those it leaves.</summary>
public sealed record HouseOutcome(string House, SourceString String, IReadOnlyDictionary<string, int> ByTarget, IReadOnlyDictionary<string, int> PlacesLeft, int ByAPerson, int Decided);

/// <summary>
/// A project's house rules applied (<see cref="ProjectManifest.Houses"/>): each record of a string that names a house is decided for
/// itself, by its place, as the desk's "different in different records" decides one record at a time. A record a person has decided
/// for itself is left as they left it. A string all of whose records are decided so, and which was waiting or stood by a rule, is
/// then decided "by record" and has no entity of its own; one a person or an override decided keeps that decision, the records'
/// own winning for each record.
/// </summary>
public sealed class HouseRules(IAlignmentStore store, Reconciler reconciler)
{
    /// <summary>Takes back what the rules decided: every record's own decision a rule made (none a person made) for the houses' strings. Returns how many.</summary>
    public async Task<int> TakeBackAsync(string dataset, IReadOnlyList<HouseRule> houses, CancellationToken ct = default)
    {
        var taken = 0;
        foreach (var house in houses)
            foreach (var field in house.Fields)
                foreach (var text in house.Strings.Distinct(StringComparer.Ordinal))
                {
                    if (await store.FindSourceStringAsync(dataset, field, text, ct) is not { } s) continue;
                    foreach (var d in (await store.RecordDecisionsForStringAsync(s.Id, ct)).Where(d => d.Reviewer is null))
                        if (await store.RevertRecordDecisionAsync(dataset, d.Id, ct)) taken++;
                }
        return taken;
    }

    public async Task<IReadOnlyList<HouseOutcome>> RunAsync(string dataset, IReadOnlyList<HouseRule> houses, bool apply, CancellationToken ct = default)
    {
        var outcomes = new List<HouseOutcome>();
        foreach (var house in houses)
            foreach (var field in house.Fields)
                foreach (var text in house.Strings.Distinct(StringComparer.Ordinal))
                {
                    if (await store.FindSourceStringAsync(dataset, field, text, ct) is not { } s) continue;
                    var reading = reconciler.Read(s);
                    var theirs = (await store.RecordDecisionsForStringAsync(s.Id, ct)).Where(d => d.Reviewer is not null).Select(d => (d.System, d.RecordId)).ToHashSet();
                    var records = await store.RecordsOfStringWithAsync(s.Id, "place", ct);
                    var byTarget = new Dictionary<string, int>(StringComparer.Ordinal);
                    var left = new Dictionary<string, int>(StringComparer.Ordinal);
                    var entities = new Dictionary<string, Entity>(StringComparer.Ordinal);
                    int person = 0, decided = 0;
                    foreach (var (system, recordId, occField, places) in records)
                    {
                        if (theirs.Contains((system, recordId))) { person++; continue; }
                        if (house.For(places) is not { } target)
                        {
                            var said = string.Join(" · ", places);
                            left[said] = left.GetValueOrDefault(said) + 1;
                            continue;
                        }
                        byTarget[target] = byTarget.GetValueOrDefault(target) + 1;
                        if (!apply) continue;
                        if (!entities.TryGetValue(target, out var entity)) entities[target] = entity = await reconciler.EntityForUriAsync(dataset, target, reading, null, ct);
                        await store.PutRecordDecisionAsync(dataset, system, recordId, occField, s.Normalised, entity.Id, DecisionMethod.House,
                            Reconciler.Evidence("house", reading, [], new { house = house.Name, place = string.Join(" · ", places), target, entity = entity.Id }), null, ct);
                        decided++;
                    }
                    if (apply && left.Count == 0 && records.Count > 0 && await store.DecisionForAsync(s.Id, ct) is { } standing
                        && standing.Method is not (DecisionMethod.Human or DecisionMethod.Override or DecisionMethod.ByRecord or DecisionMethod.NotAName))
                    {
                        await store.DecideAsync(s.Id, null, DecisionMethod.ByRecord, Reconciler.Evidence("by-record", reading, [], new { house = house.Name, records = records.Count }), ct: ct);
                        if (standing.EntityId is { } was && standing.Method is DecisionMethod.Queued or DecisionMethod.Minted) await store.RemoveProvisionalIfUnreferencedAsync(was, ct, withMerged: true);
                    }
                    outcomes.Add(new HouseOutcome(house.Name, s, byTarget, left, person, decided));
                }
        return outcomes;
    }
}
