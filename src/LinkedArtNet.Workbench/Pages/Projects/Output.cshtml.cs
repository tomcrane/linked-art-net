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
    public bool AsJson => string.Equals(View, "json", StringComparison.OrdinalIgnoreCase);

    /// <summary>A document's address as this page names it: what follows the project's own address, which keeps the link short.</summary>
    public string Short(string address, string identifierBase) => address.StartsWith(identifierBase, StringComparison.Ordinal) ? address[identifierBase.Length..].TrimStart('/') : address;

    public string PageOf(string address, string identifierBase, string? view = null) =>
        $"/p/{Uri.EscapeDataString(Dataset)}/output/{Uri.EscapeDataString(Folder!)}?id={Uri.EscapeDataString(Short(address, identifierBase))}" + (view is null ? "" : "&view=" + view);

    public async Task<IActionResult> OnGetAsync()
    {
        var ct = HttpContext.RequestAborted;
        Folders = await Api.OutputFoldersAsync(Reviewer, Dataset, ct);
        // one output, or none named: the latest written is the one to look through
        if (Folder is null)
        {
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
