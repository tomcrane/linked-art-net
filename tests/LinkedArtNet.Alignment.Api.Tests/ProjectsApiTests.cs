using System.Net;
using System.Text.Json;
using LinkedArtNet.Alignment.Client;

namespace LinkedArtNet.Alignment.Api.Tests;

/// <summary>
/// Projects through the API (the split, piece 3, 2026-12-08): making one, its figures, its rules, its members, and what has
/// happened in it. Through the typed client, as the workbench calls.
/// </summary>
[Collection("api")]
public class ProjectsApiTests(ApiFixture fixture)
{
    private static string Key() => "prj-" + Guid.NewGuid().ToString("N")[..10];

    private static async Task<AlignmentApiException> RefusedAsync(Func<Task> call) => await Assert.ThrowsAsync<AlignmentApiException>(call);

    [ApiFact]
    public async Task An_owner_makes_a_project_and_no_one_else_does()
    {
        var api = fixture.Client();
        var key = Key();

        Assert.True((await api.MeAsync("owner")).Owner);
        Assert.False((await api.MeAsync("mallory")).Owner);
        Assert.Equal(["none", "marc", "pmc-library"], (await api.StartingRulesAsync()).Select(s => s.Name));

        Assert.Equal(HttpStatusCode.Forbidden, (await RefusedAsync(() => api.MakeProjectAsync("mallory", new(key, "Not hers", "https://data.example.org/x/")))).Status);
        Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.MakeProjectAsync("owner", new("Not A Key", "A name", "https://data.example.org/x/")))).Status);
        Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.MakeProjectAsync("owner", new(key, "", "https://data.example.org/x/")))).Status);
        Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.MakeProjectAsync("owner", new(key, "A name", "not an address")))).Status);
        Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.MakeProjectAsync("owner", new(key, "A name", "https://data.example.org/x/", StartFrom: "nothing-there")))).Status);

        var made = await api.MakeProjectAsync("owner", new(key, "  A made project ", $"https://data.example.org/{key}/", " for the tests ", "marc"));
        Assert.Equal((key, "A made project", "for the tests", "owner"), (made.Project, made.Name, made.Description, made.Role));
        Assert.Equal(HttpStatusCode.Conflict, (await RefusedAsync(() => api.MakeProjectAsync("owner", new(key, "Again", "https://data.example.org/x/")))).Status);

        // it is there, empty, with the rules it started from; to anyone with no part in it, it is not there at all
        var detail = await api.ProjectAsync("owner", key);
        Assert.Equal((key, "owner", true), (detail.Project, detail.Role, detail.RulesSaved));
        Assert.Equal((0L, 0L, 0L, 0L), (detail.Figures.Entities, detail.Figures.Strings, detail.Figures.OnAnEntity, detail.Figures.OnNone));
        Assert.Empty(detail.Queue);
        // asked without its figures (a page that wants only the name and the role): the same project, nothing counted
        var lean = await api.ProjectAsync("owner", key, figures: false);
        Assert.Equal((key, "owner", true, 0L), (lean.Project, lean.Role, lean.RulesSaved, lean.Figures.Strings));
        Assert.Empty((await api.RulesAsync("owner", key, "marc")).Differences!);
        Assert.NotEmpty((await api.RulesAsync("owner", key, "none")).Differences!);
        Assert.Contains(await api.ProjectsAsync("owner"), p => p.Project == key);
        Assert.Equal(HttpStatusCode.NotFound, (await RefusedAsync(() => api.ProjectAsync("mallory", key))).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await RefusedAsync(() => api.RulesAsync("mallory", key))).Status);
        Assert.Empty(await api.RunsAsync("owner", key));
        Assert.Empty(await api.ChangesAsync("owner", key));

        // a dry run of the rules is listed among the runs, marked as such; a matching run is not
        await fixture.Store.StartRunAsync(key, "{\"shadow\": true, \"method\": \"queued\"}");
        await fixture.Store.StartRunAsync(key, "{\"sources\": []}");
        var runs = await api.RunsAsync("owner", key);
        Assert.Equal([false, true], runs.OrderByDescending(r => r.StartedAt).Select(r => r.Dry));
    }

    [ApiFact]
    public async Task Members_are_given_roles_and_the_roles_decide()
    {
        var api = fixture.Client();
        var key = Key();
        await api.MakeProjectAsync("owner", new(key, "Members", $"https://data.example.org/{key}/"));

        Assert.Empty(await api.MembersAsync("owner", key));
        Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.SetMemberAsync("owner", key, "rita", "queen"))).Status);
        Assert.Equal("reviewer", (await api.SetMemberAsync("owner", key, "rita", "reviewer")).Role);
        Assert.Equal("operator", (await api.SetMemberAsync("owner", key, "oscar", "operator")).Role);
        Assert.Equal(["oscar", "rita"], (await api.MembersAsync("owner", key)).Select(m => m.Login).Order());

        // a reviewer sees the project and its rules, and may change neither rules nor members
        Assert.Equal("reviewer", (await api.ProjectAsync("rita", key)).Role);
        Assert.False((await api.RulesAsync("rita", key)).Rules.ValueKind == JsonValueKind.Undefined);
        Assert.Equal(HttpStatusCode.Forbidden, (await RefusedAsync(() => api.SaveRulesAsync("rita", key, new(StartFrom: "marc")))).Status);
        Assert.Equal(HttpStatusCode.Forbidden, (await RefusedAsync(() => api.MembersAsync("rita", key))).Status);
        Assert.Equal(HttpStatusCode.Forbidden, (await RefusedAsync(() => api.SetMemberAsync("oscar", key, "oscar", "owner"))).Status);

        // an operator saves rules: by name, whole, and not at all when they are neither or both
        var marc = await api.SaveRulesAsync("oscar", key, new(StartFrom: "marc"));
        Assert.True(marc.Saved);
        Assert.Empty((await api.RulesAsync("oscar", key, "marc")).Differences!);
        var none = (await api.RulesAsync("oscar", key, "none")).Differences!;
        Assert.NotEmpty(none);
        await api.SaveRulesAsync("oscar", key, new(Rules: JsonDocument.Parse("{}").RootElement));
        Assert.Empty((await api.RulesAsync("oscar", key, "none")).Differences!);
        Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.SaveRulesAsync("oscar", key, new()))).Status);
        Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.SaveRulesAsync("oscar", key, new(JsonDocument.Parse("{}").RootElement, "marc")))).Status);
        Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.SaveRulesAsync("oscar", key, new(Rules: JsonDocument.Parse("[1]").RootElement)))).Status);
        Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.RulesAsync("oscar", key, "nothing-there"))).Status);

        // a role changed, and one taken away: she is then a stranger to it
        Assert.Equal("owner", (await api.SetMemberAsync("owner", key, "oscar", "owner")).Role);
        await api.RemoveMemberAsync("oscar", key, "rita");
        await api.RemoveMemberAsync("oscar", key, "rita"); // again: nothing to do, and no error
        Assert.Equal(["oscar"], (await api.MembersAsync("oscar", key)).Select(m => m.Login));
        Assert.Equal(HttpStatusCode.NotFound, (await RefusedAsync(() => api.ProjectAsync("rita", key))).Status);
    }
}
