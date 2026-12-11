using System.Net;
using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Workbench.Services;
using Microsoft.AspNetCore.Mvc;

namespace LinkedArtNet.Workbench.Pages.Projects;

/// <summary>
/// What the desk could not decide as it stood, by the way out a reviewer took (the owner, 2026-11-23: "a clear path out of such
/// scenarios"): strings whose records mean different things by them, strings set aside with a question, strings skipped with no
/// reason, and entities reported wrong from a card. What the cataloguers are to mend has its own page. Behind the API since 2026-12-11.
/// </summary>
public sealed class SetAsideModel(IAlignmentApi api) : BackendProjectPageModel(api)
{
    public SetAside Listed { get; private set; } = new([], [], [], 0, []);
    public string? Message { get; private set; }

    public async Task OnGetAsync()
    {
        Message = TakeFlash();
        Listed = await Api.SetAsideAsync(Reviewer, Dataset, HttpContext.RequestAborted);
    }

    public async Task<IActionResult> OnPostDealtAsync(string id, string? label)
    {
        try
        {
            await Api.EntityActAsync(Reviewer, Dataset, "report-dealt", new EntityNamed(id), HttpContext.RequestAborted);
            return Flash($"\"{label ?? id}\" marked as dealt with.", new { dataset = Dataset });
        }
        catch (AlignmentApiException said) when (said.Status is HttpStatusCode.NotFound or HttpStatusCode.Conflict or HttpStatusCode.BadRequest or HttpStatusCode.ServiceUnavailable) { return Flash(said.Message, new { dataset = Dataset }); }
    }
}
