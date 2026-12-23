using System.Net;
using LinkedArtNet.Alignment;
using LinkedArtNet.Alignment.Reconciliation;
using LinkedArtNet.Alignment.Store;
using Microsoft.Extensions.DependencyInjection;

namespace LinkedArtNet.Workbench.Tests;

/// <summary>
/// The page of the check "authors who had died before the book" (2026-12-23): it says first that most rows are right, chooses
/// nothing for the reader, and its three answers work and are taken back. And the check of places that say too little: the place
/// an identifier the entity already has is joined to is the offer, with why, and a place with coordinates has a link to a map.
/// </summary>
[Collection("workbench")]
public class DeadBeforePageTests(WorkbenchFixture wb)
{
    private static DateTimeOffset Y(int year, bool end = false) => end ? new(year, 12, 31, 23, 59, 59, TimeSpan.Zero) : new(year, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private async Task<(string Ds, HttpClient Owner, IAlignmentStore Store, IdentifierScheme Scheme)> ProjectAsync()
    {
        var ds = "wd" + IdMinter.Generate(6);
        var owner = await wb.SignedInAsync("owner");
        var created = await WorkbenchFixture.PostFormAsync(owner, "/", "/", new() { ["dataset"] = ds, ["name"] = "Checks test", ["identifierBase"] = "https://data.example.org/" + ds + "/", ["description"] = "a test project" });
        Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
        var store = wb.Backend.Services.GetRequiredService<IAlignmentStore>();
        var projects = wb.Backend.Services.GetRequiredService<ProjectServices>();
        await store.UpsertProjectAsync((await store.GetProjectAsync(ds))! with { ManifestJson = ProjectManifest.PmcDefault.ToJson() });
        projects.Invalidate(ds);
        return (ds, owner, store, (await projects.GetAsync(ds))!.Scheme);
    }

    [WorkbenchFact]
    public async Task The_page_says_most_rows_are_right_and_takes_the_three_answers()
    {
        var (ds, owner, store, scheme) = await ProjectAsync();
        var name = "Weav" + new string(IdMinter.Generate(10).Select(c => char.IsDigit(c) ? (char)('a' + (c - '0')) : c).ToArray()) + ", Thomas";
        string Loc(string id) => $"http://id.loc.gov/authorities/names/n{name.Split(',')[0].ToLowerInvariant()}{id}";
        Task Put(string id, int born, int? died) => store.PutAuthorityAsync(new AuthorityRecord(Loc(id), "loc", $"{name}, {born}-{died}", [$"{name}, {born}-{died}", name], "Person",
            new Lifespan(Y(born), Y(born, true), died is { } d ? Y(d) : null, died is { } d2 ? Y(d2, true) : null, $"{born}-{died}"), [], null, DateTimeOffset.UtcNow, "test"));
        await Put("dead", 1773, 1843);
        await Put("living", 1950, null);
        await Put("another", 1960, null);
        var e = await store.AddEntityAsync(ds, new NewEntity(EntityClass.Person, name + ", 1773-1843", Status: EntityStatus.Aligned), scheme);
        await store.AddEquivalentAsync(e.Id, new Equivalent(Loc("dead"), "loc", DecisionMethod.Vote, 1, DateTimeOffset.UtcNow));
        var s = await store.CollectAsync(ds, "persauthorfull", name + " (author)");
        await store.DecideAsync(s.Id, e.Id, DecisionMethod.Vote, null);
        var books = new[] { ("b1", "From Soane to the strip", "2018"), ("b2", "A later lecture", "2019") };
        await store.PutRecordsAsync(ds, "c1", [.. books.Select(b => new SourceRecord("library", b.Item1, b.Item2, b.Item3, $"{{\"persauthorfull\":[\"{name} (author)\"]}}", null))]);
        await store.PutExamplesAsync([.. books.Select(b => new StringExample(s.Id, b.Item1, "library", b.Item2, b.Item3, "persauthorfull", null))]);
        string Key(string record) => CurationService.AbroadKey(s.Id, "library", record);
        var url = $"/p/{ds}/checks?check=dead";

        // the list of checks names it, with its count
        var summary = await owner.GetStringAsync($"/p/{ds}/checks");
        Assert.Contains($"checks?check=dead\"><strong>Authors who had died before the book</strong>", summary);

        var page = await owner.GetStringAsync(url);
        // most rows are right, said before the list; the row, its death, its records each with a ticked box, the two others of the name
        Assert.Contains("Most of these rows are right: about 8 in 9 were", page);
        Assert.True(page.IndexOf("Most of these rows are right", StringComparison.Ordinal) < page.IndexOf("<table class=\"checks\">", StringComparison.Ordinal));
        Assert.Contains("died 1843", page);
        Assert.Contains("From Soane to the strip", page);
        Assert.Contains("A later lecture", page);
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(page, "<input type=\"checkbox\" name=\"rec\"[^>]*checked[^>]*data-rec").Count);
        Assert.Contains("born 1950", page);
        Assert.Contains("born 1960", page);
        Assert.Contains("A title does not name the person", page);
        // nothing is chosen for the reader: two radios, neither checked
        var radios = System.Text.RegularExpressions.Regex.Matches(page, "<input type=\"radio\" name=\"person\"[^>]*>");
        Assert.Equal(2, radios.Count);
        Assert.All(radios, r => Assert.DoesNotContain("checked", r.Value));
        Assert.Contains("It is the other person that I chose, for", page);
        Assert.Contains("The records do not say which</button>", page);
        Assert.DoesNotContain("Answered for the whole row", page);

        // no person chosen: refused in words, and nothing is decided
        var none = await WorkbenchFixture.PostFormAsync(owner, url + "&handler=OtherDead", url, new() { ["id"] = e.Id, ["rec"] = Key("b1"), ["shown"] = Key("b1") });
        Assert.Equal(HttpStatusCode.Redirect, none.StatusCode);
        Assert.Contains("No person was chosen", await owner.GetStringAsync(url));
        Assert.Empty(await store.RecordDecisionsForStringAsync(s.Id));

        // the third answer, and back
        Assert.Equal(HttpStatusCode.Redirect, (await WorkbenchFixture.PostFormAsync(owner, url + "&handler=CannotTellDead", url, new() { ["id"] = e.Id })).StatusCode);
        page = await owner.GetStringAsync(url);
        Assert.Contains("Nothing is listed.", page);
        Assert.Contains("Answered for the whole row", page);
        Assert.Contains("Look at it again</button>", page);
        Assert.Equal(HttpStatusCode.Redirect, (await WorkbenchFixture.PostFormAsync(owner, url + "&handler=LookAgainDead", url, new() { ["id"] = e.Id })).StatusCode);
        Assert.DoesNotContain("Answered for the whole row", await owner.GetStringAsync(url));

        // one record ticked, the other person chosen: that record alone is theirs, and the row stays for the other
        var other = await WorkbenchFixture.PostFormAsync(owner, url + "&handler=OtherDead", url, new() { ["id"] = e.Id, ["person"] = Loc("living"), ["rec"] = Key("b1"), ["shown"] = Key("b1") + "," + Key("b2") });
        Assert.Equal(HttpStatusCode.Redirect, other.StatusCode);
        var own = Assert.Single(await store.RecordDecisionsForStringAsync(s.Id));
        Assert.Equal("b1", own.RecordId);
        Assert.NotEqual(e.Id, own.EntityId);
        page = await owner.GetStringAsync(url);
        Assert.Contains("A later lecture", page);
        Assert.DoesNotContain("<strong>From Soane to the strip</strong>", page);
        Assert.Contains("the project has this person already", page);
        Assert.Contains("some records have been decided already", page);

        // it is right, for the one that is left: the row is gone
        Assert.Equal(HttpStatusCode.Redirect, (await WorkbenchFixture.PostFormAsync(owner, url + "&handler=RightDead", url, new() { ["id"] = e.Id, ["rec"] = Key("b2"), ["shown"] = Key("b2") })).StatusCode);
        page = await owner.GetStringAsync(url);
        Assert.Contains("Nothing is listed.", page);
        Assert.Equal(2, (await store.RecordDecisionsForStringAsync(s.Id)).Count);
    }

    [WorkbenchFact]
    public async Task A_thin_place_is_offered_the_place_its_own_identifier_is_joined_to_with_a_map()
    {
        var (ds, owner, store, scheme) = await ProjectAsync();
        var tag = "W" + IdMinter.Generate(8);
        var name = "Cambri" + tag;
        string Tgn(string id) => $"http://vocab.getty.edu/tgn/{tag}{id}";
        Task Place(string id, string parent, string at) => store.PutAuthorityAsync(new AuthorityRecord(Tgn(id), "tgn", name, [name], "Place", null, [], $"{{\"parentString\":\"{parent}\"{at}}}", DateTimeOffset.UtcNow, "test"));
        await Place("6", "Middlesex, Massachusetts, United States, North and Central America, World", ",\"lat\":42.3667,\"long\":-71.1");
        await Place("7", "Worcester, Massachusetts, United States, North and Central America, World", ",\"lat\":42.2333,\"long\":-71.8");
        var heading = "http://id.loc.gov/authorities/names/n" + tag;
        var thin = await store.AddEntityAsync(ds, new NewEntity(EntityClass.Place, name + ", Mass", [name], Status: EntityStatus.Aligned), scheme);
        await store.AddEquivalentAsync(thin.Id, new Equivalent(heading, "loc", DecisionMethod.Imported, 1, DateTimeOffset.UtcNow));

        // two of the name where it says it is: a choice, each with a link to a map, and no word of a join
        var page = await owner.GetStringAsync($"/p/{ds}/checks?check=thin");
        Assert.Contains("2 where its own name says it is, first", page);
        Assert.Contains("https://www.openstreetmap.org/?mlat=42.3667&amp;mlon=-71.1#map=10/42.3667/-71.1", page);
        Assert.Contains("https://www.openstreetmap.org/?mlat=42.2333&amp;mlon=-71.8#map=10/42.2333/-71.8", page);
        Assert.DoesNotContain("this entity already has is joined to this place", page);

        // a Wikidata item names the heading and the place in Middlesex: that place is the one record to give, and the row says why
        var item = "http://www.wikidata.org/entity/Q" + tag;
        await store.PutAuthorityAsync(new AuthorityRecord(item, "wikidata", name, [name], "Place", null, [heading, Tgn("6")], null, DateTimeOffset.UtcNow, "test"));
        page = await owner.GetStringAsync($"/p/{ds}/checks?check=thin");
        Assert.Contains("One record to give", page);
        Assert.Contains("Library of Congress heading</a> this entity already has is joined to this place, through <a href=\"" + item + "\"", page);
        Assert.Contains("Middlesex, Massachusetts", page);
        Assert.DoesNotContain("Worcester, Massachusetts", page);
        Assert.Contains("1 more of the name, 1 of them also where its own name says it is", page);
        Assert.Contains("mlat=42.3667", page);
        Assert.Contains($"name=\"uri\" value=\"{Tgn("6")}\"", page);
    }
}
