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
}
