using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LinkedArtNet.Workbench.Pages;

/// <summary>
/// The learner's guide to the training catalogue (training/guide) at /help/training, a page a step, from the copies embedded at
/// build time; the catalogue and its answers are downloads beside it. Open to anyone, as the rest of the help is.
/// </summary>
[AllowAnonymous]
public sealed class HelpTrainingModel : PageModel
{
    public string Html { get; private set; } = "";
    public bool Top { get; private set; }

    public IActionResult OnGet(string? step)
    {
        if (HelpModel.Training(step) is not { } html) return NotFound();
        Top = string.IsNullOrEmpty(step);
        Html = html;
        return Page();
    }
}
