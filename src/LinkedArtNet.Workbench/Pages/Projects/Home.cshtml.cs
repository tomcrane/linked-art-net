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
    public IReadOnlyList<(DateTimeOffset When, string Who, string What, string Link, string LinkText)> RecentChanges { get; private set; } = [];
    public string? Message { get; private set; }
    /// <summary>The project's build, where one was asked for through the back end and has not run to its end: "running", "families" (it stopped for them) or "stopped".</summary>
    public string? BuildStands { get; private set; }

    public long Names => Stands.ByRules + Stands.ByPeople + Stands.Own + Stands.Waiting;
    public string Share(long part) => Names == 0 ? "0%" : (100.0 * part / Names).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "%";

    public double? PerCard => Stands.Waiting - Stands.SetAside > 0 ? (double)Stands.WaitingByField.Sum(f => f.Records) / (Stands.Waiting - Stands.SetAside) : null;
    /// <summary>"families" where some family not looked at would settle as much as ten desk cards; "desk" where none would; null where it is not counted yet.</summary>
    public string? GoesFurthest => Stands.Families is { Worth: { } worth } ? worth > 0 ? "families" : Stands.Waiting > 0 ? "desk" : null : null;

    public async Task OnGetAsync()
    {
        var ct = HttpContext.RequestAborted;
        Message = TakeFlash();
        var standing = Api.StandingAsync(Reviewer, Dataset, ct);
        var checks = Api.ChecksAsync(Reviewer, Dataset, ct);
        var changes = Api.ChangesAsync(Reviewer, Dataset, 30, ct);
        Stands = await standing;
        try
        {
            if ((await Api.JobsAsync(Reviewer, Dataset, null, null, 50, ct)).Items.Where(j => j.Kind == BuildModel.BuildKind).OrderByDescending(j => j.AskedAt).FirstOrDefault() is { } build)
            {
                var result = build.Result is { ValueKind: System.Text.Json.JsonValueKind.Object } r ? r : (System.Text.Json.JsonElement?)null;
                BuildStands = !build.Ended ? "running"
                    : build.State != "done" ? "stopped"
                    : result is { } done && done.TryGetProperty("waitingFor", out var w) && w.ValueKind == System.Text.Json.JsonValueKind.String ? w.GetString() : null;
            }
        }
        catch (AlignmentApiException) { }
        // the checks are counted over the whole project the first time and held after: the page does not wait long for them
        try { if (await Task.WhenAny(checks, Task.Delay(TimeSpan.FromSeconds(3), ct)) == checks) Checks = await checks; }
        catch (AlignmentApiException) { }
        RecentChanges = [.. (await changes).Select(c => c.About == "string"
            ? (c.At, c.Who ?? "", c.What, $"/p/{Dataset}/review?id={c.Id}", "the string")
            : (c.At, c.Who ?? "", c.What, $"/p/{Dataset}/entity?id={Uri.EscapeDataString(c.Id)}", c.Label ?? c.Id))];
    }
}
