using LinkedArtNet.Alignment.Client;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LinkedArtNet.Workbench.Pages;

/// <summary>The projects a person may see, and the making of one. Behind the API (piece 3 of the split).</summary>
public sealed class IndexModel(IAlignmentApi api) : PageModel
{
    public IReadOnlyList<ProjectSummary> Projects { get; private set; } = [];
    public bool IsOwner { get; private set; }
    /// <summary>Whether the person may start a project from an export (an owner; anyone, where the back end is set so).</summary>
    public bool MayStart { get; private set; }
    public string? Error { get; private set; }
    private string Login => User.Identity?.Name ?? "anonymous";

    public async Task OnGetAsync()
    {
        IsOwner = (await api.MeAsync(Login, HttpContext.RequestAborted)).Owner;
        Projects = await api.ProjectsAsync(Login, HttpContext.RequestAborted);
        MayStart = IsOwner || (await api.NewProjectOfferAsync(Login, HttpContext.RequestAborted)).May;
    }

    public async Task<IActionResult> OnPostAsync(string dataset, string name, string identifierBase, string? description)
    {
        dataset = (dataset ?? "").Trim().ToLowerInvariant();
        try
        {
            var made = await api.MakeProjectAsync(Login, new NewProject(dataset, name ?? "", identifierBase ?? "", description), HttpContext.RequestAborted);
            return Redirect("/p/" + made.Project);
        }
        catch (AlignmentApiException said) when (said.Status == System.Net.HttpStatusCode.Forbidden) { return Forbid(); }
        catch (AlignmentApiException said) when (said.Status is System.Net.HttpStatusCode.BadRequest or System.Net.HttpStatusCode.Conflict)
        {
            Error = said.Message;
            await OnGetAsync();
            return Page();
        }
    }
}
