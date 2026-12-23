using LinkedArtNet.Alignment.Authorities;
using LinkedArtNet.Alignment.Jobs;
using LinkedArtNet.Alignment.Reconciliation;
using LinkedArtNet.Alignment.Store;
using Wire = LinkedArtNet.Alignment.Client;

namespace LinkedArtNet.Alignment.Api;

/// <summary>
/// THE DESK'S ACTS (the API split, piece 3, 2026-12-11): what a person does with one string at the review desk. Each
/// act answers what was done in words, the entity it made or chose, where the desk goes next, and what else the act
/// settled. The whole of what the workbench's Review page did after a press, moved here.
/// </summary>
public static class DeskEndpoints
{
    /// <summary>The choice, when records are each given their own, that is none of the card's candidates: a new local authority.</summary>
    public const string LocalChoice = "@local";
    public const string NothingChosen = "Nothing was chosen, so nothing was decided: every record was left at \"leave it\". Choose who or what a record names, or \"none of these\" to keep it as a local authority.";

    private static Wire.EntityRef Ref(Entity e) => new(e.Id, e.Label, EntityEndpoints.Word(e.Class), EntityEndpoints.Word(e.Status));

    /// <summary>The card comes back.</summary>
    private static Wire.DeskDone Stays(long id, string said, Entity? entity = null) => new(said, entity is null ? null : Ref(entity), id, null);
    /// <summary>The list goes on after the string.</summary>
    private static Wire.DeskDone GoesOn(long id, string said, Entity? entity = null) => new(said, entity is null ? null : Ref(entity), null, id);
    /// <summary>The list is taken from its front.</summary>
    private static Wire.DeskDone FromTheFront(string said) => new(said, null, null, null);

    private static EntityClass? ClassOf(string? word) => Enum.TryParse<EntityClass>(word, ignoreCase: true, out var cls) ? cls : null;

    /// <summary>How far a string decided record by record has got, in words: the order of the presses does not matter, and the answer says so (the owner, 2026-11-27: "my concern would be which way round to do it").</summary>
    private static async Task<string> StillToDecideAsync(IAlignmentStore store, long id, CancellationToken ct)
    {
        var total = await store.RecordCountAsync(id, ct);
        var have = (await store.RecordDecisionsForStringAsync(id, ct)).Select(d => d.System + "|" + d.RecordId).Distinct().Count();
        var left = Math.Max(total - have, 0);
        return $"{have} of this string's {total} records {(have == 1 ? "has" : "have")} a decision of {(have == 1 ? "its" : "their")} own now; the other {(left == 1 ? "one waits" : left + " wait")} here. Decide {(left == 1 ? "it" : "them")} the same way, in any order: each record's decision stands by itself.";
    }

    /// <summary>Records were named: they are decided, each for itself, and the string is not; the card comes back to show it (design doc 12 section 14.3).</summary>
    private static async Task<Wire.DeskDone> ByRecordAsync(ProjectContext p, IAlignmentStore store, string login, long id, IReadOnlyList<string> records, string target, string? note, CancellationToken ct)
    {
        var (entity, n, all) = await p.Desk.DecideRecordsAsync(p.Project.Dataset, id, records, target, login, note, ct);
        var said = $"{n} record{(n == 1 ? "" : "s")} decided as {entity.Label}, for {(n == 1 ? "that record" : "those records")} only.";
        return all
            ? GoesOn(id, said + " Every record of this string now has its own decision, so the string has left the queue.", entity)
            : Stays(id, said + " " + await StillToDecideAsync(store, id, ct), entity);
    }

    /// <summary>
    /// A decision of the whole string, and what follows it: the strings named as the same thing decided with it, the strings of the
    /// name that the rules now settle, what of the name still waits, and where the desk goes next (it finishes a name before it leaves it).
    /// </summary>
    private static async Task<Wire.DeskDone> DecideAsync(ProjectContext p, IAlignmentStore store, string login, long id, Func<Task<(string Said, Entity Entity)>> action, IReadOnlyList<long>? also, CancellationToken ct)
    {
        var dataset = p.Project.Dataset;
        // the queued strings whose placeholders stand among this card's candidates, read before the card is decided: a spelling near
        // enough to be offered is the next thing to settle (seen as a user, 2026-11-20: after "Allen and Unwin" the desk left "Allen and
        // Unwin [etc.]", a candidate on that card, and went on down the list)
        List<DecidedString> cardmates = [];
        var correcting = false;
        string? named = null;
        if (await p.Desk.GetAsync(id) is { } card && card.String.Dataset == dataset)
        {
            // a string that was not waiting is being corrected: the person wants to see the card they changed, not the queue
            correcting = card.Decision.Method is not (DecisionMethod.Queued or DecisionMethod.Minted);
            named = p.Reconciler.Read(card.String).Text;
            cardmates = card.Evidence.Groups.SelectMany(g => g.Members).Where(m => m.IsStore && card.Entities.TryGetValue(m.Uri, out var f) && f.IsPlaceholder)
                .SelectMany(m => card.Entities[m.Uri].Strings).Where(x => x.String.Id != id && x.Decision.Method == DecisionMethod.Queued).DistinctBy(x => x.String.Id).ToList();
        }
        var (said, entity) = await action();
        // WHAT THE PRESS DID, in records: the string's records now carry the entity, which is the difference the work makes (the second
        // usability run, 2026-12-13: "Swindon", 153 records, answered "Accepted together, with 1 identifiers"; the owner the same day:
        // the work should be seen to make a real difference)
        var carried = await store.RecordCountAsync(id, ct);
        if (carried > 0) said += $" {carried:N0} record{(carried == 1 ? " now says" : "s now say")} {entity.Label ?? entity.Id}.";
        // the strings named as the same thing written another way are decided with it, in the one act
        var with = 0;
        foreach (var other in (also ?? []).Distinct().Where(x => x != id))
        {
            try { await p.Desk.SameAsAsync(dataset, other, entity.Id, login, $"decided with string {id}, as the same thing"); with++; }
            catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException or ArgumentException) { }
        }
        if (with > 0) said += $" {with} more string{(with == 1 ? "" : "s")} decided with it.";
        if (correcting) return Stays(id, said + " This card shows it as it now stands.", entity);
        // what the act has settled besides: the strings still waiting under this name, and the spellings that were among the card's
        // candidates, are looked at again as a run's second pass looks at them, and those the rules now decide are decided, each
        // named so that it can be opened and undone (the owner, 2026-12-01: "as long as it reports what it just did clearly, the
        // user can see and decide whether to undo the automatic actions")
        var settled = new List<Wire.StringRef>();
        foreach (var waiting in (await p.Desk.SiblingsAsync(dataset, id, entity)).Concat(cardmates).DistinctBy(x => x.String.Id).Take(25))
        {
            try
            {
                if (await p.Desk.GetAsync(waiting.String.Id) is not { Decision.Method: DecisionMethod.Queued }) continue;
                // only onto the entity just decided, and only a string whose field may name a thing of its kind: "Chris Beetles" as a
                // personal author is not settled onto the firm of the name because the firm's records carry a vote there; the desk goes
                // to that card, as it always did
                var would = await p.Reconciler.EvaluateAsync(dataset, waiting.String, ct: ct);
                var onIt = would.Outcome == Outcome.MatchedStore ? would.StoreMatch?.Id == entity.Id
                    : would.Outcome == Outcome.Accepted && would.TargetUris.Any(u => u == entity.Id || entity.Equivalents.Any(q => q.Uri == u));
                var makersField = p.Reconciler.Options.Contexts.TryGetValue(waiting.String.Context, out var itsRule) && itsRule.NamesMakers;
                if (!onIt || !p.Reconciler.Read(waiting.String).Classes.Contains(entity.Class) || (makersField && entity.Class != EntityClass.Person)) continue;
                var again = await p.Reconciler.ReconsiderQueuedAsync(dataset, waiting.String, ct: ct);
                if (again.Outcome is Outcome.MatchedStore or Outcome.Accepted)
                    settled.Add(new(waiting.String.Id, waiting.String.Raw, waiting.String.Context, p.Manifest.FieldName(waiting.String.Context)));
            }
            catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException or ArgumentException) { }
        }
        var siblings = await p.Desk.SiblingsAsync(dataset, id, entity);
        // what of the name still waits: those under the name (the desk goes to them next) and the waiting strings that carry the
        // name within them, found as the project's search finds them. A name of fewer than five letters is in too many strings to say.
        Wire.NameLeft? ofTheName = null;
        if (named is { Length: >= 5 })
        {
            const int Shown = 12;
            var lines = siblings.Select(x => new Wire.WaitingOfName(x.String.Id, x.String.Raw, p.Manifest.FieldName(x.String.Context), true)).ToList();
            var seen = siblings.Select(x => x.String.Id).Append(id).ToHashSet();
            foreach (var text in new[] { named, entity.Label }.OfType<string>().Where(t => t.Length >= 5).Distinct(StringComparer.OrdinalIgnoreCase))
                foreach (var hit in await store.SearchStringsAsync(dataset, text, 60, ct))
                    if (hit.Method == DecisionMethod.Queued && seen.Add(hit.String.Id)) lines.Add(new(hit.String.Id, hit.String.Raw, p.Manifest.FieldName(hit.String.Context), false));
            ofTheName = new(named, lines.Take(Shown).ToList(), Math.Max(0, lines.Count - Shown));
        }
        if (siblings.Count == 0)
        {
            foreach (var mate in cardmates)
            {
                // still waiting, the decision just made not having settled it too
                if (await p.Desk.GetAsync(mate.String.Id) is not { Decision.Method: DecisionMethod.Queued }) continue;
                return new($"{said} Next: \"{mate.String.Raw}\" in {mate.String.Context}, a spelling that was among that card's candidates.", Ref(entity), mate.String.Id, null, entity.Id, true, settled, ofTheName);
            }
            return new(said, Ref(entity), null, id, null, false, settled, ofTheName);
        }
        var next = siblings[0];
        var more = siblings.Count - 1;
        return new($"{said} Next: \"{next.String.Raw}\" in {next.String.Context}, also under this name{(more == 0 ? "" : $" ({more} more)")}.", Ref(entity), next.String.Id, null, entity.Id, false, settled, ofTheName);
    }

    private delegate Task<Wire.DeskDone> Act(ProjectContext p, IAlignmentStore store, string login, long id, Wire.DeskAct said, CancellationToken ct);

    private static readonly Dictionary<string, (string Summary, string Description, Act Do)> Acts = new(StringComparer.Ordinal)
    {
        ["accept"] = ("The string is this record", "`target` is the record's address (or an entity's id). With `records`, only those records are decided, each for itself, and the string is not. `also`: other waiting strings that are the same thing written another way, decided with it.",
            (p, store, login, id, a, ct) => string.IsNullOrWhiteSpace(a.Target) ? throw new ArgumentException("Say which record: target.")
                : a.Records is { Count: > 0 } ? ByRecordAsync(p, store, login, id, a.Records, a.Target, a.Note, ct)
                : DecideAsync(p, store, login, id, async () => ("Accepted.", await p.Desk.AcceptAsync(p.Project.Dataset, id, a.Target, login, a.Note)), a.Also, ct)),

        ["same-as"] = ("The string is this entity of the project", "`entity` is the entity's id. `records` and `also` as for accept.",
            (p, store, login, id, a, ct) => string.IsNullOrWhiteSpace(a.Entity) ? throw new ArgumentException("Say which entity: entity.")
                : a.Records is { Count: > 0 } ? ByRecordAsync(p, store, login, id, a.Records, a.Entity, a.Note, ct)
                : DecideAsync(p, store, login, id, async () => ("Accepted: the same as the project's entity.", await p.Desk.SameAsAsync(p.Project.Dataset, id, a.Entity, login, a.Note)), a.Also, ct)),

        ["accept-together"] = ("The string is these records together", "`targets`: the records (and entities of the project) that are one thing; the string is decided onto one entity holding all their identifiers. Where two or more of the project's own entities are among them they would merge, which is not undone: unless `confirmed`, nothing is done and the answer carries `toConfirm`, to be shown (see the card's plan) and sent again with `confirmed` and a `survivor`. `always`: this spelling means it from now on in this field. `class`: the merged entity's kind, where the merging differ.",
            async (p, store, login, id, a, ct) =>
            {
                // a group's targets may come in one value, space-joined
                var all = (a.Targets ?? []).SelectMany(t => t.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)).Distinct(StringComparer.Ordinal).ToArray();
                if (all.Length == 0) throw new ArgumentException("Tick the records that are the thing first.");
                // records named: decided for themselves onto the group's entity of the project, or its first record
                if (a.Records is { Count: > 0 }) return await ByRecordAsync(p, store, login, id, a.Records, all.FirstOrDefault(p.Scheme.Owns) ?? all[0], a.Note, ct);
                // entities, not addresses: two rows for one entity (a merge since the evidence was written) are no merge
                if (all.Count(p.Scheme.Owns) > 1 && !a.Confirmed && (await p.Desk.PlanTogetherAsync(p.Project.Dataset, id, all, a.Survivor)).Merging.Count > 0)
                    return new("", null, id, null, ToConfirm: all);
                return await DecideAsync(p, store, login, id, async () =>
                {
                    var entity = await p.Desk.AcceptTogetherAsync(p.Project.Dataset, id, all, login, a.Note, a.Survivor, mergeOurs: true, a.Always, ClassOf(a.Class));
                    var message = a.Confirmed ? $"Merged and accepted together: {entity.Label}, with {entity.Equivalents.Count} identifier{(entity.Equivalents.Count == 1 ? "" : "s")}." : $"Accepted together, with {entity.Equivalents.Count} identifier{(entity.Equivalents.Count == 1 ? "" : "s")}.";
                    return (a.Always ? message + " This spelling will always mean it in this field." : message, entity);
                }, a.Also, ct);
            }),

        ["local"] = ("Keep as a local authority", "The thing is real and no record is it: an authority of the project's own, called `label` (the string as read, unless said), of kind `class`, with `url` as its identifier where it has an address. With `records`, those records only, on a new local entity (no `url` then).",
            async (p, store, login, id, a, ct) =>
            {
                if (a.Records is not { Count: > 0 })
                    return await DecideAsync(p, store, login, id, async () => (string.IsNullOrWhiteSpace(a.Url) ? "Kept as a local authority." : "Kept as a local authority, with the URL as its identifier.",
                        await p.Desk.KeepLocalAsync(p.Project.Dataset, id, login, a.Label, a.Note, a.Url, ClassOf(a.Class))), a.Also, ct);
                if (!string.IsNullOrWhiteSpace(a.Url)) throw new InvalidOperationException("With records ticked, keep them as a local authority first; its identifier is added on the entity's page.");
                return await ByRecordAsync(p, store, login, id, a.Records, (await p.Desk.NewLocalAsync(p.Project.Dataset, id, a.Label, ClassOf(a.Class), ct)).Id, a.Note, ct);
            }),

        ["override"] = ("This spelling always means this", "`target`: the record or entity. Decides the string and keeps the spelling as an override.",
            (p, store, login, id, a, ct) => string.IsNullOrWhiteSpace(a.Target) ? throw new ArgumentException("Say which record or entity: target.")
                : DecideAsync(p, store, login, id, async () => ("Override saved and applied.", await p.Desk.OverrideAsync(p.Project.Dataset, id, a.Target, login, a.Note)), null, ct)),

        ["share"] = ("Give each record its own", "`picks`: for each record (`record`, a selector as the card gives it) what it names (`target`: an entity's id, a record's address, or `@local` for none of these, kept on a new local authority called `local`). Each record given a choice is decided for itself; the rest are not touched.",
            async (p, store, login, id, a, ct) =>
            {
                var chosen = (a.Picks ?? []).Where(x => !string.IsNullOrEmpty(x.Record) && !string.IsNullOrEmpty(x.Target)).GroupBy(x => x.Target, x => x.Record, StringComparer.Ordinal).ToList();
                if (chosen.Count == 0) throw new InvalidOperationException(NothingChosen);
                var said = new List<string>();
                var everyOne = false;
                Entity? last = null;
                var note = a.Note;
                foreach (var g in chosen)
                {
                    // "none of these": the records so chosen are kept together on one new local authority of the string's name
                    var target = g.Key == LocalChoice ? (await p.Desk.NewLocalAsync(p.Project.Dataset, id, a.Local, null, ct)).Id : g.Key;
                    var (entity, n, all) = await p.Desk.DecideRecordsAsync(p.Project.Dataset, id, g.Distinct(StringComparer.Ordinal).ToList(), target, login, note, ct);
                    said.Add($"{n} as {entity.Label}");
                    everyOne = all; last = entity; note = null;
                }
                var total = chosen.Sum(g => g.Distinct(StringComparer.Ordinal).Count());
                var message = $"{total} record{(total == 1 ? "" : "s")} decided, each for itself: {string.Join("; ", said)}.";
                return everyOne
                    ? GoesOn(id, message + " Every record of this string now has its own decision, so the string has left the queue.", last)
                    : Stays(id, message + " " + await StillToDecideAsync(store, id, ct), last);
            }),

        ["record-undo"] = ("Take back one record's own decision", "`decision`: the record decision's id. The string's decision stands for that record again.",
            async (p, _, _, id, a, ct) => Stays(id, await p.Desk.UndoRecordDecisionAsync(p.Project.Dataset, id, a.Decision ?? 0, ct) ? "That record's own decision is taken back; the string's decision stands for it again." : "Nothing to undo.")),

        ["not-a-name"] = ("The string is not a name", "`reason`: why (`nothing-known`, the cataloguer's way of saying nothing is known; `convention`, a cataloguer's convention that names nobody; `record-wants-fixing`). No entity stands for it, and it leaves the queue. `always`, with the first two reasons: the form joins the project's list of strings that are not names, which the rules read at the next reconcile. `also` as for accept.",
            async (p, _, login, id, a, ct) =>
            {
                await p.Curation.NotANameAsync(p.Project.Dataset, id, login, a.Reason ?? "", a.Note, ct);
                var with = 0;
                foreach (var other in (a.Also ?? []).Distinct().Where(x => x != id)) { await p.Curation.NotANameAsync(p.Project.Dataset, other, login, a.Reason ?? "", a.Note, ct); with++; }
                // the form goes on the project's own list only where the record is as it should be: a slip is one record's, not a form
                var listed = a.Always && a.Reason is CurationService.NothingKnown or CurationService.Convention && await p.Curation.AlwaysNotANameAsync(p.Project.Dataset, id, ct);
                return GoesOn(id, (a.Reason switch
                {
                    CurationService.NothingKnown => "Decided: not a name, the cataloguer's way of saying nothing is known. No entity stands for it.",
                    CurationService.Convention => "Decided: not a name, a cataloguer's convention that names nobody. No entity stands for it.",
                    _ => "Decided: not a name, and its record wants fixing. No entity stands for it.",
                }) + (with == 0 ? "" : $" {with} more string{(with == 1 ? "" : "s")} decided with it.")
                    + (listed ? " The form is on the project's list of strings that are not names: from the next reconcile the rules decide every string so written the same way (the list is \"notNames\" in the project's rules, on its settings page, where the form can be taken off again)." : ""));
            }),

        ["members"] = ("The string names several things", "`text`: the names it holds, one to a line, two or more. The string is decided as that list; each name is a string of the field, decided now if no one has decided it; the value's records count for each; and the project's rules keep the names as this value's stated parts, so a later collect agrees. Only in a field the rules read as a list. Undo takes it back.",
            async (p, _, login, id, a, ct) =>
            {
                var said = await p.Curation.NamesSeveralAsync(p.Project.Dataset, id, login, (a.Text ?? "").Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries), ct);
                return GoesOn(id, $"Decided: it names {said.Count} things, {string.Join("; ", said)}. Each is a name of its own now, with this value's records, matched or waiting like any other.");
            }),

        ["record-wrong"] = ("The record is wrong", "A finding is raised for the cataloguers on the string's records: `kind` of fault, `shouldRead` what the text should have said, `note`. The string is still to decide.",
            async (p, _, login, id, a, ct) =>
            {
                var raised = await p.Desk.RecordWrongAsync(p.Project.Dataset, id, login, a.Kind ?? "", a.ShouldRead, a.Note, ct);
                var said = raised == 0 ? "Already on the cataloguers' list for this." : $"Logged for the cataloguers, on {raised} record{(raised == 1 ? "" : "s")}.";
                return Stays(id, string.IsNullOrWhiteSpace(a.ShouldRead) ? said + " The string is still to decide." : said + $" Now choose what it should have been, from the results for \"{a.ShouldRead.Trim()}\" below.");
            }),

        ["join-hyphen"] = ("The string is half of a hyphenated name", "`name`: the whole name, one of those the card proposes. It is kept as one name, and every heading that carries it is read again with it joined.",
            async (p, store, login, id, a, ct) =>
            {
                var part = await store.GetSourceStringAsync(id, ct);
                if (part is null || part.Dataset != p.Project.Dataset) throw new KeyNotFoundException("No such string in this project.");
                var resplit = new HeadingResplit(store);
                if (!(await resplit.ProposedJoinsAsync(part, ct)).Any(j => string.Equals(j.Name, a.Name, StringComparison.OrdinalIgnoreCase)))
                    throw new InvalidOperationException("That name is not one this string's headings would make.");
                var read = await resplit.JoinNameAsync(p.Project.Dataset, a.Name!, login, p.Reconciler, ct);
                var said = $"\"{a.Name}\" is kept as one name: {read} heading{(read == 1 ? "" : "s")} read again with it joined.";
                return await store.GetSourceStringAsync(id, ct) is null
                    ? GoesOn(id, said + " This string was only its half, and has gone from the desk.")
                    : Stays(id, said + " Other headings still carry this string, so it stays.");
            }),

        ["set-aside"] = ("Set the string aside", "`mixed`: it means different things in different records. Otherwise with a question, `text`: what would settle it. It stays undecided, on the set-aside list, and out of the desk's lists and their counts until it is decided or put back in its place (`unskip`). `also` as for accept.",
            async (p, _, login, id, a, ct) =>
            {
                await p.Desk.SetAsideAsync(p.Project.Dataset, id, login, a.Mixed, a.Text, ct);
                foreach (var other in (a.Also ?? []).Distinct().Where(x => x != id)) await p.Desk.SetAsideAsync(p.Project.Dataset, other, login, a.Mixed, a.Text, ct);
                return FromTheFront(a.Mixed ? "Set aside: it wants deciding record by record. It is on the Set aside list, and the desk will not bring it round again." : "Set aside with your question. It is on the Set aside list, and the desk will not bring it round again until it is answered.");
            }),

        ["report-entity"] = ("An entity on the card is wrong", "`entity`: its id; `text`: what is wrong. A note on the entity, which goes on the set-aside list; the string is still to decide.",
            async (p, _, login, id, a, ct) =>
            {
                var reported = await p.Desk.ReportEntityAsync(p.Project.Dataset, id, a.Entity ?? "", login, a.Text, ct);
                return Stays(id, $"\"{reported.Label}\" reported as wrong, with your note on it. It is on the Set aside list. The string is still to decide.", reported);
            }),

        ["entity-identifier-off"] = ("One identifier of an entity on the card is another thing's", "`entity`: its id; `target`: the identifier. Taken off the entity, with a note; the entity keeps its strings and its other identifiers, and the string is still to decide. Refused for an entity's only identifier.",
            async (p, _, login, id, a, ct) =>
            {
                var entity = await p.Desk.TakeIdentifierOffAsync(p.Project.Dataset, id, a.Entity ?? "", a.Target ?? "", login, ct);
                CheckLists.Forget(p.Project.Dataset);
                return Stays(id, $"That identifier is taken off \"{entity.Label}\", with a note on the entity saying so; it now holds {entity.Equivalents.Count} identifier{(entity.Equivalents.Count == 1 ? "" : "s")}. It can be put back on the entity's page. The string is still to decide.", entity);
            }),

        ["ask-works"] = ("Ask a source's records of works about the string's records", "Asks the Library of Congress's records of works about a few of the string's records (some seconds) and keeps what they say of who made them. Decides nothing.",
            async (p, store, _, id, _, ct) =>
            {
                if (await p.Desk.GetAsync(id) is not { } card || card.String.Dataset != p.Project.Dataset) throw new KeyNotFoundException("No such string in this project.");
                var asked = await new WorkLookup(store).AskAsync(card.String, 3, ct);
                return Stays(id, asked == 0 ? "Every record of this string has been asked about already." : $"Asked the Library of Congress's records of works about {asked} more record{(asked == 1 ? "" : "s")} of this string. What they say is below; where nothing there has changed, it has no work of {(asked == 1 ? "that title" : "those titles")} that names anyone new.");
            }),

        ["fetch"] = ("Fetch what candidate headings were made from", "`uris`: records among the card's candidates, twelve at most, asked of their sources so that the card can show what each heading was made from. Decides nothing.",
            async (p, _, _, id, a, ct) =>
            {
                var failed = 0;
                foreach (var uri in (a.Uris ?? []).Where(SourcePull.CanPull).Distinct().Take(12))
                {
                    try { if ((await p.Pull.PullAsync(uri, ct)).Error is not null) failed++; }
                    catch (Exception e) when (e is HttpRequestException or TaskCanceledException or InvalidOperationException) { failed++; }
                }
                return Stays(id, failed == 0 ? "Fetched: each candidate now says what its heading was made from, where its source says." : $"Fetched, but {failed} could not be reached just now.");
            }),

        ["note"] = ("Leave a note on the string", "`text`: the note, for whoever meets the card next.",
            async (p, _, login, id, a, ct) =>
            {
                if (!string.IsNullOrWhiteSpace(a.Text)) await p.Desk.FlagAsync(p.Project.Dataset, id, login, a.Text.Trim(), ct);
                return Stays(id, "Note added.");
            }),

        ["skip"] = ("Skip for now", "The string goes to the back of the desk's order, and stays there between sessions.",
            async (p, store, _, id, said, ct) =>
            {
                // the desk goes on to the card after this one in the list it was open in, found before the string moves to the back (the
                // third usability run, 2026-12-15: Skip for now went back to the list's first card, one the person had already passed)
                var dataset = p.Project.Dataset;
                var method = said.List is { Length: > 0 } list ? list : DecisionMethod.Queued;
                var context = string.IsNullOrWhiteSpace(said.Context) ? null : said.Context;
                var next = DeskLists.IsList(method)
                    ? await store.NextForDeskAmongAsync(dataset, await DeskLists.IdsAsync(store, dataset, method, s => p.Reconciler.Read(s).Text, ct), context, id, ct, DeskLists.InGivenOrder(method), DeskLists.MethodOf(method))
                    : await store.NextForDeskAsync(dataset, method, context, id, ct);
                await p.Desk.SkipAsync(dataset, id);
                const string Said = "Skipped: nothing is decided or recorded against it. It has gone to the back of the desk and comes round again after everything else.";
                return next is { } n && n.String.Id != id ? new Wire.DeskDone(Said, null, n.String.Id, null) : FromTheFront(Said);
            }),

        ["unskip"] = ("Put a skipped string back in its place", "",
            async (p, _, _, id, _, _) => { await p.Desk.UnskipAsync(p.Project.Dataset, id); return Stays(id, "Back in its place."); }),

        ["undo"] = ("Undo the string's last decision", "The decision before it stands again. A merge made with the decision is not undone. A string no one has decided is left as it is.",
            async (p, _, _, id, _, _) => Stays(id, await p.Desk.UndoAsync(p.Project.Dataset, id) is { } restored && (await p.Curation.ForgetMembersAsync(p.Project.Dataset, id) || true) ? $"Undone. What stood before stands again: {(restored.Reviewer is { } who ? $"{who}'s decision of {restored.DecidedAt:yyyy-MM-dd}" : restored.RunId is not null ? $"the decision of the run of {restored.DecidedAt:yyyy-MM-dd}" : $"what the rules settled on {restored.DecidedAt:yyyy-MM-dd}")} ({restored.Method}), shown below." : "Nothing to undo: no one has decided this string at the desk, and it is as the last run left it.")),
    };

    private const int MoreAtMost = 12, MoreAsksAtMost = 6;
    private const string WorksAskedKey = "Works asked", WorkKey = "Work";
    /// <summary>The Library of Congress's works service, asked for what it lists under a heading; its own pause between calls.</summary>
    private static readonly LocWorks MoreWorks = new();

    public static void Map(RouteGroupBuilder v1)
    {
        var desk = v1.MapGroup("/projects/{project}/desk");
        // MORE TO GO ON (2026-12-19, the owner: what more could a card show an uncertain reviewer without loading anyone's servers?):
        // read from the store alone; the POST asks each candidate's own source (its record, the works under its heading) and Wikipedia, once each, a few
        // a call, never while an authority file loads, and what comes back is kept
        async Task<IResult> MoreAsync(string project, long id, string[]? uris, bool ask, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct)
        {
            var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Reviewer, ct);
            if (refused is not null) return refused;
            var context = (await projects.GetAsync(p!.Dataset, ct))!;
            var mayAsk = ask && await Maintaining.NowAsync(jobs, runner, ct) is null;
            int couldAsk = 0, asked = 0, failed = 0;
            var candidates = new List<Wire.DeskMoreCandidate>();
            foreach (var uri in (uris ?? []).Where(u => !string.IsNullOrWhiteSpace(u)).Distinct(StringComparer.Ordinal).Take(MoreAtMost))
            {
                var source = AuthorityUris.SourceOf(uri);
                var record = await store.GetAuthorityAsync(uri, ct);
                var item = source == "wikidata" ? record : (await store.FindAuthoritiesBySameAsAsync(uri, ct)).FirstOrDefault(a => a.Source == "wikidata");
                var own = source == "wikidata" ? null : SourcePull.Read(record);
                var pulled = SourcePull.Read(item);
                bool OwnToAsk() => source is "loc" or "ulan" && SourcePull.CanPull(uri) && own is null;
                bool WorksToAsk() => source == "loc" && own is { Error: null, Label: not null } && own.Facts.All(f => f.Key != WorksAskedKey);
                bool ItemToAsk() => item is not null && pulled is null;
                if (mayAsk && asked + failed < MoreAsksAtMost && (OwnToAsk() || WorksToAsk() || ItemToAsk()))
                {
                    var ok = true;
                    try
                    {
                        // the candidate's own source: its record in full, then the works it lists under the heading
                        if (OwnToAsk()) { var got = await context.Pull.PullAsync(uri, ct); if (got.Error is null) own = got; else ok = false; }
                        if (WorksToAsk())
                        {
                            if (await MoreWorks.WorksOfAsync(own!.Label!, ct) is { } titles)
                                own = await context.Pull.AddFactsAsync(own, [new Fact(WorksAskedKey, titles.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)), .. titles.Select(t => new Fact(WorkKey, t))], ct);
                            else ok = false;
                        }
                        if (ItemToAsk()) { var got = await context.Pull.PullAsync(item!.Uri, ct); if (got.Error is null) pulled = got; else ok = false; }
                    }
                    catch (Exception e) when (e is HttpRequestException or TaskCanceledException or InvalidOperationException) { ok = false; }
                    if (ok) asked++; else failed++;
                }
                if (OwnToAsk() || WorksToAsk() || ItemToAsk()) couldAsk++;
                var (records, titlesHere) = await store.TitlesUnderAuthorityAsync(p.Dataset, uri, id, 3, ct);
                string? says = null;
                if (item?.DataJson is { } json) { try { using var doc = System.Text.Json.JsonDocument.Parse(json); if (doc.RootElement.TryGetProperty("description", out var d) && d.ValueKind == System.Text.Json.JsonValueKind.String) says = d.GetString(); } catch (System.Text.Json.JsonException) { } }
                var extract = pulled is { Error: null } ? pulled.Extract : null;
                var facts = own is { Error: null } ? own.Facts.Where(f => f.Key is "Occupation" or "Place" or "Fuller name").Select(f => f.Key == "Occupation" ? f.Value : $"{f.Key.ToLowerInvariant()}: {f.Value}").Distinct().Take(8).ToList() : [];
                if (own is { Error: null, Description: { Length: > 0 } ownSays }) facts.Insert(0, ownSays);
                candidates.Add(new(uri, item?.Uri, says ?? (pulled is { Error: null } ? pulled.Description : null), extract, extract is null ? null : pulled!.ExtractFrom, extract is null ? null : pulled!.ExtractUrl, records,
                    [.. titlesHere.Select(t => new Wire.DeskMoreTitle(t.Title, t.Date))], facts, own is { Error: null } ? [.. own.Facts.Where(f => f.Key == WorkKey).Select(f => f.Value)] : [], own is { Error: null } && own.Facts.Any(f => f.Key == WorksAskedKey)));
            }
            var said = !ask ? null : !mayAsk ? "Nothing was asked: an authority file is being loaded." : asked + failed == 0 ? "There was nothing more to ask about these." : $"Asked about {asked}{(failed > 0 ? $"; for {failed} a source did not answer" : "")}. What came back is kept.";
            return Results.Ok(new Wire.DeskMore(candidates, couldAsk, asked, said));
        }
        desk.MapGet("/{id:long}/more", (string project, long id, [Microsoft.AspNetCore.Mvc.FromQuery] string[]? uris, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
                MoreAsync(project, id, uris, false, http, access, store, projects, jobs, runner, ct))
            .WithTags("The desk").WithSummary("More about a card's candidates, from the store").Produces<Wire.DeskMore>()
            .WithDescription("For each candidate named by `uris` (twelve at most): the Wikidata item that gives its identifier and what it says in a line; the opening of an encyclopedia article and what its own source says and lists, where those were asked for before; and the records of other names of the project already decided onto it, with a few titles. Nothing outside is asked.");
        desk.MapPost("/{id:long}/more", (string project, long id, [Microsoft.AspNetCore.Mvc.FromQuery] string[]? uris, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
                MoreAsync(project, id, uris, true, http, access, store, projects, jobs, runner, ct))
            .WithTags("The desk").WithSummary("Ask for more about a card's candidates").Produces<Wire.DeskMore>()
            .WithDescription("The same answer, after asking about each candidate not yet asked about (six candidates a call at most; none while an authority file loads): its own source for its record in full (the Library of Congress or the Getty), the Library of Congress for the works it lists under the heading, and Wikidata and the English Wikipedia where a Wikidata item gives its identifier. Up to four requests a candidate, with the pause the works service asks for. What comes back is kept, so no candidate is asked about twice.");
        foreach (var (name, (summary, description, act)) in Acts)
            desk.MapPost("/{id:long}/" + name, async (string project, long id, Wire.DeskAct? body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
                {
                    var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Reviewer, ct);
                    if (refused is not null) return refused;
                    if (await Maintaining.RefusalAsync(jobs, runner, ct) is { } maintenance) return maintenance;
                    var context = (await projects.GetAsync(p!.Dataset, ct))!;
                    try
                    {
                        var login = ((Caller)http.Items[typeof(Caller)]!).Login!;
                        var done = await act(context, store, login, id, body ?? new Wire.DeskAct(), ct);
                        // the list the card was open in is kept on the decision just made, for the string and for those ticked to go with it:
                        // a decided string leaves its list, and how often a list's offer was right could not be counted after
                        if (body?.List is { Length: > 0 and <= 40 } list)
                            foreach (var decided in (body.Also ?? []).Prepend(id).Distinct()) await store.MarkDecidedFromAsync(decided, login, list, ct);
                        return Results.Ok(done);
                    }
                    catch (IdentifierInUseException held)
                    {
                        return Results.Problem(detail: held.Message, statusCode: StatusCodes.Status409Conflict, title: "Held by another entity", extensions: new Dictionary<string, object?> { ["holder"] = held.Holder.Id });
                    }
                    catch (KeyNotFoundException none) { return ProjectEndpoints.Refuse(StatusCodes.Status404NotFound, "Not found", none.Message); }
                    catch (Exception wrong) when (wrong is InvalidOperationException or ArgumentException) { return ProjectEndpoints.Refuse(StatusCodes.Status409Conflict, "Not done", wrong.Message); }
                })
                .WithName("desk-" + name).WithTags("Desk").WithSummary(summary)
                .WithDescription((description.Length > 0 ? description + " " : "") + "Answers what was done, and where the desk goes next. Refused with 503 while the back end is in maintenance.")
                .Produces<Wire.DeskDone>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status404NotFound)
                .ProducesProblem(StatusCodes.Status409Conflict).ProducesProblem(StatusCodes.Status503ServiceUnavailable);
    }
}
