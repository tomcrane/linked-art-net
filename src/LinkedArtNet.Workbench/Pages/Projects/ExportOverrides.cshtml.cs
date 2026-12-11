using System.Text.Json;
using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Workbench.Services;
using Microsoft.AspNetCore.Mvc;

namespace LinkedArtNet.Workbench.Pages.Projects;

/// <summary>The project's overrides as a pmc-lux shaped JSON file, so the curated file is an output of review. Read from the back end.</summary>
public sealed class ExportOverridesModel(IAlignmentApi api) : BackendProjectPageModel(api)
{
    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public async Task<IActionResult> OnGetAsync()
    {
        var json = JsonSerializer.Serialize(await Api.OverridesAsync(Reviewer, Dataset, HttpContext.RequestAborted), Indented);
        return File(System.Text.Encoding.UTF8.GetBytes(json), "application/json", $"{Dataset}-overrides.json");
    }
}
