using LinkedArtNet.Alignment.Client;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LinkedArtNet.Workbench.Services;

// THE WORKBENCH AS A FRONT END (the API split, 2026-12-08 to 2026-12-11). Every page asks the back end through
// IAlignmentApi and holds nothing of the store.

/// <summary>Where the back end is and the key this workbench calls it with. Configuration section "Workbench:Api"; the key comes from the environment or deploy/workbench/.env, never from a file in the repository.</summary>
public sealed class BackendOptions
{
    public string? Address { get; set; }
    public string? Key { get; set; }
    public bool Configured => !string.IsNullOrWhiteSpace(Address) && !string.IsNullOrWhiteSpace(Key);
}

/// <summary>
/// What the back end says of itself, asked no more than once every few seconds: shown on every page while it is in
/// maintenance (an authority file loading), and when it does not answer.
/// </summary>
public sealed class BackendStatus(IAlignmentApi api)
{
    private static readonly TimeSpan Fresh = TimeSpan.FromSeconds(5);
    private readonly SemaphoreSlim _asking = new(1, 1);
    private (DateTimeOffset At, BackendState? State, string? Problem) _last;

    /// <summary>The back end's state, or why there is none.</summary>
    public async Task<(BackendState? State, string? Problem)> NowAsync(CancellationToken ct = default)
    {
        if (DateTimeOffset.UtcNow - _last.At < Fresh) return (_last.State, _last.Problem);
        await _asking.WaitAsync(ct);
        try
        {
            if (DateTimeOffset.UtcNow - _last.At < Fresh) return (_last.State, _last.Problem);
            try { _last = (DateTimeOffset.UtcNow, await api.StateAsync(ct), null); }
            catch (AlignmentApiException said) { _last = (DateTimeOffset.UtcNow, null, said.Unreachable ? "The back end does not answer: it is off, or cannot be reached from here." : said.Message); }
            catch (InvalidOperationException notConfigured) { _last = (DateTimeOffset.UtcNow, null, notConfigured.Message); }
            return (_last.State, _last.Problem);
        }
        finally { _asking.Release(); }
    }
}

/// <summary>A page inside a project, behind the API: asks the back end for the project and the signed-in person's role in it before any handler runs.</summary>
public abstract class BackendProjectPageModel(IAlignmentApi api) : PageModel
{
    protected IAlignmentApi Api => api;

    [BindProperty(SupportsGet = true)] public string Dataset { get; set; } = "";
    public ProjectDetail Project { get; private set; } = null!;
    public string Role => Project.Role;
    public string Reviewer => User.Identity?.Name ?? "anonymous";

    /// <summary>Whether the page shows the project's figures and queue. Only the project's front page does; every other page asks for the project without them, which is quick.</summary>
    protected virtual bool NeedsFigures => false;

    /// <summary>The least role the page needs.</summary>
    protected virtual string RequiredRole => Roles.Reviewer;

    public bool Can(string role) => Roles.Covers(Role, role);

    /// <summary>Redirects after an action with a one-time message for the next page, carried in TempData rather than the address bar, so a refresh does not repeat it.</summary>
    protected IActionResult Flash(string message, object routeValues)
    {
        TempData["Flash"] = message;
        return RedirectToPage(routeValues);
    }

    /// <summary>The message left by the previous action, if any; reading it clears it.</summary>
    protected string? TakeFlash() => TempData["Flash"] as string;

    public override async Task OnPageHandlerExecutionAsync(PageHandlerExecutingContext context, PageHandlerExecutionDelegate next)
    {
        try { Project = await api.ProjectAsync(Reviewer, Dataset, NeedsFigures, HttpContext.RequestAborted); }
        catch (AlignmentApiException said) when (said.Status == System.Net.HttpStatusCode.NotFound) { context.Result = NotFound(); return; }
        if (!Roles.Covers(Project.Role, RequiredRole)) { context.Result = Forbid(); return; }
        Dataset = Project.Project; // the stored key, exactly, whatever the route's case
        ViewData["Dataset"] = Dataset;
        ViewData["ProjectName"] = Project.Name;
        await next();
    }
}

/// <summary>The roles a person may have in a project, as the API names them; each includes the one before.</summary>
public static class Roles
{
    public const string Reviewer = "reviewer";
    public const string Operator = "operator";
    public const string Owner = "owner";
    private static readonly string[] Order = [Reviewer, Operator, Owner];
    public static bool Covers(string? has, string needs) => Array.IndexOf(Order, has) >= Array.IndexOf(Order, needs) && Array.IndexOf(Order, has) >= 0;
}
