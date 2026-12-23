using LinkedArtNet.Alignment.Client;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LinkedArtNet.Workbench.Pages;

/// <summary>
/// A NEW PROJECT FROM AN EXPORT (the owner, 2026-12-23: the work begins with a person importing a file, with no terminal): the
/// export, a name, where home is. The form is posted to <see cref="Services.NewProjectUpload"/>, which passes the file to the
/// back end as it arrives; this page only shows the form and what was wrong with the last asking.
/// </summary>
public sealed class NewProjectModel(IAlignmentApi api) : PageModel
{
    public NewProjectOffer Offer { get; private set; } = null!;
    public IReadOnlyList<HomePlace> HomePlaces { get; private set; } = [];
    public string? Said { get; private set; }
    [BindProperty(SupportsGet = true)] public string? Project { get; set; }
    [BindProperty(SupportsGet = true)] public string? Name { get; set; }
    [BindProperty(SupportsGet = true)] public string? Base { get; set; }
    [BindProperty(SupportsGet = true)] public string? Home { get; set; }
    [BindProperty(SupportsGet = true)] public string? Description { get; set; }
    private string Login => User.Identity?.Name ?? "anonymous";

    public static string Size(long bytes) => bytes >= 1L << 30 ? (bytes / (double)(1L << 30)).ToString("0.#") + " GB" : bytes >= 1L << 20 ? (bytes / (double)(1L << 20)).ToString("0.#") + " MB" : Math.Max(1, bytes >> 10).ToString("N0") + " KB";

    public async Task OnGetAsync()
    {
        var ct = HttpContext.RequestAborted;
        Said = TempData["Flash"] as string;
        Offer = await api.NewProjectOfferAsync(Login, ct);
        if (Offer.May) HomePlaces = await api.HomePlacesAsync(ct);
    }
}
