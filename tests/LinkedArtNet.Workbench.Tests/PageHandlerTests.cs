using System.Reflection;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LinkedArtNet.Workbench.Tests;

/// <summary>
/// A page's actions are told apart by their names alone: two handlers of one name on one page, whatever their parameters, and the
/// page answers every press of either with "Multiple handlers matched" (the owner's desk, 2026-12-01: a second "Works" action was
/// added beside the first, and both stopped working; nothing had pressed either in a test).
/// </summary>
public class PageHandlerTests
{
    [Fact]
    public void No_page_has_two_handlers_of_one_name()
    {
        var pages = typeof(LinkedArtNet.Workbench.Pages.Projects.ReviewModel).Assembly.GetTypes().Where(t => typeof(PageModel).IsAssignableFrom(t) && !t.IsAbstract);
        var clashes = new List<string>();
        foreach (var page in pages)
            foreach (var g in page.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                         .Where(m => m.Name.StartsWith("OnPost", StringComparison.Ordinal) || m.Name.StartsWith("OnGet", StringComparison.Ordinal))
                         .GroupBy(m => m.Name.EndsWith("Async", StringComparison.Ordinal) ? m.Name[..^5] : m.Name).Where(g => g.Count() > 1))
                clashes.Add($"{page.Name}.{g.Key} ({g.Count()})");
        Assert.True(clashes.Count == 0, "Two handlers of one name: " + string.Join(", ", clashes));
    }

    /// <summary>The workbench is a front end only (the API split, piece 4, 2026-12-11): of this repository it carries the client and nothing else, and no database driver or model's SDK.</summary>
    [Fact]
    public void The_workbench_carries_the_client_and_nothing_else_of_ours()
    {
        var carried = typeof(LinkedArtNet.Workbench.Pages.Projects.ReviewModel).Assembly.GetReferencedAssemblies().Select(a => a.Name!).ToList();
        Assert.Contains("LinkedArtNet.Alignment.Client", carried);
        Assert.DoesNotContain(carried, n => n.StartsWith("LinkedArtNet", StringComparison.Ordinal) && n != "LinkedArtNet.Alignment.Client");
        Assert.DoesNotContain(carried, n => n.StartsWith("Npgsql", StringComparison.Ordinal) || n.StartsWith("Anthropic", StringComparison.Ordinal));
    }
}
