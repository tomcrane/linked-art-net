using System.Text.Json;
using System.Text.Json.Serialization;
using LinkedArtNet.Alignment.Store;

namespace LinkedArtNet.Alignment.Reconciliation;

/// <summary>What a person decided a string to be, said so that another project can find it: the entity's identifiers in the sources, or, for a local authority, its label and class. <see cref="Published"/> is the entity's address in the project it was exported from.</summary>
public sealed record HandTarget(string? Published, string? Class, string? Label, IReadOnlyList<string> Uris);

/// <summary>One record of a string decided for itself.</summary>
public sealed record HandRecord(string System, string RecordId, string Field, HandTarget Target, string? Reviewer);

/// <summary>A string as a person decided it: by its field and its text, not by any id. <see cref="Kind"/> is "entity" or "not-a-name".</summary>
public sealed record HandDecision(string Context, string Raw, string Kind, string Method, string? Reviewer, DateTimeOffset At, HandTarget? Target, string? Reason, IReadOnlyList<HandRecord> Records);

/// <summary>A spelling a person said always means one thing, in a field or in all.</summary>
public sealed record HandOverride(string? Context, string Normalised, HandTarget Target, string? Note);

/// <summary>A note a person left on a string.</summary>
public sealed record HandNote(string Context, string Raw, string? Author, string Text, DateTimeOffset At);

/// <summary>The hand decisions of a project, as a file.</summary>
public sealed record HandFile(string Dataset, DateTimeOffset Exported, IReadOnlyList<HandDecision> Decisions, IReadOnlyList<HandOverride> Overrides, IReadOnlyList<string> HyphenatedNames, IReadOnlyList<HandNote> Notes);

/// <summary>How one hand decision stands against what a project's rules made of the same string.</summary>
public sealed record HandOutcome(string Context, string Raw, string Standing, string? RuleMethod, string? RuleLabel, string? HandLabel, string? Applied)
{
    /// <summary>The standing of a carried decision that names a local authority where the rules here reached an entity of the same label and class with identifiers: never applied, listed for a person.</summary>
    public const string RulesHaveIdentifiers = "same name, rules have identifiers";
}

/// <summary>What a replay found and did.</summary>
public sealed record HandReplayReport(IReadOnlyList<HandOutcome> Outcomes, int OverridesApplied, int OverridesMissing, int HyphensApplied, int NotesApplied, int NotesMissing, int RecordsApplied, int RecordsMissing)
{
    public IEnumerable<(string Context, string Standing, int Count)> ByStanding() =>
        Outcomes.GroupBy(o => (o.Context, o.Standing)).OrderBy(g => g.Key.Context, StringComparer.Ordinal).ThenByDescending(g => g.Count()).Select(g => (g.Key.Context, g.Key.Standing, g.Count()));
}

/// <summary>
/// The decisions people made at the desk, carried from one project to another (the clean slate, 2026-11-29: a project that sees the
/// sources afresh must not ask a person twice, and what the rules alone reach of a person's decisions is the best measure of the rules
/// there is). The export says each decision by the string's field and text and by what the entity IS (its identifiers in the sources,
/// or a local authority's label and class), so nothing in it depends on the ids of the project it came from. The replay first sets
/// each beside what the other project's rules decided for the same string (<see cref="HandOutcome.Standing"/>: "agrees", "differs",
/// "undecided", "local", "same name, rules have identifiers", "no such string"), and only when asked applies those that do not already agree
/// (never the one whose target has no identifier where the rules reached an entity of the same name that has), each through the desk's own
/// methods and under the reviewer who made it.
/// </summary>
public sealed class HandDecisions(IAlignmentStore store, IdentifierScheme scheme, Reconciler reconciler)
{
    public static readonly JsonSerializerOptions Json = new() { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull, Encoder = global::System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>The methods a person's decision of a whole string carries.</summary>
    private static readonly string[] Methods = [DecisionMethod.Human, DecisionMethod.NotAName, DecisionMethod.ByRecord];

    private readonly Dictionary<string, HandTarget?> _targets = new(StringComparer.Ordinal);

    private async Task<HandTarget?> TargetAsync(string? entityId, CancellationToken ct)
    {
        if (entityId is null) return null;
        if (_targets.TryGetValue(entityId, out var known)) return known;
        var e = await store.ResolveEntityAsync(entityId, ct);
        return _targets[entityId] = e is null ? null : new HandTarget(e.Id, e.Class.ToString(), e.Label, e.Equivalents.Select(q => q.Uri).Where(u => !scheme.Owns(u)).OrderBy(u => u, StringComparer.Ordinal).ToList());
    }

    public async Task<HandFile> ExportAsync(string dataset, CancellationToken ct = default)
    {
        var decisions = new List<HandDecision>();
        var seen = new HashSet<long>();
        async Task<IReadOnlyList<HandRecord>> RecordsAsync(long stringId)
        {
            var list = new List<HandRecord>();
            foreach (var r in await store.RecordDecisionsForStringAsync(stringId, ct))
                if (await TargetAsync(r.EntityId, ct) is { } t) list.Add(new HandRecord(r.System, r.RecordId, r.Field, t, r.Reviewer));
            return list;
        }
        foreach (var method in Methods)
        {
            long after = 0;
            while (await store.DecidedStringsAsync(dataset, method, null, after, 500, ct: ct, withoutEntity: true) is { Count: > 0 } page)
                foreach (var d in page)
                {
                    after = d.String.Id; seen.Add(d.String.Id);
                    string? reason = null;
                    if (method == DecisionMethod.NotAName && d.Decision.EvidenceJson is { } ev)
                        try { using var doc = JsonDocument.Parse(ev); if (doc.RootElement.TryGetProperty("extra", out var x) && x.TryGetProperty("reason", out var r)) reason = r.GetString(); }
                        catch (JsonException) { }
                    decisions.Add(new HandDecision(d.String.Context, d.String.Raw, method == DecisionMethod.NotAName ? "not-a-name" : "entity", method, d.Decision.Reviewer, d.Decision.DecidedAt,
                        method == DecisionMethod.NotAName ? null : await TargetAsync(d.Decision.EntityId, ct), reason, await RecordsAsync(d.String.Id)));
                }
        }
        // a string part done: some of its records decided for themselves, the string itself still waiting or a rule's
        foreach (var id in await store.StringsWithRecordDecisionsAsync(dataset, ct))
            if (seen.Add(id) && await store.DecidedStringAsync(id, ct) is { } d && await RecordsAsync(id) is { Count: > 0 } records)
                decisions.Add(new HandDecision(d.String.Context, d.String.Raw, "records", d.Decision.Method, null, d.Decision.DecidedAt, null, null, records));

        var overrides = new List<HandOverride>();
        // the 2024 lookup table's rows (imported once into the old working project from pmc-lux's authority-strings file) are not
        // what a person decided at this desk and do not travel to another project: the families of names, kept by a person with
        // the helper's aid, are how a project comes to know such things (the owner, 2026-12-02: "we want the tool to create it,
        // with AI assistance. Otherwise future non-PMC projects would need a similar booster-start file")
        foreach (var o in (await store.OverridesAsync(dataset, ct)).Where(o => !o.Source.StartsWith("pmc-lux/", StringComparison.Ordinal)))
            overrides.Add(new HandOverride(o.Context, o.Normalised, scheme.Owns(o.Target) ? await TargetAsync(o.Target, ct) ?? new HandTarget(o.Target, null, null, []) : new HandTarget(null, null, null, [o.Target]), o.Note));

        var notes = new List<HandNote>();
        foreach (var n in await store.RecentNotesAsync(dataset, 1_000_000, ct))
            if (n.Target.StartsWith("string:", StringComparison.Ordinal) && long.TryParse(n.Target.AsSpan(7), out var sid) && await store.GetSourceStringAsync(sid, ct) is { } s)
                notes.Add(new HandNote(s.Context, s.Raw, n.Author, n.Text, n.CreatedAt));

        return new HandFile(dataset, DateTimeOffset.UtcNow, decisions.OrderBy(d => d.Context, StringComparer.Ordinal).ThenBy(d => d.Raw, StringComparer.Ordinal).ToList(), overrides,
            (await store.HyphenatedNamesAsync(dataset, ct)).Select(h => h.Written).ToList(), notes.OrderBy(n => n.At).ToList());
    }

    /// <summary>
    /// Sets the file's decisions beside the project's own and, with <paramref name="apply"/>, makes those that do not already agree.
    /// A decision is applied as the desk would make it: one record accepted, several accepted together, a local authority kept (one
    /// entity for every string that stood on the same one), a string that is no name said so.
    /// </summary>
    public async Task<HandReplayReport> ReplayAsync(string dataset, HandFile file, bool apply, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        var desk = new ReviewService(store, scheme, reconciler);
        var curation = new CurationService(store, scheme, reconciler);
        var keys = await store.StringKeysAsync(dataset, ct);
        long? Find(string context, string raw) => keys.TryGetValue((context, StringKey.Normalise(raw)), out var id) ? id : null;
        var locals = new Dictionary<string, string>(StringComparer.Ordinal);   // an exported local authority's address -> the entity made for it here
        var outcomes = new List<HandOutcome>();

        async Task<string?> EntityForAsync(long stringId, HandTarget t, string reviewer)
        {
            // the entity the target is, here: found by an identifier it shares, or made by the desk's own act on this string
            if (t.Uris.Count > 0)
            {
                // the desk accepts a record the store has; an identifier it has no record of (a VIAF cluster a cataloguer gave, an
                // imported LUX address) is followed to the entity here that already carries it, or kept as the identifier of a
                // local authority, as the desk's "known elsewhere" does (the first replay, 2026-11-29: 239 of 757 refused for this)
                var known = new List<string>();
                foreach (var u in t.Uris) if (await store.GetAuthorityAsync(u, ct) is not null) known.Add(u);
                if (known.Count == 1) return (await desk.AcceptAsync(dataset, stringId, known[0], reviewer, ct: ct)).Id;
                if (known.Count > 1) return (await desk.AcceptTogetherAsync(dataset, stringId, known, reviewer, ct: ct)).Id;
                foreach (var u in t.Uris)
                    if ((await store.FindEntitiesByEquivalentAsync(u, ct)).FirstOrDefault(x => x.Dataset == dataset && x.MergedInto is null) is { } holder)
                        return (await desk.SameAsAsync(dataset, stringId, holder.Id, reviewer, ct: ct)).Id;
                return (await desk.KeepLocalAsync(dataset, stringId, reviewer, t.Label, null, t.Uris[0], Enum.TryParse<EntityClass>(t.Class, out var kind) ? kind : null, ct)).Id;
            }
            if (t.Published is { } was && locals.TryGetValue(was, out var here)) return (await desk.SameAsAsync(dataset, stringId, here, reviewer, ct: ct)).Id;
            var made = await desk.KeepLocalAsync(dataset, stringId, reviewer, t.Label, null, null, Enum.TryParse<EntityClass>(t.Class, out var cls) ? cls : null, ct);
            if (t.Published is not null) locals[t.Published] = made.Id;
            return made.Id;
        }

        var n = 0;
        foreach (var d in file.Decisions)
        {
            if (++n % 200 == 0) progress?.Report($"{n:N0} of {file.Decisions.Count:N0} decisions read");
            if (Find(d.Context, d.Raw) is not { } id) { outcomes.Add(new HandOutcome(d.Context, d.Raw, "no such string", null, null, d.Target?.Label, null)); continue; }
            var mine = (await store.DecidedStringAsync(id, ct))!;
            var entity = mine.Decision.EntityId is null ? null : await store.ResolveEntityAsync(mine.Decision.EntityId, ct);
            var undecided = mine.Decision.Method is DecisionMethod.Queued or DecisionMethod.Minted;
            string standing;
            if (d.Kind == "not-a-name") standing = mine.Decision.Method == DecisionMethod.NotAName ? "agrees" : undecided ? "undecided" : "differs";
            else if (d.Kind == "records" || d.Target is null) standing = "records only";
            else if (undecided) standing = "undecided";
            else if (d.Target.Uris.Count == 0) standing = entity is { Equivalents.Count: 0 } ? "local" : "differs";
            else standing = entity is not null && entity.Equivalents.Any(q => d.Target.Uris.Contains(q.Uri, StringComparer.Ordinal)) ? "agrees" : "differs";
            // A CARRIED DECISION MUST NOT MAKE THE DATA WORSE. A target with no identifier is carried as "a local authority of this label";
            // where the rules here have put the string on an entity of the same label and class that HAS identifiers, the carried one says
            // nothing the rules' does not, and applying it would take the identifiers away. It is left as the rules have it and listed for
            // a person (the owner, 2026-12-12, at "Peterborough": a "Same as" onto a bare placeholder in one project became, two projects
            // on, a bare local authority over the entity holding TGN and LoC; "an example of inadvertently making the data worse")
            if (standing == "differs" && d.Target is { Uris.Count: 0 } bare && entity is { Equivalents.Count: > 0 }
                && string.Equals(bare.Class, entity.Class.ToString(), StringComparison.OrdinalIgnoreCase)
                && string.Equals((bare.Label ?? "").Trim(), (entity.Label ?? "").Trim(), StringComparison.OrdinalIgnoreCase))
                standing = HandOutcome.RulesHaveIdentifiers;

            string? applied = null;
            if (apply && standing is "undecided" or "differs" or "local" && d.Kind != "records")
                try
                {
                    var reviewer = d.Reviewer ?? "replay";
                    if (d.Kind == "not-a-name") { await curation.NotANameAsync(dataset, id, reviewer, d.Reason ?? CurationService.NothingKnown, null, ct); applied = "not a name"; }
                    else if (d.Target is not null) applied = await EntityForAsync(id, d.Target, reviewer);
                }
                catch (Exception e) when (e is InvalidOperationException or KeyNotFoundException or ArgumentException) { applied = "NOT APPLIED: " + e.Message; }
            outcomes.Add(new HandOutcome(d.Context, d.Raw, standing, mine.Decision.Method, entity?.Label, d.Kind == "not-a-name" ? "(not a name)" : d.Target?.Label, applied));
        }

        // the records decided for themselves, after the strings: each onto the entity its target is here
        int recordsApplied = 0, recordsMissing = 0;
        foreach (var d in file.Decisions.Where(d => d.Records.Count > 0))
        {
            if (Find(d.Context, d.Raw) is not { } id) { recordsMissing += d.Records.Count; continue; }
            if (!apply) continue;
            foreach (var r in d.Records)
                try
                {
                    var target = r.Target.Uris.Count > 0 ? r.Target.Uris[0] : r.Target.Published is { } was && locals.TryGetValue(was, out var here) ? here : null;
                    if (target is null) { recordsMissing++; continue; }
                    await desk.DecideRecordsAsync(dataset, id, [$"rec|{r.System}|{r.RecordId}"], target, r.Reviewer ?? "replay", ct: ct);
                    recordsApplied++;
                }
                catch (Exception e) when (e is InvalidOperationException or KeyNotFoundException or ArgumentException) { recordsMissing++; }
        }

        int overridesApplied = 0, overridesMissing = 0, hyphens = 0, notesApplied = 0, notesMissing = 0;
        foreach (var o in file.Overrides)
        {
            var id = keys.Where(k => k.Key.Normalised == o.Normalised && (o.Context is null || k.Key.Context == o.Context)).Select(k => (long?)k.Value).FirstOrDefault();
            if (id is null || o.Target.Uris.Count == 0) { overridesMissing++; continue; }
            if (!apply) continue;
            try { await desk.OverrideAsync(dataset, id.Value, o.Target.Uris[0], "replay", o.Note, anyField: o.Context is null, ct: ct); overridesApplied++; }
            catch (Exception e) when (e is InvalidOperationException or KeyNotFoundException or ArgumentException) { overridesMissing++; }
        }
        if (apply)
            foreach (var name in file.HyphenatedNames) { await new HeadingResplit(store).JoinNameAsync(dataset, name, "replay", reconciler, ct); hyphens++; }
        foreach (var note in file.Notes)
        {
            if (Find(note.Context, note.Raw) is not { } id) { notesMissing++; continue; }
            if (!apply) continue;
            await store.AddNoteAsync(dataset, ReviewService.StringTarget(id), note.Author, note.Text, ct);
            notesApplied++;
        }
        return new HandReplayReport(outcomes, overridesApplied, overridesMissing, hyphens, notesApplied, notesMissing, recordsApplied, recordsMissing);
    }
}
