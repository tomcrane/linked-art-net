using System.Collections.Concurrent;
using LinkedArtNet.Alignment.Store;

namespace LinkedArtNet.Alignment.Reconciliation;

/// <summary>A waiting string whose name the project already has, and which part of the list it is in.</summary>
public sealed record KnownNameString(long StringId, string Part);

/// <summary>
/// NAMES THE PROJECT ALREADY HAS (step 6, the owner's choice of 2026-12-11): the waiting strings whose placeholder shares a name
/// with exactly ONE of the project's entities of its class that carries an identifier. Lists of the desk, not a page of their own:
/// each is the ordinary card, where that entity is already offered and the records are there to read. Counted on pmc-2026 before it
/// was built: 1,232 such pairs, of which the card already offered the entity for nearly all; "one press" was true of some, so the
/// list is in parts by how sure the name is:
/// <list type="bullet">
/// <item><see cref="Dates"/>: the string's own dates agree with the entity's.</item>
/// <item><see cref="Alone"/>: no dates to compare, and the card as queued had no other live candidate.</item>
/// <item><see cref="Few"/>: one or two other candidates.</item>
/// <item><see cref="Many"/>: more: a common name, to be told apart by its records.</item>
/// </list>
/// A string whose dates DISAGREE with the entity's is another person of the name and is in none of them (<see cref="Differ"/>).
/// Membership takes seconds to work out, so it is kept two minutes; whether a string still waits is asked afresh each time.
/// </summary>
public static class KnownNames
{
    public const string Dates = "known-dates", Alone = "known-alone", Few = "known-few", Many = "known-many", Differ = "known-differ";
    /// <summary>The lists a person may open, in the order to offer them, each with what to call it.</summary>
    public static readonly IReadOnlyList<(string Key, string Title)> Lists =
    [
        (Dates, "a name the project has: the dates agree"),
        (Alone, "a name the project has: no other candidate"),
        (Few, "a name the project has: one or two others"),
        (Many, "a name the project has: several others"),
    ];

    public static bool IsList(string? method) => method is not null && Lists.Any(l => l.Key == method);

    private sealed record Kept(DateTimeOffset At, Dictionary<string, long[]> ByPart);
    private static readonly ConcurrentDictionary<string, Kept> Cache = new(StringComparer.Ordinal);
    private static readonly ConcurrentDictionary<string, Lazy<Task<Kept>>> Making = new(StringComparer.Ordinal);

    public static void Forget(string dataset) => Cache.TryRemove(dataset, out _);

    /// <summary>The strings of one part, as last worked out (worked out now when never, or two minutes old).</summary>
    public static async Task<long[]> IdsAsync(IAlignmentStore store, string dataset, string part, CancellationToken ct = default) =>
        (await KeptAsync(store, dataset, ct)).ByPart.TryGetValue(part, out var ids) ? ids : [];

    /// <summary>The parts as last worked out, or null when they have not been: a page that only wants to say how many never waits for them.</summary>
    public static IReadOnlyDictionary<string, long[]>? IfKept(string dataset) => Cache.TryGetValue(dataset, out var kept) ? kept.ByPart : null;

    private static async Task<Kept> KeptAsync(IAlignmentStore store, string dataset, CancellationToken ct)
    {
        if (Cache.TryGetValue(dataset, out var kept) && kept.At > DateTimeOffset.UtcNow.AddMinutes(-2)) return kept;
        var making = Making.GetOrAdd(dataset, _ => new Lazy<Task<Kept>>(async () =>
        {
            var all = await store.KnownNameStringsAsync(dataset, CancellationToken.None);
            return new Kept(DateTimeOffset.UtcNow, all.GroupBy(k => k.Part, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Select(k => k.StringId).Order().ToArray(), StringComparer.Ordinal));
        }));
        try { kept = await making.Value.WaitAsync(ct); Cache[dataset] = kept; return kept; }
        finally { Making.TryRemove(dataset, out _); }
    }
}
