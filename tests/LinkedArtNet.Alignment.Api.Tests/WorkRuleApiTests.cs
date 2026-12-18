using System.Net;
using LinkedArtNet.Alignment;
using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Alignment.Reconciliation;
using Microsoft.Extensions.DependencyInjection;

namespace LinkedArtNet.Alignment.Api.Tests;

/// <summary>
/// The rule for the one a work's record names, applied and taken back (2026-12-18): what it decides is listed among the checks for a
/// person to read, and one name's decision is taken back there, leaving the name as it stood.
/// </summary>
[Collection("api")]
public class WorkRuleApiTests(ApiFixture fixture)
{
    [ApiFact]
    public async Task What_the_rule_decides_is_listed_and_taken_back_as_it_stood()
    {
        var api = fixture.Client();
        var key = "wrk-" + Guid.NewGuid().ToString("N")[..10];
        await api.MakeProjectAsync("owner", new(key, "Works", $"https://data.example.org/{key}/"));
        var project = (await fixture.Factory.Services.GetRequiredService<ProjectServices>().GetAsync(key))!;
        var tag = Guid.NewGuid().ToString("N")[..8];
        async Task<(long String, string Placeholder)> NameAsync(string raw, string record, string title, string heading)
        {
            var s = await fixture.Store.CollectAsync(key, "author", raw);
            var own = await fixture.Store.AddEntityAsync(key, new NewEntity(EntityClass.Person, raw, [raw]), project.Scheme);
            await fixture.Store.DecideAsync(s.Id, own.Id, DecisionMethod.Queued, "{}");
            await fixture.Store.PutExamplesAsync([new StringExample(s.Id, record, "lib", title, "1913", "author", "{}")]);
            var uri = $"http://id.loc.gov/authorities/names/n{tag}{record}";
            await fixture.Store.PutAuthorityAsync(new AuthorityRecord(uri, "loc", heading, [heading], "Person", null, [], "{}", DateTimeOffset.UtcNow, null));
            await fixture.Store.PutWorkLookupAsync(key, "lib", record, "loc", title, 1, [($"http://id.loc.gov/resources/works/{tag}{record}", title, uri, heading)]);
            return (s.Id, own.Id);
        }
        const string Gonzaga = "La galleria dei Gonzaga venduta all'Inghilterra nel 1627-28";
        var (dated, placeholder) = await NameAsync("Luzio, Alessandro", "r1", Gonzaga, "Luzio, Alessandro, 1857-1946");
        // a heading with no dates that cites nothing is one of perhaps several people of the name: left to a person
        var (bare, _) = await NameAsync("Macaulay, James", "r2", "The classical country house in Scotland 1660-1800", "Macaulay, James");
        // a forename that agrees only by its initial: left
        var (initial, _) = await NameAsync("Richter, John Paul", "r3", "The literary works of Leonardo da Vinci compiled from manuscripts", "Richter, Jean Paul, 1847-1937");

        var rule = new WorkRule(fixture.Store, project.Reconciler);
        // a dry run decides nothing
        var dry = await rule.RunAsync(key, "author", apply: false);
        Assert.Equal("dated", dry.Single(o => o.String.Id == dated).Condition);
        Assert.Contains("bare heading", dry.Single(o => o.String.Id == bare).Left);
        Assert.Contains("initial", dry.Single(o => o.String.Id == initial).Left);
        Assert.Equal(DecisionMethod.Queued, (await fixture.Store.DecisionForAsync(dated))!.Method);
        Assert.Equal(0, (await api.DecidedByWorkAsync("owner", key)).Total);

        await rule.RunAsync(key, "author", apply: true);
        var decision = (await fixture.Store.DecisionForAsync(dated))!;
        Assert.Equal(WorkRule.Method, decision.Method);
        Assert.NotEqual(placeholder, decision.EntityId);
        Assert.Equal(DecisionMethod.Queued, (await fixture.Store.DecisionForAsync(bare))!.Method);
        Assert.Equal(DecisionMethod.Queued, (await fixture.Store.DecisionForAsync(initial))!.Method);

        // listed among the checks, with why, for a person to read
        var listed = await api.DecidedByWorkAsync("owner", key);
        var row = Assert.Single(listed.Items);
        Assert.Equal((dated, true, "dated", "Luzio, Alessandro, 1857-1946"), (row.String, row.Whole, row.Condition, row.HeadingLabel));
        Assert.Contains(Gonzaga, row.Titles);
        Assert.Equal(1, (await api.ChecksAsync("owner", key)).Checks.Single(c => c.Check == "work").Waiting);

        // taken back: the name waits on its own placeholder as it did, and nothing is listed
        await api.CheckActAsync("owner", key, "work/take-back", new StringNamed(dated));
        var back = (await fixture.Store.DecisionForAsync(dated))!;
        Assert.Equal((DecisionMethod.Queued, placeholder), (back.Method, back.EntityId));
        Assert.Equal(0, (await api.DecidedByWorkAsync("owner", key)).Total);
        Assert.Equal(HttpStatusCode.Conflict, (await Assert.ThrowsAsync<AlignmentApiException>(() => api.CheckActAsync("owner", key, "work/take-back", new StringNamed(dated)))).Status);
    }
}
