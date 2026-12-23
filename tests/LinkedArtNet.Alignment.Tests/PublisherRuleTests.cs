using System.Text.Json;
using LinkedArtNet.Alignment.Reconciliation;

namespace LinkedArtNet.Alignment.Tests;

/// <summary>
/// The two rules for a publisher that waits with exactly one body among its candidates (2026-12-23): what each decides and what it
/// leaves, clause by clause; a dry run that writes nothing; the decisions applied, and taken back as they stood.
/// </summary>
[Collection("postgres")]
public class PublisherRuleTests(PostgresFixture pg)
{
    [Theory]
    [InlineData("Constable (Firm)", true)]
    [InlineData("Harry N. Abrams, Inc.", true)]
    [InlineData("Taylor & Francis", true)]
    [InlineData("Lefevre Gallery", true)]
    [InlineData("Rizzoli editore", true)]
    [InlineData("Taylor, John", false)]
    [InlineData("Macdonald family", false)]
    [InlineData("Hotspur (Musical group)", false)]
    [InlineData("A.T. Gifford (Schooner)", false)]
    [InlineData("Parthian (Brig)", false)]
    [InlineData("", false)]
    public void A_heading_is_a_firms_or_it_is_not(string heading, bool firm) => Assert.Equal(firm, PublisherRule.FirmForm(heading));

    [Theory]
    [InlineData("Portal Gallery (London, England)", "London", true)]
    [InlineData("Four Courts (Dublin, Ireland)", "[Dublin]", true)]
    [InlineData("SPCK Australia", "London", false)]
    [InlineData("Londonderry Arts (Northern Ireland)", "London", false)]
    [InlineData("Bath Press (Bath, England)", "Ba", false)]
    public void A_heading_names_a_place_as_whole_words(string heading, string place, bool names) => Assert.Equal(names, PublisherRule.HeadingNames(heading, place));

    [Theory]
    [InlineData("Mr Wright", true)]
    [InlineData("Messrs. Dowell", true)]
    [InlineData("Mrs Thomas Dodd", true)]
    [InlineData("Mead", false)]
    [InlineData("Drummond Press", false)]
    public void A_name_begins_with_a_personal_title_or_not(string name, bool titled) => Assert.Equal(titled, PublisherRule.HasPersonalTitle(name));

    private sealed record Seeded(string Dataset, PublisherRule Rule, Func<string, string> Uri, Func<string, (string Label, string Kind)[], string[], int, Task<(SourceString String, string Placeholder)>> Name);

    private Seeded Seed()
    {
        var ds = "pr-" + IdMinter.Generate(6);
        var scheme = new IdentifierScheme("https://data.example.org/" + ds);
        var manifest = ProjectManifest.PmcDefault;
        var reconciler = new Reconciler(pg.Store, scheme, [], manifest.ToOptions());
        string Uri(string id) => $"http://id.loc.gov/authorities/names/n{ds.Replace("-", "")}{id}";
        var n = 0;
        // a name that waits in the publisher field, with candidates of the kinds given, in records published at the places given
        async Task<(SourceString, string)> NameAsync(string raw, (string Label, string Kind)[] candidates, string[] places, int hidden = 0)
        {
            var tag = (++n).ToString();
            var s = await pg.Store.CollectAsync(ds, "publisher", raw);
            var own = await pg.Store.AddEntityAsync(ds, new NewEntity(EntityClass.Group, raw, [raw]), scheme);
            var groups = new List<object>();
            for (var k = 0; k < candidates.Length; k++)
            {
                var uri = Uri(tag + "c" + k);
                await pg.Store.PutAuthorityAsync(new AuthorityRecord(uri, "loc", candidates[k].Label, [candidates[k].Label], candidates[k].Kind, null, [], "{}", DateTimeOffset.UtcNow, "test"));
                groups.Add(new { score = 1.0, sources = new[] { "loc" }, members = new[] { new { uri, source = "loc", label = candidates[k].Label, stage = "local", score = 1.0, reason = "name 1.00" } } });
            }
            // the project's own placeholder is a candidate too, and is no candidate from an authority
            groups.Add(new { score = 1.0, sources = Array.Empty<string>(), members = new[] { new { uri = scheme.Uri(EntityClass.Group, own.Id), source = "store", label = raw, stage = "store", score = 1.0, reason = "name 1.00" } } });
            await pg.Store.DecideAsync(s.Id, own.Id, DecisionMethod.Queued, JsonSerializer.Serialize(new { stage = "queued", hidden, groups }));
            var records = places.Select((p, i) => (Id: $"r{tag}-{i}-{ds}", Place: p)).ToList();
            await pg.Store.PutRecordsAsync(ds, "c1", [.. records.Select(r => new SourceRecord("library", r.Id, "A book", "1990", JsonSerializer.Serialize(new Dictionary<string, string[]> { ["publisher"] = [raw], ["place"] = [r.Place] }), null))]);
            await pg.Store.PutExamplesAsync([.. records.Select(r => new StringExample(s.Id, r.Id, "library", "A book", "1990", "publisher", null))]);
            return (s, own.Id);
        }
        return new Seeded(ds, new PublisherRule(pg.Store, reconciler, manifest), Uri, NameAsync);
    }

    [PostgresFact]
    public async Task Each_clause_decides_or_leaves_and_a_dry_run_writes_nothing()
    {
        var x = Seed();
        (string, string) Body(string label) => (label, "Group");
        (string, string) Person(string label) => (label, "Person");
        // A: the one body, no person, and its heading names the place of two of the three records
        var (portal, _) = await x.Name("Portal Gallery", [Body("Portal Gallery (London, England)")], ["London", "London; New York", "Paris"], 0);
        // the heading names a place its records are not at
        var (spck, _) = await x.Name("Society for Promoting Knowledge", [Body("SPK Australia (Sydney, N.S.W.)")], ["London"], 0);
        // the place is named, but in fewer than half the records
        var (fewer, _) = await x.Name("Adam Gallery", [Body("Adam Gallery (Bath, England)")], ["London", "London", "Bath"], 0);
        // several bodies: nothing to say
        var (several, _) = await x.Name("Drummond Press", [Body("Drummond Press (Stirling, Scotland)"), Body("Drummond Press (London, England)")], ["London"], 0);
        // candidates level with the first that the decision did not keep
        var (hidden, _) = await x.Name("Halifax Museums", [Body("Halifax Museums (Halifax, England)")], ["Halifax"], 3);
        // B: a firm ahead of people of the name
        var (abrams, _) = await x.Name("Harry N. Abrams", [Person("Abrams, Harry N."), Body("Harry N. Abrams, Inc.")], ["New York"], 0);
        // a person among the candidates takes the first rule away, whatever the place says: the second rule's clauses decide
        var (oneWord, _) = await x.Name("Macdonald", [Body("Macdonald & Co. (London, England)"), Person("Macdonald, John")], ["London"], 0);
        var (titled, _) = await x.Name("Mr Thomas Dodd", [Body("Thomas Dodd & Co."), Person("Dodd, Thomas")], ["London"], 0);
        var (family, _) = await x.Name("The Fontana", [Body("Fontana family"), Person("Fontana, Carlo")], ["Roma"], 0);
        var (ship, _) = await x.Name("A T Gifford", [Body("A.T. Gifford (Schooner)"), Person("Gifford, A. T.")], ["London"], 0);
        var (inverted, _) = await x.Name("John Taylor", [Body("Taylor, John"), Person("Taylor, John, 1781-1864")], ["London"], 0);

        var dry = await x.Rule.RunAsync(x.Dataset, "publisher", apply: false);
        PublisherRuleOutcome? Of(SourceString s) => dry.SingleOrDefault(o => o.String.Id == s.Id);
        Assert.Equal(PublisherRule.PlaceMethod, Of(portal)!.Method);
        Assert.Contains("its heading names London, where 2 of its 3 records were published", Of(portal)!.Reason);
        Assert.Contains("does not name the place", Of(spck)!.Left);
        Assert.Contains("does not name the place", Of(fewer)!.Left);
        Assert.Null(Of(several));
        Assert.Contains("level with the first", Of(hidden)!.Left);
        Assert.Equal(PublisherRule.BodyMethod, Of(abrams)!.Method);
        Assert.Contains("ahead of 1 person of the name", Of(abrams)!.Reason);
        Assert.Contains("one word", Of(oneWord)!.Left);
        Assert.Contains("personal title", Of(titled)!.Left);
        Assert.Contains("not written as a firm", Of(family)!.Left);
        Assert.Contains("not written as a firm", Of(ship)!.Left);
        Assert.Contains("not written as a firm", Of(inverted)!.Left);
        // nothing was written: every name waits as it did, and nothing stands by either method
        foreach (var s in new[] { portal, spck, fewer, several, hidden, abrams, oneWord, titled, family, ship, inverted })
            Assert.Equal(DecisionMethod.Queued, (await pg.Store.DecisionForAsync(s.Id))!.Method);
        Assert.Empty(await pg.Store.DecidedByMethodAsync(x.Dataset, PublisherRule.PlaceMethod));
        Assert.Empty(await pg.Store.DecidedByMethodAsync(x.Dataset, PublisherRule.BodyMethod));
    }

    [PostgresFact]
    public async Task What_the_rules_decide_is_decided_with_its_reason_and_taken_back_as_it_stood()
    {
        var x = Seed();
        var (portal, portalOwn) = await x.Name("Portal Gallery", [("Portal Gallery (London, England)", "Group")], ["London", "London"], 0);
        var (abrams, abramsOwn) = await x.Name("Harry N. Abrams", [("Abrams, Harry N.", "Person"), ("Harry N. Abrams, Inc.", "Group")], ["New York"], 0);
        var (left, leftOwn) = await x.Name("Macdonald", [("Macdonald & Co.", "Group"), ("Macdonald, John", "Person")], ["London"], 0);
        // a name a person set aside is theirs
        var (aside, _) = await x.Name("Walker's Galleries", [("Walker's Galleries (London, England)", "Group")], ["London"], 0);
        await pg.Store.SkipAsync(aside.Id);

        var done = await x.Rule.RunAsync(x.Dataset, "publisher", apply: true);
        Assert.Equal(2, done.Count(o => o.Applied));
        Assert.Contains("set the name aside", done.Single(o => o.String.Id == aside.Id).Left);
        var a = (await pg.Store.DecisionForAsync(portal.Id))!;
        Assert.Equal(PublisherRule.PlaceMethod, a.Method);
        Assert.NotEqual(portalOwn, a.EntityId);
        var entity = (await pg.Store.GetEntityAsync(a.EntityId!))!;
        Assert.Contains(entity.Equivalents, q => q.Uri == x.Uri("1c0"));
        Assert.Contains("where 2 of its 2 records were published", a.EvidenceJson);
        var b = (await pg.Store.DecisionForAsync(abrams.Id))!;
        Assert.Equal(PublisherRule.BodyMethod, b.Method);
        Assert.Contains((await pg.Store.GetEntityAsync(b.EntityId!))!.Equivalents, q => q.Uri == x.Uri("2c1"));
        Assert.Equal((DecisionMethod.Queued, leftOwn), ((await pg.Store.DecisionForAsync(left.Id))!.Method, (await pg.Store.DecisionForAsync(left.Id))!.EntityId));
        Assert.Equal(DecisionMethod.Queued, (await pg.Store.DecisionForAsync(aside.Id))!.Method);
        // a second run finds nothing more to decide: what is decided no longer waits
        Assert.DoesNotContain(await x.Rule.RunAsync(x.Dataset, "publisher", apply: true), o => o.Applied);

        // one rule's decisions taken back, then the other's: each name waits on its own placeholder as it did
        Assert.Equal(1, await x.Rule.TakeBackAsync(x.Dataset, PublisherRule.PlaceMethod));
        var back = (await pg.Store.DecisionForAsync(portal.Id))!;
        Assert.Equal((DecisionMethod.Queued, portalOwn), (back.Method, back.EntityId));
        Assert.Equal(PublisherRule.BodyMethod, (await pg.Store.DecisionForAsync(abrams.Id))!.Method);
        Assert.Equal(1, await x.Rule.TakeBackAsync(x.Dataset));
        var back2 = (await pg.Store.DecisionForAsync(abrams.Id))!;
        Assert.Equal((DecisionMethod.Queued, abramsOwn), (back2.Method, back2.EntityId));
        Assert.Equal(0, await x.Rule.TakeBackAsync(x.Dataset));
    }
}
