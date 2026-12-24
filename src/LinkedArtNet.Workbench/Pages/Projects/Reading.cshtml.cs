using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Workbench.Services;
using Microsoft.AspNetCore.Mvc;

namespace LinkedArtNet.Workbench.Pages.Projects;

/// <summary>
/// HOW IS THIS FILE READ?, for a project that exists (the owner, 2026-12-24). With "file": a file waiting in the person's
/// incoming folder that is neither MARC nor EAD, to be added as the source "system"; reading it adds it. Without: the
/// source "system" as the project reads it now, to be seen and changed; reading it again collects the source again. Either
/// way the reading is tried first, and what is read is the reading that was shown.
/// </summary>
public sealed class ReadingModel(IAlignmentApi api) : BackendProjectPageModel(api)
{
    [BindProperty(SupportsGet = true)] public string? System { get; set; }
    /// <summary>The waiting file, by its name ("file" in the address).</summary>
    [BindProperty(SupportsGet = true, Name = "file")] public string? Waits { get; set; }

    public FileReadingView? View { get; private set; }
    /// <summary>Why there is nothing to show: no such file, no such source.</summary>
    public string? Said { get; private set; }

    private bool Waiting => !string.IsNullOrWhiteSpace(Waits);

    private async Task<FileReading?> DescribeAsync(CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(System)) { Said = "No source system was named."; return null; }
        try { return Waiting ? await Api.IncomingReadingAsync(Reviewer, Waits!, System, Dataset, ct) : await Api.SourceReadingAsync(Reviewer, Dataset, System, ct); }
        catch (AlignmentApiException said) when (!said.Unreachable && said.Status != global::System.Net.HttpStatusCode.Unauthorized) { Said = said.Message; return null; }
    }

    private FileReadingView Shown(FileReading file, IReadOnlyList<FieldChoice> choices, ReadingTrial? trial = null, ReadingChoices? tried = null, string? refused = null, string? recordIs = null) => new()
    {
        File = file, Choices = choices, Trial = trial, Tried = tried, Refused = refused, RecordIs = recordIs ?? tried?.RecordIs ?? file.RecordIs, Changing = !Waiting,
        Purpose = Waiting ? $"as a source of this project that it does not have yet, named \"{file.System}\"" : $"as this project's source \"{file.System}\"",
        BackAddress = $"/p/{Dataset}/settings#files", BackSays = "The files the project is read from",
        May = Can(Roles.Operator),
        Carried = new Dictionary<string, string?> { ["system"] = file.System, ["file"] = Waiting ? Waits : null },
    };

    public async Task OnGetAsync()
    {
        if (await DescribeAsync(HttpContext.RequestAborted) is { } file) View = Shown(file, file.Choices, refused: TakeFlash());
    }

    /// <summary>"Show what this reading gives": the choices are tried and the page shown again with what they give. Nothing is saved.</summary>
    public async Task<IActionResult> OnPostTryAsync([FromForm] List<ReadingForms.FieldForm> rows, [FromForm] string? recordIs)
    {
        var ct = HttpContext.RequestAborted;
        if (!Can(Roles.Operator)) return Forbid();
        if (await DescribeAsync(ct) is not { } file) return Page();
        var reading = ReadingForms.Choices(rows, recordIs);
        try
        {
            var trial = Waiting ? await Api.TryIncomingReadingAsync(Reviewer, Waits!, System, Dataset, reading, ct) : await Api.TrySourceReadingAsync(Reviewer, Dataset, file.System, reading, ct);
            View = Shown(file, reading.Fields, trial, reading);
        }
        catch (AlignmentApiException said) when ((int)said.Status is 400 or 404 or 409) { View = Shown(file, reading.Fields, refused: said.Message, recordIs: reading.RecordIs); }
        return Page();
    }

    /// <summary>"Read the file this way": the reading that was shown is saved as the source's rules and the file read by it.</summary>
    public async Task<IActionResult> OnPostReadAsync([FromForm] string? reading)
    {
        var ct = HttpContext.RequestAborted;
        if (!Can(Roles.Operator)) return Forbid();
        if (ReadingForms.Carried(reading) is not { } confirmed || string.IsNullOrWhiteSpace(System)) return Flash("The reading did not arrive: show what it gives again.", new { dataset = Dataset, system = System, file = Waits });
        try
        {
            if (Waiting) await Api.AddExportAsync(Reviewer, Dataset, System, null, [Waits!], null, dryRun: false, ct, confirmed);
            else await Api.ChangeSourceReadingAsync(Reviewer, Dataset, System, confirmed, ct);
            return Redirect($"/p/{Uri.EscapeDataString(Dataset)}/build");
        }
        catch (AlignmentApiException said) when ((int)said.Status is 400 or 404 or 409 or 413)
        {
            if (await DescribeAsync(ct) is { } file) View = Shown(file, confirmed.Fields, refused: "The file was not read. " + said.Message, recordIs: confirmed.RecordIs);
            return Page();
        }
    }
}
