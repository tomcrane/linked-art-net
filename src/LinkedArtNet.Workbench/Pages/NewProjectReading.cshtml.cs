using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Workbench.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LinkedArtNet.Workbench.Pages;

/// <summary>
/// HOW IS THIS FILE READ?, for a NEW project started from a file that is neither MARC nor EAD (the owner, 2026-12-24): the
/// file waits in the person's incoming folder, the project's words (its key, name, home) came from the "New project" form
/// and travel with this page, and NOTHING is made until the reading is confirmed. "Read the file this way" then starts the
/// project with the file's source read by that reading.
/// </summary>
public sealed class NewProjectReadingModel(IAlignmentApi api) : PageModel
{
    /// <summary>The waiting file, by its name ("file" in the address).</summary>
    [BindProperty(SupportsGet = true, Name = "file")] public string? Waits { get; set; }
    [BindProperty(SupportsGet = true)] public string? System { get; set; }
    [BindProperty(SupportsGet = true)] public string? Project { get; set; }
    [BindProperty(SupportsGet = true)] public string? Name { get; set; }
    [BindProperty(SupportsGet = true)] public string? Base { get; set; }
    [BindProperty(SupportsGet = true)] public string? Home { get; set; }
    [BindProperty(SupportsGet = true)] public string? Description { get; set; }

    public FileReadingView? View { get; private set; }
    public string? Said { get; private set; }
    private string Login => User.Identity?.Name ?? "anonymous";

    /// <summary>The "New project" form again, with what was typed.</summary>
    public string FormAddress => "/projects/new?" + string.Join("&", new (string, string?)[] { ("project", Project), ("name", Name), ("base", Base), ("home", Home), ("description", Description) }
        .Where(x => !string.IsNullOrWhiteSpace(x.Item2)).Select(x => x.Item1 + "=" + Uri.EscapeDataString(x.Item2!)));

    private async Task<FileReading?> DescribeAsync(CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(Waits)) { Said = "No file was named."; return null; }
        try { return await api.IncomingReadingAsync(Login, Waits, System, null, ct); }
        catch (AlignmentApiException said) when (!said.Unreachable && said.Status != global::System.Net.HttpStatusCode.Unauthorized) { Said = said.Message; return null; }
    }

    private FileReadingView Shown(FileReading file, IReadOnlyList<FieldChoice> choices, ReadingTrial? trial = null, ReadingChoices? tried = null, string? refused = null, string? recordIs = null) => new()
    {
        File = file, Choices = choices, Trial = trial, Tried = tried, Refused = refused, RecordIs = recordIs ?? tried?.RecordIs ?? file.RecordIs,
        Purpose = $"to start the project \"{(string.IsNullOrWhiteSpace(Name) ? Project : Name)}\", as its source \"{file.System}\"",
        BackAddress = FormAddress, BackSays = "New project",
        Carried = new Dictionary<string, string?> { ["file"] = Waits, ["system"] = file.System, ["project"] = Project, ["name"] = Name, ["base"] = Base, ["home"] = Home, ["description"] = Description },
    };

    public async Task OnGetAsync()
    {
        if (await DescribeAsync(HttpContext.RequestAborted) is { } file) View = Shown(file, file.Choices);
    }

    /// <summary>"Show what this reading gives": tried, and nothing saved or made.</summary>
    public async Task<IActionResult> OnPostTryAsync([FromForm] List<ReadingForms.FieldForm> rows, [FromForm] string? recordIs)
    {
        var ct = HttpContext.RequestAborted;
        if (await DescribeAsync(ct) is not { } file) return Page();
        var reading = ReadingForms.Choices(rows, recordIs);
        try { View = Shown(file, reading.Fields, await api.TryIncomingReadingAsync(Login, Waits!, System, null, reading, ct), reading); }
        catch (AlignmentApiException said) when ((int)said.Status is 400 or 404) { View = Shown(file, reading.Fields, refused: said.Message, recordIs: reading.RecordIs); }
        return Page();
    }

    /// <summary>"Read the file this way": the project is started from the file, its source read by the reading that was shown.</summary>
    public async Task<IActionResult> OnPostReadAsync([FromForm] string? reading)
    {
        var ct = HttpContext.RequestAborted;
        if (await DescribeAsync(ct) is not { } file) return Page();
        if (ReadingForms.Carried(reading) is not { } confirmed) { View = Shown(file, file.Choices, refused: "The reading did not arrive: show what it gives again."); return Page(); }
        try
        {
            var asked = new ProjectFromExport((Project ?? "").Trim().ToLowerInvariant(), (Name ?? "").Trim(), string.IsNullOrWhiteSpace(Base) ? null : Base.Trim(), string.IsNullOrWhiteSpace(Description) ? null : Description.Trim(),
                string.IsNullOrWhiteSpace(Home) ? null : Home.Trim(), null, null, [Waits!], [file.System]);
            var started = await api.StartProjectAsync(Login, asked, null, dryRun: false, ct, new ConfirmedReadings(new Dictionary<string, ReadingChoices> { [file.System] = confirmed }));
            return Redirect("/p/" + Uri.EscapeDataString(started!.Project.Project) + "/build");
        }
        catch (AlignmentApiException said) when (!said.Unreachable && said.Status != global::System.Net.HttpStatusCode.Unauthorized)
        {
            View = Shown(file, confirmed.Fields, refused: "The project was not started. " + said.Message, recordIs: confirmed.RecordIs);
            return Page();
        }
    }
}
