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
    /// <summary>A file added to the project being read, and the names it brought being matched: followed here as the build is.</summary>
    public const string AddKind = "add-export", MatchKind = "match-new";
    public Job? Build { get; private set; }
    /// <summary>The latest "add-export" or "match-new" asked for AFTER the latest build; null where the build is the latest thing.</summary>
    public Job? Since { get; private set; }
    public IReadOnlyList<JobLine> SinceLines { get; private set; } = [];
    public bool SinceDone => Since is { State: "done" };
    /// <summary>A figure of what was done since the build, by its name; null where it did not say.</summary>
    public long? SinceFigure(string name) => Since?.Result is { ValueKind: JsonValueKind.Object } r && r.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt64(out var n) ? n : null;
    public string? SinceText(string name) => Text(Since?.Result, name) ?? Text(Since?.Arguments, name);
    /// <summary>The build never matched a name: it stopped for the families and was not carried on, or did not reach its end.</summary>
    public bool BuildUnfinished => Build is not null && Build.Ended && !Completed;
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
        var latest = jobs.Items.Where(j => j.Kind == BuildKind).OrderByDescending(j => j.AskedAt).FirstOrDefault();
        if (latest is not null)
        {
            Build = await Api.JobAsync(Reviewer, latest.Id, ct);
            Lines = await Api.LinesAsync(Reviewer, latest.Id, Math.Max(0, Build.Lines - 10), null, ct);
        }
        if (jobs.Items.Where(j => j.Kind is AddKind or MatchKind && (latest is null || j.AskedAt > latest.AskedAt)).OrderByDescending(j => j.AskedAt).FirstOrDefault() is { } since)
        {
            Since = await Api.JobAsync(Reviewer, since.Id, ct);
            SinceLines = await Api.LinesAsync(Reviewer, since.Id, Math.Max(0, Since.Lines - 10), null, ct);
        }
    }

    /// <summary>The build's arguments from the exports the project is read from NOW: a file added since is read with the rest, and a system added since is a system of the build.</summary>
    private async Task<Dictionary<string, string>?> NowAsync(CancellationToken ct)
    {
        IReadOnlyList<SystemExport> systems;
        try { systems = [.. (await Api.ProjectExportsAsync(Reviewer, Dataset, ct)).Systems.Where(s => s.Export is not null)]; }
        catch (AlignmentApiException said) when (!said.Unreachable) { systems = []; }
        var first = Text(Build?.Arguments, "system") ?? "library";
        if (Export is not { } export) return null;
        var asked = new Dictionary<string, string> { ["export"] = systems.FirstOrDefault(s => s.System == first)?.Export ?? export, ["system"] = first };
        var more = systems.Where(s => s.System != first).Select(s => $"{s.System}={s.Export}").ToList();
        if (more.Count > 0) asked["more"] = string.Join('|', more);
        else if (Text(Build?.Arguments, "more") is { } before) asked["more"] = before;
        return asked;
    }

    /// <summary>"Match the new names": the names a file added brought, which have no decision, are matched; nothing decided is touched.</summary>
    public async Task<IActionResult> OnPostMatchNewAsync()
    {
        var ct = HttpContext.RequestAborted;
        if (!Can(Roles.Operator)) return Forbid();
        try { await Api.AskAsync(Reviewer, new JobRequest(MatchKind, Dataset, JsonSerializer.SerializeToElement(new { })), ct); }
        catch (AlignmentApiException said) when (!said.Unreachable) { return Flash($"The matching was not started. {said.Message}", new { dataset = Dataset }); }
        return Flash("The new names are being matched.", new { dataset = Dataset });
    }

    /// <summary>"Read the files again": the reading of an added file that did not reach its end, asked for again as it was.</summary>
    public async Task<IActionResult> OnPostReadAgainAsync()
    {
        var ct = HttpContext.RequestAborted;
        if (!Can(Roles.Operator)) return Forbid();
        await ReadAsync(ct);
        if (Since is not { Ended: true, Kind: AddKind, Arguments: { } asked }) return Flash("There is no reading to take up again.", new { dataset = Dataset });
        try { await Api.AskAsync(Reviewer, new JobRequest(AddKind, Dataset, asked), ct); }
        catch (AlignmentApiException said) when (!said.Unreachable) { return Flash($"The files were not read again. {said.Message}", new { dataset = Dataset }); }
        return Flash("The files are being read again.", new { dataset = Dataset });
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
        if (Build is not { Ended: true } || await NowAsync(ct) is not { } asked) return Flash("There is no build to carry on.", new { dataset = Dataset });
        if (Completed) return Flash("The build ran to its end: there is nothing to carry on.", new { dataset = Dataset });
        var from = WaitingFor == "families" ? "reconcile" : Build.Step;
        try
        {
            if (from is not null) asked["from"] = from;
            await Api.AskAsync(Reviewer, new JobRequest(BuildKind, Dataset, JsonSerializer.SerializeToElement(asked)), ct);
        }
        catch (AlignmentApiException said) when (!said.Unreachable) { return Flash($"The build was not carried on. {said.Message}", new { dataset = Dataset }); }
        return Flash(from is null ? "The build has started again." : $"The build goes on, from the step \"{from}\".", new { dataset = Dataset });
    }
}
