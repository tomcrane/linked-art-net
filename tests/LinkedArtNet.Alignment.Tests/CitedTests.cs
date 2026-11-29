using LinkedArtNet.Alignment.Reconciliation;

namespace LinkedArtNet.Alignment.Tests;

/// <summary>The one candidate whose own source cites a record of the string decides it (2026-11-28; <see cref="DecisionMethod.Cited"/>).</summary>
[Collection("postgres")]
public class CitedTests(PostgresFixture pg)
{
    [PostgresFact]
    public async Task The_candidate_whose_source_cites_the_strings_book_is_the_author()
    {
        var ds = "ci-" + Guid.NewGuid().ToString("N")[..6];
        var tag = new string(ds[3..].Select(ch => char.IsDigit(ch) ? (char)('g' + (ch - '0')) : ch).ToArray());
        var scheme = new IdentifierScheme("https://data.example.org/" + ds);
        var reconciler = new Reconciler(pg.Store, scheme, [new LocalIndexSource(pg.Store, "loc")], ProjectManifest.PmcDefault.ToOptions());
        var name = $"Smith{tag}, Lindsay";
        string Uri(string n) => $"http://id.loc.gov/authorities/names/{tag}{n}";
        static string Sources(params string[] s) => System.Text.Json.JsonSerializer.Serialize(new { sources = s });
        // three of the name: the bare heading, a dated one, and the one told apart by a qualifier, whose source cites the book
        await pg.Store.PutAuthorityAsync(new AuthorityRecord(Uri("a"), "loc", name, [name], "Person", null, [], Sources("The Empire strikes back notebook, 1980: t.p. (Lindsay Smith)"), DateTimeOffset.UtcNow, "test"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord(Uri("b"), "loc", name + ", 1984-", [name], "Person", null, [], """{"headingDates":"1984-"}""", DateTimeOffset.UtcNow, "test"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord(Uri("c"), "loc", name + " (Professor of English)", [name + " (Professor of English)"], "Person", null, [],
            Sources("Smith, Lindsay. Pre-Raphaelitism, 2013: title page (Lindsay Smith)", "Victorian photography, painting and poetry, 1995: CIP t.p. (Lindsay Smith, University of Sussex)"), DateTimeOffset.UtcNow, "test"));

        var s = await pg.Store.CollectAsync(ds, "persauthorfull", name + " (author)");
        await pg.Store.PutExamplesAsync([new StringExample(s.Id, "v" + tag, "library", "Victorian photography, painting and poetry : the enigma of visibility in Ruskin, Morris and the Pre-Raphaelites", "1995", "persauthorfull", "{}")]);
        var e = await reconciler.EvaluateAsync(ds, s);
        Assert.Equal(Outcome.Accepted, e.Outcome);
        Assert.Equal(DecisionMethod.Cited, e.AcceptedMethod);
        Assert.Equal([Uri("c")], e.Accepted!.Uris);
        Assert.Contains("its own source cites a record of this string", e.Accepted.Best.Reason);

        // a second record of the string that another of the name cites: two people, perhaps, and the desk's
        await pg.Store.PutExamplesAsync([new StringExample(s.Id, "e" + tag, "library", "The Empire strikes back notebook", "1980", "persauthorfull", "{}")]);
        Assert.Equal(Outcome.Queued, (await reconciler.EvaluateAsync(ds, s)).Outcome);

        // in a subject field a book about the person is no book by them: the citation is not read
        var subject = await pg.Store.CollectAsync(ds, "keywords", name);
        await pg.Store.PutExamplesAsync([new StringExample(subject.Id, "k" + tag, "library", "Victorian photography, painting and poetry", "1995", "keywords", "{}")]);
        var about = await reconciler.EvaluateAsync(ds, subject);
        Assert.NotEqual(DecisionMethod.Cited, about.AcceptedMethod);
        Assert.DoesNotContain(about.Groups.SelectMany(g => g.Members), m => m.CitesRecord is not null);
    }

    [PostgresFact]
    public async Task A_heading_for_several_namesakes_does_not_cite_for_any_of_them()
    {
        var ds = "ca-" + Guid.NewGuid().ToString("N")[..6];
        var tag = new string(ds[3..].Select(ch => char.IsDigit(ch) ? (char)('g' + (ch - '0')) : ch).ToArray());
        var reconciler = new Reconciler(pg.Store, new IdentifierScheme("https://data.example.org/" + ds), [new LocalIndexSource(pg.Store, "loc")], ProjectManifest.PmcDefault.ToOptions());
        var name = $"Morrison{tag}, John";
        var json = System.Text.Json.JsonSerializer.Serialize(new { sources = new[] { "William Allan, 2001: t.p. (John Morrison)", "[Author of The Ulster cover-up]", "[Author of William Allan]" } });
        await pg.Store.PutAuthorityAsync(new AuthorityRecord($"http://id.loc.gov/authorities/names/{tag}u", "loc", name, [name], "Person", null, [], json, DateTimeOffset.UtcNow, "test"));
        var s = await pg.Store.CollectAsync(ds, "persauthorfull", name + " (author)");
        await pg.Store.PutExamplesAsync([new StringExample(s.Id, "w" + tag, "library", "William Allan : artist adventurer", "2001", "persauthorfull", "{}")]);
        var e = await reconciler.EvaluateAsync(ds, s);
        Assert.NotEqual(DecisionMethod.Cited, e.AcceptedMethod);
        Assert.DoesNotContain(e.Groups.SelectMany(g => g.Members), m => m.CitesRecord is not null);
    }
}
