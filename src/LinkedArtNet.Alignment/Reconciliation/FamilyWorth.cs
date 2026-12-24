using System.Collections.Concurrent;
using LinkedArtNet.Alignment.Store;

namespace LinkedArtNet.Alignment.Reconciliation;

/// <summary>
/// WHAT A FAMILY WOULD SETTLE (the owner, 2026-12-15: "you don't have to do everything in the families first, in fact that might be a
/// waste of time. How does the user decide?"). A family's names that the rules already matched gain nothing from a person; what a
/// decision there can settle is its names that still wait at the desk or had nothing found, and the records those are in. Counted on
/// a project of 844 families not looked at: twelve would settle a hundred records or more, 163 between 21 and 100, and 669 twenty or
/// fewer, while the page listed them by ALL their records ("harding", tenth, 1,379 records, five to settle). The page lists by this
/// figure and draws a line where a family settles no more than <see cref="CardsAFamilyCosts"/> desk cards would.
/// </summary>
public static class FamilyWorth
{
    /// <summary>How many desk cards' time a family is taken to cost. An ESTIMATE of mine (Claude), not measured: a usability run took about a minute a card, and a family is read name by name.</summary>
    public const int CardsAFamilyCosts = 10;

    private static readonly ConcurrentDictionary<string, (DateTimeOffset At, string Fields, string? Stamp, IReadOnlyDictionary<long, int> Unsettled)> Kept = new(StringComparer.Ordinal);

    public static void Forget(string dataset) => Kept.TryRemove(dataset, out _);

    /// <summary>For each family by its key: the names of it that still wait or had nothing found, and the records those are in (a record counted once a string). Held two minutes.</summary>
    /// <param name="stamp">The project's own figures as the caller has just read them (<see cref="Stamp"/>): what is held is counted again when they have moved, so that a family carried out, or a name decided at the desk, is not said to wait for two minutes more (a usability run, 2026-12-23: "would settle 7 in 3 names" of a family just carried out).</param>
    public static async Task<IReadOnlyDictionary<string, (int Names, int Records)>> OfAsync(IAlignmentStore store, string dataset, ProjectManifest manifest, IReadOnlyList<Family> families, CancellationToken ct = default, string? stamp = null)
    {
        var (bodies, _) = FamilyFields.Of(manifest);
        var fields = string.Join("|", bodies);
        if (!Kept.TryGetValue(dataset, out var kept) || kept.Fields != fields || kept.Stamp != stamp || DateTimeOffset.UtcNow - kept.At > TimeSpan.FromMinutes(2))
            Kept[dataset] = kept = (DateTimeOffset.UtcNow, fields, stamp, await store.UnsettledWithRecordsAsync(dataset, bodies, ct));
        var worth = new Dictionary<string, (int, int)>(StringComparer.Ordinal);
        foreach (var f in families)
        {
            int names = 0, records = 0;
            foreach (var n in f.Names)
            {
                var open = n.StringIds.Where(kept.Unsettled.ContainsKey).ToList();
                if (open.Count == 0) continue;
                names++; records += open.Sum(id => kept.Unsettled[id]);
            }
            worth[f.Key] = (names, records);
        }
        return worth;
    }

    /// <summary>A project's figures as one word: it changes whenever a name is decided, by the rules or by a person.</summary>
    public static string Stamp(ProjectStanding s) => $"{s.ByRules}|{s.ByPeople}|{s.Own}|{s.Waiting}";

    /// <summary>The fewest records a family must settle to be worth a person's time before the desk: what that many cards would settle, by the project's own average.</summary>
    public static int Line(double recordsACard) => Math.Max(2, (int)Math.Ceiling(CardsAFamilyCosts * Math.Max(1, recordsACard)));

    /// <summary>The share of a catalogue's records a family is worth sorting for, whatever the desk's cards settle: one record in fifty. An ESTIMATE of mine (Claude), as the ten cards are.</summary>
    public const double ShareOfTheCatalogue = 0.02;

    /// <summary>
    /// The line for a project, and whether its size set it. By its cards alone a SMALL project has no family worth sorting: of a
    /// catalogue of 600 records one publisher's name was in 73, the average card settled 8.5, the line stood at 85 and every planted
    /// house fell below it, though a house of 21 records is a thirtieth of that catalogue (the owner, 2026-12-24: "change how the
    /// line scales for a small project"). So the line is never above <see cref="ShareOfTheCatalogue"/> of the project's records. A
    /// large project is as it was: of 58,000 records the share is 1,160, far above what ten cards settle. Zero where nothing has
    /// been matched yet: what a family would settle is then not known, and no line is drawn.
    /// </summary>
    public static (int Line, bool ByShare) Line(ProjectStanding s)
    {
        if (s.ByRules + s.ByPeople + s.Own + s.Waiting == 0) return (0, false);
        var byCards = Line(s.Waiting > 0 ? (double)s.WaitingByField.Sum(x => x.Records) / s.Waiting : 1);
        var byShare = Math.Max(2, (int)Math.Ceiling(ShareOfTheCatalogue * s.Records));
        return byShare < byCards ? (byShare, true) : (byCards, false);
    }
}
