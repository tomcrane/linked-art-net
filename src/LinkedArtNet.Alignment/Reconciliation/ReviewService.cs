using System.Text.Json;
using System.Text.Json.Serialization;
using LinkedArtNet.Alignment.Store;

namespace LinkedArtNet.Alignment.Reconciliation;

/// <summary>The evidence a decision carried, read back for the desk.</summary>
/// <param name="Hidden">Groups level with the first that the card does not carry (it keeps twelve): the desk says so.</param>
public sealed record EvidenceView(string? Stage, EvidenceReading? Reading, List<EvidenceGroup> Groups, JsonElement? Extra, int Hidden = 0);
public sealed record EvidenceReading(string? Text, string? Key, List<string>? Classes, string? Lifespan, List<string>? Nationalities, List<string>? Roles, string? Qualifier = null, string? QualifierFrom = null);
public sealed record EvidenceGroup(double Score, List<string> Sources, List<EvidenceMember> Members);
public sealed record EvidenceMember(string Uri, string Source, string? Label, string? Stage, double Score, bool? Veto, string? Reason, bool? SetAside = null)
{
    public bool IsStore => Stage == "store";
}

/// <summary>
/// What the desk says of one of the project's own entities on a card, so that it can be judged without opening its page (the owner,
/// 2026-11-06, at "Chris Beetles Ltd": two aligned entities and two placeholders of the name in one group, and nothing on the cards
/// but "store"): the entity itself, with its class and status, the strings that resolve to it, and the catalogue records behind the
/// most frequent of them.
/// </summary>
/// <param name="Placement">Where the entity is, read from the LoC heading it holds ("Ala." from "Birmingham (Ala.)") or its TGN record's parents, so that namesake project entities on one page can be told apart (the owner, 2026-11-07, at "Birmingham" in keywords:sub: both buttons "Same as Birmingham"); null when its own label already says, or nothing does.</param>
public sealed record EntityFacts(Entity Entity, IReadOnlyList<DecidedString> Strings, IReadOnlyList<StringExample> Examples, string? Placement = null, Authorities.Placed? Coordinates = null)
{
    /// <summary>The fields the strings came from, the most frequent first.</summary>
    public IReadOnlyList<string> Contexts => Strings.GroupBy(s => s.String.Context, StringComparer.Ordinal).OrderByDescending(g => g.Sum(x => x.String.Occurrences)).Select(g => g.Key).ToList();
    /// <summary>A placeholder: minted for a string and awaiting review, with no authority behind it.</summary>
    public bool IsPlaceholder => Entity.Status == EntityStatus.Provisional && Entity.Equivalents.Count == 0;
}

/// <summary>
/// What accepting the ticked cards together will do when two or more of the project's own entities are among them (the owner, 2026-11-06,
/// at "Chris Beetles Ltd": the firm's two entities, each aligned to a different authority, in one group): the others merge into the
/// survivor, their strings and identifiers following; the records among the ticked not yet held become the survivor's identifiers; the
/// string is decided onto it. The desk shows this and asks before it is done, since a merge is not undone by Undo.
/// </summary>
public sealed record TogetherPlan(Entity Survivor, IReadOnlyList<Entity> Merging, IReadOnlyList<Entity> Ours, IReadOnlyList<string> Identifiers);

/// <summary>A string's records for the desk: how many there are, the field they are grouped by, the largest groups, and the whole value whose records these are when the string has none of its own.</summary>
public sealed record StringRecords(int Count, string By, IReadOnlyList<RecordGroup> Groups, SourceString? Via, RecordProfile? Profile = null)
{
    /// <summary>What is known of where each group's publisher is, by the group's value; empty unless a place is grouped by its publisher.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<FieldHint>> Hints { get; init; } = new Dictionary<string, IReadOnlyList<FieldHint>>();
}

/// <summary>
/// A hint from a record's other field about what a string means (the owner, 2026-11-15, at "Cambridge": the publisher being Cambridge
/// University Press). <paramref name="From"/> is where the knowledge comes from: "table" (the shipped publisher-places.json), "records"
/// (the same publisher's other imprints in this project, where the place is qualified) or "entity" (the project's entity for the
/// publisher). <paramref name="Place"/> is null when the source has nothing to say and only <paramref name="Text"/> explains.
/// </summary>
public sealed record FieldHint(string From, string? Place, string Text, string? Uri = null, string? EntityId = null);

/// <summary>One item on the review desk: the string, its current decision and evidence, the entity it points at, notes, the records behind the candidates, the project's own entities among the candidates with their facts, and the catalogue records the string was seen in.</summary>
/// <param name="LookedAgain">Set when the evidence shown is a fresh evaluation under today's rules, not the decision's own: what the string would be decided as now ("queued", "accepted", ...). The stored decision is unchanged.</param>
/// <param name="Siblings">The other queued strings under this string's name (its own key, its reading's keys, its entity's labels), in list order: the desk finishes a name before it leaves it (the owner, 2026-11-06, after the first merge at "Chris Beetles Ltd").</param>
/// <param name="Holders">By a record's URI on a card, the project entity that holds that record now and was not a member when the evidence was written (an identifier added by hand since, or a later run's acceptance), so the card can offer it (the owner, 2026-11-07: "does adding the identifier take effect in the desk?").</param>
public sealed record ReviewItem(SourceString String, Decision Decision, EvidenceView Evidence, Entity? Entity, IReadOnlyList<Note> Notes, IReadOnlyDictionary<string, AuthorityRecord> Records, IReadOnlyList<StringExample> Examples, IReadOnlyDictionary<string, EntityFacts> Entities, IReadOnlyList<DecidedString> Siblings, string? LookedAgain = null, IReadOnlyDictionary<string, EntityFacts>? Holders = null, DateTimeOffset? SkippedAt = null, IReadOnlyDictionary<string, Authorities.Placed>? Placed = null)
{
    public bool IsQueued => Decision.Method == DecisionMethod.Queued;
    /// <summary>When looked at again and the rules would now decide it: the records and entities they would take, and by which rule. Empty otherwise.</summary>
    public IReadOnlyList<string> WouldTake { get; init; } = [];
    public string? WouldBy { get; init; }
}

/// <summary>
/// The desk's actions (design doc 12, section 5), so they are tested without a browser and the workbench pages stay
/// thin. Every action writes a decision with method <see cref="DecisionMethod.Human"/> (or override) carrying what
/// was chosen and why; the earlier decision is invalidated, never deleted, so <see cref="UndoAsync"/> restores it.
/// A provisional entity a queued string pointed at is left in place when the string is re-pointed; an orphaned
/// provisional entity is harmless and a later housekeeping job removes them.
/// </summary>
public sealed class ReviewService(IAlignmentStore store, IdentifierScheme scheme, Reconciler reconciler)
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    public static string StringTarget(long stringId) => "string:" + stringId;

    // ---- reading the queue ---------------------------------------------------------------------------------------

    public async Task<IReadOnlyList<ContextMethodCount>> QueueCountsAsync(string dataset, string method = DecisionMethod.Queued, CancellationToken ct = default) =>
        DeskLists.IsList(method) ? await store.QueueCountsAmongAsync(dataset, await DeskLists.IdsAsync(store, dataset, method, s => reconciler.Read(s).Text, ct), ct, DeskLists.MethodOf(method)) : await store.QueueCountsAsync(dataset, method, ct);

    /// <summary>The next item after a string id in the filtered queue, or null at the end.</summary>
    public async Task<ReviewItem?> NextAsync(string dataset, string method = DecisionMethod.Queued, string? context = null, long afterStringId = 0, CancellationToken ct = default)
    {
        // a list of the desk that is not one method (DeskLists): the waiting strings whose name the project already has, or whose
        // works' records name someone who may be the person
        var next = DeskLists.IsList(method)
            ? await store.NextForDeskAmongAsync(dataset, await DeskLists.IdsAsync(store, dataset, method, s => reconciler.Read(s).Text, ct), context, afterStringId, ct, DeskLists.InGivenOrder(method), DeskLists.MethodOf(method))
            : await store.NextForDeskAsync(dataset, method, context, afterStringId, ct);
        return next is null ? null : await LoadAsync(next, ct);
    }

    /// <summary>The reviewer skips the string: it goes to the back of the desk's order, in this session and the next (the owner, 2026-11-07).</summary>
    public async Task SkipAsync(string dataset, long stringId, CancellationToken ct = default)
    {
        await OwnAsync(dataset, stringId, ct);
        await store.SkipAsync(stringId, ct);
    }

    // ---- ways out of a card that cannot be decided as it stands (the owner, 2026-11-23: "I want to fix this but can't, or don't know
    // how to"; "a clear path out of such scenarios - what the user should do about it"). Each leaves a record that a list shows.

    /// <summary>How the note begins that sets a string aside because its records mean different things by it.</summary>
    public const string SetAsideMixed = "Set aside: different things in different records";
    /// <summary>How the note begins that sets a string aside with a question for someone who knows.</summary>
    public const string SetAsideQuestion = "Set aside with a question: ";
    /// <summary>How a note on an entity begins that says, from the desk, that the entity is wrong; and the note that says the report was dealt with.</summary>
    public const string EntityReported = "Reported from the desk as wrong: ";
    public const string EntityReportDealt = "Report from the desk dealt with";

    /// <summary>
    /// The record is wrong (a misspelling, two values in one field): a finding is raised on every record the string is in, for the
    /// cataloguers, with what the text should read as its suggestion. The string is not decided by it: the desk then looks for what
    /// it should have said. How many findings were raised.
    /// </summary>
    public async Task<int> RecordWrongAsync(string dataset, long stringId, string reviewer, string kind, string? shouldRead, string? note, CancellationToken ct = default)
    {
        var decided = await OwnAsync(dataset, stringId, ct);
        if (!Finding.DeskKinds.Contains(kind)) throw new ArgumentException("Say what is wrong with the record.");
        shouldRead = string.IsNullOrWhiteSpace(shouldRead) ? null : shouldRead.Trim();
        note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (shouldRead is null && note is null) throw new ArgumentException("Say what the record should read, or what is wrong with it.");
        return await store.RaiseFindingsForStringAsync(stringId, kind, decided.String.Raw, shouldRead, note, reviewer, ct);
    }

    /// <summary>The string is set aside with its reason as a note: out of the desk's lists and their counts (the store reads the note), and onto the list of what is set aside.</summary>
    public async Task SetAsideAsync(string dataset, long stringId, string reviewer, bool mixed, string? text, CancellationToken ct = default)
    {
        await OwnAsync(dataset, stringId, ct);
        text = string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        if (!mixed && text is null) throw new ArgumentException("Write the question first: what would someone need to know to decide it?");
        await store.AddNoteAsync(dataset, StringTarget(stringId), reviewer, mixed ? SetAsideMixed + (text is null ? "." : ": " + text) : SetAsideQuestion + text, ct);
        await store.SkipAsync(stringId, ct);
    }

    /// <summary>An entity of the project is wrong, seen from a card: a note on the entity that says so and names the string, for the list of what is set aside.</summary>
    public async Task<Entity> ReportEntityAsync(string dataset, long stringId, string entityId, string reviewer, string? text, CancellationToken ct = default)
    {
        var decided = await OwnAsync(dataset, stringId, ct);
        var entity = await store.ResolveEntityAsync(entityId, ct) ?? throw new KeyNotFoundException($"No entity {entityId}.");
        if (entity.Dataset != dataset) throw new InvalidOperationException("The entity belongs to another project.");
        if (string.IsNullOrWhiteSpace(text)) throw new ArgumentException("Say what is wrong with the entity.");
        await store.AddNoteAsync(dataset, entity.Id, reviewer, $"{EntityReported}{text.Trim()} (seen at the card of \"{decided.String.Raw}\", string {stringId})", ct);
        return entity;
    }

    /// <summary>
    /// One identifier of a project entity on the card is another thing's: taken off the entity, which keeps its strings and its other
    /// identifiers, with a note saying where it was seen (the second usability run, 2026-12-13: an entity held a library's writer on art
    /// and a list of artists' designer of the same name, and the card had no way to say that half of it was wrong). Not the entity's
    /// only identifier: an entity that is wholly wrong is reported (<see cref="ReportEntityAsync"/>).
    /// </summary>
    public async Task<Entity> TakeIdentifierOffAsync(string dataset, long stringId, string entityId, string uri, string reviewer, CancellationToken ct = default)
    {
        var decided = await OwnAsync(dataset, stringId, ct);
        var entity = await store.ResolveEntityAsync(entityId, ct) ?? throw new KeyNotFoundException($"No entity {entityId}.");
        if (entity.Dataset != dataset) throw new InvalidOperationException("The entity belongs to another project.");
        if (entity.Equivalents.FirstOrDefault(q => q.Uri == uri) is not { } held) throw new InvalidOperationException("The entity does not hold that identifier any more.");
        if (entity.Equivalents.Count < 2) throw new InvalidOperationException("It is the entity's only identifier: report the entity as wrong instead.");
        if (await store.RemoveEquivalentAsync(entity.Id, uri, ct))
            await store.AddNoteAsync(dataset, entity.Id, reviewer, $"Identifier removed at the desk as another thing's: {uri} ({held.Source}) (seen at the card of \"{decided.String.Raw}\", string {stringId}).", ct);
        return (await store.GetEntityAsync(entity.Id, ct))!;
    }

    /// <summary>The entities reported wrong from the desk and not yet dealt with, each with the report.</summary>
    public async Task<IReadOnlyList<(Entity Entity, string Report)>> ReportedEntitiesAsync(string dataset, CancellationToken ct = default)
    {
        var list = new List<(Entity, string)>();
        foreach (var (target, text) in await store.NotedAsync(dataset, [EntityReported, EntityReportDealt], ct))
            if (text.StartsWith(EntityReported, StringComparison.Ordinal) && await store.GetEntityAsync(target, ct) is { MergedInto: null } e) list.Add((e, text[EntityReported.Length..]));
        return list.OrderBy(x => x.Item1.Label, StringComparer.OrdinalIgnoreCase).ToList();
    }

    // ---- a decision for some of a string's records (design doc 12 section 14.3; the owner's go, 2026-11-23)

    /// <summary>
    /// The records ticked on a card are decided, and the string is not: each gets a decision of its own for this string, which wins for
    /// that record. A selector is <c>rec|system|record</c> for one record, or <c>by|field|value</c> for every record of the string
    /// whose field says that (a group as the desk shows it). The target is a record's URI or an entity of the project, as for Accept.
    /// When every record of the string has its own decision, the string itself is decided "by record", with no entity, and leaves
    /// the queue.
    /// </summary>
    /// <returns>The entity, how many records were decided, and whether every record of the string now has a decision of its own.</returns>
    public async Task<(Entity Entity, int Records, bool All)> DecideRecordsAsync(string dataset, long stringId, IReadOnlyList<string> selectors, string target, string reviewer, string? note = null, CancellationToken ct = default)
    {
        var decided = await OwnAsync(dataset, stringId, ct);
        var all = await store.RecordsOfStringAsync(stringId, null, null, ct);
        var chosen = new List<(string System, string RecordId, string Field)>();
        foreach (var selector in selectors.Distinct(StringComparer.Ordinal))
        {
            var parts = selector.Split('|', 3);
            if (parts is ["rec", var system, var record]) chosen.AddRange(all.Where(o => o.System == system && o.RecordId == record));
            else if (parts is ["by", var field, var value]) chosen.AddRange(await store.RecordsOfStringAsync(stringId, field, value, ct));
        }
        chosen = chosen.Distinct().ToList();
        if (chosen.Count == 0) throw new InvalidOperationException("Tick the records to decide: none of those ticked is a record of this string.");
        await EnsureTargetAsync(dataset, decided, target, ct);
        var reading = reconciler.Read(decided.String);
        var entity = await reconciler.EntityForUriAsync(dataset, target, reading, null, ct);
        foreach (var o in chosen)
            await store.PutRecordDecisionAsync(dataset, o.System, o.RecordId, o.Field, decided.String.Normalised, entity.Id, DecisionMethod.Human, Evidence("by-record", reading, new { target, entity = entity.Id, note }), reviewer, ct);
        var have = (await store.RecordDecisionsForStringAsync(stringId, ct)).Select(d => (d.System, d.RecordId)).ToHashSet();
        var everyOne = all.Count > 0 && all.All(o => have.Contains((o.System, o.RecordId)));
        if (everyOne && decided.Decision.Method is DecisionMethod.Queued or DecisionMethod.Minted)
        {
            await store.DecideAsync(stringId, null, DecisionMethod.ByRecord, Evidence("by-record", reading, new { records = all.Count }), reviewer, ct: ct);
            if (decided.Decision.EntityId is { } was) await store.RemoveProvisionalIfUnreferencedAsync(was, ct, withMerged: true);
        }
        await NoteIfAnyAsync(dataset, stringId, reviewer, note, ct);
        return (entity, chosen.Count, everyOne);
    }

    /// <summary>A record's own decision taken back: the string's decision stands for that record again.</summary>
    public async Task<bool> UndoRecordDecisionAsync(string dataset, long stringId, long recordDecisionId, CancellationToken ct = default)
    {
        await OwnAsync(dataset, stringId, ct);
        return await store.RevertRecordDecisionAsync(dataset, recordDecisionId, ct);
    }

    /// <summary>
    /// Names the project already uses that are one letter from the text ("London" for "Londo", "Guildford" for "Guilford"), the most
    /// used first: a hint for a card whose candidates are of the string as misspelt. Only names of five letters or more, with at
    /// least five records on them.
    /// </summary>
    public async Task<IReadOnlyList<(string Id, string Label, int Records)>> NearSpellingsAsync(string dataset, string text, IReadOnlyCollection<EntityClass> classes, CancellationToken ct = default)
    {
        text = text.Trim();
        if (text.Length < 5 || classes.Count == 0) return [];
        return (await store.LabelsNearAsync(dataset, text, classes, ct)).Where(e => e.Records >= 5 && OneApart(e.Label.ToLowerInvariant(), text.ToLowerInvariant()))
            .OrderByDescending(e => e.Records).Take(2).ToList();
    }

    /// <summary>Whether two texts differ by one letter added, dropped or changed.</summary>
    internal static bool OneApart(string a, string b)
    {
        if (a == b || Math.Abs(a.Length - b.Length) > 1) return false;
        if (a.Length > b.Length) (a, b) = (b, a);
        var i = 0;
        while (i < a.Length && a[i] == b[i]) i++;
        return a.Length == b.Length ? a[(i + 1)..] == b[(i + 1)..] : a[i..] == b[(i + 1)..];
    }

    /// <summary>The skip taken back: the string is in its place by id again.</summary>
    public async Task UnskipAsync(string dataset, long stringId, CancellationToken ct = default)
    {
        await OwnAsync(dataset, stringId, ct);
        await store.UnskipAsync(stringId, ct);
    }

    public async Task<ReviewItem?> GetAsync(long stringId, CancellationToken ct = default)
    {
        var decided = await store.DecidedStringAsync(stringId, ct);
        if (decided is null && await store.GetSourceStringAsync(stringId, ct) is { } undecided)
        {
            // a string with no standing decision (reopened from an entity's page) is reconciled as it is opened, under the rules as they
            // stand, and shown: the page that reopened it sends the reviewer here, and "for the next reconcile" left the desk saying
            // "Nothing waiting for review" (the owner, 2026-11-14, moving "Palais des Beaux-Arts de Lille" off the Tours entity)
            await reconciler.ReconcileOneAsync(undecided.Dataset, undecided, null, ct);
            decided = await store.DecidedStringAsync(stringId, ct);
        }
        return decided is null ? null : await LoadAsync(decided, ct);
    }

    /// <summary>
    /// The string looked at again under the rules as they stand (the desk, 2026-10-26: a decision shows the evidence stored with it, so a
    /// string decided before a rule change, or by hand, never shows what today's rules would offer). Nothing is decided; the item carries
    /// the fresh evidence and what the outcome would be, and the actions act on what is shown.
    /// </summary>
    public async Task<ReviewItem> LookAgainAsync(string dataset, long stringId, CancellationToken ct = default)
    {
        var decided = await OwnAsync(dataset, stringId, ct);
        var evaluation = await reconciler.EvaluateAsync(dataset, decided.String, includeStore: true, ct);
        var fresh = ParseEvidence(Reconciler.Evidence(evaluation.Outcome.ToString().ToLowerInvariant(), evaluation.Reading, evaluation.Groups, null));
        var item = await LoadAsync(decided, ct, fresh, evaluation.Outcome.ToString().ToLowerInvariant());
        // WHICH candidate the rules would take is said with the outcome (the owner, 2026-12-14, at "Southampton": "it would be accepted",
        // and the card's first candidate was not the one)
        return evaluation.Outcome is Outcome.Accepted or Outcome.MatchedStore or Outcome.Overridden ? item with { WouldTake = evaluation.TargetUris, WouldBy = evaluation.AcceptedMethod } : item;
    }

    private async Task<ReviewItem> LoadAsync(DecidedString decided, CancellationToken ct, EvidenceView? fresh = null, string? lookedAgain = null)
    {
        var evidence = fresh ?? ParseEvidence(decided.Decision.EvidenceJson);
        // a person's decision keeps what they did, not the card they did it on: the candidates it was chosen from are those of the
        // decision it replaced (found 2026-12-11: every one of pmc-2026's 975 person-decided cards said "below is the card as it was
        // decided" above no candidates at all)
        if (fresh is null && evidence.Groups.Count == 0 && decided.Decision.Supersedes is not null && decided.Decision.Method is not (DecisionMethod.Queued or DecisionMethod.Minted)
            && await store.CandidatesBehindAsync(decided.Decision.Id, ct) is { } behindJson && ParseEvidence(behindJson) is { Groups.Count: > 0 } behind)
            evidence = evidence with { Groups = behind.Groups, Hidden = behind.Hidden };
        var entity = decided.Decision.EntityId is null ? null : await store.ResolveEntityAsync(decided.Decision.EntityId, ct);
        var notes = await store.NotesAsync(decided.String.Dataset, StringTarget(decided.String.Id), ct);
        var records = new Dictionary<string, AuthorityRecord>(StringComparer.Ordinal);
        foreach (var uri in evidence.Groups.SelectMany(g => g.Members).Where(m => !m.IsStore).Select(m => m.Uri).Distinct(StringComparer.Ordinal).Take(40))
            if (await store.GetAuthorityAsync(uri, ct) is { } record) records[uri] = record;
        var entities = new Dictionary<string, EntityFacts>(StringComparer.Ordinal);
        foreach (var uri in evidence.Groups.SelectMany(g => g.Members).Where(m => m.IsStore || scheme.Owns(m.Uri)).Select(m => m.Uri).Distinct(StringComparer.Ordinal).Take(12))
            if (await FactsAsync(uri, ct) is { } facts) entities[uri] = facts;
        // the records the card's project entities hold, so an identifier on the desk can say what it is ("wikidata's Q3403624
        // (Dagenham: Parliamentary constituency ...)") and not stand as a number (the owner, 2026-11-13, at the two Dagenhams)
        foreach (var uri in entities.Values.SelectMany(f => f.Entity.Equivalents).Select(q => q.Uri).Distinct(StringComparer.Ordinal).Where(u => !records.ContainsKey(u)).Take(60))
            if (await store.GetAuthorityAsync(uri, ct) is { } held) records[uri] = held;
        // the project entity that holds a card's record now and is not on the card: the stored evidence is the run's, and an identifier
        // added by hand since reaches the desk through this lookup rather than "Look again" (the owner, 2026-11-07, at Arthur Ackermann & Son)
        var holders = new Dictionary<string, EntityFacts>(StringComparer.Ordinal);
        foreach (var uri in records.Keys)
            foreach (var h in await store.FindEntitiesByEquivalentAsync(uri, ct))
            {
                if (h.Dataset != decided.String.Dataset || h.MergedInto is not null || h.Id == entity?.Id || entities.Values.Any(f => f.Entity.Id == h.Id)) continue;
                if (await FactsAsync(h.Id, ct) is { } facts) { holders[uri] = facts; break; }
            }
        // where each candidate is, for the map: the record's own coordinates or its TGN parent's, a project entity's through its records
        var placed = new Dictionary<string, Authorities.Placed>(StringComparer.Ordinal);
        foreach (var (uri, record) in records)
            if (await Authorities.Coordinates.ResolveAsync(store, record, ct) is { } p) placed[uri] = p;
            else if (record.Type == "Place" && Authorities.Coordinates.Borrow(Qualified.PlacementOf(null, record.Labels.Append(record.Label)), record.Label, records.Values) is { } borrowed) placed[uri] = borrowed;
        foreach (var (uri, facts) in entities)
            if (facts.Coordinates is { } p) placed[uri] = p;
            else if (Authorities.Coordinates.Borrow(facts.Placement, facts.Entity.Label, records.Values) is { } borrowed) placed[uri] = borrowed;
        // a place still nowhere, though something says where it is, is looked for in the gazetteer itself, beyond the card's own records
        // (the owner's second of five, 2026-11-23: "Chatham (Kent)", the project's entity with a library's heading, was the one candidate
        // not on its map, the gazetteer's Chatham in Kent not being among the card's twelve). A few a card, a hollow marker each
        var wanting = entities.Where(kv => !placed.ContainsKey(kv.Key) && kv.Value.Entity.Class == EntityClass.Place).Select(kv => (Uri: kv.Key, kv.Value.Entity.Label, kv.Value.Placement))
            .Concat(records.Where(kv => !placed.ContainsKey(kv.Key) && kv.Value.Type == "Place").Select(kv => (Uri: kv.Key, kv.Value.Label, Placement: Qualified.PlacementOf(null, kv.Value.Labels.Append(kv.Value.Label)))))
            .Where(x => !string.IsNullOrWhiteSpace(x.Placement)).Take(6).ToList();
        foreach (var (uri, label, placement) in wanting)
            if (await BorrowFromGazetteerAsync(label, placement, ct) is { } far) placed[uri] = far;
        return new ReviewItem(decided.String, decided.Decision, evidence, entity, notes, records, await ExamplesForAsync(decided.String.Id, ct), entities, await SiblingsAsync(decided.String, entity, ct), lookedAgain, holders, await store.SkippedAtAsync(decided.String.Id, ct), placed);
    }

    /// <summary>
    /// The other queued strings under a string's name, in list order, so that the desk finishes a name before it leaves it (the owner,
    /// 2026-11-06: after the merge at "Chris Beetles Ltd" the desk moved on while the person placeholder's own "Chris Beetles" and the
    /// other fields' strings of the name were still waiting). The name is the string's own key, its reading's keys and the labels of the
    /// entity it was decided onto, the one just made or chosen when an action has run.
    /// </summary>
    public async Task<IReadOnlyList<DecidedString>> SiblingsAsync(string dataset, long stringId, Entity? entity = null, CancellationToken ct = default)
    {
        var decided = await OwnAsync(dataset, stringId, ct);
        entity ??= decided.Decision.EntityId is null ? null : await store.ResolveEntityAsync(decided.Decision.EntityId, ct);
        return await SiblingsAsync(decided.String, entity, ct);
    }

    /// <summary>The queued strings under an entity's name, for its page: what is still waiting at the desk for it.</summary>
    public async Task<IReadOnlyList<DecidedString>> WaitingForAsync(string dataset, Entity entity, CancellationToken ct = default) =>
        (await store.QueuedByKeysAsync(dataset, LabelKeys(entity, entity.Label).ToList(), 20, ct)).Where(x => x.Decision.EntityId != entity.Id).ToList();

    private async Task<IReadOnlyList<DecidedString>> SiblingsAsync(SourceString s, Entity? entity, CancellationToken ct)
    {
        var keys = new HashSet<string>(StringComparer.Ordinal) { s.Normalised };
        foreach (var k in reconciler.Read(s).Keys) keys.Add(k);
        if (entity is not null) foreach (var k in LabelKeys(entity, reconciler.Read(s).Text)) keys.Add(k);
        return (await store.QueuedByKeysAsync(s.Dataset, keys.ToList(), 20, ct)).Where(x => x.String.Id != s.Id).ToList();
    }

    /// <summary>
    /// The keys an entity is waited under: its label and those of its other labels that are the same name written another way. An
    /// entity gathers the alternative names of the records it holds, and a historical name is not this name: Plymouth's card listed
    /// "Sutton" as waiting under it, TGN giving Sutton as the town's old name (seen in the browser, 2026-11-15).
    /// </summary>
    private static IEnumerable<string> LabelKeys(Entity entity, string? name) =>
        entity.Labels.Where(l => name is null || NameMatcher.Score(name, [l]) >= 0.85 || (entity.Label is not null && NameMatcher.Score(entity.Label, [l]) >= 0.85))
            .Append(entity.Label).OfType<string>().Distinct(StringComparer.Ordinal).SelectMany(l => NameMatcher.Keys(l).Append(StringKey.Normalise(l))).Distinct(StringComparer.Ordinal);

    /// <summary>
    /// The strings still waiting at the desk under an entity's name, each with what tells whether it is this entity (the owner,
    /// 2026-11-24, after merging two entities for Sheffield: "three further 'same as' at the desk"; and "the danger there is that one
    /// of the Sheffields is NOT right, and there's enough evidence to know what to do and not include that one"): how many records it
    /// is in, one of them, whether the string carries a qualifier of its own, and where this entity stands among the candidates the
    /// rules found for it (first, lower, or not among them).
    /// </summary>
    public async Task<IReadOnlyList<Waiting>> WaitingUnderAsync(Entity entity, CancellationToken ct = default)
    {
        var keys = LabelKeys(entity, entity.Label).ToList();
        if (keys.Count == 0) return [];
        var own = entity.Equivalents.Select(q => q.Uri).Append(entity.Id).ToHashSet(StringComparer.Ordinal);
        var list = new List<Waiting>();
        foreach (var x in (await store.QueuedByKeysAsync(entity.Dataset, keys, 20, ct)).Where(x => x.Decision.EntityId != entity.Id).Take(12))
        {
            int? rank = null; var groups = 0; string? first = null;
            if (x.Decision.EvidenceJson is { } json)
                try
                {
                    using var doc = System.Text.Json.JsonDocument.Parse(json);
                    if (doc.RootElement.TryGetProperty("groups", out var gs) && gs.ValueKind == System.Text.Json.JsonValueKind.Array)
                        foreach (var g in gs.EnumerateArray())
                        {
                            if (g.TryGetProperty("vetoed", out var v) && v.ValueKind == System.Text.Json.JsonValueKind.True) continue;
                            groups++;
                            if (!g.TryGetProperty("members", out var ms)) continue;
                            if (groups == 1) first = ms.EnumerateArray().Select(m => m.TryGetProperty("label", out var l) ? l.GetString() : null).FirstOrDefault(l => l is not null);
                            if (rank is null && ms.EnumerateArray().Any(m => m.TryGetProperty("uri", out var u) && u.GetString() is { } uri && own.Contains(uri))) rank = groups;
                        }
                }
                catch (System.Text.Json.JsonException) { }
            var examples = await ExamplesForAsync(x.String.Id, ct);
            list.Add(new Waiting(x.String, await store.RecordCountAsync(x.String.Id, ct), examples.FirstOrDefault(), Qualified.Split(x.String.Raw).Qualifier, rank, groups, first));
        }
        return list;
    }

    /// <summary>The facts of one of the project's own entities for its card: the entity (followed through a merge), its strings, and the records behind the most frequent of them, three at most.</summary>
    public async Task<EntityFacts?> FactsAsync(string entityId, CancellationToken ct = default)
    {
        var entity = await store.ResolveEntityAsync(entityId, ct);
        if (entity is null) return null;
        var strings = await store.StringsForEntityAsync(entity.Id, 100, ct);
        var examples = new List<StringExample>();
        foreach (var s in strings.OrderByDescending(x => x.String.Occurrences).Take(4))
        {
            foreach (var x in await ExamplesForAsync(s.String.Id, ct))
                if (examples.All(e => e.RecordId != x.RecordId)) examples.Add(x);
            if (examples.Count >= 3) break;
        }
        return new EntityFacts(entity, strings, examples.Take(3).ToList(), await PlacementAsync(entity, ct), await CoordinatesAsync(entity, ct));
    }

    /// <summary>
    /// Coordinates for a place that has none, from the gazetteer's record of its name: the one whose parents agree with where the place
    /// is said to be ("Chatham" under "Kent"), or, the gazetteer filing it elsewhere (Chatham is under Medway), the one of the name
    /// within 75 km of a place called what the placement says, when there is one such, or one such in the project's home place. Marked
    /// as borrowed (<see cref="Authorities.Placed.Via"/>), so the map draws it hollow and says whose coordinates they are. Null when
    /// nothing fits or more than one does.
    /// </summary>
    public async Task<Authorities.Placed?> BorrowFromGazetteerAsync(string? label, string? placement, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(label) || string.IsNullOrWhiteSpace(placement)) return null;
        var name = Qualified.Split(label).Name;
        var named = await store.FindAuthoritiesByLabelsAsync(NameMatcher.Keys(name), "tgn", nameof(EntityClass.Place), 50, ct);
        if (named.Count == 0) return null;
        if (Authorities.Coordinates.Borrow(placement, label, named) is { } agreed) return agreed;
        var said = placement.Split(',')[0].Trim();
        if (said.Length < 3) return null;
        var anchors = (await store.FindAuthoritiesByLabelsAsync(NameMatcher.Keys(said), "tgn", nameof(EntityClass.Place), 30, ct))
            .Select(r => Authorities.Coordinates.Of(r)).Where(c => c is not null).Select(c => c!.Value).ToList();
        if (anchors.Count == 0) return null;
        var key = StringKey.Normalise(name);
        var near = named.Where(r => r.Label is not null && StringKey.Normalise(r.Label) == key && Authorities.Coordinates.Of(r) is not null)
            .Select(r => (Record: r, At: Authorities.Coordinates.Of(r)!.Value)).Select(x => (x.Record, x.At, Km: anchors.Min(a => Authorities.Coordinates.Kilometres(a, x.At))))
            .Where(x => x.Km <= 75).OrderBy(x => x.Km).ToList();
        if (near.Count > 1 && reconciler.Options.HomePlace is { } home)
            near = near.Where(x => (Authorities.Coordinates.Parents(x.Record) ?? "").Contains(home, StringComparison.OrdinalIgnoreCase)).ToList();
        if (near.Count != 1) return null;
        var parents = Authorities.Coordinates.Parents(near[0].Record);
        var where = parents is null ? "" : " in " + string.Join(", ", parents.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).Take(2));
        return new Authorities.Placed(near[0].At.Lat, near[0].At.Long, Via: $"TGN's {near[0].Record.Label}{where}, {near[0].Km:0} km from {said}");
    }

    /// <summary>Where the entity is, from the first of its TGN, Wikidata or LUX records that places it (Authorities.Coordinates), for the map.</summary>
    private async Task<Authorities.Placed?> CoordinatesAsync(Entity entity, CancellationToken ct)
    {
        Authorities.Placed? approximate = null;
        foreach (var q in entity.Equivalents.Where(q => q.Source is "tgn" or "wikidata" or "lux").OrderBy(q => q.Source == "tgn" ? 0 : 1).Take(4))
            if (await Authorities.Coordinates.ResolveAsync(store, await store.GetAuthorityAsync(q.Uri, ct), ct) is { } p)
            {
                if (!p.Approximate) return p;
                approximate ??= p;
            }
        return approximate;
    }

    /// <summary>Where an entity is, for telling namesakes apart: LoC's parenthetical first ("Ala."), else the first two of its TGN record's parents ("Jefferson, Alabama"); null when the entity's own label carries a qualifier or nothing says.</summary>
    /// <summary>What tells one entity from another of its name in a list to choose from (the owner, 2026-11-15, at the merge search: "Cardiff", and nothing to say which): where it is, if a source places it, and how many strings stand on it.</summary>
    /// <summary>
    /// What one of a person's or a body's own records says it is, for a row that shows the entity by a bare label ("Scott, Samuel",
    /// "George Cuitt", "Boughton, H."): the first of its Getty, Wikidata or Library of Congress records to describe or date it, as
    /// "ulan: British painter, active 1780-1801". Null where the label carries a year already, or nothing says.
    /// </summary>
    public async Task<string?> SaysAsync(Entity entity, CancellationToken ct = default)
    {
        if (entity.Class == EntityClass.Place || (entity.Label?.Any(char.IsDigit) ?? false)) return null;
        foreach (var q in entity.Equivalents.Where(q => q.Source == "ulan").Concat(entity.Equivalents.Where(q => q.Source == "wikidata")).Concat(entity.Equivalents.Where(q => q.Source == "loc")).Take(4))
        {
            if (await store.GetAuthorityAsync(q.Uri, ct) is not { } r) continue;
            string? described = null;
            if (r.DataJson is { } d)
                try { using var doc = System.Text.Json.JsonDocument.Parse(d); if (doc.RootElement.TryGetProperty("description", out var ds) && ds.ValueKind == System.Text.Json.JsonValueKind.String) described = ds.GetString(); }
                catch (System.Text.Json.JsonException) { }
            var dates = r.Lifespan is { IsEmpty: false, Text: { Length: > 0 } text } ? text : null;
            if (described is not null) return $"{q.Source}: {described}" + (dates is not null && !described.Any(char.IsDigit) ? $" ({dates})" : "");
            if (r.Label is { } l && l.Any(char.IsDigit) && l != entity.Label) return $"{q.Source}: {l}";
            if (dates is not null) return $"{q.Source}: {dates}";
        }
        return null;
    }

    public async Task<(string? Placement, int Strings)> ClueAsync(Entity entity, CancellationToken ct = default) =>
        (await PlacementAsync(entity, ct), (await store.StringsForEntityAsync(entity.Id, 200, ct)).Count);

    private async Task<string?> PlacementAsync(Entity entity, CancellationToken ct)
    {
        if (entity.Class != EntityClass.Place || (entity.Label?.Contains('(') ?? false)) return null;
        foreach (var q in entity.Equivalents.Where(q => q.Source == "loc").Concat(entity.Equivalents.Where(q => q.Source == "tgn")).Take(4))
        {
            if (await store.GetAuthorityAsync(q.Uri, ct) is not { } r) continue;
            if (q.Source == "loc" && r.Label is { } l && l.IndexOf('(') is var i and > 0 && l.EndsWith(')')) return l[(i + 1)..^1];
            if (q.Source == "tgn" && r.DataJson is { } d && System.Text.Json.JsonDocument.Parse(d).RootElement.TryGetProperty("parentString", out var p) && p.GetString() is { } ps)
                return string.Join(", ", ps.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).Take(2));
        }
        return null;
    }

    /// <summary>
    /// All the records a string occurs in, for the desk (design doc 12 section 14.6): how many, and grouped by what one of their fields
    /// says, the largest groups first with the first few records of each, so that a string that is two things in two kinds of record is
    /// seen and not chanced upon. A string with no record of its own (a form the 2024 process cleaned) shows those of the whole value
    /// it is part of. <paramref name="by"/> is the field to group by; the manifest's choice for the string's field when null.
    /// </summary>
    public async Task<StringRecords> RecordsForAsync(SourceString s, string? by, ProjectManifest manifest, int groups = 8, int perGroup = 3, CancellationToken ct = default)
    {
        var id = s.Id;
        SourceString? via = null;
        var count = await store.RecordCountAsync(id, ct);
        if (count == 0)
            foreach (var parent in await store.ParentsAsync(id, ct))
                if (await store.RecordCountAsync(parent.Id, ct) is var n and > 0) { id = parent.Id; via = parent; count = n; break; }
        if (count == 0) return new StringRecords(0, "", [], null);
        by = string.IsNullOrWhiteSpace(by) ? manifest.GroupBy(s.Context) : by;
        var found = await store.RecordGroupsAsync(id, by, groups, perGroup, ct);
        var hints = new Dictionary<string, IReadOnlyList<FieldHint>>(StringComparer.Ordinal);
        if (by == "publisher" && reconciler.Read(s).Classes is [EntityClass.Place, ..])
            foreach (var g in found)
                if (g.Value is { } publisher && !publisher.Contains(" · ", StringComparison.Ordinal) && await PublisherHintsAsync(s, publisher, ct) is { Count: > 0 } h) hints[publisher] = h;
        // every record at once, where there are enough of them to have a shape (RecordProfile); the field the string itself is in is left out
        var profile = count < RecordProfile.Least ? null : RecordProfile.Of(await store.RecordsToProfileAsync(id, ct: ct), count, found.SelectMany(g => g.First).Select(x => x.Field).FirstOrDefault() ?? s.Context);
        return new StringRecords(count, by, found, via, profile) { Hints = hints };
    }

    /// <summary>
    /// Where a publisher is, as far as three kinds of knowledge say (plan section 7, Reconciler; the owner, 2026-11-15: "do 1 and 2 and
    /// 3"): the shipped table; the project's own records, where the same publisher's imprint gives the place with a qualifier ("Cambridge
    /// [England]"); and the project's entity for the publisher, whose sources do not yet say where a body is (the Wikidata index keeps no
    /// headquarters), so that it is named and nothing more. Hints for the desk: nothing is decided by them.
    /// </summary>
    public async Task<IReadOnlyList<FieldHint>> PublisherHintsAsync(SourceString place, string publisher, CancellationToken ct = default)
    {
        var hints = new List<FieldHint>();
        if (PublisherPlaces.Find(publisher) is { } known)
            hints.Add(new FieldHint("table", known.Place, $"{known.Place}, by the shipped table of publishers ({known.Source ?? "no source given"})", known.Uri));
        // the same publisher's imprints where this place is written with more: "Cambridge [England]", "Cambridge, Mass."
        var bare = reconciler.Read(place).Text;
        var own = place.Raw.Trim().TrimStart('[').TrimEnd(']').Trim();
        var qualified = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var (value, n) in await store.FieldValuesWhereAsync(place.Dataset, "publisher", publisher, "place", 60, ct))
            foreach (var part in value.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                var p = part.Length > 2 && part[0] == '[' && part[^1] == ']' && part.IndexOf(']') == part.Length - 1 ? part[1..^1].Trim() : part;
                // not the card's own value: "Heaton, Bradford" is no evidence of where the publisher of "Heaton, Bradford" is (seen as a user, 2026-11-19)
                if (string.Equals(p, own, StringComparison.OrdinalIgnoreCase)) continue;
                if (p.Length > bare.Length && p.StartsWith(bare, StringComparison.OrdinalIgnoreCase) && !char.IsLetterOrDigit(p[bare.Length]) && p[bare.Length..].Any(char.IsLetter))
                    qualified[p] = qualified.GetValueOrDefault(p) + n;
            }
        if (qualified.Count > 0)
        {
            var ordered = qualified.OrderByDescending(q => q.Value).ThenBy(q => q.Key, StringComparer.Ordinal).ToList();
            hints.Add(new FieldHint("records", ordered[0].Key, "this publisher's other imprints here say " + string.Join(", ", ordered.Take(3).Select(q => $"\"{q.Key}\" ({q.Value} record{(q.Value == 1 ? "" : "s")})"))));
        }
        if (await store.FindSourceStringAsync(place.Dataset, "publisher", publisher, ct) is { } ps && await store.DecisionForAsync(ps.Id, ct) is { EntityId: { } entityId }
            && await store.ResolveEntityAsync(entityId, ct) is { } entity)
            hints.Add(new FieldHint("entity", null, $"the project's entity {entity.Label ?? entity.Id}" + (entity.Equivalents.Count == 0 ? ", not aligned to any source" : $", aligned to {string.Join(", ", entity.Equivalents.Select(q => q.Source).Distinct())}") + ": its sources do not say where it is", EntityId: entity.Id));
        return hints;
    }

    /// <summary>The catalogue records a string was seen in (design doc 12 section 5), up to three; a part string with none of its own (a keyword's head, a place in a list) shows its parents'.</summary>
    public async Task<IReadOnlyList<StringExample>> ExamplesForAsync(long stringId, CancellationToken ct = default)
    {
        var own = await store.ExamplesForAsync(stringId, 3, ct);
        if (own.Count > 0) return own;
        var list = new List<StringExample>();
        foreach (var parent in await store.ParentsAsync(stringId, ct))
        {
            foreach (var e in await store.ExamplesForAsync(parent.Id, 3, ct))
                if (list.All(x => x.RecordId != e.RecordId)) list.Add(e);
            if (list.Count >= 3) break;
        }
        return list.Take(3).ToList();
    }

    public static EvidenceView ParseEvidence(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new EvidenceView(null, null, [], null);
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var stage = root.TryGetProperty("stage", out var st) ? st.GetString() : null;
            var reading = root.TryGetProperty("reading", out var rd) ? rd.Deserialize<EvidenceReading>(Json) : null;
            var groups = root.TryGetProperty("groups", out var gs) ? gs.Deserialize<List<EvidenceGroup>>(Json) ?? [] : [];
            JsonElement? extra = root.TryGetProperty("extra", out var ex) && ex.ValueKind != JsonValueKind.Null ? ex.Clone() : null;
            var hidden = root.TryGetProperty("hidden", out var hd) && hd.ValueKind == JsonValueKind.Number ? Math.Max(0, hd.GetInt32()) : 0;
            return new EvidenceView(stage, reading, groups, extra, hidden);
        }
        catch (JsonException) { return new EvidenceView(null, null, [], null); }
    }

    // ---- searching, for "same as" and "accept another" -----------------------------------------------------------

    public async Task<IReadOnlyList<Entity>> SearchEntitiesAsync(string dataset, string text, int limit = 20, CancellationToken ct = default)
    {
        var found = new Dictionary<string, Entity>(StringComparer.Ordinal);
        foreach (var key in SearchKeys(text))
            foreach (var e in await store.FindEntitiesByLabelAsync(key, dataset, null, ct))
                if (found.Count < limit) found[e.Id] = e;
        // then anything whose labels contain the text, for a single word or a part of a name
        if (found.Count < limit)
            foreach (var e in await store.FindEntitiesByLabelContainingAsync(dataset, StringKey.Normalise(text), limit - found.Count, ct))
                found.TryAdd(e.Id, e);
        return found.Values.ToList();
    }

    /// <summary>
    /// The keys a name typed at the desk is looked up by: the matcher's own, and, where the name has a run of two to four capitals
    /// beside another word, the same with the capitals read as initials ("TS Eliot" as "T S Eliot", "JMW Turner" as "J M W Turner":
    /// the owner at T. S. Eliot's card, 2026-11-27, where "TS Eliot" found nothing and "T.S. Eliot" found him). For a person's search
    /// only: the rules do not read a catalogue's string so.
    /// </summary>
    public static IReadOnlyList<string> SearchKeys(string text)
    {
        var keys = NameMatcher.Keys(text).ToList();
        var words = (text ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length < 2) return keys;
        var spaced = words.Select(w => w.TrimEnd(',') is { Length: >= 2 and <= 4 } caps && caps.All(char.IsAsciiLetterUpper) ? string.Join(' ', caps.ToCharArray()) + (w.EndsWith(',') ? "," : "") : w).ToArray();
        if (!spaced.SequenceEqual(words))
            foreach (var key in NameMatcher.Keys(string.Join(' ', spaced))) if (!keys.Contains(key, StringComparer.Ordinal)) keys.Add(key);
        return keys;
    }

    /// <summary>
    /// The local indexes searched by name. They are keyed by whole names, so "Heaton Bradford" is the name "Heaton" told apart by
    /// "Bradford": the whole text is tried as a name first, then ever shorter names with the words left over required of the record's
    /// heading or of the chain of places it is in (the desk's own notice had long advised "Plymouth Devon", which found nothing: seen
    /// by the assistant as a user, 2026-11-19, at "Heaton, Bradford").
    /// </summary>
    public Task<IReadOnlyList<AuthorityRecord>> SearchIndexesAsync(string text, string? source = null, int limit = 20, CancellationToken ct = default) => SearchIndexesAsync(text, source, null, limit, ct);

    /// <param name="type">Only records of this kind ("Person", "Group", "Place", "Type"); null for any.</param>
    public async Task<IReadOnlyList<AuthorityRecord>> SearchIndexesAsync(string text, string? source, string? type, int limit = 20, CancellationToken ct = default)
    {
        var words = (text ?? "").Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        for (var k = words.Length; k >= 1; k--)
        {
            var telling = words[k..];
            var found = await store.FindAuthoritiesByLabelsAsync(SearchKeys(string.Join(' ', words[..k])), source, type, telling.Length == 0 ? limit : 300, ct);
            // the whole text as a person's name is also looked for with a middle initial, and without one
            if (telling.Length == 0 && (type is null || type == nameof(EntityClass.Person)) && NameMatcher.InitialVariants(string.Join(' ', words)) is { Count: > 0 } initials)
            {
                var withInitial = (await store.FindAuthoritiesByLabelsAsync(initials, source, nameof(EntityClass.Person), limit, ct)).Where(r => found.All(f => f.Uri != r.Uri)).ToList();
                if (withInitial.Count > 0) found = [.. found, .. withInitial.Take(Math.Max(0, limit + 10 - found.Count))];
            }
            // and by its words, wherever a source's labels have been indexed by word: a forename without the surname the catalogue
            // files it under, a fuller forename, a name the heading inverts ("Barrington Hill" for LoC's "Hill, B. J. W. (Barrington
            // Julian Warren)", whom the owner knew on 2026-12-01 from LoC's page of the work and could not give to the desk). After the
            // names found whole, and for a person to read: words in any order find other people too ("Norman, Reid L." for "Norman Reid")
            if (telling.Length == 0 && words.Length >= 2)
            {
                var terms = words.Select(w => w.Trim(',', '.', '(', ')', '[', ']', ';', ':')).Where(w => w.Length > 1).ToList();
                if (terms.Count >= 2)
                    foreach (var src in source is null ? WordIndexed : [source])
                    {
                        if (found.Count >= limit + 15) break;
                        var byWords = (await store.FindAuthoritiesByWordsAsync(terms, src, type, 15, ct: ct)).Where(r => found.All(f => f.Uri != r.Uri)).ToList();
                        if (byWords.Count > 0) found = [.. found, .. byWords.Take(limit + 15 - found.Count)];
                    }
            }
            if (telling.Length > 0) found = found.Where(r => telling.All(w => ((ChainOf(r) ?? "") + " " + (Authorities.RecordSummary.Says(r) ?? "") + " " + r.Label + " " + string.Join(' ', r.Labels)).Contains(w.Trim(',', '(', ')'), StringComparison.OrdinalIgnoreCase))).Take(limit).ToList();
            if (found.Count > 0) return found;
        }
        return [];
    }

    // ---- a surname and initials, for the card's search ------------------------------------------------------------

    private static readonly System.Text.RegularExpressions.Regex SurnameInitials = new(@"^\s*(?<s>\p{L}[\p{L}'\u2019\- ]*?)\s*,\s*(?<i>(?:\p{Lu}\.?[\s\-]*){1,4})$");

    /// <summary>
    /// A name written as a surname and initials ("Bryce, D.", "Pearson, J. L."): the surname and the initials, or null for any
    /// other text. For a person's search only (a usability run, 2026-12-23: nineteen of fifty-five cards were such names, and
    /// "Champneys, B" did not find "Champneys, Basil"); the rules do not read a catalogue's string so.
    /// </summary>
    public static (string Surname, IReadOnlyList<char> Initials)? SurnameAndInitials(string? text)
    {
        if (text is null || SurnameInitials.Match(text.Trim()) is not { Success: true } m) return null;
        var initials = m.Groups["i"].Value.Where(char.IsLetter).Select(char.ToLowerInvariant).ToList();
        return initials.Count == 0 ? null : (m.Groups["s"].Value.Trim(), initials);
    }

    /// <summary>
    /// Whether a heading is a person of the surname whose forenames begin with the initials, in the order given: the first forename
    /// must, and a later one must where the heading has it ("Pearson, John Loughborough" and "Pearson, John" both fit "J. L.";
    /// "Pearson, James" fits "J." and not "J. L." only if it had a second forename beginning otherwise). Inverted headings
    /// ("Champneys, Basil, 1842-1935") and names in their spoken order ("Basil Champneys") are both read.
    /// </summary>
    public static bool FitsInitials(string? heading, string surname, IReadOnlyList<char> initials) => InitialsBorneOut(heading, surname, initials) > 0;

    /// <summary>How many of the initials a heading's forenames bear out, where it fits them (<see cref="FitsInitials"/>); none where it does not. "Pearson, John Loughborough" bears out both of "J. L.", "Pearson, John" one.</summary>
    public static int InitialsBorneOut(string? heading, string surname, IReadOnlyList<char> initials)
    {
        if (string.IsNullOrWhiteSpace(heading) || initials.Count == 0) return 0;
        static List<string> Words(string s) => s.Split([' ', '.', '(', ')', '[', ']', '-'], StringSplitOptions.RemoveEmptyEntries).Where(w => w.All(char.IsLetter)).ToList();
        int Fit(IReadOnlyList<string> forenames)
        {
            // a forename begins with a capital: "Thomson, active 1681" has none
            if (forenames.Count == 0 || !char.IsUpper(forenames[0][0]) || char.ToLowerInvariant(forenames[0][0]) != initials[0]) return 0;
            var borne = 1;
            for (var k = 1; k < initials.Count && k < forenames.Count; k++) { if (char.ToLowerInvariant(forenames[k][0]) != initials[k]) return 0; borne++; }
            return borne;
        }
        var text = heading.Trim();
        var comma = text.IndexOf(',');
        if (comma > 0)
            return !string.Equals(text[..comma].Trim(), surname, StringComparison.OrdinalIgnoreCase) ? 0
                // the forenames end at the next comma (dates, a title) and the fuller form a heading gives in brackets is not read twice
                : Fit(Words(System.Text.RegularExpressions.Regex.Replace(text[(comma + 1)..].Split(',')[0], @"\(.*?\)", " ")));
        var words = Words(text);
        var last = Words(surname);
        return last.Count > 0 && words.Count > last.Count && words.TakeLast(last.Count).SequenceEqual(last, StringComparer.OrdinalIgnoreCase) ? Fit(words.Take(words.Count - last.Count).ToList()) : 0;
    }

    /// <summary>The project's own people of a surname whose forenames begin with the initials. Read-only; for the card's search.</summary>
    public async Task<IReadOnlyList<Entity>> EntitiesByInitialsAsync(string dataset, string surname, IReadOnlyList<char> initials, int limit = 20, CancellationToken ct = default) =>
        (await store.FindEntitiesByLabelContainingAsync(dataset, StringKey.Normalise(surname), 200, ct))
            .Where(e => e.Class == EntityClass.Person && e.MergedInto is null && e.Labels.Append(e.Label ?? "").Any(l => FitsInitials(l, surname, initials)))
            // what a person or a source has settled before a placeholder, and the more initials borne out the sooner
            .OrderBy(e => e.Status == EntityStatus.Provisional ? 1 : 0).ThenByDescending(e => e.Labels.Append(e.Label ?? "").Max(l => InitialsBorneOut(l, surname, initials)))
            .Take(limit).ToList();

    /// <summary>People in the authority indexes of a surname whose forenames begin with the initials: the surname through the indexes of labels by word, the initial as a filter. Read-only; for the card's search.</summary>
    public async Task<IReadOnlyList<AuthorityRecord>> IndexesByInitialsAsync(string surname, IReadOnlyList<char> initials, int limit = 36, CancellationToken ct = default)
    {
        // the three asked at once; of each, a dozen at most: an initial fits many people of a common surname, and a list of
        // seventy-five is no help. Those whose own heading fits come before those a variant name brings
        var asked = await Task.WhenAll(new[] { "loc", "ulan", "wikidata" }.Select(source => store.FindPeopleBySurnameAndInitialAsync(surname, initials[0], source, 200, ct)));
        var found = new List<AuthorityRecord>();
        foreach (var hits in asked)
            found.AddRange(hits.Where(r => r.Labels.Append(r.Label ?? "").Any(l => FitsInitials(l, surname, initials))).Where(r => found.All(f => f.Uri != r.Uri))
                .OrderByDescending(r => InitialsBorneOut(r.Label, surname, initials)).Take(Math.Max(1, limit / 3)));
        return found;
    }

    /// <summary>The sources asked by word when a search names none; one whose labels are not indexed by word answers nothing.</summary>
    private static readonly string[] WordIndexed = ["loc", "ulan", "lcsh", "aat", "tgn", "wikidata"];

    /// <summary>The words a publisher's short name is often written without: "Arno" for Arno Press, "Weiss" for the Weiss Gallery.</summary>
    // "& Co" was among them and is not: "Murray" was offered F.J. Murray Co., C.W. Murray and Co. and B.C. Murray & Co. (seen at the card, 2026-11-19)
    public static readonly IReadOnlyList<string> PublisherWords = ["Press", "Books", "Publishing", "Publications", "Publishers", "Gallery", "Editions"];

    /// <summary>
    /// Bodies in the indexes under a publisher's fuller name: the string with one of <see cref="PublisherWords"/> after it (the owner's
    /// marks on the trial of 2026-11-19: of fourteen right bodies ten were in the index under the fuller name and never offered, Yale
    /// University Press among them). For the card to show as a hint: nothing is scored or decided by it, and a body of the fuller name
    /// may be another body ("Freedom Press" of London and of Topanga).
    /// </summary>
    public async Task<IReadOnlyList<AuthorityRecord>> FullerNamesAsync(string text, int limit = 12, CancellationToken ct = default)
    {
        text = (text ?? "").Trim();
        if (text.Length < 3) return [];
        var names = PublisherWords.Select(w => text + " " + w).Append(text + " University Press").ToList();
        var keys = names.SelectMany(NameMatcher.Keys).Distinct(StringComparer.Ordinal).ToList();
        var found = new List<AuthorityRecord>();
        foreach (var source in new[] { "loc", "wikidata" }) // a source each time: the label indexes are by source
            found.AddRange(await store.FindAuthoritiesByLabelsAsync(keys, source, null, limit, ct));
        return found.Where(r => !string.Equals(r.Type, "Person", StringComparison.OrdinalIgnoreCase) && !string.Equals(r.Type, "Place", StringComparison.OrdinalIgnoreCase))
            .GroupBy(r => r.Uri).Select(g => g.First()).Take(limit).ToList();
    }

    /// <summary>Where an authority record says its place is, the nearest first (TGN's parent string without the continent and the world); null when it says nothing.</summary>
    public static string? ChainOf(AuthorityRecord record)
    {
        if (record.DataJson is null) return null;
        try
        {
            using var doc = JsonDocument.Parse(record.DataJson);
            return doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("parentString", out var p) && p.GetString() is { } chain
                ? string.Join(", ", chain.Split(',').Select(x => x.Trim()).Where(x => x is not ("Europe" or "World" or ""))) : null;
        }
        catch (JsonException) { return null; }
    }

    // ---- actions -------------------------------------------------------------------------------------------------

    /// <summary>The string with its decision, and only if it belongs to the project: a page of another project cannot act on it.</summary>
    private async Task<DecidedString> OwnAsync(string dataset, long stringId, CancellationToken ct)
    {
        var decided = await store.DecidedStringAsync(stringId, ct) ?? throw new KeyNotFoundException($"No decided string {stringId}.");
        if (!string.Equals(decided.String.Dataset, dataset, StringComparison.Ordinal)) throw new InvalidOperationException("The string belongs to another project.");
        return decided;
    }

    /// <summary>A target the reviewer may choose: a candidate in the decision's evidence, an authority record the store holds, or an entity of this project. Anything else is refused rather than minted.</summary>
    private async Task EnsureTargetAsync(string dataset, DecidedString decided, string targetUri, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(targetUri) || !Uri.TryCreate(targetUri, UriKind.Absolute, out _)) throw new InvalidOperationException("The target is not a URI.");
        if (scheme.Owns(targetUri))
        {
            var entity = await store.ResolveEntityAsync(targetUri, ct);
            if (entity is null || entity.Dataset != dataset) throw new InvalidOperationException("The target is not an entity of this project.");
            return;
        }
        if (await store.GetAuthorityAsync(targetUri, ct) is not null) return;
        var evidence = ParseEvidence(decided.Decision.EvidenceJson);
        if (evidence.Groups.Any(g => g.Members.Any(m => m.Uri == targetUri))) return;
        throw new InvalidOperationException("The target is not a candidate, a known authority record or an entity of this project.");
    }

    /// <summary>
    /// The reviewer says several cards are one thing (the desk, 2026-10-26: ULAN's "Cock, Christopher" and LoC's "Cock, Mr. (Christopher)"
    /// in two cards): one entity, made or found for the first target as Accept does it, or for the one entity of ours among the targets,
    /// and every other target an equivalent the reviewer vouched for. Two or more of our entities among them are a merge (the owner,
    /// 2026-11-06, at "Chris Beetles Ltd": the firm's two entities, each aligned to a different authority, in one group with two
    /// placeholders): done here, into the survivor chosen, only when <paramref name="mergeOurs"/> says the reviewer has seen the
    /// <see cref="TogetherPlan"/> and agreed, since a merge is not undone by Undo. With <paramref name="always"/>, the spelling is
    /// overridden to the entity in the string's field as well, as <see cref="OverrideAsync"/> does for one record (the group's own
    /// "Always, in this field", 2026-11-06).
    /// </summary>
    /// <param name="cls">The merged entity's class when the entities merging differ in class and the person chose (the owner, 2026-11-07, at "Ackermann and Son"); null keeps the survivor's.</param>
    public async Task<Entity> AcceptTogetherAsync(string dataset, long stringId, IReadOnlyList<string> targetUris, string reviewer, string? note = null, string? survivorId = null, bool mergeOurs = false, bool always = false, EntityClass? cls = null, CancellationToken ct = default)
    {
        var decided = await OwnAsync(dataset, stringId, ct);
        var targets = Targets(targetUris);
        if (targets.Count == 0) throw new InvalidOperationException("Nothing is ticked.");
        foreach (var t in targets) await EnsureTargetAsync(dataset, decided, t, ct);
        var ours = await OursAsync(dataset, targets, ct);
        var reading = reconciler.Read(decided.String);
        Entity entity; TogetherPlan? plan = null;
        if (ours.Count > 1)
        {
            if (!mergeOurs) throw new InvalidOperationException($"{ours.Count} of the project's own entities are ticked ({string.Join(", ", ours.Select(e => e.Label ?? e.Id))}): the desk shows what merging them will do and asks first.");
            plan = await PlanTogetherAsync(dataset, stringId, targets, survivorId, ct);
            foreach (var loser in plan.Merging)
            {
                var loserStrings = (await store.StringsForEntityAsync(loser.Id, 1000, ct)).Count;
                await MergeSettlement.SettleAsync(store, reconciler, loser, plan.Survivor, reviewer, stringId, ct);
                await store.MergeAsync(loser.Id, plan.Survivor.Id, reviewer, ct);
                await CurationService.MergeNotesAsync(store, dataset, loser, plan.Survivor, loserStrings, reviewer, ct);
            }
            entity = (await store.ResolveEntityAsync(plan.Survivor.Id, ct))!;
            if (cls is { } chosen && chosen != entity.Class)
            {
                await store.UpdateEntityAsync(entity with { Class = chosen }, ct);
                await store.AddNoteAsync(dataset, entity.Id, reviewer, $"Class changed from {entity.Class} to {chosen} at the merge.", ct);
                entity = (await store.GetEntityAsync(entity.Id, ct))!;
            }
        }
        else entity = await reconciler.EntityForUriAsync(dataset, ours.Count == 1 ? ours[0].Id : targets[0], reading, null, ct);
        var now = DateTimeOffset.UtcNow;
        foreach (var t in targets.Where(t => !scheme.Owns(t)))
            if (entity.Equivalents.All(q => q.Uri != t)) await store.AddEquivalentAsync(entity.Id, new Equivalent(t, AuthorityUris.SourceOf(t), DecisionMethod.Human, 1.0, now), ct);
        var folded = await FoldProvisionalAsync(decided, entity, reviewer, ct);
        var merged = plan?.Merging.Select(m => m.Id).ToList();
        if (always)
        {
            // the override this one replaces, in the same scope, is kept in the evidence so an undo can put it back
            var scope = decided.String.Context;
            var previous = await store.OverrideForAsync(dataset, scope, decided.String.Normalised, ct);
            previous = previous is not null && previous.Context == scope ? previous : null;
            await store.PutOverrideAsync(new Override(dataset, scope, decided.String.Normalised, entity.Id, "workbench:" + reviewer, $"\"{decided.String.Raw}\" → {entity.Id}" + (note is null ? "" : $" ({note})")), ct);
            await store.DecideAsync(stringId, entity.Id, DecisionMethod.Override, Evidence("accept-together", reading, new { targets, entity = entity.Id, merged, folded, note, overrideKey = decided.String.Normalised, overrideContext = scope, previousOverride = previous is null ? null : new { previous.Target, previous.Source, previous.Note } }), reviewer, ct: ct);
        }
        else await store.DecideAsync(stringId, entity.Id, DecisionMethod.Human, Evidence("accept-together", reading, new { targets, entity = entity.Id, merged, folded, note }), reviewer, ct: ct);
        await NoteIfAnyAsync(dataset, stringId, reviewer, note, ct);
        return (await store.GetEntityAsync(entity.Id, ct))!;
    }

    /// <summary>
    /// What accepting the ticked together will do, for the desk to show before it is done: the survivor (the one chosen, else the first
    /// with authority behind it, else the first), the entities of ours that merge into it, and the records among the ticked that become
    /// its identifiers (a record a merging entity holds comes across with the merge).
    /// </summary>
    public async Task<TogetherPlan> PlanTogetherAsync(string dataset, long stringId, IReadOnlyList<string> targetUris, string? survivorId = null, CancellationToken ct = default)
    {
        var decided = await OwnAsync(dataset, stringId, ct);
        var targets = Targets(targetUris);
        foreach (var t in targets) await EnsureTargetAsync(dataset, decided, t, ct);
        var ours = await OursAsync(dataset, targets, ct);
        if (ours.Count == 0) throw new InvalidOperationException("None of the ticked cards is one of the project's own entities.");
        var survivor = (survivorId is null ? null : ours.FirstOrDefault(e => e.Id == survivorId))
            ?? ours.FirstOrDefault(e => e.Equivalents.Count > 0 || e.Status != EntityStatus.Provisional) ?? ours[0];
        var merging = ours.Where(e => e.Id != survivor.Id).ToList();
        var identifiers = targets.Where(t => !scheme.Owns(t) && survivor.Equivalents.All(q => q.Uri != t) && merging.All(m => m.Equivalents.All(q => q.Uri != t))).ToList();
        return new TogetherPlan(survivor, merging, ours, identifiers);
    }

    private static List<string> Targets(IReadOnlyList<string> targetUris) => targetUris.Select(t => t.Trim()).Where(t => t.Length > 0).Distinct(StringComparer.Ordinal).ToList();

    /// <summary>The project's own entities among the targets, each followed through a merge and counted once.</summary>
    private async Task<List<Entity>> OursAsync(string dataset, IReadOnlyList<string> targets, CancellationToken ct)
    {
        var ours = new List<Entity>();
        foreach (var t in targets.Where(scheme.Owns))
            if (await store.ResolveEntityAsync(t, ct) is { } e && ours.All(x => x.Id != e.Id)) ours.Add(e);
        // and the project's entities that already hold one of the records ticked: they are ticked with it, said or not. Records
        // accepted together went onto the entity of the FIRST of them and the rest were added to it, so a record another entity
        // held was then held by two (the owner's desk, 2026-12-01: "Hazlitt, Gooden & Fox." accepted with three records, one of
        // them the identifier of the entity he had made for "Hazlitt, Gooden and Fox": a second entity of the firm)
        foreach (var t in targets.Where(t => !scheme.Owns(t)))
            foreach (var holder in await store.FindEntitiesByEquivalentAsync(t, ct))
                if (holder.Dataset == dataset && holder.MergedInto is null && ours.All(x => x.Id != holder.Id)) ours.Add(holder);
        return ours;
    }

    /// <summary>The reviewer says the string is this authority record (a URI from the candidates or a search) or this entity (one of ours).</summary>
    public async Task<Entity> AcceptAsync(string dataset, long stringId, string targetUri, string reviewer, string? note = null, CancellationToken ct = default)
    {
        var decided = await OwnAsync(dataset, stringId, ct);
        await EnsureTargetAsync(dataset, decided, targetUri, ct);
        var reading = reconciler.Read(decided.String);
        var entity = await reconciler.EntityForUriAsync(dataset, targetUri, reading, null, ct);
        var folded = await FoldProvisionalAsync(decided, entity, reviewer, ct);
        await store.DecideAsync(stringId, entity.Id, DecisionMethod.Human, Evidence("accept", reading, new { target = targetUri, entity = entity.Id, note, folded }), reviewer, ct: ct);
        await NoteIfAnyAsync(dataset, stringId, reviewer, note, ct);
        return entity;
    }

    /// <summary>The provisional entity a queued or minted string pointed at merges into the entity the reviewer chose, so nothing is left behind and its other strings follow. An entity with authority behind it is left alone.</summary>
    /// <returns>The placeholder folded, for the decision to keep so that Undo can give it back; null when nothing was folded.</returns>
    private async Task<string?> FoldProvisionalAsync(DecidedString decided, Entity chosen, string reviewer, CancellationToken ct)
    {
        if (decided.Decision.EntityId is null || decided.Decision.EntityId == chosen.Id) return null;
        var current = await store.ResolveEntityAsync(decided.Decision.EntityId, ct);
        if (current is null || current.Id == chosen.Id || current.Status != EntityStatus.Provisional || current.Equivalents.Count > 0) return null;
        try { await store.MergeAsync(current.Id, chosen.Id, reviewer, ct); return current.Id; }
        catch (InvalidOperationException) { return null; /* a chain or project mismatch: the decision still re-points below */ }
    }

    /// <summary>The reviewer says the string is the same as an entity already in the store.</summary>
    public async Task<Entity> SameAsAsync(string dataset, long stringId, string entityId, string reviewer, string? note = null, CancellationToken ct = default)
    {
        var decided = await OwnAsync(dataset, stringId, ct);
        var entity = await store.ResolveEntityAsync(entityId, ct) ?? throw new KeyNotFoundException($"No entity {entityId}.");
        if (entity.Dataset != dataset) throw new InvalidOperationException("The entity belongs to another project.");
        var reading = reconciler.Read(decided.String);
        var folded = await FoldProvisionalAsync(decided, entity, reviewer, ct);
        await store.DecideAsync(stringId, entity.Id, DecisionMethod.Human, Evidence("same-as", reading, new { entity = entity.Id, note, folded }), reviewer, ct: ct);
        await NoteIfAnyAsync(dataset, stringId, reviewer, note, ct);
        return entity;
    }

    /// <summary>The reviewer says none of the candidates is right and the thing is real: the provisional entity becomes a confirmed local authority, renamed if asked.</summary>
    /// <param name="knownAt">A URL the thing is known at (an ArchivesSpace agent, a VIAF cluster), kept as its identifier in one step (the owner, 2026-10-26: Dowell's Ltd at the NLS archive).</param>
    /// <param name="cls">What kind of thing it is, when the reviewer says (the owner, 2026-11-14, keeping the publisher "Osterley Park" and unable to say it is a place): the field's first kind when not given for a new entity, the placeholder's own otherwise. A change of class is noted on the entity.</param>
    public async Task<Entity> KeepLocalAsync(string dataset, long stringId, string reviewer, string? label = null, string? note = null, string? knownAt = null, EntityClass? cls = null, CancellationToken ct = default)
    {
        var decided = await OwnAsync(dataset, stringId, ct);
        var reading = reconciler.Read(decided.String);
        var entity = decided.Decision.EntityId is null ? null : await store.ResolveEntityAsync(decided.Decision.EntityId, ct);
        // "known elsewhere" is checked before anything is changed: a URL refused after the entity had been confirmed and relabelled left
        // the string queued on its own confirmed entity, and the desk came round to it again with nothing new to show (the owner,
        // 2026-11-14, at "Brockley" with Wikidata's page address)
        string? known = null;
        if (!string.IsNullOrWhiteSpace(knownAt))
        {
            known = AuthorityUris.Canonical(knownAt);
            if (!Uri.TryCreate(known, UriKind.Absolute, out _)) throw new InvalidOperationException("\"Known elsewhere\" is not a URL.");
            if (scheme.Owns(known)) throw new InvalidOperationException("\"Known elsewhere\" is one of our own entities: use Same as.");
            foreach (var other in await store.FindEntitiesByEquivalentAsync(known, ct))
                if (other.Dataset == dataset && other.MergedInto is null && other.Id != entity?.Id) throw new IdentifierInUseException(known, other);
            if (await store.GetAuthorityAsync(known, ct) is null && AuthorityUris.SourceOf(known) == "other") throw new InvalidOperationException("\"Known elsewhere\" is not a known authority record and not in a recognised namespace (ULAN, AAT, TGN, VIAF, Wikidata, GND, LoC, LUX, PeriodO, or an ArchivesSpace agent's URL).");
        }
        if (entity is null || entity.Status is EntityStatus.Aligned or EntityStatus.Confirmed && entity.Equivalents.Count > 0)
            entity = await store.AddEntityAsync(dataset, new NewEntity(cls ?? reading.Classes[0], label ?? reading.Text, [decided.String.Raw], reading.Lifespan, reading.Nationalities, reading.Roles, EntityStatus.Confirmed), scheme, ct);
        else
        {
            var labels = entity.Labels.Append(decided.String.Raw).Append(entity.Label).OfType<string>().Distinct(StringComparer.Ordinal).ToList();
            var was = entity.Class;
            await store.UpdateEntityAsync(entity with { Label = string.IsNullOrWhiteSpace(label) ? entity.Label : label, Labels = labels, Status = EntityStatus.Confirmed, Class = cls ?? entity.Class }, ct);
            if (cls is { } chosen && chosen != was)
                await store.AddNoteAsync(dataset, entity.Id, reviewer, $"Class changed from {was.ToString().ToLowerInvariant()} to {chosen.ToString().ToLowerInvariant()}, kept as a local authority.", ct);
            entity = (await store.GetEntityAsync(entity.Id, ct))!;
        }
        if (known is not null)
        {
            if (entity.Equivalents.All(q => q.Uri != known)) await store.AddEquivalentAsync(entity.Id, new Equivalent(known, AuthorityUris.SourceOf(known), DecisionMethod.Human, 1.0, DateTimeOffset.UtcNow), ct);
            entity = (await store.GetEntityAsync(entity.Id, ct))!;
        }
        await store.DecideAsync(stringId, entity.Id, DecisionMethod.Human, Evidence("local", reading, new { entity = entity.Id, label, note, knownAt }), reviewer, ct: ct);
        await NoteIfAnyAsync(dataset, stringId, reviewer, note, ct);
        return entity;
    }

    /// <summary>
    /// A local authority made for some of a string's records and not the string (2026-11-27; the desk run of 2026-11-25 left "Pitman"
    /// half done, its London record decided and its Petone one a firm no index holds): a new confirmed entity of the label and kind
    /// given, the string's own placeholder untouched, for the records ticked to be decided onto.
    /// </summary>
    public async Task<Entity> NewLocalAsync(string dataset, long stringId, string? label, EntityClass? cls, CancellationToken ct = default)
    {
        var decided = await OwnAsync(dataset, stringId, ct);
        var reading = reconciler.Read(decided.String);
        return await store.AddEntityAsync(dataset, new NewEntity(cls ?? reading.Classes[0], string.IsNullOrWhiteSpace(label) ? reading.Label : label.Trim(), [decided.String.Raw], reading.Lifespan, reading.Nationalities, reading.Roles, EntityStatus.Confirmed), scheme, ct);
    }

    /// <summary>The reviewer makes this spelling always mean the target: an override, applied now. Scoped to the field the string came from, since the same spelling in another field may be something else; <paramref name="anyField"/> widens it to every field.</summary>
    public async Task<Entity> OverrideAsync(string dataset, long stringId, string targetUri, string reviewer, string? note = null, bool anyField = false, CancellationToken ct = default)
    {
        var decided = await OwnAsync(dataset, stringId, ct);
        await EnsureTargetAsync(dataset, decided, targetUri, ct);
        var reading = reconciler.Read(decided.String);
        var entity = await reconciler.EntityForUriAsync(dataset, targetUri, reading, null, ct);
        var scope = anyField ? null : decided.String.Context;
        // the override this one replaces, in the same scope, is kept in the evidence so an undo can put it back
        var previous = await store.OverrideForAsync(dataset, scope ?? "", decided.String.Normalised, ct);
        previous = previous is not null && previous.Context == scope ? previous : null;
        await store.PutOverrideAsync(new Override(dataset, scope, decided.String.Normalised, entity.Id, "workbench:" + reviewer, $"\"{decided.String.Raw}\" → {targetUri}" + (note is null ? "" : $" ({note})")), ct);
        await store.DecideAsync(stringId, entity.Id, DecisionMethod.Override, Evidence("override", reading, new { target = targetUri, entity = entity.Id, note, overrideKey = decided.String.Normalised, overrideContext = scope, previousOverride = previous is null ? null : new { previous.Target, previous.Source, previous.Note } }), reviewer, ct: ct);
        await NoteIfAnyAsync(dataset, stringId, reviewer, note, ct);
        return entity;
    }

    /// <summary>A note for another reviewer; the decision is unchanged.</summary>
    public async Task<Note> FlagAsync(string dataset, long stringId, string reviewer, string text, CancellationToken ct = default)
    {
        await OwnAsync(dataset, stringId, ct);
        return await store.AddNoteAsync(dataset, StringTarget(stringId), reviewer, text, ct);
    }

    /// <summary>Takes back the latest decision; what stood before is valid again. Undoing an "always" also puts the previous override back, or removes the one it made. Null, and nothing changed, when nothing stands behind the decision.</summary>
    /// <summary>A decision a run made and no one at the desk: a waiting or minted string, or what the rules decided in a run. What the rules settled after a desk act carries no run and is not one.</summary>
    public static bool MadeByRun(Decision d) => d.Reviewer is null && (d.RunId is not null || d.Method is DecisionMethod.Queued or DecisionMethod.Minted);

    public async Task<Decision?> UndoAsync(string dataset, long stringId, CancellationToken ct = default)
    {
        var decided = await OwnAsync(dataset, stringId, ct);
        // ONLY WHAT SOMEONE DID AT THE DESK IS TAKEN BACK. A string that waits as a run left it has nothing to undo, though the run may have
        // decided it twice (its second look at the queue, or a later pass, writes a second "queued" over the first): undo then took the run's
        // later decision away and said "the earlier decision (queued) stands again" on a card no one had touched (the owner, 2026-12-12, at
        // "Verona"; 8,165 of pmc-2026's 9,060 waiting strings had such a decision behind them, where the mend of 2026-12-11 covered only the
        // 895 with none). What the rules settled after a desk act is not waiting, and can still be taken back from the notice that says so
        // and so of any decision a run made: after a person's decision was undone at "Peterborough" the run's vote stood again, and the
        // button would have taken that back next (the owner, 2026-12-12)
        if (MadeByRun(decided.Decision)) return null;
        // the decision first: when nothing stands behind it (a run's own first decision) nothing is taken back, and nothing that goes with it
        var restored = await store.RevertDecisionAsync(stringId, ct);
        if (restored is null) return null;
        if (decided.Decision.Method == DecisionMethod.Override && ParseEvidence(decided.Decision.EvidenceJson).Extra is { } extra && extra.TryGetProperty("overrideKey", out var keyElement) && keyElement.GetString() is { } key)
        {
            var scope = extra.TryGetProperty("overrideContext", out var ctxElement) && ctxElement.ValueKind == JsonValueKind.String ? ctxElement.GetString() : null;
            if (extra.TryGetProperty("previousOverride", out var prev) && prev.ValueKind == JsonValueKind.Object)
                await store.PutOverrideAsync(new Override(dataset, scope, key, prev.GetProperty("target").GetString()!, prev.GetProperty("source").GetString() ?? "unknown", prev.TryGetProperty("note", out var n) ? n.GetString() : null), ct);
            else
                await store.RemoveOverrideAsync(dataset, scope, key, ct);
        }
        // the findings the decision raised and nobody has acted on go with it
        if (decided.Decision.Method == DecisionMethod.NotAName) await store.RemoveOpenFindingsForStringAsync(stringId, Finding.NotAName, ct);
        // the decision taken back had folded the string's placeholder into the entity chosen: the placeholder is the string's own again,
        // or the string would wait at the desk inside the entity the reviewer has just said it is not (2026-11-25: "Pearson" after Undo
        // still read as Pearson/Prentice Hall, its spelling among that entity's names, and a rule later put it back there)
        if (ParseEvidence(decided.Decision.EvidenceJson).Extra is { ValueKind: JsonValueKind.Object } made
            && made.TryGetProperty("folded", out var f) && f.ValueKind == JsonValueKind.String && f.GetString() is { } placeholder
            && await store.UnfoldPlaceholderAsync(placeholder, ct) is not null)
            restored = await store.DecisionForAsync(stringId, ct);
        // the entity the decision made goes with it, when it was made for this decision (in the two minutes before it) and nothing
        // refers to it now: it stood on with its identifiers and no name, and the card it came from then offered it as "Same as ..."
        // (the first comparison run, 2026-12-18: 35 such after 51 decisions were undone)
        if (decided.Decision.EntityId is { } was && was != restored?.EntityId)
            await store.UnreferencedEntitiesAsync(dataset, decided.Decision.DecidedAt.AddMinutes(-2), was, remove: true, ct);
        return restored;
    }

    private async Task NoteIfAnyAsync(string dataset, long stringId, string reviewer, string? note, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(note)) await store.AddNoteAsync(dataset, StringTarget(stringId), reviewer, note, ct);
    }

    private static string Evidence(string action, StringReading reading, object extra) => Reconciler.Evidence(action, reading, [], extra);
}
