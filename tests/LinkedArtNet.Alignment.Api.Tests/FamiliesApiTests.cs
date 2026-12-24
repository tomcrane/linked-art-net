using System.Net;
using LinkedArtNet.Alignment;
using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Alignment.Reconciliation;
using Microsoft.Extensions.DependencyInjection;

namespace LinkedArtNet.Alignment.Api.Tests;

/// <summary>
/// The families of names through the API (the split, piece 3, 2026-12-11): the families listed, one read whole, what a person
/// says of it kept in the project's rules, and the AI helper refused in words where the back end has no key. The helper itself
/// is never asked by a test: it costs money.
/// </summary>
[Collection("api")]
public class FamiliesApiTests(ApiFixture fixture)
{
    private static async Task<HttpStatusCode> RefusedAsync(Func<Task> act) => (await Assert.ThrowsAsync<AlignmentApiException>(act)).Status;

    [ApiFact]
    public async Task A_kept_thing_none_of_whose_names_is_decided_is_listed_as_waiting_for_the_desk()
    {
        var api = fixture.Client();
        var key = "fhd-" + Guid.NewGuid().ToString("N")[..10];
        await api.MakeProjectAsync("owner", new(key, "Held", $"https://data.example.org/{key}/", StartFrom: "pmc-library"));
        var collected = new Dictionary<string, long>();
        foreach (var name in new[] { "Agnew's", "Thos. Agnew & Sons", "Agnew & Sons", "Sotheby's" }) collected[name] = (await fixture.Store.CollectAsync(key, "publisher", name)).Id;
        Assert.Empty((await api.FamiliesHeldAsync("owner", key)).Things);                   // nothing kept, nothing held

        var family = await api.FamilyAsync("owner", key, "Agnew");
        var names = family.Groups.SelectMany(g => g.Names).ToList();
        var gallery = names.First(n => n.Text == "Agnew's"); var firm = names.First(n => n.Text == "Thos. Agnew & Sons"); var other = names.First(n => n.Text == "Agnew & Sons");
        await api.SayOfFamilyAsync("owner", key, new FamilySaying(family.Seed, [new(gallery.Name, "A"), new(firm.Name, "A"), new(other.Name, "-")]));

        // one of the thing's names waits at the desk on a placeholder, as a run leaves it; the other was never matched
        var project = (await fixture.Factory.Services.GetRequiredService<ProjectServices>().GetAsync(key))!;
        var placeholder = await fixture.Store.AddEntityAsync(key, new NewEntity(EntityClass.Group, "Thos. Agnew & Sons", ["Thos. Agnew & Sons"]), project.Scheme);
        await fixture.Store.DecideAsync(collected["Thos. Agnew & Sons"], placeholder.Id, DecisionMethod.Queued, "{}");

        var held = Assert.Single((await api.FamiliesHeldAsync("owner", key)).Things);
        Assert.Equal("agnew", held.Family);
        Assert.Equal(2, held.Names);
        Assert.Equal(2, held.WaitingStrings);
        Assert.Equal(collected["Thos. Agnew & Sons"], Assert.Single(held.First).Id);     // only a name at the desk is offered to start with
        Assert.Equal(HttpStatusCode.NotFound, await RefusedAsync(() => api.FamiliesHeldAsync("mallory", key)));

        // decided at the desk, the name it offered no longer waits: the list, held a while, is made again at once and the thing has a
        // name decided, so it is no longer held
        var decidedOn = await fixture.Store.AddEntityAsync(key, new NewEntity(EntityClass.Group, "Thos. Agnew & Sons Ltd", ["Thos. Agnew & Sons Ltd"]), project.Scheme);
        await fixture.Store.DecideAsync(collected["Thos. Agnew & Sons"], decidedOn.Id, DecisionMethod.Human, "{}");
        Assert.Empty((await api.FamiliesHeldAsync("owner", key)).Things);

        // carried out for real: the three names kept as one thing, one on the entity of most records, one alone on an entity of its
        // own, one waiting on a placeholder as a run leaves it. The lone entity is merged into the thing's, and the waiting name decided onto it.
        await api.SayOfFamilyAsync("owner", key, new FamilySaying(family.Seed, [new(gallery.Name, "A"), new(firm.Name, "A"), new(other.Name, "A")]));
        await fixture.Store.PutExamplesAsync([.. Enumerable.Range(1, 3).Select(n => new StringExample(collected["Thos. Agnew & Sons"], "r" + n, "lib", "A catalogue", "1900", "publisher", "{}"))]);
        var lone = await fixture.Store.AddEntityAsync(key, new NewEntity(EntityClass.Group, "Agnew's", ["Agnew's"]), project.Scheme);
        await fixture.Store.DecideAsync(collected["Agnew's"], lone.Id, DecisionMethod.Human, "{}");
        // a name no matching has read has no decision: the plan says it apart and does not count it as a name it will decide
        var before = await api.FamilyPlanAsync("owner", key, family.Seed);
        Assert.Equal((0, 1, 1), (before.Decide, before.NotMatched, Assert.Single(before.Things).NotMatched));
        var waits = await fixture.Store.AddEntityAsync(key, new NewEntity(EntityClass.Group, "Agnew & Sons", ["Agnew & Sons"]), project.Scheme);
        await fixture.Store.DecideAsync(collected["Agnew & Sons"], waits.Id, DecisionMethod.Queued, "{}");
        var plan = await api.FamilyPlanAsync("owner", key, family.Seed);
        var thing = Assert.Single(plan.Things);
        Assert.Equal(decidedOn.Id, thing.TargetId);
        Assert.Equal((1, 0, 1), (plan.Decide, plan.Move, plan.Merge));
        var carried = await api.CarryOutFamilyAsync("owner", key, family.Seed);
        Assert.Equal((1, 0, 1), (carried.Decided, carried.Moved, carried.Merged));
        Assert.Equal(decidedOn.Id, (await fixture.Store.DecisionForAsync(collected["Agnew & Sons"]))!.EntityId);
        Assert.Equal(decidedOn.Id, (await fixture.Store.GetEntityAsync(lone.Id))!.MergedInto);
        var after = await api.FamilyPlanAsync("owner", key, family.Seed);
        Assert.Equal((0, 0, 0), (after.Decide, after.Move, after.Merge));
        Assert.Equal(0, after.NotMatched);
    }

    [ApiFact]
    public async Task A_family_is_read_whole_and_what_is_said_of_it_is_kept()
    {
        var api = fixture.Client();
        var key = "fam-" + Guid.NewGuid().ToString("N")[..10];
        await api.MakeProjectAsync("owner", new(key, "Families", $"https://data.example.org/{key}/", StartFrom: "pmc-library"));
        var collected = new Dictionary<string, long>();
        foreach (var name in new[] { "Christie's", "Christie, Manson & Woods", "Christie's East", "Sotheby's" }) collected[name] = (await fixture.Store.CollectAsync(key, "publisher", name)).Id;
        await api.SetMemberAsync("owner", key, "rita", "reviewer");

        // the list: a project of four names has too few for a family to be found from the strings alone
        var all = await api.FamiliesAsync("owner", key);
        Assert.Equal(all.Total, all.Items.Count);
        Assert.NotEmpty(all.Fields);
        // nothing has been matched in this project, so what a family would settle is not known: no line is drawn and none is over it
        // (the owner at a learner's Families page, 2026-12-24: every family "would settle 0" at the stop before the matching)
        Assert.Equal((0, 0, false), (all.Line, all.AboveLine, all.LineByShare));
        Assert.Equal(all.AboveLine, all.AboveLineNotLooked);                       // nothing spoken of yet
        Assert.Equal(all.Items.OrderByDescending(f => f.Settles).Select(f => f.Settles), all.Items.Select(f => f.Settles));

        // asked for by a word: every name that holds it, gathered because it was asked for
        var family = await api.FamilyAsync("owner", key, "Christie");
        Assert.Equal("christie", family.Key);
        Assert.True(family.OnAsking || all.Items.Any(f => f.Seeds.Contains("christie")));
        Assert.Equal(3, family.Names);
        var names = family.Groups.SelectMany(g => g.Names).ToList();
        Assert.Equal(["Christie's", "Christie's East", "Christie, Manson & Woods"], names.Select(n => n.Text).Order(StringComparer.Ordinal));
        Assert.DoesNotContain(names, n => n.Text == "Sotheby's");
        Assert.Null(family.Said);
        Assert.Null(family.Helper.Answer);
        Assert.Null(family.Helper.Asking);
        Assert.NotEmpty(family.RelationKinds);
        Assert.Contains("A", family.Letters);
        Assert.Equal(HttpStatusCode.NotFound, await RefusedAsync(() => api.FamilyAsync("owner", key, "nothing of the kind")));
        Assert.Equal(HttpStatusCode.NotFound, await RefusedAsync(() => api.FamilyAsync("mallory", key, "Christie")));

        // said: two of the names are one thing, the third stands apart, and a relation is told between them
        var house = names.First(n => n.Text == "Christie's");
        var firm = names.First(n => n.Text == "Christie, Manson & Woods");
        var east = names.First(n => n.Text == "Christie's East");
        Assert.Equal(HttpStatusCode.Forbidden, await RefusedAsync(() => api.SayOfFamilyAsync("rita", key, new FamilySaying(family.Seed, Left: true)))); // a reviewer reads, an operator says
        var kept = await api.SayOfFamilyAsync("owner", key, new FamilySaying(family.Seed, [new(house.Name, "A"), new(firm.Name, "A"), new(east.Name, "-")],
            NewRelation: new NewRelation(east.Name, family.RelationKinds[0].Kind, house.Name, null, "1979", "told for the test")));
        Assert.Contains("Kept: 1 thing of several names", kept.Said);
        Assert.Contains("1 name standing apart", kept.Said);
        Assert.Contains("1 relation between the bodies kept", kept.Said);

        var again = await api.FamilyAsync("owner", key, kept.Seed);
        Assert.NotNull(again.Said);
        Assert.False(again.Said!.Left);
        Assert.Equal(1, again.Said.Things);
        Assert.Equal("owner", again.Said.By);
        Assert.Equal(0, again.Said.NewNames);
        var thing = again.Groups.Single(g => g.Letter == "A");
        Assert.Equal(new[] { firm.Name, house.Name }.Order(StringComparer.Ordinal), thing.Names.Select(n => n.Name).Order(StringComparer.Ordinal));
        Assert.Equal([east.Name], again.Groups.Single(g => g.Letter == "").Names.Select(n => n.Name));
        var relation = Assert.Single(again.Relations);
        Assert.True(relation.Kept);
        Assert.Equal("Christie's East", relation.From);
        Assert.Equal("Christie's", relation.To);
        Assert.Equal("owner", relation.Source);
        Assert.Contains("christie", (await api.RulesAsync("owner", key)).Rules.GetRawText());

        // what carrying it out would do, read before it is done: its one thing has no name decided yet, so it waits for the desk,
        // and carrying it out changes nothing; a reviewer reads the plan and only an operator carries it out
        var plan = await api.FamilyPlanAsync("rita", key, kept.Seed);
        Assert.True(plan.Kept);
        var planned = Assert.Single(plan.Things);
        Assert.Equal(2, planned.Names);
        Assert.NotNull(planned.Held);
        Assert.Null(planned.TargetId);
        Assert.Equal(1, plan.Held);
        Assert.False(plan.AnythingToDo);
        Assert.Equal(HttpStatusCode.Forbidden, await RefusedAsync(() => api.CarryOutFamilyAsync("rita", key, kept.Seed)));
        var carried = await api.CarryOutFamilyAsync("owner", key, kept.Seed);
        Assert.Equal((0, 0, 0), (carried.Decided, carried.Moved, carried.Merged));
        Assert.StartsWith("Nothing needed doing", carried.Said);

        // a desk card of one of the kept names says it is of the family, and with which names it was kept as one thing; a card of
        // a name of no family says nothing of one
        var project = (await fixture.Factory.Services.GetRequiredService<ProjectServices>().GetAsync(key))!;
        foreach (var name in new[] { "Christie, Manson & Woods", "Sotheby's" })
        {
            var placeholder = await fixture.Store.AddEntityAsync(key, new NewEntity(EntityClass.Group, name, [name]), project.Scheme);
            await fixture.Store.DecideAsync(collected[name], placeholder.Id, DecisionMethod.Queued, "{}");
        }
        var card = await api.DeskCardAsync("rita", key, id: collected["Christie, Manson & Woods"]);
        var ofFamily = Assert.Single(card.Families!);
        Assert.Equal("christie", ofFamily.Key);
        Assert.Equal("kept", ofFamily.Said);
        Assert.Equal("owner", ofFamily.By);
        Assert.Equal(2, ofFamily.ThingNames);
        Assert.NotNull(ofFamily.Thing);
        Assert.Empty((await api.DeskCardAsync("rita", key, id: collected["Sotheby's"])).Families!);

        // left: looked at, nothing said of it
        Assert.Contains("is left", (await api.SayOfFamilyAsync("owner", key, new FamilySaying(family.Seed, Left: true))).Said);
        Assert.True((await api.FamilyAsync("owner", key, family.Seed)).Said!.Left);
        Assert.False((await api.FamilyPlanAsync("owner", key, family.Seed)).Kept);
        Assert.Equal(HttpStatusCode.Conflict, await RefusedAsync(() => api.CarryOutFamilyAsync("owner", key, family.Seed)));
        Assert.Equal(HttpStatusCode.NotFound, await RefusedAsync(() => api.SayOfFamilyAsync("owner", key, new FamilySaying("nothing of the kind"))));

        // the helper: the message it would be sent can be read; with no key it is not asked, and says why
        var prompt = await api.HelperPromptAsync("owner", key, family.Seed);
        Assert.Equal("christie", prompt.Family);
        Assert.Contains("Christie, Manson & Woods", prompt.User);
        Assert.False((await api.HelperAskingAsync("owner", key, "christie")).Asking);
        if (!family.Helper.HasKey)
        {
            var noKey = await Assert.ThrowsAsync<AlignmentApiException>(() => api.AskHelperAsync("owner", key, new HelperRequest(family.Seed)));
            Assert.Equal(HttpStatusCode.Conflict, noKey.Status);
            Assert.Contains("ANTHROPIC_API_KEY", noKey.Message);
        }
        Assert.Equal(HttpStatusCode.Forbidden, await RefusedAsync(() => api.AskHelperAsync("rita", key, new HelperRequest(family.Seed))));
    }
}
