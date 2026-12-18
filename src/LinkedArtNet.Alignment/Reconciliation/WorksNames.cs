using System.Collections.Concurrent;
using System.Text.Json;
using LinkedArtNet.Alignment.Authorities;
using LinkedArtNet.Alignment.Store;

namespace LinkedArtNet.Alignment.Reconciliation;

/// <summary>A waiting string with what the sources' records of its works name: each agent's address and heading, once.</summary>
/// <param name="CatchAll">Those of the agents whose heading stands for several people of one name (<see cref="TitleCitation.CatchAll"/>).</param>
public sealed record WaitingWithWorks(SourceString String, string? EvidenceJson, IReadOnlyList<(string Uri, string? Label)> Agents, IReadOnlySet<string>? CatchAll = null);

/// <summary>
/// WHAT THE WORK'S RECORD NAMES, AS LISTS OF THE DESK (step 6 (g), 2026-12-11). The lookup through the works
/// (<see cref="WorkLookup"/>, 2026-12-01) asked the Library of Congress for the works of a string's records and kept who they name;
/// its findings sat unread on the cards. These lists bring together the waiting strings for which a work names someone who MAY BE
/// the string's person (<see cref="LocWorks.MayBe"/>), in parts by where that one stands on the card as the last run left it.
/// Counted on pmc-2026 before it was built (`Align works-report`): 199, 1,171, 89, 167 and 44. NOTHING IS DECIDED by a list: of the
/// strings a person had since decided, the one the works named was chosen 9 times of 9, which is too few to make a rule of.
/// </summary>
public static class WorksNames
{
    public const string First = "works-first", Level = "works-level", Below = "works-below", Absent = "works-absent", Several = "works-several", ManyOfOneName = "works-catch-all";
    public static readonly IReadOnlyList<(string Key, string Title)> Lists =
    [
        (First, "the work's record names the first candidate"),
        (Level, "the work's record names one of the candidates level at the top"),
        (Below, "the work's record names a lower candidate"),
        (Absent, "the work's record names someone not on the card"),
        (Several, "the works' records name several who may be the person"),
        // the Library of Congress keeps one heading for namesakes it cannot tell apart, each one's work in square brackets ("[Author of
        // The Ruralists]" beside "[Author of Louis XIV]" under "Martin, Christopher"). A work that names it says an author of that name
        // wrote the book and not which: these are kept apart from the lists a rule may be judged by (the owner, 2026-12-12, at two
        // such cards of the first list; 132 of the 11,674 the works name in pmc-2026 are such headings)
        (ManyOfOneName, "the work's record names a heading that stands for several people of one name"),
    ];

    public static bool IsList(string? method) => method is not null && Lists.Any(l => l.Key == method);

    /// <summary>
    /// The part a string is in, or null when the works name no one who may be its person. <paramref name="mayBe"/>: the addresses of
    /// those who may be; <paramref name="evidenceJson"/>: the card as the last run left it, whose live candidates are read.
    /// </summary>
    public static string? Part(IReadOnlyCollection<string> mayBe, string? evidenceJson)
    {
        if (mayBe.Count == 0) return null;
        if (mayBe.Count > 1) return Several;
        var live = new List<(string Uri, double Score)>();
        if (evidenceJson is { Length: > 0 })
            try
            {
                using var doc = JsonDocument.Parse(evidenceJson);
                if (doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("groups", out var groups) && groups.ValueKind == JsonValueKind.Array)
                    foreach (var g in groups.EnumerateArray())
                    {
                        var score = g.TryGetProperty("score", out var sc) && sc.ValueKind == JsonValueKind.Number ? sc.GetDouble() : 0;
                        if (!g.TryGetProperty("members", out var members) || members.ValueKind != JsonValueKind.Array) continue;
                        foreach (var m in members.EnumerateArray())
                        {
                            bool Flag(string n) => m.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.True;
                            if (!Flag("veto") && !Flag("setAside") && m.TryGetProperty("uri", out var u) && u.GetString() is { } uri) live.Add((uri, score));
                        }
                    }
            }
            catch (JsonException) { }
        var one = mayBe.First();
        if (!live.Any(l => l.Uri == one)) return Absent;
        var top = live.Max(l => l.Score);
        var atTop = live.Where(l => l.Score >= top - 0.0001).Select(l => l.Uri).Distinct(StringComparer.Ordinal).ToList();
        return !atTop.Contains(one) ? Below : atTop.Count == 1 ? First : Level;
    }

    /// <summary>The part of one waiting string, by the name it is read as (a name not written "surname, forename" is in none, as on the card).</summary>
    public static string? Part(WaitingWithWorks w, string nameAsRead) =>
        !nameAsRead.Contains(',') ? null
        : w.Agents.Where(a => LocWorks.MayBe(nameAsRead, a.Label)).Select(a => a.Uri).Distinct(StringComparer.Ordinal).ToList() is var mayBe && w.CatchAll is { Count: > 0 } many && mayBe.Any(many.Contains) ? ManyOfOneName
        : Part(mayBe, w.EvidenceJson);

    private sealed record Kept(DateTimeOffset At, Dictionary<string, long[]> ByPart);
    private static readonly ConcurrentDictionary<string, Kept> Cache = new(StringComparer.Ordinal);
    private static readonly ConcurrentDictionary<string, Lazy<Task<Kept>>> Making = new(StringComparer.Ordinal);

    public static void Forget(string dataset) => Cache.TryRemove(dataset, out _);
    public static IReadOnlyDictionary<string, long[]>? IfKept(string dataset) => Cache.TryGetValue(dataset, out var kept) ? kept.ByPart : null;

    /// <summary>The strings of one part, as last worked out (worked out now when never, or ten minutes old: the works change only when someone asks more of them).</summary>
    public static async Task<long[]> IdsAsync(IAlignmentStore store, string dataset, string part, Func<SourceString, string> read, CancellationToken ct = default)
    {
        if (!Cache.TryGetValue(dataset, out var kept) || kept.At <= DateTimeOffset.UtcNow.AddMinutes(-10))
        {
            var making = Making.GetOrAdd(dataset, _ => new Lazy<Task<Kept>>(async () =>
            {
                var byPart = new Dictionary<string, List<long>>(StringComparer.Ordinal);
                foreach (var w in await store.WaitingWithWorkAgentsAsync(dataset, CancellationToken.None))
                    if (Part(w, read(w.String)) is { } p) { if (!byPart.TryGetValue(p, out var l)) byPart[p] = l = []; l.Add(w.String.Id); }
                return new Kept(DateTimeOffset.UtcNow, byPart.ToDictionary(x => x.Key, x => x.Value.Order().ToArray(), StringComparer.Ordinal));
            }));
            try { kept = await making.Value.WaitAsync(ct); Cache[dataset] = kept; }
            finally { Making.TryRemove(dataset, out _); }
        }
        return kept.ByPart.TryGetValue(part, out var ids) ? ids : [];
    }
}

/// <summary>
/// THE DESK IN ORDER OF RECORDS (the owner's word, 2026-12-14, after a count: of 8,831 waiting cards 6,431 were in one record, and the
/// 181 in more than ten held 4,585 of the 16,400 waiting records; the fifty largest were nearly all one body for every record). A list
/// of the desk: the waiting strings in two records or more that still wait (a record decided for itself is not counted), those of most first, so that a person's time goes where one
/// decision settles the most. Membership and order are kept ten minutes; whether a string still waits is asked afresh each time.
/// </summary>
public static class MostRecords
{
    public const string Key = "most-records", Title = "in the most records, largest first", Kind = "size";
    /// <summary>
    /// The same of the names NOTHING WAS FOUND FOR: a list of its own, since what a person does there differs (search, or keep the
    /// name as the project's own) and the largest of them would crowd a list meant for choosing between candidates. Counted on one
    /// project, 2026-12-18: the unfound names held more records than the waiting ones, 109 of ten records or more holding 7,382.
    /// </summary>
    public const string UnfoundKey = "unfound-most-records", UnfoundTitle = "nothing found, in the most records, largest first";
    public const int AtLeast = 2;
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(string Dataset, string Method), (DateTimeOffset At, long[] Ids)> Cache = new();

    public static bool IsList(string? method) => method is Key or UnfoundKey;
    /// <summary>The decision method the strings of a list stand at: queued, or minted for the unfound.</summary>
    public static string MethodOf(string? list) => list == UnfoundKey ? DecisionMethod.Minted : DecisionMethod.Queued;
    public static long[]? IfKept(string dataset, string list = Key) => Cache.TryGetValue((dataset, MethodOf(list)), out var kept) ? kept.Ids : null;
    public static void Forget(string dataset) { Cache.TryRemove((dataset, DecisionMethod.Queued), out _); Cache.TryRemove((dataset, DecisionMethod.Minted), out _); }

    public static async Task<long[]> IdsAsync(IAlignmentStore store, string dataset, CancellationToken ct = default, string list = Key)
    {
        var method = MethodOf(list);
        if (Cache.TryGetValue((dataset, method), out var kept) && DateTimeOffset.UtcNow - kept.At < TimeSpan.FromMinutes(10)) return kept.Ids;
        var ids = await store.WaitingByRecordsAsync(dataset, AtLeast, ct, method);
        Cache[(dataset, method)] = (DateTimeOffset.UtcNow, ids);
        return ids;
    }
}

/// <summary>The lists of the desk that are not one method: each a value for the desk's <c>method</c>, of strings that wait.</summary>
public static class DeskLists
{
    public const string Names = "name", Works = "works";
    /// <summary>Every list, in the order to offer them: its key, what to call it, and its kind.</summary>
    public static readonly IReadOnlyList<(string Key, string Title, string Kind)> All =
        [(MostRecords.Key, MostRecords.Title, MostRecords.Kind), (MostRecords.UnfoundKey, MostRecords.UnfoundTitle, MostRecords.Kind), .. KnownNames.Lists.Select(l => (l.Key, l.Title, Names)), .. WorksNames.Lists.Select(l => (l.Key, l.Title, Works))];

    public static bool IsList(string? method) => MostRecords.IsList(method) || KnownNames.IsList(method) || WorksNames.IsList(method);

    /// <summary>Whether a list is walked in the order its ids are given in, and not by the strings' numbers.</summary>
    public static bool InGivenOrder(string? method) => MostRecords.IsList(method);

    /// <summary>The decision method the strings of a list stand at: every list is of queued strings but the unfound one.</summary>
    public static string MethodOf(string? list) => MostRecords.MethodOf(list);

    public static Task<long[]> IdsAsync(IAlignmentStore store, string dataset, string method, Func<SourceString, string> read, CancellationToken ct = default) =>
        MostRecords.IsList(method) ? MostRecords.IdsAsync(store, dataset, ct, method) : WorksNames.IsList(method) ? WorksNames.IdsAsync(store, dataset, method, read, ct) : KnownNames.IdsAsync(store, dataset, method, ct);

    /// <summary>How many strings a list held when last worked out, or null when its kind has not been worked out yet.</summary>
    public static int? Count(string dataset, string method) => MostRecords.IsList(method) ? MostRecords.IfKept(dataset, method)?.Length :
        (WorksNames.IsList(method) ? WorksNames.IfKept(dataset) : KnownNames.IfKept(dataset)) is { } parts ? (parts.TryGetValue(method, out var ids) ? ids.Length : 0) : null;
}
