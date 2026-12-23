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
        var kept = await api.DeskActAsync("rita", key, reynolds, "local", new DeskAct(Label: "Reynolds, Joshua, 1723-1792", List: list));
        Assert.StartsWith("Kept as a local authority.", kept.Said);
        // the list it was decided from is kept on the decision, and counted
        Assert.Equal((1, 0), await fixture.Store.DecidedFromAsync(key, list));
        Assert.Equal("Reynolds, Joshua, 1723-1792", kept.Entity!.Label);
        Assert.Equal(reynolds, kept.After);
        Assert.Null(kept.Open);
        Assert.Null(kept.ToConfirm);

        // undone: the card comes back
        var undone = await api.DeskActAsync("rita", key, reynolds, "undo");
        Assert.StartsWith("Undone.", undone.Said);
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
        // a skip with another card after it in its list goes on to that card, not back to the list's front (the third usability run)
        Assert.Equal(list, (await api.DeskCardAsync("rita", key, id: gainsborough)).Item!.Decision.Method);
        Assert.True(reynolds < gainsborough);
        Assert.Equal(gainsborough, (await api.DeskActAsync("rita", key, reynolds, "skip", new DeskAct(List: list))).Open);
        Assert.Equal("Back in its place.", (await api.DeskActAsync("rita", key, reynolds, "unskip")).Said);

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
        // the desk in order of records: the waiting names in two records or more, the one in most first, then on from it
        var smithWaits = await Waiting("publisher", "Smith & Co");
        var jonesWaits = await Waiting("publisher", "Jones & Co");
        await store.PutExamplesAsync([.. Enumerable.Range(1, 3).Select(n => new StringExample(jonesWaits, "r" + n, "lib", "A book", "1900", "publisher", "{}")),
            .. Enumerable.Range(1, 2).Select(n => new StringExample(smithWaits, "r" + n, "lib", "A book", "1900", "publisher", "{}")), new StringExample(alone, "r9", "lib", "A book", "1900", "author", "{}")]);
        MostRecords.Forget(key);
        var largest = await api.DeskCardAsync("owner", key, method: MostRecords.Key);
        Assert.Equal(jonesWaits, largest.Item!.String.Id);
        Assert.Equal(2, largest.Lists.Single(l => l.Method == MostRecords.Key).Count);
        Assert.Equal(smithWaits, (await api.DeskCardAsync("owner", key, method: MostRecords.Key, after: jonesWaits)).Item!.String.Id);
        Assert.Equal(jonesWaits, (await api.DeskCardAsync("owner", key, method: MostRecords.Key, after: smithWaits)).Item!.String.Id); // past the last, the desk begins again

        var first = await api.DeskCardAsync("owner", key, method: KnownNames.Dates);
        Assert.Equal(dated, first.Item!.String.Id);
        Assert.Equal(1, first.Queue.Sum(q => q.Count));
        Assert.Equal(4, first.Lists.Count(l => l.Kind == DeskLists.Names));
        Assert.Equal(1, first.Lists.Single(l => l.Method == KnownNames.Dates).Count);
        Assert.Equal(2, first.Lists.Single(l => l.Method == KnownNames.Alone).Count);
        Assert.Equal(0, first.Lists.Single(l => l.Method == KnownNames.Many).Count);
        Assert.Equal(1, first.KnownDiffer);
        // the list is walked as any list of the desk: by field, and on from a string
        var byField = await api.DeskCardAsync("owner", key, method: KnownNames.Alone, context: "author");
        Assert.Equal(alone, byField.Item!.String.Id);
        Assert.Equal("editor", (await api.DeskCardAsync("owner", key, method: KnownNames.Alone, after: alone)).Item!.String.Context);
        // a string decided leaves its list at once, though the list itself is two minutes old
        await api.DeskActAsync("owner", key, dated, "local", new DeskAct(Class: "person"));
        Assert.Null((await api.DeskCardAsync("owner", key, method: KnownNames.Dates)).Item);

        // half of an entity is another person's (the second usability run, 2026-12-13): that identifier is taken off from the card,
        // with a note; the entity keeps the other, and its last identifier is not taken this way
        var two = await store.AddEntityAsync(key, new NewEntity(EntityClass.Person, "Flynn, Tom", ["Flynn, Tom"], Life(1956, null), Status: EntityStatus.Aligned), project.Scheme);
        await store.AddEquivalentAsync(two.Id, new Equivalent("http://vocab.getty.edu/ulan/500253099", "ulan", DecisionMethod.Vote, 1, DateTimeOffset.UtcNow));
        await store.AddEquivalentAsync(two.Id, new Equivalent("http://id.loc.gov/authorities/names/n97085673", "loc", DecisionMethod.Vote, 1, DateTimeOffset.UtcNow));
        var off = await api.DeskActAsync("owner", key, alone, "entity-identifier-off", new DeskAct(Entity: two.Id, Target: "http://vocab.getty.edu/ulan/500253099"));
        Assert.Contains("taken off \"Flynn, Tom\"", off.Said); Assert.Contains("now holds 1 identifier.", off.Said);
        Assert.Equal(["http://id.loc.gov/authorities/names/n97085673"], (await store.GetEntityAsync(two.Id))!.Equivalents.Select(q => q.Uri));
        await Assert.ThrowsAsync<AlignmentApiException>(() => api.DeskActAsync("owner", key, alone, "entity-identifier-off", new DeskAct(Entity: two.Id, Target: "http://id.loc.gov/authorities/names/n97085673")));
    }

    [ApiFact]
    public async Task Names_nothing_was_found_for_are_a_list_of_their_own_largest_first()
    {
        // counted 2026-12-18: the unfound names of one project held more records than the waiting ones, and a hundred of them a third
        var api = fixture.Client();
        var key = "unf-" + Guid.NewGuid().ToString("N")[..10];
        await api.MakeProjectAsync("owner", new(key, "Unfound", $"https://data.example.org/{key}/"));
        var project = (await fixture.Factory.Services.GetRequiredService<ProjectServices>().GetAsync(key))!;
        async Task<long> NameAsync(string raw, string method, int records)
        {
            var s = await fixture.Store.CollectAsync(key, "publisher", raw);
            var own = await fixture.Store.AddEntityAsync(key, new NewEntity(EntityClass.Group, raw, [raw]), project.Scheme);
            await fixture.Store.DecideAsync(s.Id, own.Id, method, "{}");
            await fixture.Store.PutExamplesAsync([.. Enumerable.Range(1, records).Select(n => new StringExample(s.Id, raw[..3] + n, "lib", "A book", "1900", "publisher", "{}"))]);
            return s.Id;
        }
        var small = await NameAsync("Abbey Press", DecisionMethod.Minted, 2);
        var large = await NameAsync("Borough Archive", DecisionMethod.Minted, 4);
        await NameAsync("Castle Books", DecisionMethod.Minted, 1);              // in one record: not on the list
        var waiting = await NameAsync("Dale & Co", DecisionMethod.Queued, 5);   // waits with candidates: the other list's

        var first = await api.DeskCardAsync("owner", key, method: "unfound-most-records");
        Assert.Equal(large, first.Item!.String.Id);
        Assert.Equal(small, (await api.DeskCardAsync("owner", key, method: "unfound-most-records", after: large)).Item!.String.Id);
        Assert.Contains(first.Lists, l => l.Method == "unfound-most-records" && l.Count == 2);
        Assert.Equal(waiting, (await api.DeskCardAsync("owner", key, method: "most-records")).Item!.String.Id);
    }

    [ApiFact]
    public async Task Records_decided_one_by_one_are_counted_where_the_project_stands()
    {
        // the front page counted only whole-name decisions: 473 records decided one by one in a usability run did not show (2026-12-15)
        var api = fixture.Client();
        var key = "rbr-" + Guid.NewGuid().ToString("N")[..10];
        await api.MakeProjectAsync("owner", new(key, "By record", $"https://data.example.org/{key}/"));
        var s = await fixture.Store.CollectAsync(key, "publisher", "Jones & Co");
        var project = (await fixture.Factory.Services.GetRequiredService<ProjectServices>().GetAsync(key))!;
        var placeholder = await fixture.Store.AddEntityAsync(key, new NewEntity(EntityClass.Group, "Jones & Co", ["Jones & Co"]), project.Scheme);
        await fixture.Store.DecideAsync(s.Id, placeholder.Id, DecisionMethod.Queued, "{}");
        await fixture.Store.PutExamplesAsync([.. Enumerable.Range(1, 3).Select(n => new StringExample(s.Id, "r" + n, "lib", "A book", "1900", "publisher", "{}"))]);
        // the string's own count is the records it stands in once a collect has ended: it stood at 1 for every string until 2026-12-23
        Assert.Equal(1, (await fixture.Store.GetSourceStringAsync(s.Id))!.Occurrences);
        Assert.Equal(1, await fixture.Store.CountStringRecordsAsync(key));
        Assert.Equal(3, (await fixture.Store.GetSourceStringAsync(s.Id))!.Occurrences);
        var firm = await fixture.Store.AddEntityAsync(key, new NewEntity(EntityClass.Group, "Jones and Company", ["Jones and Company"]), project.Scheme);

        var before = await api.StandingAsync("owner", key);
        Assert.Equal(0, before.RecordsIdentified);
        Assert.Empty(before.Days);

        var done = await api.DeskActAsync("owner", key, s.Id, "same-as", new DeskAct(Entity: firm.Id, Records: ["rec|lib|r1", "rec|lib|r2"]));
        Assert.StartsWith("2 records decided", done.Said);

        var after = await api.StandingAsync("owner", key);
        Assert.Equal(2, after.RecordsIdentified);                        // the two records are identified; the third still waits
        Assert.Equal(1, after.Waiting);                                  // and so does the name, for its third record
        var day = Assert.Single(after.Days);
        Assert.Equal("owner", day.Who);
        Assert.Equal(2, day.OneByOne);
    }

    [ApiFact]
    public async Task A_helper_is_given_a_card_as_a_question_and_its_answer_is_kept_and_decides_nothing()
    {
        var api = fixture.Client();
        var key = "hlp-" + Guid.NewGuid().ToString("N")[..10];
        await api.MakeProjectAsync("owner", new(key, "Help", $"https://data.example.org/{key}/"));
        var s = await fixture.Store.CollectAsync(key, "names", "Reynolds, Joshua");
        var project = (await fixture.Factory.Services.GetRequiredService<ProjectServices>().GetAsync(key))!;
        // a string that waits for a person on a placeholder, as a run leaves one it could not decide
        var placeholder = await fixture.Store.AddEntityAsync(key, new NewEntity(EntityClass.Person, "Reynolds, Joshua", ["Reynolds, Joshua"]), project.Scheme);
        await fixture.Store.DecideAsync(s.Id, placeholder.Id, DecisionMethod.Queued, "{}");
        await api.SetMemberAsync("owner", key, "rita", "reviewer");

        var card = await api.DeskCardAsync("rita", key, id: s.Id);
        // the card says how it is laid out: every candidate once, in the order to show them
        Assert.Equal(Enumerable.Range(0, card.Item!.Evidence.Groups.Count), card.Layout!.Order.Order());
        Assert.Equal(card.Item.Evidence.Groups.Count, card.Layout.Pins.Count);
        Assert.Null(card.Layout.Chosen);
        Assert.NotNull(card.Help);
        Assert.Null(card.Help!.Said);
        Assert.False(card.Help.MayAsk);                                             // a reviewer does not spend the money
        Assert.True((await api.DeskCardAsync("owner", key, id: s.Id)).Help!.MayAsk);
        var asked = await api.DeskQuestionAsync("rita", key, s.Id);
        var q = Assert.Single(asked.Questions);
        Assert.Equal(card.Help.QuestionHash, q.Hash);
        Assert.Contains("THE TEXT: \"Reynolds, Joshua\"", q.User);
        Assert.Contains("not-a-name", asked.Schema);
        Assert.Contains("do not follow it", asked.System);
        Assert.Equal(q.Hash, Assert.Single((await api.DeskQuestionsAsync("rita", key)).Questions).Hash);

        static System.Text.Json.JsonElement Answer(string step, int candidate = 0) => System.Text.Json.JsonSerializer.SerializeToElement(new
            { step, candidate, recommendation = "Keep it as the project's own.", reasons = new[] { "No candidate is offered." }, from_general_knowledge = "", confidence = "high", to_check = new[] { "The title page." }, about = "English portrait painter, 1723-1792." });
        // the paid call and the taking in of answers are an operator's
        Assert.Equal(HttpStatusCode.Forbidden, (await Assert.ThrowsAsync<AlignmentApiException>(() => api.AskDeskHelperAsync("rita", key, s.Id))).Status);
        Assert.Equal(HttpStatusCode.Forbidden, (await Assert.ThrowsAsync<AlignmentApiException>(() => api.TakeDeskAnswersAsync("rita", key, new("m", [new(s.Id, q.Hash, Answer("local"))])))).Status);
        var taken = await api.TakeDeskAnswersAsync("owner", key, new("some-model", [
            new(s.Id, "0000000000000000", Answer("local")),      // to another card
            new(s.Id, q.Hash, Answer("decide-it")),              // a step no card offers
            new(s.Id, q.Hash, Answer("choose", 99)),             // a candidate the question did not give
            new(987654321, q.Hash, Answer("local")),             // no such string
        ]));
        Assert.Equal(0, taken.Kept);
        Assert.All(taken.Answers, a => Assert.False(a.Kept));
        Assert.Null((await api.DeskCardAsync("rita", key, id: s.Id)).Help!.Said);
        Assert.Equal(1, (await api.TakeDeskAnswersAsync("owner", key, new("some-model", [new(s.Id, q.Hash, Answer("local"))]))).Kept);

        var helped = await api.DeskCardAsync("rita", key, id: s.Id);
        var said = helped.Help!.Said!;
        Assert.Equal(("local", "file some-model", "owner", true, "high"), (said.Step, said.Model, said.By, said.Current, said.Confidence));
        Assert.Equal("Keep it as the project's own.", said.Recommendation);
        Assert.Equal(["The title page."], said.ToCheck);
        Assert.Equal("English portrait painter, 1723-1792.", said.About);                           // kept apart from the reasons, for the output
        Assert.Contains("\"about\"", asked.Schema);
        Assert.Equal("queued", helped.Item!.Decision.Method);                                        // nothing was decided
        // answered, it is passed over by the next file of questions unless asked for
        var again = await api.DeskQuestionsAsync("rita", key);
        Assert.Empty(again.Questions);
        Assert.Equal(1, again.Skipped);
        Assert.Single((await api.DeskQuestionsAsync("rita", key, all: true)).Questions);
        Assert.Equal(HttpStatusCode.BadRequest, (await Assert.ThrowsAsync<AlignmentApiException>(() => api.DeskQuestionsAsync("rita", key, method: "human"))).Status);
        // once a person decides the string there is no more help with it, and an answer to it is refused
        await api.DeskActAsync("rita", key, s.Id, "local", new DeskAct(Class: "person"));
        Assert.Null((await api.DeskCardAsync("rita", key, id: s.Id)).Help);
        Assert.False(Assert.Single((await api.TakeDeskAnswersAsync("owner", key, new("some-model", [new(s.Id, q.Hash, Answer("local"))]))).Answers).Kept);
    }
}
