using System.Text.Json;
using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Workbench.Services;
using Microsoft.AspNetCore.Mvc;

namespace LinkedArtNet.Workbench.Pages.Projects;

/// <summary>A project's overview. Behind the API (piece 3 of the split): everything here is asked of the back end.</summary>
public sealed class HomeModel(IAlignmentApi api) : BackendProjectPageModel(api)
{
    // the rules the page offers to replace the project's with, and compares them to (the first library's; to become a choice among the starting rules)
    private const string LibraryRules = "pmc-library";
    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    protected override bool NeedsFigures => true;
    public IReadOnlyList<QueueCount> Queue => Project.Queue;
    public ProjectFigures Counts => Project.Figures;
    public IReadOnlyList<Run> Runs { get; private set; } = [];
    /// <summary>The project's recent hand changes, newest first: notes written by the audit (label, class, identifiers, merges, reopens) and decisions a person made at the desk (doc 12 section 13, item 1).</summary>
    public IReadOnlyList<(DateTimeOffset When, string Who, string What, string Link, string LinkText)> RecentChanges { get; private set; } = [];
    public string ManifestJson { get; private set; } = "";
    public string? ManifestError { get; private set; }
    /// <summary>What the project is being read with right now, in a sentence: no manifest, the toolkit's current PMC library rules, or the project's own with how they differ.</summary>
    public string RulesInEffect { get; private set; } = "";

    public async Task OnGetAsync(string? message = null)
    {
        var ct = HttpContext.RequestAborted;
        ManifestError = message ?? TakeFlash();
        Runs = await Api.RunsAsync(Reviewer, Dataset, 8, ct);
        RecentChanges = [.. (await Api.ChangesAsync(Reviewer, Dataset, 30, ct)).Select(c => c.About == "string"
            ? (c.At, c.Who ?? "", c.What, $"/p/{Dataset}/review?id={c.Id}", "the string")
            : (c.At, c.Who ?? "", c.What, $"/p/{Dataset}/entity?id={Uri.EscapeDataString(c.Id)}", c.Label ?? c.Id))];
        var rules = await Api.RulesAsync(Reviewer, Dataset, LibraryRules, ct);
        ManifestJson = JsonSerializer.Serialize(rules.Rules, Indented);
        var when = $"saved {rules.UpdatedAt:yyyy-MM-dd HH:mm} UTC";
        var differences = rules.Differences ?? [];
        RulesInEffect = !rules.Saved ? "No manifest is saved: a string from any field may name anything, no field is read as qualified or made of parts, and all loaded indexes are consulted."
            : differences.Count == 0 ? $"The PMC library rules as the toolkit currently defines them ({when})."
            : $"This project's own rules ({when}). They differ from the toolkit's current PMC library rules: {string.Join("; ", differences)}.";
    }

    public async Task<IActionResult> OnPostManifestAsync(string manifest)
    {
        JsonElement rules;
        try { using var parsed = JsonDocument.Parse(manifest ?? ""); rules = parsed.RootElement.Clone(); }
        catch (JsonException e) { return Flash("The manifest is not valid JSON: " + e.Message, new { dataset = Dataset }); }
        return await SaveAsync(new RulesChange(Rules: rules), "Manifest saved.");
    }

    public Task<IActionResult> OnPostPmcRulesAsync() => SaveAsync(new RulesChange(StartFrom: LibraryRules), "The PMC library rules are in place for this project.");

    private async Task<IActionResult> SaveAsync(RulesChange change, string done)
    {
        try { await Api.SaveRulesAsync(Reviewer, Dataset, change, HttpContext.RequestAborted); }
        catch (AlignmentApiException said) when (said.Status == System.Net.HttpStatusCode.Forbidden) { return Forbid(); }
        catch (AlignmentApiException said) when (said.Status == System.Net.HttpStatusCode.BadRequest) { return Flash("The manifest was not saved. " + said.Message, new { dataset = Dataset }); }
        return Flash(done, new { dataset = Dataset });
    }
}
