using System.Net;
using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Alignment.Reconciliation;
using Microsoft.Extensions.DependencyInjection;

namespace LinkedArtNet.Alignment.Api.Tests;

/// <summary>
/// What the second usability run asked of the checks and the families, through the API (2026-12-23): "cannot tell" for a place
/// matched abroad and its taking back, the years of a family's names.
/// </summary>
[Collection("api")]
public class ChecksAfterRunTwoApiTests(ApiFixture fixture)
{
    private static async Task<HttpStatusCode> RefusedAsync(Func<Task> act) => (await Assert.ThrowsAsync<AlignmentApiException>(act)).Status;

    [ApiFact]
    public async Task A_place_matched_abroad_is_left_as_one_that_cannot_be_told_and_put_back()
    {
        var api = fixture.Client();
        var key = "cta-" + Guid.NewGuid().ToString("N")[..10];
        await api.MakeProjectAsync("owner", new(key, "Cannot tell", $"https://data.example.org/{key}/", StartFrom: "pmc-library"));
        await api.SetMemberAsync("owner", key, "rita", "reviewer");
        var project = (await fixture.Factory.Services.GetRequiredService<ProjectServices>().GetAsync(key))!;
        var tag = "K" + Guid.NewGuid().ToString("N")[..8];
        var kingston = "Kingsto" + tag;
        string Tgn(string id) => $"http://vocab.getty.edu/tgn/{tag}{id}";
        Task Put(string id, string parent) => fixture.Store.PutAuthorityAsync(new AuthorityRecord(Tgn(id), "tgn", kingston, [kingston], "Place", null, [], $"{{\"parentString\":\"{parent}\"}}", DateTimeOffset.UtcNow, "test"));
        await Put("1", "Surrey, Jamaica, North and Central America, World");
        await Put("2", "Greater London, England, United Kingdom, Europe, World");
        var e = await fixture.Store.AddEntityAsync(key, new NewEntity(EntityClass.Place, kingston, Status: EntityStatus.Aligned), project.Scheme);
        await fixture.Store.AddEquivalentAsync(e.Id, new Equivalent(Tgn("1"), "tgn", DecisionMethod.Vote, 1, DateTimeOffset.UtcNow));
        await fixture.Store.DecideAsync((await fixture.Store.CollectAsync(key, "place", kingston)).Id, e.Id, DecisionMethod.Vote, null);

        var list = await api.CheckListAsync<AbroadList>("rita", key, "abroad");
        Assert.Equal(e.Id, Assert.Single(list.Items).Id);
        Assert.Empty(list.Left!);
        Assert.Equal(1, (await api.ChecksAsync("rita", key)).Checks.Single(c => c.Check == "abroad").Waiting);
        // not left yet: nothing to put back
        Assert.Equal(HttpStatusCode.Conflict, await RefusedAsync(() => api.CheckActAsync("rita", key, "abroad/look-again", new RightAsItIs(e.Id))));

        var done = await api.CheckActAsync("rita", key, "abroad/cannot-tell", new RightAsItIs(e.Id, "printed for the author"));
        Assert.Contains("cannot be told", done.Said);
        Assert.False(done.StillListed);
        list = await api.CheckListAsync<AbroadList>("rita", key, "abroad");
        Assert.Empty(list.Items);
        var left = Assert.Single(list.Left!);
        Assert.Equal(e.Id, left.Id);
        Assert.Contains("Jamaica", left.MatchedIn);
        Assert.EndsWith("printed for the author", left.Said);
        // the count follows: what was decided dropped the kept lists
        Assert.Equal(0, (await api.ChecksAsync("rita", key)).Checks.Single(c => c.Check == "abroad").Waiting);
        Assert.Equal(HttpStatusCode.Conflict, await RefusedAsync(() => api.CheckActAsync("rita", key, "abroad/cannot-tell", new RightAsItIs(e.Id))));

        done = await api.CheckActAsync("rita", key, "abroad/look-again", new RightAsItIs(e.Id));
        Assert.True(done.StillListed);
        list = await api.CheckListAsync<AbroadList>("rita", key, "abroad");
        Assert.Equal(e.Id, Assert.Single(list.Items).Id);
        Assert.Empty(list.Left!);
        Assert.Equal(1, (await api.ChecksAsync("rita", key)).Checks.Single(c => c.Check == "abroad").Waiting);
    }

    [ApiFact]
    public async Task A_familys_names_carry_the_years_of_their_records()
    {
        var api = fixture.Client();
        var key = "fyr-" + Guid.NewGuid().ToString("N")[..10];
        await api.MakeProjectAsync("owner", new(key, "Years", $"https://data.example.org/{key}/", StartFrom: "pmc-library"));
        var names = new[] { ("Veitch & Son", "1851", "1863"), ("Robert Veitch & Son", "1870", "1870"), ("Veitch and Sons, Chelsea", null, null) };
        var ids = new Dictionary<string, long>();
        var n = 0;
        foreach (var (name, first, last) in names)
        {
            var s = await fixture.Store.CollectAsync(key, "publisher", name);
            ids[name] = s.Id;
            await fixture.Store.DecideAsync(s.Id, null, DecisionMethod.Queued, "{}");
            foreach (var date in new[] { first, last }.Distinct())
            {
                var record = "r" + ++n;
                await fixture.Store.PutRecordsAsync(key, "c1", [new SourceRecord("lib", record, "A catalogue of plants", date, "{}", null)]);
                await fixture.Store.PutExamplesAsync([new StringExample(s.Id, record, "lib", "A catalogue of plants", date, "publisher", "{}")]);
            }
        }

        // each name's years, where its records are dated
        var family = await api.FamilyAsync("owner", key, "Veitch");
        var rows = family.Groups.SelectMany(g => g.Names).ToDictionary(r => r.Text);
        Assert.Equal((1851, 1863), (rows["Veitch & Son"].FirstYear, rows["Veitch & Son"].LastYear));
        Assert.Equal((1870, 1870), (rows["Robert Veitch & Son"].FirstYear, rows["Robert Veitch & Son"].LastYear));
        Assert.Equal(((int?)null, (int?)null), (rows["Veitch and Sons, Chelsea"].FirstYear, rows["Veitch and Sons, Chelsea"].LastYear));

        // (what the list says a family would settle, counted again when names are decided, is tested at the store: a project of
        // three names is too small for the list to find a family from the strings alone)
    }
}
