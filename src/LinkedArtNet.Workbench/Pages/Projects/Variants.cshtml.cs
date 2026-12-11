using System.Net;
using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Workbench.Services;
using Microsoft.AspNetCore.Mvc;

namespace LinkedArtNet.Workbench.Pages.Projects;

/// <summary>Every spelling of one thing on one screen, and the act that says the ticked strings are one thing. Behind the API since 2026-12-11.</summary>
public sealed class VariantsModel(IAlignmentApi api) : BackendProjectPageModel(api)
{
    [BindProperty(SupportsGet = true)] public string? Seed { get; set; }
    [BindProperty(SupportsGet = true)] public string? Ids { get; set; }
    public string Word { get; private set; } = "";
    public IReadOnlyList<VariantsOfEntity> Groups { get; private set; } = [];
    public int Limit { get; private set; } = 200;
    public int Shown => Groups.Sum(g => g.Strings.Count);
    public IReadOnlyList<AuthorityFound> IdCandidates { get; private set; } = [];
    public string? Message { get; private set; }

    public async Task OnGetAsync(string? message = null)
    {
        var ct = HttpContext.RequestAborted;
        Message = message ?? TakeFlash();
        if (string.IsNullOrWhiteSpace(Seed)) { Seed = null; return; }
        var variants = await Api.VariantsAsync(Reviewer, Dataset, Seed, ct);
        (Word, Limit, Groups) = (variants.Word, variants.Limit, variants.Groups);
        if (!string.IsNullOrWhiteSpace(Ids)) IdCandidates = await Api.AuthoritySearchAsync(Reviewer, Dataset, Ids, 12, ct);
    }

    public async Task<IActionResult> OnPostClusterAsync(string seed, long[]? strings, string? entity, string? newLabel, string? note, string[]? externalUris, bool anyField = false)
    {
        try { return Flash((await Api.ClusterAsync(Reviewer, Dataset, new Cluster(strings ?? [], entity, newLabel, externalUris, note, anyField), HttpContext.RequestAborted)).Said, new { dataset = Dataset, seed }); }
        catch (AlignmentApiException said) when (said.Status is HttpStatusCode.NotFound or HttpStatusCode.Conflict or HttpStatusCode.BadRequest or HttpStatusCode.ServiceUnavailable) { return Flash(said.Message, new { dataset = Dataset, seed }); }
    }
}
