using System.Text.Json;
using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Workbench.Services;
using Microsoft.AspNetCore.Mvc;

namespace LinkedArtNet.Workbench.Pages.Projects;

/// <summary>
/// THE BUILD OF A PROJECT, FOLLOWED (the owner, 2026-12-23): the job "build-project" asked for when the project was started
/// from the workbench, as it goes; where it stops for the families of names, the way on; where it failed, the way to take
/// it up again. One build at a time, and the latest asked for is the one shown.
/// </summary>
public sealed class BuildModel(IAlignmentApi api) : BackendProjectPageModel(api)
{
    public const string BuildKind = "build-project";
    public Job? Build { get; private set; }
    public IReadOnlyList<JobLine> Lines { get; private set; } = [];
    public string? Said { get; private set; }

    private static string? Text(JsonElement? of, string name) => of is { ValueKind: JsonValueKind.Object } o && o.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
    /// <summary>The build ran to its end and left nothing to take up.</summary>
    public bool Completed => Build is { State: "done", Result: { ValueKind: JsonValueKind.Object } r } && r.TryGetProperty("completed", out var c) && c.ValueKind == JsonValueKind.True;
    /// <summary>What the build stopped for a person to do ("families"); null when it did not.</summary>
    public string? WaitingFor => Build is { State: "done" } ? Text(Build.Result, "waitingFor") : null;
    public string? Export => Text(Build?.Arguments, "export");
    /// <summary>A figure of the build's result, by the path of names to it; null where the build did not say.</summary>
    public long? Figure(params string[] path)
    {
        if (Build?.Result is not { } at) return null;
        foreach (var name in path) { if (at.ValueKind != JsonValueKind.Object || !at.TryGetProperty(name, out at)) return null; }
        return at.ValueKind == JsonValueKind.Number && at.TryGetInt64(out var n) ? n : null;
    }

    private async Task ReadAsync(CancellationToken ct)
    {
        var jobs = await Api.JobsAsync(Reviewer, Dataset, null, null, 50, ct);
        if (jobs.Items.Where(j => j.Kind == BuildKind).OrderByDescending(j => j.AskedAt).FirstOrDefault() is not { } latest) return;
        Build = await Api.JobAsync(Reviewer, latest.Id, ct);
        Lines = await Api.LinesAsync(Reviewer, latest.Id, Math.Max(0, Build.Lines - 10), null, ct);
    }

    public async Task OnGetAsync()
    {
        Said = TakeFlash();
        await ReadAsync(HttpContext.RequestAborted);
    }

    /// <summary>
    /// "Carry on with the build": the build asked for again from the reconcile, after the families have been looked at; or,
    /// where it failed or was stopped, from the step it was in. The same export, the same project.
    /// </summary>
    public async Task<IActionResult> OnPostCarryOnAsync()
    {
        var ct = HttpContext.RequestAborted;
        if (!Can(Roles.Operator)) return Forbid();
        await ReadAsync(ct);
        if (Build is not { Ended: true } || Export is not { } export) return Flash("There is no build to carry on.", new { dataset = Dataset });
        if (Completed) return Flash("The build ran to its end: there is nothing to carry on.", new { dataset = Dataset });
        var from = WaitingFor == "families" ? "reconcile" : Build.Step;
        try
        {
            await Api.AskAsync(Reviewer, new JobRequest(BuildKind, Dataset, JsonSerializer.SerializeToElement(from is null ? (object)new { export } : new { export, from })), ct);
        }
        catch (AlignmentApiException said) when (!said.Unreachable) { return Flash($"The build was not carried on. {said.Message}", new { dataset = Dataset }); }
        return Flash(from is null ? "The build has started again." : $"The build goes on, from the step \"{from}\".", new { dataset = Dataset });
    }
}
