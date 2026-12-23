using System.Net;
using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Workbench.Services;
using Microsoft.AspNetCore.Mvc;

namespace LinkedArtNet.Workbench.Pages.Projects;

/// <summary>
/// The review desk (design doc 12, section 5): one queued string, the reconciler's evidence beside it, and the
/// actions. Navigation is by string id: <c>id</c> pins an item, <c>after</c> asks for the next one in the filtered
/// queue. Every action redirects to the next item so the reviewer keeps moving; undo pins the item it restored.
/// Behind the API since 2026-12-11: the back end makes the card and does every act; this page draws it.
/// </summary>
public sealed class ReviewModel(IAlignmentApi api) : BackendProjectPageModel(api)
{
    [BindProperty(SupportsGet = true)] public string Method { get; set; } = "queued";
    [BindProperty(SupportsGet = true)] public string? Context { get; set; }
    [BindProperty(SupportsGet = true)] public long After { get; set; }
    [BindProperty(SupportsGet = true)] public long? Id { get; set; }
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    /// <summary>The kind the card's search is narrowed to ("Person", "Group", "Place", "Type"); none for every kind.</summary>
    [BindProperty(SupportsGet = true)] public string? Kind { get; set; }
    /// <summary>
    /// The entity the card before this one was decided as, when the desk came here straight from it: this string is under the same
    /// name or was a spelling among that card's candidates. Offered at the head of the card, once, as "Same as".
    /// </summary>
    [BindProperty(SupportsGet = true)] public string? Just { get; set; }
    /// <summary>With <see cref="Just"/>: the desk came by a spelling among the last card's candidates, not by the same name, so the two may well be different things.</summary>
    [BindProperty(SupportsGet = true)] public bool Near { get; set; }
    /// <summary>Show the string's evidence as today's rules would give it, deciding nothing.</summary>
    [BindProperty(SupportsGet = true)] public bool Look { get; set; }
    /// <summary>Show a waiting card as it was when it was queued. Without it a waiting card is shown as the rules read the string NOW (the owner, 2026-12-01).</summary>
    [BindProperty(SupportsGet = true)] public bool Stored { get; set; }
    /// <summary>Accepting the ticked together with two or more of the project's own entities among them comes here first: the plan is shown and the reviewer confirms.</summary>
    [BindProperty(SupportsGet = true)] public bool Confirm { get; set; }
    [BindProperty(SupportsGet = true)] public string[]? Targets { get; set; }
    [BindProperty(SupportsGet = true)] public string? Survivor { get; set; }
    /// <summary>"Always, in this field" on a group: accepted together and the spelling overridden to the entity in this field.</summary>
    [BindProperty(SupportsGet = true)] public bool Always { get; set; }
    /// <summary>Thumbnails on the cards whose records a pull has given a picture: the desk stays text by default.</summary>
    [BindProperty(SupportsGet = true)] public bool Pictures { get; set; }
    /// <summary>The record field the string's records are grouped by under "In the records"; the project's choice when not given.</summary>
    [BindProperty(SupportsGet = true)] public string? By { get; set; }
    /// <summary>Every record of the string, not the first three of each group ("and 9 more").</summary>
    [BindProperty(SupportsGet = true)] public bool AllRecords { get; set; }

    /// <summary>The card as the back end made it.</summary>
    public DeskCard Card { get; private set; } = new();
    public CardItem? Item => Card.Item;
    public CardRecords? Records => Card.Records;
    public IReadOnlyList<QueueCount> Queue => Card.Queue;
    public IReadOnlyDictionary<string, FieldSaid> Fields => Card.Fields;
    public string? HomePlace => Card.HomePlace;
    public double AcceptScore => Card.AcceptScore;
    public string IdentifierBase => Card.IdentifierBase;
    public IReadOnlyList<string> DeskKinds => Card.DeskKinds;
    public IReadOnlyDictionary<string, string> Held => Card.Held;
    public EntityNameRef? JustEntity => Card.Just;
    public (string Uri, bool Known)? Pasted => Card.PastedUri is { } uri ? (uri, Card.PastedKnown) : null;
    public bool Searched => Card.Searched;
    public IReadOnlyList<CardWorkSays> WorksSay => Card.WorksSay;
    public (int Asked, int Records) WorksAsked => (Card.WorksAsked, Card.WorksRecords);
    public IReadOnlyList<CardHelperSaid> HelperSaid => Card.HelperSaid;
    public IReadOnlyList<CardEntity> EntityMatches { get; private set; } = [];
    public IReadOnlyList<CardRecord> IndexMatches => Card.IndexMatches;
    /// <summary>For the entities a search found: where a place is, and how many strings stand on each, so that two of one name can be told apart.</summary>
    public Dictionary<string, (string? Placement, int Strings)> MatchClues { get; } = new(StringComparer.Ordinal);
    /// <summary>For the search's entities shown by a bare label: what one of its own records says it is.</summary>
    public Dictionary<string, string> MatchSays { get; } = new(StringComparer.Ordinal);
    /// <summary>What a found entity's years make of the string's dated records.</summary>
    public Dictionary<string, string> MatchAt { get; } = new(StringComparer.Ordinal);
    public IReadOnlyList<CardLongerForm> LongerForms => Card.LongerForms;
    public IReadOnlyList<CardRecord> FullerNames => Card.FullerNames;
    public IReadOnlyDictionary<string, CardStanding> StandingOn => Card.StandingOn;
    /// <summary>By a candidate's URI on the card, the project entity that candidate is or that holds its record now.</summary>
    public Dictionary<string, (string Id, string? Label)> CandidateEntity { get; } = new(StringComparer.Ordinal);
    public string? NearName => Card.NearName;
    public string? Message { get; private set; }
    public CardPlan? Plan => Card.Plan;
    /// <summary>The entity the previous action made or chose, for the banner's link to it.</summary>
    public (string Id, string Label)? Decided { get; private set; }
    /// <summary>The strings the rules settled after the last action, being of the name just decided: each to open and, if wrong, to undo.</summary>
    public IReadOnlyList<(long Id, string Raw, string Field)> Settled { get; private set; } = [];
    /// <summary>After an act, the name just decided and what of it still waits at the desk.</summary>
    public (string Name, IReadOnlyList<(long Id, string Raw, string Field, bool Under)> Waiting, int More)? OfTheName { get; private set; }
    /// <summary>A check whose list the string's entity is on, with where it is decided.</summary>
    public sealed record CheckLink(string Title, string Says, string Href, string Action);
    public IReadOnlyList<CheckLink> OnChecks { get; private set; } = [];
    public IReadOnlyList<CardShareChoice> ShareChoices => Card.ShareChoices;
    public IReadOnlyList<CardShareRecord> ShareRecords => Card.ShareRecords;
    public string? TwoPeople => Card.TwoPeople;
    public IReadOnlyDictionary<string, string> NamesRecord => Card.NamesRecord;
    public int AutoFetched => Card.AutoFetched;
    public bool SaleCatalogues => Card.SaleCatalogues;
    public IReadOnlyList<CardRecord> AuctionHouses => Card.AuctionHouses;
    public IReadOnlyList<CardLogged> Logged => Card.Logged;
    /// <summary>The decisions single records of this string have, by "system|record".</summary>
    public Dictionary<string, CardRecordDecision> RecordDecisions { get; } = new(StringComparer.Ordinal);
    public IReadOnlyList<StringRef> Mates => Card.Mates;
    public IReadOnlyList<(string Id, string Label, int Records)> NearSpellings { get; private set; } = [];
    public IReadOnlyList<(string Name, IReadOnlyList<string> Headings)> HyphenJoins { get; private set; } = [];

    public long Remaining => Queue.Where(r => Context is null || r.Context == Context).Sum(r => r.Count);

    /// <summary>
    /// A SECOND DESIGN OF THE CARD, for comparison runs (the owner, 2026-12-18: help without conveying authority, and the tired
    /// reviewer who presses what the card suggests). Off unless this browser asked for it: <c>?design=b</c> turns it on and
    /// <c>?design=a</c> off, kept in a cookie so a walk through a list stays in one design and nothing on the page names it.
    /// </summary>
    public bool DesignB => Design == "b";

    /// <summary>The design this browser asked for: "b", "c" (the records set beside each candidate, 2026-12-19), "d" (the work's tag gone, the same day), "e" (C with more to go on, and a button to ask for more), "f" (E without the card's endorsement of the one a library's record names), or null for the card as it was before them (asked for with "a"). F is the default since 2026-12-20.</summary>
    public string? Design { get; private set; }

    private const string DesignCookie = "desk-design";

    private void ReadDesign()
    {
        if (Request.Query["design"].ToString() is { Length: > 0 } asked)
        {
            // F is the desk's card since 2026-12-20 (the owner, after the second set's run): an earlier design is asked for by its
            // letter ("a" is the card as it was before the comparison runs) and kept in a cookie; anything else is F
            if (asked is "a" or "b" or "c" or "d" or "e") Response.Cookies.Append(DesignCookie, asked, new CookieOptions { HttpOnly = true, SameSite = SameSiteMode.Lax, MaxAge = TimeSpan.FromDays(30) });
            else Response.Cookies.Delete(DesignCookie);
            Design = asked is "b" or "c" or "d" or "e" ? asked : asked == "a" ? null : "f";
        }
        else Design = Request.Cookies[DesignCookie] switch { "b" or "c" or "d" or "e" => Request.Cookies[DesignCookie], "a" => null, _ => "f" };
    }

    /// <summary>
    /// A TEST SWITCH for usability runs (2026-12-19): "?helper=stored" sets it for this browser, any other value of "helper" takes it
    /// away. Under it "Ask AI about this card" makes NO paid call: a card whose answer is already kept (sent in by file) shows the
    /// button as if it had not been asked, and pressing it waits a few seconds and shows the kept answer. So a run can see what a
    /// person does with the button without a call on anyone's key.
    /// </summary>
    public bool HelperStored { get; private set; }

    private const string HelperCookie = "desk-helper";

    private void ReadHelperSwitch()
    {
        if (Request.Query["helper"].ToString() is { Length: > 0 } asked)
        {
            if (asked == "stored") Response.Cookies.Append(HelperCookie, asked, new CookieOptions { HttpOnly = true, SameSite = SameSiteMode.Lax, MaxAge = TimeSpan.FromDays(30) });
            else Response.Cookies.Delete(HelperCookie);
            HelperStored = asked == "stored";
        }
        else HelperStored = Request.Cookies[HelperCookie] == "stored";
    }

    public async Task OnGetAsync(string? message = null)
    {
        ReadDesign();
        ReadHelperSwitch();
        Message = message ?? TakeFlash();
        Decided = TempData["FlashEntityId"] is string decidedId ? (decidedId, TempData["FlashEntityLabel"] as string ?? decidedId) : null;
        if (string.IsNullOrWhiteSpace(Context)) Context = null;
        if (TempData["FlashName"] is string nameText && nameText.Split('\n') is { Length: >= 2 } nameLines && int.TryParse(nameLines[1], out var moreOfIt))
            OfTheName = (nameLines[0], nameLines.Skip(2).Select(l => l.Split('\t')).Where(p => p.Length == 4 && long.TryParse(p[0], out _))
                .Select(p => (long.Parse(p[0]), p[1], p[2], p[3] == "under")).ToList(), moreOfIt);
        if (TempData["FlashSettled"] is string settledText)
            Settled = settledText.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => l.Split('\t')).Where(p => p.Length == 3 && long.TryParse(p[0], out _))
                .Select(p => (long.Parse(p[0]), p[1], p[2])).ToList();
        Card = await Api.DeskCardAsync(Reviewer, Dataset, Method, Context, After, Id, Q, Kind, Just, Look, Stored, Confirm ? Targets : null, Survivor, By, HttpContext.RequestAborted, AllRecords);
        if (Card.Said is not null) Message = (Message is null ? "" : Message + " ") + Card.Said;
        // the test switch: a kept answer is held back until the button is pressed; a card with none kept offers no button at all
        if (HelperStored && Card.Help is { } kept)
            Card = Card with { Help = kept.Said is null ? null : Request.Query["shown"] == "1" ? kept with { HasKey = true, MayAsk = true } : kept with { HasKey = true, MayAsk = true, Said = null } };
        // design E: more to go on about a waiting card's candidates, from the store alone (the button asks outside)
        if (Design is "e" or "f" && Card.Item is { } waiting && waiting.Decision.Method is "queued" or "minted" && MoreUris(waiting) is { Count: > 0 } moreUris)
        {
            try
            {
                More = await Api.DeskMoreAsync(Reviewer, Dataset, waiting.String.Id, moreUris, false, HttpContext.RequestAborted);
                // several candidates and something still to ask: asked unasked, once (what comes back is kept), since a tired reviewer
                // presses nothing optional. "hold=1" reads the card without asking
                if (More.CouldAsk > 0 && moreUris.Count > 1 && Request.Query["hold"] != "1")
                {
                    More = await Api.DeskMoreAsync(Reviewer, Dataset, waiting.String.Id, moreUris, true, HttpContext.RequestAborted);
                    MoreAsked = More.Asked;
                }
                foreach (var c in More.Candidates) MoreOf[c.Uri] = c;
            }
            catch (AlignmentApiException) { More = null; }
        }
        if (Card.PlanRefused is not null) Message = Card.PlanRefused;
        // the search as it was run: the words asked, or the string's own name where the card had no candidate
        (Q, Kind) = (Card.Q, Card.Kind);
        EntityMatches = [.. Card.EntityMatches.Select(m => m.Entity)];
        foreach (var m in Card.EntityMatches)
        {
            if (m.Strings is { } strings) MatchClues[m.Entity.Id] = (m.Placement, strings);
            if (m.Says is not null) MatchSays[m.Entity.Id] = m.Says;
            if (m.AtRecords is not null) MatchAt[m.Entity.Id] = m.AtRecords;
        }
        foreach (var (uri, e) in Card.CandidateEntity) CandidateEntity[uri] = (e.Id, e.Label);
        foreach (var d in Card.RecordDecisions) RecordDecisions[d.Key] = d;
        NearSpellings = [.. Card.NearSpellings.Select(n => (n.Id, n.Label, n.Records))];
        HyphenJoins = [.. Card.HyphenJoins.Select(j => (j.Name, j.Headings))];
        // where each check is decided: the place's own screen, the pair side by side, or the check's list
        OnChecks = [.. Card.OnChecks.Select(h => h.Check switch
        {
            "away" when Card.Item?.Entity is { } on => new CheckLink(h.Title, h.Says, $"/p/{Dataset}/checks?mend={Uri.EscapeDataString(on.Id)}", "Decide\u2026"),
            "duplicates" when h.Entities is { Count: > 0 } pair => new CheckLink(h.Title, h.Says, $"/p/{Dataset}/merge?from=duplicates&ids={Uri.EscapeDataString(string.Join(',', pair))}", "Compare\u2026"),
            _ => new CheckLink(h.Title, h.Says, $"/p/{Dataset}/checks?check={Uri.EscapeDataString(h.Check == "away" ? "places" : h.Check)}", "Open the check"),
        })];
    }

    /// <summary>The choice in the panel that is none of the card's candidates: a new local authority.</summary>
    public const string ShareLocal = "@local";
    public const string ShareNothingChosen = "Nothing was chosen, so nothing was decided: every record was left at \"leave it\". Choose who or what a record names, or \"none of these\" to keep it as a local authority.";

    // THE ACTS: each is done by the back end (the API split, piece 3, 2026-12-11), which says what was done and where the desk goes
    // next; the page carries that to the card it lands on.

    /// <summary>
    /// Sends an act to the back end and goes where it says: a card (this one again, or the next of the name), on down the list, or the
    /// list from its front. What it said travels with the redirect; a refusal comes back to the card in the back end's words.
    /// </summary>
    private async Task<IActionResult> DoAsync(long id, string act, DeskAct said, string? fragment = null, string? q = null)
    {
        DeskDone done;
        try { done = await Api.DeskActAsync(Reviewer, Dataset, id, act, said with { List = string.IsNullOrWhiteSpace(Method) ? "queued" : Method, Context = string.IsNullOrWhiteSpace(Context) ? null : Context }, HttpContext.RequestAborted); }
        catch (AlignmentApiException refused) when (refused.Status is HttpStatusCode.NotFound or HttpStatusCode.Conflict or HttpStatusCode.BadRequest or HttpStatusCode.ServiceUnavailable)
        {
            TempData["Flash"] = refused.Message;
            return RedirectToPage(new { dataset = Dataset, method = Method, context = Context, id });
        }
        // two or more of the project's own entities among the ticked are a merge: shown first, done on the reviewer's word. The confirm
        // step lands in view: the page scrolls to it, and a line at the top says it is there (the owner, 2026-11-07: "I'd be lost")
        if (done.ToConfirm is { } toConfirm)
            return RedirectToPage(pageName: null, pageHandler: null, routeValues: new { dataset = Dataset, method = Method, context = Context, id, confirm = true, targets = toConfirm.ToArray(), survivor = said.Survivor, always = said.Always }, fragment: "confirm-together");
        if (done.Said.Length > 0) TempData["Flash"] = done.Said;
        TempData["FlashEntityId"] = done.Entity?.Id;
        TempData["FlashEntityLabel"] = done.Entity?.Label;
        static string One(string x) => x.Replace('\t', ' ').Replace('\n', ' ');
        if (done.Settled is { Count: > 0 } settled) TempData["FlashSettled"] = string.Join('\n', settled.Select(x => $"{x.Id}\t{One(x.Text)}\t{x.Field}"));
        if (done.OfTheName is { } name)
            TempData["FlashName"] = string.Join('\n', new[] { One(name.Name), name.More.ToString() }.Concat(name.Waiting.Select(w => $"{w.Id}\t{One(w.Text)}\t{w.Field}\t{(w.Under ? "under" : "within")}")));
        object route = done.Open is { } open
            ? open == id ? new { dataset = Dataset, method = Method, context = Context, id = open, q } : new { dataset = Dataset, method = Method, context = Context, id = open, just = done.Just, near = done.Near ? true : (bool?)null }
            : done.After is { } after ? new { dataset = Dataset, method = Method, context = Context, after } : new { dataset = Dataset, method = Method, context = Context };
        return done.Open == id && fragment is not null ? RedirectToPage(pageName: null, pageHandler: null, routeValues: route, fragment: fragment) : RedirectToPage(route);
    }

    public Task<IActionResult> OnPostAcceptAsync(long id, string target, string? note, string[]? records, long[]? also) =>
        DoAsync(id, "accept", new DeskAct(Target: target, Note: note, Records: records, Also: also));

    /// <summary>The panel "Give each record its own": every record given a choice is decided as that choice, for itself, in one press.</summary>
    public Task<IActionResult> OnPostShareAsync(long id, string[]? pick, string? note, string? local)
    {
        // a record left at "leave it" posts an empty value, which arrives as null
        var picks = (pick ?? []).Where(p => !string.IsNullOrEmpty(p)).Select(p => p.Split("=>", 2)).Where(p => p.Length == 2 && p[0].Length > 0 && p[1].Length > 0).Select(p => new RecordPick(p[0], p[1])).ToList();
        if (picks.Count == 0)
        {
            TempData["Flash"] = ShareNothingChosen;
            return Task.FromResult<IActionResult>(RedirectToPage(pageName: null, pageHandler: null, routeValues: new { dataset = Dataset, method = Method, context = Context, id }, fragment: "share"));
        }
        return DoAsync(id, "share", new DeskAct(Picks: picks, Note: note, Local: local), q: string.IsNullOrWhiteSpace(Q) ? null : Q);
    }

    public Task<IActionResult> OnPostRecordUndoAsync(long id, long decision) => DoAsync(id, "record-undo", new DeskAct(Decision: decision));

    public Task<IActionResult> OnPostAcceptTogetherAsync(long id, string[]? targets, string? note, string? survivor, bool confirmed, bool always, string? cls = null, string[]? records = null, long[]? also = null) =>
        DoAsync(id, "accept-together", new DeskAct(Targets: targets, Note: note, Survivor: survivor, Confirmed: confirmed, Always: always, Class: cls, Records: records, Also: also));

    public Task<IActionResult> OnPostSameAsAsync(long id, string entity, string? note, string[]? records, long[]? also) =>
        DoAsync(id, "same-as", new DeskAct(Entity: entity, Note: note, Records: records, Also: also));

    /// <summary>Asks the sources for the records named (LoC's and ULAN's among a card's candidates) so that the card can show what each heading was made from; decides nothing.</summary>
    public Task<IActionResult> OnPostWorksAsync(long id, string[]? uris) => DoAsync(id, "fetch", new DeskAct(Uris: uris));

    /// <summary>Kept as a local authority: the string, with the strings ticked as the same thing; or, with records ticked, those records only, on a new local entity.</summary>
    public Task<IActionResult> OnPostLocalAsync(long id, string? label, string? note, string? url, string? cls, string[]? records, long[]? also) =>
        DoAsync(id, "local", new DeskAct(Label: label, Note: note, Url: url, Class: cls, Records: records, Also: also));

    /// <summary>The string names several things (the owner, 2026-12-21): decided as the names given, one to a line.</summary>
    public Task<IActionResult> OnPostMembersAsync(long id, string? members) => DoAsync(id, "members", new DeskAct(Text: members));

    /// <summary>The string is not a name (the owner, 2026-11-22): no entity, and it leaves the queue.</summary>
    public Task<IActionResult> OnPostNotANameAsync(long id, string? reason, string? note, long[]? also, bool always = false) => DoAsync(id, "not-a-name", new DeskAct(Reason: reason, Note: note, Also: also, Always: always));

    /// <summary>A way out: the record is wrong. The finding is raised, and the card comes back searched for what the text should have read.</summary>
    public Task<IActionResult> OnPostRecordWrongAsync(long id, string kind, string? shouldRead, string? note) =>
        string.IsNullOrWhiteSpace(shouldRead) ? DoAsync(id, "record-wrong", new DeskAct(Kind: kind, Note: note))
            : DoAsync(id, "record-wrong", new DeskAct(Kind: kind, ShouldRead: shouldRead, Note: note), "something-else", shouldRead.Trim());

    /// <summary>A way out for half of a hyphenated name ("Drury" of "Drury--Lowe family").</summary>
    public Task<IActionResult> OnPostJoinHyphenAsync(long id, string name) => DoAsync(id, "join-hyphen", new DeskAct(Name: name));

    /// <summary>A way out: set aside, as different things in different records or with a question. The desk goes on.</summary>
    public Task<IActionResult> OnPostSetAsideAsync(long id, bool mixed, string? text, long[]? also) => DoAsync(id, "set-aside", new DeskAct(Mixed: mixed, Text: text, Also: also));

    /// <summary>A way out: an entity of the project is wrong. A note on the entity; the card stays.</summary>
    public Task<IActionResult> OnPostIdentifierOffAsync(long id, string entity, string uri) => DoAsync(id, "entity-identifier-off", new DeskAct(Entity: entity, Target: uri));

    public Task<IActionResult> OnPostReportEntityAsync(long id, string entity, string? text) => DoAsync(id, "report-entity", new DeskAct(Entity: entity, Text: text));

    public Task<IActionResult> OnPostOverrideAsync(long id, string target, string? note) => DoAsync(id, "override", new DeskAct(Target: target, Note: note));

    /// <summary>Asks the Library of Congress's records of works about this string's records and keeps what they say; the card then shows it. Decides nothing.</summary>
    public Task<IActionResult> OnPostAskWorksAsync(long id) => DoAsync(id, "ask-works", new DeskAct(), "works-say");

    public Task<IActionResult> OnPostFlagAsync(long id, string text) => DoAsync(id, "note", new DeskAct(Text: text));

    /// <summary>Skip sends the string to the back of the desk's order, kept in the store, so it does not come back to the front next session (the owner, 2026-11-07).</summary>
    public Task<IActionResult> OnPostSkipAsync(long id) => DoAsync(id, "skip", new DeskAct());

    public Task<IActionResult> OnPostUnskipAsync(long id) => DoAsync(id, "unskip", new DeskAct());

    /// <summary>What design E knows more about each candidate, by the candidate's address.</summary>
    public Dictionary<string, DeskMoreCandidate> MoreOf { get; } = new(StringComparer.Ordinal);
    public DeskMore? More { get; private set; }
    /// <summary>How many candidates this opening of the card asked outside about.</summary>
    public int MoreAsked { get; private set; }

    /// <summary>The candidates a card may be asked more about: those not ruled out, the project's own entities left out.</summary>
    public static List<string> MoreUris(CardItem item) =>
        [.. item.Evidence.Groups.SelectMany(g => g.Members).Where(m => !m.IsStore && m.Veto != true && m.SetAside != true).Select(m => m.Uri).Distinct().Take(12)];

    /// <summary>"Ask for more about these candidates": the back end asks outside, once each, and keeps what comes back.</summary>
    public async Task<IActionResult> OnPostMoreAsync(long id, string[] uris)
    {
        try { TempData["Flash"] = (await Api.DeskMoreAsync(Reviewer, Dataset, id, uris, true, HttpContext.RequestAborted)).Said; }
        catch (AlignmentApiException e) { TempData["Flash"] = e.Message; }
        return RedirectToPage(pageName: null, pageHandler: null, routeValues: new { dataset = Dataset, method = Method, context = Context, id }, fragment: "candidates");
    }

    public Task<IActionResult> OnPostUndoAsync(long id) => DoAsync(id, "undo", new DeskAct());

    /// <summary>THE PAID CALL: asks the AI helper about this card and comes back to it, where its answer is shown. Nothing is decided.</summary>
    public async Task<IActionResult> OnPostAskHelperAsync(long id)
    {
        ReadHelperSwitch();
        if (HelperStored)
        {
            // the test switch: no call is made; the wait stands in for the helper's
            await Task.Delay(TimeSpan.FromSeconds(8), HttpContext.RequestAborted);
            return RedirectToPage(pageName: null, pageHandler: null, routeValues: new { dataset = Dataset, method = Method, context = Context, id, shown = 1 }, fragment: "helper");
        }
        try
        {
            var said = await Api.AskDeskHelperAsync(Reviewer, Dataset, id, HttpContext.RequestAborted);
            if (said.Failed is { } why) TempData["Flash"] = "The AI helper gave no answer. " + why;
        }
        catch (AlignmentApiException refused) when (refused.Status is HttpStatusCode.NotFound or HttpStatusCode.Conflict or HttpStatusCode.BadRequest or HttpStatusCode.Forbidden or HttpStatusCode.ServiceUnavailable)
        {
            TempData["Flash"] = refused.Message;
        }
        return RedirectToPage(pageName: null, pageHandler: null, routeValues: new { dataset = Dataset, method = Method, context = Context, id }, fragment: "helper");
    }

    /// <summary>The question a helper would be asked about one card, as plain text: to be given to an agent or a person in place of the paid call.</summary>
    public async Task<IActionResult> OnGetQuestionAsync(long id)
    {
        var asked = await Api.DeskQuestionAsync(Reviewer, Dataset, id, HttpContext.RequestAborted);
        var q = asked.Questions[0];
        return Content($"{asked.System}\n\n----- THE CARD (string {q.StringId}, question {q.Hash}) -----\n\n{q.User}\n\n----- ANSWER WITH ONE JSON OBJECT OF THIS SHAPE -----\n\n{asked.Schema}\n", "text/plain; charset=utf-8");
    }
}
