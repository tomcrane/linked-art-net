using LinkedArtNet.Alignment;
using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Alignment.Reconciliation;
using Microsoft.Extensions.DependencyInjection;

namespace LinkedArtNet.Alignment.Api.Tests;

/// <summary>
/// More to go on about a card's candidates (2026-12-19), read from the store alone: what the Wikidata item that gives a heading's
/// identifier says of it, and the project's other records already decided onto the heading. The test asks nothing outside.
/// </summary>
[Collection("api")]
public class DeskMoreApiTests(ApiFixture fixture)
{
    [ApiFact]
    public async Task A_candidate_is_told_by_what_the_store_already_holds()
    {
        var api = fixture.Client();
        var key = "more-" + Guid.NewGuid().ToString("N")[..10];
        await api.MakeProjectAsync("owner", new(key, "More", $"https://data.example.org/{key}/"));
        var project = (await fixture.Factory.Services.GetRequiredService<ProjectServices>().GetAsync(key))!;
        var tag = Guid.NewGuid().ToString("N")[..8];
        var historian = $"http://id.loc.gov/authorities/names/n{tag}1";
        var director = $"http://id.loc.gov/authorities/names/n{tag}2";
        await fixture.Store.PutAuthorityAsync(new AuthorityRecord(historian, "loc", "Barker, Hannah, 1967-", ["Barker, Hannah, 1967-"], "Person", null, [], "{}", DateTimeOffset.UtcNow, null));
        await fixture.Store.PutAuthorityAsync(new AuthorityRecord(director, "loc", "Barker, Hannah", ["Barker, Hannah"], "Person", null, [], "{}", DateTimeOffset.UtcNow, null));
        await fixture.Store.PutAuthorityAsync(new AuthorityRecord($"http://www.wikidata.org/entity/Q{Random.Shared.Next(900000000, 999999999)}", "wikidata", "Hannah Barker", ["Hannah Barker"], "Person", null, [historian],
            """{"description":"British historian"}""", DateTimeOffset.UtcNow, null));

        // the name that waits, on one book; and another name of the project already decided onto the historian's heading, on another
        var waits = await fixture.Store.CollectAsync(key, "editor", "Barker, Hannah");
        var own = await fixture.Store.AddEntityAsync(key, new NewEntity(EntityClass.Person, "Barker, Hannah", ["Barker, Hannah"]), project.Scheme);
        await fixture.Store.DecideAsync(waits.Id, own.Id, DecisionMethod.Queued, "{}");
        await fixture.Store.PutExamplesAsync([new StringExample(waits.Id, "r1", "lib", "Gender in eighteenth-century England", "1997", "editor", "{}")]);
        var decided = await fixture.Store.CollectAsync(key, "author", "Barker, Hannah, 1967-");
        var held = await fixture.Store.AddEntityAsync(key, new NewEntity(EntityClass.Person, "Barker, Hannah, 1967-", ["Barker, Hannah, 1967-"]), project.Scheme);
        await fixture.Store.AddEquivalentAsync(held.Id, new Equivalent(historian, "loc", DecisionMethod.Vote, 1, DateTimeOffset.UtcNow));
        await fixture.Store.DecideAsync(decided.Id, held.Id, DecisionMethod.Human, "{}");
        await fixture.Store.PutExamplesAsync([new StringExample(decided.Id, "r2", "lib", "Newspapers, politics and English society", "2000", "author", "{}")]);

        var more = await api.DeskMoreAsync("owner", key, waits.Id, [historian, director]);
        Assert.Equal(0, more.Asked);
        var first = more.Candidates.Single(c => c.Uri == historian);
        Assert.Equal("British historian", first.WikidataSays);
        Assert.Null(first.Extract);
        Assert.Equal(1, first.OtherRecords);
        Assert.Equal(("Newspapers, politics and English society", "2000"), (first.Titles.Single().Title, first.Titles.Single().Date));
        // the one Wikidata does not know and nothing here stands on: nothing is said of it, and there is nothing to ask
        var second = more.Candidates.Single(c => c.Uri == director);
        Assert.Equal((null, null, 0), (second.Wikidata, second.WikidataSays, second.OtherRecords));
        Assert.Empty(second.Titles);
        // both headings could still be asked about at their own source: the reading alone asks nothing
        Assert.Equal(2, more.CouldAsk);
        Assert.All(more.Candidates, c => Assert.False(c.WorksAsked));

        // asking reads the same candidates (the project of a test asks nothing outside: the one named is a record no source can be asked for)
        var local = $"https://data.example.org/{key}/person/none";
        Assert.Equal(local, Assert.Single((await api.DeskMoreAsync("owner", key, waits.Id, [local], ask: true)).Candidates).Uri);

        // a work's line is the heading and then its title; a namesake's line with dates, or a longer name, is not under the bare heading
        Assert.Equal(["2401 objects"], LinkedArtNet.Alignment.Authorities.LocWorks.TitlesUnder("Barker, Hannah",
            ["Barker, Hannah. 2401 objects", "Barker, Hannah, 1967- Newspapers, politics and English society", "Barker, Hannahbel. Poems", "Barker, Hannah G. Gemmology", "Barker, Hannah"]));
        Assert.Equal(["Newspapers, politics and English society"], LinkedArtNet.Alignment.Authorities.LocWorks.TitlesUnder("Barker, Hannah, 1967-", ["Barker, Hannah, 1967- Newspapers, politics and English society"]));
    }
}
