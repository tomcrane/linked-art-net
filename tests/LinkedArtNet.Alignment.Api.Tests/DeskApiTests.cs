using System.Net;
using LinkedArtNet.Alignment;
using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Alignment.Reconciliation;
using Microsoft.Extensions.DependencyInjection;

namespace LinkedArtNet.Alignment.Api.Tests;

/// <summary>The desk through the API (the split, piece 3, 2026-12-11): the card, and the acts, each of which says what it did and where the desk goes next.</summary>
[Collection("api")]
public class DeskApiTests(ApiFixture fixture)
{
    private static async Task<HttpStatusCode> RefusedAsync(Func<Task> act) => (await Assert.ThrowsAsync<AlignmentApiException>(act)).Status;

    [ApiFact]
    public async Task A_string_is_decided_undone_noted_and_skipped()
    {
        var api = fixture.Client();
        var key = "dsk-" + Guid.NewGuid().ToString("N")[..10];
        await api.MakeProjectAsync("owner", new(key, "Desk", $"https://data.example.org/{key}/"));
        foreach (var name in new[] { "Reynolds, Joshua", "Gainsborough, Thomas" }) await fixture.Store.CollectAsync(key, "names", name);
        var project = (await fixture.Factory.Services.GetRequiredService<ProjectServices>().GetAsync(key))!;
        await project.Reconciler.RunAsync(key);
        await api.SetMemberAsync("owner", key, "rita", "reviewer");
        var reynolds = Assert.Single((await api.VariantsAsync("rita", key, "Reynolds")).Groups.SelectMany(g => g.Strings)).Id;
        var gainsborough = Assert.Single((await api.VariantsAsync("rita", key, "Gainsborough")).Groups.SelectMany(g => g.Strings)).Id;

        // the card: one string by its id, with what the desk needs to draw it; and the list it is in, which begins again past its end
        var card = await api.DeskCardAsync("rita", key, id: reynolds, q: "Gainsborough");
        Assert.Equal("Reynolds, Joshua", card.Item!.String.Text);
        Assert.Equal("Gainsborough", card.Q);
        Assert.NotEmpty(card.DeskKinds);
        Assert.False(string.IsNullOrWhiteSpace(card.WhyItWaits) && card.Item!.Decision.Method == "queued"); // a waiting card says why it waits
        Assert.Contains(card.LocalKinds, k => k.Kind == "person");
        Assert.Equal("names", card.Item.String.Field);   // a field the project says nothing of goes by its own name
        var list = card.Item.Decision.Method;
        Assert.Contains(list, new[] { "queued", "minted" });
        var first = await api.DeskCardAsync("rita", key, method: list);
        Assert.NotNull(first.Item);
        Assert.Null(first.Said);
        Assert.Equal(2, first.Queue.Sum(q => q.Count));
        var again = await api.DeskCardAsync("rita", key, method: list, after: long.MaxValue);
        Assert.Equal(first.Item!.String.Id, again.Item!.String.Id);
        Assert.StartsWith("That was the end of this list", again.Said);
        Assert.Null((await api.DeskCardAsync("rita", key, method: "human")).Item);
        Assert.Equal(HttpStatusCode.NotFound, await RefusedAsync(() => api.DeskCardAsync("mallory", key)));

        // kept as a local authority: said, the entity given, and the list goes on after the string
        var kept = await api.DeskActAsync("rita", key, reynolds, "local", new DeskAct(Label: "Reynolds, Joshua, 1723-1792"));
        Assert.StartsWith("Kept as a local authority.", kept.Said);
        Assert.Equal("Reynolds, Joshua, 1723-1792", kept.Entity!.Label);
        Assert.Equal(reynolds, kept.After);
        Assert.Null(kept.Open);
        Assert.Null(kept.ToConfirm);

        // undone: the card comes back
        var undone = await api.DeskActAsync("rita", key, reynolds, "undo");
        Assert.StartsWith("Undone;", undone.Said);
        Assert.Equal(reynolds, undone.Open);
        // undone again: only the run's own decision is left and it stays, so the string is still on the desk (it used to vanish)
        Assert.StartsWith("Nothing to undo", (await api.DeskActAsync("rita", key, reynolds, "undo")).Said);
        Assert.Equal(list, (await api.DeskCardAsync("rita", key, id: reynolds)).Item!.Decision.Method);

        // a note stays on the card; a skip takes the list from its front; back in its place
        Assert.Equal(gainsborough, (await api.DeskActAsync("rita", key, gainsborough, "note", new DeskAct(Text: "the painter, surely"))).Open);
        var skipped = await api.DeskActAsync("rita", key, gainsborough, "skip");
        Assert.Null(skipped.Open); Assert.Null(skipped.After);
        Assert.Contains((await api.SetAsideAsync("rita", key)).Skipped, s => s.Id == gainsborough);
        Assert.Equal("Back in its place.", (await api.DeskActAsync("rita", key, gainsborough, "unskip")).Said);

        // set aside with a question, and it is on the list of what was set aside
        var aside = await api.DeskActAsync("rita", key, gainsborough, "set-aside", new DeskAct(Text: "which Thomas?"));
        Assert.StartsWith("Set aside with your question.", aside.Said);
        Assert.Contains((await api.SetAsideAsync("rita", key)).Questions, s => s.Id == gainsborough && s.Said == "which Thomas?");

        // nothing chosen when each record is to be given its own, an act with nothing to act on, a stranger, an act that is none
        Assert.Equal(HttpStatusCode.Conflict, await RefusedAsync(() => api.DeskActAsync("rita", key, reynolds, "share", new DeskAct(Picks: []))));
        Assert.Equal(HttpStatusCode.Conflict, await RefusedAsync(() => api.DeskActAsync("rita", key, reynolds, "accept")));
        Assert.Equal(HttpStatusCode.NotFound, await RefusedAsync(() => api.DeskActAsync("mallory", key, reynolds, "undo")));
        Assert.Equal(HttpStatusCode.NotFound, await RefusedAsync(() => api.DeskActAsync("rita", key, reynolds, "no-such-act")));
    }

    [ApiFact]
    public async Task Names_the_project_already_has_are_lists_of_the_desk()
    {
        var api = fixture.Client();
        var key = "kn-" + Guid.NewGuid().ToString("N")[..10];
        await api.MakeProjectAsync("owner", new(key, "Known", $"https://data.example.org/{key}/"));
        var project = (await fixture.Factory.Services.GetRequiredService<ProjectServices>().GetAsync(key))!;
        var store = fixture.Store;
        static DateTimeOffset Day(int year, bool last = false) => new(year, last ? 12 : 1, last ? 31 : 1, 0, 0, 0, TimeSpan.Zero);
        static Lifespan? Life(int? born, int? died) => born is null ? null : new Lifespan(Day(born.Value), Day(born.Value, true), died is { } d ? Day(d) : null, died is { } d2 ? Day(d2, true) : null);
        async Task<long> Waiting(string field, string name, int? born = null, int? died = null)
        {
            var s = await store.CollectAsync(key, field, name);
            var placeholder = await store.AddEntityAsync(key, new NewEntity(EntityClass.Person, name, [name], Life(born, died)), project.Scheme);
            await store.DecideAsync(s.Id, placeholder.Id, DecisionMethod.Queued, "{}");
            return s.Id;
        }
        async Task Aligned(string name, string uri, int? born = null, int? died = null)
        {
            var e = await store.AddEntityAsync(key, new NewEntity(EntityClass.Person, name, [name], Life(born, died), Status: EntityStatus.Aligned), project.Scheme);
            await store.AddEquivalentAsync(e.Id, new Equivalent(uri, "ulan", DecisionMethod.Vote, 1, DateTimeOffset.UtcNow));
        }
        await Aligned("Cozens, John Robert", "http://vocab.getty.edu/ulan/500000438", 1752, 1797);
        await Aligned("Turner, Joseph", "http://vocab.getty.edu/ulan/500026846");
        await Aligned("Smith, John", "http://vocab.getty.edu/ulan/500000001", 1700, 1760);
        var dated = await Waiting("author", "Cozens, John Robert", 1752, 1797);   // the dates agree
        var alone = await Waiting("author", "Turner, Joseph");                    // no dates, no other candidate
        await Waiting("editor", "Turner, Joseph");                                // the same name in another field: its own placeholder, its own place in the list
        await Waiting("author", "Smith, John", 1801, 1870);                       // another John Smith: in none of the lists
        await Waiting("author", "Nobody, Known");                                 // a name the project has not
        KnownNames.Forget(key);

        var first = await api.DeskCardAsync("owner", key, method: KnownNames.Dates);
        Assert.Equal(dated, first.Item!.String.Id);
        Assert.Equal(1, first.Queue.Sum(q => q.Count));
        Assert.Equal(4, first.KnownLists.Count);
        Assert.Equal(1, first.KnownLists.Single(l => l.Method == KnownNames.Dates).Count);
        Assert.Equal(2, first.KnownLists.Single(l => l.Method == KnownNames.Alone).Count);
        Assert.Equal(0, first.KnownLists.Single(l => l.Method == KnownNames.Many).Count);
        Assert.Equal(1, first.KnownDiffer);
        // the list is walked as any list of the desk: by field, and on from a string
        var byField = await api.DeskCardAsync("owner", key, method: KnownNames.Alone, context: "author");
        Assert.Equal(alone, byField.Item!.String.Id);
        Assert.Equal("editor", (await api.DeskCardAsync("owner", key, method: KnownNames.Alone, after: alone)).Item!.String.Context);
        // a string decided leaves its list at once, though the list itself is two minutes old
        await api.DeskActAsync("owner", key, dated, "local", new DeskAct(Class: "person"));
        Assert.Null((await api.DeskCardAsync("owner", key, method: KnownNames.Dates)).Item);
    }
}
