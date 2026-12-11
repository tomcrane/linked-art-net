using System.Net;
using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Alignment.Reconciliation;
using LinkedArtNet.Workbench.Services;
using Microsoft.AspNetCore.Mvc;

namespace LinkedArtNet.Workbench.Pages.Projects;

/// <summary>
/// The merge page behind the tray (doc 12 section 13, item 2): the collected entities side by side, the survivor, label and class chosen,
/// one merge for all of them. The tray itself lives in the browser (wwwroot/tray.js); this page takes its ids. Behind the API (piece 3
/// of the split): the back end compares, suggests and merges.
/// </summary>
public sealed class MergeModel(IAlignmentApi api) : BackendProjectPageModel(api)
{
    /// <summary>What is decided on this page changes the checks' lists: this process's kept copy, which the pages not yet behind the API read, is dropped (the back end drops its own).</summary>
    public override async Task OnPageHandlerExecutionAsync(Microsoft.AspNetCore.Mvc.Filters.PageHandlerExecutingContext context, Microsoft.AspNetCore.Mvc.Filters.PageHandlerExecutionDelegate next)
    {
        await base.OnPageHandlerExecutionAsync(context, next);
        if (HttpMethods.IsPost(Request.Method)) CheckLists.Forget(Dataset);
    }

    /// <summary>The entities' ids, comma-separated, as the tray sends them.</summary>
    [BindProperty(SupportsGet = true)] public string? Ids { get; set; }

    /// <summary>One entity to compare: what tells it from the others, how much stands on it, its strings with the records each is in, and its identifiers with what each is.</summary>
    public IReadOnlyList<ComparedEntity> Rows { get; private set; } = [];
    public string? Message { get; private set; }
    /// <summary>The suggested survivor, as the back end weighs it: one a person has confirmed, then the one in most records, then the one with more identifiers, then most strings.</summary>
    public string? Suggested { get; private set; }
    public bool ClassesDiffer { get; private set; }

    /// <summary>Where the person came from, to go back to: "duplicates" for the check's list.</summary>
    [BindProperty(SupportsGet = true)] public string? From { get; set; }

    /// <summary>A search for another of the project's entities to bring into the comparison (the owner, 2026-11-24: the pair on the page was not the right pair, and the "real" entity had to be found from the other's own page).</summary>
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    public IReadOnlyList<EntitySummary> Found { get; private set; } = [];

    private IEnumerable<string> Named => (Ids ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct();
    private string Here => $"/p/{Dataset}/merge?ids={Uri.EscapeDataString(Ids ?? "")}{(From is null ? "" : "&from=" + Uri.EscapeDataString(From))}";

    public async Task<IActionResult> OnGetAsync()
    {
        var ct = HttpContext.RequestAborted;
        Message = TakeFlash();
        var compared = await Api.CompareAsync(Reviewer, Dataset, Named, ct);
        (Rows, Suggested, ClassesDiffer) = (compared.Entities, compared.Suggested, compared.ClassesDiffer);
        if (!string.IsNullOrWhiteSpace(Q))
            Found = [.. (await Api.EntitiesAsync(Reviewer, Dataset, q: Q.Trim(), limit: 30, clues: true, ct: ct)).Items.Where(e => e.MergedInto is null && Rows.All(r => r.Id != e.Id))
                .OrderByDescending(e => Rows.Any(r => r.Class == e.Class) ? 1 : 0).ThenBy(e => e.Status == EntityStatuses.Provisional ? 1 : 0).Take(12)];
        return Page();
    }

    /// <summary>The two are two things: a note on each naming the other, with the reason if one was given, and the pair leaves the check's list.</summary>
    public async Task<IActionResult> OnPostTwoThingsAsync(string? why)
    {
        var pair = Named.ToList();
        if (pair.Count != 2) { TempData["Flash"] = "\"Two things\" is said of a pair."; return Redirect(Here); }
        try
        {
            var done = await Api.EntityActAsync(Reviewer, Dataset, "two-things", new TwoThings(pair[0], pair[1], why), HttpContext.RequestAborted);
            TempData["Flash"] = done.Said;
            return Redirect($"/p/{Dataset}/checks?check=duplicates");
        }
        catch (AlignmentApiException said) when (Said(said)) { TempData["Flash"] = said.Message; return Redirect(Here); }
    }

    /// <remarks>Identifiers unticked are left out of the merge: each is taken off the entity that holds it first, so that one that describes something else does not travel to the entity kept (the owner, 2026-11-24, at "Birmingham" and "Sheffield": from the Compare page he went to the wrong entity's own page, removed a dead LUX identifier and an American place's, searched for the right entity and merged there).</remarks>
    /// <param name="shown">The identifiers the page showed with a box.</param>
    /// <param name="bring">Those of them still ticked: they go with the merge. One shown and not ticked is left out.</param>
    public async Task<IActionResult> OnPostAsync(string survivor, string? label, string? cls, string[]? shown, string[]? bring)
    {
        var leave = (shown ?? []).Except(bring ?? [], StringComparer.Ordinal).ToArray();
        try
        {
            var done = await Api.MergeAsync(Reviewer, Dataset, new MergeMany(survivor ?? "", [.. Named.Where(id => id != survivor)], label, cls, leave), HttpContext.RequestAborted);
            TempData["Flash"] = done.Said;
            // the fragment tells the tray script the tray's work is done, so it empties itself
            return RedirectToPage("/Projects/Entity", pageHandler: null, routeValues: new { dataset = Dataset, id = done.Id }, fragment: "tray-cleared");
        }
        catch (AlignmentApiException said) when (Said(said)) { TempData["Flash"] = said.Message; return Redirect(Here); }
    }

    /// <summary>A refusal that is the back end's word to the person, shown on the page, rather than a fault.</summary>
    private static bool Said(AlignmentApiException said) => said.Status is HttpStatusCode.NotFound or HttpStatusCode.Conflict or HttpStatusCode.BadRequest or HttpStatusCode.ServiceUnavailable;
}
