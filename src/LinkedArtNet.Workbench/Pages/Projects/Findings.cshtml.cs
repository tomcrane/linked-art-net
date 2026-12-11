using System.Net;
using System.Text;
using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Workbench.Services;
using Microsoft.AspNetCore.Mvc;

namespace LinkedArtNet.Workbench.Pages.Projects;

/// <summary>
/// The cataloguers' list (design doc 12 section 14.4; the owner, 2026-11-19: "our page of source fixes - cataloguer makes a note a
/// record needs fixing"): things a source record could say better, a row a finding, one record's rows together. Worked together,
/// each row is marked mended or declined here; worked apart, the open rows are exported as a spreadsheet and marked sent.
/// Behind the API since 2026-12-11.
/// </summary>
public sealed class FindingsModel(IAlignmentApi api) : BackendProjectPageModel(api)
{
    /// <summary>Which rows: a status, or "all"; the open ones when not given.</summary>
    [BindProperty(SupportsGet = true)] public string? Status { get; set; }
    public IReadOnlyList<FindingRow> Findings { get; private set; } = [];
    public IReadOnlyDictionary<string, int> Counts { get; private set; } = new Dictionary<string, int>();
    public string? Message { get; private set; }
    public string Showing { get; private set; } = "open";
    /// <summary>The names joined at a hyphen at the desk: not the cataloguers' errors (the catalogue has the hyphen; the export lost it), listed here for whoever makes the next export.</summary>
    public IReadOnlyList<JoinedName> HyphenatedNames { get; private set; } = [];

    private static bool Said(AlignmentApiException said) => said.Status is HttpStatusCode.NotFound or HttpStatusCode.Conflict or HttpStatusCode.BadRequest or HttpStatusCode.ServiceUnavailable;

    public async Task OnGetAsync()
    {
        Message = TakeFlash();
        var listed = await Api.FindingsAsync(Reviewer, Dataset, Status, HttpContext.RequestAborted);
        (Showing, Counts, Findings, HyphenatedNames) = (listed.Showing, listed.Counts, listed.Items, listed.JoinedNames);
    }

    /// <summary>Take a joined name back: its headings are read again, split as the rules alone split them.</summary>
    public async Task<IActionResult> OnPostUnjoinAsync(string name)
    {
        try { return Flash((await Api.UnjoinNameAsync(Reviewer, Dataset, name, HttpContext.RequestAborted)).Said, new { dataset = Dataset, status = Status }); }
        catch (AlignmentApiException said) when (Said(said)) { return Flash(said.Message, new { dataset = Dataset, status = Status }); }
    }

    public async Task<IActionResult> OnPostStatusAsync(long id, string status, string? note)
    {
        try { return Flash((await Api.SetFindingStatusAsync(Reviewer, Dataset, new FindingStatus(id, status, note), HttpContext.RequestAborted)).Said, new { dataset = Dataset, status = Status }); }
        catch (AlignmentApiException said) when (Said(said)) { return Flash(said.Message, new { dataset = Dataset, status = Status }); }
    }

    /// <summary>The open rows as a spreadsheet, and each marked sent with the date: for a cataloguer who works from the file.</summary>
    public async Task<IActionResult> OnPostExportAsync()
    {
        IReadOnlyList<FindingRow> sent;
        try { sent = (await Api.SendOpenFindingsAsync(Reviewer, Dataset, HttpContext.RequestAborted)).Items; }
        catch (AlignmentApiException said) when (Said(said)) { return Flash(said.Message, new { dataset = Dataset, status = Status }); }
        if (sent.Count == 0) return Flash("There is nothing open to export.", new { dataset = Dataset, status = Status });
        static string Cell(string? x) => "\"" + (x ?? "").Replace("\"", "\"\"") + "\"";
        var csv = new StringBuilder("system,record,title,date,field,value,kind,suggestion,why,raised by,raised,link\r\n");
        foreach (var f in sent)
            csv.Append(string.Join(',', new[] { f.SystemName, f.Record, f.Title, f.Date, f.FieldName, f.Value, f.Kind, f.Suggestion, f.Why, f.RaisedBy, f.RaisedAt.ToString("yyyy-MM-dd"), f.RecordUrl }.Select(Cell))).Append("\r\n");
        // a byte order mark, so that a spreadsheet reads the accents
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray(), "text/csv", $"{Dataset}-for-cataloguers-{DateTime.UtcNow:yyyyMMdd}.csv");
    }
}
