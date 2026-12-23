using System.Net;
using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Alignment.Reconciliation;
using Microsoft.Extensions.DependencyInjection;

namespace LinkedArtNet.Alignment.Api.Tests;

/// <summary>The check "authors who had died before the book" through the API (2026-12-23): its list and count, the three answers, and each taken back.</summary>
[Collection("api")]
public class DeadBeforeApiTests(ApiFixture fixture)
{
    private static async Task<HttpStatusCode> RefusedAsync(Func<Task> act) => (await Assert.ThrowsAsync<AlignmentApiException>(act)).Status;
    private static DateTimeOffset Y(int year, bool end = false) => end ? new(year, 12, 31, 23, 59, 59, TimeSpan.Zero) : new(year, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [ApiFact]
    public async Task The_check_is_listed_counted_answered_by_record_and_taken_back()
    {
        var api = fixture.Client();
        var key = "dbb-" + Guid.NewGuid().ToString("N")[..10];
        await api.MakeProjectAsync("owner", new(key, "Dead before", $"https://data.example.org/{key}/", StartFrom: "pmc-library"));
        await api.SetMemberAsync("owner", key, "rita", "reviewer");
        var project = (await fixture.Factory.Services.GetRequiredService<ProjectServices>().GetAsync(key))!;
        // a surname of letters only: a digit in a name reads as a date
        var name = "Weav" + new string(Guid.NewGuid().ToString("N")[..10].Select(c => char.IsDigit(c) ? (char)('g' + (c - '0')) : c).ToArray()) + ", Thomas";
        string Loc(string id) => $"http://id.loc.gov/authorities/names/n{name.Split(',')[0].ToLowerInvariant()}{id}";
        Task Put(string id, int born, int? died) => fixture.Store.PutAuthorityAsync(new AuthorityRecord(Loc(id), "loc", $"{name}, {born}-{died}", [$"{name}, {born}-{died}", name], "Person",
            new Lifespan(Y(born), Y(born, true), died is { } d ? Y(d) : null, died is { } d2 ? Y(d2, true) : null, $"{born}-{died}"), [], null, DateTimeOffset.UtcNow, "test"));
        await Put("dead", 1773, 1843);
        await Put("living", 1950, null);
        var e = await fixture.Store.AddEntityAsync(key, new NewEntity(EntityClass.Person, name + ", 1773-1843", Status: EntityStatus.Aligned), project.Scheme);
        await fixture.Store.AddEquivalentAsync(e.Id, new Equivalent(Loc("dead"), "loc", DecisionMethod.Vote, 1, DateTimeOffset.UtcNow));
        var s = await fixture.Store.CollectAsync(key, "persauthorfull", name + " (editor)");
        await fixture.Store.DecideAsync(s.Id, e.Id, DecisionMethod.Vote, null);
        var books = new[] { ("b1", "An early treatise", "1820"), ("b2", "From Soane to the strip", "2018"), ("b3", "A later lecture", "2019") };
        await fixture.Store.PutRecordsAsync(key, "c1", [.. books.Select(b => new SourceRecord("library", b.Item1, b.Item2, b.Item3, $"{{\"persauthorfull\":[\"{name} (editor)\"]}}", null))]);
        await fixture.Store.PutExamplesAsync([.. books.Select(b => new StringExample(s.Id, b.Item1, "library", b.Item2, b.Item3, "persauthorfull", null))]);

        // listed, with its two late records and the one other person of the name; the summary counts it, after the namesakes
        var list = await api.CheckListAsync<DeadList>("rita", key, "dead");
        var row = Assert.Single(list.Items);
        Assert.Equal((e.Id, 1843, "loc", 2, false, "role"), (row.Id, row.Died, row.DiedSource, row.Waiting, row.ByRecord, row.Order));
        Assert.Equal(["From Soane to the strip", "A later lecture"], row.Records.Select(r => r.Record.Title));
        Assert.Equal([2018, 2019], row.Records.Select(r => r.Year));
        var other = Assert.Single(row.Namesakes);
        Assert.Equal((Loc("living"), 1950, (string?)null, 1), (other.Uri, other.Born, other.HeldBy, row.NamesakesInAll));
        Assert.Equal(8, list.RightInNine);
        Assert.Empty(list.Left);
        var summary = await api.ChecksAsync("rita", key);
        var counted = summary.Checks.Single(c => c.Check == "dead");
        Assert.Equal((1, 2, 1), (counted.Waiting, counted.Parts["records"], counted.Parts["first"]));
        Assert.Equal("dead", summary.Checks.SkipWhile(c => c.Check != "namesakes").Skip(1).First().Check);

        // the records do not say which: off the list, kept below it, and put back
        var done = await api.CheckActAsync("rita", key, "dead/cannot-tell", new RightAsItIs(e.Id, "nothing to tell by"));
        Assert.False(done.StillListed);
        list = await api.CheckListAsync<DeadList>("rita", key, "dead");
        Assert.Empty(list.Items);
        Assert.Equal((e.Id, "cannot-tell"), (Assert.Single(list.Left).Id, list.Left[0].Answer));
        Assert.Equal(0, (await api.ChecksAsync("rita", key)).Checks.Single(c => c.Check == "dead").Waiting);
        Assert.True((await api.CheckActAsync("rita", key, "dead/look-again", new RightAsItIs(e.Id))).StillListed);
        Assert.Equal(HttpStatusCode.Conflict, await RefusedAsync(() => api.CheckActAsync("rita", key, "dead/look-again", new RightAsItIs(e.Id))));

        // it is right, for every record: a note, off the list, kept below it as "right", and put back
        done = await api.CheckActAsync("rita", key, "dead/right", new AbroadRight(e.Id, "a facsimile"));
        Assert.Contains("noted as the person meant", done.Said);
        list = await api.CheckListAsync<DeadList>("rita", key, "dead");
        Assert.Empty(list.Items);
        Assert.Equal("right", Assert.Single(list.Left).Answer);
        Assert.EndsWith("a facsimile", list.Left[0].Said);
        await api.CheckActAsync("rita", key, "dead/look-again", new RightAsItIs(e.Id));

        // a person the row does not offer is refused
        Assert.Equal(HttpStatusCode.Conflict, await RefusedAsync(() => api.CheckActAsync("rita", key, "dead/other", new DeadIs(e.Id, Loc("nobody")))));

        // the record of 2018 is the other person's: decided for itself, and the other record waits
        var first = row.Records[0].Key;
        done = await api.CheckActAsync("rita", key, "dead/other", new DeadIs(e.Id, Loc("living"), [first]));
        Assert.True(done.StillListed);
        Assert.NotEqual(e.Id, done.Entity!.Id);
        Assert.Contains("1 record decided", done.Said);
        row = Assert.Single((await api.CheckListAsync<DeadList>("rita", key, "dead")).Items);
        Assert.Equal((1, true, 2019), (row.Waiting, row.ByRecord, row.Records[0].Year));
        // the project now has the other person, and the row says so
        Assert.Equal(done.Entity.Id, row.Namesakes[0].HeldBy);

        // it is right, for the record that is left: decided for itself too, and the row is off the list with nothing kept below
        done = await api.CheckActAsync("rita", key, "dead/right", new AbroadRight(e.Id));
        Assert.False(done.StillListed);
        Assert.Equal(e.Id, done.Entity!.Id);
        list = await api.CheckListAsync<DeadList>("rita", key, "dead");
        Assert.Empty(list.Items);
        Assert.Empty(list.Left);
        Assert.Equal(HttpStatusCode.Conflict, await RefusedAsync(() => api.CheckActAsync("rita", key, "dead/right", new AbroadRight(e.Id))));
    }
}
