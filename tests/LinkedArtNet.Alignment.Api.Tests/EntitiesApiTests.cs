using System.Net;
using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Alignment.Reconciliation;
using Microsoft.Extensions.DependencyInjection;

namespace LinkedArtNet.Alignment.Api.Tests;

/// <summary>
/// A project's entities and its search through the API (the split, piece 3, 2026-12-11): listed a page at a time, counted,
/// found by name, and the one question asked of strings, entities and records together.
/// </summary>
[Collection("api")]
public class EntitiesApiTests(ApiFixture fixture)
{
    /// <summary>A project with no rules and three names collected and matched: with no authority file to find them in, each stands on an entity of its own.</summary>
    private async Task<(string Project, AlignmentClient Api)> ProjectAsync()
    {
        var api = fixture.Client();
        var key = "ent-" + Guid.NewGuid().ToString("N")[..10];
        await api.MakeProjectAsync("owner", new(key, "Entities", $"https://data.example.org/{key}/"));
        foreach (var name in new[] { "Gainsborough, Thomas", "Gainsborough Dupont", "Reynolds, Joshua" }) await fixture.Store.CollectAsync(key, "names", name);
        var project = (await fixture.Factory.Services.GetRequiredService<ProjectServices>().GetAsync(key))!;
        await project.Reconciler.RunAsync(key);
        return (key, api);
    }

    [ApiFact]
    public async Task Entities_are_listed_a_page_at_a_time_counted_and_found_by_name()
    {
        var (key, api) = await ProjectAsync();
        var held = (await api.ProjectAsync("owner", key)).Figures.Entities;
        Assert.True(held > 0, "the three names should each stand on an entity");

        // the counts add up to what the project holds, and so do the pages, one entity at a time, none twice
        var counts = await api.EntityCountsAsync("owner", key);
        Assert.Equal(held, counts.Sum(c => c.Count));
        Assert.All(counts, c => { Assert.Contains(c.Status, EntityStatuses.All); Assert.Contains(c.Class, EntityClasses.All); });
        var seen = new List<EntitySummary>(); string? after = null;
        do
        {
            var page = await api.EntitiesAsync("owner", key, after: after, limit: 1);
            seen.AddRange(page.Items);
            after = page.Next;
        } while (after is not null && seen.Count < 50);
        Assert.Equal(held, seen.Count);
        Assert.Equal(seen.Count, seen.Select(e => e.Id).Distinct().Count());
        Assert.Null((await api.EntitiesAsync("owner", key)).Next); // fewer than a page: there is no next

        // narrowed: each pair of status and class gives as many as its count says; a pair the project has none of gives none
        foreach (var c in counts) Assert.Equal(c.Count, (await api.EntitiesAsync("owner", key, status: c.Status, @class: c.Class)).Items.Count);
        Assert.Empty((await api.EntitiesAsync("owner", key, status: EntityStatuses.Merged)).Items);
        Assert.Equal(seen.Count, (await api.EntitiesAsync("owner", key, status: "PROVISIONAL")).Items.Count + (await api.EntitiesAsync("owner", key, status: "aligned")).Items.Count + (await api.EntitiesAsync("owner", key, status: "confirmed")).Items.Count);

        // by name
        var found = await api.EntitiesAsync("owner", key, q: "gainsborough");
        Assert.Equal(2, found.Items.Count);
        Assert.Null(found.Next);
        Assert.All(found.Items, e => Assert.Contains("Gainsborough", e.Label));
        Assert.Empty((await api.EntitiesAsync("owner", key, q: "hogarth")).Items);

        Assert.Equal(HttpStatusCode.BadRequest, (await Assert.ThrowsAsync<AlignmentApiException>(() => api.EntitiesAsync("owner", key, status: "splendid"))).Status);
        Assert.Equal(HttpStatusCode.BadRequest, (await Assert.ThrowsAsync<AlignmentApiException>(() => api.EntitiesAsync("owner", key, @class: "3"))).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await Assert.ThrowsAsync<AlignmentApiException>(() => api.EntitiesAsync("mallory", key))).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await Assert.ThrowsAsync<AlignmentApiException>(() => api.EntityCountsAsync("mallory", key))).Status);
    }

    [ApiFact]
    public async Task A_search_asks_the_strings_the_entities_and_the_records_at_once()
    {
        var (key, api) = await ProjectAsync();

        var found = await api.SearchAsync("owner", key, "  Gainsborough ");
        Assert.Equal("Gainsborough", found.Query);
        Assert.Equal(["Gainsborough Dupont", "Gainsborough, Thomas"], found.Strings.Select(s => s.Text).Order());
        Assert.False(found.MoreStrings);
        Assert.All(found.Strings, s => { Assert.Equal("names", s.Context); Assert.Equal("names", s.Field); Assert.NotNull(s.Method); Assert.NotNull(s.Entity); });
        // a string's own placeholder, with nothing else known of it, is not given a second time as an entity
        Assert.DoesNotContain(found.Entities, e => e.Status == EntityStatuses.Provisional && e.Identifiers.Count == 0 && found.Strings.Any(s => s.Entity == e.Id));
        Assert.Empty(found.Records);

        var nothing = await api.SearchAsync("owner", key, "hogarth");
        Assert.Empty(nothing.Strings); Assert.Empty(nothing.Entities); Assert.Empty(nothing.Records);

        Assert.Equal(HttpStatusCode.BadRequest, (await Assert.ThrowsAsync<AlignmentApiException>(() => api.SearchAsync("owner", key, "g"))).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await Assert.ThrowsAsync<AlignmentApiException>(() => api.SearchAsync("mallory", key, "gainsborough"))).Status);
    }
}
