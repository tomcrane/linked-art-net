using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Workbench.Services;
using Microsoft.AspNetCore.Mvc;

namespace LinkedArtNet.Workbench.Pages.Projects;

/// <summary>
/// The project's search box (the owner, 2026-11-19: "I'm frequently reaching for a top-level search box, rather than a click first into
/// entities. But a top-level (or project) search box might be expected to give other results in other contexts"). One query, and the
/// results in sections by kind so that the box need not guess which was meant: strings as the records write them, each with a link to
/// its card (the step the owner was making by way of the entities), entities, and records. The authority indexes are not searched
/// here: they are searched where a string is being decided. Behind the API (piece 3 of the split): the back end does the searching.
/// </summary>
public sealed class SearchModel(IAlignmentApi api) : BackendProjectPageModel(api)
{
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }

    public IReadOnlyList<StringFound> Strings { get; private set; } = [];
    /// <summary>Whether there may be more strings than are shown.</summary>
    public bool MoreStrings { get; private set; }
    public IReadOnlyList<EntitySummary> Entities { get; private set; } = [];
    public IReadOnlyList<RecordFound> Records { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync()
    {
        Q = Q?.Trim();
        if (string.IsNullOrEmpty(Q) || Q.Length < 2) return Page();
        var found = await Api.SearchAsync(Reviewer, Dataset, Q, HttpContext.RequestAborted);
        (Strings, MoreStrings, Entities, Records) = (found.Strings, found.MoreStrings, found.Entities, found.Records);
        // one string and nothing else: its card is what was wanted
        if (Strings.Count == 1 && Entities.Count == 0 && Records.Count == 0) return Redirect($"/p/{Dataset}/review?id={Strings[0].Id}");
        return Page();
    }
}
