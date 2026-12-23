using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Workbench.Services;
using Microsoft.AspNetCore.Mvc;

namespace LinkedArtNet.Workbench.Pages.Projects;

/// <summary>
/// WHAT EACH FIELD BECOMES (the owner, 2026-12-23): the project's output profile, drafted when the project was built, as a
/// table a person reads: each field of the export, how many records have it, a sample, and what it becomes in the Linked Art.
/// The rows nobody has decided come first, each with a choice; a decided row can be opened again. The page knows nothing of
/// what a field may become: the back end says, and refuses what cannot stand.
/// </summary>
public sealed class OutputProfileModel(IAlignmentApi api) : BackendProjectPageModel(api)
{
    [BindProperty(SupportsGet = true)] public string? System { get; set; }
    /// <summary>A decided row opened to be changed, by its place in the profile.</summary>
    [BindProperty(SupportsGet = true)] public int? Change { get; set; }

    public OutputProfileView Profile { get; private set; } = null!;
    public string? Said { get; private set; }
    public string? Refused { get; private set; }
    /// <summary>What the person chose, kept when the back end refuses, so that nothing typed is lost.</summary>
    public Dictionary<int, RowForm> Typed { get; } = [];

    public sealed class RowForm
    {
        public int Index { get; set; }
        public string Field { get; set; } = "";
        public string? Code { get; set; }
        public string? As { get; set; }
        public string? Kind { get; set; }
        public string? Label { get; set; }
        public string? On { get; set; }
        public string? Reason { get; set; }
        /// <summary>What the row was when the page was made: a row left as it was is not sent.</summary>
        public string? Was { get; set; }
    }

    public IEnumerable<OutputProfileRow> Undecided => Profile.Rows.Where(r => r.As is null);
    public IEnumerable<OutputProfileRow> Decided => Profile.Rows.Where(r => r.As is not null);
    public bool Editing(OutputProfileRow r) => Can(Roles.Operator) && r.Changeable && (r.As is null || r.Index == Change);

    /// <summary>A kind of thing in a few words: what the back end says it means, up to its first colon.</summary>
    public static string Short(OutputProfileKind k) => k.Means.Split(':')[0].Trim();
    public string Means(string? @as) => Profile.Kinds.FirstOrDefault(k => k.As == @as) is { } k ? Short(k) : @as ?? "";

    /// <summary>A row's state in one string: what a form's row is compared with to tell whether the person changed it.</summary>
    public static string State(string? @as, string? kind, string? on, string? reason, string? label = null) => $"{@as}|{kind}|{on}|{reason}|{(@as == "statement" ? label : null)}";

    public async Task OnGetAsync()
    {
        Profile = await Api.OutputProfileAsync(Reviewer, Dataset, string.IsNullOrWhiteSpace(System) ? null : System, HttpContext.RequestAborted);
        Said = TakeFlash();
    }

    public async Task<IActionResult> OnPostAsync([FromForm] List<RowForm> rows)
    {
        var ct = HttpContext.RequestAborted;
        if (!Can(Roles.Operator)) return Forbid();
        static string? T(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
        // a row left undecided is as it was, whatever else its row of the form holds
        var changed = rows.Where(r => (T(r.As) is null ? State(null, null, null, null) : State(T(r.As), T(r.Kind), T(r.On), T(r.Reason), T(r.Label))) != (r.Was ?? "")).ToList();
        if (changed.Count == 0) return Flash("Nothing was changed.", new { dataset = Dataset, system = System });
        try
        {
            await Api.DecideOutputRowsAsync(Reviewer, Dataset, new OutputProfileChange(string.IsNullOrWhiteSpace(System) ? null : System,
                [.. changed.Select(r => new OutputRowChange(r.Index, r.Field, T(r.Code), T(r.As), T(r.Kind), T(r.Label), T(r.On), null, T(r.Reason)))]), ct);
        }
        catch (AlignmentApiException said) when ((int)said.Status is 400 or 404)
        {
            // nothing was saved: the page again with what was chosen, and why it could not stand
            Profile = await Api.OutputProfileAsync(Reviewer, Dataset, string.IsNullOrWhiteSpace(System) ? null : System, ct);
            Refused = said.Message;
            foreach (var r in rows) Typed[r.Index] = r;
            return Page();
        }
        var decided = changed.Count(r => T(r.As) is not null);
        return Flash(decided == changed.Count ? $"{decided} row{(decided == 1 ? "" : "s")} decided. The next writing of the output reads the profile as it now stands."
            : $"{changed.Count} row{(changed.Count == 1 ? "" : "s")} changed ({changed.Count - decided} made undecided again).", new { dataset = Dataset, system = System });
    }
}
