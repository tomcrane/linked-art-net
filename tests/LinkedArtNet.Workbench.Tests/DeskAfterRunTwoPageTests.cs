using System.Net;
using LinkedArtNet.Alignment;
using LinkedArtNet.Alignment.Reconciliation;
using LinkedArtNet.Alignment.Store;
using Microsoft.Extensions.DependencyInjection;

namespace LinkedArtNet.Workbench.Tests;

/// <summary>The desk's card after the second usability run (2026-12-23), as the page shows it.</summary>
[Collection("workbench")]
public class DeskAfterRunTwoPageTests(WorkbenchFixture wb)
{
    [WorkbenchFact]
    public async Task The_card_keeps_the_headings_dates_offers_a_third_reason_and_says_its_words_plainly()
    {
        var ds = "wd" + IdMinter.Generate(6);
        var owner = await wb.SignedInAsync("owner");
        var created = await WorkbenchFixture.PostFormAsync(owner, "/", "/", new() { ["dataset"] = ds, ["name"] = "Desk words", ["identifierBase"] = "https://data.example.org/" + ds + "/", ["description"] = "a test project" });
        Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await WorkbenchFixture.PostFormAsync(owner, $"/p/{ds}/settings?handler=PmcRules", "/p/" + ds + "/settings", new())).StatusCode);
        var store = wb.Backend.Services.GetRequiredService<IAlignmentStore>();
        var project = (await wb.Backend.Services.GetRequiredService<ProjectServices>().GetAsync(ds))!;
        var josiah = await store.CollectAsync(ds, "persauthorfull", "Zzyzzogeton, Josiah, 1866-1939");
        var printed = await store.CollectAsync(ds, "publisher", "Printed for the Zzyzzogeton");
        await project.Reconciler.RunAsync(ds);

        // a name no authority holds: the project's-own label begins with the heading's dates, not the bare name
        var card = await owner.GetStringAsync($"/p/{ds}/review?id={josiah.Id}");
        Assert.Contains("id=\"label\" name=\"label\" value=\"Zzyzzogeton, Josiah, 1866-1939\"", card);
        // the lists by what they are, their short names beside
        Assert.Contains("waiting for a person (queued)", card);
        Assert.Contains("nothing found, kept as the project's own (minted)", card);
        Assert.Contains("data-tray-text=\"Add to tray\"", await owner.GetStringAsync($"/p/{ds}/entities"));

        // not a name: three reasons, and the offer to list the form in the project's rules
        card = await owner.GetStringAsync($"/p/{ds}/review?id={printed.Id}");
        Assert.Contains("name=\"reason\" value=\"nothing-known\"", card);
        Assert.Contains("name=\"reason\" value=\"convention\"", card);
        Assert.Contains("name=\"reason\" value=\"record-wants-fixing\"", card);
        Assert.Contains("name=\"always\"", card);
        var done = await WorkbenchFixture.PostFormAsync(owner, $"/p/{ds}/review?handler=NotAName", $"/p/{ds}/review?id={printed.Id}", new() { ["id"] = printed.Id.ToString(), ["reason"] = "convention", ["always"] = "true" });
        Assert.Equal(HttpStatusCode.Redirect, done.StatusCode);
        var after = await owner.GetStringAsync($"/p/{ds}/review?id={printed.Id}");
        Assert.Contains("a cataloguer&#x27;s convention that names nobody", after);
        Assert.Contains("Printed for the Zzyzzogeton", (await store.GetProjectAsync(ds))!.ManifestJson);

        // set aside with a question: counted apart on the front page, with the way to the page that lists it
        Assert.DoesNotContain("Set aside, until a question is answered", await owner.GetStringAsync("/p/" + ds));
    }
}
