using System.Collections.Concurrent;

namespace LinkedArtNet.Alignment.Reconciliation;

// Moved here from the workbench (the API split, piece 3, 2026-12-11): the back end says which checks an entity is on.

/// <summary>One check's word on an entity: which check (its key), its title, what it says of the entity, and where the workbench decides it. <see cref="Entities"/> is the pair, for a check of pairs.</summary>
public sealed record CheckHit(string Check, string Title, string Says, string Href, string Action, IReadOnlyList<string>? Entities = null);

/// <summary>
/// Which of a project's entities are on a check's list, so that an entity's page and a string's card can say so (the owner,
/// 2026-11-22: "An entity page or string review should indicate to the user that the string/entity is in the checks queue").
/// The lists take seconds to make, so they are kept: made at the first asking, served as they stand afterwards and made again
/// behind the page once they are two minutes old, and dropped when the Checks or the merge page changes something.
/// </summary>
public static class CheckLists
{
    /// <summary>The five checks' lists as they were last made, for the page that only counts them.</summary>
    public sealed record Lists(DateTimeOffset At, IReadOnlyList<PossibleDuplicate> Duplicates, IReadOnlyList<AwayFinding> Away, IReadOnlyList<NotNameEntity> NotNames, IReadOnlyList<NamesakePerson> Namesakes, IReadOnlyList<ThinPlace> Thin, IReadOnlyList<CitedElsewhereRow> Cited, IReadOnlyList<LoneJoin> Joined, IReadOnlyList<AbroadPlace> Abroad, IReadOnlyList<DeadPerson> Dead);
    private sealed record Kept(DateTimeOffset At, Dictionary<string, List<CheckHit>> ByEntity, Lists Lists);
    private static readonly ConcurrentDictionary<string, Kept> Cache = new(StringComparer.Ordinal);
    private static readonly ConcurrentDictionary<string, bool> Refreshing = new(StringComparer.Ordinal);
    private static readonly ConcurrentDictionary<string, Lazy<Task<Kept>>> First = new(StringComparer.Ordinal);

    public const string JoinedTitle = "Identifiers joined by a name alone";
    public const string AbroadTitle = "Places matched outside the home country";
    public const string DeadTitle = "Authors who had died before the book";

    // each forgetting is numbered: lists that were being made when something changed are served to who waited for them and not
    // kept, so that the next asking makes them again from the project as it then stands
    private static readonly ConcurrentDictionary<string, long> Forgotten = new(StringComparer.Ordinal);

    public static void Forget(string dataset)
    {
        Forgotten.AddOrUpdate(dataset, 1, (_, n) => n + 1);
        Cache.TryRemove(dataset, out _);
    }

    private static async Task<Kept> BuildAndKeepAsync(ProjectContext project)
    {
        var dataset = project.Project.Dataset;
        var before = Forgotten.GetValueOrDefault(dataset);
        var made = await BuildAsync(project, CancellationToken.None);
        if (Forgotten.GetValueOrDefault(dataset) == before) Cache[dataset] = made;
        return made;
    }

    public static async Task<IReadOnlyList<CheckHit>> ForAsync(ProjectContext project, string? entityId, CancellationToken ct = default)
    {
        if (entityId is null) return [];
        // a card or an entity's page never waits for the lists, and never fails for them: where they are not made yet they are
        // made behind the page, and the page says nothing of the checks until they are (the owner's first look at a project just
        // built, 2026-12-01: the desk's first card timed out reading the database, making the lists while two runs were going)
        var dataset = project.Project.Dataset;
        if (!Cache.ContainsKey(dataset))
        {
            if (Refreshing.TryAdd(dataset, true))
                _ = Task.Run(async () =>
                {
                    try { await BuildAndKeepAsync(project); }
                    catch (Exception) { /* asked for again by the next page */ }
                    finally { Refreshing.TryRemove(dataset, out _); }
                });
            return [];
        }
        var kept = await KeptAsync(project, ct);
        return kept.ByEntity.TryGetValue(entityId, out var hits) ? hits : [];
    }

    /// <summary>
    /// The lists as kept, for the list of checks, which shows only how much each holds: the page ran every check in full to count it
    /// and took eight to twelve seconds (the desk run of 2026-11-25), more with the fifth. A check's own page still makes its list afresh.
    /// </summary>
    public static async Task<Lists> ListsAsync(ProjectContext project, CancellationToken ct = default) => (await KeptAsync(project, ct)).Lists;

    private static async Task<Kept> KeptAsync(ProjectContext project, CancellationToken ct)
    {
        var dataset = project.Project.Dataset;
        if (!Cache.TryGetValue(dataset, out var kept))
        {
            // the first asking makes the lists, and two pages asking at once wait on the one making (each made its own, twice the work
            // and twice the wait: seen timing the list of checks, 2026-11-27)
            // The making keeps what it made, whoever still waits (2026-12-16: the front page waits three seconds for the counts and
            // then gives up; its giving up dropped the making, which was then begun again by the next page and never kept, so the
            // front page said "being counted" for as long as nobody waited the whole time)
            var making = First.GetOrAdd(dataset, _ => new Lazy<Task<Kept>>(() => MakeAndKeepAsync(project)));
            kept = await making.Value.WaitAsync(ct);
        }
        else if (kept.At < DateTimeOffset.UtcNow.AddMinutes(-2) && Refreshing.TryAdd(dataset, true))
        {
            _ = Task.Run(async () =>
            {
                try { await BuildAndKeepAsync(project); }
                catch (Exception) { /* the lists as they stood are served until the next asking */ }
                finally { Refreshing.TryRemove(dataset, out _); }
            });
        }
        return kept;
    }

    private static async Task<Kept> MakeAndKeepAsync(ProjectContext project)
    {
        var dataset = project.Project.Dataset;
        try { return await BuildAndKeepAsync(project); }
        finally { First.TryRemove(dataset, out _); }
    }

    private static async Task<Kept> BuildAsync(ProjectContext project, CancellationToken ct)
    {
        var dataset = project.Project.Dataset;
        var map = new Dictionary<string, List<CheckHit>>(StringComparer.Ordinal);
        var away = await project.Curation.PlacesAlignedAwayAsync(dataset, project.Manifest.HomePlace, ct);
        var duplicates = await project.Curation.PossibleDuplicatesAsync(dataset, ct);
        var notNames = await project.Curation.NotNameEntitiesAsync(dataset, ct);
        var namesakes = await project.Curation.NamesakePeopleAsync(dataset, ct);
        var thin = await project.Curation.ThinPlacesAsync(dataset, project.Manifest.HomePlace, ct);
        var cited = await project.Curation.CitedElsewhereAsync(dataset, ct);
        var joined = await project.Curation.LoneJoinsAsync(dataset, ct);
        var abroad = await project.Curation.PlacesMatchedAbroadAsync(dataset, project.Manifest.HomePlace, ct);
        var dead = await project.Curation.DeadBeforeAsync(dataset, ct, show: 0);
        void Add(string id, CheckHit hit) { if (!map.TryGetValue(id, out var list)) map[id] = list = []; list.Add(hit); }
        foreach (var f in away)
            Add(f.Row.EntityId, new CheckHit("away", "Places the import aligned to a namesake", (f.Likely ? "it is likely aligned to the wrong place of its name" : "it may be aligned to another place of its name") + (f.Reason is null ? "" : ": " + f.Reason),
                $"/p/{dataset}/checks?mend={Uri.EscapeDataString(f.Row.EntityId)}", "Decide\u2026"));
        foreach (var d in duplicates)
        {
            var href = $"/p/{dataset}/merge?from=duplicates&ids={Uri.EscapeDataString(d.AId + "," + d.BId)}";
            Add(d.AId, new CheckHit("duplicates", "Entities that may be one thing", $"it may be the same thing as \u201c{d.BLabel ?? d.BId}\u201d ({d.BClass.ToLowerInvariant()})", href, "Compare\u2026", [d.AId, d.BId]));
            Add(d.BId, new CheckHit("duplicates", "Entities that may be one thing", $"it may be the same thing as \u201c{d.ALabel ?? d.AId}\u201d ({d.AClass.ToLowerInvariant()})", href, "Compare\u2026", [d.AId, d.BId]));
        }
        foreach (var n in notNames)
            Add(n.EntityId, new CheckHit("notnames", "Entities that are not names", "every string on it looks like no name at all", $"/p/{dataset}/checks?check=notnames", "Open the check"));
        foreach (var n in namesakes)
            Add(n.EntityId, new CheckHit("namesakes", "People aligned to a namesake", $"an identifier on it was born too late for its first record, of {n.FirstYear}", $"/p/{dataset}/checks?check=namesakes", "Open the check"));
        foreach (var p in thin)
            Add(p.Row.EntityId, new CheckHit("thin", "Places that say too little", "none of its identifiers says where it is, and the gazetteer has " + (p.Named.Count == 1 ? "a record" : $"{p.Named.Count} records") + " of its name", $"/p/{dataset}/checks?check=thin", "Open the check"));
        foreach (var c in cited.DistinctBy(c => (c.EntityId, c.StringId)))
            Add(c.EntityId, new CheckHit("cited", "Authors whose book another record cites", $"\u201c{c.Raw}\u201d is on it, and the source of \u201c{c.CitedLabel ?? c.CitedUri}\u201d cites that string's \u201c{c.Title}\u201d", $"/p/{dataset}/checks?check=cited", "Open the check"));
        foreach (var j in joined)
            Add(j.Row.EntityId, new CheckHit("joined", JoinedTitle, $"its {j.Row.Source} identifier was joined to it by the name alone: {j.Why}", $"/p/{dataset}/checks?check=joined", "Open the check"));
        foreach (var a in abroad)
            Add(a.EntityId, new CheckHit("abroad", AbroadTitle, $"the rules matched it outside the home country ({a.MatchedChain}), and a place of its name is at home", $"/p/{dataset}/checks?check=abroad", "Open the check"));
        foreach (var d in dead)
            Add(d.EntityId, new CheckHit("dead", DeadTitle, $"a source says this person died in {d.Died}, {(d.Waiting == 1 ? "a record" : $"{d.Waiting} records")} on it by the rules {(d.Waiting == 1 ? "is" : "are")} later, and another person of the name was alive then", $"/p/{dataset}/checks?check=dead", "Open the check"));
        var now = DateTimeOffset.UtcNow;
        return new Kept(now, map, new Lists(now, duplicates, away, notNames, namesakes, thin, cited, joined, abroad, dead));
    }
}
