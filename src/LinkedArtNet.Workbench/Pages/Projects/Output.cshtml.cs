using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Workbench.Services;
using Microsoft.AspNetCore.Mvc;

namespace LinkedArtNet.Workbench.Pages.Projects;

/// <summary>
/// WHAT WAS WRITTEN, TO LOOK THROUGH (the owner, 2026-12-21: "some way of exploring what the platform has just created"):
/// the project's written outputs; one of them by kind, by label and from its top sets; one document as a reading or as its
/// JSON, with what it is in and what points at it. Everything is asked of the back end, which holds the folders.
/// </summary>
public sealed class OutputModel(IAlignmentApi api) : BackendProjectPageModel(api)
{
    public const int PageSize = 100;

    [BindProperty(SupportsGet = true)] public string? Folder { get; set; }
    /// <summary>The document to show: its address, or its path below the project's address.</summary>
    [BindProperty(SupportsGet = true)] public string? Id { get; set; }
    /// <summary>"json" for the document as it was written; anything else, the reading.</summary>
    [BindProperty(SupportsGet = true)] public string? View { get; set; }
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public string? Kind { get; set; }
    /// <summary>With <see cref="Of"/>: all the documents of that kind that point at this one by this property.</summary>
    [BindProperty(SupportsGet = true)] public string? By { get; set; }
    [BindProperty(SupportsGet = true)] public string? Of { get; set; }
    [BindProperty(SupportsGet = true)] public int Offset { get; set; }
    /// <summary>"1": with what the document links to, one step out, each in a few lines.</summary>
    [BindProperty(SupportsGet = true)] public string? Pull { get; set; }
    public OutputPulled? Pulled { get; private set; }

    public IReadOnlyList<OutputFolder> Folders { get; private set; } = [];
    public OutputOverview? Overview { get; private set; }
    public OutputDocument? Document { get; private set; }
    public OutputPointing? Pointing { get; private set; }
    public LinkedArtView? Shows { get; private set; }
    public string? Problem { get; private set; }

    // ---- writing the output from here (the owner, 2026-12-23) ----
    public const string WriteKind = "write-output";
    /// <summary>The project's output profile: how many rows wait, and whether the export it is written from is where the back end reads exports.</summary>
    public OutputProfileView? Profile { get; private set; }
    /// <summary>The project's rules for descriptions of an archive that are not written, where it has an archive.</summary>
    public ArchiveLeaveOutView? LeaveOut { get; private set; }
    /// <summary>The project's latest writing asked for, running or ended; null when none is remembered.</summary>
    public Job? Writing { get; private set; }
    public IReadOnlyList<JobLine> WritingLines { get; private set; } = [];
    /// <summary>A writing is under way and no folder was asked for: the page shows the writing alone, not a folder half written.</summary>
    public bool OnlyWriting { get; private set; }
    public string? Said { get; private set; }
    /// <summary>How many names wait at the desk, and how many rows the checks list (null while they are being counted): said before a writing, which changes nothing of either.</summary>
    public long WaitingAtDesk { get; private set; }
    /// <summary>Of the waiting names, those set aside with a question: counted apart from the desk's.</summary>
    public long SetAsideAtDesk { get; private set; }
    /// <summary>The files the project's export is made of, where the back end says; empty where it does not.</summary>
    public IReadOnlyList<string> ExportFiles { get; private set; } = [];
    public int? WaitingAtChecks { get; private set; }
    public string? WritingFolder => Writing is { } j && j.Arguments.ValueKind == System.Text.Json.JsonValueKind.Object && j.Arguments.TryGetProperty("folder", out var f) ? f.GetString() : null;

    /// <summary>What the page needs to offer a writing, or to show the one under way. Not asked for beside one document.</summary>
    private async Task ReadWritingAsync(CancellationToken ct)
    {
        Profile = await Api.OutputProfileAsync(Reviewer, Dataset, null, ct);
        // what the project's rules leave out of an archive, said beside the button that writes it
        if (Profile is { Saved: true } && (Profile.Archive || Profile.Archives is { Count: > 0 }))
            try { LeaveOut = await Api.ArchiveLeaveOutAsync(Reviewer, Dataset, ct); } catch (AlignmentApiException) { }
        // what still waits for a person, as the front page counts it: the checks are not waited long for
        var checks = Api.ChecksAsync(Reviewer, Dataset, ct);
        // a name set aside with a question waits for an answer, not for the desk, and is said apart (a usability run, 2026-12-23)
        try { var stands = await Api.StandingAsync(Reviewer, Dataset, ct); SetAsideAtDesk = stands.SetAside; WaitingAtDesk = Math.Max(0, stands.Waiting - stands.SetAside); } catch (AlignmentApiException) { }
        // the files the export is, where it is a set of several: the page names them, not the list that holds their names
        try { if (Profile?.Export is { } named) ExportFiles = (await Api.ProjectExportsAsync(Reviewer, Dataset, ct)).Systems.FirstOrDefault(x => x.Export == named)?.Files ?? []; } catch (AlignmentApiException) { }
        try { if (await Task.WhenAny(checks, Task.Delay(TimeSpan.FromSeconds(3), ct)) == checks) WaitingAtChecks = (await checks).Checks.Where(c => c.Check != "work").Sum(c => c.Waiting); }
        catch (AlignmentApiException) { }
        var jobs = await Api.JobsAsync(Reviewer, Dataset, null, null, 30, ct);
        Writing = jobs.Items.Where(j => j.Kind == WriteKind).OrderByDescending(j => j.AskedAt).FirstOrDefault();
        if (Writing is { } job)
        {
            // one job asked for by its name has its progress; its last lines say what it is doing or what it did
            Writing = job = await Api.JobAsync(Reviewer, job.Id, ct);
            WritingLines = await Api.LinesAsync(Reviewer, job.Id, Math.Max(0, job.Lines - 8), null, ct);
        }
    }

    /// <summary>
    /// "Write the output": the job asked for, with the export the build left and a NEW folder named by the date and time.
    /// A folder is never written into twice from here: an earlier writing, and any kept version, stays as it is.
    /// </summary>
    public async Task<IActionResult> OnPostWriteAsync()
    {
        var ct = HttpContext.RequestAborted;
        if (!Can(Roles.Operator)) return Forbid();
        await ReadWritingAsync(ct);
        if (Writing is { Ended: false }) return Flash("A writing is already under way.", new { dataset = Dataset, folder = (string?)null });
        if (Profile is not { Saved: true, ExportState: "ready", Export: { } export, System: { } system }) return Flash("The output cannot be written from here yet: see below.", new { dataset = Dataset, folder = (string?)null });
        var folder = DateTime.Now.ToString("yyyy-MM-dd-HHmmss");
        if ((await Api.OutputFoldersAsync(Reviewer, Dataset, ct)).Any(f => string.Equals(f.Name, folder, StringComparison.OrdinalIgnoreCase)))
            return Flash($"There is already a folder {folder}: press again in a moment.", new { dataset = Dataset, folder = (string?)null });
        try
        {
            await Api.AskAsync(Reviewer, new JobRequest(WriteKind, Dataset, System.Text.Json.JsonSerializer.SerializeToElement(new { export, folder, system, use = "full" })), ct);
        }
        catch (AlignmentApiException said) when (!said.Unreachable) { return Flash($"The writing was not started. {said.Message}", new { dataset = Dataset, folder = (string?)null }); }
        return Flash($"The writing has started, into a new folder, {folder}.", new { dataset = Dataset, folder = (string?)null });
    }
    public bool AsJson => string.Equals(View, "json", StringComparison.OrdinalIgnoreCase);

    /// <summary>A document's address as this page names it: what follows the project's own address, which keeps the link short.</summary>
    public string Short(string address, string identifierBase) => address.StartsWith(identifierBase, StringComparison.Ordinal) ? address[identifierBase.Length..].TrimStart('/') : address;

    public string PageOf(string address, string identifierBase, string? view = null) =>
        $"/p/{Uri.EscapeDataString(Dataset)}/output/{Uri.EscapeDataString(Folder!)}?id={Uri.EscapeDataString(Short(address, identifierBase))}" + (view is null ? "" : "&view=" + view);

    public async Task<IActionResult> OnGetAsync()
    {
        var ct = HttpContext.RequestAborted;
        Folders = await Api.OutputFoldersAsync(Reviewer, Dataset, ct);
        Said = TakeFlash();
        if (string.IsNullOrWhiteSpace(Id)) await ReadWritingAsync(ct);
        // one output, or none named: the latest written is the one to look through
        if (Folder is null)
        {
            // while a writing goes, the newest folder is the one being filled: the page shows the writing, not half an output
            if (Writing is { Ended: false }) { OnlyWriting = true; return Page(); }
            if (Folders.Count == 0) return Page();
            Folder = Folders[0].Name;
        }
        try
        {
            if (string.IsNullOrWhiteSpace(Id)) { Overview = await Api.OutputAsync(Reviewer, Dataset, Folder, Q, string.IsNullOrWhiteSpace(Kind) ? null : Kind, ct); return Page(); }
            Document = await Api.OutputDocumentAsync(Reviewer, Dataset, Folder, Id, ct);
            var (identifierBase, view) = (Document.IdentifierBase, AsJson ? "json" : null);
            Shows = new LinkedArtView(identifierBase, Document.Document.Address, address => PageOf(address, identifierBase, view), Document.Missing.ToHashSet(StringComparer.Ordinal));
            if (Pull == "1") Pulled = await Api.OutputPulledAsync(Reviewer, Dataset, Folder, Id, ct);
            if (!string.IsNullOrWhiteSpace(By) && !string.IsNullOrWhiteSpace(Of))
                Pointing = await Api.OutputPointingAsync(Reviewer, Dataset, Folder, Id, By, Of, Math.Max(0, Offset), PageSize, ct);
        }
        catch (AlignmentApiException said) when (said.Status == System.Net.HttpStatusCode.Conflict)
        {
            // the folder's index is being made: the overview says so, and is where to wait
            Overview = await Api.OutputAsync(Reviewer, Dataset, Folder, null, null, ct);
        }
        catch (AlignmentApiException said) when (said.Status == System.Net.HttpStatusCode.NotFound) { Problem = said.Message; }
        return Page();
    }
}
