using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Workbench.Services;
using Microsoft.AspNetCore.Mvc;

namespace LinkedArtNet.Workbench.Pages.Projects;

/// <summary>A project's entities, listed, narrowed and searched by name. Behind the API (piece 3 of the split).</summary>
public sealed class EntitiesModel(IAlignmentApi api) : BackendProjectPageModel(api)
{
    public const int PageSize = 50;
    public const int FoundAtMost = 100;

    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public string? Status { get; set; }
    [BindProperty(SupportsGet = true, Name = "cls")] public string? Class { get; set; }
    [BindProperty(SupportsGet = true)] public string? After { get; set; }

    /// <summary>The statuses the page offers to narrow by: an entity merged into another is not listed for itself.</summary>
    public IEnumerable<string> Statuses => EntityStatuses.All.Where(s => s != EntityStatuses.Merged);
    public IReadOnlyList<string> Classes => EntityClasses.All;

    public IReadOnlyList<EntitySummary> Entities { get; private set; } = [];
    /// <summary>What to ask for the page after this one; null on the last page and for a search by name.</summary>
    public string? Next { get; private set; }
    public IReadOnlyList<EntityCount> Counts { get; private set; } = [];
    public long Total => Counts.Sum(c => c.Count);
    /// <summary>How many entities the current status and class filters select.</summary>
    public long Matching => Counts.Where(c => (Status is null || c.Status == Status) && (Class is null || c.Class == Class)).Sum(c => c.Count);
    public long ByStatus(string s) => Counts.Where(c => c.Status == s && (Class is null || c.Class == Class)).Sum(c => c.Count);
    public long ByClass(string k) => Counts.Where(c => c.Class == k && (Status is null || c.Status == Status)).Sum(c => c.Count);

    public async Task OnGetAsync()
    {
        var ct = HttpContext.RequestAborted;
        // a link written before the page moved says "Aligned"; a word that is no status or class narrows nothing
        Status = Status?.Trim().ToLowerInvariant() is { } s && EntityStatuses.All.Contains(s) ? s : null;
        Class = Class?.Trim().ToLowerInvariant() is { } k && EntityClasses.All.Contains(k) ? k : null;
        Counts = await Api.EntityCountsAsync(Reviewer, Dataset, ct);
        var page = string.IsNullOrWhiteSpace(Q)
            ? await Api.EntitiesAsync(Reviewer, Dataset, status: Status, @class: Class, after: After, limit: PageSize, ct: ct)
            : await Api.EntitiesAsync(Reviewer, Dataset, q: Q, status: Status, @class: Class, limit: FoundAtMost, ct: ct);
        (Entities, Next) = (page.Items, page.Next);
    }
}
