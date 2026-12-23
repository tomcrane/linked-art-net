using System.Text.Json;
using LinkedArtNet.Agents;
using LinkedArtNet.Alignment.Store;
using LinkedArtNet.Dates;
using LinkedArtNet.Dates.Realisation;

namespace LinkedArtNet.Alignment.Reconciliation;

/// <summary>Thresholds and reading rules for a run; the manifest carries these per dataset.</summary>
public sealed record ReconcilerOptions
{
    /// <summary>A group at or above this score may be accepted.</summary>
    public double AcceptScore { get; init; } = 0.9;
    /// <summary>A group at or above this score, when not accepted, sends the string to the review queue; below it the string gets a provisional entity.</summary>
    public double ReviewScore { get; init; } = 0.6;
    /// <summary>How many independent sources must agree for a vote to carry.</summary>
    public int MinIndependentSources { get; init; } = 2;
    /// <summary>Accept one source alone when the name is exact and the string's and the record's dates agree (both known on the same side). Design doc 10 sends a lone source to review; this is the pragmatic default while ULAN is the only local index, and a manifest can turn it off.</summary>
    public bool AcceptSingleSourceWithDates { get; init; } = true;
    /// <summary>
    /// Accept a group that is one source's exact match when it is the only candidate at any score and the string carries
    /// no dates to check (an undated string with one exact LoC heading and no namesake anywhere). Policy, not evidence:
    /// a third of the PMC corpus looked like this in the 2026-10-19 shadow run, far more than a desk can take, and the
    /// 2024 process accepted them. Decided under DecisionMethod.ExactSingle so the set stays reviewable and reversible.
    /// </summary>
    public bool AcceptUniqueExactSingleSource { get; init; } = true;
    /// <summary>Reading rules by context (the field a string came from); contexts not listed use <see cref="DefaultContext"/>.</summary>
    public IReadOnlyDictionary<string, ContextRule> Contexts { get; init; } = new Dictionary<string, ContextRule>(StringComparer.OrdinalIgnoreCase);
    public ContextRule DefaultContext { get; init; } = ContextRule.Anything;
    /// <summary>Mint a provisional entity when nothing was found; off, such strings are left undecided for a later run.</summary>
    public bool MintWhenNothingFound { get; init; } = true;
    /// <summary>The longest lifetime a person is allowed when one side's birth is compared with the other's death.</summary>
    public int MaxPersonLifetimeYears { get; init; } = 120;
    /// <summary>Where the dataset's places mostly are ("United Kingdom"): when a qualifier's name is a county in several countries ("Essex"), the one here is meant (finding 71).</summary>
    public string? HomePlace { get; init; }
    /// <summary>The trades of the catalogue, as a record's biography names them ("auctioneer", "dealer"), from the project's manifest: a person of one of them bearing a name with an honorific whole is carried by finding 109; empty, persons never are.</summary>
    public IReadOnlyList<string> Trades { get; init; } = [];
    /// <summary>The project's words that say a name is a body's (see <see cref="ProjectManifest.BodyWords"/>).</summary>
    public IReadOnlyList<string> BodyWords { get; init; } = [];
    /// <summary>What a person said of the families of names (see <see cref="ProjectManifest.Families"/>): names kept as different are not decided together.</summary>
    public IReadOnlyList<FamilyRule> Families { get; init; } = [];
    /// <summary>The cataloguer's forms for "the item does not say" ("s.n.", "S.l."), from the project's manifest: a string that is one of them is decided as not a name, with no entity.</summary>
    public IReadOnlyList<string> NotNames { get; init; } = [];
    /// <summary>
    /// Prominence for the famous-name ties among places (finding 85, 2026-10-24): when groups two sources carry tie at acceptance score and no
    /// project entity is among them, the group whose Wikidata item has at least this many sitelinks, and at least <see cref="ProminenceRatio"/>
    /// times the next group's, is the one meant ("Sheffield" the English city at 122 against Alabama's 45; "Murray" at 45, 44 and 39 declined).
    /// Zero turns the rule off. The Wikidata index need not be among the sources: it is reached through the candidates' URIs in its sameAs links.
    /// </summary>
    public int ProminenceMinSitelinks { get; init; } = 20;
    public double ProminenceRatio { get; init; } = 2.0;
}

public enum Outcome { Skipped, Overridden, MatchedStore, Accepted, Queued, Minted, Deferred, Decomposed }

/// <param name="Lists">Strings decided as lists of parts; their parts' outcomes are counted with everything else, so the outcome counts add up to Considered minus Lists plus Parts.</param>
/// <param name="Parts">Parts reconciled for the first time in this run (a part already decided by an earlier string is not counted again).</param>
/// <param name="Single">Accepted on one source carried by the string's own dates or placed qualifier (DecisionMethod.Single).</param>
/// <param name="Compounds">Compound headings decided as concepts coordinated from their parts (DecisionMethod.Composite); counted like lists.</param>
/// <param name="DecidedEarlier">Strings in the undecided list that were decided before the run reached them, as parts of an earlier string (part strings outlive an undo as rows), and so were passed over rather than decided twice.</param>
/// <param name="Reconsidered">Strings the run queued and looked at again at its end (the second pass, finding 51).</param>
/// <param name="Settled">Of those, the strings the second pass decided: counted under matched in store or accepted, and no longer under queued.</param>
/// <param name="Rounds">How many times the second pass went over the queued strings: once, and again while a round settled something (finding 100); zero when nothing was queued.</param>
public sealed record ReconcileReport(int Considered, int Overridden, int MatchedStore, int Accepted, int Queued, int Minted, int Deferred, int Skipped, int ExactSingle = 0, int Lists = 0, int Parts = 0, int Single = 0, int Compounds = 0, int DecidedEarlier = 0, int Reconsidered = 0, int Settled = 0, int Rounds = 0)
{
    /// <summary>Accepted by independent sources agreeing, as opposed to one source carried by the string or the single-source policy.</summary>
    public int Voted => Accepted - ExactSingle - Single;
    public override string ToString() => $"considered {Considered}: overridden {Overridden}, matched in store {MatchedStore}, accepted {Accepted} (vote {Voted}, single {Single}, exact-single {ExactSingle}), queued {Queued}, minted {Minted}, deferred {Deferred}, skipped {Skipped}" + (Lists + Compounds > 0 ? $", lists {Lists}, compounds {Compounds} (between them {Parts} part strings)" : "") + (DecidedEarlier > 0 ? $"; {DecidedEarlier} of those considered were decided as parts before the run reached them" : "") + (Reconsidered > 0 ? $"; second pass: {Reconsidered} queued strings reconsidered, {Settled} settled" + (Rounds > 1 ? $" over {Rounds} rounds" : "") : "");
}

/// <summary>
/// What the reconciler would do with a string, before anything is written: the outcome, how the string was read, the
/// candidate groups, and whichever of an override, a store entity or an accepted group decided it.
/// </summary>
/// <param name="Truncated">A local index returned more candidates than it was asked for, so the best may not have been seen; such a string is never accepted, only queued.</param>
/// <param name="Parts">For a decomposed string, the evaluations of the parts reconciled for the first time under it.</param>
public sealed record Evaluation(Outcome Outcome, StringReading Reading, IReadOnlyList<CandidateGroup> Groups, Override? Override = null, Entity? StoreMatch = null, CandidateGroup? Accepted = null, ScoredCandidate? StoreChoice = null, bool Truncated = false, string? AcceptedMethod = null, IReadOnlyList<Evaluation>? Parts = null, string? Note = null)
{
    /// <summary>The URIs the evaluation points at: the override target, the store entity and its equivalents, or the accepted group's URIs; for a queued string the top group's.</summary>
    public IReadOnlyList<string> TargetUris => Outcome switch
    {
        Outcome.Overridden when Override is not null => [Override.Target],
        Outcome.MatchedStore when StoreMatch is not null => [StoreMatch.Id, .. StoreMatch.Equivalents.Select(q => q.Uri)],
        Outcome.Accepted when Accepted is not null => Accepted.Uris,
        Outcome.Queued when Groups.Count > 0 => Groups[0].Uris,
        _ => [],
    };
}

/// <summary>
/// Decides what undecided source strings refer to (design doc 10, section 7). For each string, in order and
/// stopping at the first acceptance: the overrides; entities already in the store whose labels match and whose
/// lifespan does not conflict; the local authority indexes; then remote sources (step 3b). Candidates are scored on
/// name, dates, type and nationality, grouped through their sameAs links so sources that name the same thing vote
/// together, and accepted, queued for review with a provisional entity, or given a provisional entity when nothing
/// was found. Every decision records its evidence. <see cref="EvaluateAsync"/> does the thinking without writing,
/// which the shadow run uses to re-judge old decisions from scratch.
/// </summary>
public sealed class Reconciler(IAlignmentStore store, IdentifierScheme scheme, IReadOnlyList<IAuthoritySource> sources, ReconcilerOptions? options = null, ProfileCatalog? datesProfiles = null)
{
    private readonly ReconcilerOptions _options = options ?? new ReconcilerOptions();
    private readonly Dictionary<string, AgentStringParser> _parsers = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, long> _timings = new(StringComparer.Ordinal);

    private void Time(string stage, System.Diagnostics.Stopwatch sw) { _timings[stage] = _timings.GetValueOrDefault(stage) + sw.ElapsedMilliseconds; sw.Restart(); }

    /// <summary>Milliseconds spent per stage so far (reading, overrides, store lookups, each source, scoring and grouping, commits), for finding where the time goes.</summary>
    public IReadOnlyDictionary<string, long> Timings => _timings;

    public string TimingsText => string.Join(", ", _timings.OrderByDescending(kv => kv.Value).Select(kv => $"{kv.Key} {kv.Value / 1000.0:0.0}s"));

    public ReconcilerOptions Options => _options;

    /// <summary>Works through the dataset's undecided strings: all of them when <paramref name="limit"/> is 0 or less. <paramref name="onDecided"/> sees each string's evaluation as it is made, with its position in the run and the run's length (the tool's verbose mode, <see cref="EvaluationText"/>).</summary>
    public async Task<ReconcileReport> RunAsync(string dataset, int limit = 0, string? runId = null, IProgress<string>? progress = null, Action<Evaluation, int, int>? onDecided = null, CancellationToken ct = default)
    {
        var strings = await store.UndecidedAsync(dataset, limit > 0 ? limit : int.MaxValue, ct);
        int overridden = 0, matched = 0, accepted = 0, exactSingle = 0, single = 0, queued = 0, minted = 0, deferred = 0, skipped = 0, lists = 0, compounds = 0, parts = 0, decidedEarlier = 0, n = 0;
        var queuedStrings = new List<SourceString>();
        void Count(Evaluation e)
        {
            switch (e.Outcome)
            {
                case Outcome.Overridden: overridden++; break;
                case Outcome.MatchedStore: matched++; break;
                case Outcome.Accepted: accepted++; if (e.AcceptedMethod == DecisionMethod.ExactSingle) exactSingle++; else if (e.AcceptedMethod == DecisionMethod.Single) single++; break;
                case Outcome.Queued: queued++; queuedStrings.Add(e.Reading.String); break;
                case Outcome.Minted: minted++; break;
                case Outcome.Deferred: deferred++; break;
                case Outcome.Decomposed: if (e.Reading.Shape == PartsShape.Compound) compounds++; else lists++; foreach (var p in e.Parts ?? []) { parts++; Count(p); } break;
                default: skipped++; break;
            }
        }
        foreach (var s in strings)
        {
            ct.ThrowIfCancellationRequested();
            // a part string from an earlier run is a row of its own and undecided when the list is made; its parent, earlier in the
            // list, decides it on the way, and deciding it again here would supersede that decision and count it twice
            n++;
            if (await store.DecisionForAsync(s.Id, ct) is not null) decidedEarlier++;
            else { var e = await ReconcileOneDetailedAsync(dataset, s, runId, ct); Count(e); onDecided?.Invoke(e, n, strings.Count); }
            if (n % 500 == 0) progress?.Report($"{n} of {strings.Count}: accepted {accepted} (exact-single {exactSingle}), queued {queued}, minted {minted}" + (lists + compounds > 0 ? $", lists {lists}, compounds {compounds}" : ""));
        }
        // the second pass (finding 51, 2026-10-23): a string queued early in the run may be settled by what the run did later, when an
        // entity aligned for the same name in another context answers it from the store ("Cornwall" in keywords:sub, decided before the
        // place field's "Cornwall" made the entity) or breaks a tie among places (finding 35). Each queued string is evaluated again at the
        // end; one that comes back matched in store or accepted is decided afresh, the queued decision superseded and its placeholder,
        // which nothing else points at, removed; one still queued keeps its decision and its placeholder. The indexes have not changed,
        // so nothing else can come back different.
        // And the pass goes round again while it settles something (finding 100, 2026-10-26, run k22erz): a string the pass accepts makes
        // or changes an entity, and a string reconsidered before it, that the change would have settled, was left where the order of the
        // pass found it ("Gibson, Jean, 1935-" in keywords stayed queued beside ULAN's undated namesake, while the same string in
        // keywords:head, reconsidered after the acceptance that put that namesake on an entity whose dates conflict, was accepted). Each
        // round reconsiders only the strings still queued; three rounds at most, since a round that settles nothing changes nothing
        int reconsidered = 0, settled = 0, rounds = 0;
        var pending = queuedStrings;
        // the reasons the second pass gives a string it leaves queued (finding 110's "its records are not at the top here") reached the desk
        // only through "Look again", since the first pass's queued decision stood and the second wrote none (the desk, 2026-11-07): the
        // last evaluation of each string still queued at the end is written as its queued decision, the placeholder unchanged
        var lastQueued = new Dictionary<long, Evaluation>();
        var stillQueued = pending;
        while (pending.Count > 0 && rounds < 3)
        {
            rounds++;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            progress?.Report(rounds == 1 ? $"second pass over {pending.Count} queued strings" : $"second pass, round {rounds}, over {pending.Count} strings still queued");
            var still = new List<SourceString>();
            var settledThisRound = 0;
            foreach (var s in pending)
            {
                ct.ThrowIfCancellationRequested();
                if (rounds == 1) reconsidered++;
                var e = await EvaluateAsync(dataset, s, includeStore: true, ct);
                if (e.Outcome is not (Outcome.MatchedStore or Outcome.Accepted)) { still.Add(s); if (e.Outcome == Outcome.Queued) lastQueued[s.Id] = e; continue; }
                var old = await store.DecisionForAsync(s.Id, ct);
                await CommitAsync(dataset, s, e, runId, ct);
                if (old?.EntityId is { } placeholder) await store.RemoveProvisionalIfUnreferencedAsync(placeholder, ct);
                settled++; settledThisRound++; queued--; Count(e);
                onDecided?.Invoke(e, rounds == 1 ? reconsidered : pending.Count - still.Count, pending.Count);
            }
            Time("second-pass", sw);
            progress?.Report(rounds == 1 ? $"second pass: {reconsidered} reconsidered, {settledThisRound} settled" : $"second pass, round {rounds}: {settledThisRound} settled");
            stillQueued = still;
            if (settledThisRound == 0) break;
            pending = still;
        }
        if (stillQueued.Count > 0)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var kept = 0;
            foreach (var s in stillQueued)
            {
                ct.ThrowIfCancellationRequested();
                if (!lastQueued.TryGetValue(s.Id, out var e) || await store.DecisionForAsync(s.Id, ct) is not { Method: DecisionMethod.Queued } old) continue;
                await store.DecideAsync(s.Id, old.EntityId, DecisionMethod.Queued, Evidence("queued", e.Reading, e.Groups, new { secondPass = true, rounds, e.Note }), runId: runId, ct: ct);
                kept++;
            }
            Time("second-pass-evidence", sw);
            progress?.Report($"second pass: the reasons kept on {kept} strings still queued");
        }
        // a heading this run read whole keeps no rows of the split it once had (2026-11-27: such rows kept "Pre" at the desk on 193 records)
        await store.ClearStalePartsAsync(dataset, ct);
        return new ReconcileReport(strings.Count, overridden, matched, accepted, queued, minted, deferred, skipped, exactSingle, lists, parts, single, compounds, decidedEarlier, reconsidered, settled, rounds);
    }

    public async Task<Outcome> ReconcileOneAsync(string dataset, SourceString s, string? runId = null, CancellationToken ct = default) =>
        (await ReconcileOneDetailedAsync(dataset, s, runId, ct)).Outcome;

    /// <summary>
    /// A queued string looked at again as a run's second pass looks at it: decided where the rules now accept a record or match an
    /// entity of the project, its placeholder removed if nothing else stands on it; left exactly as it is otherwise (its card and its
    /// reasons untouched). For a rule changed after the string was queued, without a whole run.
    /// </summary>
    public async Task<Evaluation> ReconsiderQueuedAsync(string dataset, SourceString s, string? runId = null, CancellationToken ct = default)
    {
        var e = await EvaluateAsync(dataset, s, includeStore: true, ct);
        if (e.Outcome is not (Outcome.MatchedStore or Outcome.Accepted)) return e;
        if (await store.DecisionForAsync(s.Id, ct) is not { Method: DecisionMethod.Queued } old) return e;
        await CommitAsync(dataset, s, e, runId, ct);
        if (old.EntityId is { } placeholder) await store.RemoveProvisionalIfUnreferencedAsync(placeholder, ct);
        return e;
    }

    /// <summary>
    /// Decides one string from the authorities alone, the project's own entities not asked: for a string a person has taken off an
    /// entity, which the entity's name would otherwise claim again at once (2026-11-25: "Wood, Christopher, 1901-1930" reopened from the
    /// wrong Christopher Wood and back on it a minute later by exact name). An accepted record still lands on the entity that holds it.
    /// </summary>
    /// <param name="decideParts">False to leave the parts no one has decided as they are, to wait for a reconcile: the string is still decided as its parts.</param>
    public async Task<Evaluation> ReconcileOneAfreshAsync(string dataset, SourceString s, string? runId = null, CancellationToken ct = default, bool decideParts = true)
    {
        var evaluation = await EvaluateAsync(dataset, s, includeStore: false, ct);
        if (evaluation.Outcome == Outcome.Decomposed) return await DecomposeAsync(dataset, s, evaluation, runId, ct, decideParts);
        await CommitAsync(dataset, s, evaluation, runId, ct);
        return evaluation;
    }

    /// <summary>A string as the manifest's not-names are compared: lower case, no spaces or brackets, no punctuation at either end ("[S. l.]" and "s.l." are one; "SL" is neither).</summary>
    public static string NotNameKey(string raw) => new string(raw.Where(c => !char.IsWhiteSpace(c) && c is not ('[' or ']' or '(' or ')')).ToArray()).Trim('.', ',', ';', ':', '?').ToLowerInvariant();

    /// <summary>Whether the project's manifest lists the string as one of the cataloguer's forms for "the item does not say".</summary>
    public bool IsNotName(string raw) => _options.NotNames.Count > 0 && NotNameKey(raw) is { Length: > 0 } key && _options.NotNames.Any(n => NotNameKey(n) == key);

    /// <summary>Evaluates and commits one string, returning the evaluation so the caller can see how it was decided.</summary>
    public async Task<Evaluation> ReconcileOneDetailedAsync(string dataset, SourceString s, string? runId = null, CancellationToken ct = default)
    {
        // the cataloguer's "the item does not say": not a name, by the project's own list, and nothing is looked up or made for it
        if (IsNotName(s.Raw))
        {
            var said = Read(s);
            await store.DecideAsync(s.Id, null, DecisionMethod.NotAName, Evidence("not-a-name", said, [], new { reason = CurationService.NothingKnown, by = "manifest" }), runId: runId, ct: ct);
            return new Evaluation(Outcome.Skipped, said, []);
        }
        var evaluation = await EvaluateAsync(dataset, s, includeStore: true, ct);
        if (evaluation.Outcome == Outcome.Decomposed) return await DecomposeAsync(dataset, s, evaluation, runId, ct);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        await CommitAsync(dataset, s, evaluation, runId, ct);
        Time("commit", sw);
        return evaluation;
    }

    /// <summary>
    /// A string made of parts is decided as its parts: each part is collected as a string of its own (shared with every
    /// other parent naming it, and not counted as a new occurrence; a compound's head in the head context, the rest in
    /// the parts context), linked in order, and reconciled when it has no decision yet. A list's decision is the list,
    /// with no entity; a compound heading's is composite, with the heading's own Type entity (doc 10, section 7.5).
    /// </summary>
    private async Task<Evaluation> DecomposeAsync(string dataset, SourceString s, Evaluation e, string? runId, CancellationToken ct, bool decideParts = true, string? reviewer = null)
    {
        var reading = e.Reading;
        var compound = reading.Shape == PartsShape.Compound;
        var decided = new List<Evaluation>();
        var ids = new List<long>();
        for (var i = 0; i < reading.Parts!.Count; i++)
        {
            var part = await store.CollectAsync(dataset, reading.PartContext(i, s.Context), reading.Parts[i], ct: ct, count: false);
            await store.LinkPartAsync(s.Id, i, part.Id, compound ? (i == 0 ? "head" : "sub") : "member", ct);
            ids.Add(part.Id);
            if (decideParts && await store.DecisionForAsync(part.Id, ct) is null) decided.Add(await ReconcileOneDetailedAsync(dataset, part, runId, ct));
        }
        if (compound)
        {
            var entity = await CompositeEntityAsync(dataset, reading, runId, ct);
            await store.DecideAsync(s.Id, entity.Id, DecisionMethod.Composite, Evidence("composite", reading, e.Groups, new { parts = ids, texts = reading.Parts }), runId: runId, ct: ct);
        }
        else
            await store.DecideAsync(s.Id, null, DecisionMethod.List, Evidence("list", reading, [], new { parts = ids, texts = reading.Parts, stated = reviewer is null ? (bool?)null : true }), reviewer, runId: runId, ct: ct);
        return e with { Parts = decided };
    }

    /// <summary>
    /// A person says a value names several things, and which (the desk, 2026-12-21: "Sir John Soane's Museum and the Bank of England"
    /// is two bodies, and no rule can know it): the value is decided as that list, each member a string of the field that is decided
    /// now if no one has decided it. The caller keeps the members in the project's rules (<see cref="PartsRule.Stated"/>), so that a
    /// later reading agrees.
    /// </summary>
    public async Task<Evaluation> DecideAsMembersAsync(string dataset, SourceString s, IReadOnlyList<string> members, string reviewer, CancellationToken ct = default)
    {
        var read = Read(s);
        var reading = read with { Parts = members, PartsRule = read.PartsRule is { Shape: PartsShape.List } rule ? rule : new PartsRule(PartsShape.List, ";") };
        await store.ClearPartsAsync(s.Id, ct);
        return await DecomposeAsync(dataset, s, new Evaluation(Outcome.Decomposed, reading, []), null, ct, reviewer: reviewer);
    }

    /// <summary>The heading's own concept: the project's existing Type entity under that label when it has one (the imported headings keep their identifiers), else a new one under the identifier the earlier pipeline gave the string, else under a fresh one. Its parts are the decisions of its part strings, read at export.</summary>
    private async Task<Entity> CompositeEntityAsync(string dataset, StringReading reading, string? runId, CancellationToken ct)
    {
        foreach (var key in reading.Keys)
            foreach (var found in await store.FindEntitiesByLabelAsync(key, dataset, EntityClass.Type, ct))
                if (found.MergedInto is null && NameMatcher.Score(reading.Text, found.Label is null ? found.Labels : found.Labels.Prepend(found.Label)) >= 0.97) return found;
        return await OwnEntityAsync(dataset, reading, new NewEntity(EntityClass.Type, reading.Text, [reading.String.Raw], null, [], [], EntityStatus.Provisional, RunId: runId), ct);
    }

    /// <summary>
    /// A new entity of the project's own for a string: under the identifier the owner's earlier pipeline gave the string when it had
    /// no authority (<c>unrec_…</c>, kept by the import in the string's parsed JSON as <c>legacyUnreconciled</c>), since LUX holds
    /// records under those identifiers and a re-export under the same ones updates them rather than adding islands (doc 10 section
    /// 7.5; the owner's decision 2026-10-21, "keep"); under a fresh identifier otherwise. The identifier is placed under the class's
    /// segment as the import places the <c>authorities</c> identifiers; an entity already there (the same placeholder on a string in
    /// two contexts, or a run not undone) is reused.
    /// </summary>
    private async Task<Entity> OwnEntityAsync(string dataset, StringReading reading, NewEntity entity, CancellationToken ct)
    {
        if (LegacyIdentifier(reading.String) is { } legacy)
        {
            var id = scheme.Uri(entity.Class, legacy);
            // the earlier pipeline's column held tentative mappings to real authorities as well as placeholders ("Athens" to the
            // aligned legacy Athens): an aligned or confirmed entity is not reused for a queued or minted string, which would make
            // a tentative decision look settled (finding 29, 2026-10-21); only a provisional one is, and an absent one is created
            var kept = await store.ResolveEntityAsync(id, ct);
            if (kept is { Status: EntityStatus.Provisional }) return kept;
            if (kept is null) return await store.AddEntityAsync(dataset, entity with { Id = id }, scheme, ct);
        }
        return await store.AddEntityAsync(dataset, entity, scheme, ct);
    }

    private static readonly System.Text.RegularExpressions.Regex IdentifierShape = new(@"^[A-Za-z0-9][A-Za-z0-9_.-]{0,99}$", System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>The identifier the earlier pipeline gave a string that had no authority, from the import's <c>legacyUnreconciled</c> in the string's parsed JSON; null when there is none or it would not make a path segment.</summary>
    public static string? LegacyIdentifier(SourceString s)
    {
        if (string.IsNullOrWhiteSpace(s.ParsedJson)) return null;
        try
        {
            using var doc = JsonDocument.Parse(s.ParsedJson);
            if (doc.RootElement.ValueKind != JsonValueKind.Object || !doc.RootElement.TryGetProperty("legacyUnreconciled", out var v) || v.ValueKind != JsonValueKind.String) return null;
            var id = v.GetString()?.Trim();
            return id is not null && IdentifierShape.IsMatch(id) ? id : null;
        }
        catch (JsonException) { return null; }
    }

    private readonly Dictionary<string, (string Chain, int Level)?> _ancestors = new(StringComparer.Ordinal);

    /// <summary>
    /// The qualifier's own place in TGN, when it is a county or above and TGN has one such place of the name: "Yorkshire" is in
    /// "England, United Kingdom, Europe, World", so LCSH's "Fountains Hall (England)" is placed by "Fountains Hall (Yorkshire)" though
    /// its parenthetical is the coarser (finding 56, 2026-10-22). A town's name ("Bridgend") brings nothing: too many namesakes.
    /// </summary>
    private async Task<StringReading> WithQualifierAncestorsAsync(StringReading reading, CancellationToken ct)
    {
        if (reading.Qualifier is null || !sources.Any(x => x.Name == "tgn")) return reading;
        // every segment in turn until one is a county or above ("Exmouth, Devonshire": the town brings nothing, the county does), the
        // qualifier's "&" read as "and" ("Dumfries & Galloway"); finding 77, 2026-10-23
        foreach (var segment in Segments(reading.Qualifier))
            if (await AncestorsOfAsync(segment, ct) is { } ancestors) return reading with { QualifierAncestors = ancestors.Chain };
        return reading;
    }

    private static IEnumerable<string> Segments(string qualifier) =>
        qualifier.Split(',').Select(x => x.Trim().Replace(" & ", " and ", StringComparison.Ordinal)).Where(x => x.Length >= 3);

    /// <summary>The TGN ancestors of a place name that is a county or above and one such place in TGN (the home place deciding among namesakes), with the place's level, cached for the run; null when it is a town, unknown, or several.</summary>
    private async Task<(string Chain, int Level)?> AncestorsOfAsync(string segment, CancellationToken ct)
    {
        if (_ancestors.TryGetValue(segment, out var ancestors)) return ancestors;
        ancestors = null;
        var records = await store.FindAuthoritiesByLabelsAsync(NameMatcher.Keys(segment), "tgn", nameof(EntityClass.Place), 50, ct);
        var own = new List<(string Chain, int Level)>();
        // the name may be TGN's variant ("Devonshire" for its "Devon"): then the preferred name leads the ancestors, so that a heading
        // placed by the preferred name ("Arlington, Devon, England") agrees (finding 77)
        foreach (var r in records.Where(r => r.Label is not null && NameMatcher.Score(segment, r.Labels.Prepend(r.Label!)) >= 0.97))
        {
            var (parent, placeType) = ParentAndType(r);
            if (parent is null || placeType is null) continue;
            var label = (await store.GetAuthorityAsync(placeType, ct))?.Label;
            if (Qualified.LevelOf(label) is >= 3 and var level) own.Add((NameMatcher.Score(segment, [r.Label!]) >= 0.97 ? parent : $"{r.Label}, {parent}", level));
        }
        // several counties of the name ("Essex" in England, Ontario and five American states): the project's home place decides
        // (finding 71, 2026-10-22; the PMC manifest says United Kingdom)
        // (and decides only when it leaves something: Dublin's several records, none in the United Kingdom, stay for the rules below;
        // finding 87, 2026-10-24)
        if (own.Count > 1 && _options.HomePlace is { } home && own.Where(p => Qualified.Contains(p.Chain, Qualified.Tokens(home))).ToList() is { Count: > 0 } atHome) own = atHome;
        // still several (finding 87, 2026-10-24, run t629cj): the highest level wins ("Italy" is TGN's nation "Italia" before the Roman
        // province "Italia"), and records that share the chain above them resolve to that chain (Dublin the county, the region and
        // "County Dublin", all under "Ireland, Europe, World"), so that "Newbridge (Dublin)" is placed in Ireland and vetoes Kildare's
        var chains = own.Select(x => x.Chain).Distinct(StringComparer.Ordinal).ToList();
        var topLevel = own.Count == 0 ? 0 : own.Max(x => x.Level);
        if (chains.Count > 1)
        {
            chains = own.Where(x => x.Level == topLevel).Select(x => x.Chain).Distinct(StringComparer.Ordinal).ToList();
            if (chains.Count > 1 && CommonParent(chains) is { } shared) chains = [shared];
        }
        if (chains.Count == 1) ancestors = (chains[0], topLevel);
        _ancestors[segment] = ancestors;
        return ancestors;
    }

    /// <summary>The chain the given parent chains share above their first segments ("Ireland, Europe, World" for "Ireland, Europe, World" and "County Fingal, Ireland, Europe, World"), when it names a country or more; null when they share only the world.</summary>
    private static string? CommonParent(IReadOnlyList<string> chains)
    {
        var split = chains.Select(c => c.Split(',').Select(x => x.Trim()).Reverse().ToArray()).ToList();
        var shared = new List<string>();
        for (var i = 0; ; i++)
        {
            if (split.Any(s => s.Length <= i)) break;
            var seg = split[0][i];
            if (!split.All(s => s[i] == seg)) break;
            shared.Add(seg);
        }
        shared.Reverse();
        return shared.Count >= 3 ? string.Join(", ", shared) : null;
    }

    /// <summary>A TGN record's parent string and place-type URI from its data.</summary>
    private static (string? Parent, string? PlaceType) ParentAndType(AuthorityRecord r)
    {
        string? parent = null, placeType = null;
        try
        {
            using var doc = JsonDocument.Parse(r.DataJson ?? "{}");
            if (doc.RootElement.TryGetProperty("parentString", out var ps)) parent = ps.GetString();
            if (doc.RootElement.TryGetProperty("placeType", out var pt)) placeType = pt.GetString();
        }
        catch (JsonException) { }
        return (parent, placeType);
    }

    /// <summary>
    /// A dated heading in a context that uses the parser for dated strings only ("World War, 1939-1945" in the keywords field) is read as
    /// a person with a lifespan; when the whole heading as written is a label of a concept, a period or an event in any index, it is
    /// that and not a person, and is read again without the parser (finding 80, 2026-10-23).
    /// </summary>
    private async Task<StringReading> WithWholeConceptAsync(SourceString s, StringReading reading, CancellationToken ct)
    {
        if (reading.Lifespan is null) return reading;
        var rule = _options.Contexts.TryGetValue(s.Context, out var r) ? r : _options.DefaultContext;
        if (!rule.ParseDatedOnly || !rule.Classes.Contains(EntityClass.Type)) return reading;
        // the per-source union query: a lookup without a source literal cannot use the partial label indexes and scans the table
        // (the run of 2026-10-23 afternoon slowed to a crawl on the dated keywords strings before this was changed)
        var whole = await store.FindAuthoritiesByLabelsAsync([StringKey.Normalise(s.Raw)], null, null, 20, ct);
        return whole.Any(a => a.Type is nameof(EntityClass.Type) or nameof(EntityClass.Period) or nameof(EntityClass.Event)) ? StringReading.Read(s, rule, null) : reading;
    }

    /// <summary>
    /// A compound heading whose one-word head and next part are a hyphenated name the LCSH or LoC indexes hold ("New--York Historical
    /// Society", "Kit--Cat Club") is read with the two joined, and read whole when nothing is left to subdivide (finding 112, 2026-11-07,
    /// rule (b): the library's export writes one hyphen for the separator and for a hyphen, and the 2024 cleaning doubled every one).
    /// The splitter's own rules (lower case, bound prefixes, linking words) are synchronous and already in the reading.
    /// </summary>
    private async Task<StringReading> WithHyphenatedHeadAsync(SourceString s, StringReading reading, CancellationToken ct)
    {
        if (reading.Shape != PartsShape.Compound || reading.Parts is not { Count: > 1 } parts || reading.PartsRule is not { } pr) return reading;
        IReadOnlyList<string> joined = parts;
        if (!parts[0].Contains(' ') && await HeadingResplit.KnownHyphenatedAsync(store, parts[0], parts[1], ct))
            joined = [parts[0] + "-" + parts[1], .. parts.Skip(2)];
        // and the names a reviewer has joined in this dataset, wherever in the heading they stand (2026-11-27: "Drury--Lowe family",
        // "Guiguer, Louis--François": nothing in the text or the indexes says so, and it is said once at the desk)
        if (joined.Count > 1) joined = HeadingResplit.JoinNamed(joined, await HeadingResplit.NamesAsync(store, s.Dataset, ct));
        if (joined.Count == parts.Count) return reading;
        var rule = _options.Contexts.TryGetValue(s.Context, out var r) ? r : _options.DefaultContext;
        return StringReading.Read(s with { Raw = string.Join(pr.Separator, joined) }, rule, ParserFor(rule.AgentProfile));
    }

    /// <summary>The string as the reconciler reads it with its hyphenated names joined (the indexes' and the desk's), for a pass that asks what a heading's parts are now.</summary>
    public Task<StringReading> ReadJoinedAsync(SourceString s, CancellationToken ct = default) => WithHyphenatedHeadAsync(s, Read(s), ct);

    /// <summary>
    /// A subdivision that is a place is placed by its sibling parts (finding 114, 2026-11-08, "Birmingham" in keywords:sub under
    /// "Architecture--England--Birmingham" and "Art, Modern--19th century--England--Birmingham", shown Alabama's group first): a part string
    /// of a compound heading's sub context, read as a place and carrying no qualifier of its own, takes as its qualifier the label of the
    /// one place its sibling parts resolve to across the headings that carry it, so that the placement reading (findings 84 and 106) bears
    /// out TGN's Birmingham under England and sets Alabama's aside. Siblings resolving to two different places leave the string as it was.
    /// Counted 2026-11-08: 73 of the 106 queued keywords:sub strings have such a sibling.
    /// </summary>
    private async Task<StringReading> WithSiblingPlacementAsync(SourceString s, StringReading reading, CancellationToken ct)
    {
        if (reading.Qualifier is not null || reading.Parts is not null || !reading.Classes.Contains(EntityClass.Place)) return reading;
        if (!_options.Contexts.Values.Any(r => r.Parts is { Shape: PartsShape.Compound } pr && pr.Context == s.Context)) return reading;
        var places = new Dictionary<string, Entity>(StringComparer.OrdinalIgnoreCase);
        foreach (var parent in await store.ParentsAsync(s.Id, ct))
            foreach (var sibling in await store.PartsAsync(parent.Id, ct))
            {
                if (sibling.Id == s.Id || sibling.Normalised == s.Normalised) continue;
                if (await store.DecisionForAsync(sibling.Id, ct) is not { EntityId: { } entityId }) continue;
                if (await store.ResolveEntityAsync(entityId, ct) is not { Class: EntityClass.Place, Status: not EntityStatus.Provisional, Label: { } label } place) continue;
                places.TryAdd(place.Id, place);
            }
        if (places.Count != 1) return reading;
        var qualifier = Qualified.Split(places.Values.First().Label!).Name;
        // only a sibling that TGN knows as an ancestor of a place of this name: the first run of the rule (jnagjy, 2026-11-08) put
        // "Birmingham" on "Alabama" (the narrower sibling), "England" on "Audiences" and "Dublin" on "Architecture" (subjects, not places),
        // and queued or minted what had been accepted. A string with no TGN record of its name, or none under the sibling, keeps its reading
        var known = false;
        foreach (var tgn in await store.FindAuthoritiesByLabelsAsync(reading.Keys, "tgn", null, 50, ct))
            if (ParentAndType(tgn) is { Parent: { } parent } && parent.Split(',').Select(x => x.Trim()).Any(seg => string.Equals(seg, qualifier, StringComparison.OrdinalIgnoreCase))) { known = true; break; }
        if (!known) return reading;
        return reading with { Qualifier = qualifier, IsQualified = true, QualifierFrom = $"its heading's part {qualifier}" };
    }

    /// <summary>How a string is read under its context's rule: the name part, keys, classes, lifespan.</summary>
    public StringReading Read(SourceString s)
    {
        var rule = _options.Contexts.TryGetValue(s.Context, out var r) ? r : _options.DefaultContext;
        return StringReading.Read(s, rule, ParserFor(rule.AgentProfile));
    }

    /// <summary>Reads the string and finds what it would be decided as, writing nothing. With <paramref name="includeStore"/> false the store's own entities are not consulted, so an old decision cannot answer itself.</summary>
    public async Task<Evaluation> EvaluateAsync(string dataset, SourceString s, bool includeStore = true, CancellationToken ct = default)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var plain = await WithWholeConceptAsync(s, await WithHyphenatedHeadAsync(s, Read(s), ct), ct);
        var reading = await WithQualifierAncestorsAsync(plain, ct);
        Time("read", sw);
        var first = KeptApart(s, reading, NotHerHusband(s, reading, await NoPersonForABodyAsync(dataset, s, reading, await EvaluateReadingAsync(dataset, s, reading, includeStore, ct), ct)));
        if (first.Outcome is not (Outcome.Queued or Outcome.Minted)) return first;
        // finding 114 as a tie-breaker, not a reading: a sibling part's place qualifies the string only when the plain reading could not
        // settle it, since a country qualifier placed every English Hull and Nottingham equally and queued what the project's one entity
        // of the name had taken (the second run of the rule, m6dfm6, 2026-11-08)
        var sibling = await WithSiblingPlacementAsync(s, plain, ct);
        if (sibling.Qualifier is null) return first;
        var placedReading = await WithQualifierAncestorsAsync(sibling, ct);
        var second = KeptApart(s, placedReading, NotHerHusband(s, placedReading, await NoPersonForABodyAsync(dataset, s, placedReading, await EvaluateReadingAsync(dataset, s, placedReading, includeStore, ct), ct)));
        return second.Outcome is Outcome.MatchedStore or Outcome.Accepted ? second : first;
    }

    // a family's name to the side it was kept on: a thing's name, or (for a name that stands apart) the name itself
    private Dictionary<string, (FamilyRule Rule, string Side)>? _sides;
    private Dictionary<string, (FamilyRule Rule, string Side)> Sides => _sides ??= _options.Families.Where(f => !f.Left)
        .SelectMany(f => f.Names.Select(n => (Name: n, Rule: f, Side: f.ThingOf(n)?.Name ?? "\u0000" + n)))
        .GroupBy(x => x.Name, StringComparer.Ordinal).ToDictionary(g => g.Key, g => (g.First().Rule, g.First().Side), StringComparer.Ordinal);

    private (FamilyRule Rule, string Side)? SideOf(string? label)
    {
        if (string.IsNullOrWhiteSpace(label) || Sides.Count == 0) return null;
        if (Sides.TryGetValue(string.Join(' ', Reconciliation.Families.Fold(label)), out var whole)) return whole;
        var bare = System.Text.RegularExpressions.Regex.Replace(label, @"\s*\([^)]*\)", "");
        return bare != label && Sides.TryGetValue(string.Join(' ', Reconciliation.Families.Fold(bare)), out var plain) ? plain : null;
    }

    /// <summary>
    /// What a person kept as DIFFERENT on the Families page is not decided together by the rules (the owner, 2026-12-01 and 02:
    /// "National Gallery (Great Britain)" and "National Gallery" the same, "National Gallery (Washington, D.C.)" different; and the
    /// entity "Tate Britain" found holding his Tate Gallery's and his Tate Britain's records and both bodies' identifiers, voted
    /// together by the sources' own links). A string that is a name of a family, about to be accepted onto records, or matched to
    /// an entity of the project, one of which is NAMED as another side of that family, goes to the desk instead, the reason on the
    /// offending row. Names in the same thing, and names no family holds, pass untouched; an override or a person's decision is not
    /// an evaluation of the rules and is not touched here.
    /// </summary>
    private static readonly System.Text.RegularExpressions.Regex WrittenAsAWife = new(@"\bMrs\b", System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>
    /// A name written as a wife's under her husband's ("Mrs. Nelson A. Rockefeller", "Mr. and Mrs. Dana G. Leavitt") is not put,
    /// without a person's say, on a person's record or a person's entity that does not itself say "Mrs": the name within is HIS,
    /// and the record found by it is most likely his (the owner, 2026-12-04: an auction library's owner so matched to the Library of
    /// Congress's and ULAN's Nelson A. Rockefeller). The record is still offered: sometimes it is hers. A person's decision and an
    /// override are not touched here.
    /// </summary>
    private static Evaluation NotHerHusband(SourceString s, StringReading reading, Evaluation e)
    {
        if (e.Outcome is not (Outcome.Accepted or Outcome.MatchedStore) || !WrittenAsAWife.IsMatch(s.Raw)) return e;
        const string why = "the string is written as a wife's (\"Mrs\") and this may be her husband: the desk's";
        if (e.Outcome == Outcome.Accepted)
        {
            var live = e.Accepted?.Members.Where(m => !m.Veto && !m.SetAside).ToList() ?? [];
            if (live.Count == 0 || live.Any(m => m.Candidate.Class != EntityClass.Person || (m.Candidate.Label is { } l && WrittenAsAWife.IsMatch(l)))) return e;
        }
        else if (e.StoreMatch is not { Class: EntityClass.Person } entity || entity.Status == EntityStatus.Confirmed || entity.Labels.Append(entity.Label ?? "").Any(WrittenAsAWife.IsMatch)) return e;
        var groups = e.Groups.Select(g => g with { Members = g.Members.Select(m => !m.Veto && m.Candidate.Class == EntityClass.Person && !m.Reason.Contains(why, StringComparison.Ordinal) ? m with { Reason = m.Reason + "; " + why } : m).ToList() }).ToList();
        return new Evaluation(Outcome.Queued, reading, groups, Note: "written as a wife's name; the record or entity found may be her husband's");
    }

    private Evaluation KeptApart(SourceString s, StringReading reading, Evaluation e)
    {
        if (e.Outcome is not (Outcome.Accepted or Outcome.MatchedStore) || SideOf(s.Raw) is not { } mine) return e;
        string? Other(string? label) => SideOf(label) is { } theirs && ReferenceEquals(theirs.Rule, mine.Rule) && theirs.Side != mine.Side ? theirs.Side.TrimStart('\u0000') : null;
        if (e.Outcome == Outcome.MatchedStore)
        {
            if (e.StoreMatch is not { } entity || Other(entity.Label) is not { } side) return e;
            var why = $"kept apart on the Families page: this entity is named as \"{side}\", a different thing of the family \"{mine.Rule.Key}\"";
            return new Evaluation(Outcome.Queued, reading, e.Groups.Select(g => g with { Members = g.Members.Select(m => m.Candidate.EntityId == entity.Id ? m with { Reason = m.Reason + "; " + why } : m).ToList() }).ToList(),
                Note: $"a name of the family \"{mine.Rule.Key}\"; the entity it would match is another thing of it");
        }
        if (e.Accepted is not { } accepted) return e;
        var offending = accepted.Members.Where(m => !m.Veto && !m.SetAside && Other(m.Candidate.Label) is not null).Select(m => m.Candidate.Uri).ToHashSet(StringComparer.Ordinal);
        if (offending.Count == 0) return e;
        // the sources' own links had gathered two bodies' records into one group (the vote that made one entity of the Tate Gallery
        // and Tate Britain). Where a record of the group is NAMED as this string's own side, the string is accepted onto the group
        // WITHOUT the other side's records: they are set aside, and the entity is made of this thing's identifiers alone. Where no
        // record is named as its side there is nothing to say which records are its own, and it goes to the desk.
        var mineToo = accepted.Members.Any(m => !m.Veto && !m.SetAside && !offending.Contains(m.Candidate.Uri) && SideOf(m.Candidate.Label) is { } theirs && ReferenceEquals(theirs.Rule, mine.Rule) && theirs.Side == mine.Side);
        if (mineToo)
        {
            CandidateGroup Trim(CandidateGroup g) => g with
            {
                Members = g.Members.Select(m => offending.Contains(m.Candidate.Uri)
                    ? m with { SetAside = true, Reason = m.Reason + $"; set aside: kept apart on the Families page, this record is named as \"{Other(m.Candidate.Label)}\", a different thing of the family \"{mine.Rule.Key}\"" } : m).ToList(),
            };
            return e with { Accepted = Trim(accepted), Groups = e.Groups.Select(g => ReferenceEquals(g, accepted) || g.Members.Any(m => offending.Contains(m.Candidate.Uri)) ? Trim(g) : g).ToList() };
        }
        return new Evaluation(Outcome.Queued, reading, e.Groups.Select(g => g with
        {
            Members = g.Members.Select(m => offending.Contains(m.Candidate.Uri)
                ? m with { Reason = m.Reason + $"; kept apart on the Families page: this record is named as \"{Other(m.Candidate.Label)}\", a different thing of the family \"{mine.Rule.Key}\"" } : m).ToList(),
        }).ToList(), Note: $"a name of the family \"{mine.Rule.Key}\"; a record it would be accepted onto is another thing of it");
    }

    /// <summary>
    /// Whether a name read in a field of bodies is plainly a body's by its wording: a legal suffix ("Matthiesen Ltd"), an ampersand
    /// ("Arnold &amp; Tripp", "Bennett &amp; Son"), "Messrs", or one of the project's body words after the first word ("The Henry Moore
    /// Foundation", "Herbert Press"; not "Press, Herbert").
    /// </summary>
    public bool PlainlyABodyByWording(StringReading reading)
    {
        if (reading.Classes.Count == 0 || reading.Classes[0] != EntityClass.Group) return false;
        var key = StringKey.Normalise(reading.Text);
        if (key.Length == 0) return false;
        if (NameForms.HasLegalSuffix(key) || key.Contains(" & ", StringComparison.Ordinal) || key.StartsWith("messrs", StringComparison.Ordinal)) return true;
        var words = key.Split([' ', ',', '.', '(', ')'], StringSplitOptions.RemoveEmptyEntries);
        return words.Skip(1).Any(w => _options.BodyWords.Contains(w, StringComparer.OrdinalIgnoreCase));
    }

    /// <summary>
    /// A string plainly a body's by its wording does not take, without a person's say, a record its source types as a person, nor an
    /// entity of the project classed a person that no person has confirmed (the owner's desk, 2026-12-01: "Gooden &amp; Fox Ltd" on
    /// ULAN's "Hazlitt, Gooden and Fox", typed a person, "Owner, fl. 1940s-present", and the entity made a person; "The Henry Moore
    /// Foundation" and "The Fine Art Society Plc" the same; and "Herbert Press" the publisher on "Press, Herbert, 1933-", a person
    /// indeed). The rule cannot tell the firm wrongly typed from the wrong thing, so both go to the desk, the candidates shown.
    /// </summary>
    private async Task<Evaluation> NoPersonForABodyAsync(string dataset, SourceString s, StringReading reading, Evaluation e, CancellationToken ct)
    {
        if (e.Outcome is not (Outcome.Accepted or Outcome.MatchedStore) || !PlainlyABodyByWording(reading)) return e;
        const string why = "the string is a body's by its wording and this is a person: the desk's";
        IReadOnlyList<CandidateGroup> Marked(IReadOnlyList<CandidateGroup> groups) => groups.Select(g => g with
        {
            Members = g.Members.Select(m => !m.Veto && m.Candidate.Class == EntityClass.Person && !m.Reason.Contains(why, StringComparison.Ordinal) ? m with { Reason = m.Reason + "; " + why } : m).ToList(),
        }).ToList();
        if (e.Outcome == Outcome.Accepted)
        {
            if (e.Accepted is not { } accepted) return e;
            var live = accepted.Members.Where(m => !m.Veto && !m.SetAside).ToList();
            if (live.Count == 0 || live.Any(m => m.Candidate.Class != EntityClass.Person)) return e;
            return new Evaluation(Outcome.Queued, reading, Marked(e.Groups), Note: "a body by its wording; the record is of a person");
        }
        if (e.StoreMatch is not { Class: EntityClass.Person } entity || entity.Status == EntityStatus.Confirmed) return e;
        // the card shows what the sources have beside the project's entity
        var fromSources = await EvaluateReadingAsync(dataset, s, reading, includeStore: false, ct);
        var groups = e.Groups.Concat(fromSources.Groups.Where(g => g.Members.All(m => m.Candidate.EntityId != entity.Id))).ToList();
        return new Evaluation(Outcome.Queued, reading, Marked(groups), Note: "a body by its wording; the project's entity of the name is a person");
    }

    private static readonly System.Text.RegularExpressions.Regex AssertedViaf = new(@"\bVIAF(?:\s*ID)?\s*:?\s*(\d{4,22})\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Compiled);
    private static readonly System.Text.RegularExpressions.Regex AssertedUlan = new(@"\bULAN(?:\s*ID)?\s*:?\s*(\d{6,12})\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>The identifiers a cataloguer's note names, as the store keys them: "VIAF: 12345", "VIAF ID: 12345", "ULAN: 500124477". A note that names none (a slip of the pen, "VIA: 123") gives none.</summary>
    public static IReadOnlyList<string> AssertedIdentifiers(string? written)
    {
        if (string.IsNullOrWhiteSpace(written)) return [];
        return AssertedViaf.Matches(written).Select(m => AuthorityUris.Viaf + m.Groups[1].Value).Concat(AssertedUlan.Matches(written).Select(m => AuthorityUris.Ulan + m.Groups[1].Value)).Distinct(StringComparer.Ordinal).ToList();
    }

    private static readonly System.Text.RegularExpressions.Regex AssertedOfAName = new(@"^([a-z:]+): (.*) = (\S+)$", System.Text.RegularExpressions.RegexOptions.Compiled | System.Text.RegularExpressions.RegexOptions.Singleline);
    private static readonly string[] AssertedNamespaces = [AuthorityUris.LocNames, AuthorityUris.LocSubjects, AuthorityUris.LocGenreForms, AuthorityUris.Ulan, AuthorityUris.Aat, AuthorityUris.Tgn, AuthorityUris.Viaf, AuthorityUris.Wikidata, AuthorityUris.Gnd, AuthorityUris.Fast, AuthorityUris.Mesh];

    /// <summary>
    /// The identifiers one value of a record's identifier field gives FOR ONE STRING. A record that names several things says which
    /// identifier is whose ("person: Hodgkin, Eliot, 1905-1987 = http://id.loc.gov/authorities/names/n50012345", as the MARC collector
    /// writes a field's $0 and $1): only the line of the string's own context and name counts, and only an identifier in a namespace
    /// the store keys (a FAST number, or a local system's, is nothing it can look up). A value not of that form is a cataloguer's
    /// note about the record's one subject, read by <see cref="AssertedIdentifiers"/>.
    /// </summary>
    public static IReadOnlyList<string> AssertedFor(string? written, string context, string normalised)
    {
        if (string.IsNullOrWhiteSpace(written)) return [];
        if (AssertedOfAName.Match(written) is not { Success: true } m) return AssertedIdentifiers(written);
        if (m.Groups[1].Value != context || StringKey.Normalise(m.Groups[2].Value) != normalised) return [];
        var uri = AuthorityUris.Canonical(m.Groups[3].Value);
        return AssertedNamespaces.Any(n => uri.StartsWith(n, StringComparison.Ordinal)) ? [uri] : [];
    }

    /// <summary>
    /// <see cref="DecisionMethod.Asserted"/>. The identifier is looked for as a record of the store, and through the records whose own
    /// links name it (a VIAF number has no index of its own: the Library of Congress's, ULAN's and Wikidata's records say which
    /// cluster they are in); the commit then finds the project entity that already carries any of them. Accepted where the records
    /// it reaches are one thing and their dates do not conflict with the string's; queued, with the number and what it reached on
    /// the card, where they conflict, where two numbers reach two things, or where the number reaches nothing the store has and no
    /// entity of the project carries it. Null when the string's records give no identifier, and the string is reconciled as any other.
    /// </summary>
    /// <summary>The most years between two sources' dates for one person's birth, or death, that an asserted identifier lets pass: the assistant's figure.</summary>
    public const int AssertedYearsApart = 10;

    /// <summary>Whether two lifespans put a birth or a death more than <see cref="AssertedYearsApart"/> years apart, on a side both date to a year or a few.</summary>
    public static bool FarApart(Lifespan? a, Lifespan? b)
    {
        if (a is null || b is null) return false;
        static bool Far(DateTimeOffset? a1, DateTimeOffset? a2, DateTimeOffset? b1, DateTimeOffset? b2) =>
            Lifespan.Tight(a1, a2) && Lifespan.Tight(b1, b2) && (a1!.Value.Year - b2!.Value.Year > AssertedYearsApart || b1!.Value.Year - a2!.Value.Year > AssertedYearsApart);
        return Far(a.BeginEarliest, a.BeginLatest, b.BeginEarliest, b.BeginLatest) || Far(a.EndEarliest, a.EndLatest, b.EndEarliest, b.EndLatest);
    }

    private async Task<Evaluation?> AssertedAsync(string dataset, SourceString s, StringReading reading, string field, bool includeStore, CancellationToken ct)
    {
        var uris = (await store.RecordFieldValuesAsync(s.Id, field, ct)).SelectMany(v => AssertedFor(v, s.Context, s.Normalised)).Distinct(StringComparer.Ordinal).ToList();
        if (uris.Count == 0) return null;
        var candidates = new List<Candidate>();
        var held = false;
        foreach (var uri in uris)
        {
            var own = await store.GetAuthorityAsync(uri, ct);
            var linked = (await store.FindAuthoritiesBySameAsAsync(uri, ct)).Take(12).ToList();
            if (includeStore && (await store.FindEntitiesByEquivalentAsync(uri, ct)).Any(e => e.Dataset == dataset && e.MergedInto is null)) held = true;
            // the identifier itself, as a record where the store has it and as a bare address where it has not: either way a member of
            // the group, so that the entity made or found carries it
            candidates.Add(own is not null ? LocalIndexSource.ToCandidate(own, reading, "asserted") with { NameScore = 1.0 }
                : new Candidate(uri, AuthorityUris.SourceOf(uri), reading.Text, null, null, [], "asserted", 1.0, null, null));
            foreach (var record in linked.Where(r => r.Uri != uri)) candidates.Add(LocalIndexSource.ToCandidate(record, reading, "asserted") with { NameScore = 1.0 });
            // and the records the named record itself says it is (a FAST heading names the Library of Congress heading it was made
            // from): so a string given by its FAST number and its LCSH one reaches one thing, and a FAST number alone the thing known
            if (own is not null)
                foreach (var same in own.SameAs.Where(u => u != uri).Take(6))
                    if (await store.GetAuthorityAsync(same, ct) is { } named) candidates.Add(LocalIndexSource.ToCandidate(named, reading, "asserted") with { NameScore = 1.0 });
        }
        var said = $"; the identifier its own record gives ({string.Join(", ", uris.Select(u => u[(u.LastIndexOf('/') + 1)..]))})";
        // the cataloguers chose the record knowing the person: a year or a decade between their dates and a source's is the sources
        // differing, as they do ("Abbott; Lemuel Francis (ca.1760-1803)" against Wikidata's 1760-1802, "Astley; John (ca.1730-1787)"
        // against 1720-1787), and is not at odds. A birth or a death more than ten years out is (the first preview, 2026-11-28: of 50
        // conflicts 45 were such differences or dates the archive writes in words, and the rest real: "Boultbee; John (1753-1812)"
        // given the number of Thomas Pownall Boultbee, 1818-1884)
        var scored = Score(reading, candidates.DistinctBy(c => c.Uri).ToList(), _options.MaxPersonLifetimeYears, null, _options.HomePlace)
            .Select(m => m.DatesConflict && !FarApart(reading.Lifespan, m.Candidate.Lifespan)
                ? m with { Veto = false, DatesConflict = false, Reason = m.Reason.Replace("dates conflict", "dates differ a little", StringComparison.Ordinal) }
                : m)
            .Select(m => m with { Reason = m.Reason + said }).ToList();
        // the record the cataloguer named is of a kind the field allows: what kind a record LINKED to it is said to be does not put the
        // name at odds (the owner, 2026-12-03, on the second MARC trial: nine bodies waited because Wikidata types the building a
        // Place: "Canterbury Cathedral", "Grand Palais (Paris, France)"). Its dates still do.
        if (scored.Any(m => uris.Contains(m.Candidate.Uri) && m.Candidate.Class is { } own && reading.Classes.Contains(own) && !m.Veto))
            scored = [.. scored.Select(m => !uris.Contains(m.Candidate.Uri) && m.Veto && !m.DatesConflict && m.Candidate.Class is { } cls && !reading.Classes.Contains(cls)
                ? m with { Veto = false, Reason = m.Reason.Replace($"type {cls} not allowed here", $"typed {cls} by this source, the record named is not", StringComparison.Ordinal) }
                : m)];
        // and its dates: where the record named is in the store and ITS dates agree with the string's, the dates another source
        // gives a record linked to it do not put the name at odds (the owner, 2026-12-03: "sounds right, as long as it doesn't
        // undo good work elsewhere"; "Limbourg, Jean de, approximately 1385-approximately 1416" waited on Wikidata's 1350-1416
        // though the Library of Congress heading its record named agreed). NOT where the named record has no dates to agree, nor
        // where the identifier is a bare number the store has no record for (a VIAF number in the archive's notes): there a linked
        // record's dates are the only ones there are, and the name waits as before (counted on the clean PMC build first: its 14
        // archive names waiting on a linked record's dates are all of that second kind, and stay waiting).
        if (scored.Any(m => uris.Contains(m.Candidate.Uri) && m.Candidate.Class is not null && !m.Veto && !m.DatesConflict && (m.DatesAgree || m.DatesNear)))
            scored = [.. scored.Select(m => !uris.Contains(m.Candidate.Uri) && m.DatesConflict
                ? m with { DatesConflict = false, Veto = m.Veto && m.Reason.Contains("not allowed here", StringComparison.Ordinal), Reason = m.Reason.Replace("dates conflict", "this source's dates differ, the record named agrees", StringComparison.Ordinal) }
                : m)];
        // and a FAST heading's form: a FAST record that names ONE Library of Congress heading as its source IS that heading written
        // another way (undated, where the heading has dates: "Gilliam, Sam"; a place broadest first: "New York (State)--New
        // York--Cloisters Gardens"). Where that heading is among the records named and fits, how the FAST record is written is
        // no objection (the owner, 2026-12-03: "2 - yes").
        var fitting = scored.Where(m => uris.Contains(m.Candidate.Uri) && m.Candidate.Class is { } c && reading.Classes.Contains(c) && !m.Veto && !m.DatesConflict).Select(m => m.Candidate.Uri).ToHashSet(StringComparer.Ordinal);
        scored = [.. scored.Select(m => m.Candidate.Source == Authorities.FastLoader.Source && (m.Veto || m.DatesConflict || m.SetAside) && m.Candidate.SameAs is [var from] && fitting.Contains(from)
            ? m with { Veto = false, DatesConflict = false, SetAside = false, Reason = m.Reason + "; FAST's form of the heading named, which fits" }
            : m)];
        var groups = Groups(scored);
        var reached = groups.Where(g => g.Uris.Intersect(uris, StringComparer.Ordinal).Any()).ToList();
        // the same words in the same field of a record under several vocabularies (a genre given as an AAT term, a FAST heading
        // and a Library of Congress one) are the cataloguer saying they are ONE thing: for a CONCEPT, they are put together (the
        // owner, 2026-12-03: "1 - yes"). Not for a person, a body or a place: two identifiers on one such name is the conflict
        // this check exists for.
        if (reached.Count > 1)
        {
            var named = scored.Where(m => uris.Contains(m.Candidate.Uri)).ToList();
            if (named.Count > 1 && named.All(m => m.Candidate.Class == EntityClass.Type && !m.Veto && !m.DatesConflict))
            {
                var first = named[0].Candidate.Uri;
                scored = [.. scored.Select(m => uris.Contains(m.Candidate.Uri) && m.Candidate.Uri != first
                    ? m with { JoinedTo = first, Reason = m.Reason + "; given beside the others for the same words in its record: one thing" }
                    : m)];
                groups = Groups(scored);
                reached = groups.Where(g => g.Uris.Intersect(uris, StringComparer.Ordinal).Any()).ToList();
            }
        }
        if (reached.Count != 1) return new Evaluation(Outcome.Queued, reading, groups, Note: "the identifiers its record gives reach more than one thing");
        var group = reached[0];
        if (group.Vetoed || group.Members.Any(m => m.Veto || m.DatesConflict))
        {
            var odd = group.Members.FirstOrDefault(m => m.Veto || m.DatesConflict);
            return new Evaluation(Outcome.Queued, reading, groups, Note: "the identifier its record gives names a record at odds with the string" + (odd is null ? "" : $": {odd.Candidate.Source} {odd.Candidate.Label}: {odd.Reason}"));
        }
        // nothing but the bare number, and no entity of the project carries it: nothing to decide it as yet
        if (!held && group.Members.All(m => uris.Contains(m.Candidate.Uri) && m.Candidate.Label == reading.Text && m.Candidate.Class is null))
            return new Evaluation(Outcome.Queued, reading, groups, Note: "the identifier its record gives is not in the local indexes");
        if (includeStore && await HoldersAsync(dataset, group.Uris, ct) > 1) return new Evaluation(Outcome.Queued, reading, groups, Note: "the identifier its record gives is on two of the project's entities");
        return new Evaluation(Outcome.Accepted, reading, groups, Accepted: group, AcceptedMethod: DecisionMethod.Asserted);
    }

    private async Task<Evaluation> EvaluateReadingAsync(string dataset, SourceString s, StringReading reading, bool includeStore, CancellationToken ct, bool readAsserted = true)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        if (reading.Key.Length == 0) return new Evaluation(Outcome.Skipped, reading, []);

        // 1. overrides, by the whole string and by the name part
        var over = await store.OverrideForAsync(dataset, s.Context, s.Normalised, ct);
        if (over is null && reading.Key != s.Normalised) over = await store.OverrideForAsync(dataset, s.Context, reading.Key, ct);
        Time("overrides", sw);
        if (over is not null) return new Evaluation(Outcome.Overridden, reading, [], Override: over);
        // 1b. an identifier the source's own cataloguers wrote on the string's record is their decision (DecisionMethod.Asserted)
        if (readAsserted && s.Id > 0 && _options.Contexts.TryGetValue(s.Context, out var assertedRule) && assertedRule.AssertedField is { } assertedField
            && await AssertedAsync(dataset, s, reading, assertedField, includeStore, ct) is { } asserted)
        {
            if (asserted.Outcome != Outcome.Queued) return asserted;
            // the desk's: beside what the identifier reached, the name's ordinary candidates, which a reviewer otherwise searches for
            // (the second desk round, 2026-11-29: "Gaddi; Taddeo" waited on a VIAF number and a Wikidata item, with ULAN's and the
            // Library of Congress's records of him a search away; six of the first ten archive cards needed that search). Nothing is
            // accepted for them: the string waits for the reason the identifier gave
            var ordinary = await EvaluateReadingAsync(dataset, s, reading, includeStore, ct, readAsserted: false);
            var reached = asserted.Groups.SelectMany(g => g.Uris).ToHashSet(StringComparer.Ordinal);
            return asserted with { Groups = [.. asserted.Groups, .. ordinary.Groups.Where(g => !g.Uris.Any(reached.Contains))] };
        }
        // a list is not looked up itself (an override on the whole still wins above): its parts are, by DecomposeAsync. A compound
        // heading is looked up whole first, and decomposes below when nothing holds it
        if (reading.Shape == PartsShape.List) return new Evaluation(Outcome.Decomposed, reading, []);
        // a name of one letter is not a name (finding 106, 2026-11-05): "l" in the place field was accepted as an exact single onto TGN's
        // one "L", a locality in Idaho, and the entity so made then carried "L (colonnade)" in the second pass. Queued, matching nothing
        // silently and carrying nothing; the desk reads it
        if (reading.Text.Length == 1 && char.IsLetter(reading.Text[0])) return new Evaluation(Outcome.Queued, reading, [], Note: "a name of one letter is not a name");

        // 2. the store: entities already minted whose labels match
        var candidates = new List<Candidate>();
        var storeMatches = new Dictionary<string, Entity>(StringComparer.Ordinal);
        var heldFromQueue = false; // the held answer is to a queued string, to which an entity with records answers only from the top (finding 110)
        ScoredCandidate? amongNamesakes = null; // the store's one answer to an undated maker's name, held until the indexes say how many people of the name lived at its records
        ScoredCandidate? undatedForDated = null; // the store's one answer to a string that states years, an entity that states none, held until the indexes are read
        ScoredCandidate? fromTheTop = null; // the store's one answer to a queued string, held until the indexes say it is at the top (finding 110)
        if (includeStore)
        {
            // (one question for every class and key of the reading: asked one by one they were most of a reconcile's time)
            foreach (var e in await store.FindEntitiesByLabelsAsync(reading.Keys, dataset, reading.Classes, ct))
                storeMatches[e.Id] = e;
            // the string's own placeholder is never a candidate (finding 104, 2026-10-26, the owner's decision after run awn284): the
            // provisional entity minted from the string when it was queued copies its name, qualifier and dates, so it agrees with the
            // string on everything, and every rule that reads agreement among candidates was a hole until told otherwise (findings 95, 101
            // and 102 closed three, one rule each; those exclusions stay for twins' placeholders, which may still be the entity a sibling
            // is accepted onto). The string's own current decision names it
            var standing = await store.DecisionForAsync(s.Id, ct);
            if (standing is { Method: DecisionMethod.Queued, EntityId: { } own }) storeMatches.Remove(own);
            foreach (var e in storeMatches.Values)
                candidates.Add(await StoreCandidateAsync(e, reading, ct));
            Time("store", sw);
            // one acceptable entity, or one acceptable entity with authority behind it among provisional lookalikes. An entity
            // minted for a string that is itself awaiting review never answers silently; an entity minted because nothing
            // was found anywhere does, so the same unknown name across contexts becomes one local authority.
            var storeScored = (await ScoreWithNearbyAsync(reading, candidates, ct)).Where(c => !c.Veto && !c.SetAside && !c.SomeRecordsOnly && c.Score >= _options.AcceptScore && !c.Candidate.ByPossessive).ToList(); // a firm named for the man is the desk's, never a silent match (finding 105)
            // in a qualified context ("Heaton, Bradford") an entity answers silently only when its qualifier agrees with the string's, or
            // neither has one: a bare "Heaton" must meet the namesakes in the indexes, not fall to whichever Heaton was aligned first
            if (reading.IsQualified) storeScored = storeScored.Where(c => c.QualifierAgrees == true || (reading.Qualifier is null && c.Candidate.Placement is null)).ToList();
            // in any context, a qualifier the walk resolved to a county or above names a known place, and an entity whose placement
            // contradicts it is not matched silently; nor is an entity of another level by a qualifier that is a level word ("(Province)")
            // (finding 106, 2026-11-05; measured over awn284 and evhvuw: sixteen such matches, twelve wrong, Morris's Red House and the
            // Yorkshire one onto Britten's at Aldeburgh among them, "Hannover (Province)" onto a Hannover in North Dakota). Finding 66's
            // veto did not reach them: under finding 90 a town is not a place that makes a placement "elsewhere", and the entity's country
            // is inside the qualifier's chain. A qualifier that resolves to nothing ("Harewood House (Leeds)") is untouched, as the filter
            // withdrawn on 2026-10-24 asked; the index stage withholds the same entity's vote (CarriedBy), or the string would meet it there
            storeScored = storeScored.Where(c => Contradiction(reading, c) is null).ToList();
            // in any other context a qualified heading never takes an entity placed elsewhere: "Lincoln (England)" is not the project's
            // "Lincoln, Neb", placed in Nebraska through its TGN equivalent (finding 84, 2026-10-24). The veto in Score does this when the
            // string's qualifier resolves to a known place; a filter on any disagreement was tried the same day and withdrawn, since a
            // town's name ("Harewood House (Leeds)") resolves to nothing and the project's "Harewood House (England)" must still answer
            var firm = storeScored.Where(c => !c.Candidate.Provisional).ToList();
            var chosen = storeScored.Count == 1 ? storeScored[0] : firm.Count == 1 ? firm[0] : null;
            // two of the project's entities, one labelled with the whole heading as written ("Surrealism (Literature)") and one with its
            // bare form ("Surrealism"): the heading names the first (finding 81, 2026-10-23)
            if (chosen is null && reading.LabelOverride is { } wholeLabel && firm.Count > 1)
            {
                var wholeKey = StringKey.Normalise(wholeLabel);
                var ofWhole = firm.Where(c => storeMatches[c.Candidate.EntityId!].Label is { } l && StringKey.Normalise(l) == wholeKey).ToList();
                if (ofWhole.Count == 1) chosen = ofWhole[0];
            }
            // a body's name that is, whole and as written, ANOTHER authority's heading is not the project's entity of the same name under
            // another qualifier (the owner's word, 2026-12-15, after a count: of 144 rule-decided bodies on a heading that names a country,
            // "Council for the Encouragement of Music and the Arts (Northern Ireland)", LoC's own heading, stood on the project's
            // "... (Great Britain)", another of LoC's). Only where a source has the string's very heading and the entity does not hold
            // that record but holds ANOTHER of the same source, so that the source itself tells the two apart: "Harewood House (Leeds)",
            // no one's heading, still takes the project's "Harewood House (England)", and LoC's "Chatsworth (England)" the project's
            // "Chatsworth (Derbyshire)" that holds TGN's record and none of LoC's (38 read, 2026-12-15: the wider rule held back 25 right)
            if (chosen is not null && (chosen.Candidate.Class ?? reading.Classes[0]) != EntityClass.Person && reading.String.Raw.Trim() is var asWritten
                && Qualified.Split(asWritten).Qualifier is { } writtenQualifier && storeMatches[chosen.Candidate.EntityId!] is { Label: { } heldLabel } held
                && Qualified.Split(heldLabel).Qualifier is { } heldQualifier && Qualified.Agrees(writtenQualifier, heldQualifier) == false)
            {
                var headings = await store.FindAuthoritiesByLabelsAsync(NameMatcher.Keys(asWritten), null, null, 50, ct);
                if (headings.Any(h => string.Equals(h.Label?.Trim(), asWritten, StringComparison.OrdinalIgnoreCase) && !held.Equivalents.Any(q => q.Uri == h.Uri) && held.Equivalents.Any(q => q.Source == h.Source))) chosen = null;
            }
            if (chosen is not null && chosen.Candidate.ProvisionalQueued) chosen = null;
            // a queued string reconsidered (the second pass, the desk looking again) is one its own indexes could not settle, and an entity
            // with records behind it answers it silently only from the top: when the string's index stage puts one of those records at the
            // top score (finding 110, 2026-11-06, run jr8hf5: seven of the second pass's 107 settlements were onto an entity whose record
            // the first pass had scored below the top, "Apollo" in publisher onto the deity made minutes earlier from "Apollo (Deity)",
            // under ULAN's body and LoC's "Apollo, 1980-" at 1.00; three of the seven wrong, no score separating them from the four right,
            // so the desk reads all seven). An entity with no records, a lookalike minted for a name nothing knew, answers as before: the
            // same unknown name across contexts is one local authority
            // these two are asked before the queued string's "from the top" below: a queued string looked at again (a run's second pass,
            // `redecide --method queued`) was answered from the top and never met them, so the 722 authors the namesake rule had sent to
            // the desk would have gone straight back at the next look (the dry run of 2026-12-01: 692 of them "matched in the store")
            // a string that states a person's years does not take by its name an entity that states none while a source has a record of
            // the name with those years (the owner, 2026-11-29, after the first build of a project with no import: in the working
            // project "Parr, Martin, 1952-" stood on an entity the import had made of LoC's undated "Parr, Martin", another man, with
            // LoC's "Parr, Martin, 1952-2025" never looked for; "Johnson, Samuel, 1709-1784" and "Walker, Barbara, 1964-" the same;
            // about 130 such strings). Nothing in an undated entity contradicts the years, so nothing stopped it. Where the indexes
            // have no such record the entity answers as before: the same person may be known here without dates
            if (chosen is not null && reading.HasLifespan && chosen.Candidate.Lifespan is null && (chosen.Candidate.Class ?? reading.Classes[0]) == EntityClass.Person) { undatedForDated = chosen; heldFromQueue = standing is { Method: DecisionMethod.Queued } && storeMatches[chosen.Candidate.EntityId!].Equivalents.Count > 0; chosen = null; }
            // an undated maker's name does not take the project's entity of the name silently where the sources have two or more dated
            // people of the name who were alive at the string's records: which of them the run met first is no evidence (the builds of
            // 2026-11-29 and 30: "Gay, John (author)" on the John Gay of 1909-1999 made minutes earlier from a subject heading, where a
            // person had said the poet; counted on 4,157 such authors and the hand decisions among them: 708 have two or more dated
            // namesakes that fit, and there the rule's answer was wrong 15 times in 36; among the other 3,449 once in 21)
            if (chosen is not null && !reading.HasLifespan && (chosen.Candidate.Class ?? reading.Classes[0]) == EntityClass.Person
                && _options.Contexts.TryGetValue(reading.String.Context, out var makerRule) && makerRule.NamesMakers) { amongNamesakes = chosen; heldFromQueue = standing is { Method: DecisionMethod.Queued } && storeMatches[chosen.Candidate.EntityId!].Equivalents.Count > 0; chosen = null; }
            if (chosen is not null && standing is { Method: DecisionMethod.Queued } && storeMatches[chosen.Candidate.EntityId!].Equivalents.Count > 0) { fromTheTop = chosen; chosen = null; }
            if (chosen is not null)
                return new Evaluation(Outcome.MatchedStore, reading, [Group([chosen])], StoreMatch: storeMatches[chosen.Candidate.EntityId!], StoreChoice: chosen);
        }

        // 3. local indexes (remote sources come in step 3b)
        var truncated = false;
        foreach (var source in sources.Where(x => !x.IsRemote))
        {
            var found = await source.FindAsync(reading, ct);
            candidates.AddRange(found.Candidates);
            truncated |= found.Truncated;
            Time("source:" + source.Name, sw);
        }

        var groups = Groups(await ScoreWithNearbyAsync(reading, candidates, ct));
        Time("score", sw);
        var live = groups.Where(g => !g.Vetoed).ToList();
        var top = live.FirstOrDefault();
        if (amongNamesakes is not null)
        {
            var entityId = amongNamesakes.Candidate.EntityId!;
            var fitting = live.Where(g => g.Members.Any(m => !m.Veto && !m.SetAside && m.Candidate.EntityId is null && m.AliveAtRecords && m.Candidate.Lifespan is not null)).ToList();
            // one who fits, and it is another than the entity's own record: the entity is not the answer either
            var held = storeMatches[entityId].Equivalents.Select(q => q.Uri).ToHashSet(StringComparer.Ordinal);
            var another = fitting.Count == 1 && held.Count > 0 && !fitting[0].Members.Any(m => held.Contains(m.Candidate.Uri));
            // not among namesakes after all: the entity answers, a queued string's only from the top
            if (fitting.Count < 2 && !another)
            {
                if (!heldFromQueue) return new Evaluation(Outcome.MatchedStore, reading, [Group([amongNamesakes])], StoreMatch: storeMatches[entityId], StoreChoice: amongNamesakes);
                fromTheTop = amongNamesakes;
            }
            var why = another ? "the one dated person of the name alive at this string's records is another" : $"the sources have {fitting.Count} dated people of the name alive at this string's records";
            if (fromTheTop is null) groups = groups.Select(g => g with { Members = g.Members.Select(m => m.Candidate.EntityId == entityId ? m with { Reason = m.Reason + $"; the project's entity of the name, but {why}: no silent answer" } : m).ToList() }).ToList();
            live = groups.Where(g => !g.Vetoed).ToList();
            top = live.FirstOrDefault();
        }
        if (undatedForDated is not null)
        {
            var entityId = undatedForDated.Candidate.EntityId!;
            var own = storeMatches[entityId].Equivalents.Select(q => q.Uri).ToHashSet(StringComparer.Ordinal);
            var dated = live.SelectMany(g => g.Members).Where(m => !m.Veto && !m.SetAside && m.Candidate.EntityId is null && m.DatesAgree && !own.Contains(m.Candidate.Uri)).ToList();
            if (dated.Count == 0 && !heldFromQueue)
                return new Evaluation(Outcome.MatchedStore, reading, [Group([undatedForDated])], StoreMatch: storeMatches[entityId], StoreChoice: undatedForDated);
            if (dated.Count == 0) fromTheTop = undatedForDated;
            var named = dated.Count == 0 ? "" : dated.OrderByDescending(m => m.Score).First().Candidate.Label;
            if (fromTheTop is null) groups = groups.Select(g => g with { Members = g.Members.Select(m => m.Candidate.EntityId == entityId ? m with { Reason = m.Reason + $"; the project's entity of the name, which states no years, while a source has '{named}' with the years this string states: no silent answer" } : m).ToList() }).ToList();
            live = groups.Where(g => !g.Vetoed).ToList();
            top = live.FirstOrDefault();
        }
        if (fromTheTop is not null && top is not null)
        {
            // the entity's own label scores as a member too, and would lift its group to the top by the very name in question ("Apollo" among
            // the deity's labels): the records are read by their own scores
            var entityId = fromTheTop.Candidate.EntityId!;
            var uris = storeMatches[entityId].Equivalents.Select(q => q.Uri).ToHashSet(StringComparer.Ordinal);
            var records = live.SelectMany(g => g.Members).Where(m => !m.Veto && !m.SetAside && m.Candidate.EntityId is null && uris.Contains(m.Candidate.Uri)).ToList();
            if (records.Count > 0 && records.Max(m => m.Score) >= top.Score - 0.001)
                return new Evaluation(Outcome.MatchedStore, reading, [Group([fromTheTop])], StoreMatch: storeMatches[entityId], StoreChoice: fromTheTop);
            var why = records.Count == 0 ? "none of its records is a candidate here" : $"its records are not at the top here ({records.Max(m => m.Score):0.00} under {top.Score:0.00})";
            groups = groups.Select(g => g with { Members = g.Members.Select(m => m.Candidate.EntityId == entityId ? m with { Reason = m.Reason + $"; the project's entity, but {why}: no silent answer to a queued string (finding 110)" } : m).ToList() }).ToList();
            live = groups.Where(g => !g.Vetoed).ToList();
            top = live.FirstOrDefault();
        }
        // the one candidate whose own source cites a record of the string decides it, whatever stands beside it (DecisionMethod.Cited):
        // the heading told apart by a qualifier that sat third under its undated namesakes ("Smith, Lindsay (Professor of English)").
        // Not where two candidates cite (two people in one string, or a source's own duplicates: the desk's, by record), nor one of age
        // for only some of the records
        var citing = live.Where(g => g.Members.Any(m => !m.Veto && !m.SetAside && m.CitesRecord is not null)).ToList();
        if (citing.Count == 1 && !truncated && !citing[0].Members.Any(m => !m.Veto && m.SomeRecordsOnly))
        {
            if (includeStore && await HoldersAsync(dataset, citing[0].Uris, ct) > 1) return new Evaluation(Outcome.Queued, reading, groups, Truncated: truncated);
            return new Evaluation(Outcome.Accepted, reading, groups, Accepted: citing[0], AcceptedMethod: DecisionMethod.Cited);
        }
        // at acceptance score, a group two independent sources carry outranks one source's higher-scoring record (TGN's Waihou at 1.00
        // through its variant "Thames River", against TGN's Thames with LCSH's heading at 0.97): the owner's outvoted-rivals policy,
        // read at acceptance score rather than at an equal score (finding 50, 2026-10-22)
        var strongest = live.Where(g => g.Score >= _options.AcceptScore).OrderByDescending(g => g.Sources.Count).ThenByDescending(g => g.Score).FirstOrDefault();
        if (strongest is not null && top is not null && strongest != top && strongest.Sources.Count >= 2 && top.Sources.Count <= 1) { live.Remove(strongest); live.Insert(0, strongest); top = strongest; }
        // a rival at acceptance score is a disagreement: another authority, or another provisional lookalike when the top is only a lookalike itself
        var topIsFirm = top is not null && top.Members.Any(m => !m.Veto && !m.Candidate.Provisional);
        // and a possessive lookalike (finding 105: a firm named for the man, at 0.90, shown for the desk and never carried) is no rival at all:
        // not the single's second group, not one of the exact-single's count, not one of the outvoted policy's rivals ("Chartwell (Kent)" lost
        // its single to LoC's "Chartwells (Firm)", "Landmark" its exact-single to ULAN's "Landmarks", "Still" and "Fleming" their votes to
        // the project's "Stills (Gallery)" and Robert Fleming Holdings, "Flemings" among its labels; run v6gjx5, 2026-11-05)
        // nor is a namesake no date speaks for, beside a record whose dates agree with the string's: "Hilliard, Nicholas, 1537-1619" has
        // ULAN's man by his dates, and LoC's undated "Hilliard, Nicholas" beside him says nothing against (the desk run of 2026-11-25,
        // "Morgan, John, 1823-1886"; 77 queued strings counted 2026-11-27, reports/j2.sql). A project entity among the rivals still holds
        // the string for the desk, and so does a near miss on the dates (finding 115), which carries nothing alone
        var topDated = top is not null && top.Members.Any(m => !m.Veto && !m.SetAside && !m.Candidate.ProvisionalQueued && m.DatesAgree && !m.DatesNear && m.Candidate.NameScore >= 0.97);
        bool Undated(CandidateGroup g) => topDated && g.Members.Where(m => !m.Veto && !m.SetAside).All(m => !m.DatesAgree && m.Candidate.EntityId is null);
        var second = live.Skip(1).FirstOrDefault(g => !Lookalike(g) && !Undated(g) && (!topIsFirm || g.Members.Any(m => !m.Veto && !m.Candidate.Provisional)));
        var carried = top is null ? null : CarriedBy(reading, top);
        if (top is not null && carried is null && !top.Members.Any(m => !m.Veto && !m.SetAside && m.QualifierAgrees == true))
            groups = groups.Select(g => g == top ? g with { Members = g.Members.Select(m => Firm(m) && Contradiction(reading, m) is { } why ? m with { Reason = m.Reason + $"; {why}: not carried alone (finding 106)" } : m).ToList() } : g).ToList();
        // outvoted rivals (the owner's policy, 2026-10-21, doc 10 section 7.6): for a place or a concept, a group two independent sources
        // carry beats rivals one source carries at the same score (TGN's Scottish Aberdeen with LoC's "Aberdeen (Scotland)" joined,
        // against four TGN namesakes no LoC heading reaches); never over one of the project's own aligned entities or another
        // two-source group, and never for people and bodies, where sameness of name is weak evidence and the desk decides
        var rivals = top is null ? [] : live.Skip(1).Where(g => g.Score >= _options.AcceptScore && !Lookalike(g)).ToList();
        // and for a body when the string's qualifier places a member of the winning group (TGN's National Maritime Museum in London,
        // with LoC's heading through it, against ULAN's three unplaced records): not a name-only tie (finding 60; the owner's
        // policy, 2026-10-22, ceiling 18)
        var placedWinner = reading.Qualifier is not null && top is not null && top.Members.Any(m => !m.Veto && !m.SetAside && m.QualifierAgrees == true);
        var outvoted = top is not null && second is not null && second.Score >= _options.AcceptScore && top.Sources.Count >= 2
            && ((top.Best.Candidate.Class ?? reading.Classes[0]) is EntityClass.Place or EntityClass.Type or EntityClass.Period || placedWinner)
            && rivals.All(g => g.Sources.Count <= 1 && !g.Members.Any(m => !m.Veto && !m.SetAside && m.Candidate.EntityId is not null && !m.Candidate.Provisional));
        if (outvoted)
            groups = groups.Select(g => rivals.Contains(g) ? g with { Members = g.Members.Select(m => m with { Reason = m.Reason + $"; outvoted by a group of {top!.Sources.Count} sources" }).ToList() } : g).ToList();
        // the project's own aligned entity breaks a tie among places (finding 35; the owner's policy, 2026-10-22, ceiling 26): "Cornwall"
        // ties between TGN's county with LoC's heading and the project's own entity, and Ontario's and Connecticut's Cornwalls each
        // with a LoC heading placed through; the earlier pipeline identified the name with the county in this project, and a bare
        // "Cornwall" here is that place. Only among two-source groups at acceptance score, only when one of them holds the entity
        static bool Firm(ScoredCandidate m) => !m.Veto && !m.SetAside && m.Candidate.EntityId is not null && !m.Candidate.Provisional;
        static bool Lookalike(CandidateGroup g) { var alive = g.Members.Where(m => !m.Veto && !m.SetAside).ToList(); return alive.Count > 0 && alive.All(m => m.Candidate.ByPossessive); }
        // a tie is among groups at the top score, not at any acceptance score: "Münster" (the German city, exact at 1.00 with LoC's heading)
        // is not broken towards the project's "Munster (Ireland)" at 0.97 through its folded umlaut (finding 86, 2026-10-24, run t629cj)
        bool AtTop(CandidateGroup g) => top is not null && g.Score >= top.Score - 0.001 && g.Score >= _options.AcceptScore && g.Sources.Count >= 2;
        if (top is not null && (top.Best.Candidate.Class ?? reading.Classes[0]) == EntityClass.Place)
        {
            var tied = live.Where(AtTop).ToList();
            var withEntity = tied.Where(g => g.Members.Any(Firm)).ToList();
            if (tied.Count >= 2 && withEntity.Count == 1 && !live.Any(g => g != withEntity[0] && g.Score >= _options.AcceptScore && g.Members.Any(Firm)))
            {
                var prior = withEntity[0];
                // prominence checks the project's entity before it breaks the tie (finding 89, 2026-10-24, run rkjzag): "Orkney" in keywords:sub
                // went to the project's "Orkney (Sask.)", a legacy alignment, over Scotland's Orkney; when another tied group's item is the
                // prominent one by the same margins prominence uses to decide, the string is the desk's, not the entity's
                if (_options.ProminenceMinSitelinks > 0 && reading.Qualifier is null)
                {
                    var (priorSitelinks, _) = await ProminenceAsync(prior.Uris, ct);
                    (CandidateGroup Group, int Sitelinks, string? Item)? rivalBest = null;
                    foreach (var g in tied.Where(g => g != prior))
                    {
                        var (n, item) = await ProminenceAsync(g.Uris, ct);
                        if (rivalBest is null || n > rivalBest.Value.Sitelinks) rivalBest = (g, n, item);
                    }
                    if (rivalBest is { } rival && rival.Sitelinks >= _options.ProminenceMinSitelinks && rival.Sitelinks >= _options.ProminenceRatio * Math.Max(priorSitelinks, 1))
                    {
                        groups = groups.Select(g => g == prior
                            ? g with { Members = g.Members.Select(m => m with { Reason = m.Reason + $"; the project's own entity is the less prominent: {priorSitelinks} sitelinks against {rival.Sitelinks} ({rival.Item}): the desk's" }).ToList() }
                            : g == rival.Group ? g with { Members = g.Members.Select(m => m with { Reason = m.Reason + $"; the prominent one: {rival.Sitelinks} sitelinks ({rival.Item}) against the project's entity's {priorSitelinks}" }).ToList() } : g).ToList();
                        return new Evaluation(Outcome.Queued, reading, groups, Truncated: truncated);
                    }
                }
                groups = groups.Select(g => g != prior && !g.Vetoed && g.Score >= _options.AcceptScore ? g with { Members = g.Members.Select(m => m with { Reason = m.Reason + "; the project's own aligned entity breaks the tie" }).ToList() } : g).ToList();
                if (includeStore && await HoldersAsync(dataset, prior.Uris, ct) > 1) return new Evaluation(Outcome.Queued, reading, groups, Truncated: truncated);
                return new Evaluation(Outcome.Accepted, reading, groups, Accepted: prior, AcceptedMethod: DecisionMethod.Vote);
            }
        }
        // the whole heading breaks a tie among qualified places (finding 91, 2026-10-24, run rkjzag): "Lincoln (England)" ties between TGN's
        // Lincoln with LoC's "Lincoln (England)" and TGN's Lincolnshire, exact through its variant "Lincoln", with LoC's "Lincolnshire
        // (England)"; the string is LoC's heading as written, and the one tied group that holds that heading, its qualifier agreeing, is
        // the place it names. Only among two-source groups at the top score, only when no live group holds a project entity (finding 35)
        if (top is not null && reading.Qualifier is not null && (top.Best.Candidate.Class ?? reading.Classes[0]) == EntityClass.Place)
        {
            var tied = live.Where(AtTop).ToList();
            bool Whole(ScoredCandidate m) => !m.Veto && !m.SetAside && m.Candidate.EntityId is null && m.QualifierAgrees != false
                && m.Candidate.Label is { } l && NameMatcher.Score(reading.String.Raw, [l]) >= 0.97;
            var holders = tied.Where(g => g.Members.Any(Whole)).ToList();
            if (tied.Count >= 2 && holders.Count == 1 && !live.Any(g => g.Score >= _options.AcceptScore && g.Members.Any(Firm)))
            {
                var holder = holders[0];
                var heading = holder.Members.First(Whole).Candidate.Label;
                groups = groups.Select(g => g == holder
                    ? g with { Members = g.Members.Select(m => m with { Reason = m.Reason + $"; holds the whole heading as written ({heading}): breaks the tie" }).ToList() }
                    : tied.Contains(g) ? g with { Members = g.Members.Select(m => m with { Reason = m.Reason + $"; the whole heading as written is {heading}, elsewhere" }).ToList() } : g).ToList();
                if (includeStore && await HoldersAsync(dataset, holder.Uris, ct) > 1) return new Evaluation(Outcome.Queued, reading, groups, Truncated: truncated);
                var annotated = groups.First(g => g.Uris.SequenceEqual(holder.Uris, StringComparer.Ordinal));
                return new Evaluation(Outcome.Accepted, reading, groups, Accepted: annotated, AcceptedMethod: DecisionMethod.Vote);
            }
        }
        // the string as written carries a tie (findings 108 and 109, 2026-11-06; the owner at "Mr Evans" in publisher: nine at 1.00 in id
        // order, the auction house sixth, bearing "Mr. Evans" as a Provenance Index lookup name; measured over the 2,423 tied queued strings
        // and forty read in evidence, doc 10 7.6). 108: a heading as written, qualified or dated, that one tied record of a heading source
        // (LoC, LCSH) bears whole is the catalogue's own cataloguing, and that record is the one it meant ("Mortimer, John (Bookseller)"
        // against ten John Mortimers, "Girtin, Thomas, 1775-1802" against ULAN's two; twenty of twenty right). 109: a name with an honorific
        // ("Mr Farebrother") that one tied record bears whole as a name is the Provenance Index's own reading of the sale catalogues,
        // carried when the record is a body or a person whose biography names a trade of the catalogue, the manifest's `trades`, the
        // project's knowledge and not the toolkit's; a painter bearing "Mr. Hone" from the sale of his collection is shown and left to
        // the desk, the question being a specialist's. Neither over a project entity
        // (finding 35), and never the natural-order form every ULAN person bears as a display name, which would choose between two men by
        // nothing ("Christopher Gibbs"). And never where the ladder would accept the string anyway: the rules were measured over queued
        // strings, and a string the acceptance line takes is in no tie the ladder knows (its other group at the top score is the placeholder
        // of a queued namesake, which `second` skips, or an outvoted rival); run a98vpa relabelled 77 of cpxv7k's votes single, 35 confirmed
        // on the same entity ("Blake, William, 1757-1827"), and the vote stands with its method
        var wouldAccept = top is not null && top.Score >= _options.AcceptScore && !truncated && carried is not null && (second is null || second.Score < _options.AcceptScore || outvoted);
        if (top is not null && !wouldAccept && (reading.Qualifier is not null || reading.HasLifespan || reading.Agent is { Honorifics.Count: > 0 }))
        {
            static string Written(string x) => StringKey.Bare(StringKey.Normalise(x)); // the index's bare form: "Mr. Evans" and "Mr Evans" are one
            var key = Written(reading.String.Raw);
            var heading = reading.Qualifier is not null || reading.HasLifespan;
            bool AtTopAny(CandidateGroup g) => g.Score >= top.Score - 0.001 && g.Score >= _options.AcceptScore;
            bool Bears(ScoredCandidate m) => !m.Veto && !m.SetAside && m.Candidate.EntityId is null && (!heading || m.Candidate.Source is "loc" or "lcsh")
                && (m.Candidate.Labels ?? (m.Candidate.Label is null ? [] : [m.Candidate.Label])).Any(l => Written(l) == key);
            var tied = live.Where(AtTopAny).ToList();
            var holders = tied.Where(g => g.Members.Any(Bears)).ToList();
            if (tied.Count >= 2 && holders.Count == 1 && !live.Any(g => g.Score >= _options.AcceptScore && g.Members.Any(Firm)))
            {
                var holder = holders[0];
                var bearer = holder.Members.First(Bears);
                var borne = (bearer.Candidate.Labels ?? [bearer.Candidate.Label ?? ""]).First(l => Written(l) == key);
                var finding = heading ? 108 : 109;
                // groups and members are matched by URI: the annotations above have rebuilt the group records since `live` was taken
                static string K(CandidateGroup g) => string.Join("|", g.Uris);
                var tiedKeys = tied.Select(K).ToHashSet(StringComparer.Ordinal);
                var holderKey = K(holder);
                if (heading || bearer.Candidate.Class == EntityClass.Group || await InTheTradeAsync(bearer.Candidate.Uri, ct))
                {
                    groups = groups.Select(g => K(g) == holderKey
                        ? g with { Members = g.Members.Select(m => m.Candidate.Uri == bearer.Candidate.Uri ? m with { Reason = m.Reason + $"; bears the string as written ({borne}): carries the tie (finding {finding})" } : m).ToList() }
                        : tiedKeys.Contains(K(g)) ? g with { Members = g.Members.Select(m => m with { Reason = m.Reason + $"; the string as written is borne elsewhere ({borne}; finding {finding})" }).ToList() } : g).ToList();
                    if (includeStore && await HoldersAsync(dataset, holder.Uris, ct) > 1) return new Evaluation(Outcome.Queued, reading, groups, Truncated: truncated);
                    var annotated = groups.First(g => K(g) == holderKey);
                    return new Evaluation(Outcome.Accepted, reading, groups, Accepted: annotated, AcceptedMethod: DecisionMethod.Single);
                }
                groups = groups.Select(g => K(g) == holderKey ? g with { Members = g.Members.Select(m => m.Candidate.Uri == bearer.Candidate.Uri ? m with { Reason = m.Reason + $"; bears the string as a name ({borne}): a Provenance Index name of a person outside the trade, for the desk (finding 109)" } : m).ToList() } : g).ToList();
            }
        }
        // prominence breaks the famous-name tie among places (finding 85, 2026-10-24; doc 11 section 8.11): "Sheffield" in keywords:sub ties
        // between TGN's English city with LoC's heading and Alabama's, Ohio's and Massachusetts' Sheffields each with a LoC heading placed
        // through, and nothing on an unqualified string separates them; Wikidata's items, reached through the candidates' URIs in their
        // sameAs links, say which the world writes about: 122 sitelinks against 45. Only among two-source groups at acceptance score,
        // only when none holds a project entity (finding 35 has that), only when the best is clear of the next by the ratio; "Murray"
        // (45, 44, 39) is declined and stays the desk's
        var stoodAside = false;
        if (top is not null && reading.Qualifier is null && _options.ProminenceMinSitelinks > 0 && (top.Best.Candidate.Class ?? reading.Classes[0]) == EntityClass.Place)
        {
            var tied = live.Where(AtTop).ToList();
            // a project entity in a live group outside the tie (two legacy entities of the name, or one in a group only one source carries)
            // leaves the string to the desk, and says so (finding 92, 2026-10-24, run rkjzag: "Sheffield" was queued with no word of why)
            var standing = live.FirstOrDefault(g => g.Score >= _options.AcceptScore && g.Members.Any(Firm));
            // when every tied group holds a project entity, the entities cancel as evidence and prominence decides as it does when none
            // holds one (finding 116, 2026-11-08: "Boston" and "Birmingham" bare, each between two legacy entities placed by the pass, 41
            // such strings; a project entity outside the tie, or a tied group without one, still leaves the string to the desk)
            var everyTiedHolds = tied.Count >= 2 && tied.All(g => g.Members.Any(Firm)) && live.Where(g => g.Score >= _options.AcceptScore && g.Members.Any(Firm)).All(tied.Contains);
            if (tied.Count >= 2 && standing is not null && !everyTiedHolds) stoodAside = true;
            if (stoodAside)
                groups = groups.Select(g => tied.Contains(g) ? g with { Members = g.Members.Select(m => m with { Reason = m.Reason + $"; prominence stands aside: the project's own entity {standing!.Members.First(Firm).Candidate.Label} is among the live groups, the desk's" }).ToList() } : g).ToList();
            else if (tied.Count >= 2)
            {
                var ranked = new List<(CandidateGroup Group, int Sitelinks, string? Item)>();
                foreach (var g in tied) { var (n, item) = await ProminenceAsync(g.Uris, ct); ranked.Add((g, n, item)); }
                ranked = ranked.OrderByDescending(x => x.Sitelinks).ToList();
                var (best, next) = (ranked[0], ranked[1]);
                if (best.Sitelinks >= _options.ProminenceMinSitelinks && best.Sitelinks >= _options.ProminenceRatio * Math.Max(next.Sitelinks, 1))
                {
                    groups = groups.Select(g => g == best.Group
                        ? g with { Members = g.Members.Select(m => m with { Reason = m.Reason + $"; the prominent one: {best.Sitelinks} sitelinks ({best.Item}) against {next.Sitelinks}" }).ToList() }
                        : tied.Contains(g) ? g with { Members = g.Members.Select(m => m with { Reason = m.Reason + $"; less prominent: {ranked.First(x => x.Group == g).Sitelinks} sitelinks against {best.Sitelinks}" }).ToList() } : g).ToList();
                    if (includeStore && await HoldersAsync(dataset, best.Group.Uris, ct) > 1) return new Evaluation(Outcome.Queued, reading, groups, Truncated: truncated);
                    var annotated = groups.First(g => g.Uris.SequenceEqual(best.Group.Uris, StringComparer.Ordinal));
                    if (everyTiedHolds) annotated = annotated with { Members = annotated.Members.Select(m => m with { Reason = m.Reason + "; every tied group holds a project entity, so the entities cancel and prominence decides (finding 116)" }).ToList() };
                    return new Evaluation(Outcome.Accepted, reading, groups, Accepted: annotated, AcceptedMethod: DecisionMethod.Vote);
                }
                // prominence not separating them, the project's home place does when exactly one of the tied groups is there and none
                // abroad is far the more written about (finding 123, the owner's desk, 2026-11-14, at "Reading": eight Readings level at
                // 1.00, Kansas first, the place of publication of three books from a town in Berkshire). The home place (finding 71) had
                // only ever resolved a qualifier. The count, run vd2cg3: 29 queued strings with one tied group at home, most of them a
                // British library's places (Andover, Carlisle, Glasgow, Hastings, Manchester, Winchester, Woodstock), and "Washington",
                // which would have gone to Tyne and Wear: so the guard, no group abroad with more than HomeGuard times the home group's
                // sitelinks (one and a half: "Reading" 63 against 91 passes, "Hamilton" in Lanarkshire 46 against Ontario's 95 does not). Outside a field of places (a subject heading: "Charles" is not Charles in Devon) the home group must also be
                // prominent in its own right
                if (_options.HomePlace is { } homePlace && Qualified.Tokens(homePlace) is { Count: > 0 } homeWords)
                {
                    bool AtHome(CandidateGroup g) => g.Members.Any(m => !m.Veto && m.Candidate.Placement is { } chain && chain.EndsWith("World", StringComparison.Ordinal) && Qualified.Contains(chain, homeWords));
                    var atHome = ranked.Where(x => AtHome(x.Group)).ToList();
                    // the first run of the rule (e2xm63) took "Warwick" to Warwickshire, the county that lists the name as a variant and
                    // the only tied group at home, and "Yarmouth" to the Isle of Wight's while Great Yarmouth stood in a live group below
                    // the tie: so the home group must bear the name as its heading, and no other live group may be at home
                    var bears = atHome.Count == 1 && atHome[0].Group.Members.Any(m => !m.Veto && !m.SetAside && m.Candidate.NameScore >= 0.97 && !m.Candidate.ByVariant);
                    var alone = !live.Any(g => !tied.Contains(g) && g.Score >= _options.AcceptScore && AtHome(g));
                    if (atHome.Count == 1 && bears && alone)
                    {
                        var home = atHome[0];
                        var abroad = ranked.Where(x => x.Group != home.Group).Max(x => x.Sitelinks);
                        var placeField = reading.Classes[0] == EntityClass.Place;
                        if (abroad <= HomeGuard * Math.Max(home.Sitelinks, 1) && (placeField || home.Sitelinks >= _options.ProminenceMinSitelinks))
                        {
                            groups = groups.Select(g => g == home.Group
                                ? g with { Members = g.Members.Select(m => m with { Reason = m.Reason + $"; the one at home ({homePlace}) among {tied.Count} level namesakes: {home.Sitelinks} sitelinks, the most abroad {abroad} (finding 123)" }).ToList() }
                                : tied.Contains(g) ? g with { Members = g.Members.Select(m => m with { Reason = m.Reason + $"; a namesake abroad, level with the one at home ({homePlace}), which is presumed (finding 123)" }).ToList() } : g).ToList();
                            if (includeStore && await HoldersAsync(dataset, home.Group.Uris, ct) > 1) return new Evaluation(Outcome.Queued, reading, groups, Truncated: truncated);
                            var presumed = groups.First(g => g.Uris.SequenceEqual(home.Group.Uris, StringComparer.Ordinal));
                            return new Evaluation(Outcome.Accepted, reading, groups, Accepted: presumed, AcceptedMethod: DecisionMethod.Vote);
                        }
                    }
                }
                // prominence that does not decide still orders: the tied groups stand most written-about first, the one at home ahead of
                // its equals, so that the twelve a card keeps are the likeliest twelve (the owner's desk, 2026-11-15, at "Plymouth": twenty-two
                // Plymouths level at 1.00, Montserrat first, and the city in Devon, the most prominent of them at 109 sitelinks, beyond the
                // card's cut and nowhere to be seen)
                var homeWordsForOrder = _options.HomePlace is { } hp ? Qualified.Tokens(hp) : [];
                bool Home(CandidateGroup g) => homeWordsForOrder.Count > 0 && g.Members.Any(m => !m.Veto && m.Candidate.Placement is { } chain && chain.EndsWith("World", StringComparison.Ordinal) && Qualified.Contains(chain, homeWordsForOrder));
                var inOrder = HomeWithinTheCut(ranked.Select(x => (x.Group, x.Sitelinks, Home(x.Group))).ToList());
                groups = inOrder.Concat(groups.Where(g => !tied.Contains(g))).ToList();
                groups = groups.Select(g => tied.Contains(g) ? g with { Members = g.Members.Select(m => m with { Reason = m.Reason + $"; prominence does not separate them ({string.Join(", ", ranked.Select(x => x.Sitelinks))} sitelinks; this one {ranked.First(x => x.Group == g).Sitelinks})" }).ToList() } : g).ToList();
            }
        }
        // every group level with the first stands most written-about first, the one at home ahead of its equals, when prominence stood
        // aside or there are more of them than a card keeps: the ordering of 2026-11-15 reached only the tie of two-source groups that
        // prominence had ranked, so "Cambridge" (the owner's desk, the same day: 525 records, 276 of them Cambridge University Press)
        // showed Illinois, Iowa, Kansas, Kentucky, Maine, Maryland, Minnesota and Nebraska in the index's order, and TGN's Cambridge in
        // Cambridgeshire, a group of one source because the project's own entity holds LoC's heading, was among 36 not shown. Order
        // only: nothing is decided by it
        if (groups.Count > 1 && reading.Qualifier is null && _options.ProminenceMinSitelinks > 0 && (groups[0].Best.Candidate.Class ?? reading.Classes[0]) == EntityClass.Place)
        {
            var level = groups.Where(g => !g.Vetoed && g.Score >= groups[0].Score - 0.001).ToList();
            if (level.Count >= 2 && (stoodAside || level.Count > 12))
            {
                var homeWords = _options.HomePlace is { } hp ? Qualified.Tokens(hp) : [];
                bool Home(CandidateGroup g) => homeWords.Count > 0 && g.Members.Any(m => !m.Veto && m.Candidate.Placement is { } chain && chain.EndsWith("World", StringComparison.Ordinal) && Qualified.Contains(chain, homeWords));
                var counted = new List<(CandidateGroup Group, int Sitelinks)>();
                foreach (var g in level) counted.Add((g, (await ProminenceAsync(g.Uris, ct)).Sitelinks));
                var sitelinksOf = counted.ToDictionary(x => x.Group, x => x.Sitelinks);
                var ordered = HomeWithinTheCut(counted.Select(x => (x.Group, x.Sitelinks, Home(x.Group))).ToList()).Select(g => (Group: g, Sitelinks: sitelinksOf[g]))
                    .Select(x => x.Group.Members.Any(m => m.Reason.Contains("sitelinks", StringComparison.Ordinal)) || x.Sitelinks == 0 ? x.Group
                        : x.Group with { Members = x.Group.Members.Select(m => m with { Reason = m.Reason + $"; {x.Sitelinks} sitelinks" }).ToList() }).ToList();
                groups = ordered.Concat(groups.Where(g => !level.Contains(g))).ToList();
            }
        }
        if (top is not null && wouldAccept)
        {
            // the group's ids already on two different entities of ours means the store disagrees with itself: review, not a vote onto the first
            if (includeStore && await HoldersAsync(dataset, top.Uris, ct) > 1) return new Evaluation(Outcome.Queued, reading, groups, Truncated: truncated);
            return new Evaluation(Outcome.Accepted, reading, groups, Accepted: top, AcceptedMethod: carried);
        }
        // policy: one source's exact match, the only candidate there is (vetoed or not), authority records only, and
        // nothing on the string to check it against (an undated string); see ReconcilerOptions.AcceptUniqueExactSingleSource
        // a name of one word ("Mr Farebrother" read as "Farebrother") is not exact enough to carry this alone: a person decides
        // a group of records set aside by preference (another vocabulary's two exact terms, a record outside the wanted collections) is not a namesake
        // a dated string whose only candidate is a source's one exact record of the name, undated, is that record all the same: the
        // source knows one of the name and dates none other (finding 24; the owner's policy, 2026-10-21, ceiling 45 strings, the dated
        // name headings of the keywords field); a second record of the name anywhere, dated or not, is a second group and the desk's
        // the exact-single rule reads the best group that is not the project's own provisional placeholder (finding 68, 2026-10-22: the
        // placeholder minted for "E & H Lumley" stood above LoC's "E. & H. Lumley (Firm)" and took the rule's eye); and a record dated only
        // by a window of possibility that holds the string's dates is undated for finding 24 (finding 65: ULAN's "MacDonald, Biddy",
        // 1855~-~1968, for "MacDonald, Biddy, 1871-1952")
        var exactTop = live.FirstOrDefault(g => g.Members.Any(m => !m.SetAside && !(m.Candidate.Provisional && m.Candidate.EntityId is not null))) ?? top;
        // a string with working dates ("Dodd, Phyllis, op 1959") against a source's one record of the name whose lifespan does not conflict
        // (LoC's "Dodd, Phyllis, 1899-1995") is that record for the same reason: the source knows one, and nothing contradicts (finding 75,
        // 2026-10-23); a record exact only through a variant is not the source's record of the name (finding 74)
        var loneUndated = reading.Lifespan is not null && exactTop is { Members.Count: 1 } && !exactTop.Best.Veto && !exactTop.Best.Candidate.ByVariant
            && (exactTop.Best.Candidate.Lifespan is null or { IsDated: false } || reading.Lifespan.IsWorking);
        // a provisional entity of the project's own (a placeholder minted for the name, awaiting review) is a lookalike, not a second
        // group: ULAN's one "England & Co." is an exact-single beside the project's queued "England & Co" (finding 38, 2026-10-22)
        // a group below the review score is noise, not a rival (ULAN's two "Williams, Peter" at 0.40 beside LoC's exact dated heading); a
        // vetoed group still counts, as the policy says (finding 44, 2026-10-22)
        // and for a concept or a place, a rival below acceptance score is a lookalike too: AAT's "Decorated Style" beside LCSH's
        // "Architecture, Gothic--Decorated style" at 0.85 (finding 48; the owner's policy, 2026-10-22, ceiling 180; not for people and
        // bodies, where "Smith, John" beside "Smith, John Raphael" is the namesake risk)
        var rivalFloor = exactTop is not null && (exactTop.Best.Candidate.Class ?? reading.Classes[0]) is EntityClass.Type or EntityClass.Place or EntityClass.Period ? _options.AcceptScore : _options.ReviewScore;
        // a name of one word is not exact enough for a person or a body ("Mr Farebrother" read as "Farebrother"), unless the record is
        // plainly a firm by its own label ("Remondini (Firm)", "Macmillan, Inc."): a one-word firm name is a firm's name (finding 42,
        // 2026-10-22)
        // and a name whose given part is a rank and nothing else ("Yarmouth, Earl of", a courtesy title several men have borne) is a title, not a
        // personal name, and no more exact than one word: ULAN's Marquess of Hertford, bearing it as a variant, was an exact-single (finding 99,
        // 2026-10-26, run k22erz); the parser marks such a name (ParsedAgent.TitleOnly)
        var titleOnly = reading.Agent?.TitleOnly == true;
        var wordsEnough = reading.Classes[0] is not (EntityClass.Person or EntityClass.Group) || (!titleOnly && StringKey.Normalise(reading.Text).Split(' ', StringSplitOptions.RemoveEmptyEntries).Length >= 2)
            || (exactTop is not null && exactTop.Best.Candidate.Class == EntityClass.Group && NameMatcher.PlainlyABody(exactTop.Best.Candidate.Label));
        if (_options.AcceptUniqueExactSingleSource && exactTop is not null && !truncated && groups.Count(g => (g.Vetoed || g.Score >= rivalFloor) && !Lookalike(g) && g.Members.Any(m => !m.SetAside && !(m.Candidate.Provisional && m.Candidate.EntityId is not null))) == 1 && (reading.Lifespan is null || loneUndated)
            && wordsEnough
            && exactTop.Score >= _options.AcceptScore && exactTop.Best.Candidate.NameScore >= 0.97
            && exactTop.Members.All(m => !m.Veto && !m.SomeRecordsOnly && !m.Candidate.Provisional && m.Candidate.EntityId is null)
            // a heading that carries dates was disambiguated from namesakes by its cataloguer: an undated string cannot claim it alone
            // unless the string is that dated heading, dates and all ("Williams, Peter, 1914-1995" whole in the keywords field; finding 45)
            // (and a string with working dates that the heading's lifespan holds is not an undated string: finding 75)
            // (nor is an undated name in a field that names who made the item, when the heading's life holds every record's date: the
            // records are the check. 2026-11-27; the desk run of 2026-11-25 sampled thirty such personal authors, the two wrong ones a
            // heading dead before the book and one 122 years old at it, and both fail this)
            && !exactTop.Members.Any(m => m.Candidate.Disambiguated && NameMatcher.Score(reading.String.Raw, [m.Candidate.Label ?? ""]) < 0.97
                && !(reading.Lifespan is { IsWorking: true } && m.Candidate.Lifespan is { IsEmpty: false }) && !m.AliveAtRecords)
            // a qualifier that the record does not bear out ("Princeton, N.J." against a Princeton elsewhere) is for the desk
            && exactTop.Best.QualifierAgrees != false)
        {
            if (includeStore && await HoldersAsync(dataset, exactTop.Uris, ct) > 1) return new Evaluation(Outcome.Queued, reading, groups, Truncated: truncated);
            return new Evaluation(Outcome.Accepted, reading, groups, Accepted: exactTop, AcceptedMethod: DecisionMethod.ExactSingle);
        }
        // nothing holds a compound heading whole: its parts decide it
        if (reading.Parts is not null) return new Evaluation(Outcome.Decomposed, reading, groups, Truncated: truncated);
        if (top is not null && top.Score >= _options.ReviewScore)
            return new Evaluation(Outcome.Queued, reading, groups, Truncated: truncated);
        // a namesake vetoed on a dates conflict is the desk's, not a mint, when it is the project's own entity of the name (a second entity
        // for Zaha Hadid over the catalogue's "1950-2006" against the 1950-2016 of LoC's record, dated by finding 88, is the worst outcome)
        // or its source's one exact record of the name (one date wrong on either side, or a wrong link: "Broderick, Laurence, 1953-" against
        // LoC's one Laurence Broderick, born 1935); several exact records of a source all conflicting are other people and the string mints
        // as before, and so do working dates against a lifespan, the project's own entity included ("Dodd, Phyllis, fl. 2001-2005" after the
        // death of the one Phyllis Dodd is another person: finding 75's policy) (finding 93, 2026-10-24, run bp8unt: seventeen accepted
        // strings minted on the conflicts finding 88 brought to light)
        if (reading.Lifespan is { IsEmpty: false } lifespan)
        {
            var all = groups.SelectMany(g => g.Members).ToList();
            bool Exact(ScoredCandidate m) => m.Candidate.NameScore >= 0.97 && (m.Candidate.Class is not { } cls || reading.Classes.Contains(cls));
            // (a record's working dates against the string's life are the desk's too, now that they are read from descriptions, which
            // are rough: ULAN's "active 1870-1904" for "Vernon, Emile, 1872-1919", minted by run asnfwv, 2026-11-27)
            var conflicting = all.Where(m => m.DatesConflict && !m.SetAside && Exact(m) && !lifespan.IsWorking
                && (m.Candidate.EntityId is not null || all.Count(x => Exact(x) && x.Candidate.EntityId is null && x.Candidate.Source == m.Candidate.Source) == 1)).ToList();
            if (conflicting.Count > 0)
            {
                groups = groups.Select(g => g with { Members = g.Members.Select(m => conflicting.Contains(m) ? m with { Reason = m.Reason + (m.Candidate.EntityId is not null
                    ? "; the project's own entity of the name, its dates conflicting: the desk's, not a second entity"
                    : $"; {m.Candidate.Source}'s one record of the name, its dates conflicting: the desk's, not a mint") + (m.BorrowedDatesAtOdds ? BorrowedNote(m) : "") } : m).ToList() }).ToList();
                return new Evaluation(Outcome.Queued, reading, groups, Truncated: truncated);
            }
        }
        // a record of the name ruled out by a date that is NOT ITS OWN is a person's to say, not a mint: half of the Library of
        // Congress's personal headings carry no dates and are given those of the one Wikidata item that names them, and that item may
        // be wrong, or another person's (the owner, 2026-12-04, at a library's publications built without sight of their identifiers:
        // "Holmes, Mary Tavener" minted beside the undated heading her own cataloguer named, on a birth of 1985 borrowed for a heading
        // made from a book of 1986; "Hauser, Walter" of a record of 1932 beside a heading whose borrowed 1961 was right, and which a
        // person turns away in a moment). Only here, where nothing else has decided the string: a string accepted on another record
        // of the name leaves this one ruled out as before (counted on the first library's build: 120 such accepted strings stand,
        // 13 minted ones come to the desk)
        {
            bool Exact(ScoredCandidate m) => m.Candidate.NameScore >= 0.97 && (m.Candidate.Class is not { } cls || reading.Classes.Contains(cls));
            if (groups.SelectMany(g => g.Members).Any(m => m.BorrowedDatesAtOdds && !m.SetAside && Exact(m)))
            {
                groups = groups.Select(g => g with { Members = g.Members.Select(m => m.BorrowedDatesAtOdds && !m.SetAside && Exact(m)
                    ? m with { Reason = m.Reason + BorrowedNote(m) + ": a person's to say, not a mint" } : m).ToList() }).ToList();
                return new Evaluation(Outcome.Queued, reading, groups, Truncated: truncated);
            }
        }
        return new Evaluation(_options.MintWhenNothingFound ? Outcome.Minted : Outcome.Deferred, reading, groups, Truncated: truncated);
    }

    /// <summary>What is said beside a candidate ruled out by a date that is not its own (<see cref="Candidate.DatesFrom"/>).</summary>
    private static string BorrowedNote(ScoredCandidate m) => $"; the date is not the heading's own but borrowed through a link ({m.Candidate.DatesFrom}), which may be wrong or another person's";

    /// <summary>The group's prominence: the most sitelinks any Wikidata item linking one of its URIs has, with that item's URI; zero when none links it.</summary>
    private async Task<(int Sitelinks, string? Item)> ProminenceAsync(IReadOnlyList<string> uris, CancellationToken ct)
    {
        var best = (Sitelinks: 0, Item: (string?)null);
        foreach (var uri in uris.Where(u => !scheme.Owns(u)))
            foreach (var r in await store.FindAuthoritiesBySameAsAsync(uri, ct))
            {
                if (r.Source != "wikidata" || r.DataJson is null) continue;
                try
                {
                    using var doc = JsonDocument.Parse(r.DataJson);
                    if (doc.RootElement.TryGetProperty("sitelinks", out var v) && v.TryGetInt32(out var n) && n > best.Sitelinks) best = (n, r.Uri);
                }
                catch (JsonException) { }
            }
        return best;
    }

    /// <summary>How many distinct live entities of the dataset hold any of the URIs as an equivalent.</summary>
    private async Task<int> HoldersAsync(string dataset, IReadOnlyList<string> uris, CancellationToken ct)
    {
        var holders = new HashSet<string>(StringComparer.Ordinal);
        foreach (var uri in uris.Where(u => !scheme.Owns(u)))
            foreach (var e in await store.FindEntitiesByEquivalentAsync(uri, ct))
                if (e.Dataset == dataset && e.MergedInto is null) holders.Add(e.Id);
        return holders.Count;
    }

    /// <summary>
    /// A store entity as a candidate: its lifespan from itself or, when it has none (an imported entity, say), from the authority records
    /// behind its equivalents; and whether it is a lookalike awaiting review. An entity dated through its records agrees with the string
    /// when any of its dated records does (finding 111, 2026-11-07, run d6h8va: the legacy "James Gillray", given LoC's 1756 and ULAN's 1757
    /// by the pass through Wikidata, borrowed the first and conflicted with the string's 1757, and its veto spread through the group it
    /// holds ULAN's record in, which agreed: minted, with the right record and the right entity in hand; the authorities' year of
    /// disagreement is tolerated in the index stage already). So the record that agrees is the one the entity is dated by; when none
    /// agrees the first dated record stands, and the conflict is real (the legacy "George Sheffield" whose item named the painter of
    /// 1839-1892 against a string of 1800-1852).
    /// </summary>
    private async Task<Candidate> StoreCandidateAsync(Entity e, StringReading reading, CancellationToken ct)
    {
        var labels = e.Label is null ? e.Labels : e.Labels.Prepend(e.Label);
        var lifespan = e.Lifespan is { IsEmpty: false } ? e.Lifespan : null;
        if (lifespan is null)
            foreach (var q in e.Equivalents.Where(q => q.Source is "ulan" or "loc"))
                if (await store.GetAuthorityAsync(q.Uri, ct) is { Lifespan: { IsEmpty: false } } record)
                {
                    lifespan ??= record.Lifespan;
                    if (!reading.HasLifespan || record.Lifespan.Compare(reading.Lifespan!, _options.MaxPersonLifetimeYears) == DateAgreement.Agree) { lifespan = record.Lifespan; break; }
                }
        var provisional = e.Status == EntityStatus.Provisional;
        var queued = provisional && await store.HasValidDecisionAsync(e.Id, DecisionMethod.Queued, ct);
        // an entity's own placement is the qualifier its label carries ("Heaton, Bradford"), kept there by EntityForGroupAsync and MintAsync
        // an entity's own placement is the qualifier its label carries ("Heaton, Bradford", "Hampton Court (Richmond upon Thames, London,
        // England)"), whenever the string has a qualifier to check it against (finding 70, 2026-10-22)
        var placement = e.Label is null ? null
            : reading.IsQualified ? Qualified.Split(e.Label).Qualifier
            : reading.Qualifier is not null ? Qualified.PlacementOf(null, labels, placesOnly: true) : null;
        string? placementAncestors = null;
        int? level = null;
        if (reading.Qualifier is not null)
        {
            // an entity's label may say nothing TGN-shaped about where it is ("Lincoln, Neb"): its TGN equivalent does; and a label's county
            // ("Boughton House (Northamptonshire)") is widened to the county's ancestors so that the string's "(England)" places it, as
            // the ancestors walk does for the string's own qualifier (finding 84, 2026-10-24)
            if (placement is null)
                foreach (var q in e.Equivalents.Where(q => q.Source == "tgn").Take(2))
                    if (await store.GetAuthorityAsync(q.Uri, ct) is { } tgn && ParentAndType(tgn) is { Parent: { } parent } parentAndType)
                    {
                        placement = parent;
                        // the record's own level, for a qualifier that is a level word (finding 106)
                        if (parentAndType.PlaceType is { } typeUri) level = Qualified.LevelOf((await store.GetAuthorityAsync(typeUri, ct))?.Label);
                        break;
                    }
            // and, with no TGN record, the LoC heading's parenthetical ("St. Ives (Cornwall, England)"): the legacy entities of a place
            // hold LoC and not TGN, and read as unplaced they were carried into one group by an LCSH park and vetoed together
            // (finding 113, 2026-11-08: "St Ives (Cornwall)" queued, "St. Ives (Cornwall, England)" minted, both at 1.00 in the indexes)
            if (placement is null)
                foreach (var q in e.Equivalents.Where(q => q.Source == "loc").Take(3))
                    if (await store.GetAuthorityAsync(q.Uri, ct) is { Label: { } locLabel } && Qualified.Split(locLabel).Qualifier is { } locQualifier)
                    { placement = locQualifier; break; }
            // the label's own qualifier, or the placement read from it, with the chain above its first segment that TGN knows as a county
            // or above, kept apart from the placement itself: the comparison reads the placement as written first and the chain only when
            // that fails, so that "(Copenhagen, Denmark)" still places the project's "(Denmark)" (a TGN parent string, ending in "World",
            // needs no chain)
            var own = placement ?? (e.Label is null ? null : Qualified.Split(e.Label).Qualifier);
            if (own is not null && !own.EndsWith("World", StringComparison.Ordinal))
                foreach (var segment in Segments(own))
                    if (await AncestorsOfAsync(segment, ct) is { } ancestors)
                    {
                        // a label's own qualifier that is a nation ("National Maritime Museum (Great Britain)") is a national body's qualifier,
                        // not a placement, as PlacementOf leaves it; a county or a country within one ("(Northamptonshire)", "(England)") is a
                        // placement with its chain
                        if (placement is null && ancestors.Level >= 5) break;
                        placement = own; placementAncestors = ancestors.Chain; break;
                    }
        }
        // what the entity's Wikidata items give for the same thing, in the candidate sources' terms: an entity aligned to the Madison
        // of New Jersey is not the project's one Madison for a string placed in Wisconsin (finding 119)
        var gives = new List<string>();
        foreach (var q in e.Equivalents.Where(q => q.Source == "wikidata").Take(3))
            if (await store.GetAuthorityAsync(q.Uri, ct) is { } item) gives.AddRange(item.SameAs);
        var nameScore = NameMatcher.Score(reading.Text, labels);
        // the project's own firm named for the man ("Dowell's Ltd" for "Mr Dowell"), as for a record (finding 105, 2026-10-26)
        var byPossessive = nameScore < 0.90 && e.Class == EntityClass.Group && reading.Classes.Contains(EntityClass.Group) && NameMatcher.PossessiveOf(reading.Text, labels);
        if (byPossessive) nameScore = 0.90;
        return new Candidate(e.Id, "store", e.Label, e.Class, lifespan ?? e.Lifespan, e.Equivalents.Select(q => q.Uri).ToArray(), "store", nameScore, e.Id, e.Nationalities, provisional, queued, Placement: placement,
            PlacementAncestors: placementAncestors, PlaceType: e.Class == EntityClass.Place ? Qualified.TypeOf(labels) : null, ByPossessive: byPossessive, Level: level, Labels: labels.ToList(), Gives: gives.Count == 0 ? null : gives);
    }

    /// <summary>Writes an evaluation: the decision with its evidence and, where needed, the entity.</summary>
    public async Task CommitAsync(string dataset, SourceString s, Evaluation e, string? runId = null, CancellationToken ct = default)
    {
        var reading = e.Reading;
        object? extra = null;
        if (e.Truncated) extra = new { truncated = true };
        else if (e.Note is not null) extra = new { note = e.Note };
        switch (e.Outcome)
        {
            case Outcome.Overridden:
            {
                var entity = await EntityForTargetAsync(dataset, e.Override!.Target, reading, runId, ct);
                await store.DecideAsync(s.Id, entity.Id, DecisionMethod.Override, Evidence("override", reading, [], new { e.Override.Target, e.Override.Source, e.Override.Note }), runId: runId, ct: ct);
                break;
            }
            case Outcome.MatchedStore:
                await store.DecideAsync(s.Id, e.StoreMatch!.Id, DecisionMethod.ExactName, Evidence("store", reading, e.Groups, null), runId: runId, ct: ct);
                break;
            case Outcome.Accepted:
            {
                var method = e.AcceptedMethod ?? DecisionMethod.Vote;
                var entity = await EntityForGroupAsync(dataset, reading, e.Accepted!, runId, ct, method);
                await store.DecideAsync(s.Id, entity.Id, method, Evidence(method, reading, e.Groups, null), runId: runId, ct: ct);
                break;
            }
            case Outcome.Queued:
            {
                var provisional = await MintAsync(dataset, reading, runId, ct);
                await store.DecideAsync(s.Id, provisional.Id, DecisionMethod.Queued, Evidence("queued", reading, e.Groups, extra), runId: runId, ct: ct);
                break;
            }
            case Outcome.Minted:
            {
                var fresh = await MintAsync(dataset, reading, runId, ct);
                await store.DecideAsync(s.Id, fresh.Id, DecisionMethod.Minted, Evidence("minted", reading, e.Groups, extra), runId: runId, ct: ct);
                break;
            }
        }
    }

    // ---- scoring and grouping ----------------------------------------------------------------------------------

    private static bool IsAat(string uri) => uri.StartsWith("http://vocab.getty.edu/aat/", StringComparison.Ordinal);

    /// <summary>Name score, then dates (agreement lifts, conflict vetoes, dates that cannot be compared change nothing), type (a mismatch vetoes), nationality (agreement lifts).</summary>
    public IReadOnlyList<ScoredCandidate> Score(StringReading reading, IEnumerable<Candidate> candidates) => Score(reading, candidates, _options.MaxPersonLifetimeYears, null, _options.HomePlace);

    /// <summary>How much more written about a namesake abroad may be before the home place's presumption gives way (finding 123): Washington, D.C. against Washington in Tyne and Wear, Hamilton in Ontario against Hamilton in Lanarkshire.</summary>
    public const double HomeGuard = 1.5;

    /// <summary>
    /// The order of the groups level with the first, for the card that will keep twelve of them (the owner, 2026-11-23, after "Chatham":
    /// eleven American Chathams on the card and its map, and Chatham in Kent, the gazetteer's record with no sitelinks counted, on
    /// neither; counted 2026-11-24, some 25 queued cards with a record at home cut, "Cambridge", "Windsor", "Preston"). Most
    /// written-about first; the ones in the project's home place lead only when none abroad outweighs them by prominence's own guard
    /// (<see cref="HomeGuard"/>), and whatever the order, those at home are among the first <paramref name="keep"/>: as many as there
    /// is room for, and half the places when there are more of each than fit. The first build put home first always, and the first
    /// reconcile with it showed why not: "New York", in 1,194 records, led by New York in Lincolnshire. Order only: nothing is decided
    /// by it.
    /// </summary>
    public static List<T> HomeWithinTheCut<T>(IReadOnlyList<(T Item, int Sitelinks, bool Home)> counted, int keep = 12)
    {
        var homes = counted.Where(x => x.Home).ToList();
        var abroad = counted.Where(x => !x.Home).ToList();
        var homeLeads = homes.Count > 0 && (abroad.Count == 0 || abroad.Max(x => x.Sitelinks) <= HomeGuard * Math.Max(homes.Max(x => x.Sitelinks), 1));
        var ordered = counted.OrderByDescending(x => homeLeads && x.Home ? 1 : 0).ThenByDescending(x => x.Sitelinks).ToList();
        if (ordered.Count <= keep || homes.Count == 0 || ordered.Take(keep).Count(x => x.Home) == homes.Count) return ordered.Select(x => x.Item).ToList();
        // the cut would lose some at home: they are given room, the most written-about of each kind kept
        var room = Math.Min(homes.Count, Math.Max(keep / 2, keep - abroad.Count));
        var kept = ordered.Where(x => x.Home).Take(room).Concat(ordered.Where(x => !x.Home).Take(keep - room)).ToHashSet();
        return ordered.Where(kept.Contains).Concat(ordered.Where(x => !kept.Contains(x))).Select(x => x.Item).ToList();
    }

    /// <summary>How near a candidate must lie to the town a qualifier names for the qualifier to place it (finding 120): "Chillingham, Alnwick" is 18 km, "Tisbury, Salisbury" 21.</summary>
    public const double NearKilometres = 20;

    /// <summary>
    /// Scores the candidates, and when the string's qualifier places none of them as a region would, reads it once more as a nearby town
    /// (finding 120, the owner's desk, 2026-11-14, at "Bottrop, Essen"): the English postal habit of a village and its post town ("Firle,
    /// Lewes", "Chatsworth, Bakewell", "Dedham, Colchester"). When the qualifier is the name of a TGN place and exactly one TGN candidate
    /// of the string's name lies within <see cref="NearKilometres"/> of it, the qualifier places that candidate. The count first, run
    /// rhf5rg: 25 of the 186 queued place strings, all rightly.
    /// </summary>
    private async Task<IReadOnlyList<ScoredCandidate>> ScoreWithNearbyAsync(StringReading reading, IReadOnlyList<Candidate> candidates, CancellationToken ct) =>
        await CitingAsync(reading, await NotYetBornAsync(reading, await ScoreNearbyAsync(reading, candidates, ct), ct), ct);

    /// <summary>The most records of a string whose titles are looked for in a candidate's citations.</summary>
    public const int CitedTitles = 40;

    /// <summary>
    /// In a field that names who made the item, marks each candidate whose own source cites a record the string stands in
    /// (<see cref="TitleCitation.Cites"/>): see <see cref="DecisionMethod.Cited"/>. The titles are read only where a candidate has
    /// citations at all.
    /// </summary>
    private async Task<IReadOnlyList<ScoredCandidate>> CitingAsync(StringReading reading, IReadOnlyList<ScoredCandidate> scored, CancellationToken ct)
    {
        if (reading.String.Id <= 0 || !(_options.Contexts.TryGetValue(reading.String.Context, out var rule) && rule.NamesMakers)) return scored;
        if (!scored.Any(m => !m.Veto && m.Candidate.Citations is { Count: > 0 })) return scored;
        var titles = (await store.ExamplesForAsync(reading.String.Id, CitedTitles + 1, ct)).Where(x => x.StringId == reading.String.Id).Select(x => x.Title).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (titles.Count == 0) return scored;
        return scored.Select(m =>
        {
            if (m.Veto || m.Candidate.Citations is not { Count: > 0 } citations) return m;
            var title = titles.FirstOrDefault(t => citations.Any(c => TitleCitation.Cites(c, t, reading.String.Raw)));
            return title is null ? m : m with { CitesRecord = title, Reason = m.Reason + $"; its own source cites a record of this string (\"{title.Split(" / ")[0].Trim()}\")" };
        }).ToList();
    }

    /// <summary>The year a candidate's source states it was born: both edges given and a year or so apart, not the window an active date is widened to, and not a "twentieth century" read as the year 2000.</summary>
    public static int? StatedBirthYear(Lifespan? life) =>
        life is { BeginEarliest: { } from, BeginLatest: { } to } && (to - from).TotalDays <= 800 && !(from.Year == 2000 && (life.Text ?? "").Trim().TrimEnd('-') == "2000") ? from.Year : null;

    /// <summary>
    /// A person born after the string's first record, or fewer than <see cref="NamesakePerson.YearsBefore"/> years before it, is a
    /// namesake and is ruled out (2026-11-27; the desk run of 2026-11-25 sampled thirty strings with one clear Library of Congress
    /// candidate: two were wrong, a W. N. Smith born in 1868 for a catalogue of 1990 and others born after the book, and the fifth
    /// check found the import had aligned some eighty so). The record's year is asked for only where a candidate states a birth.
    /// </summary>
    private async Task<IReadOnlyList<ScoredCandidate>> NotYetBornAsync(StringReading reading, IReadOnlyList<ScoredCandidate> scored, CancellationToken ct)
    {
        int? Year(ScoredCandidate m) => NamesakePerson.BirthInHeading(m.Candidate.Label) ?? StatedBirthYear(m.Candidate.Lifespan);
        var makers = _options.Contexts.TryGetValue(reading.String.Context, out var rule) && rule.NamesMakers;
        var actors = makers || (rule?.NamesAgents ?? false);
        static int? Died(Lifespan? life) => life is { EndEarliest: { } from, EndLatest: { } to } && (to - from).TotalDays <= 800 ? to.Year : null;
        bool Person(ScoredCandidate m) => !m.Veto && (m.Candidate.Class ?? reading.Classes[0]) == EntityClass.Person;
        // the birth is not the heading's own but one borrowed through a link (see the mint's last check)
        static bool Borrowed(ScoredCandidate m) => m.Candidate.DatesFrom is not null && NamesakePerson.BirthInHeading(m.Candidate.Label) is null;
        // the project's own entities are read as the sources' records are, in a field that names who made or issued the record: an
        // undated author met an entity of the name made earlier in the same run from a dated heading, and was taken onto it by the
        // name alone (the first build of a project with no import, 2026-11-29: "Wright, Edward [Esq.] (author)" of a book of 1730 onto
        // the project's "Wright, Edward, 1912-1988"; sixteen such among 4,400 authors matched by name, and in the working project the
        // import's entities had hidden it). In other fields an entity is not tested: its dates may be a record's of something else
        // one who owned or gave the item need not have been born when it was made: "Sargent, John Singer [1856-1925] (former owner)" of a
        // book of 1648 is the painter (the dry run of this change, 2026-11-29, which would have turned him and five others away)
        var keeper = KeeperRole.IsMatch(reading.String.Raw);
        bool Born(ScoredCandidate m) => !keeper && Person(m) && (actors || m.Candidate.Source != "store") && Year(m) is not null;
        // a part that only the living play ("introduction by", "foreword by", "curator"), in a record made long after a person died
        var living = makers ? LivingRole().Match(reading.String.Raw) is { Success: true } part ? part.Groups[1].Value.ToLowerInvariant() : null : null;
        bool LongDead(ScoredCandidate m) => living is not null && Person(m) && Died(m.Candidate.Lifespan) is not null;
        if (reading.String.Id <= 0 || !scored.Any(m => Born(m) || LongDead(m)) || await store.RecordYearsAsync(reading.String.Id, ct) is not { } years) return scored;
        var (first, last, latest) = years;
        // and in a field that names who made the item, a life that holds every record's date is what an undated name has to check a dated
        // heading by: "Fenwick, K. M." on a catalogue of 1960 is LoC's one "Fenwick, Kathleen M., 1901-1973" (see the exact-single rule).
        // The last year a life holds is the death its source states, or ninety-five years from the birth where it states none
        // a field that does not name makers names what the record is ABOUT (a subject heading, a name an archive file relates to):
        // its person need only have been born by the latest year the records' dates reach, with no years of growing up to allow, and a
        // file dated "1920-1990" is about a sculptor born in 1914 (the archive's first preview, 2026-11-28: "Chadwick; Lynn Russell
        // (1914-2003)" ruled out as born too late for a record "of 1920")
        // a publisher or a corporate author acted at the record's date and was of an age to, as a maker was: only the fields that
        // are neither are about a thing (2026-11-29: the first form of this took every field but the makers', and "Burt Franklin",
        // "William Helburn" and "Armanni, Mario (publisher)" came back to the desk beside persons born after their books)
        if (!actors)
            return scored.Select(m => Born(m) && Year(m) is { } born && born > latest
                ? m with { Veto = true, BorrowedDatesAtOdds = Borrowed(m), Reason = m.Reason + $"; born {born}, after every record this string is in (the latest of {latest})" } : m).ToList();
        return scored.Select(m =>
        {
            // an author long dead is the author of a reprint; the writer of its introduction is not (the same build: "Wood,
            // Christopher (curator)" of 1989 and "(introduction by)" of 1984 onto the painter who died in 1930, "Martin, John (preface
            // by)" of 2002 onto the painter of 1789-1854; of 77 such strings with a role other than the author's, the ones read wrong
            // were all of these parts). Shown, and the desk's: a namesake is likelier, and a reissued preface is possible
            if (LongDead(m) && Died(m.Candidate.Lifespan) is { } dead && first - dead > LongDeadYears)
                return m with { SomeRecordsOnly = true, Reason = m.Reason + $"; died {dead}, {first - dead} years before the first record this string is in, which names its \"{living}\": a namesake, perhaps" };
            if (!Born(m) || Year(m) is not { } b) return m;
            // too late for every record: a namesake. Too late for the earlier ones and of age for the later: the string may name two
            // people, as "Adam, Robert (author)" does, the architect of 1728-1792 on books of 1931 and 1975 and the architect born in
            // 1948 on one of 1990 (the owner's desk, 2026-11-27: the first form of the rule ruled the living man out on the first
            // record alone, and he fell off the card). Shown, not ruled out, and the string is the desk's, to decide by record
            if (b > last - NamesakePerson.YearsBefore) return m with { Veto = true, BorrowedDatesAtOdds = Borrowed(m), Reason = m.Reason + (first == last ? $"; born {b}, too late for the record this string is in, of {first}" : $"; born {b}, too late for every record this string is in ({first} to {last})") };
            if (b > first - NamesakePerson.YearsBefore) return m with { SomeRecordsOnly = true, Reason = m.Reason + $"; born {b}: too late for this string's earlier records (from {first}), of age for its later ones (to {last}); two people of the name, perhaps, to decide by record" };
            // the heading itself must be the name: a record that bears it only as a variant (a nickname, an earlier surname) is not its
            // source's record of the name (finding 74), and the one doubtful row in sixty read was such ("Hardie, William" on "Hardie, Bill")
            // a life that ended long before the first record is SAID, and nothing more: an author long dead is the author of a
            // reprint, so it is no veto, but a card that showed "Bellamy, Martin, 1700?-1728" level at 1.00 for a book of 2022 with
            // no word about dates left the reader to work it out (the second usability run, 2026-12-13; also ULAN's "born 1639"
            // for two books of 2019). The reason's words only: no score, order or decision reads them
            var ended = Died(m.Candidate.Lifespan) ?? b + MakerLifeYears;
            if (first - ended > LongDeadYears)
                return m with { Reason = m.Reason + (Died(m.Candidate.Lifespan) is { } gone ? $"; died {gone}, {first - gone} years before" : $"; born {b}, {first - b} years before")
                    + (first == last ? $" the record this string is in ({first})" : $" the first record this string is in ({first})") + (makers ? ": the author of a reprint, or a namesake" : ": a namesake, likely") };
            if (!makers || m.Candidate.ByVariant || last > (Died(m.Candidate.Lifespan) ?? b + MakerLifeYears)) return m;
            return m with { AliveAtRecords = true, Reason = m.Reason + (first == last ? $"; alive at its record's date ({first})" : $"; alive at its records' dates ({first} to {last})") };
        }).ToList();
    }

    /// <summary>The years after a death beyond which the writer of a record's introduction, foreword or the like is not taken to be that person by a rule: the assistant's figure.</summary>
    public const int LongDeadYears = 25;

    private static readonly System.Text.RegularExpressions.Regex KeeperRole = new(@"\((?:former owner|owner|donor|collector)\)\s*$", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Compiled);
    private static System.Text.RegularExpressions.Regex LivingRole() => LivingRoleBoth;
    private static readonly System.Text.RegularExpressions.Regex LivingRoleBoth = new(@"\(((?:introduction|foreword|preface|afterword|essays?|commentary|interview)(?: by)?|curator|interviewer)\)\s*$", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>How long after a stated birth a person with no stated death is taken to have been alive to write or edit: the assistant's figure, not a sourced one.</summary>
    public const int MakerLifeYears = 95;

    private readonly Dictionary<string, string?> _townChains = new(StringComparer.Ordinal);

    /// <summary>
    /// A heading placed by its town ("Arundel Castle (Arundel, England)") against a string placed by its county ("Arundel Castle (Sussex)"):
    /// the two agree when TGN has a place of the town's name inside the county, and inside whatever else the heading says ("England").
    /// The candidate is given that place's chain as the chain above its placement, which the scoring already reads (finding 84). The
    /// desk run of 2026-11-25 decided some twenty-five country houses by hand for want of this, each waiting at 0.85 with "qualifier
    /// not placed"; a historic county the gazetteer's chains do not name ("Middlesex", "Lancashire" for Salford) is not reached.
    /// </summary>
    private async Task<IReadOnlyList<Candidate>> PlacedByTownAsync(StringReading reading, IReadOnlyList<Candidate> candidates, CancellationToken ct)
    {
        if (reading.Qualifier is null || reading.QualifierAncestors is null) return candidates;
        var county = Qualified.Tokens(reading.Qualifier);
        if (county.Count == 0) return candidates;
        // only where the qualifier as written places nothing: a gazetteer record it places already decides, and a heading placed beside
        // it by its town stood as a rival of the same house (run asnfwv, 2026-11-27: "Shibden Hall (Yorkshire)", "Wakehurst Place
        // (Sussex)" and "Castle Ashby (Northamptonshire)" went from decided to the queue)
        if (candidates.Any(c => c.Placement is not null && (Qualified.Agrees(reading.Qualifier, c.Placement) == true || Qualified.Agrees(reading.QualifierForPlacement, c.Placement) == true))) return candidates;
        var list = candidates.ToList();
        for (var i = 0; i < list.Count; i++)
        {
            var c = list[i];
            if (c.Placement is null || c.PlacementAncestors is not null || c.EntityId is not null || c.Placement.EndsWith("World", StringComparison.Ordinal)) continue;
            if (Qualified.Agrees(reading.Qualifier, c.Placement) == true || Qualified.Agrees(reading.QualifierForPlacement, c.Placement) == true) continue;
            // a concept's brackets that name no place the gazetteer has say what kind of thing it is: LCSH's "White ladies (Plants)", a
            // variant of Snowdrops, the only candidate offered for the priory "White Ladies (Shropshire)" (the desk run of 2026-11-25)
            if (c.Class == EntityClass.Type && c.Source != "aat" && !c.Placement.Contains(',') && !c.Placement.Contains(';'))
            {
                var kindKey = "kind|" + c.Placement;
                if (!_townChains.TryGetValue(kindKey, out var isPlace))
                {
                    isPlace = (await store.FindAuthoritiesByLabelsAsync(NameMatcher.Keys(c.Placement), "tgn", nameof(EntityClass.Place), 1, ct)).Count > 0 ? "place" : null;
                    _townChains[kindKey] = isPlace;
                }
                if (isPlace is null) list[i] = c with { Kind = c.Placement };
                continue;
            }
            foreach (var part in c.Placement.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var segments = part.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (segments.Length < 2 || segments[0].Length < 3) continue; // a town and where it is; "England" alone names no town
                var rest = string.Join(", ", segments.Skip(1));
                var key = $"{segments[0]}|{reading.Qualifier}|{rest}";
                if (!_townChains.TryGetValue(key, out var chain))
                {
                    var within = Qualified.Tokens(rest);
                    chain = (await store.FindAuthoritiesByLabelsAsync(NameMatcher.Keys(segments[0]), "tgn", nameof(EntityClass.Place), 50, ct))
                        .Select(Authorities.Coordinates.Parents).FirstOrDefault(parents => parents is not null && Qualified.Contains(parents, county) && (within.Count == 0 || Qualified.Contains(parents, within)));
                    _townChains[key] = chain;
                }
                if (chain is null) continue;
                list[i] = c with { PlacementAncestors = chain };
                break;
            }
        }
        return list;
    }

    private async Task<IReadOnlyList<ScoredCandidate>> ScoreNearbyAsync(StringReading reading, IReadOnlyList<Candidate> candidates, CancellationToken ct)
    {
        candidates = await PlacedByTownAsync(reading, candidates, ct);
        var known = await KnownPlacesAsync(reading, candidates, ct);
        var scored = Score(reading, candidates, _options.MaxPersonLifetimeYears, known, _options.HomePlace);
        if (reading.Qualifier is null || scored.Any(m => m.QualifierAgrees == true) || !scored.Any(m => m.QualifierAgrees == false)) return scored;
        return await NearbyAsync(reading, candidates, ct) is { } near ? Score(reading, candidates, _options.MaxPersonLifetimeYears, known, _options.HomePlace, near) : scored;
    }

    private static readonly System.Text.RegularExpressions.Regex NearWord = new(@"^\s*(nr\.?|near)\s+", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>The towns in the home country when there are any, else all of them (finding 120).</summary>
    public static List<(AuthorityRecord Record, (double Lat, double Long)? At)> AtHome(List<(AuthorityRecord Record, (double Lat, double Long)? At)> towns, string? homePlace)
    {
        if (homePlace is null || Qualified.Tokens(homePlace) is not { Count: > 0 } home) return towns;
        var atHome = towns.Where(t => Qualified.Contains(Authorities.Coordinates.Parents(t.Record), home)).ToList();
        return atHome.Count > 0 ? atHome : towns;
    }

    private async Task<(string Uri, string Says)?> NearbyAsync(StringReading reading, IReadOnlyList<Candidate> candidates, CancellationToken ct)
    {
        if (reading.Qualifier is null || !reading.Classes.Contains(EntityClass.Place)) return null;
        var town = NearWord.Replace(reading.Qualifier, "").Trim();
        var named = candidates.Where(c => c.Source == "tgn" && c.Class == EntityClass.Place && c.NameScore >= 0.97).Take(25).ToList();
        if (town.Length == 0 || named.Count == 0) return null;
        var towns = (await store.FindAuthoritiesByLabelsAsync(NameMatcher.Keys(town), "tgn", nameof(EntityClass.Place), 50, ct))
            .Select(r => (Record: r, At: Authorities.Coordinates.Of(r))).Where(x => x.At is not null).ToList();
        if (towns.Count == 0) return null;
        // a town of the name at home is the one meant (the home place's presumption, finding 71): the first run of the rule, j6ya7k,
        // placed 44 strings, 41 rightly, and three onto American namesakes, "New Haven, London" on a New Haven in Ohio beside a London
        // there, "Red House (Yorkshire)" in Virginia, "Fairfield (Somerset)" in Indiana. When TGN has the qualifier's name in the home
        // country, only those are measured against
        towns = AtHome(towns, _options.HomePlace);
        var near = new List<(string Uri, double Km, string? Town)>();
        foreach (var c in named)
        {
            if (Authorities.Coordinates.Of(await store.GetAuthorityAsync(c.Uri, ct)) is not { } at) continue;
            var closest = towns.Where(t => t.Record.Uri != c.Uri).Select(t => (Km: Authorities.Coordinates.Kilometres(at, t.At!.Value), t.Record.Label)).OrderBy(x => x.Km).FirstOrDefault();
            if (closest != default && closest.Km <= NearKilometres) near.Add((c.Uri, closest.Km, closest.Label));
        }
        return near.Count == 1 ? (near[0].Uri, $"near {town}: {near[0].Km:0.#} km from TGN's {near[0].Town}") : null;
    }

    /// <summary>
    /// The segments of the candidates' placements, outside the string's own qualifier chain, that TGN knows as a county or above: the places
    /// that make a candidate's placement "elsewhere" for finding 66's veto (finding 90, 2026-10-24). Kildare against "Newbridge (Dublin)" is
    /// one; Arundel against "Arundel Castle (Sussex)" is a town and is not. Only computed when the string's qualifier resolved, since the veto
    /// needs that too; the lookups are the cached ancestors walk.
    /// </summary>
    private async Task<IReadOnlySet<string>?> KnownPlacesAsync(StringReading reading, IEnumerable<Candidate> candidates, CancellationToken ct)
    {
        if (reading.QualifierAncestors is null) return null;
        var chain = Qualified.Tokens(reading.QualifierForPlacement);
        var known = new HashSet<string>(StringComparer.Ordinal);
        foreach (var c in candidates)
        {
            if (c.Placement is null || c.Placement.EndsWith("World", StringComparison.Ordinal)) continue;
            // a placement that agrees with the qualifier, by any of Score's three readings, can never be vetoed, and Elsewhere reads only
            // the candidate's own segments: its segments need no walk (2026-10-24 evening; the first run with finding 90 was walking every
            // placed heading's county and town, most of them agreeing, and the owner saw the run slow)
            if (Qualified.Agrees(reading.Qualifier, c.Placement) == true || Qualified.Agrees(reading.QualifierForPlacement, c.Placement) == true
                || (c.PlacementAncestors is not null && Qualified.Agrees(reading.QualifierForPlacement ?? reading.Qualifier, $"{c.Placement}, {c.PlacementAncestors}") == true)) continue;
            foreach (var segment in Segments(c.Placement))
            {
                if (known.Contains(segment) || Qualified.Tokens(segment).All(t => chain.Contains(t))) continue;
                if (await AncestorsOfAsync(segment, ct) is not null) known.Add(segment);
            }
        }
        return known;
    }

    /// <summary>
    /// Whether a candidate's placement, which does not agree with the string's resolved qualifier, is elsewhere: a TGN parent string (a whole
    /// chain, ending in "World") that disagrees is; a heading's parenthetical is only when one of its segments outside the qualifier's chain
    /// is a known place (Kildare, Nebraska), not when the foreign segment is a town the walk does not know (Arundel, in Sussex after all).
    /// Without the known places (callers that score without the store) every disagreement is elsewhere, as before finding 90.
    /// </summary>
    private static bool Elsewhere(string placement, StringReading reading, IReadOnlySet<string>? knownPlaces)
    {
        if (knownPlaces is null || placement.EndsWith("World", StringComparison.Ordinal)) return true;
        var chain = Qualified.Tokens(reading.QualifierForPlacement);
        return Segments(placement).Any(segment => knownPlaces.Contains(segment) && !Qualified.Tokens(segment).All(t => chain.Contains(t)));
    }

    /// <param name="homePlace">The project's home place (the manifest's), for finding 98: a qualifier the home place resolved names a place at home, and a whole chain agreeing on its word outside the home country is a namesake abroad. Null when the project has none; then nothing is vetoed on that ground.</param>
    public static IReadOnlyList<ScoredCandidate> Score(StringReading reading, IEnumerable<Candidate> candidates, int maxPersonLifetimeYears, IReadOnlySet<string>? knownPlaces = null, string? homePlace = null, (string Uri, string Says)? near = null)
    {
        var list = new List<ScoredCandidate>();
        // the chain of the candidate a nearby town places, for the records of the same place it carries with it (finding 120)
        // (its first segment, the county or district: a heading that says only "England" is not placed by it; run b4qbn6 read LCSH's
        // "Saint Ives (England : Park)" as placed beside St Ives near Huntingdon, a heading in Dorset followed it, and the string was
        // minted. A heading may carry several placements, "Cambridgeshire, England; Cambridgeshire; Huntingdonshire", and one is enough)
        var nearChain = near is { } placedNear ? candidates.FirstOrDefault(x => x.Uri == placedNear.Uri)?.Placement : null;
        var nearCounty = nearChain is null ? [] : Qualified.Tokens(nearChain.Split(',')[0]);
        foreach (var candidate in candidates)
        {
            var c = candidate;
            var notes = new List<string>();
            // a heading split by its parenthetical (finding 13) still names the record whose label is the whole heading: LCSH's
            // "Grand tours (Education)" is exact for the string "Grand tours (Education)", not an 0.85 lookalike of "Grand tours"
            // (doc 10 section 7.6 finding 19)
            // and so where the name parser split it and kept no whole label: "Maclaurin Art Gallery (Ayr, Scotland)" in a field of
            // bodies is LoC's heading letter for letter (2026-11-30: 56 corporate authors so, each the only candidate on its card at 0.85)
            if ((reading.LabelOverride ?? (reading.String.Raw.Trim() is var written && written != reading.Text ? written : null)) is { } whole && c.NameScore < 0.97 && c.Label is not null && NameMatcher.Score(whole, [c.Label]) >= 0.97)
            { c = c with { NameScore = 1.0 }; notes.Add("the whole heading"); }
            var score = c.NameScore;
            var reasons = new List<string> { $"name {c.NameScore:0.00}" };
            reasons.AddRange(notes);
            var veto = false;
            var datesAgree = false;
            var datesConflict = false;
            var datesNear = false;
            if (c.Class is { } cls && !reading.Classes.Contains(cls)) { veto = true; reasons.Add($"type {cls} not allowed here"); }
            // the subject headings' "Lee family" is a heading for a SURNAME and its spellings (Lea, Leigh), under which anything
            // about any family of the name is filed: it is not one family. A family named as an owner, a maker or any agent is
            // not it (the owner, 2026-12-04, at an auction library's owners: "Lea Family" on "Lee family", "Hardinge Family" on
            // "Harding family", 35 of 132 owners matched). Where the field's own vocabulary is the subject headings it stands.
            if (c.Source == "lcsh" && c.Class == EntityClass.Group && reading.Home != "lcsh" && c.Label is { } familyHeading && familyHeading.EndsWith(" family", StringComparison.OrdinalIgnoreCase))
            { veto = true; reasons.Add("a heading for a surname and its spellings, not one family"); }
            if (c.ProvisionalQueued) reasons.Add("a placeholder awaiting review: carries nothing"); // finding 95: never a ground, see CarriedBy
            if (c.ByPossessive) reasons.Add("a firm named for the man: the possessive of the string's name, for the desk"); // finding 105
            // a heading that carries a lifespan names a person or a body: TGN's Gilbert Rivers are not "Gilbert, 1943-" (finding 31, 2026-10-22)
            else if (reading.HasLifespan && c.Class == EntityClass.Place) { veto = true; reasons.Add("a dated heading names a person or body, not a place"); }
            if (reading.Lifespan is { IsEmpty: false } rl && c.Lifespan is { IsEmpty: false } cl)
            {
                var person = (c.Class ?? reading.Classes[0]) == EntityClass.Person;
                switch (rl.Compare(cl, person ? maxPersonLifetimeYears : null))
                {
                    case DateAgreement.Agree: score = Math.Min(1, score + 0.05); datesAgree = true; reasons.Add("dates agree"); break;
                    // a year or two out on one side with the other the same year is the catalogue's wobble, not another person: no veto,
                    // no lift (finding 115, 2026-11-08: "Hall, Harry, 1815-1882" and the painter of 1813-1882, 65 such strings in the queue)
                    case DateAgreement.Conflict when rl.NearMiss(cl): datesAgree = true; datesNear = true; reasons.Add($"dates near ({rl.Text} vs {cl.Text}): a year or two out on one side, the other the same"); break;
                    case DateAgreement.Conflict: veto = true; datesConflict = true; reasons.Add($"dates conflict ({rl.Text} vs {cl.Text})"); break;
                    // working dates that begin before the candidate was twelve are another person's: "Browne, Joseph, op 1765-1783" is
                    // not LoC's Joseph Browne of 1758-1835. Counted 2026-12-14 (the owner's word after it): of 250 live candidates
                    // with a string's working dates against a birth year, 26 were under twelve when the work began, 14 of them
                    // decided by the rules; the six read wrong all had a heading's year. NOT where the work begins in the very
                    // year of the "birth": that is a list of artists recording the working years as a life ("Bridges, John, op
                    // 1818-1854" and ULAN's "1818-1854"), and the four such read were the same person
                    case DateAgreement.Incomparable when person && WorkBeforeTwelve(rl, cl) is { } young:
                        veto = true; datesConflict = true; reasons.Add($"dates conflict ({rl.Text} vs {cl.Text}): {young}"); break;
                    default: reasons.Add($"dates not comparable ({rl.Text} vs {cl.Text})"); break;
                }
            }
            // a heading the profile read as a person with a lifespan names a person: ULAN's firm "Thomas, Thomas" is not "Thomas, Thomas,
            // 1817-1888" unless its own dates agree (finding 64, 2026-10-22; finding 31 did the same for places)
            if (!veto && reading.HasLifespan && reading.Classes[0] == EntityClass.Person && c.Class == EntityClass.Group && !datesAgree) { veto = true; reasons.Add("a dated personal heading names a person, not a body"); }
            if (reading.Nationalities.Count > 0 && c.Nationalities is { Count: > 0 } cn && cn.Intersect(reading.Nationalities, StringComparer.Ordinal).Any())
            { score = Math.Min(1, score + 0.03); reasons.Add("nationality agrees"); }
            // the qualifier as written first; its TGN ancestors (finding 56) only to widen agreement, never to narrow it: "Raglan Castle
            // (Wales)" against LCSH's "(Raglan, Wales)" agrees on "Wales" alone, ancestors or no (2026-10-22)
            var qualifierAgrees = Qualified.Agrees(reading.Qualifier, c.Placement);
            if (qualifierAgrees == false && reading.QualifierAncestors is not null && Qualified.Agrees(reading.QualifierForPlacement, c.Placement) == true) qualifierAgrees = true;
            // and the chain above the candidate's own placement, the same way ("Boughton House (Northamptonshire)" for "(England)"; finding 84)
            if (qualifierAgrees == false && c.PlacementAncestors is not null && Qualified.Agrees(reading.QualifierForPlacement ?? reading.Qualifier, $"{c.Placement}, {c.PlacementAncestors}") == true) qualifierAgrees = true;
            // a qualifier the home place resolved (finding 71) names a place at home, and a record whose whole chain holds the qualifier's word
            // outside the home country is a namesake abroad: TGN's Marble Hill in Middlesex County, Massachusetts, agreed with "(Middlesex)"
            // on the word alone, and the house in Twickenham was placed there (finding 98, 2026-10-26, run k22erz). Only a whole chain (TGN's
            // parent string, ending in "World") says enough to be read so; a heading's parenthetical "(Middlesex)" agrees as before. The
            // first form of the rule read any resolution as naming the place and vetoed a chain without the resolved ancestors' words, and
            // took some forty right places with the one wrong one (run u4ykeu, the same day): a resolution among namesakes by level ("Georgia"
            // the nation before the American state, and Decatur is in the state), or the one record's spelling (TGN's chains spell places
            // as TGN prefers; a historic county is not the council area in a modern chain), is a guess, good enough to widen agreement
            // (finding 56), not to veto a chain that agrees as written. The home place's choice is a presumption about the project, and
            // the home country is spelt one way in TGN's chains, so the veto reads only that
            // the qualifier read as a nearby town places the one candidate that lies beside it (finding 120)
            var nearby = near is { } beside && beside.Uri == c.Uri && qualifierAgrees != true && !veto;
            if (nearby) qualifierAgrees = true;
            // and a record whose own placement lies in that candidate's chain is the same place said by another source: LoC's and the
            // project's "Donington (Lincolnshire, England)" beside TGN's Donington near Spalding. Without this the qualifier, a known
            // place that the heading does not name, ruled them out as elsewhere and the run minted a second Donington (the owner's desk,
            // 2026-11-14, run kg6v85: four such duplicates, Donington, Osterley Park, Paxton House, Stratfield Saye)
            var withNearby = !nearby && nearCounty.Count > 0 && qualifierAgrees == false && !veto && c.Placement is not null
                && c.Placement.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Any(part => Qualified.Contains(part, nearCounty));
            if (withNearby) qualifierAgrees = true;
            if (!nearby && !withNearby && qualifierAgrees == true && reading.QualifierAncestors is { } resolved && !veto && homePlace is { } home && c.Placement is { } chain
                && chain.EndsWith("World", StringComparison.Ordinal) && Qualified.Tokens(home) is { Count: > 0 } homeWords
                && Qualified.Contains(resolved, homeWords) && !Qualified.Contains(chain, homeWords))
            { qualifierAgrees = false; veto = true; reasons.Add($"the qualifier names a place at home ({resolved}) and this {reading.Qualifier} is a namesake abroad"); }
            // a qualifier TGN knows as a county or above ("Herefordshire") names a real place, and a record placed elsewhere is not the
            // string's whether or not any record is placed: "Hampton Court (Herefordshire)" is neither the Jamaican nor the Richmond
            // one, and is minted (finding 66, 2026-10-22)
            if (qualifierAgrees == false && reading.QualifierAncestors is not null && !veto && c.Placement is not null && Elsewhere(c.Placement, reading, knownPlaces)) { veto = true; reasons.Add("the qualifier names a known place and this is elsewhere"); }
            // and a string placed in a known place ("Newcastle (Bridgend, Wales)") is a place, a building or a body there, not a person:
            // LoC's "Captain Newcastle, approximately 1701-1756" through its variant is not it (finding 69, 2026-10-22)
            if (reading.QualifierAncestors is not null && c.Class == EntityClass.Person && !veto) { veto = true; reasons.Add("a string placed in a known place is not a person"); }
            // nor an idea: AAT is a thesaurus of concepts and holds no places, so its "Hallstatt (Bronze Age culture or period)" is not
            // "Hallstatt (Austria)", and neither is the project's concept aligned to it (finding 103, 2026-10-26, run u4ykeu: the second pass
            // matched the placed string to the period in the store, silently, once another string had put the project's concept on it). A
            // project concept with nothing behind it (a keywords placeholder of class Type) may still be the thing named
            if (reading.QualifierAncestors is not null && c.Class == EntityClass.Type && !veto && (c.Source == "aat" || c.SameAs.Any(IsAat)))
            { veto = true; reasons.Add("a string placed in a known place is not an idea"); }
            // nor a concept whose own label says in brackets what kind of thing it is: "White Ladies (Shropshire)", the priory, was offered
            // only Snowdrops, through LCSH's variant "White ladies (Plants)" (the desk run of 2026-11-25)
            if (reading.QualifierAncestors is not null && c.Kind is { } kind && !veto) { veto = true; reasons.Add($"the string is placed ({reading.Qualifier}) and this is a kind of thing ({kind})"); }
            switch (qualifierAgrees)
            {
                case true:
                    score = Math.Min(1, score + 0.05); reasons.Add(nearby ? $"qualifier places it ({near!.Value.Says})" : withNearby ? $"qualifier places it ({c.Placement}, where the record {near!.Value.Says} is)" : $"qualifier places it ({c.Placement})");
                    // a qualified heading the string's qualifier places is exact on its name: "Carlton House (London, England)" for
                    // "Carlton House (London)" is the name exact and the parenthetical read as the placement, which the single-source
                    // rule may carry, not an 0.85 lookalike (finding 20)
                    if (c.NameScore < 0.97 && c.Label is not null && Qualified.SplitParenthetical(c.Label) is var (bare, inParentheses) && inParentheses is not null && NameMatcher.Score(reading.Text, [bare]) >= 0.97)
                    { c = c with { NameScore = 0.97 }; score = 1.0; reasons.Add("the name exact once its parenthetical is read as the placement"); }
                    break;
                case false: reasons.Add($"qualifier not placed ({reading.Qualifier} vs {c.Placement})"); break;
            }
            list.Add(new ScoredCandidate(c, Math.Round(score, 3), veto, string.Join("; ", reasons), datesAgree, qualifierAgrees, DatesConflict: datesConflict, DatesNear: datesNear,
                BorrowedDatesAtOdds: datesConflict && c.DatesFrom is not null));
        }
        // a record whose whole chain is broader than the qualifier (TGN's Madison River, "United States, North and Central America,
        // World", for "Madison, Wisconsin") agrees with it only because its every word is among the qualifier's ancestors: it is somewhere
        // in the country, not known to be in the state. When another candidate's chain names the qualifier itself, that one is placed
        // and the broader one is not (finding 124, the owner's desk, 2026-11-15: the city and the river level at 1.00, the string queued).
        // Alone, the broader record stands as before: TGN puts Swindon straight under England, and "Swindon, Wilts" has no other.
        // The one that names the qualifier is a whole chain too, like set against like: a heading's parenthetical is not one, and
        // LoC's "Glasgow (Scotland)", placed "Scotland; Strathclyde", is the same city as TGN's Glasgow under "Scotland, United
        // Kingdom", whose chain has no Strathclyde in it to name (the rule's first run, x9ptwy: "Glasgow (Strathclyde)" lost its
        // TGN record to its own LoC heading and fell from a vote to the queue, and two more Glasgow strings moved after it)
        if (reading.Qualifier is not null)
        {
            var named = Qualified.Tokens((reading.QualifierForPlacement ?? reading.Qualifier).Split(',')[0]);
            bool Precise(ScoredCandidate m) => m.Candidate.Placement is { } chain && chain.EndsWith("World", StringComparison.Ordinal) && Qualified.Contains(chain, named);
            if (named.Count > 0 && list.Any(m => !m.Veto && m.QualifierAgrees == true && Precise(m)))
                for (var i = 0; i < list.Count; i++)
                {
                    var m = list[i];
                    if (m.Veto || m.QualifierAgrees != true || m.Candidate.Placement is not { } chain || !chain.EndsWith("World", StringComparison.Ordinal) || Precise(m)) continue;
                    if (near is { } placedByTown && (placedByTown.Uri == m.Candidate.Uri || m.Reason.Contains("where the record near ", StringComparison.Ordinal))) continue;
                    list[i] = m with { QualifierAgrees = false, Reason = m.Reason + $"; its chain is broader than the qualifier and does not name {reading.Qualifier}, and another candidate is placed in it" };
                }
        }
        // a linked cluster that disagrees with itself about the dates stands when one of its records agrees with the string's dates (the
        // whole heading as written agrees by its own): LoC's "Agar, Eileen, 1899-1991" is the string verbatim and ULAN's linked record says 1904-1991; ULAN's
        // "Kelly, Felix" agrees with "Kelly, Felix, 1917-1994" and LoC's linked record carries finding 88's bare 1916. The link is the
        // authorities' own claim that these are one person, and the conflict is their disagreement among themselves, so the conflicting
        // record is set aside (not live, and not poisoning the group as a vetoed linked member does) and the agreeing record carries the
        // string; a record vetoed for its class as well stays vetoed, and an undated linked record vouches for nothing (finding 44's
        // undated LoC record still goes down with ULAN's conflicting one) (finding 96; the owner's policy, 2026-10-24 night, run wy2aqs:
        // about ninety of finding 93's strings were queued this way)
        if (reading.HasLifespan)
        {
            bool Linked(ScoredCandidate a, ScoredCandidate b) => a.Candidate.SameAs.Contains(b.Candidate.Uri, StringComparer.Ordinal) || b.Candidate.SameAs.Contains(a.Candidate.Uri, StringComparer.Ordinal);
            bool Vouches(ScoredCandidate m) => !m.Veto && !m.SetAside && m.Candidate.EntityId is null && m.DatesAgree;
            for (var i = 0; i < list.Count; i++)
            {
                var b = list[i];
                if (!b.Veto || !b.DatesConflict || b.Candidate.EntityId is not null) continue;
                if (b.Candidate.Class is { } bc && (!reading.Classes.Contains(bc) || bc == EntityClass.Place)) continue;
                if (list.FirstOrDefault(m => !ReferenceEquals(m, b) && Vouches(m) && Linked(m, b)) is not { } voucher) continue;
                list[i] = b with { Veto = false, SetAside = true, Reason = b.Reason + $"; linked to {voucher.Candidate.Source}'s record, which agrees with the string: the authorities disagree among themselves, and the cluster stands" };
            }
        }
        // a string that carries dates and a record of a source that agrees with them: that source's other records of the name
        // are namesakes, not the dated person (LoC's headings are unique, so its undated "Doyle, Richard" beside "Doyle, Richard,
        // 1824-1883" is another Richard Doyle by LoC's own rule); the owner's policy, 2026-10-21, for the undated ones; widened
        // 2026-10-22 (finding 54) to the dated ones that merely do not conflict (LoC's "Clarke, Geoffrey, -1950" beside its
        // "Clarke, Geoffrey, 1924-2014") and to ULAN's windows of possibility (1871~-~2030), by the same rule of uniqueness
        // (a placeholder awaiting review, whose dates are the string's own, dates nothing and vouches for nothing, here and in the two rules
        // below: finding 101, 2026-10-26, run k22erz, with finding 95's ground)
        if (reading.HasLifespan)
            foreach (var source in list.Where(m => m.DatesAgree && !m.Veto && !m.Candidate.ProvisionalQueued).Select(m => m.Candidate.Source).Distinct(StringComparer.Ordinal).ToList())
                for (var i = 0; i < list.Count; i++)
                {
                    var b = list[i];
                    if (b.Veto || b.SetAside || b.DatesAgree || b.Candidate.Source != source || b.Candidate.EntityId is not null) continue;
                    var undated = b.Candidate.Lifespan is null || !b.Candidate.Lifespan.IsDated;
                    list[i] = b with { Veto = true, Reason = b.Reason + $"; {source}'s dated record of the name agrees with the string's dates: this {(undated ? "undated" : "other")} one is a namesake" };
                }
        // an undated record that is its source's only exact record of the name is the person another source dates: "LoC knows one
        // Marit Guinness Aschan; ULAN dates her", and the two vote (doc 10, section 7.6 finding 14; the owner's policy, 2026-10-21)
        // and two sources that each date one record of the name as the string does date the same person ("Friedmann, Gloria, 1950-"
        // in ULAN and LoC, unlinked), so the two vote (finding 16, 2026-10-21)
        // and never the string's own placeholder as the record that dates: "Gibson, Jean, 1930-" was queued between ULAN's undated record
        // and LoC's, and the second pass joined both to its placeholder, "which store dates", and voted them onto it (finding 101,
        // 2026-10-26, run k22erz)
        if (reading.HasLifespan && list.FirstOrDefault(m => m.DatesAgree && !m.Veto && !m.SetAside && !m.Candidate.ProvisionalQueued) is { } dated)
            foreach (var source in list.Select(m => m.Candidate.Source).Distinct(StringComparer.Ordinal).ToList())
            {
                if (source == dated.Candidate.Source || source == "store") continue;
                var agreeing = list.Select((m, i) => (m, i)).Where(x => x.m.Candidate.Source == source && x.m.DatesAgree && !x.m.Veto && !x.m.SetAside && x.m.JoinedTo is null && x.m.Candidate.NameScore >= 0.97).ToList();
                if (agreeing.Count == 1 && !SameThing(agreeing[0].m, dated) && !(agreeing[0].m.Candidate.Class is { } ac && dated.Candidate.Class is { } dc && ac != dc))
                {
                    list[agreeing[0].i] = agreeing[0].m with { JoinedTo = dated.Candidate.Uri, Reason = agreeing[0].m.Reason + $"; dated as {dated.Candidate.Source}'s record is" };
                    continue;
                }
                // its source's only exact record once the namesakes vetoed by their dates are gone, and a record ULAN dates only by a
                // window of possibility (1955~-~2035) is undated for this purpose (finding 55, 2026-10-22)
                // and a record exact only through a variant ("Morgan, John Lester") is not the source's record of the name (finding 74)
                var exact = list.Select((m, i) => (m, i)).Where(x => x.m.Candidate.Source == source && x.m.Candidate.NameScore >= 0.97 && !x.m.Veto && !x.m.Candidate.ByVariant).ToList();
                if (exact.Count != 1) continue;
                var (lone, at) = exact[0];
                // and a lone record dated without conflict ("Bolton, James", ULAN's 1699~-1799, beside LoC's agreeing "active 1775-1795" for
                // "Bolton, James, fl. 1775-1795") counts as the undated one does: nothing contradicts, and a conflict would have vetoed it
                // (finding 79, 2026-10-23; before it only an undated record or a window joined)
                if (lone.SetAside || lone.JoinedTo is not null) continue;
                if (lone.Candidate.Class is { } cls && dated.Candidate.Class is { } datedClass && cls != datedClass) continue;
                // NOR WHERE THE LONE RECORD'S OWN WORDS ARE AT ODDS, or say nothing while the string names a writer or a tradesman (the
                // second usability run, 2026-12-13, at "Flynn, Tom": the project's entity held LoC's British writer on art with ULAN's
                // "American designer, contemporary"). Counted 2026-12-14 on one project: 139 strings decided by vote on this join; of
                // 40 read some 30 right and 8 to 10 wrong or doubtful, of two kinds: an author, bookseller or publisher joined to an
                // artist of the name whom ULAN does not date ("Evans, Mark [1954-] (author)" with an American muralist), and ULAN's
                // own dates at odds though "not comparable" ("Wilson, Edward, 1872-1912" with "active 1874"; "Blathwayt, William,
                // 1688-1742" with "born ca. 1649"). Such a record is SET ASIDE, shown and not the answer, so that the dated record
                // is taken as it would be alone (the owner, 2026-12-14: 23 of the 27 refused would else have gone to the desk, each a
                // card whose first candidate, agreeing on name and birth, is the answer; a right record left off is given back at
                // the check that lists these)
                if (LoneAtOdds(reading, lone.Candidate) is { } atOdds) { list[at] = lone with { SetAside = true, Reason = lone.Reason + $"; {source}'s one record of the name, not joined to {dated.Candidate.Source}'s dated one: {atOdds}" }; continue; }
                list[at] = lone with { JoinedTo = dated.Candidate.Uri, Reason = lone.Reason + $"; {source}'s {LoneJoinPhrase}{dated.Candidate.Source} dates" };
            }
        // a dated string that no record dates tightly, with two sources each holding exactly one live exact record of the name, neither
        // at odds with the dates (ULAN's "Carwitham, John" by a window of 1683~-~1783, LoC's "Carwitham, J. (John)" undated, for
        // "Carwitham, John, c 1700- c1760"): the two name the same person and vote, as finding 24 takes one such record alone
        // (finding 72, 2026-10-22). Not when any record agrees tightly: findings 14 and 16 have that
        if (reading.HasLifespan && !list.Any(m => m.DatesAgree && !m.Veto && !m.SetAside && !m.Candidate.ProvisionalQueued))
        {
            var bySource = list.Select((m, i) => (m, i))
                .Where(x => !x.m.Veto && !x.m.SetAside && x.m.JoinedTo is null && x.m.Candidate.Source != "store" && x.m.Candidate.NameScore >= 0.97 && !x.m.Candidate.ByVariant && x.m.Candidate.Class is EntityClass.Person or null)
                .GroupBy(x => x.m.Candidate.Source, StringComparer.Ordinal).ToList();
            var exactBySource = list.Where(m => m.Candidate.Source != "store" && m.Candidate.NameScore >= 0.97 && !m.Candidate.ByVariant).GroupBy(m => m.Candidate.Source, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal);
            if (bySource.Count == 2 && bySource.All(g => g.Count() == 1 && exactBySource[g.Key] == 1))
            {
                var (a, _) = bySource[0].Single(); var (b, at) = bySource[1].Single();
                if (!SameThing(a, b)) list[at] = b with { JoinedTo = a.Candidate.Uri, Reason = b.Reason + $"; {b.Candidate.Source}'s one record of the name, as {a.Candidate.Source}'s one is, neither at odds with the dates" };
            }
        }
        if (reading.Collections is { Count: > 0 } wanted) PreferCollections(wanted, list);
        // a heading the home vocabulary holds whole beside its bare form ("Surrealism (Literature)" beside "Surrealism" in LCSH) names the
        // whole heading's record; the home vocabulary's other records exact only on the bare name are its other concepts, set aside, so
        // that the home join below has one term to carry the others to (finding 81, 2026-10-23)
        if (reading.LabelOverride is { } wholeHeading && reading.Home is { } homeVocabulary)
        {
            var wholeExact = list.Where(m => !m.Veto && !m.SetAside && m.Candidate.Source == homeVocabulary && m.Candidate.Label is not null && NameMatcher.Score(wholeHeading, [m.Candidate.Label]) >= 0.97).ToList();
            if (wholeExact.Count == 1)
                for (var i = 0; i < list.Count; i++)
                {
                    var b = list[i];
                    if (b.Veto || b.SetAside || b.Candidate.Source != homeVocabulary || b.Candidate.NameScore < 0.97 || b.Candidate.Uri == wholeExact[0].Candidate.Uri) continue;
                    list[i] = b with { SetAside = true, Reason = b.Reason + $"; {homeVocabulary} holds the whole heading as {wholeExact[0].Candidate.Label}: this bare heading is another concept" };
                }
        }
        if (reading.Home is not null) JoinToHome(reading.Home, list);
        // in a subject field a bare common noun names the idea, and a place would carry its qualifier: AAT's "peers (aristocrats)"
        // against TGN's two hamlets called Peers is the concept, the hamlets set aside (finding 63; the owner's policy, 2026-10-22,
        // ceiling 20). Only when the one exact concept record stands against inhabited places alone: a nation or a county of the
        // name ("Turkey") is another matter, and so is any record of another source
        if (reading.Home is not null && reading.Qualifier is null && !reading.HasLifespan)
        {
            // only exact records count on either side: LoC's "Peers (Musical group)" at 0.85 is a lookalike, finding 48's business, not a
            // rival of another source (the owner's evidence query, 2026-10-22 evening)
            var live = list.Select((m, i) => (m, i)).Where(x => !x.m.Veto && !x.m.SetAside && x.m.Candidate.NameScore >= 0.97).ToList();
            var concepts = live.Where(x => x.m.Candidate.Source is "aat" or "lcsh" && x.m.Candidate.Class is EntityClass.Type or EntityClass.Period or null).ToList();
            var others = live.Where(x => !concepts.Contains(x)).ToList();
            if (concepts.Count == 1 && others.Count > 0 && others.All(x => x.m.Candidate.Source == "tgn" && x.m.Candidate.Class == EntityClass.Place && Qualified.LevelOf(x.m.Candidate.PlaceType) is null or 2))
                foreach (var (b, i) in others)
                    list[i] = b with { SetAside = true, Reason = b.Reason + $"; {concepts[0].m.Candidate.Source} {concepts[0].m.Candidate.Label} decides: a place of the name, not the idea" };
        }
        // for a body, two sources that each have exactly one exact record of the name, and no other, name the same body and vote:
        // ULAN's "National Gallery" and LoC's "National Gallery (Great Britain)" for "National Gallery London" (finding 40; the
        // owner's policy, 2026-10-22, ceiling 35). Bodies only: a person's namesakes are too common. As finding 16 does with dates.
        // In a context that reads bodies among other things (keywords: "Galleria Spada (Rome, Italy)", ULAN's and LoC's one record each,
        // both bodies by their own vocabularies), the records' own classes say it is a body (finding 78, 2026-10-23)
        var bodyContext = reading.Classes.Count > 0 && reading.Classes[0] == EntityClass.Group;
        if (!reading.HasLifespan && reading.Classes.Contains(EntityClass.Group))
        {
            var exactBySource = list.Select((m, i) => (m, i))
                .Where(x => !x.m.Veto && !x.m.SetAside && x.m.JoinedTo is null && x.m.Candidate.Source != "store" && x.m.Candidate.NameScore >= 0.97
                    && (bodyContext ? x.m.Candidate.Class is null or EntityClass.Group : x.m.Candidate.Class == EntityClass.Group))
                .GroupBy(x => x.m.Candidate.Source, StringComparer.Ordinal).ToList();
            var anyOtherExact = !bodyContext && list.Any(m => !m.Veto && !m.SetAside && m.Candidate.Source != "store" && m.Candidate.NameScore >= 0.97 && m.Candidate.Class != EntityClass.Group);
            if (exactBySource.Count == 2 && exactBySource.All(g => g.Count() == 1) && !anyOtherExact)
            {
                var (a, _) = exactBySource[0].Single(); var (b, at) = exactBySource[1].Single();
                if (!SameThing(a, b)) list[at] = b with { JoinedTo = a.Candidate.Uri, Reason = b.Reason + $"; {b.Candidate.Source}'s one record of the body, as {a.Candidate.Source}'s one is" };
            }
        }
        // a record of another source whose placement sits inside a holding record's is the same place at less depth (LoC's
        // "Princes Risborough (England)", the store's entity labelled from it, under TGN's Princes Risborough in Buckinghamshire,
        // England): it is placed through that record and grouped with it. The holders are the candidates the string's qualifier
        // placed, or, when the string carries no qualifier, every exact place record that says where it is: LoC's "Abbeyleix
        // (Ireland)" is TGN's Abbeyleix in Laois, Ireland whether the string says so or not, and TGN and LoC then agree. Inside
        // two holders of one source (a city and its district with the same parent string) it is placed through neither; the
        // desk tells them apart.
        // A placeholder awaiting review holds nothing (finding 102, 2026-10-26, run u4ykeu): "Rug Chapel (Corwen, Wales)" was queued
        // between LoC's two headings placed at Corwen, and in the second pass its own placeholder, labelled from the string and so placed
        // at Corwen too, held both headings in one group and took the single. Finding 95's ground, as for the date rules (finding 101)
        var placed = list.Where(m => m.QualifierAgrees == true && !m.Veto && !m.SetAside && !m.Candidate.ProvisionalQueued).ToList();
        var holders = reading.Qualifier is not null ? placed
            : list.Where(m => !m.Veto && !m.SetAside && !m.Candidate.ProvisionalQueued && m.Candidate.Placement is not null && m.Candidate.Class is EntityClass.Place or null && m.Candidate.NameScore >= 0.97).ToList();
        if (holders.Count == 0) return list;
        var inside = new HashSet<int>();
        for (var i = 0; i < list.Count; i++)
        {
            var b = list[i];
            if (b.Veto || b.SetAside || b.Candidate.Placement is null || b.JoinedTo is not null) continue;
            if (reading.Qualifier is null && (b.Candidate.Class is not (EntityClass.Place or null) || b.Candidate.NameScore < 0.85)) continue;
            // a heading's placement may be several parentheticals ("Great Britain; London, England", since finding 58): each is a
            // placement of its own, and the record is inside a holder when any one of them is
            var parts = b.Candidate.Placement.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(Qualified.Tokens).Where(w => w.Count > 0).ToList();
            if (parts.Count == 0) continue;
            var through = holders.Where(a => a.Candidate.Uri != b.Candidate.Uri && a.Candidate.Source != b.Candidate.Source && parts.Any(words => Qualified.Contains(a.Candidate.Placement, words))).ToList();
            // a record of another class than its holder is in that place, not that place (finding 118, the owner's desk, 2026-11-13:
            // "Coventry (England)" grouped LoC's "Church of England. Diocese of Coventry" and "Catholic Church. Diocese of Coventry
            // and Lichfield (England)" with TGN's Coventry, and a vote gave Durham, Lincoln and Southwark their dioceses' identifiers).
            // It joins only when its own name is the string's name and its heading carries no type word the string lacks: LoC's
            // "Balmoral Castle (Scotland)", a body there, is TGN's Balmoral Castle; "Peterborough Abbey" is not Peterborough, nor
            // "Herne (England : Parish)" the village
            through = through.Where(a => SameClass(a.Candidate, b.Candidate) || NamesTheString(reading, b.Candidate)).ToList();
            // A HEADING THAT ANSWERED BY A VARIANT ALONE IS NOT ITS HOLDER (the owner's desk, 2026-12-13, at "Southampton": LoC's
            // "Hampshire (England)", which carries the old "County of Southampton", was placed through TGN's Southampton the unitary
            // authority, both being in England, and the card offered "Same as Hampshire"). Counted that day on one project: 140
            // waiting cards join a TGN and a LoC record this way, the two names differ on 29, and of 30 such pairs read some 20 are
            // one place in two spellings (Antwerpen and Antwerp, Chennai and Madras) and some 10 are two places (Berwick and
            // Berwickshire, Brooklyn and Hills River, Northampton and Fish Pond). So the heading joins only when its OWN name, the
            // qualifier set aside, is the string's name or one of the holder's names
            through = through.Where(a => OwnNameIs(reading, b.Candidate, a.Candidate)).ToList();
            // a holder this loop has already joined to another holder is that holder (the project's "Cornwall (England : County)"
            // placed through TGN's Cornwall is not a second Cornwall for LoC's heading to be "inside"): read the joins made so far
            through = through.Select(a => list.First(m => m.Candidate.Uri == a.Candidate.Uri)).ToList();
            through = through.Where(a => a.JoinedTo is null || !through.Any(o => o.Candidate.Uri == a.JoinedTo)).ToList();
            if (through.Count == 0) continue;
            inside.Add(i);
            if (through.Count == 1) { list[i] = b with { JoinedTo = through[0].Candidate.Uri, Reason = b.Reason + $"; placed through {through[0].Candidate.Source} {through[0].Candidate.Label}" }; continue; }
            // inside several holders (TGN's New York the state and New York the city, both in New York): the heading's level decides.
            // LoC's type word after " : " names it ("County", "Township"); a qualified heading without one is the inhabited place,
            // LoC's default; TGN's placeType says each holder's level, and the heading joins the one holder at its level
            // (the TGN level preference, doc 10 section 7.6, built 2026-10-21)
            var level = HeadingLevel(b.Candidate);
            var atLevel = through.Where(a => level is not null && Qualified.LevelOf(a.Candidate.PlaceType) == level).ToList();
            // no holder at the heading's level (LoC's "Cumbria (England)" has no type word, but Cumbria is a county and so is Westmorland,
            // which answers through its variant): the holder whose own name the heading is, if one (finding 49, 2026-10-22)
            var byName = atLevel.Count == 1 ? atLevel : (atLevel.Count > 1 ? atLevel : through).Where(a => NameMatcher.Score(reading.Text, [a.Candidate.Label ?? ""]) >= 0.97).ToList();
            // two inhabited places of the name (Portsmouth the city and a hamlet in Calderdale): the one that gives its name to the
            // division above it, whose parent string begins with the name ("Portsmouth, England, ..."), is the known one (finding 61)
            var namesake = byName.Count > 1 ? byName.Where(a => a.Candidate.Placement is { } p && NameMatcher.Score(reading.Text, [p.Split(',')[0].Trim()]) >= 0.97).ToList() : [];
            list[i] = atLevel.Count == 1
                ? b with { JoinedTo = atLevel[0].Candidate.Uri, Reason = b.Reason + $"; placed through {atLevel[0].Candidate.Source} {atLevel[0].Candidate.Label}, the {Qualified.LevelName(level!.Value)} among {through.Count}" }
                : byName.Count == 1
                ? b with { JoinedTo = byName[0].Candidate.Uri, Reason = b.Reason + $"; placed through {byName[0].Candidate.Source} {byName[0].Candidate.Label}, whose own name it is among {through.Count}" }
                : namesake.Count == 1
                ? b with { JoinedTo = namesake[0].Candidate.Uri, Reason = b.Reason + $"; placed through {namesake[0].Candidate.Source} {namesake[0].Candidate.Label}, the one of {through.Count} that names the division above it" }
                : b with { Reason = b.Reason + $"; inside {through.Count} placed candidates" };
        }
        // a source that holds two records placed through one holder, neither naming the other, is saying they differ, and at most one
        // of them is the holder's place (finding 121, the owner's desk, 2026-11-14, at "Poughkeepsie, New York": LoC's "Poughkeepsie
        // (N.Y.)" and "Poughkeepsie (N.Y. : Town)", the city and the town around it, in one group, and the project's two entities
        // offered as a pair; the count, run rhf5rg: 57 first groups hold a typed heading beside the untyped one, 42 of them accepted
        // by vote with the Landkreis, the canton or the township written onto the city, and some twenty hold another place
        // altogether, "Downton on the Rock (England)" beside Downton in Wiltshire, "Yorkshire (England)" beside York). The one kept:
        // the heading without a type word, then the one whose own name is the string's, then the better name, then the fuller
        // placement; the others are shown and set aside, and a project entity that holds only such a record leaves the group with it.
        // Level on every count, both stay and the desk tells them apart
        var apart = new HashSet<string>(StringComparer.Ordinal);
        foreach (var rivals in list.Select((m, i) => (m, i)).Where(x => x.m.JoinedTo is not null && x.m.Candidate.EntityId is null && !x.m.Veto && !x.m.SetAside)
                     .GroupBy(x => (x.m.JoinedTo, x.m.Candidate.Source)).Where(g => g.Count() > 1).ToList())
        {
            (int, int, double, int) Rank(ScoredCandidate m) => (TypeWord.IsMatch(m.Candidate.Label ?? "") ? 0 : 1, NamesTheString(reading, m.Candidate) ? 1 : 0, m.Candidate.NameScore, Qualified.Tokens(m.Candidate.Placement).Count);
            var ranked = rivals.OrderByDescending(x => Rank(x.m)).ToList();
            if (Rank(ranked[0].m) == Rank(ranked[1].m)) continue;
            foreach (var (m, i) in ranked.Skip(1))
            {
                if (SameThing(m, ranked[0].m)) continue;
                apart.Add(m.Candidate.Uri);
                list[i] = m with { JoinedTo = null, SetAside = true, Reason = m.Reason + $"; {m.Candidate.Source} holds this apart from its {ranked[0].m.Candidate.Label}, which is the one placed here" };
            }
        }
        if (apart.Count > 0)
            for (var i = 0; i < list.Count; i++)
            {
                var e = list[i];
                if (e.Candidate.EntityId is null || e.JoinedTo is null || !e.Candidate.SameAs.Any(apart.Contains)) continue;
                var kept = list.Where(m => m.Candidate.EntityId is null && !apart.Contains(m.Candidate.Uri) && (m.Candidate.Uri == e.JoinedTo || m.JoinedTo == e.JoinedTo)).Select(m => m.Candidate.Uri).ToHashSet(StringComparer.Ordinal);
                if (e.Candidate.SameAs.Any(kept.Contains)) continue;
                list[i] = e with { JoinedTo = null, Reason = e.Reason + "; holds a record its source keeps apart from the one placed here: not this group's" };
            }
        // an unqualified LoC heading of a place ("China", "Canada") is one LoC gives to a place unique in its world: among TGN
        // namesakes of differing level it is the nation, or the highest level present when there is no nation and that level is
        // held by one record (the TGN level preference; hamlets called China and Canada lose)
        if (reading.Qualifier is null)
            for (var i = 0; i < list.Count; i++)
            {
                var b = list[i];
                if (b.Veto || b.SetAside || b.JoinedTo is not null || b.Candidate.Placement is not null || b.Candidate.Source is not ("loc" or "lcsh") || b.Candidate.Class != EntityClass.Place || b.Candidate.NameScore < 0.97) continue;
                var levelled = holders.Where(a => a.Candidate.Source == "tgn" && Qualified.LevelOf(a.Candidate.PlaceType) is not null).Select(a => (Holder: a, Level: Qualified.LevelOf(a.Candidate.PlaceType)!.Value)).ToList();
                if (levelled.Select(x => x.Level).Distinct().Count() < 2) continue;
                var top = levelled.Max(x => x.Level);
                if (top < 4) continue;
                var highest = levelled.Where(x => x.Level == top).ToList();
                if (highest.Count != 1) continue;
                list[i] = b with { JoinedTo = highest[0].Holder.Candidate.Uri, Reason = b.Reason + $"; an unqualified heading: the {Qualified.LevelName(top)} among {levelled.Count} TGN namesakes" };
            }
        if (reading.Qualifier is null) return list;
        // the project's one entity of the name with no placement of its own ("Adelaide" beside "Adelaide, South Australia") is the
        // placed record's own entity: it joins the placed group and gains the id, as the project's LoC-labelled entities do
        var anchors = list.Where(m => !m.Veto && m.QualifierAgrees == true && m.JoinedTo is null).ToList();
        var own = list.Select((m, i) => (m, i)).Where(x => !x.m.Veto && x.m.Candidate.EntityId is not null && x.m.Candidate.Placement is null && x.m.Candidate.NameScore >= 0.97 && x.m.JoinedTo is null && !x.m.Candidate.ProvisionalQueued).ToList();
        // several placed records of the name ("N.Y." places TGN's New York the city and the county alike): the one a heading joined,
        // by its level or its placement, is the place the string names, and the project's one bare entity joins it there (2026-10-22)
        ScoredCandidate? anchor = anchors.Count == 1 ? anchors[0] : null;
        if (anchor is null && anchors.Count > 1)
        {
            var ranked = anchors.Select(a => (a, joined: list.Count(m => m.JoinedTo == a.Candidate.Uri))).OrderByDescending(x => x.joined).ToList();
            if (ranked[0].joined > ranked[1].joined) anchor = ranked[0].a;
        }
        if (anchor is not null && own.Count == 1)
        {
            // an entity whose Wikidata item gives another record of a source than the one the placed group holds is aligned to a
            // namesake elsewhere, and is not the placed record's own entity (finding 119, the owner's desk, 2026-11-13, after the two
            // Dagenhams; the count, run q9zpqk: ten bare entities so joined, "Madison" holding Wikidata's borough in New Jersey, which
            // gives LoC's n50027836, joined to the Madison of Wisconsin, LoC's n79081547). Silent when the item gives nothing in the
            // group's sources (a VIAF number only), and when it gives one of the group's own records
            var groupRecords = list.Where(m => !m.Veto && m.Candidate.EntityId is null && (m.Candidate.Uri == anchor.Candidate.Uri || m.JoinedTo == anchor.Candidate.Uri)).Select(m => m.Candidate).ToList();
            var given = own[0].m.Candidate.Gives ?? [];
            var elsewhere = given.Any(g => groupRecords.Any(r => r.Uri == g)) ? null
                : given.FirstOrDefault(g => groupRecords.Any(r => AuthorityUris.SourceOf(r.Uri) == AuthorityUris.SourceOf(g)));
            list[own[0].i] = elsewhere is not null
                ? own[0].m with { Reason = own[0].m.Reason + $"; the project's {reading.Text} is aligned elsewhere: its Wikidata item gives {AuthorityUris.SourceOf(elsewhere)}'s {elsewhere.TrimEnd('/').Split('/').Last()}, not the placed record" }
                : own[0].m with { JoinedTo = anchor.Candidate.Uri, Reason = own[0].m.Reason + $"; the project's one {reading.Text} joins the placed {anchor.Candidate.Source} record" + (anchors.Count > 1 ? $", the one of {anchors.Count} a heading joined" : "") };
        }
        // when the qualifier places one candidate, the namesakes it does not place are not what the string names
        for (var i = 0; i < list.Count; i++)
            if (list[i].QualifierAgrees == false && !inside.Contains(i) && !list[i].Veto) list[i] = list[i] with { Veto = true, Reason = list[i].Reason + "; the qualifier places another candidate" };
        return list;
    }

    /// <summary>
    /// A vocabulary's own sorting of its records decides among its namesakes: LCSH holds "Catalogs" as a topic heading (in
    /// its collection LCSHAuthorizedHeadings), a topical subdivision (TopicSubdivisions) and a form subdivision
    /// (GenreFormSubdivisions, both also in Subdivisions), and the context says which it wants, in order (the subdivisions
    /// of a heading: GenreFormSubdivisions then Subdivisions; the heads: LCSHAuthorizedHeadings). Among one source's exact
    /// matches that carry collections, those in the earliest wanted collection stand and the others are vetoed; a lone
    /// record, records without collections and sources without them are left alone. Runs before the home rule, so the
    /// home vocabulary's one exact record is the one wanted here.
    /// </summary>
    private static void PreferCollections(IReadOnlyList<string> wanted, List<ScoredCandidate> list)
    {
        int Rank(Candidate c) { for (var i = 0; i < wanted.Count; i++) if (c.Collections!.Contains(wanted[i], StringComparer.OrdinalIgnoreCase)) return i; return wanted.Count; }
        foreach (var source in list.Where(m => m.Candidate.Collections is { Count: > 0 }).Select(m => m.Candidate.Source).Distinct(StringComparer.Ordinal).ToList())
        {
            var exact = list.Select((m, i) => (m, i)).Where(x => !x.m.Veto && !x.m.SetAside && x.m.Candidate.Source == source && x.m.Candidate.Collections is { Count: > 0 } && x.m.Candidate.NameScore >= 0.97).ToList();
            if (exact.Count < 2) continue;
            var best = exact.Min(x => Rank(x.m.Candidate));
            if (best == wanted.Count) continue;
            foreach (var (m, i) in exact)
                if (Rank(m.Candidate) > best) list[i] = m with { SetAside = true, Reason = m.Reason + $"; {source}'s {wanted[best]} record of the name is the one wanted here" };
        }
    }

    /// <summary>
    /// The context's home vocabulary decides: when exactly one of its records matches the name exactly, another vocabulary's
    /// one exact term on the same name (or the store's own entities under that label) is that concept's equivalent, not a
    /// rival group: "Juvenile literature" is LCSH sh85071184 carrying AAT's "children's literature", where the two were
    /// rival groups and the string was queued. A vocabulary with several exact terms of the name (AAT's two "private
    /// collections") carries none of them, and they are set aside: the home record stands whatever the other holds, so
    /// indexing AAT's bare terms cannot make a string the home vocabulary knows ambiguous. Two exact home records stay
    /// rivals for the desk, and so does a record of another class: LCSH's topic "Dance" carries AAT's concept, not ULAN's
    /// George Dance or LoC's Dance Association, which match the name exactly through a variant and are rivals of another
    /// kind. A record the home record's own links say is the same thing is left as it is: it is in the group already.
    /// </summary>
    private static void JoinToHome(string home, List<ScoredCandidate> list)
    {
        var exact = list.Where(m => !m.Veto && !m.SetAside && m.Candidate.Source == home && m.Candidate.NameScore >= 0.97).ToList();
        if (exact.Count != 1) return;
        var h = exact[0];
        bool Eligible(ScoredCandidate b) => !b.Veto && !b.SetAside && b.Candidate.Source != home && b.Candidate.NameScore >= 0.97 && b.JoinedTo is null
            && !(b.Candidate.Class is { } cls && h.Candidate.Class is { } homeClass && cls != homeClass);
        // another source's exact record of another class is another thing of the name: LoC's "Hutchinson (Firm)" beside LCSH's topic,
        // ULAN's "Dance" beside LCSH's "Dance" (finding 41, 2026-10-22: finding 39 had made such bodies exact and queued thirty
        // headings); set aside, not vetoed, as the "Dance" class check of 2026-10-20 intended. Not the project's own entities
        for (var i = 0; i < list.Count; i++)
        {
            var b = list[i];
            if (b.Veto || b.SetAside || b.JoinedTo is not null || b.Candidate.Source == home || b.Candidate.Source == "store" || b.Candidate.NameScore < 0.97 || SameThing(b, h)) continue;
            if (b.Candidate.Class is { } cls && h.Candidate.Class is { } homeClass && cls != homeClass)
                list[i] = b with { SetAside = true, Reason = b.Reason + $"; {home} {h.Candidate.Label} decides: a {cls.ToString().ToLowerInvariant()} of the name, not the {homeClass.ToString().ToLowerInvariant()}" };
        }
        foreach (var source in list.Where(Eligible).Select(m => m.Candidate.Source).Distinct(StringComparer.Ordinal).ToList())
        {
            var terms = list.Select((m, i) => (m, i)).Where(x => Eligible(x.m) && x.m.Candidate.Source == source).ToList();
            foreach (var (b, i) in terms)
            {
                if (SameThing(b, h)) continue;
                list[i] = terms.Count == 1 || source == "store"
                    ? b with { JoinedTo = h.Candidate.Uri, Reason = b.Reason + $"; carried by {home} {h.Candidate.Label}" }
                    : b with { SetAside = true, Reason = b.Reason + $"; {home} {h.Candidate.Label} decides: {source} has {terms.Count} exact terms of the name, none carried" };
            }
        }
        // and another vocabulary's inexact record of the name is a lookalike, not a rival: LoC's "Porcelain (Musical group)" beside
        // LCSH's "Porcelain" is set aside, so the home record is an exact-single (finding 21; the owner's policy, 2026-10-21, ceiling
        // 158 strings in the keywords family). The project's own entities are left as they are: a lookalike of ours is desk work
        for (var i = 0; i < list.Count; i++)
        {
            var b = list[i];
            // the home vocabulary's own inexact headings too ("Drugs" beside LCSH's "Medicine", through a variant): its headings are unique
            if (b.Veto || b.SetAside || b.JoinedTo is not null || b.Candidate.Source == "store" || b.Candidate.NameScore >= 0.97 || SameThing(b, h)) continue;
            list[i] = b with { SetAside = true, Reason = b.Reason + $"; {home} {h.Candidate.Label} decides: not the exact name" };
        }
    }

    /// <summary>A qualified heading's level: its type word's, or an inhabited place when it has none (LoC's default); null for a record that is not a heading with a placement (TGN's own records say their level in <see cref="Candidate.PlaceType"/>).</summary>
    private static int? HeadingLevel(Candidate c) =>
        c.Source is "loc" or "lcsh" or "store" && c.Placement is not null ? Qualified.LevelOf(c.PlaceType) ?? 2 : null;

    private static bool SameClass(Candidate a, Candidate b) => a.Class is null || b.Class is null || a.Class == b.Class;

    /// <summary>The record's own name, its qualifier set aside, is the string's name, and its heading has no type word ("Herne (England : Parish)", "Bonn (Kirchengemeinde : Germany)"), which says what kind of thing it is and that it is not the place itself (finding 118).</summary>
    private static bool NamesTheString(StringReading reading, Candidate c)
    {
        if (c.Label is null || TypeWord.IsMatch(c.Label)) return false;
        return NameMatcher.Score(reading.Text, [Qualified.Split(c.Label).Name]) >= 0.97;
    }

    /// <summary>The record's own name, its qualifier set aside, is the string's name or a name of the record it would be placed through; a record with no label is not judged.</summary>
    private static bool OwnNameIs(StringReading reading, Candidate c, Candidate holder)
    {
        if (c.Label is null) return true;
        var own = Qualified.Split(c.Label).Name;
        if (NameMatcher.Score(reading.Text, [own]) >= 0.93) return true;
        var names = new List<string>();
        if (holder.Label is { } l) names.Add(Qualified.Split(l).Name);
        if (holder.Labels is { } more) names.AddRange(more.Select(x => Qualified.Split(x).Name));
        return names.Count > 0 && NameMatcher.Score(own, names) >= 0.93;
    }

    /// <summary>Why working dates are not this life's, or null: the work began before the person, born in a year their source states, was twelve (and not in that very year).</summary>
    internal static string? WorkBeforeTwelve(Lifespan working, Lifespan life)
    {
        if (!working.IsWorking || life is not { BeginEarliest: { } be, BeginLatest: { } bl } || be.Year != bl.Year) return null;
        var from = working.BeginLatest!.Value.Year; var born = be.Year;
        // a "life" of under twenty-five years is no life but working years written as one ("Judkins, Elizabeth, fl.1775" and a list
        // of artists' "1772-1775"), as one that begins in the very year the work does is
        if (life.EndLatest is { } end && end.Year - born < 25) return null;
        return from < born + 12 && from != born ? (from < born ? $"at work in {from}, before the birth" : $"at work in {from}, at {from - born}") : null;
    }

    /// <summary>The words a decision's evidence carries where one source's only record of a name was joined to another's dated one; the check that lists such joins looks for them.</summary>
    public const string LoneJoinPhrase = "one record of the name, which ";
    /// <summary>A role written in brackets at the end of a string, as PostgreSQL reads it: the same test <see cref="LoneAtOdds"/> makes.</summary>
    public const string WrittenRolePattern = @"\([a-z][a-z ]{2,30}\)\s*$";
    private static readonly System.Text.RegularExpressions.Regex WrittenRole = new(@"\(([a-z][a-z ]{2,30})\)\s*$", System.Text.RegularExpressions.RegexOptions.Compiled);
    // the roles of one who makes the things a list of artists is about; any other role written after a name is a writer's or a tradesman's
    private static readonly HashSet<string> MakingRoles = new(StringComparer.OrdinalIgnoreCase) { "artist", "painter", "illustrator", "photographer", "engraver", "sculptor", "architect", "designer", "printmaker", "draughtsman", "etcher", "lithographer" };

    /// <summary>
    /// Why a source's one record of a name is not the person another source dates, or null. Its own account is at odds with the
    /// string's dates: it began work before the person was twelve ("active 1823-1851" for one born in 1820; work begun after the
    /// death is a conflict of dates already, and ruled out before this), or
    /// its description gives a birth more than five years from the string's ("born ca. 1649" for one born in 1688). Or its
    /// source gives it only a span of years it may have lived in, and the string is written with a role that is not a maker's
    /// ("(author)", "(bookseller)"): a role in brackets after the name is all that is read, so a catalogue that writes none is
    /// joined as before.
    /// </summary>
    internal static string? LoneAtOdds(StringReading reading, Candidate lone)
    {
        var mine = reading.Lifespan;
        var theirs = lone.Lifespan;
        // only what the string states to the year: a "c1680" is not held against "active ca. 1680"
        int? born = mine is { BeginEarliest: { } be, BeginLatest: { } bl } && be.Year == bl.Year ? be.Year : null;
        // a quarter of a century named whole ("flourished 1975-1999", "flourished 1850-1874") is ULAN's word for a period, not the
        // years of anyone's work: "Chandra, Mohini, 1964-" is its photographer "flourished 1975-1999"
        var period = theirs is { IsWorking: true } && theirs.BeginLatest!.Value.Year % 25 == 0 && theirs.EndEarliest!.Value.Year == theirs.BeginLatest.Value.Year + 24;
        if (theirs is { IsWorking: true } && !period)
        {
            var from = theirs.BeginLatest!.Value.Year;
            if (born is { } b && from < b + 12) return $"it was at work in {from}, when the person the string dates was {(from < b ? "not yet born" : from == b ? "just born" : from - b + (from - b == 1 ? " year old" : " years old"))}";
        }
        if (lone.BornAbout is { } about && born is { } by && Math.Abs(about - by) > 5) return $"it was born about {about} by its own account, the person the string dates in {by}";
        // ONLY a record its source gives a span of years it may have lived in ("1850 to 2080") or a period, and nothing nearer: a
        // list of makers that dates every record so. A record with no dates at all (a library's undated heading) is left as it was:
        // there the join runs the other way, the string's dates agreeing with a dated record of an ARTIST, who is that artist in
        // whatever role the string is written (counted 2026-12-14: 3,392 strings decided on LoC's one record joined to ULAN's
        // dated one, 267 of them written with a role; not read, and not changed)
        var spanOnly = lone.BornAbout is null && theirs is { IsEmpty: false } && (period || !(theirs.IsDated || theirs.IsWorking));
        if (spanOnly && WrittenRole.Match(reading.String.Raw) is { Success: true } role && role.Groups[1].Value.Trim() is var r && !MakingRoles.Contains(r))
            return $"its source gives it only a span of years it may have lived in, no date to check, and the string names {("aeiou".Contains(r[0]) ? "an" : "a")} \"{r}\"";
        return null;
    }

    private static readonly System.Text.RegularExpressions.Regex TypeWord = new(@"\([^()]* : [^()]*\)", System.Text.RegularExpressions.RegexOptions.Compiled);

    private static bool SameThing(ScoredCandidate a, ScoredCandidate b) =>
        a.Candidate.SameAs.Contains(b.Candidate.Uri, StringComparer.Ordinal) || b.Candidate.SameAs.Contains(a.Candidate.Uri, StringComparer.Ordinal);

    /// <summary>
    /// Joins candidates through their URIs and sameAs links (union-find) and ranks the groups by their best non-vetoed
    /// member. A group whose members are all vetoed, or in which a vetoed member is linked by sameAs to a live one (the
    /// authorities say they are one thing, and that thing's dates or type conflict), is marked vetoed and ranks last.
    /// </summary>
    public static IReadOnlyList<CandidateGroup> Groups(IReadOnlyList<ScoredCandidate> scored)
    {
        var parent = new Dictionary<string, string>(StringComparer.Ordinal);
        string Find(string x) { if (!parent.TryGetValue(x, out var p)) { parent[x] = x; return x; } if (p == x) return x; var root = Find(p); parent[x] = root; return root; }
        void Union(string a, string b) { var ra = Find(a); var rb = Find(b); if (ra != rb) parent[ra] = rb; }
        foreach (var c in scored)
        {
            Find(c.Candidate.Uri);
            foreach (var same in c.Candidate.SameAs) Union(c.Candidate.Uri, same);
            if (c.JoinedTo is not null) Union(c.Candidate.Uri, c.JoinedTo);
        }
        return scored.GroupBy(c => Find(c.Candidate.Uri))
            .Select(g =>
            {
                var members = g.OrderByDescending(m => m.Score).ToList();
                // set-aside members are not live, but unlike vetoed ones they do not poison a group the authorities' links put them in
                var live = members.Where(m => !m.Veto && !m.SetAside).ToList();
                var uris = members.Select(m => m.Candidate.Uri).Concat(members.SelectMany(m => m.Candidate.SameAs)).Distinct(StringComparer.Ordinal).ToArray();
                var liveUris = live.Select(m => m.Candidate.Uri).ToHashSet(StringComparer.Ordinal);
                var linkedVeto = members.Any(m => m.Veto && (m.Candidate.SameAs.Any(liveUris.Contains) || live.Any(l => l.Candidate.SameAs.Contains(m.Candidate.Uri, StringComparer.Ordinal))));
                var vetoed = live.Count == 0 || linkedVeto;
                // the store's own entities are not an independent source: their ids came from earlier votes
                var sourcesAgreeing = live.Select(m => m.Candidate.Source).Where(s => s != "store").Distinct(StringComparer.Ordinal).ToArray();
                return new CandidateGroup(members, vetoed ? 0 : live.Max(m => m.Score), sourcesAgreeing, uris, vetoed);
            })
            .OrderBy(g => g.Vetoed).ThenByDescending(g => g.Score).ThenByDescending(g => g.Sources.Count)
            // among groups level on score and sources, one with a record that bears the name as its heading stands before one that only
            // lists it as a variant (finding 122, the owner's desk, 2026-11-14: "Donnington" listed TGN's Donington in Lincolnshire first,
            // through its variant spelling, ahead of the two Donningtons: "they are spelled differently, and Donnington is more notable a
            // place too"). An order among equals only: the count, run kg6v85, found 61 place strings whose first group matches on a
            // variant while another bears the name, and in 43 the variant is the place meant and was rightly decided so by prominence or
            // the whole heading ("Rome" is TGN's Roma, "Austria" its Österreich, and the bearers are hamlets in Ohio and Missouri), so
            // nothing is demoted or vetoed by it
            .ThenBy(g => g.Members.Any(m => !m.Veto && !m.SetAside && m.Candidate.NameScore >= 0.97 && !m.Candidate.ByVariant) ? 0 : 1)
            .ToList();
    }

    private static CandidateGroup Group(IReadOnlyList<ScoredCandidate> members) => Groups(members)[0];

    /// <summary>Finding 109: whether a record's biography names one of the project's trades (the manifest's <c>trades</c>: an auctioneer, a dealer, a bookseller for a sale-catalogue library), which makes a Provenance Index name of the person the catalogue's own naming of him.</summary>
    private async Task<bool> InTheTradeAsync(string uri, CancellationToken ct)
    {
        if (_options.Trades.Count == 0) return false;
        var record = await store.GetAuthorityAsync(uri, ct);
        if (record?.DataJson is not { } data) return false;
        using var doc = System.Text.Json.JsonDocument.Parse(data);
        if (!doc.RootElement.TryGetProperty("description", out var d) || d.ValueKind != System.Text.Json.JsonValueKind.String) return false;
        var text = (d.GetString() ?? "").ToLowerInvariant();
        return _options.Trades.Any(t => text.Contains(t.ToLowerInvariant(), StringComparison.Ordinal));
    }

    /// <summary>
    /// What carries an acceptable-scoring group, as the decision method it is recorded under: independent sources agreeing, or an
    /// entity already in the store with authority behind it (vote); one source with an exact name carried by the string's own
    /// dates or placed qualifier (single); or nothing (null).
    /// </summary>
    private string? CarriedBy(StringReading reading, CandidateGroup group)
    {
        static bool Firm(ScoredCandidate m) => !m.Veto && !m.SetAside && m.Candidate.EntityId is not null && !m.Candidate.Provisional;
        var placed = group.Members.Any(m => !m.Veto && !m.SetAside && m.QualifierAgrees == true);
        // two independent sources carry a group; not when a firm project entity the string's resolved qualifier contradicts is among them and
        // nothing in the group agrees with the qualifier (finding 107, 2026-11-05, run v6gjx5): "Red House (Yorkshire)" and "Red House
        // (Bexleyheath, Kent)", queued under finding 106 in the first pass, were voted onto Aldeburgh's in the second, the entity's own LoC
        // heading and ULAN record grouped as two sources through the entity alone. A record the resolved qualifier places elsewhere is vetoed
        // (finding 66) and never in a live group, so only a firm entity can bring the contradiction; two caught, nothing right touched
        var bridged = !placed && group.Members.Any(m => Firm(m) && Contradiction(reading, m) is not null);
        if (group.Sources.Count >= _options.MinIndependentSources && !bridged) return DecisionMethod.Vote;
        // a firm project entity carries a group alone, with the authority behind it; not when the string's qualifier names a known place
        // or a level that the entity's own placement contradicts and nothing in the group agrees with the qualifier (finding 106,
        // 2026-11-05): a string the store stage declined for that reason meets the same entity here, grouped with its own records, and
        // would have been voted onto it all the same. A group with a member the qualifier places ("Waddesdon Manor (Buckinghamshire)"
        // through LCSH's heading, whose chain reaches the county) is placed, and carries; a qualifier that resolves to nothing ("Downton,
        // Salisbury" onto the project's "Downton, Wiltshire": eleven such right votes in the place field) leaves the entity's vote as it was
        if (group.Members.Any(m => Firm(m) && (placed || Contradiction(reading, m) is null))) return DecisionMethod.Vote;
        // the placeholder of a string awaiting review carries nothing: minted with that string's own lifespan and qualifier, it agrees with
        // them by construction, and the second pass had accepted 265 queued strings onto their own placeholders as singles ("Cozens, John
        // Robert, 1752-1798" onto "Cozens, John Robert", finding 93's seventeen among them) (finding 95, 2026-10-24 night, run wy2aqs);
        // the ground is the best live member that is not one (ULAN's agreeing record beside the placeholder it dated, finding 96), and a
        // member set aside is not live
        var best = group.Members.Where(m => !m.Veto && !m.SetAside && !m.Candidate.ProvisionalQueued).OrderByDescending(m => m.Score).FirstOrDefault();
        if (best is null) return null;
        // a person of age for only some of the string's records carries nothing alone: the string is decided by record, at the desk
        if (best.SomeRecordsOnly) return null;
        // a near miss on the dates (finding 115) stands over undated namesakes but does not carry one source alone
        return _options.AcceptSingleSourceWithDates && ((best.DatesAgree && !best.DatesNear) || best.QualifierAgrees == true) && best.Candidate.NameScore >= 0.97 ? DecisionMethod.Single : null;
    }

    /// <summary>
    /// Finding 106: why a project entity's placement says it is not the string's answer on its own, or null. A qualifier the walk resolved
    /// to a county or above ("Yorkshire", "Chichester, England" at England) names a known place, and a placement that does not agree with it
    /// is elsewhere; a qualifier that is a level word ("Province", "State", "Metropolitan County") names a level, and an entity whose own
    /// TGN record is of another level is another kind of place. A person's label split at its comma is no placement ("Parkin, Michael").
    /// </summary>
    private static string? Contradiction(StringReading reading, ScoredCandidate m)
    {
        if (m.Candidate.Class == EntityClass.Person) return null;
        if (reading.QualifierAncestors is not null) return m.QualifierAgrees == false ? "the qualifier names a known place and the project's entity is placed elsewhere" : null;
        if (reading.Qualifier is { } q && LevelWord(q) is { } wanted && m.Candidate.Level is { } own && own != wanted)
            return $"the qualifier names a level ({Qualified.LevelName(wanted)}) and the project's entity is at another ({Qualified.LevelName(own)})";
        return null;
    }

    /// <summary>A qualifier that is a level word and nothing else ("Province", "State", "Metropolitan County"): its level, else null.</summary>
    private static int? LevelWord(string qualifier) => qualifier.Contains(',') || qualifier.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length > 2 ? null : Qualified.LevelOf(qualifier);

    // ---- entities ------------------------------------------------------------------------------------------------

    private async Task<Entity> EntityForGroupAsync(string dataset, StringReading reading, CandidateGroup group, string? runId, CancellationToken ct, string method = DecisionMethod.Vote)
    {
        // one writer at a time per authority identity, so two reconcilers (or a reconcile and the desk) do not both mint an entity for the same ids
        var lockKey = dataset + "|" + group.Uris.OrderBy(u => u, StringComparer.Ordinal).First();
        await using var _ = await store.LockAsync(lockKey, ct);
        var now = DateTimeOffset.UtcNow;
        var live = group.Members.Where(m => !m.Veto).ToList();
        Entity? entity = null;
        foreach (var m in live.Where(m => m.Candidate.EntityId is not null))
            if (await store.ResolveEntityAsync(m.Candidate.EntityId!, ct) is { } found) { entity = found; break; }
        if (entity is null)
            foreach (var uri in group.Uris)
            {
                var found = (await store.FindEntitiesByEquivalentAsync(uri, ct)).FirstOrDefault(e => e.Dataset == dataset && e.MergedInto is null);
                if (found is not null) { entity = found; break; }
            }
        var best = group.Best.Candidate;
        var external = live.Where(m => m.Candidate.EntityId is null).Select(m => m.Candidate).ToList();
        if (entity is null)
        {
            var cls = best.Class ?? reading.Classes[0];
            var labels = external.Select(c => c.Label).OfType<string>().Append(reading.Text).Distinct(StringComparer.Ordinal).ToList();
            // the record's dates when they date it; otherwise the string's own, since a record's loose window (ULAN's 1850-2080) is not a lifespan to publish
            var lifespan = best.Lifespan is { IsDated: true } ? best.Lifespan : reading.Lifespan ?? best.Lifespan;
            // a placed qualified name keeps its qualifier as the label ("Heaton, Bradford"), which is also how the store stage tells it from namesakes later
            var label = reading.Qualifier is not null && group.Best.QualifierAgrees == true ? reading.Label : best.Label ?? reading.Text;
            if (cls == EntityClass.Person) label = DatedHeading(label, external.Select(c => c.Label));
            // but a name placed by a nearby town is labelled by where the record says it is, not by the post town: "Donington (Lincolnshire,
            // England)", not "Donington, Spalding", which no later "Donington, Lincolnshire" would agree with (the owner's desk, 2026-11-14)
            if (group.Members.FirstOrDefault(m => !m.Veto && m.Reason.Contains("qualifier places it (near ", StringComparison.Ordinal))?.Candidate is { Label: { } placedLabel, Placement: { } placedChain })
                label = $"{placedLabel} ({string.Join(", ", placedChain.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).Take(2))})";
            entity = await store.AddEntityAsync(dataset, new NewEntity(cls, label, labels, lifespan, reading.Nationalities, reading.Roles, EntityStatus.Aligned, RunId: runId), scheme, ct);
        }
        var present = entity.Equivalents.Select(q => q.Uri).ToHashSet(StringComparer.Ordinal);
        foreach (var c in external)
        {
            if (present.Add(c.Uri)) await store.AddEquivalentAsync(entity.Id, new Equivalent(c.Uri, c.Source, method, group.Score, now, RunId: runId), ct);
            foreach (var same in c.SameAs)
                if (!scheme.Owns(same) && present.Add(same)) await store.AddEquivalentAsync(entity.Id, new Equivalent(same, AuthorityUris.SourceOf(same), method, group.Score, now, RunId: runId), ct);
        }
        return (await store.GetEntityAsync(entity.Id, ct))!;
    }

    /// <summary>
    /// A person's label with dates where the records it is made from have such a heading: ULAN's bare "Adam, Robert" beside the Library
    /// of Congress's "Adam, Robert, 1948-" for the same man takes the dated one, so that the entity is told from "Adam, Robert, 1728-1792"
    /// by its name (the owner's desk, 2026-11-27; the desk run of 2026-11-25 met "Scott, Samuel", "White, John"). Only a heading that is
    /// the same name with dates after it; a label that has a year already is left.
    /// </summary>
    /// <summary>
    /// A person's name as the catalogue writes it, surname first, where the record chosen gives the same words in natural order: Wikidata's
    /// "Richard Quick" for the string "Quick, Richard" is labelled "Quick, Richard", beside the inverted headings every other source
    /// gives (the owner's desk, 2026-11-27; the desk run of 2026-11-25 met "Charles Lamb"). Only the same words, neither more nor fewer.
    /// </summary>
    public static string InCatalogueOrder(string label, string asRead)
    {
        if (label.Contains(',') || !asRead.Contains(',')) return label;
        static string[] Words(string x) => x.Split([' ', ','], StringSplitOptions.RemoveEmptyEntries).Select(w => w.Trim('.').ToLowerInvariant()).Where(w => w.Length > 0).Order(StringComparer.Ordinal).ToArray();
        return Words(label).SequenceEqual(Words(asRead)) ? asRead.Trim() : label;
    }

    public static string DatedHeading(string label, IEnumerable<string?> others)
    {
        if (label.Any(char.IsDigit)) return label;
        return others.OfType<string>().Where(o => o.Length > label.Length + 2 && o.StartsWith(label + ", ", StringComparison.OrdinalIgnoreCase)
            && System.Text.RegularExpressions.Regex.IsMatch(o[(label.Length + 2)..], @"^[^,]*\d{4}")).OrderBy(o => o.Length).FirstOrDefault() ?? label;
    }

    /// <summary>The entity for a URI: one of ours (resolved, or created under that identifier), or the entity that already has the authority URI as an equivalent, or a new confirmed entity built from the cached authority record with that URI as its equivalent. The review desk and overrides use this.</summary>
    public Task<Entity> EntityForUriAsync(string dataset, string uri, StringReading reading, string? runId = null, CancellationToken ct = default) => EntityForTargetAsync(dataset, uri, reading, runId, ct);

    private async Task<Entity> EntityForTargetAsync(string dataset, string target, StringReading reading, string? runId, CancellationToken ct)
    {
        if (scheme.Owns(target))
        {
            if (await store.ResolveEntityAsync(target, ct) is { } own) return own;
            var cls = scheme.ClassOf(target) ?? reading.Classes[0];
            return await store.AddEntityAsync(dataset, new NewEntity(cls, reading.Text, [reading.Text], reading.Lifespan, reading.Nationalities, reading.Roles, EntityStatus.Confirmed, Id: target, RunId: runId), scheme, ct);
        }
        await using var _ = await store.LockAsync(dataset + "|" + target, ct);
        if ((await store.FindEntitiesByEquivalentAsync(target, ct)).FirstOrDefault(e => e.Dataset == dataset && e.MergedInto is null) is { } existing) return existing;
        var record = await store.GetAuthorityAsync(target, ct);
        var recordClass = record is not null && Enum.TryParse<EntityClass>(record.Type, true, out var rc) ? rc : reading.Classes[0];
        var labels = (record is null ? [] : record.Labels).Append(reading.Text).Distinct(StringComparer.Ordinal).ToList();
        var newLabel = record?.Label ?? reading.Text;
        if (recordClass == EntityClass.Person && record is not null)
        {
            var linked = new List<string?>();
            foreach (var same in record.SameAs.Take(12)) linked.Add((await store.GetAuthorityAsync(same, ct))?.Label);
            newLabel = InCatalogueOrder(DatedHeading(newLabel, linked), reading.Text);
        }
        var entity = await store.AddEntityAsync(dataset, new NewEntity(recordClass, newLabel, labels, record?.Lifespan ?? reading.Lifespan, reading.Nationalities, reading.Roles, EntityStatus.Confirmed, RunId: runId), scheme, ct);
        var now = DateTimeOffset.UtcNow;
        await store.AddEquivalentAsync(entity.Id, new Equivalent(target, AuthorityUris.SourceOf(target), DecisionMethod.Override, 1.0, now, RunId: runId), ct);
        // the record's own links come along, as a vote's would
        foreach (var same in record?.SameAs ?? [])
            if (!scheme.Owns(same) && same != target) await store.AddEquivalentAsync(entity.Id, new Equivalent(same, AuthorityUris.SourceOf(same), DecisionMethod.Override, 1.0, now, RunId: runId), ct);
        return (await store.GetEntityAsync(entity.Id, ct))!;
    }

    /// <summary>The provisional entity for a queued or minted string, under the earlier pipeline's identifier for the string when it had one (<see cref="OwnEntityAsync"/>).</summary>
    private Task<Entity> MintAsync(string dataset, StringReading reading, string? runId, CancellationToken ct) =>
        OwnEntityAsync(dataset, reading, new NewEntity(reading.Classes[0], reading.Label, [reading.String.Raw], reading.Lifespan, reading.Nationalities, reading.Roles, EntityStatus.Provisional, RunId: runId), ct);

    // ---- evidence and parsers ----------------------------------------------------------------------------------

    private static readonly JsonSerializerOptions EvidenceJson = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull };

    /// <summary>
    /// The groups the evidence shows: the first five, every live group at the top score and every group holding a project entity, twelve at
    /// most (a tie of six namesakes had shown five and left the sixth, and the entity that stopped prominence, to be guessed at: finding 92,
    /// 2026-10-24); and a group holding a project entity is never among those the twelve cut ("Fleming"'s twelve namesakes at 1.00 filled the
    /// cap and hid the thirteenth, the project's own Robert Fleming Holdings at 0.90, the lookalike that had stopped the outvoted policy; run
    /// v6gjx5, 2026-11-05). The reason a string was queued is in its evidence.
    /// </summary>
    private static List<CandidateGroup> Shown(IReadOnlyList<CandidateGroup> groups)
    {
        var kept = groups.Where((g, i) => i < 5 || (!g.Vetoed && g.Score >= groups[0].Score - 0.001) || Stays(g)).ToList();
        if (kept.Count <= 12) return kept;
        var room = Math.Max(0, 12 - kept.Count(Stays));
        var taken = 0;
        return kept.Where(g => Stays(g) || taken++ < room).ToList();
        // nor is a candidate whose own source cites a record of the string: among twenty-seven "Jenkins, David" level at 1.00 the one
        // whose source reads "Mound Stand, Lord's Cricket Ground, c1991: t.p." was one of the fifteen left off the card of the author
        // of that book (the owner, 2026-12-12, who found him by a web search)
        static bool Stays(CandidateGroup g) => g.Members.Any(m => m.Candidate.EntityId is not null || (!m.Veto && m.CitesRecord is not null));
    }

    public static string Evidence(string stage, StringReading reading, IReadOnlyList<CandidateGroup> groups, object? extra) =>
        JsonSerializer.Serialize(new
        {
            stage,
            reading = new { reading.Text, reading.Key, reading.Qualifier, qualifierFrom = reading.QualifierFrom, classes = reading.Classes.Select(c => c.ToString()), lifespan = reading.Lifespan?.Text, nationalities = reading.Nationalities.Count == 0 ? null : reading.Nationalities, roles = reading.Roles.Count == 0 ? null : reading.Roles },
            // how many groups level with the first are not on the card, so the desk can say so and not seem to show them all
            hidden = groups.Count(g => !g.Vetoed && groups.Count > 0 && g.Score >= groups[0].Score - 0.001) - Shown(groups).Count(g => !g.Vetoed && g.Score >= groups[0].Score - 0.001),
            groups = Shown(groups).Select(g => new
            {
                g.Score, g.Sources, vetoed = g.Vetoed ? true : (bool?)null,
                members = g.Members.Take(8).Select(m => new { m.Candidate.Uri, m.Candidate.Source, m.Candidate.Label, m.Candidate.Stage, m.Score, veto = m.Veto ? true : (bool?)null, setAside = m.SetAside ? true : (bool?)null, m.Reason }),
            }),
            extra,
        }, EvidenceJson);

    private AgentStringParser? ParserFor(string? profileName)
    {
        if (profileName is null) return null;
        if (_parsers.TryGetValue(profileName, out var p)) return p;
        var profile = AgentProfileCatalog.BuiltIn.TryGet(profileName, out var found) ? found : AgentProfile.Default;
        return _parsers[profileName] = new AgentStringParser(profile, datesProfiles);
    }
}
