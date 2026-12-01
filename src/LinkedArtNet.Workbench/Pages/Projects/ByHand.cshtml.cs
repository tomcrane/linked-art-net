using LinkedArtNet.Alignment;
using LinkedArtNet.Alignment.Reconciliation;
using LinkedArtNet.Workbench.Services;
using Microsoft.AspNetCore.Mvc;

namespace LinkedArtNet.Workbench.Pages.Projects;

/// <summary>
/// What people have decided at the desk, the earliest first, each beside what the rules alone would do with the string now (the
/// owner, 2026-11-29: "what if my hand decisions were wrong, from inexperience of the tool"). The rules are asked without the
/// project's own entities, so the entity a decision made does not answer for itself. Nothing is changed here: a decision is read
/// again, and changed, on the string's own card.
/// </summary>
public sealed class ByHandModel(ProjectServices services, ProjectAccess access) : ProjectPageModel(services, access)
{
    public const int PageSize = 100;

    /// <summary>The reviewer whose decisions are listed; all of them where none is given.</summary>
    [BindProperty(SupportsGet = true)] public string? By { get; set; }
    /// <summary>How many decisions come before the first one shown.</summary>
    [BindProperty(SupportsGet = true)] public int Skip { get; set; }
    /// <summary>Leave out the decisions the rules alone agree with.</summary>
    [BindProperty(SupportsGet = true)] public bool Differing { get; set; }

    public IReadOnlyList<HandReviewer> Reviewers { get; private set; } = [];
    public IReadOnlyList<Row> Rows { get; private set; } = [];
    public int Total { get; private set; }
    public int Agreeing { get; private set; }

    /// <param name="Verdict">The rules' answer set beside the entity's identifiers; null where the decision has no entity to compare.</param>
    /// <param name="RulesLabel">What the rules alone would choose, or put first on the card.</param>
    /// <param name="Records">The records the string is in (counted; the string's own "occurrences" is how often it was collected).</param>
    public sealed record Row(SourceString String, Decision Decision, Entity? Entity, Verdict? Verdict, Outcome? Outcome, string? RulesLabel, string? RulesUri, string? Error, int Records = 0);

    public async Task OnGetAsync()
    {
        var ct = HttpContext.RequestAborted;
        Reviewers = await Services.Store.HandReviewersAsync(Dataset, ct);
        if (By is not null && Reviewers.All(r => r.Reviewer != By)) By = null;
        Total = By is null ? Reviewers.Sum(r => r.Count) : Reviewers.First(r => r.Reviewer == By).Count;
        Skip = Math.Clamp(Skip, 0, Math.Max(0, Total - 1));
        var rows = new List<Row>();
        foreach (var item in await Services.Store.HandDecisionsAsync(Dataset, By, PageSize, Skip, ct))
        {
            var entity = item.Decision.EntityId is null ? null : await Services.Store.ResolveEntityAsync(item.Decision.EntityId, ct);
            try
            {
                var e = await Project.Reconciler.EvaluateAsync(Dataset, item.String, includeStore: false, ct);
                var best = (e.Accepted ?? e.Groups.FirstOrDefault(g => !g.Vetoed))?.Best.Candidate;
                var inRecords = (await Services.Store.RecordsOfStringAsync(item.String.Id, null, null, ct)).Select(o => (o.System, o.RecordId)).Distinct().Count();
                rows.Add(new Row(item.String, item.Decision, entity, entity is null ? null : ShadowRun.Judge(entity, e), e.Outcome, best?.Label, best?.Uri, null, inRecords));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                rows.Add(new Row(item.String, item.Decision, entity, null, null, null, null, ex.Message));
            }
        }
        Agreeing = rows.Count(r => r.Verdict == Verdict.Agree);
        Rows = Differing ? rows.Where(r => r.Verdict != Verdict.Agree).ToList() : rows;
    }
}
