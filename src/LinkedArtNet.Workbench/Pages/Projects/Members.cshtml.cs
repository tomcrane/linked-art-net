using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Workbench.Services;
using Microsoft.AspNetCore.Mvc;

namespace LinkedArtNet.Workbench.Pages.Projects;

/// <summary>Who may use a project, and in what role. Behind the API (piece 3 of the split).</summary>
public sealed class MembersModel(IAlignmentApi api) : BackendProjectPageModel(api)
{
    protected override string RequiredRole => Roles.Owner;

    public IReadOnlyList<Member> Members { get; private set; } = [];

    public async Task OnGetAsync() => Members = await Api.MembersAsync(Reviewer, Dataset, HttpContext.RequestAborted);

    public async Task<IActionResult> OnPostAddAsync(string login, string role)
    {
        login = (login ?? "").Trim();
        // what the back end would refuse (no login, one too long, a role there is not) changes nothing, as before
        try { if (login.Length > 0) await Api.SetMemberAsync(Reviewer, Dataset, login, role ?? "", HttpContext.RequestAborted); }
        catch (AlignmentApiException said) when (said.Status == System.Net.HttpStatusCode.BadRequest) { }
        return RedirectToPage(new { dataset = Dataset });
    }

    public async Task<IActionResult> OnPostRemoveAsync(string login)
    {
        if (!string.IsNullOrWhiteSpace(login)) await Api.RemoveMemberAsync(Reviewer, Dataset, login, HttpContext.RequestAborted);
        return RedirectToPage(new { dataset = Dataset });
    }
}
