using System.Net;
using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Alignment.Reconciliation;
using Microsoft.Extensions.DependencyInjection;

namespace LinkedArtNet.Alignment.Api.Tests;

/// <summary>
/// One entity through the API (the split, piece 3, 2026-12-11): everything known of it in one answer, and what a person may
/// do to it by hand, each act answered in words.
/// </summary>
[Collection("api")]
public class EntityApiTests(ApiFixture fixture)
{
    private async Task<(string Project, AlignmentClient Api)> ProjectAsync()
    {
        var api = fixture.Client();
        var key = "one-" + Guid.NewGuid().ToString("N")[..10];
        await api.MakeProjectAsync("owner", new(key, "One entity", $"https://data.example.org/{key}/"));
        foreach (var name in new[] { "Gainsborough, Thomas", "Gainsborough Dupont", "Reynolds, Joshua" }) await fixture.Store.CollectAsync(key, "names", name);
        var project = (await fixture.Factory.Services.GetRequiredService<ProjectServices>().GetAsync(key))!;
        await project.Reconciler.RunAsync(key);
        return (key, api);
    }

    private static async Task<HttpStatusCode> RefusedAsync(Func<Task> act) => (await Assert.ThrowsAsync<AlignmentApiException>(act)).Status;

    [ApiFact]
    public async Task An_entity_is_read_whole_and_changed_by_hand()
    {
        var (key, api) = await ProjectAsync();
        var thomas = (await api.EntitiesAsync("owner", key, q: "Gainsborough, Thomas")).Items.First(e => e.Label == "Gainsborough, Thomas");
        var reynolds = (await api.EntitiesAsync("owner", key, q: "Reynolds")).Items.Single();

        // read: a placeholder, standing for its one string, with nothing aligned
        var read = await api.EntityAsync("owner", key, thomas.Id);
        Assert.Equal(thomas.Id, read.Id);
        Assert.Equal("Gainsborough, Thomas", read.Label);
        Assert.Equal(EntityStatuses.Provisional, read.Status);
        Assert.True(read.Placeholder);
        Assert.Empty(read.IdentifierSets);
        var own = Assert.Single(read.Strings);
        Assert.Equal("Gainsborough, Thomas", own.Text);
        Assert.Equal("names", own.Context);
        Assert.Null(read.MergedInto);
        Assert.Empty(read.Sources);
        Assert.Equal(HttpStatusCode.NotFound, await RefusedAsync(() => api.EntityAsync("owner", key, thomas.Id + "x")));
        Assert.Equal(HttpStatusCode.NotFound, await RefusedAsync(() => api.EntityAsync("mallory", key, thomas.Id)));

        // a label: the old one kept as another name
        var done = await api.EntityActAsync("owner", key, "label", new LabelChange(thomas.Id, "Thomas Gainsborough"));
        Assert.Equal(thomas.Id, done.Id);
        Assert.Equal("Label saved.", done.Said);
        read = await api.EntityAsync("owner", key, thomas.Id);
        Assert.Equal("Thomas Gainsborough", read.Label);
        Assert.Contains("Gainsborough, Thomas", read.OtherLabels);

        // a class, by its word in any case; a word that is no class is refused in words
        Assert.Equal("Class: group.", (await api.EntityActAsync("owner", key, "class", new ClassChange(thomas.Id, "Group"))).Said);
        Assert.Equal("group", (await api.EntityAsync("owner", key, thomas.Id)).Class);
        Assert.Equal(HttpStatusCode.Conflict, await RefusedAsync(() => api.EntityActAsync("owner", key, "class", new ClassChange(thomas.Id, "splendid"))));
        await api.EntityActAsync("owner", key, "class", new ClassChange(thomas.Id, "person"));

        // an identifier: added, shown in a set, and no longer a placeholder; the same one is refused to another entity, which is told who holds it
        const string ulan = "http://vocab.getty.edu/ulan/500115200";
        await api.EntityActAsync("owner", key, "identifiers", new IdentifierToAdd(thomas.Id, ulan));
        read = await api.EntityAsync("owner", key, thomas.Id);
        var held = Assert.Single(read.IdentifierSets.SelectMany(s => s.Identifiers));
        Assert.Equal(ulan, held.Uri);
        Assert.Equal("ulan", held.Source);
        Assert.False(held.InStore);
        Assert.False(read.Placeholder);
        var twin = await Assert.ThrowsAsync<AlignmentApiException>(() => api.EntityActAsync("owner", key, "identifiers", new IdentifierToAdd(reynolds.Id, ulan)));
        Assert.Equal(HttpStatusCode.Conflict, twin.Status);
        Assert.Equal(thomas.Id, twin.Holder);

        // confirmed, with a note, both in the history under the person's name
        await api.EntityActAsync("owner", key, "confirm", new Confirmation(thomas.Id));
        await api.EntityActAsync("owner", key, "notes", new NoteToAdd(thomas.Id, "Checked against the catalogue."));
        read = await api.EntityAsync("owner", key, thomas.Id);
        Assert.Equal(EntityStatuses.Confirmed, read.Status);
        Assert.Contains(read.History, h => h.Text == "Checked against the catalogue." && h.Who == "owner");

        // the identifier removed
        Assert.Equal("Identifier removed.", (await api.EntityActAsync("owner", key, "identifiers/remove", new IdentifiersToRemove(thomas.Id, [ulan]))).Said);
        Assert.Empty((await api.EntityAsync("owner", key, thomas.Id)).IdentifierSets);

        // merged: the answer names the entity that stands, and the one merged away says where it went
        var merged = await api.EntityActAsync("owner", key, "merge", new MergeInto(reynolds.Id, thomas.Id));
        Assert.Equal(thomas.Id, merged.Id);
        var gone = await api.EntityAsync("owner", key, reynolds.Id);
        Assert.Equal(EntityStatuses.Merged, gone.Status);
        Assert.Equal(thomas.Id, gone.MergedInto);
        Assert.Contains((await api.EntityAsync("owner", key, thomas.Id)).Strings, s => s.Text == "Reynolds, Joshua");

        // refusals: no entity named, an entity the project has not, a stranger
        Assert.Equal(HttpStatusCode.BadRequest, await RefusedAsync(() => api.EntityActAsync("owner", key, "notes", new NoteToAdd("", "x"))));
        Assert.Equal(HttpStatusCode.NotFound, await RefusedAsync(() => api.EntityActAsync("owner", key, "label", new LabelChange(thomas.Id + "x", "x"))));
        Assert.Equal(HttpStatusCode.NotFound, await RefusedAsync(() => api.EntityActAsync("mallory", key, "label", new LabelChange(thomas.Id, "x"))));
    }

    [ApiFact]
    public async Task The_authority_files_are_searched_by_name_and_candidates_carry_clues()
    {
        var (key, api) = await ProjectAsync();
        Assert.Empty(await api.AuthoritySearchAsync("owner", key, "Gainsborough")); // no file is loaded for the tests
        Assert.Equal(HttpStatusCode.BadRequest, await RefusedAsync(() => api.AuthoritySearchAsync("owner", key, " ")));
        Assert.Equal(HttpStatusCode.NotFound, await RefusedAsync(() => api.AuthoritySearchAsync("mallory", key, "Gainsborough")));

        // with clues, each of the first found says how many strings stand on it
        var found = await api.EntitiesAsync("owner", key, q: "gainsborough", clues: true);
        Assert.Equal(2, found.Items.Count);
        Assert.All(found.Items, e => Assert.Equal(1, e.Strings));
        Assert.All((await api.EntitiesAsync("owner", key, q: "gainsborough")).Items, e => Assert.Null(e.Strings));
    }

    [ApiFact]
    public async Task Entities_are_compared_side_by_side_and_said_to_be_one_thing_or_two()
    {
        var (key, api) = await ProjectAsync();
        var thomas = (await api.EntitiesAsync("owner", key, q: "Gainsborough, Thomas")).Items.First(e => e.Label == "Gainsborough, Thomas");
        var dupont = (await api.EntitiesAsync("owner", key, q: "Gainsborough Dupont")).Items.First(e => e.Label == "Gainsborough Dupont");
        var reynolds = (await api.EntitiesAsync("owner", key, q: "Reynolds")).Items.Single();

        // side by side: each once, in the order asked, an id that is not the project's left out; a confirmed one is the one suggested
        await api.EntityActAsync("owner", key, "identifiers", new IdentifierToAdd(dupont.Id, "http://vocab.getty.edu/ulan/500003456"));
        await api.EntityActAsync("owner", key, "confirm", new Confirmation(dupont.Id));
        var compared = await api.CompareAsync("owner", key, [thomas.Id, dupont.Id, thomas.Id, "https://data.example.org/elsewhere/x"]);
        Assert.Equal([thomas.Id, dupont.Id], compared.Entities.Select(e => e.Id));
        Assert.Equal(dupont.Id, compared.Suggested);
        Assert.False(compared.ClassesDiffer);
        Assert.All(compared.Entities, e => { Assert.Equal(1, e.Strings); Assert.Single(e.Sample); });
        var held = Assert.Single(compared.Entities[1].Identifiers);
        Assert.Equal("ulan", held.Source);
        Assert.Equal(1, compared.Entities[1].IdentifierCount);
        Assert.Empty((await api.CompareAsync("owner", key, [])).Entities);
        Assert.Equal(HttpStatusCode.NotFound, await RefusedAsync(() => api.CompareAsync("mallory", key, [thomas.Id])));

        // two things: a note on each naming the other
        var two = await api.EntityActAsync("owner", key, "two-things", new TwoThings(thomas.Id, reynolds.Id, "a painter and another painter"));
        Assert.Contains("noted as two things, with your reason", two.Said);
        Assert.Contains((await api.EntityAsync("owner", key, thomas.Id)).History, h => h.Text.Contains(reynolds.Id) && h.Text.Contains("a painter and another painter"));
        Assert.Contains((await api.EntityAsync("owner", key, reynolds.Id)).History, h => h.Text.Contains(thomas.Id));
        Assert.Equal(HttpStatusCode.Conflict, await RefusedAsync(() => api.EntityActAsync("owner", key, "two-things", new TwoThings(thomas.Id, thomas.Id))));

        // one thing: the others merged into the one kept, an identifier left out on the way, the label given
        Assert.Equal(HttpStatusCode.Conflict, await RefusedAsync(() => api.MergeAsync("owner", key, new MergeMany(thomas.Id, []))));
        var merged = await api.MergeAsync("owner", key, new MergeMany(thomas.Id, [dupont.Id, reynolds.Id], "The painters", null, ["http://vocab.getty.edu/ulan/500003456"]));
        Assert.Equal(thomas.Id, merged.Id);
        Assert.Contains("1 identifier left out", merged.Said);
        var kept = await api.EntityAsync("owner", key, thomas.Id);
        Assert.Equal("The painters", kept.Label);
        Assert.Equal(3, kept.Strings.Count);
        Assert.Empty(kept.IdentifierSets);
        Assert.Equal(thomas.Id, (await api.EntityAsync("owner", key, dupont.Id)).MergedInto);
        Assert.Equal(thomas.Id, (await api.EntityAsync("owner", key, reynolds.Id)).MergedInto);
        Assert.Equal(HttpStatusCode.NotFound, await RefusedAsync(() => api.MergeAsync("mallory", key, new MergeMany(thomas.Id, [dupont.Id]))));
    }
}
