using LinkedArtNet.Alignment.Reconciliation;

namespace LinkedArtNet.Alignment.Tests;

/// <summary>
/// What the second usability run of the training project asked of the checks and the families (2026-12-23): a third answer for a
/// place matched abroad, no pair made from a split a person has just made, a place's own qualifier read by the check of places that
/// say too little, the years of a name's records, and a family's worth counted again once names are decided.
/// </summary>
[Collection("postgres")]
public class ChecksAfterRunTwoTests(PostgresFixture pg)
{
    private const string Home = "United Kingdom";

    private static AuthorityRecord Tgn(string uri, string label, string parent) =>
        new(uri, "tgn", label, [label], "Place", null, [], $"{{\"parentString\":\"{parent}\"}}", DateTimeOffset.UtcNow, "test");

    [PostgresFact]
    public async Task A_place_matched_abroad_can_be_left_as_one_that_cannot_be_told_and_put_back()
    {
        var ds = "cr-" + IdMinter.Generate(6);
        var tag = "K" + IdMinter.Generate(8);
        var scheme = new IdentifierScheme("https://data.example.org/" + ds);
        var curation = new CurationService(pg.Store, scheme, new Reconciler(pg.Store, scheme, [], ProjectManifest.PmcDefault.ToOptions()));
        var kingston = "Kingsto" + tag;
        string Uri(string id) => $"http://vocab.getty.edu/tgn/{tag}{id}";
        await pg.Store.PutAuthorityAsync(Tgn(Uri("1"), kingston, "Surrey, Jamaica, North and Central America, World"));
        await pg.Store.PutAuthorityAsync(Tgn(Uri("2"), kingston, "Greater London, England, United Kingdom, Europe, World"));
        var e = await pg.Store.AddEntityAsync(ds, new NewEntity(EntityClass.Place, kingston, Status: EntityStatus.Aligned), scheme);
        await pg.Store.AddEquivalentAsync(e.Id, new Equivalent(Uri("1"), "tgn", DecisionMethod.Vote, 1, DateTimeOffset.UtcNow));
        await pg.Store.DecideAsync((await pg.Store.CollectAsync(ds, "place", kingston)).Id, e.Id, DecisionMethod.Vote, null);

        Assert.Equal(e.Id, Assert.Single(await curation.PlacesMatchedAbroadAsync(ds, Home)).EntityId);
        Assert.Empty(await curation.PlacesMatchedAbroadAsync(ds, Home, left: true));
        // what is not left cannot be put back
        await Assert.ThrowsAsync<InvalidOperationException>(() => curation.LookAgainAbroadAsync(ds, e.Id, Home, "tester"));

        // "the records do not say which": the entity is as it was, a note says so, and the place is off the list and among those left
        var left = await curation.CannotTellAbroadAsync(ds, e.Id, Home, "tester", "printed for the author");
        Assert.Equal((e.Id, EntityStatus.Aligned), (left.Id, (await pg.Store.GetEntityAsync(e.Id))!.Status));
        Assert.Equal([Uri("1")], (await pg.Store.GetEntityAsync(e.Id))!.Equivalents.Select(q => q.Uri));
        Assert.Contains(await pg.Store.NotesAsync(ds, e.Id), n => n.Text == CurationService.AbroadCannotTell + ": printed for the author");
        Assert.Empty(await curation.PlacesMatchedAbroadAsync(ds, Home));
        Assert.Equal(e.Id, Assert.Single(await curation.PlacesMatchedAbroadAsync(ds, Home, left: true)).EntityId);
        await Assert.ThrowsAsync<InvalidOperationException>(() => curation.CannotTellAbroadAsync(ds, e.Id, Home, "tester", null));

        // taken back: listed again, with a note of that too
        await curation.LookAgainAbroadAsync(ds, e.Id, Home, "tester");
        Assert.Equal(e.Id, Assert.Single(await curation.PlacesMatchedAbroadAsync(ds, Home)).EntityId);
        Assert.Empty(await curation.PlacesMatchedAbroadAsync(ds, Home, left: true));
        // and left again without a reason
        await curation.CannotTellAbroadAsync(ds, e.Id, Home, "tester", null);
        Assert.Empty(await curation.PlacesMatchedAbroadAsync(ds, Home));
    }

    [PostgresFact]
    public async Task Splitting_a_place_by_its_records_answers_the_pair_it_makes()
    {
        var ds = "cr-" + IdMinter.Generate(6);
        var tag = "S" + IdMinter.Generate(8);
        var scheme = new IdentifierScheme("https://data.example.org/" + ds);
        var reconciler = new Reconciler(pg.Store, scheme, [], ProjectManifest.PmcDefault.ToOptions());
        var curation = new CurationService(pg.Store, scheme, reconciler);
        var desk = new ReviewService(pg.Store, scheme, reconciler);
        var boston = "Bosto" + tag;
        string Uri(string id) => $"http://vocab.getty.edu/tgn/{tag}{id}";
        await pg.Store.PutAuthorityAsync(Tgn(Uri("1"), boston, "Suffolk, Massachusetts, United States, North and Central America, World"));
        await pg.Store.PutAuthorityAsync(Tgn(Uri("2"), boston, "Lincolnshire, England, United Kingdom, Europe, World"));
        var e = await pg.Store.AddEntityAsync(ds, new NewEntity(EntityClass.Place, boston, Status: EntityStatus.Aligned), scheme);
        await pg.Store.AddEquivalentAsync(e.Id, new Equivalent(Uri("1"), "tgn", DecisionMethod.Vote, 1, DateTimeOffset.UtcNow));
        var s = await pg.Store.CollectAsync(ds, "place", boston);
        await pg.Store.DecideAsync(s.Id, e.Id, DecisionMethod.Vote, null);
        var books = new[] { ("b1", "A history of the fens", "1890"), ("b2", "Harvard essays", "1901") };
        await pg.Store.PutRecordsAsync(ds, "c1", [.. books.Select(b => new SourceRecord("library", b.Item1 + tag, b.Item2, b.Item3, $"{{\"place\":[\"{boston}\"]}}", null))]);
        await pg.Store.PutExamplesAsync([.. books.Select(b => new StringExample(s.Id, b.Item1 + tag, "library", b.Item2, b.Item3, "place", null))]);

        // one record is the place at home: the name is now two places of the project, of one label
        var done = await curation.DecideAbroadAsync(desk, ds, e.Id, Home, Uri("2"), [CurationService.AbroadKey(s.Id, "library", "b1" + tag)], null, "tester");
        Assert.NotEqual(e.Id, done.Entity.Id);

        // each carries the answer "two things", naming the other, as the comparison page would have written it
        Assert.Contains(await pg.Store.NotesAsync(ds, e.Id), n => n.Text.StartsWith(CurationService.TwoThings + done.Entity.Id, StringComparison.Ordinal));
        Assert.Contains(await pg.Store.NotesAsync(ds, done.Entity.Id), n => n.Text.StartsWith(CurationService.TwoThings + e.Id, StringComparison.Ordinal));
        // so the check of entities that may be one thing does not ask it
        Assert.DoesNotContain(await curation.PossibleDuplicatesAsync(ds), d => (d.AId == e.Id && d.BId == done.Entity.Id) || (d.AId == done.Entity.Id && d.BId == e.Id));
        // without the answer the pair is listed: the notes are what keeps it off (the store asked with a prefix no note has)
        Assert.Contains(await pg.Store.PossibleDuplicatesAsync(ds, "no note begins so: "), d => (d.AId == e.Id && d.BId == done.Entity.Id) || (d.AId == done.Entity.Id && d.BId == e.Id));

        // the other record, to the same place at home: the answer is not written twice
        await curation.DecideAbroadAsync(desk, ds, e.Id, Home, Uri("2"), null, null, "tester");
        Assert.Single(await pg.Store.NotesAsync(ds, e.Id), n => n.Text.StartsWith(CurationService.TwoThings, StringComparison.Ordinal));
    }

    [PostgresFact]
    public async Task A_place_that_says_where_it_is_is_offered_the_gazetteers_place_there_first()
    {
        var ds = "cr-" + IdMinter.Generate(6);
        var tag = "C" + IdMinter.Generate(8);
        var scheme = new IdentifierScheme("https://data.example.org/" + ds);
        var curation = new CurationService(pg.Store, scheme, new Reconciler(pg.Store, scheme, [], ProjectManifest.PmcDefault.ToOptions()));
        var name = "Cambri" + tag;
        string Uri(string id) => $"http://vocab.getty.edu/tgn/{tag}{id}";
        // the namesakes sort before the one meant by their addresses, as the run's four did
        await pg.Store.PutAuthorityAsync(Tgn(Uri("1"), name, "Dorchester, Maryland, United States, North and Central America, World"));
        await pg.Store.PutAuthorityAsync(Tgn(Uri("2"), name, "Washington, Idaho, United States, North and Central America, World"));
        await pg.Store.PutAuthorityAsync(Tgn(Uri("3"), name, "Cambridgeshire, England, United Kingdom, Europe, World"));
        await pg.Store.PutAuthorityAsync(Tgn(Uri("9"), name, "Middlesex, Massachusetts, United States, North and Central America, World"));
        var heading = "http://id.loc.gov/authorities/names/n" + tag;
        var e = await pg.Store.AddEntityAsync(ds, new NewEntity(EntityClass.Place, name + ", Mass", [name + " (Mass.)", name], Status: EntityStatus.Aligned), scheme);
        await pg.Store.AddEquivalentAsync(e.Id, new Equivalent(heading, "loc", DecisionMethod.Imported, 1, DateTimeOffset.UtcNow));

        // the one place of the name in Massachusetts leads, and is the offer, though one of the name is at home
        var row = Assert.Single(await curation.ThinPlacesAsync(ds, Home));
        Assert.Equal((4, 1, 1), (row.Named.Count, row.AsSaid, row.AtHome));
        Assert.Equal(Uri("9"), row.Named[0].Uri);
        Assert.Equal(Uri("9"), row.Offer?.Uri);
        Assert.False(row.Doubt);
        Assert.Equal((name, name + " Massachusetts"), (row.Name, row.Search));

        // two of the name there: no one offer, and the two lead the choices
        await pg.Store.PutAuthorityAsync(Tgn(Uri("8"), name, "Worcester, Massachusetts, United States, North and Central America, World"));
        row = Assert.Single(await curation.ThinPlacesAsync(ds, Home));
        Assert.Null(row.Offer);
        Assert.Equal(2, row.AsSaid);
        Assert.Equal([Uri("8"), Uri("9")], row.Named.Take(2).Select(r => r.Uri).Order(StringComparer.Ordinal));

        // the entity's own heading and one of the two are on one Wikidata item: that place leads and is the offer, and the row says why
        // (the owner, 2026-12-23, of this very row: "Which of the first two is it?")
        string Item(string id) => $"http://www.wikidata.org/entity/Q{tag}{id}";
        await pg.Store.PutAuthorityAsync(new AuthorityRecord(Item("1"), "wikidata", name, [name], "Place", null, [heading, Uri("9")], null, DateTimeOffset.UtcNow, "test"));
        // an item that names the place and not the heading, and one that names the heading and no place of the name: neither is a join
        await pg.Store.PutAuthorityAsync(new AuthorityRecord(Item("2"), "wikidata", name, [name], "Place", null, [Uri("8")], null, DateTimeOffset.UtcNow, "test"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord(Item("3"), "wikidata", name, [name], "Place", null, [heading], null, DateTimeOffset.UtcNow, "test"));
        row = Assert.Single(await curation.ThinPlacesAsync(ds, Home));
        Assert.Equal((Uri("9"), Uri("9")), (row.Offer?.Uri, row.Named[0].Uri));
        Assert.Equal((heading, "loc", Item("1")), row.JoinedBy);
        Assert.Equal((5, 2, false), (row.Named.Count, row.AsSaid, row.Doubt));

        // a second item joins the heading to the other place too: the items do not say which, and the row is as it was without them
        await pg.Store.PutAuthorityAsync(new AuthorityRecord(Item("4"), "wikidata", name, [name], "Place", null, [heading, Uri("8")], null, DateTimeOffset.UtcNow, "test"));
        row = Assert.Single(await curation.ThinPlacesAsync(ds, Home));
        Assert.Null(row.Offer);
        Assert.Null(row.JoinedBy);

        // a name that says nothing of where it is: as before, the one at home is offered, and the search is the name
        var bare = await pg.Store.AddEntityAsync(ds, new NewEntity(EntityClass.Place, name, Status: EntityStatus.Aligned), scheme);
        await pg.Store.AddEquivalentAsync(bare.Id, new Equivalent(heading + "b", "loc", DecisionMethod.Imported, 1, DateTimeOffset.UtcNow));
        var plain = Assert.Single(await curation.ThinPlacesAsync(ds, Home), p => p.Row.EntityId == bare.Id);
        Assert.Equal((Uri("3"), 0, name), (plain.Offer?.Uri, plain.AsSaid, plain.Search));
    }

    [PostgresFact]
    public async Task The_years_of_a_strings_records_are_the_earliest_and_the_latest()
    {
        var ds = "cr-" + IdMinter.Generate(6);
        var tag = "Y" + IdMinter.Generate(8);
        var early = await pg.Store.CollectAsync(ds, "publisher", "Longman, Hurst " + tag);
        var late = await pg.Store.CollectAsync(ds, "publisher", "Longmans, Green " + tag);
        var undated = await pg.Store.CollectAsync(ds, "publisher", "Longman " + tag);
        var books = new[] { ("b1", "1811", early), ("b2", "c1815", early), ("b3", "[1890]", late), ("b4", "1907-2003", late), ("b5", "[18--?]", undated), ("b6", null, undated) };
        await pg.Store.PutRecordsAsync(ds, "c1", [.. books.Select(b => new SourceRecord("library", b.Item1 + tag, "A book", b.Item2, "{}", null))]);
        await pg.Store.PutExamplesAsync([.. books.Select(b => new StringExample(b.Item3.Id, b.Item1 + tag, "library", "A book", b.Item2, "publisher", null))]);

        var years = await pg.Store.YearsOfRecordsAsync([early.Id, late.Id, undated.Id]);
        Assert.Equal((1811, 1815), years[early.Id]);
        Assert.Equal((1890, 1907), years[late.Id]);
        Assert.False(years.ContainsKey(undated.Id));
    }

    [PostgresFact]
    public async Task A_familys_worth_is_counted_again_when_the_projects_figures_have_moved()
    {
        var ds = "cr-" + IdMinter.Generate(6);
        var scheme = new IdentifierScheme("https://data.example.org/" + ds);
        var manifest = ProjectManifest.PmcDefault;
        var field = FamilyFields.Of(manifest).Bodies[0];
        var a = await pg.Store.CollectAsync(ds, field, "Veitch & Son");
        var b = await pg.Store.CollectAsync(ds, field, "Robert Veitch & Son");
        foreach (var s in new[] { a, b }) await pg.Store.DecideAsync(s.Id, null, DecisionMethod.Queued, null);
        var family = new Family(["veitch"], [new FamilyName("veitch & son", a.Raw, [a.Id], [field], 0, false), new FamilyName("robert veitch & son", b.Raw, [b.Id], [field], 0, false)]);

        var before = FamilyWorth.Stamp(await pg.Store.StandingAsync(ds));
        Assert.Equal(2, (await FamilyWorth.OfAsync(pg.Store, ds, manifest, [family], default, before))["veitch"].Names);

        // both decided by a person: the figures move, and with them the stamp
        var e = await pg.Store.AddEntityAsync(ds, new NewEntity(EntityClass.Group, "Robert Veitch & Son", Status: EntityStatus.Confirmed), scheme);
        foreach (var s in new[] { a, b }) await pg.Store.DecideAsync(s.Id, e.Id, DecisionMethod.Human, null, "tester");
        var after = FamilyWorth.Stamp(await pg.Store.StandingAsync(ds));
        Assert.NotEqual(before, after);
        // asked with the figures as they were, what is held is served; with the figures as they are, it is counted again
        Assert.Equal(2, (await FamilyWorth.OfAsync(pg.Store, ds, manifest, [family], default, before))["veitch"].Names);
        Assert.Equal(0, (await FamilyWorth.OfAsync(pg.Store, ds, manifest, [family], default, after))["veitch"].Names);
    }
}

/// <summary>Where the families' line stands: by what ten desk cards settle, by the catalogue's size where that is less, and nowhere before anything is matched (the owner, 2026-12-24).</summary>
public class FamilyLineTests
{
    private static ProjectStanding Standing(long records, long waiting, long waitingRecords, long byRules = 100) =>
        new(records, records, 0, byRules, 0, 0, waiting, waiting == 0 ? [] : [new WaitingField("publisher", waiting, waitingRecords)], []);

    [Fact]
    public void A_small_catalogue_is_marked_by_its_size_and_a_large_one_by_its_cards()
    {
        // 600 records, 46 names waiting in 390 records between them: ten cards settle 85, one record in fifty is 12
        Assert.Equal((12, true), FamilyWorth.Line(Standing(600, 46, 390)));
        // 58,000 records, two records a card: ten cards settle 20, and the share (1,160) is far above it
        Assert.Equal((20, false), FamilyWorth.Line(Standing(58_000, 8_000, 16_000)));
        // nothing waits: a card is taken as one record
        Assert.Equal((10, false), FamilyWorth.Line(Standing(58_000, 0, 0)));
        // a very small catalogue: never below two records
        Assert.Equal((2, true), FamilyWorth.Line(Standing(40, 5, 100)));
        // before any name is matched nothing is known of what a family would settle: no line
        Assert.Equal((0, false), FamilyWorth.Line(Standing(600, 0, 0, byRules: 0)));
    }
}

/// <summary>A qualifier written out for a search box: no database is asked.</summary>
public class QualifierSpelledOutTests
{
    [Theory]
    [InlineData("Mass", "Massachusetts")]
    [InlineData("Mass.", "Massachusetts")]
    [InlineData("N.J.", "New Jersey")]
    [InlineData("CT", "connecticut")]
    [InlineData("Kent", "Kent")]
    [InlineData("England", "England")]
    public void A_qualifier_is_spelled_out_for_a_search(string written, string spelled) =>
        Assert.Equal(spelled, Qualified.SpelledOut(written), ignoreCase: true);
}
