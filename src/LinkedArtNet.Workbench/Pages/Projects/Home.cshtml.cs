using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Workbench.Services;

namespace LinkedArtNet.Workbench.Pages.Projects;

/// <summary>
/// A PROJECT'S FRONT PAGE, for the person who comes to work on it (designed with the owner, 2026-12-14): where the project stands, the
/// journey it is on, and the ways in to the work that is open, each with what waits there. What its owner runs is on the settings page.
/// </summary>
public sealed class HomeModel(IAlignmentApi api) : BackendProjectPageModel(api)
{
    public Standing Stands { get; private set; } = null!;
    /// <summary>The checks' counts; null where they did not come in time (they are counted behind the page and held).</summary>
    public ChecksSummary? Checks { get; private set; }
    public IReadOnlyList<Run> Runs { get; private set; } = [];
    public IReadOnlyList<(DateTimeOffset When, string Who, string What, string Link, string LinkText)> RecentChanges { get; private set; } = [];
    public string? Message { get; private set; }

    public long Names => Stands.ByRules + Stands.ByPeople + Stands.Own + Stands.Waiting;
    public string Share(long part) => Names == 0 ? "0%" : (100.0 * part / Names).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "%";

    /// <summary>Records settled by one decision, on average, at the families and at the desk: what the page goes by to say where a decision goes furthest.</summary>
    public double? PerFamily => Stands.Families is { Waiting: > 0 } f ? (double)f.WaitingRecords / f.Waiting : null;
    public double? PerCard => Stands.Waiting > 0 ? (double)Stands.WaitingByField.Sum(f => f.Records) / Stands.Waiting : null;
    /// <summary>"families" or "desk" where one decision there reaches at least twice the records of one at the other; null where neither does, or one is not known.</summary>
    public string? GoesFurthest => PerFamily is { } family && PerCard is { } card ? family >= 2 * card ? "families" : card >= 2 * family ? "desk" : null : null;

    public async Task OnGetAsync()
    {
        var ct = HttpContext.RequestAborted;
        Message = TakeFlash();
        var standing = Api.StandingAsync(Reviewer, Dataset, ct);
        var checks = Api.ChecksAsync(Reviewer, Dataset, ct);
        var runs = Api.RunsAsync(Reviewer, Dataset, 1, ct);
        var changes = Api.ChangesAsync(Reviewer, Dataset, 30, ct);
        Stands = await standing;
        // the checks are counted over the whole project the first time and held after: the page does not wait long for them
        try { if (await Task.WhenAny(checks, Task.Delay(TimeSpan.FromSeconds(3), ct)) == checks) Checks = await checks; }
        catch (AlignmentApiException) { }
        Runs = await runs;
        RecentChanges = [.. (await changes).Select(c => c.About == "string"
            ? (c.At, c.Who ?? "", c.What, $"/p/{Dataset}/review?id={c.Id}", "the string")
            : (c.At, c.Who ?? "", c.What, $"/p/{Dataset}/entity?id={Uri.EscapeDataString(c.Id)}", c.Label ?? c.Id))];
    }
}
