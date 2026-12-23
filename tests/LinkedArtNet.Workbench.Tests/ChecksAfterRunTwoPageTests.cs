using System.Net;
using LinkedArtNet.Alignment;
using LinkedArtNet.Alignment.Reconciliation;
using LinkedArtNet.Alignment.Store;
using Microsoft.Extensions.DependencyInjection;

namespace LinkedArtNet.Workbench.Tests;

/// <summary>
/// What the second usability run asked of the checks' pages (2026-12-23): a third answer for a place matched abroad, kept below the
/// list and put back from there; a place that says where it is searched for by that; and an entity made one from several says why
/// it holds several records of one authority.
/// </summary>
[Collection("workbench")]
public class ChecksAfterRunTwoPageTests(WorkbenchFixture wb)
{
    [WorkbenchFact]
    public async Task The_checks_pages_take_a_third_answer_and_read_a_places_own_qualifier()
    {
        var ds = "wc" + IdMinter.Generate(6);
        var owner = await wb.SignedInAsync("owner");
        var created = await WorkbenchFixture.PostFormAsync(owner, "/", "/", new() { ["dataset"] = ds, ["name"] = "Checks test", ["identifierBase"] = "https://data.example.org/" + ds + "/", ["description"] = "a test project" });
        Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
        var store = wb.Backend.Services.GetRequiredService<IAlignmentStore>();
        var projects = wb.Backend.Services.GetRequiredService<ProjectServices>();
        await store.UpsertProjectAsync((await store.GetProjectAsync(ds))! with { ManifestJson = ProjectManifest.PmcDefault.ToJson() });
        projects.Invalidate(ds);
        var scheme = (await projects.GetAsync(ds))!.Scheme;
        var tag = "W" + IdMinter.Generate(8);
        string Uri(string id) => $"http://vocab.getty.edu/tgn/{tag}{id}";
        Task Tgn(string id, string label, string parent) => store.PutAuthorityAsync(new AuthorityRecord(Uri(id), "tgn", label, [label], "Place", null, [], $"{{\"parentString\":\"{parent}\"}}", DateTimeOffset.UtcNow, "test"));

        // a town matched abroad with a namesake at home
        var kingston = "Kingsto" + tag;
        await Tgn("1", kingston, "Surrey, Jamaica, North and Central America, World");
        await Tgn("2", kingston, "Greater London, England, United Kingdom, Europe, World");
        var e = await store.AddEntityAsync(ds, new NewEntity(EntityClass.Place, kingston, Status: EntityStatus.Aligned), scheme);
        await store.AddEquivalentAsync(e.Id, new Equivalent(Uri("1"), "tgn", DecisionMethod.Vote, 1, DateTimeOffset.UtcNow));
        await store.DecideAsync((await store.CollectAsync(ds, "place", kingston)).Id, e.Id, DecisionMethod.Vote, null);

        var page = await owner.GetStringAsync($"/p/{ds}/checks?check=abroad");
        Assert.Contains(kingston, page);
        // the third answer says what it leaves: the match abroad stands (a usability run, 2026-12-23)
        Assert.Contains("The records do not say which: leave it as ", page);
        // what the buttons' count of ticked records needs: one form a row marked for it, the words it rewrites, and the script, which
        // counts again without waiting for an event (the same run: "for the 3 ticked" with 2 ticked)
        Assert.Contains("data-byrecord", page);
        Assert.Contains("<span data-ticked>", page);
        Assert.Contains("form.querySelectorAll('[data-ticked]')", page);
        Assert.Contains("form.getAttribute('id')", page);
        Assert.DoesNotContain("Left, because the records do not say which", page);

        // the third answer: the row leaves the list and is kept below it, with what was said and a way back
        var left = await WorkbenchFixture.PostFormAsync(owner, $"/p/{ds}/checks?check=abroad&handler=CannotTellAbroad", $"/p/{ds}/checks?check=abroad", new() { ["id"] = e.Id, ["why"] = "printed for the author" });
        Assert.Equal(HttpStatusCode.Redirect, left.StatusCode);
        page = await owner.GetStringAsync($"/p/{ds}/checks?check=abroad");
        Assert.Contains("Nothing is listed.", page);
        Assert.Contains("Left, because the records do not say which", page);
        Assert.Contains("printed for the author", page);
        Assert.Contains("Look at it again</button>", page);
        Assert.Equal(EntityStatus.Aligned, (await store.GetEntityAsync(e.Id))!.Status);

        var back = await WorkbenchFixture.PostFormAsync(owner, $"/p/{ds}/checks?check=abroad&handler=LookAgainAbroad", $"/p/{ds}/checks?check=abroad", new() { ["id"] = e.Id });
        Assert.Equal(HttpStatusCode.Redirect, back.StatusCode);
        page = await owner.GetStringAsync($"/p/{ds}/checks?check=abroad");
        Assert.Contains("The records do not say which: leave it as ", page);
        Assert.DoesNotContain("Left, because the records do not say which", page);

        // a place that says where it is, two of its name there: the search it is sent to names the place written out, in this tab
        var name = "Cambri" + tag;
        await Tgn("5", name, "Dorchester, Maryland, United States, North and Central America, World");
        await Tgn("6", name, "Middlesex, Massachusetts, United States, North and Central America, World");
        await Tgn("7", name, "Worcester, Massachusetts, United States, North and Central America, World");
        var thin = await store.AddEntityAsync(ds, new NewEntity(EntityClass.Place, name + ", Mass", [name], Status: EntityStatus.Aligned), scheme);
        await store.AddEquivalentAsync(thin.Id, new Equivalent("http://id.loc.gov/authorities/names/n" + tag, "loc", DecisionMethod.Imported, 1, DateTimeOffset.UtcNow));
        page = await owner.GetStringAsync($"/p/{ds}/checks?check=thin");
        Assert.Contains("2 where its own name says it is, first", page);
        var link = System.Text.RegularExpressions.Regex.Match(page, "<a class=\"button secondary small\" href=\"([^\"]*)\"[^>]*>Find its record");
        Assert.True(link.Success);
        Assert.Contains("find=" + System.Uri.EscapeDataString(name + " Massachusetts"), WebUtility.HtmlDecode(link.Groups[1].Value));
        Assert.DoesNotContain("target=\"_blank\"", link.Value);
        Assert.True(page.IndexOf("Middlesex, Massachusetts", StringComparison.Ordinal) < page.IndexOf("Dorchester, Maryland", StringComparison.Ordinal));

        // an entity made one from two, each with a record of the same authority: its page says why it holds both
        var curation = (await projects.GetAsync(ds))!.Curation;
        Equivalent Loc(string id) => new("http://id.loc.gov/authorities/names/" + id + tag, "loc", DecisionMethod.Imported, 1, DateTimeOffset.UtcNow);
        var firm = await store.AddEntityAsync(ds, new NewEntity(EntityClass.Group, "Longmans, Green " + tag, Status: EntityStatus.Aligned), scheme);
        await store.AddEquivalentAsync(firm.Id, Loc("a"));
        var earlier = await store.AddEntityAsync(ds, new NewEntity(EntityClass.Group, "Longman, Hurst " + tag, Status: EntityStatus.Aligned), scheme);
        await store.AddEquivalentAsync(earlier.Id, Loc("b"));
        var single = await owner.GetStringAsync($"/p/{ds}/entity?id={System.Uri.EscapeDataString(firm.Id)}");
        Assert.DoesNotContain("data-merged-records", single);
        await curation.MergeAsync(ds, earlier.Id, firm.Id, "owner");
        var merged = await owner.GetStringAsync($"/p/{ds}/entity?id={System.Uri.EscapeDataString(firm.Id)}");
        Assert.Contains("data-merged-records", merged);
        Assert.Contains("It holds 2 records of LOC because 1 entity was merged into it", merged);
    }
}
