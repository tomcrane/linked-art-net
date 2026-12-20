using System.Net;
using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Workbench.Services;
using Microsoft.AspNetCore.Mvc;

namespace LinkedArtNet.Workbench.Pages.Projects;

/// <summary>
/// Checks on the project's own entities (the owner, 2026-11-15): lists of entities that a named test finds doubtful, each row leading
/// to the entity's page, where it is mended or confirmed, or to "Decide", which shows what it would do and does it on a person's word.
/// Not the cataloguers' list (doc 12 section 14.4), which is of things the source records could say better.
/// Behind the API since 2026-12-11: the lists, the deciding screen and every act are the back end's; the page lays them out.
/// </summary>
public sealed class ChecksModel(IAlignmentApi api) : BackendProjectPageModel(api)
{
    /// <summary>What is decided on this page changes the checks' lists: the workbench's own kept copy, which the desk's cards still read until the desk moves behind the API, is dropped.</summary>
    public override async Task OnPageHandlerExecutionAsync(Microsoft.AspNetCore.Mvc.Filters.PageHandlerExecutingContext context, Microsoft.AspNetCore.Mvc.Filters.PageHandlerExecutionDelegate next)
    {
        await base.OnPageHandlerExecutionAsync(context, next);
    }

    [BindProperty(SupportsGet = true)] public string? Mend { get; set; }
    /// <summary>Which check's list to show: null for the list of checks.</summary>
    [BindProperty(SupportsGet = true)] public string? Check { get; set; }
    /// <summary>A search of the project's entities on the deciding screen, for a place known by another name (the owner, 2026-11-15, at "Bâle", which is Basel).</summary>
    [BindProperty(SupportsGet = true)] public string? Find { get; set; }
    /// <summary>A search of the authority indexes on the deciding screen, for a place the project does not have and none of the name at home is.</summary>
    [BindProperty(SupportsGet = true)] public string? IFind { get; set; }
    /// <summary>The strings the person had set to "it goes" when they pressed a search on the deciding screen: the search reloads the screen, and they are set so again.</summary>
    [BindProperty(SupportsGet = true)] public long[]? Go { get; set; }

    public ChecksSummary? Summary { get; private set; }
    public IReadOnlyList<DuplicatePair> Duplicates { get; private set; } = [];
    public IReadOnlyList<AwayPlace> Away { get; private set; } = [];
    public IReadOnlyList<NotName> NotNames { get; private set; } = [];
    public IReadOnlyList<Namesake> Namesakes { get; private set; } = [];
    public IReadOnlyList<JoinedIdentifier> Joined { get; private set; } = [];
    public int YearsBefore { get; private set; }
    public IReadOnlyList<CitedString> Cited { get; private set; } = [];
    public int CitedTotal { get; private set; }
    /// <summary>What the rule for the one a work's record names has decided: the page of it shown, and the whole's size.</summary>
    public WorkDecidedList? ByWork { get; private set; }
    [BindProperty(SupportsGet = true)] public int Skip { get; set; }
    /// <summary>The list of names decided by a work's record, narrowed to those that rest on the library's word alone.</summary>
    [BindProperty(SupportsGet = true)] public bool Alone { get; set; }
    public IReadOnlyList<ThinPlaceFound> Thin { get; private set; } = [];
    public string? HomePlace { get; private set; }
    public PlaceDecision? Plan { get; private set; }
    public string? Message { get; private set; }
    public (string Id, string Label)? MessageEntity { get; private set; }

    public async Task OnGetAsync()
    {
        var ct = HttpContext.RequestAborted;
        Message = TakeFlash();
        MessageEntity = TempData["FlashEntityId"] is string flashed ? (flashed, TempData["FlashEntityLabel"] as string ?? flashed) : null;
        if (!string.IsNullOrWhiteSpace(Mend))
        {
            try
            {
                Plan = await Api.PlaceDecisionAsync(Reviewer, Dataset, Mend, Find, IFind, ct);
                HomePlace = Plan.HomePlace;
                return;
            }
            catch (AlignmentApiException said) when (said.Status == HttpStatusCode.NotFound) { Message = said.Message; }
        }
        switch (Check)
        {
            case "duplicates": Duplicates = (await Api.CheckListAsync<DuplicateList>(Reviewer, Dataset, "duplicates", ct)).Items; break;
            case "places": { var list = await Api.CheckListAsync<AwayPlaceList>(Reviewer, Dataset, "places", ct); (Away, HomePlace) = (list.Items, list.HomePlace); break; }
            case "notnames": NotNames = (await Api.CheckListAsync<NotNameList>(Reviewer, Dataset, "notnames", ct)).Items; break;
            case "namesakes": { var list = await Api.CheckListAsync<NamesakeList>(Reviewer, Dataset, "namesakes", ct); (Namesakes, YearsBefore) = (list.Items, list.YearsBefore); break; }
            case "cited": { var list = await Api.CheckListAsync<CitedList>(Reviewer, Dataset, "cited", ct); (Cited, CitedTotal) = (list.Items, list.Total); break; }
            case "work": ByWork = await Api.DecidedByWorkAsync(Reviewer, Dataset, Skip, Alone, ct); break;
            case "joined": Joined = (await Api.CheckListAsync<JoinedList>(Reviewer, Dataset, "joined", ct)).Items; break;
            case "thin": { var list = await Api.CheckListAsync<ThinPlaceList>(Reviewer, Dataset, "thin", ct); (Thin, HomePlace) = (list.Items, list.HomePlace); break; }
            default:
                // with no check named the page is the list of checks, each with how much it holds: counted from the lists as the back end
                // keeps them, a moment old at most; a check's own page makes its list afresh
                Check = null;
                Summary = await Api.ChecksAsync(Reviewer, Dataset, ct);
                HomePlace = Summary.HomePlace;
                break;
        }
    }

    private static bool Said(AlignmentApiException said) => said.Status is HttpStatusCode.NotFound or HttpStatusCode.Conflict or HttpStatusCode.BadRequest or HttpStatusCode.ServiceUnavailable;

    /// <summary>The message for the next page, with the entity it was done to, for a link to it.</summary>
    private IActionResult Flash(CheckDone done, object routeValues, string? more = null)
    {
        TempData["FlashEntityId"] = done.Entity?.Id;
        TempData["FlashEntityLabel"] = done.Entity?.Label;
        return Flash(done.Said + more, routeValues);
    }

    /// <summary>Has the back end do what was decided of a row, and returns to the list with what it said; what it refuses is said in its own words.</summary>
    private async Task<IActionResult> ActAsync(string act, object body, object back, object? backWhenRefused = null)
    {
        try { return Flash(await Api.CheckActAsync(Reviewer, Dataset, act, body, HttpContext.RequestAborted), back); }
        catch (AlignmentApiException said) when (Said(said)) { return Flash(said.Message, backWhenRefused ?? back); }
    }

    private static IEnumerable<(string First, string Second)> Pairs(IEnumerable<string?> values) =>
        values.Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => v!).Distinct(StringComparer.Ordinal).Select(v => (v, At: v.IndexOf('|'))).Where(x => x.At > 0).Select(x => (x.v[..x.At], x.v[(x.At + 1)..]));

    /// <summary>The entity is the right place and its Wikidata item another record: the item is replaced by the record chosen, the rest kept.</summary>
    public Task<IActionResult> OnPostSwapItemAsync(string id, string? item, string[]? gazetteer) =>
        ActAsync("places/swap-item", new ItemSwap(id, item ?? "", gazetteer), new { dataset = Dataset, check = "places" }, new { dataset = Dataset, mend = id });

    /// <summary>The place is given the gazetteer's record the row offered: an identifier added, as on the entity's own page.</summary>
    public Task<IActionResult> OnPostGiveRecordAsync(string id, string uri) =>
        ActAsync("thin/give", new RecordsToGive([new(id, uri)]), new { dataset = Dataset, check = "thin" });

    /// <summary>Several places ticked on the list are each given the record its row offered, in one press: each a pair of the entity and the record, as the row's own button sends them.</summary>
    public Task<IActionResult> OnPostGiveRecordsAsync(string[]? give)
    {
        // the rows ticked, and the rows of several where one of the name was chosen (each such row sends its own field)
        var chosen = Request.Form.Where(f => f.Key.StartsWith("pick", StringComparison.Ordinal)).SelectMany(f => f.Value);
        return ActAsync("thin/give", new RecordsToGive([.. Pairs((give ?? []).Concat(chosen)).Select(x => new RecordForEntity(x.First, x.Second))]), new { dataset = Dataset, check = "thin" });
    }

    /// <summary>No gazetteer has the place: a note on it, and it leaves the list.</summary>
    public Task<IActionResult> OnPostNoRecordAsync(string id) => ActAsync("thin/none", new EntityNamed(id), new { dataset = Dataset, check = "thin" });

    /// <summary>The fifth check's mend: the identifiers left ticked are kept, the rest removed; with none kept, the entity's strings are decided again without it.</summary>
    public Task<IActionResult> OnPostMendNamesakeAsync(string id, string[]? keep) => ActAsync("namesakes/mend", new NamesakeMend(id, keep), new { dataset = Dataset, check = "namesakes" });

    /// <summary>
    /// The entity and its identifiers are right, and one string on it is another person's (the second desk round, 2026-11-29: "Mr John
    /// Fraser" of a sale of 1829 on the painter of 1858-1927). The string is taken off and decided again from the authorities alone.
    /// </summary>
    public Task<IActionResult> OnPostNamesakeStringAsync(string id, long sid) => ActAsync("namesakes/string", new StringOfEntity(id, sid), new { dataset = Dataset, check = "namesakes" });

    /// <summary>The fifth check: the row is right as it stands, and leaves the list with a note saying so.</summary>
    public Task<IActionResult> OnPostRemoveJoinedAsync(string id, string uri) => ActAsync("joined/remove", new IdentifiersToRemove(id, [uri]), new { dataset = Dataset, check = "joined" });

    public Task<IActionResult> OnPostOnePersonAsync(string id, string? why) => ActAsync("joined/right", new RightAsItIs(id, why), new { dataset = Dataset, check = "joined" });

    public Task<IActionResult> OnPostNotANamesakeAsync(string id, string? why) => ActAsync("namesakes/right", new RightAsItIs(id, why), new { dataset = Dataset, check = "namesakes" });

    /// <summary>The sixth check's mend: each string ticked is decided as the record whose source cites its book, as "Accept" on its card would decide it.</summary>
    public Task<IActionResult> OnPostMoveCitedAsync(string[]? move) =>
        ActAsync("cited/move", new CitedMoves([.. Pairs(move ?? []).Where(x => long.TryParse(x.First, out _)).Select(x => new CitedMove(long.Parse(x.First, System.Globalization.CultureInfo.InvariantCulture), x.Second))]), new { dataset = Dataset, check = "cited" });

    /// <summary>The sixth check, where the entity is the person and lacks only the record: the record that cites the string's book is added to the entity, and the string stays.</summary>
    public Task<IActionResult> OnPostCitedGiveAsync(string id, string uri) => ActAsync("cited/give", new IdentifierToAdd(id, uri), new { dataset = Dataset, check = "cited" });

    /// <summary>What the rule for the one a work's record names decided of one name is taken back: the name waits at the desk as it did.</summary>
    public Task<IActionResult> OnPostTakeBackWorkAsync(long id) => ActAsync("work/take-back", new StringNamed(id), new { dataset = Dataset, check = "work", skip = Skip, alone = Alone ? "true" : null });

    /// <summary>Takes back what a PERSON decided of a name in that list: the desk's own undo, so the name waits at the desk again.</summary>
    public async Task<IActionResult> OnPostTakeBackPersonAsync(long id)
    {
        var back = new { dataset = Dataset, check = "work", skip = Skip, alone = Alone ? "true" : null };
        try { return Flash((await Api.DeskActAsync(Reviewer, Dataset, id, "undo", new DeskAct(), HttpContext.RequestAborted)).Said, back); }
        catch (AlignmentApiException said) when (Said(said)) { return Flash(said.Message, back); }
    }

    /// <summary>The sixth check: the string is right where it is; its rows leave the list and are not brought back.</summary>
    public Task<IActionResult> OnPostCitedStaysAsync(long id) => ActAsync("cited/stays", new StringNamed(id), new { dataset = Dataset, check = "cited" });

    /// <summary>Every string of a listed entity is decided as not a name, for the reason the row gave, and the entity goes.</summary>
    public Task<IActionResult> OnPostNotANameAsync(string id, string reason) => ActAsync("notnames/decide", new NotANameDecision(id, reason), new { dataset = Dataset, check = "notnames" });

    /// <summary>
    /// The one button of the deciding screen: each string stays or goes (<c>outcome</c>, by string id, "stay" or "go"), and the rest of the
    /// form says where the going ones go, what the entity is called for those that stay, and which identifiers leave it when all go.
    /// Afterwards the person is returned to the same entity if the check still lists it, with what was done and what is left, and to
    /// the list when it does not.
    /// </summary>
    /// <param name="records">The records of the indexes ticked as the other place: one place under several identifiers (the owner, 2026-11-22, at "Wallington" and "Charterhouse": LCSH's heading and Wikidata's item, "all valid and I would want to tick both").</param>
    public async Task<IActionResult> OnPostApplyAsync(string id, Dictionary<long, string>? outcome, string? home, string? otherUri, string[]? shownIds, string[]? keep, string? label, string? other, string? addUri, string[]? records)
    {
        // an identifier shown and left unticked is removed; a tick keeps it (the owner, 2026-11-24: "they should be checked if the
        // entity is to be included")
        var remove = (shownIds ?? []).Except(keep ?? [], StringComparer.Ordinal).ToArray();
        var goes = (outcome ?? []).Where(o => o.Value == "go").Select(o => o.Key).ToArray();
        var place = home == "other" ? (otherUri ?? "").Trim() : home;
        var keepAs = string.IsNullOrWhiteSpace(label) ? (other ?? "").Trim() : label.Trim();
        try
        {
            var done = await Api.CheckActAsync(Reviewer, Dataset, "places/decide", new PlaceDecided(id, goes, place, records, remove, keepAs, string.IsNullOrWhiteSpace(addUri) ? null : addUri), HttpContext.RequestAborted);
            return done.StillListed
                ? Flash(done, new { dataset = Dataset, mend = id }, " It is still on the list: see below what is left to decide.")
                : Flash(done, new { dataset = Dataset, check = "places" }, " Nothing is left to decide for it.");
        }
        catch (AlignmentApiException said) when (Said(said)) { return Flash(said.Message, new { dataset = Dataset, mend = id }); }
    }

    /// <summary>Not decided: the row stays on the list, with a note on the entity for whoever takes it up.</summary>
    public Task<IActionResult> OnPostNoteAsync(string id, string? text) =>
        ActAsync("places/note", new NoteToAdd(id, text ?? ""), new { dataset = Dataset, check = "places" }, new { dataset = Dataset, mend = id });
}
