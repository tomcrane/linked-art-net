using System.Net;
using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Workbench.Services;
using Microsoft.AspNetCore.Mvc;

namespace LinkedArtNet.Workbench.Pages.Projects;

/// <summary>
/// The families among the project's names of bodies: names that hold the same core word or phrase, found from the strings alone
/// (the owner, 2026-12-01: house rules "would almost emerge from an initial-stage parse of all the strings"). A stage before the
/// reconcile: a person sees a family's names, their records and where those were published, and says which of them are one thing
/// written several ways (each such set a "thing", lettered on the page), which stand apart, or that the family is left. What is
/// said is kept in the project's rules. Behind the API (piece 3 of the split): the back end finds the families, keeps what is
/// said, and asks the AI helper with its own key.
/// </summary>
public sealed class FamiliesModel(IAlignmentApi api) : BackendProjectPageModel(api)
{
    public const int PageSize = 50;

    /// <summary>The family to show whole, by any of its seeds.</summary>
    [BindProperty(SupportsGet = true)] public string? Seed { get; set; }
    [BindProperty(SupportsGet = true)] public int Skip { get; set; }
    /// <summary>Another word or phrase whose names are brought into the family shown.</summary>
    [BindProperty(SupportsGet = true)] public string? Also { get; set; }

    /// <summary>Why nothing is shown for the word asked for.</summary>
    public string? Notice { get; private set; }
    public FamilyList All { get; private set; } = new(0, [], []);
    public FamilyDetail? One { get; private set; }
    /// <summary>What carrying the open family out would do, where something is kept of it.</summary>
    public FamilyPlan? Plan { get; private set; }
    /// <summary>On the list's first page: the kept things that wait for the desk.</summary>
    public FamiliesHeld? Held { get; private set; }
    public string? Message { get; private set; }
    public bool MaySay => Can(Roles.Operator);

    public async Task<IActionResult> OnGetAsync()
    {
        var ct = HttpContext.RequestAborted;
        Message = TakeFlash();
        if (!string.IsNullOrWhiteSpace(Seed) || !string.IsNullOrWhiteSpace(Also))
        {
            try { One = await Api.FamilyAsync(Reviewer, Dataset, Seed ?? Also!, string.IsNullOrWhiteSpace(Seed) ? null : Also, ct); }
            catch (AlignmentApiException said) when (said.Status is HttpStatusCode.NotFound or HttpStatusCode.BadRequest) { Notice = said.Message; }
        }
        if (One is { Said.Left: false }) Plan = await Api.FamilyPlanAsync(Reviewer, Dataset, One.Seed, ct);
        if (One is null) All = await Api.FamiliesAsync(Reviewer, Dataset, Math.Max(0, Skip), PageSize, ct);
        if (One is null && Skip <= 0) Held = await Api.FamiliesHeldAsync(Reviewer, Dataset, ct);
        return Page();
    }

    /// <summary>
    /// The very message the helper would be sent about a family, the instructions and the answer's shape with it: for an agent to
    /// be given in place of the API. With check, the latest kept answer follows, as the checking model is sent it. Reads only.
    /// </summary>
    public async Task<IActionResult> OnGetPromptAsync(string seed, bool check = false, bool renamedIsOne = true)
    {
        if (!MaySay) return Forbid();
        try
        {
            var p = await Api.HelperPromptAsync(Reviewer, Dataset, seed, check, renamedIsOne, HttpContext.RequestAborted);
            return new JsonResult(new { family = p.Family, names = p.Names, records = p.Records, system = p.System, user = p.User, schema = p.Schema, checking = p.Checking });
        }
        catch (AlignmentApiException said) when (said.Status == HttpStatusCode.NotFound) { return NotFound(); }
    }

    /// <summary>Whether the helper is still being asked about a family: what the waiting page asks every few seconds, without the page being built again.</summary>
    public async Task<IActionResult> OnGetStatusAsync(string family) =>
        new JsonResult(new { asking = (await Api.HelperAskingAsync(Reviewer, Dataset, family ?? "", HttpContext.RequestAborted)).Asking });

    /// <summary>The helper is asked about the family shown. It proposes; nothing is kept until a person presses.</summary>
    public async Task<IActionResult> OnPostAskAsync(string seed, string? with = null, bool check = false, bool renamedIsOne = false)
    {
        if (!MaySay) return Forbid();
        try
        {
            var asked = await Api.AskHelperAsync(Reviewer, Dataset, new HelperRequest(seed ?? "", with, check, renamedIsOne), HttpContext.RequestAborted);
            return RedirectToPage(new { dataset = Dataset, seed });
        }
        catch (AlignmentApiException said) when (said.Status == HttpStatusCode.NotFound) { return Flash("No family holds that word.", new { dataset = Dataset }); }
        catch (AlignmentApiException said) when (Said(said)) { return Flash(said.Message, new { dataset = Dataset, seed }); }
    }

    /// <summary>
    /// The names given the same letter are one thing; a name with no letter stands apart. Nothing is decided at the desk by this:
    /// it is the project's knowledge of the family, in its rules.
    /// </summary>
    public async Task<IActionResult> OnPostSayAsync(string seed, string[]? name, string[]? letter, bool left = false, string[]? relation = null,
        string? newFrom = null, string? newKind = null, string? newTo = null, string? newToLabel = null, string? newWhen = null, string? newNote = null)
    {
        if (!MaySay) return Forbid();
        try
        {
            var kept = await Api.SayOfFamilyAsync(Reviewer, Dataset, new FamilySaying(seed ?? "", [.. (name ?? []).Zip(letter ?? []).Select(x => new NameLetter(x.First, x.Second))], left, relation ?? [],
                string.IsNullOrEmpty(newFrom) ? null : new NewRelation(newFrom, newKind, newTo, newToLabel, newWhen, newNote)), HttpContext.RequestAborted);
            // the page lands on what was kept, at its top: the browser otherwise comes back to where the button was, at the foot of a
            // long table, and "seems like nothing happened when in fact it did" (the owner, 2026-12-01)
            TempData["Flash"] = kept.Said;
            return RedirectToPage(pageName: null, pageHandler: null, routeValues: new { dataset = Dataset, seed = kept.Seed }, fragment: "kept");
        }
        catch (AlignmentApiException said) when (said.Status == HttpStatusCode.NotFound) { return Flash("No family holds that word.", new { dataset = Dataset }); }
        catch (AlignmentApiException said) when (Said(said)) { return Flash(said.Message, new { dataset = Dataset, seed }); }
    }

    public async Task<IActionResult> OnPostCarryOutAsync(string seed)
    {
        if (!MaySay) return Forbid();
        try
        {
            var done = await Api.CarryOutFamilyAsync(Reviewer, Dataset, seed ?? "", HttpContext.RequestAborted);
            TempData["Flash"] = done.Said;
            return RedirectToPage(pageName: null, pageHandler: null, routeValues: new { dataset = Dataset, seed = done.Seed }, fragment: "kept");
        }
        catch (AlignmentApiException said) when (said.Status == HttpStatusCode.NotFound) { return Flash("No family holds that word.", new { dataset = Dataset }); }
        catch (AlignmentApiException said) when (Said(said)) { return Flash(said.Message, new { dataset = Dataset, seed }); }
    }

    /// <summary>A refusal that is the back end's word to the person, shown on the page, rather than a fault.</summary>
    private static bool Said(AlignmentApiException said) => said.Status is HttpStatusCode.Conflict or HttpStatusCode.BadRequest or HttpStatusCode.ServiceUnavailable;
}
