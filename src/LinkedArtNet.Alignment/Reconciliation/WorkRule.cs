using System.Text.Json;
using System.Text.RegularExpressions;
using LinkedArtNet.Alignment.Authorities;
using LinkedArtNet.Alignment.Store;

namespace LinkedArtNet.Alignment.Reconciliation;

/// <summary>Something that stands by a rule's method: a string's own decision (<see cref="RecordDecisionId"/> null), or one record's.</summary>
/// <summary>A name a PERSON decided as an entity that holds the heading a library's record of one of its works names: one row for each such record and heading, with the lines the heading was made from.</summary>
public sealed record PersonDecidedOnNamed(long StringId, string Raw, string Context, string? EntityId, string? EntityLabel, string? Reviewer, DateTimeOffset At, string Heading, string? HeadingLabel, string? RecordTitle, string? WorkTitle, IReadOnlyList<string> Sources);

public sealed record RuleDecided(long StringId, string Raw, string Context, string? EntityId, string? EntityLabel, long? RecordDecisionId, string? System, string? RecordId, string? EvidenceJson, DateTimeOffset At);

/// <summary>One record of a string the rule would decide: the record, the field the string is in there, and the work that names the heading.</summary>
public sealed record WorkRuleRecord(string System, string RecordId, string Field, string? RecordTitle, string WorkUri, string? WorkTitle);

/// <summary>What the rule finds for one string: the heading the works name, the condition that holds (or why the string is left), and the records it would decide.</summary>
/// <param name="Condition">"cited" or "dated" where the rule would decide; null where it leaves the string.</param>
/// <param name="Left">Why it is left to a person, where it is.</param>
/// <param name="Records">The records it would decide onto the heading.</param>
/// <param name="AllRecords">How many records the string is in.</param>
/// <param name="Applied">How many records were decided, when the rule was applied; the string itself where they were all of them.</param>
public sealed record WorkRuleOutcome(SourceString String, string Standing, string? HeadingUri, string? HeadingLabel, string? Condition, string? Left,
    IReadOnlyList<WorkRuleRecord> Records, int AllRecords, int Applied = 0)
{
    /// <summary>Every record of the string would be decided: the string itself is, onto the heading's entity.</summary>
    public bool Whole => Condition is not null && Records.Count > 0 && Records.Count == AllRecords;
}

/// <summary>
/// THE RULE FOR THE ONE A WORK'S RECORD NAMES (the owner's word, 2026-12-18, after the count of that day). A library's record of the
/// BOOK a catalogue record describes names its author by a heading; where that heading may be the string's person, the book ties the
/// record to the heading, which a name alone never does. The owner's caution is the rule's shape: "the balance is reducing human
/// desk-time work vs being overconfident in aligning to incorrect authorities, especially when the person is obscure and might not
/// have an authority record, and a similarly-named authority is settled on with misplaced confidence." So it decides only where ALL
/// of these hold, and leaves every other string exactly as it was:
///   1. the works of the string's records name exactly ONE heading that may be its person, and that heading is not a catch-all
///      (one heading for several people of a name);
///   2. the NAME agrees more closely than the lists ask (<see cref="NameAgrees"/>): a forename written in full is the heading's
///      forename in full, not merely its initial;
///   3. the TITLE is one a namesake would not share (<see cref="Distinctive"/>): "Paintings" or "Selected poems" ties nothing;
///   4. the string's own dates, where it carries any, do not contradict the heading's;
///   5. and EITHER the heading's own sources cite a title of the string's records ("cited": 14 of 14 in the researched read of
///      2026-12-13), OR the heading is dated and the person was fifteen at the record's date ("dated": 41 of 42). A bare heading
///      that cites nothing (18 of 29) is left to a person.
/// It decides RECORD BY RECORD: only the records whose own work names the heading. Where that is every record of the string the
/// string itself is decided; otherwise each record gets a decision of its own and the string still waits for the rest.
/// Nothing is changed unless <c>apply</c> is true. What it decided is taken back whole, or for one string (<see cref="TakeBackAsync"/>):
/// a string's placeholder is left where it was when the rule decides, so that what stood before can stand again exactly.
/// </summary>
public sealed class WorkRule(IAlignmentStore store, Reconciler reconciler)
{
    /// <summary>The decision method of what this rule decides, a string or one record.</summary>
    public const string Method = "work";

    private static readonly HashSet<string> Small = new(StringComparer.Ordinal)
        { "the", "and", "for", "with", "from", "his", "her", "its", "their", "some", "des", "les", "une", "der", "die", "das", "und", "del", "della" };
    // words a title is made of when it says only what kind of book it is: no tie to one author among namesakes
    private static readonly HashSet<string> Generic = new(StringComparer.Ordinal)
    {
        "paintings", "painting", "drawings", "drawing", "watercolours", "watercolors", "prints", "etchings", "sculpture", "sculptures", "works", "work", "selected", "collected",
        "complete", "recent", "new", "poems", "poetry", "letters", "essays", "writings", "memoirs", "autobiography", "life", "catalogue", "catalog", "exhibition", "retrospective",
        "introduction", "history", "art", "artist", "artists", "pictures", "portraits", "landscapes", "photographs", "notes", "studies", "lectures", "guide", "handbook", "book",
    };

    /// <summary>
    /// Whether a title is one two namesakes would not both have written: three words of substance that are not the words of a kind
    /// of book, or two such of sixteen letters between them. The name itself and years count for nothing.
    /// </summary>
    public static bool Distinctive(string? recordTitle, string name)
    {
        var named = TitleCitation.Words(name).ToHashSet(StringComparer.Ordinal);
        var words = LocWorks.Plain(LocWorks.MainTitle(recordTitle)).Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w.Length >= 4 && !w.All(char.IsDigit) && !Small.Contains(w) && !Generic.Contains(w) && !named.Contains(w)).Distinct(StringComparer.Ordinal).ToList();
        return words.Count >= 3 || (words.Count == 2 && words.Sum(w => w.Length) >= 16);
    }

    /// <summary>
    /// Whether a heading's name is the string's, more closely than <see cref="LocWorks.MayBe"/> asks: the same surname; each forename
    /// the string writes in full is a forename of the heading in full (or the heading gives that one only as its initial and the
    /// string writes another in full that does agree); each initial of the string is, in order, an initial of the heading. A string
    /// of initials alone ("Hill, J W") agrees only where the heading has as many names.
    /// </summary>
    public static bool NameAgrees(string stringName, string? heading)
    {
        static (string Family, List<string> Given) Parts(string name)
        {
            var comma = name.IndexOf(',');
            if (comma <= 0) return ("", []);
            var family = Regex.Replace(name[..comma].ToLowerInvariant(), @"[^\p{L}]", "");
            var given = Regex.Replace(name[(comma + 1)..], @",\s*(\d|active|approximately|-|Sir\b|Dame\b|Lord\b|Mrs\b|Jr\b).*$", "", RegexOptions.IgnoreCase);
            return (family, [.. Regex.Matches(given.ToLowerInvariant(), @"\p{L}+").Select(m => m.Value).Where(w => w is not ("sir" or "dame" or "lord" or "mrs" or "jr" or "mr" or "dr"))]);
        }
        var (f1, g1) = Parts(stringName);
        var (f2, g2) = Parts(heading ?? "");
        if (f1.Length < 2 || f1 != f2 || g1.Count == 0 || g2.Count == 0) return false;
        // the heading's names in full, wherever it gives them: "Hind, C. Lewis (Charles Lewis)" has charles and lewis
        var full = g2.Where(w => w.Length > 1).ToHashSet(StringComparer.Ordinal);
        var initials = g2.Select(w => w[0]).ToList();
        var agreed = 0; var at = 0;
        foreach (var w in g1)
        {
            if (w.Length > 1)
            {
                if (full.Contains(w)) { agreed++; continue; }
                // a full forename the heading gives only as an initial: no disagreement, and no agreement either
                if (full.Any(h => h[0] == w[0])) return false;
                if (!initials.Contains(w[0])) return false;
            }
            else
            {
                var found = initials.IndexOf(w[0], at);
                if (found < 0) return false;
                at = found + 1;
            }
        }
        // a forename in full agreed, or the string is initials alone and accounts for every name the heading has
        // (the heading's names as it leads with them, before any fuller form in brackets: "Tait, A. A. (Alan Andrew)" has two)
        var comma = (heading ?? "").IndexOf(',');
        var leading = Regex.Matches(Regex.Replace(Regex.Replace(heading![(comma + 1)..], @"\(.*?\)", ""), @",\s*(\d|active|approximately|-).*$", "").ToLowerInvariant(), @"\p{L}+").Count;
        return agreed > 0 || (g1.All(w => w.Length == 1) && g1.Count >= 2 && g1.Count == leading);
    }

    /// <summary>A heading's years: whether its label ends in any, and the birth year where the first is one (not years of activity, not a guess).</summary>
    public static (bool Dated, int? Born, int? Died) Years(string? label)
    {
        var m = Regex.Match(label ?? "", @",\s*(?<words>[^,0-9]*)(?<y>1[0-9]{3}|20[0-2][0-9])(?<rest>[^,]*)$");
        if (!m.Success) return (false, null, null);
        if (Regex.IsMatch(m.Groups["words"].Value + m.Groups["rest"].Value, @"active|fl\.|century|approximately|\?|\bd\.", RegexOptions.IgnoreCase)) return (true, null, null);
        var died = Regex.Match(m.Groups["rest"].Value, @"-\s*(1[0-9]{3}|20[0-2][0-9])") is { Success: true } d ? int.Parse(d.Groups[1].Value) : (int?)null;
        return (true, int.Parse(m.Groups["y"].Value), died);
    }

    private static int? Year(string? text) => text is not null && Regex.Match(text, @"\b(1[0-9]{3}|20[0-2][0-9])\b") is { Success: true } m ? int.Parse(m.Value) : null;

    /// <summary>What the rule finds for one string that waits (queued) or had nothing found (minted). Null where no work names anyone who may be its person.</summary>
    public async Task<WorkRuleOutcome?> JudgeAsync(DecidedString item, CancellationToken ct = default)
    {
        var s = item.String;
        var reading = reconciler.Read(s);
        var readAs = reading.Text;
        if (!readAs.Contains(',')) return null;
        var (agents, asked, _) = await store.WorkAgentsForStringAsync(s.Id, ct);
        if (asked == 0) return null;
        var mayBe = agents.Where(a => LocWorks.MayBe(readAs, a.AgentLabel)).GroupBy(a => a.AgentUri, StringComparer.Ordinal).ToList();
        if (mayBe.Count == 0) return null;
        var occurrences = await store.RecordsOfStringAsync(s.Id, null, null, ct);
        var all = occurrences.Select(o => (o.System, o.RecordId)).Distinct().Count();
        WorkRuleOutcome Leave(string why, string? uri = null, string? label = null) => new(s, item.Decision.Method, uri, label, null, why, [], all);
        if (mayBe.Count > 1) return Leave("the works name several who may be the person");
        var heading = mayBe[0].First();
        var citations = new List<string>();
        if ((await store.GetAuthorityAsync(heading.AgentUri, ct))?.DataJson is { Length: > 0 } json)
            try
            {
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty(SourcePull.SourcesKey, out var cs) && cs.ValueKind == JsonValueKind.Array)
                    citations.AddRange(cs.EnumerateArray().Select(e => e.ValueKind == JsonValueKind.String ? e.GetString() : null).OfType<string>());
            }
            catch (JsonException) { }
        WorkRuleOutcome LeaveIt(string why) => Leave(why, heading.AgentUri, heading.AgentLabel);
        if (TitleCitation.CatchAll(citations)) return LeaveIt("the heading stands for several people of one name");
        if (!NameAgrees(readAs, heading.AgentLabel)) return LeaveIt("the name agrees only by an initial");
        var (dated, born, died) = Years(heading.AgentLabel);
        // the string's own years against the heading's: a year apart is a slip, more is another person
        if (reading.Lifespan is { } life)
        {
            if (life.BeginEarliest?.Year is { } b && born is { } hb && Math.Abs(b - hb) > 1) return LeaveIt("the string's own dates are not the heading's");
            if (life.EndEarliest?.Year is { } e && died is { } hd && Math.Abs(e - hd) > 1) return LeaveIt("the string's own dates are not the heading's");
        }
        var examples = (await store.ExamplesForAsync(s.Id, 600, ct)).Where(x => x.StringId == s.Id).GroupBy(x => (x.Source, x.RecordId)).ToDictionary(g => g.Key, g => g.First());
        var cites = examples.Values.Any(x => citations.Any(c => TitleCitation.Cites(c, x.Title, readAs)));
        if (!cites && !dated) return LeaveIt("a bare heading that cites nothing");
        var theirs = (await store.RecordDecisionsForStringAsync(s.Id, ct)).Select(d => (d.System, d.RecordId)).ToHashSet();
        var records = new List<WorkRuleRecord>(); int tooLate = 0, plain = 0;
        foreach (var named in mayBe[0].GroupBy(a => (a.System, a.RecordId)))
        {
            if (theirs.Contains(named.Key)) continue;   // a record already decided for itself, by a person or a rule, is left as it is
            var work = named.First();
            examples.TryGetValue(named.Key, out var example);
            var title = example?.Title ?? work.RecordTitle;
            if (!Distinctive(title, readAs)) { plain++; continue; }
            if (!cites && born is { } by && Year(example?.Date) is { } y && y < by + 15) { tooLate++; continue; }
            foreach (var o in occurrences.Where(o => o.System == named.Key.System && o.RecordId == named.Key.RecordId))
                records.Add(new(o.System, o.RecordId, o.Field, title, work.WorkUri, work.WorkTitle));
        }
        if (records.Count == 0) return LeaveIt(tooLate > 0 ? "the person was not yet fifteen at the record's date" : plain > 0 ? "the title is one a namesake could share" : "its records are decided one by one already");
        return new(s, item.Decision.Method, heading.AgentUri, heading.AgentLabel, cites ? "cited" : "dated", null, records, all);
    }

    /// <summary>The rule over a field's strings that wait or had nothing found. With <paramref name="apply"/> it decides; without, it only says.</summary>
    public async Task<IReadOnlyList<WorkRuleOutcome>> RunAsync(string dataset, string context, bool apply, Action<long>? progress = null, CancellationToken ct = default)
    {
        var outcomes = new List<WorkRuleOutcome>();
        foreach (var method in new[] { DecisionMethod.Queued, DecisionMethod.Minted })
        {
            long after = 0, seen = 0;
            while (true)
            {
                var page = await store.DecidedStringsAsync(dataset, method, context, after, 500, ct: ct);
                if (page.Count == 0) break;
                foreach (var item in page)
                {
                    after = item.String.Id;
                    progress?.Invoke(++seen);
                    if (await JudgeAsync(item, ct) is not { } found) continue;
                    outcomes.Add(apply && found.Condition is not null ? await ApplyAsync(dataset, item, found, ct) : found);
                }
            }
        }
        return outcomes;
    }

    /// <summary>
    /// Takes back what the rule decided, for one string or for the whole project: each record's own decision is closed, and a string
    /// the rule decided stands as it stood before (waiting, or with nothing found, on its own placeholder). What a person has decided
    /// since is not the rule's any more and is not touched. Returns the strings and the records given back.
    /// </summary>
    public async Task<(int Strings, int Records)> TakeBackAsync(string dataset, long? stringId = null, CancellationToken ct = default)
    {
        int strings = 0, records = 0;
        foreach (var d in await store.DecidedByMethodAsync(dataset, Method, stringId, ct))
            if (d.RecordDecisionId is { } id) { if (await store.RevertRecordDecisionAsync(dataset, id, ct)) records++; }
            else if (await store.DecisionForAsync(d.StringId, ct) is { Method: Method } && await store.RevertDecisionAsync(d.StringId, ct) is not null) strings++;
        return (strings, records);
    }

    private async Task<WorkRuleOutcome> ApplyAsync(string dataset, DecidedString item, WorkRuleOutcome found, CancellationToken ct)
    {
        var reading = reconciler.Read(item.String);
        var entity = await reconciler.EntityForUriAsync(dataset, found.HeadingUri!, reading, null, ct);
        object Said(WorkRuleRecord? r) => new
        {
            rule = Method, condition = found.Condition, heading = found.HeadingUri, headingLabel = found.HeadingLabel, entity = entity.Id,
            works = found.Records.Where(x => r is null || x == r).Select(x => new { x.System, record = x.RecordId, x.RecordTitle, work = x.WorkUri, x.WorkTitle }).DistinctBy(x => (x.System, x.record)).Take(12),
        };
        if (found.Whole)
        {
            await store.DecideAsync(item.String.Id, entity.Id, Method, Reconciler.Evidence(Method, reading, [], Said(null)), ct: ct);
            return found with { Applied = found.Records.Count };
        }
        foreach (var r in found.Records)
            await store.PutRecordDecisionAsync(dataset, r.System, r.RecordId, r.Field, item.String.Normalised, entity.Id, Method, Reconciler.Evidence(Method, reading, [], Said(r)), null, ct);
        return found with { Applied = found.Records.Count };
    }
}
