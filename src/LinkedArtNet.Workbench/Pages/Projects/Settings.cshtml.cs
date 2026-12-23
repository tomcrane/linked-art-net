using System.Text.Json;
using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Workbench.Services;
using Microsoft.AspNetCore.Mvc;

namespace LinkedArtNet.Workbench.Pages.Projects;

/// <summary>A project's settings, for whoever runs it: the rules, the runs, what the store holds (moved from the front page, 2026-12-14). Behind the API (piece 3 of the split): everything here is asked of the back end.</summary>
public sealed class SettingsModel(IAlignmentApi api) : BackendProjectPageModel(api)
{
    // the rules the page offers to replace the project's with, and compares them to (the first library's; to become a choice among the starting rules)
    private const string LibraryRules = "pmc-library";
    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    protected override bool NeedsFigures => true;
    public ProjectFigures Counts => Project.Figures;
    public IReadOnlyList<Run> Runs { get; private set; } = [];
    public string ManifestJson { get; private set; } = "";
    public string? ManifestError { get; private set; }
    /// <summary>What the project is being read with right now, in a sentence: no manifest, the toolkit's current PMC library rules, or the project's own with how they differ.</summary>
    public string RulesInEffect { get; private set; } = "";
    public string? HomePlace { get; private set; }
    /// <summary>The nations and countries the gazetteer has, offered as the field is typed in.</summary>
    public IReadOnlyList<HomePlace> HomePlaces { get; private set; } = [];

    /// <summary>The systems the project is read from, each with its export's files, and what the person may add; null where the back end did not say.</summary>
    public ProjectExports? Exports { get; private set; }
    /// <summary>What the adding of a file said, where it was refused (the relay's own message, said once).</summary>
    public string? FilesSaid { get; private set; }

    public async Task OnGetAsync(string? message = null)
    {
        var ct = HttpContext.RequestAborted;
        FilesSaid = TempData[NewProjectUpload.FilesSaid] as string;
        ManifestError = message ?? TakeFlash();
        try { Exports = await Api.ProjectExportsAsync(Reviewer, Dataset, ct); }
        catch (AlignmentApiException said) when (!said.Unreachable) { Exports = null; }
        Runs = await Api.RunsAsync(Reviewer, Dataset, 8, ct);
        var rules = await Api.RulesAsync(Reviewer, Dataset, LibraryRules, ct);
        ManifestJson = JsonSerializer.Serialize(rules.Rules, Indented);
        HomePlaces = await Api.HomePlacesAsync(ct);
        HomePlace = rules.Rules.ValueKind == JsonValueKind.Object && rules.Rules.TryGetProperty("homePlace", out var hp) && hp.ValueKind == JsonValueKind.String ? hp.GetString() : null;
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

    /// <summary>Where home is, by itself (the owner, 2026-12-23): one field of the rules, set without reading the JSON. Empty takes it away.</summary>
    public async Task<IActionResult> OnPostHomeAsync(string? home)
    {
        var rules = await Api.RulesAsync(Reviewer, Dataset, LibraryRules, HttpContext.RequestAborted);
        var node = System.Text.Json.Nodes.JsonNode.Parse(rules.Rules.GetRawText())!.AsObject();
        home = string.IsNullOrWhiteSpace(home) ? null : home.Trim();
        if (home is null) node.Remove("homePlace"); else node["homePlace"] = home;
        using var changed = JsonDocument.Parse(node.ToJsonString());
        ProjectRules saved;
        try { saved = await Api.SaveRulesAsync(Reviewer, Dataset, new RulesChange(Rules: changed.RootElement.Clone()), HttpContext.RequestAborted); }
        catch (AlignmentApiException said) when (said.Status == System.Net.HttpStatusCode.Forbidden) { return Forbid(); }
        // the back end holds the name against the gazetteer; its refusal is said here in the page's own words
        catch (AlignmentApiException said) when (said.Status == System.Net.HttpStatusCode.BadRequest) { return Flash($"Where home is was not saved: the gazetteer has no nation, country, state, province or region named \"{home}\". Choose one from the list.", new { dataset = Dataset }); }
        // the name as it was saved: the gazetteer's own spelling of what was typed
        var kept = saved.Rules.ValueKind == JsonValueKind.Object && saved.Rules.TryGetProperty("homePlace", out var hp) && hp.ValueKind == JsonValueKind.String ? hp.GetString() : null;
        return Flash(kept is null ? "The project no longer says where home is." : $"Home is {kept}. Names already decided are not read again by this; the check of places matched outside the home country lists by it now.", new { dataset = Dataset });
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
