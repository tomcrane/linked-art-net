using System.Net;
using System.Text.Json;
using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Alignment.Reconciliation;
using Microsoft.Extensions.DependencyInjection;

namespace LinkedArtNet.Alignment.Api.Tests;

/// <summary>
/// The other lists through the API (the split, piece 3, 2026-12-11): what the desk set aside, the spellings of one thing and
/// the act that gathers them, what was decided by hand, the cataloguers' list, and the overrides as a file.
/// </summary>
[Collection("api")]
public class ListsApiTests(ApiFixture fixture)
{
    private static async Task<HttpStatusCode> RefusedAsync(Func<Task> act) => (await Assert.ThrowsAsync<AlignmentApiException>(act)).Status;

    [ApiFact]
    public async Task Variants_are_gathered_and_the_lists_answer()
    {
        var api = fixture.Client();
        var key = "lst-" + Guid.NewGuid().ToString("N")[..10];
        await api.MakeProjectAsync("owner", new(key, "Lists", $"https://data.example.org/{key}/"));
        foreach (var name in new[] { "Agnew & Sons", "Thos. Agnew and Sons Ltd", "Reynolds, Joshua" }) await fixture.Store.CollectAsync(key, "names", name);
        var project = (await fixture.Factory.Services.GetRequiredService<ProjectServices>().GetAsync(key))!;
        await project.Reconciler.RunAsync(key);
        await api.SetMemberAsync("owner", key, "rita", "reviewer");

        // the spellings that hold a word, by the entity each stands on now
        var variants = await api.VariantsAsync("rita", key, "Agnew & Sons");
        Assert.Equal("agnew", variants.Word, ignoreCase: true);
        var strings = variants.Groups.SelectMany(g => g.Strings).ToList();
        Assert.Equal(["Agnew & Sons", "Thos. Agnew and Sons Ltd"], strings.Select(s => s.Text).Order(StringComparer.Ordinal));
        Assert.Equal(HttpStatusCode.BadRequest, await RefusedAsync(() => api.VariantsAsync("rita", key, " ")));
        Assert.Equal(HttpStatusCode.NotFound, await RefusedAsync(() => api.VariantsAsync("mallory", key, "Agnew")));

        // said to be one thing: both on one new entity, by a person
        var done = await api.ClusterAsync("rita", key, new Cluster([.. strings.Select(s => s.Id)], NewLabel: "Thomas Agnew & Sons", Note: "London dealers"));
        Assert.Equal("2 string(s) clustered into Thomas Agnew & Sons.", done.Said);
        var group = Assert.Single((await api.VariantsAsync("rita", key, "Agnew")).Groups);
        Assert.Equal(done.Id, group.Entity!.Id);
        Assert.Equal("Thomas Agnew & Sons", group.Entity.Label);
        Assert.Equal(2, group.Strings.Count);
        Assert.Equal(HttpStatusCode.Conflict, await RefusedAsync(() => api.ClusterAsync("rita", key, new Cluster([]))));

        // decided by hand: listed with who decided, and what the rules alone would do, in words
        var byHand = await api.ByHandAsync("rita", key);
        Assert.Equal(byHand.Reviewers.Sum(r => r.Count), byHand.Total);
        Assert.Equal(byHand.Read, byHand.Items.Count);
        Assert.All(byHand.Items, r => { Assert.NotEmpty(r.Says); Assert.NotEmpty(r.Mark); });
        Assert.All((await api.ByHandAsync("rita", key, differing: true)).Items, r => Assert.False(r.Agrees));
        Assert.Null((await api.ByHandAsync("rita", key, by: "nobody of the name")).By);

        // set aside, and the cataloguers' list: nothing yet, and each says so in its own shape
        var aside = await api.SetAsideAsync("rita", key);
        Assert.Empty(aside.Mixed); Assert.Empty(aside.Questions); Assert.Empty(aside.Reported);
        Assert.Equal(aside.SkippedTotal, aside.Skipped.Count);
        var findings = await api.FindingsAsync("rita", key);
        Assert.Equal("open", findings.Showing);
        Assert.Empty(findings.Items);
        Assert.Equal("all", (await api.FindingsAsync("rita", key, "all")).Showing);
        Assert.Empty((await api.SendOpenFindingsAsync("rita", key)).Items);
        Assert.Equal(HttpStatusCode.NotFound, await RefusedAsync(() => api.SetFindingStatusAsync("rita", key, new FindingStatus(-1, "mended"))));

        // the overrides as a file: what was clustered is in it
        var overrides = await api.OverridesAsync("rita", key);
        Assert.True(overrides.ValueKind is JsonValueKind.Object or JsonValueKind.Array);
        Assert.Contains("Thomas Agnew", overrides.GetRawText());
        Assert.Equal(HttpStatusCode.NotFound, await RefusedAsync(() => api.OverridesAsync("mallory", key)));
    }
}
