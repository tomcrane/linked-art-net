using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Workbench.Services;
using Microsoft.AspNetCore.Mvc;

namespace LinkedArtNet.Workbench.Pages.Projects;

/// <summary>
/// What people have decided at the desk, the earliest first, each beside what the rules alone would do with the string now (the
/// owner, 2026-11-29: "what if my hand decisions were wrong, from inexperience of the tool"). Nothing is changed here: a decision is
/// read again, and changed, on the string's own card. Behind the API since 2026-12-11: the back end asks the rules and says what they say.
/// </summary>
public sealed class ByHandModel(IAlignmentApi api) : BackendProjectPageModel(api)
{
    public const int PageSize = 100;
    /// <summary>The reviewer whose decisions are listed; all of them where none is given.</summary>
    [BindProperty(SupportsGet = true)] public string? By { get; set; }
    /// <summary>How many decisions come before the first one shown.</summary>
    [BindProperty(SupportsGet = true)] public int Skip { get; set; }
    /// <summary>Leave out the decisions the rules alone agree with.</summary>
    [BindProperty(SupportsGet = true)] public bool Differing { get; set; }

    public IReadOnlyList<DeskReviewer> Reviewers { get; private set; } = [];
    public IReadOnlyList<HandDecided> Rows { get; private set; } = [];
    public int Total { get; private set; }
    public int Agreeing { get; private set; }

    public async Task OnGetAsync()
    {
        var listed = await Api.ByHandAsync(Reviewer, Dataset, By, Skip, Differing, HttpContext.RequestAborted);
        (Reviewers, By, Total, Skip, Agreeing, Rows) = (listed.Reviewers, listed.By, listed.Total, listed.Skip, listed.Agreeing, listed.Items);
    }
}
