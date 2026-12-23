using System.Net;
using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Alignment.Reconciliation;
using Microsoft.Extensions.DependencyInjection;

namespace LinkedArtNet.Alignment.Api.Tests;

/// <summary>
/// The checks through the API (the split, piece 3, 2026-12-11): how much each holds, each check's list, and what a person
/// decides of a row, answered in words.
/// </summary>
[Collection("api")]
public class ChecksApiTests(ApiFixture fixture)
{
    private static async Task<HttpStatusCode> RefusedAsync(Func<Task> act) => (await Assert.ThrowsAsync<AlignmentApiException>(act)).Status;

    [ApiFact]
    public async Task The_checks_are_counted_listed_and_decided()
    {
        var api = fixture.Client();
        var key = "chk-" + Guid.NewGuid().ToString("N")[..10];
        await api.MakeProjectAsync("owner", new(key, "Checks", $"https://data.example.org/{key}/"));
        // where a new project stands: nothing of anything, and its families asked for behind the answer or found to be none
        var stands = await api.StandingAsync("owner", key);
        Assert.Equal(0, stands.ByRules + stands.ByPeople + stands.Own + stands.Waiting + stands.Records + stands.RecordsIdentified);
        Assert.Empty(stands.WaitingByField); Assert.Empty(stands.Days); Assert.True(stands.Families is null or { Total: 0 });
        foreach (var name in new[] { "S.l.", "Reynolds, Joshua" }) await fixture.Store.CollectAsync(key, "names", name);
        var project = (await fixture.Factory.Services.GetRequiredService<ProjectServices>().GetAsync(key))!;
        await project.Reconciler.RunAsync(key);
        await api.SetMemberAsync("owner", key, "rita", "reviewer");

        // counted: every check is named, with how many wait; the check of an import's places is not, in a project that took no
        // identifiers from an import
        var summary = await api.ChecksAsync("rita", key);
        // "places" and "joined" are left out: this project took nothing from an import, and no join by a name alone is listed or was ever answered
        Assert.Equal(["duplicates", "notnames", "namesakes", "dead", "abroad", "cited", "thin", "work"], summary.Checks.Select(c => c.Check));
        Assert.Equal(1, summary.Checks.Single(c => c.Check == "notnames").Waiting);
        Assert.Equal(0, summary.Checks.Single(c => c.Check == "duplicates").Parts["probably-one"]);
        Assert.Equal(HttpStatusCode.NotFound, await RefusedAsync(() => api.ChecksAsync("mallory", key)));

        // each check's list answers, most of them with nothing in a project of two names
        Assert.Empty((await api.CheckListAsync<DuplicateList>("rita", key, "duplicates")).Items);
        Assert.Empty((await api.CheckListAsync<AwayPlaceList>("rita", key, "places")).Items);
        Assert.Empty((await api.CheckListAsync<NamesakeList>("rita", key, "namesakes")).Items);
        Assert.Equal(0, (await api.CheckListAsync<CitedList>("rita", key, "cited")).Total);
        Assert.Empty((await api.CheckListAsync<ThinPlaceList>("rita", key, "thin")).Items);
        Assert.Empty((await api.CheckListAsync<JoinedList>("rita", key, "joined")).Items);
        // places matched outside the home country: the list answers, and what is not on it cannot be decided there
        var abroad = await api.CheckListAsync<AbroadList>("rita", key, "abroad");
        Assert.Empty(abroad.Items);
        Assert.Equal(summary.HomePlace, abroad.HomePlace);
        Assert.Equal(HttpStatusCode.Conflict, await RefusedAsync(() => api.CheckActAsync("rita", key, "abroad/right", new AbroadRight("https://data.example.org/nothing/place/none"))));
        Assert.True((await api.CheckListAsync<NamesakeList>("rita", key, "namesakes")).YearsBefore > 0);

        // an entity that is no name: listed with its string and the reason the string suggests, decided, and gone
        var notName = Assert.Single((await api.CheckListAsync<NotNameList>("rita", key, "notnames")).Items);
        Assert.Equal("S.l.", Assert.Single(notName.Strings).Text);
        Assert.Equal("nothing-known", notName.Reason);
        Assert.Equal(HttpStatusCode.Conflict, await RefusedAsync(() => api.CheckActAsync("rita", key, "notnames/decide", new NotANameDecision(notName.Id, "because"))));
        var done = await api.CheckActAsync("rita", key, "notnames/decide", new NotANameDecision(notName.Id, notName.Reason));
        Assert.Contains("1 string decided as not a name (nothing is known)", done.Said);
        Assert.False(done.StillListed);
        Assert.Empty((await api.CheckListAsync<NotNameList>("rita", key, "notnames")).Items);
        Assert.Equal(0, (await api.ChecksAsync("rita", key)).Checks.Single(c => c.Check == "notnames").Waiting);   // the lists as kept were dropped
        Assert.Equal(HttpStatusCode.Conflict, await RefusedAsync(() => api.CheckActAsync("rita", key, "notnames/decide", new NotANameDecision(notName.Id, notName.Reason))));

        // a note left at the first check, and a record given at the fourth: each says what it did and names the entity
        var reynolds = (await api.EntitiesAsync("owner", key, q: "Reynolds")).Items.Single();
        var noted = await api.CheckActAsync("rita", key, "places/note", new NoteToAdd(reynolds.Id, "cannot tell from here"));
        Assert.Contains("left on the list, with your note on it", noted.Said);
        Assert.Equal(reynolds.Id, noted.Entity!.Id);
        Assert.Contains((await api.EntityAsync("owner", key, reynolds.Id)).History, h => h.Text == "Left undecided at the checks: cannot tell from here" && h.Who == "rita");
        Assert.Equal(HttpStatusCode.Conflict, await RefusedAsync(() => api.CheckActAsync("rita", key, "places/note", new NoteToAdd(reynolds.Id, " "))));
        const string tgn = "http://vocab.getty.edu/tgn/7011781";
        var given = await api.CheckActAsync("rita", key, "thin/give", new RecordsToGive([new(reynolds.Id, tgn)]));
        Assert.Contains("given the gazetteer's", given.Said);
        Assert.Contains((await api.EntityAsync("owner", key, reynolds.Id)).IdentifierSets.SelectMany(s => s.Identifiers), i => i.Uri == tgn);
        Assert.Equal(HttpStatusCode.Conflict, await RefusedAsync(() => api.CheckActAsync("rita", key, "thin/give", new RecordsToGive([]))));

        // what is not there is refused in words
        Assert.Equal(HttpStatusCode.NotFound, await RefusedAsync(() => api.PlaceDecisionAsync("rita", key, reynolds.Id)));
        Assert.Equal(HttpStatusCode.NotFound, await RefusedAsync(() => api.CheckActAsync("rita", key, "thin/none", new EntityNamed("no-such-entity"))));
        Assert.Equal(HttpStatusCode.NotFound, await RefusedAsync(() => api.CheckActAsync("mallory", key, "thin/none", new EntityNamed(reynolds.Id))));
    }
}
