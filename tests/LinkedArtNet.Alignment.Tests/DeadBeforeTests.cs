using LinkedArtNet.Alignment.Reconciliation;

namespace LinkedArtNet.Alignment.Tests;

/// <summary>
/// The check "authors who had died before the book" (2026-12-23): what lists a person and what does not, clause by clause; the
/// three answers, by record; and each answer taken back.
/// </summary>
[Collection("postgres")]
public class DeadBeforeTests(PostgresFixture pg)
{
    private static DateTimeOffset Y(int year, bool end = false) => end ? new(year, 12, 31, 23, 59, 59, TimeSpan.Zero) : new(year, 1, 1, 0, 0, 0, TimeSpan.Zero);

    /// <summary>A surname no other test or run shares, of letters only: a digit in a name reads as a date.</summary>
    private static string Surname() => "Weav" + new string(IdMinter.Generate(10).Select(c => char.IsDigit(c) ? (char)('a' + (c - '0')) : c).ToArray());

    /// <summary>A person as the Library of Congress states them: a heading with its years, and the name without them among its labels.</summary>
    private static AuthorityRecord Loc(string uri, string name, int? born, int? died, bool deathStated = true) =>
        new(uri, "loc", $"{name}, {born}-{died}", [$"{name}, {born}-{died}", name], "Person",
            new Lifespan(born is { } b ? Y(b) : null, born is { } b2 ? Y(b2, true) : null,
                // a death its source does not state: only a latest edge, as an active date is widened
                died is { } d && deathStated ? Y(d) : null, died is { } d2 ? Y(d2, true) : null, $"{born}-{died}"),
            [], null, DateTimeOffset.UtcNow, "test");

    private sealed record Seeded(string Dataset, string Name, Entity Dead, SourceString String, string DeadUri, Func<string, string> Uri, Func<string, string> Record, CurationService Curation, ReviewService Desk);

    /// <summary>
    /// A person who died in 1843, by the Library of Congress, with a string in <paramref name="context"/> decided onto them by
    /// <paramref name="method"/>, in a book of 1820, one of 1960, one of 2018 and one of 2019 (or <paramref name="years"/>).
    /// </summary>
    private async Task<Seeded> SeedAsync(string method = DecisionMethod.Vote, string context = "persauthorfull", bool deathStated = true, int[]? years = null, string role = " (author)")
    {
        var ds = "db-" + IdMinter.Generate(6);
        var name = Surname() + ", Thomas";
        var scheme = new IdentifierScheme("https://data.example.org/" + ds);
        var reconciler = new Reconciler(pg.Store, scheme, [], ProjectManifest.PmcDefault.ToOptions());
        string Uri(string id) => $"http://id.loc.gov/authorities/names/n{name.Split(',')[0].ToLowerInvariant()}{id}";
        string Record(string id) => $"b{id}-{ds}";
        await pg.Store.PutAuthorityAsync(Loc(Uri("dead"), name, 1773, 1843, deathStated));
        var dead = await pg.Store.AddEntityAsync(ds, new NewEntity(EntityClass.Person, name + ", 1773-1843", Status: EntityStatus.Aligned), scheme);
        await pg.Store.AddEquivalentAsync(dead.Id, new Equivalent(Uri("dead"), "loc", DecisionMethod.Vote, 1, DateTimeOffset.UtcNow));
        var s = await pg.Store.CollectAsync(ds, context, name + role);
        await pg.Store.DecideAsync(s.Id, dead.Id, method, null, method == DecisionMethod.Human ? "tester" : null);
        var books = (years ?? [1820, 1960, 2018, 2019]).Select(y => (Id: Record(y.ToString()), Title: $"A lecture of {y}", Date: y.ToString())).ToList();
        await pg.Store.PutRecordsAsync(ds, "c1", [.. books.Select(b => new SourceRecord("library", b.Id, b.Title, b.Date, $"{{\"{context}\":[\"{name}{role}\"]}}", null))]);
        await pg.Store.PutExamplesAsync([.. books.Select(b => new StringExample(s.Id, b.Id, "library", b.Title, b.Date, context, null))]);
        return new Seeded(ds, name, dead, s, Uri("dead"), Uri, Record, new CurationService(pg.Store, scheme, reconciler), new ReviewService(pg.Store, scheme, reconciler));
    }

    [PostgresFact]
    public async Task A_person_dead_before_a_record_is_listed_where_a_namesake_was_alive_and_adult_then()
    {
        var x = await SeedAsync();
        // nobody else of the name: nothing is listed, however late the records
        Assert.Empty(await x.Curation.DeadBeforeAsync(x.Dataset));

        // another of the name, born 1950: adult in 2018 and 2019, a child in 1960, unborn in 1820
        await pg.Store.PutAuthorityAsync(Loc(x.Uri("living"), x.Name, 1950, null));
        var row = Assert.Single(await x.Curation.DeadBeforeAsync(x.Dataset));
        Assert.Equal((x.Dead.Id, 1843, "loc", 2, false), (row.EntityId, row.Died, row.DiedSource, row.Waiting, row.ByRecord));
        Assert.Equal([2018, 2019], row.Records.Select(r => r.Year));
        Assert.Equal([x.Record("2018"), x.Record("2019")], row.Records.Select(r => r.Record.RecordId));
        var other = Assert.Single(row.Namesakes);
        Assert.Equal((x.Uri("living"), 1950, (int?)null, (string?)null), (other.Uri, other.Born, other.Died, other.HolderId));
        Assert.All(row.Records, r => Assert.Equal([x.Uri("living")], r.AliveThen));
        // the titles do not name the person and the string gives no role of the living: the second place in the order
        Assert.Equal(1, row.Sort);

        // one who was seventy in 1960 and died in 1970: that record is now listed too, and each record says who was alive then
        await pg.Store.PutAuthorityAsync(Loc(x.Uri("earlier"), x.Name, 1890, 1970));
        row = Assert.Single(await x.Curation.DeadBeforeAsync(x.Dataset));
        Assert.Equal([1960, 2018, 2019], row.Records.Select(r => r.Year));
        Assert.Equal([x.Uri("earlier")], row.Records[0].AliveThen);
        Assert.Equal([x.Uri("living")], row.Records[1].AliveThen);
        Assert.Equal([x.Uri("earlier"), x.Uri("living")], row.Namesakes.Select(n => n.Uri));

        // the rows a list shows are the first of them; all are counted
        row = Assert.Single(await x.Curation.DeadBeforeAsync(x.Dataset, show: 1));
        Assert.Equal((1, 3), (row.Records.Count, row.Waiting));
    }

    [PostgresFact]
    public async Task A_namesake_too_young_too_old_dead_or_already_on_the_entity_lists_nothing()
    {
        // born 2010: eight in 2018
        var young = await SeedAsync(years: [2018]);
        await pg.Store.PutAuthorityAsync(Loc(young.Uri("n"), young.Name, 2010, null));
        Assert.Empty(await young.Curation.DeadBeforeAsync(young.Dataset));

        // born 1900: a hundred and eighteen in 2018
        var old = await SeedAsync(years: [2018]);
        await pg.Store.PutAuthorityAsync(Loc(old.Uri("n"), old.Name, 1900, null));
        Assert.Empty(await old.Curation.DeadBeforeAsync(old.Dataset));

        // born 1940, died 2000: dead before 2018 too
        var gone = await SeedAsync(years: [2018]);
        await pg.Store.PutAuthorityAsync(Loc(gone.Uri("n"), gone.Name, 1940, 2000));
        Assert.Empty(await gone.Curation.DeadBeforeAsync(gone.Dataset));

        // alive and adult, and one of the entity's own identifiers: not another person
        var own = await SeedAsync(years: [2018]);
        await pg.Store.PutAuthorityAsync(Loc(own.Uri("n"), own.Name, 1950, null));
        Assert.Single(await own.Curation.DeadBeforeAsync(own.Dataset));
        await pg.Store.AddEquivalentAsync(own.Dead.Id, new Equivalent(own.Uri("n"), "loc", DecisionMethod.Vote, 1, DateTimeOffset.UtcNow));
        Assert.Empty(await own.Curation.DeadBeforeAsync(own.Dataset));

        // with no stated birth: a record with no dates is nobody to offer
        var undated = await SeedAsync(years: [2018]);
        await pg.Store.PutAuthorityAsync(Loc(undated.Uri("n"), undated.Name, null, null));
        Assert.Empty(await undated.Curation.DeadBeforeAsync(undated.Dataset));
    }

    [PostgresFact]
    public async Task A_persons_decision_another_field_an_unstated_death_or_no_late_record_lists_nothing()
    {
        async Task<Seeded> WithNamesake(Seeded x) { await pg.Store.PutAuthorityAsync(Loc(x.Uri("living"), x.Name, 1950, null)); return x; }

        // the same, decided by the rules: listed
        var rules = await WithNamesake(await SeedAsync());
        Assert.Single(await rules.Curation.DeadBeforeAsync(rules.Dataset));

        // decided by a person, or by the record's own identifier: a person's word, not listed
        foreach (var method in new[] { DecisionMethod.Human, DecisionMethod.Asserted, DecisionMethod.Override })
        {
            var person = await WithNamesake(await SeedAsync(method));
            Assert.Empty(await person.Curation.DeadBeforeAsync(person.Dataset));
        }

        // a field that names what an item is about, not who made it: a book about someone long dead is no fault
        var about = await WithNamesake(await SeedAsync(context: "keywords", role: ""));
        Assert.Empty(await about.Curation.DeadBeforeAsync(about.Dataset));

        // a death the source does not state (only a latest edge)
        var unstated = await WithNamesake(await SeedAsync(deathStated: false));
        Assert.Empty(await unstated.Curation.DeadBeforeAsync(unstated.Dataset));

        // every record within the life
        var early = await WithNamesake(await SeedAsync(years: [1820, 1843]));
        Assert.Empty(await early.Curation.DeadBeforeAsync(early.Dataset));
    }

    [Fact]
    public void The_order_is_by_what_the_row_shows()
    {
        StringExample Book(string title) => new(1, "r", "library", title, "2018", "persauthorfull", null);
        // the string itself carries the year of death: last
        Assert.Equal(3, CurationService.DeadSort(1843, [new DeadRecord(1, "Weaver, Thomas [1773-1843] (author)", Book("A lecture"), 2018, [])]));
        // every title names the person
        Assert.Equal(2, CurationService.DeadSort(1843, [new DeadRecord(1, "Weaver, Thomas (author)", Book("The letters of Thomas Weaver"), 2018, [])]));
        Assert.Equal(2, CurationService.DeadSort(1843, [new DeadRecord(1, "Thomas Weaver", Book("WEAVER: paintings"), 2018, [])]));
        // a title that does not
        Assert.Equal(1, CurationService.DeadSort(1843, [new DeadRecord(1, "Weaver, Thomas (author)", Book("The letters of Thomas Weaver"), 2018, []), new DeadRecord(1, "Weaver, Thomas (author)", Book("From Soane to the strip"), 2018, [])]));
        // and with a role a dead person seldom has: first
        Assert.Equal(0, CurationService.DeadSort(1843, [new DeadRecord(1, "Weaver, Thomas (editor)", Book("From Soane to the strip"), 2018, [])]));
        Assert.Equal(0, CurationService.DeadSort(1843, [new DeadRecord(1, "Weaver, Thomas (introduction by)", Book("From Soane to the strip"), 2018, [])]));

        Assert.Equal(1843, CurationService.DeathInHeading("Weaver, Thomas, 1773-1843"));
        Assert.Equal(1843, CurationService.DeathInHeading("Weaver, Thomas, 1773?-1843."));
        Assert.Null(CurationService.DeathInHeading("Weaver, Thomas, 1950-"));
        Assert.Null(CurationService.DeathInHeading("Weaver, Thomas"));
    }

    [PostgresFact]
    public async Task It_is_right_for_every_record_is_a_note_and_can_be_taken_back()
    {
        var x = await SeedAsync(years: [2018, 2019]);
        await pg.Store.PutAuthorityAsync(Loc(x.Uri("living"), x.Name, 1950, null));
        // what is not answered cannot be put back
        await Assert.ThrowsAsync<InvalidOperationException>(() => x.Curation.LookAgainDeadAsync(x.Dataset, x.Dead.Id, "tester"));

        var done = await x.Curation.DecideDeadAsync(x.Desk, x.Dataset, x.Dead.Id, null, null, null, "tester", "a reprint");
        Assert.Equal((x.Dead.Id, true, 0, 0), (done.Entity.Id, done.Whole, done.Records, done.Left));
        // nothing but a note: the string's decision and the entity are as they were, and no record has a decision of its own
        Assert.Contains(await pg.Store.NotesAsync(x.Dataset, x.Dead.Id), n => n.Text == CurationService.DeadRight + ": a reprint");
        Assert.Equal((x.Dead.Id, DecisionMethod.Vote), ((await pg.Store.DecisionForAsync(x.String.Id))!.EntityId, (await pg.Store.DecisionForAsync(x.String.Id))!.Method));
        Assert.Equal(EntityStatus.Aligned, (await pg.Store.GetEntityAsync(x.Dead.Id))!.Status);
        Assert.Empty(await pg.Store.RecordDecisionsForStringAsync(x.String.Id));
        Assert.Empty(await x.Curation.DeadBeforeAsync(x.Dataset));
        Assert.Equal(x.Dead.Id, Assert.Single(await x.Curation.DeadBeforeAsync(x.Dataset, left: true)).EntityId);
        await Assert.ThrowsAsync<InvalidOperationException>(() => x.Curation.DecideDeadAsync(x.Desk, x.Dataset, x.Dead.Id, null, null, null, "tester"));

        // taken back: listed again
        await x.Curation.LookAgainDeadAsync(x.Dataset, x.Dead.Id, "tester");
        Assert.Equal(2, Assert.Single(await x.Curation.DeadBeforeAsync(x.Dataset)).Waiting);
        Assert.Empty(await x.Curation.DeadBeforeAsync(x.Dataset, left: true));

        // "the records do not say which": the same, with its own note; and back again
        await x.Curation.CannotTellDeadAsync(x.Dataset, x.Dead.Id, "tester", null);
        Assert.Contains(await pg.Store.NotesAsync(x.Dataset, x.Dead.Id), n => n.Text == CurationService.DeadCannotTell + ".");
        Assert.Empty(await x.Curation.DeadBeforeAsync(x.Dataset));
        Assert.Single(await x.Curation.DeadBeforeAsync(x.Dataset, left: true));
        await x.Curation.LookAgainDeadAsync(x.Dataset, x.Dead.Id, "tester");
        Assert.Single(await x.Curation.DeadBeforeAsync(x.Dataset));
    }

    [PostgresFact]
    public async Task It_is_right_for_some_records_decides_those_records_alone()
    {
        var x = await SeedAsync(years: [2018, 2019]);
        await pg.Store.PutAuthorityAsync(Loc(x.Uri("living"), x.Name, 1950, null));
        var first = CurationService.AbroadKey(x.String.Id, "library", x.Record("2018"));

        var done = await x.Curation.DecideDeadAsync(x.Desk, x.Dataset, x.Dead.Id, null, [first], null, "tester");
        Assert.Equal((x.Dead.Id, false, 1, 1), (done.Entity.Id, done.Whole, done.Records, done.Left));
        var own = Assert.Single(await pg.Store.RecordDecisionsForStringAsync(x.String.Id));
        Assert.Equal((x.Record("2018"), x.Dead.Id), (own.RecordId, own.EntityId));
        // the other record waits, and the row says some were decided alone
        var row = Assert.Single(await x.Curation.DeadBeforeAsync(x.Dataset));
        Assert.Equal([2019], row.Records.Select(r => r.Year));
        Assert.True(row.ByRecord);
        // a record that waits no more cannot be answered again
        await Assert.ThrowsAsync<InvalidOperationException>(() => x.Curation.DecideDeadAsync(x.Desk, x.Dataset, x.Dead.Id, null, [first], null, "tester"));

        // taken back as the desk takes a record's own decision back: both wait again
        Assert.True(await x.Desk.UndoRecordDecisionAsync(x.Dataset, x.String.Id, own.Id));
        Assert.Equal(2, Assert.Single(await x.Curation.DeadBeforeAsync(x.Dataset)).Waiting);

        // all but one, then the rest: once a record was decided alone the rest are too, and the row is off the list with no note for the whole
        await x.Curation.DecideDeadAsync(x.Desk, x.Dataset, x.Dead.Id, null, null, [first], "tester");
        done = await x.Curation.DecideDeadAsync(x.Desk, x.Dataset, x.Dead.Id, null, null, null, "tester");
        Assert.Equal((false, 1, 0), (done.Whole, done.Records, done.Left));
        Assert.Empty(await x.Curation.DeadBeforeAsync(x.Dataset));
        Assert.Empty(await x.Curation.DeadBeforeAsync(x.Dataset, left: true));
        Assert.DoesNotContain(await pg.Store.NotesAsync(x.Dataset, x.Dead.Id), n => n.Text.StartsWith(CurationService.DeadRight, StringComparison.Ordinal));
    }

    [PostgresFact]
    public async Task It_is_the_other_person_decides_the_ticked_records_onto_them_and_can_be_taken_back()
    {
        var x = await SeedAsync();
        await pg.Store.PutAuthorityAsync(Loc(x.Uri("living"), x.Name, 1950, null));
        await pg.Store.PutAuthorityAsync(Loc(x.Uri("earlier"), x.Name, 1890, 1970));
        string Key(int year) => CurationService.AbroadKey(x.String.Id, "library", x.Record(year.ToString()));

        // a person the row does not offer; and one who was not alive at a record that is ticked (1960, for the one born 1950)
        await Assert.ThrowsAsync<InvalidOperationException>(() => x.Curation.DecideDeadAsync(x.Desk, x.Dataset, x.Dead.Id, x.Uri("nobody"), null, null, "tester"));
        var refused = await Assert.ThrowsAsync<InvalidOperationException>(() => x.Curation.DecideDeadAsync(x.Desk, x.Dataset, x.Dead.Id, x.Uri("living"), null, null, "tester"));
        Assert.Contains("1960", refused.Message);
        Assert.Empty(await pg.Store.RecordDecisionsForStringAsync(x.String.Id));

        // the record of 2018 is the living namesake's: an entity is made for them with the Library of Congress's identifier
        var done = await x.Curation.DecideDeadAsync(x.Desk, x.Dataset, x.Dead.Id, x.Uri("living"), [Key(2018)], null, "tester");
        Assert.Equal((false, 1, 2), (done.Whole, done.Records, done.Left));
        Assert.NotEqual(x.Dead.Id, done.Entity.Id);
        Assert.Contains((await pg.Store.GetEntityAsync(done.Entity.Id))!.Equivalents, q => q.Uri == x.Uri("living"));
        var own = Assert.Single(await pg.Store.RecordDecisionsForStringAsync(x.String.Id));
        Assert.Equal((x.Record("2018"), done.Entity.Id), (own.RecordId, own.EntityId));
        // the entity the records stood on is as it was, and the string still stands on it
        Assert.Equal([x.DeadUri], (await pg.Store.GetEntityAsync(x.Dead.Id))!.Equivalents.Select(q => q.Uri));
        Assert.Equal(x.Dead.Id, (await pg.Store.DecisionForAsync(x.String.Id))!.EntityId);
        // the two are noted as two people, so the check of entities that may be one thing does not ask
        Assert.Contains(await pg.Store.NotesAsync(x.Dataset, x.Dead.Id), n => n.Text.StartsWith(CurationService.TwoThings + done.Entity.Id, StringComparison.Ordinal));
        Assert.Contains(await pg.Store.NotesAsync(x.Dataset, done.Entity.Id), n => n.Text.StartsWith(CurationService.TwoThings + x.Dead.Id, StringComparison.Ordinal));

        // the rest wait, and the row now says the project has the other person
        var row = Assert.Single(await x.Curation.DeadBeforeAsync(x.Dataset));
        Assert.Equal([1960, 2019], row.Records.Select(r => r.Year));
        Assert.True(row.ByRecord);
        Assert.Equal(done.Entity.Id, row.Namesakes.Single(n => n.Uri == x.Uri("living")).HolderId);

        // taken back on the string's card: the record waits again
        Assert.True(await x.Desk.UndoRecordDecisionAsync(x.Dataset, x.String.Id, own.Id));
        Assert.Equal([1960, 2018, 2019], Assert.Single(await x.Curation.DeadBeforeAsync(x.Dataset)).Records.Select(r => r.Year));

        // both late records to the living one, now onto the project's entity for them; the one of 1960 to the earlier one
        var again = await x.Curation.DecideDeadAsync(x.Desk, x.Dataset, x.Dead.Id, x.Uri("living"), null, [Key(1960)], "tester");
        Assert.Equal((done.Entity.Id, 2, 1), (again.Entity.Id, again.Records, again.Left));
        var last = await x.Curation.DecideDeadAsync(x.Desk, x.Dataset, x.Dead.Id, x.Uri("earlier"), null, null, "tester");
        Assert.Equal((1, 0), (last.Records, last.Left));
        Assert.NotEqual(done.Entity.Id, last.Entity.Id);
        Assert.Empty(await x.Curation.DeadBeforeAsync(x.Dataset));
        // the note of two people is not written twice for one pair
        Assert.Single(await pg.Store.NotesAsync(x.Dataset, x.Dead.Id), n => n.Text.StartsWith(CurationService.TwoThings + done.Entity.Id, StringComparison.Ordinal));
    }
}
