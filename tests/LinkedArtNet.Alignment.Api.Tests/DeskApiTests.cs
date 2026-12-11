using System.Net;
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
}
