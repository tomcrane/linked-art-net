using System.Collections.Concurrent;
using System.Reflection;
using Markdig;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LinkedArtNet.Workbench.Pages;

/// <summary>
/// The user guide (docs/13-workbench-guide.md) at /help and the worked scenarios (docs/16-workbench-scenarios.md) at /help/scenarios,
/// rendered from the copies embedded at build time so that the help a reviewer reads is the committed text and never a second one.
/// Headings carry ids ("the-desk", "holder-pair") for links from the pages; links between the two documents by file name are turned
/// into links between the two pages, and the scenarios' pictures (docs/img/scenarios) are served from the assembly beside them. Open
/// to anyone, since the question "what am I supposed to do here?" comes before signing in as often as after.
/// </summary>
[AllowAnonymous]
public sealed class HelpModel : PageModel
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder().UseAutoIdentifiers().UsePipeTables().Build();
    private static readonly IReadOnlyDictionary<string, string> Documents = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { [""] = "guide.md", ["scenarios"] = "scenarios.md" };
    private static readonly ConcurrentDictionary<string, string> Rendered = new(StringComparer.Ordinal);

    public string Html { get; private set; } = "";
    public bool Scenarios { get; private set; }

    public IActionResult OnGet(string? doc)
    {
        if (!Documents.TryGetValue(doc ?? "", out var resource)) return NotFound();
        Scenarios = resource == "scenarios.md";
        Html = Rendered.GetOrAdd(resource, Render);
        return Page();
    }

    private static string Render(string resource)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource) ?? throw new InvalidOperationException($"{resource} is not embedded");
        using var reader = new StreamReader(stream);
        // the documents name each other by file, as the repository reads them; here they are two pages
        return Markdown.ToHtml(reader.ReadToEnd(), Pipeline)
            .Replace("href=\"13-workbench-guide.md", "href=\"/help", StringComparison.Ordinal)
            .Replace("href=\"16-workbench-scenarios.md", "href=\"/help/scenarios", StringComparison.Ordinal)
            .Replace("src=\"img/scenarios/", "src=\"/help/img/scenarios/", StringComparison.Ordinal);
    }

    /// <summary>
    /// A page of the learner's guide to the training catalogue (training/guide, with the institution's history beside it), by its
    /// file name without ".md"; null when there is none. The pages name each other, the history, the catalogue and its answers as
    /// the repository holds them; here those are pages and downloads under /help/training.
    /// </summary>
    public static string? Training(string? page)
    {
        var name = string.IsNullOrEmpty(page) ? "README" : page;
        if (name.Any(c => !(char.IsAsciiLetterOrDigit(c) || c == '-'))) return null;
        var resource = "training/" + name + ".md";
        if (Assembly.GetExecutingAssembly().GetManifestResourceInfo(resource) is null) return null;
        return Rendered.GetOrAdd(resource, r =>
        {
            using var reader = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(r)!);
            var html = Markdown.ToHtml(reader.ReadToEnd(), Pipeline)
                .Replace("href=\"../../docs/13-workbench-guide.md", "href=\"/help", StringComparison.Ordinal)
                .Replace("href=\"../history.md", "href=\"/help/training/history", StringComparison.Ordinal)
                .Replace("href=\"guide/README.md", "href=\"/help/training", StringComparison.Ordinal)
                .Replace("href=\"README.md", "href=\"/help/training", StringComparison.Ordinal)
                .Replace("href=\"../library.marcxml", "href=\"/help/training/files/library.marcxml", StringComparison.Ordinal)
                .Replace("href=\"../key.json", "href=\"/help/training/files/key.json", StringComparison.Ordinal)
                .Replace("href=\"../archive.ead.xml", "href=\"/help/training/files/archive.ead.xml", StringComparison.Ordinal)
                .Replace("href=\"../archive-key.json", "href=\"/help/training/files/archive-key.json", StringComparison.Ordinal)
                .Replace("href=\"../photographs.csv", "href=\"/help/training/files/photographs.csv", StringComparison.Ordinal)
                .Replace("href=\"../photographs-key.json", "href=\"/help/training/files/photographs-key.json", StringComparison.Ordinal)
                .Replace("src=\"img/", "src=\"/help/training/img/", StringComparison.Ordinal);
            // a step named by its file ("04-the-desk.md") is the page of that name
            return System.Text.RegularExpressions.Regex.Replace(html, "href=\"(\\d\\d-[a-z-]+)\\.md", "href=\"/help/training/$1");
        });
    }

    /// <summary>What goes with the training guide from the assembly: the catalogue, its answers ("files/…") or a picture ("img/…").</summary>
    public static (Stream Stream, string Type)? TrainingFile(string folder, string name)
    {
        if (folder is not ("files" or "img") || name.IndexOfAny(['/', '\\']) >= 0) return null;
        if (Assembly.GetExecutingAssembly().GetManifestResourceStream($"training/{folder}/{name}") is not { } stream) return null;
        return (stream, Path.GetExtension(name).ToLowerInvariant() switch { ".png" => "image/png", ".jpg" => "image/jpeg", ".json" => "application/json", ".marcxml" or ".xml" => "application/xml", _ => "application/octet-stream" });
    }

    /// <summary>A scenario's picture from the assembly, by its file name; null when there is none of the name.</summary>
    public static Stream? Picture(string name) =>
        name.EndsWith(".png", StringComparison.OrdinalIgnoreCase) && name.IndexOfAny(['/', '\\']) < 0 ? Assembly.GetExecutingAssembly().GetManifestResourceStream("scenarios/" + name) : null;
}
