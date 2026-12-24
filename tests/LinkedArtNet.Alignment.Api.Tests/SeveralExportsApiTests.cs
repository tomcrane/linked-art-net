using System.Net;
using System.Text;
using System.Text.Json;
using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Alignment.Import;
using LinkedArtNet.Alignment.Jobs;
using LinkedArtNet.Alignment.Reconciliation;
using Microsoft.Extensions.DependencyInjection;

namespace LinkedArtNet.Alignment.Api.Tests;

/// <summary>
/// SEVERAL EXPORTS INTO ONE PROJECT (the owner, 2026-12-23: "a user might want to upload more than one export file before
/// they even start aligning"): a project started from several files, those of one source system read together and those of
/// another apart; a record two files of a system both hold read once, the first standing, and counted; a file added to a
/// built project as more of a system or as a new one, with nothing decided touched; and what is refused.
/// </summary>
[Collection("api")]
public class SeveralExportsApiTests(ApiFixture fixture)
{
    /// <summary>A MARCXML file of the records given: each a number and the heading of its author.</summary>
    private static string Marc(params (string Id, string Author)[] records) =>
        "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<collection xmlns=\"http://www.loc.gov/MARC21/slim\">\n" + string.Concat(records.Select(r => $"""
              <record>
                <leader>00000nam a2200000 a 4500</leader>
                <controlfield tag="001">{r.Id}</controlfield>
                <datafield tag="100" ind1="1" ind2=" "><subfield code="a">{r.Author}</subfield></datafield>
                <datafield tag="245" ind1="1" ind2="0"><subfield code="a">A book numbered {r.Id} /</subfield><subfield code="c">by {r.Author}.</subfield></datafield>
              </record>

            """)) + "</collection>\n";

    private static string Key() => "sev-" + Guid.NewGuid().ToString("N")[..10];
    private static MemoryStream Bytes(string text) => new(Encoding.UTF8.GetBytes(text));
    private static async Task<AlignmentApiException> RefusedAsync(Func<Task> call) => await Assert.ThrowsAsync<AlignmentApiException>(call);
    private string[] Left(string key) => [.. Directory.EnumerateFiles(fixture.Exports).Select(Path.GetFileName).Where(n => n!.StartsWith(key, StringComparison.Ordinal)).Order(StringComparer.Ordinal)!];
    private static JsonElement Asked(object arguments) => JsonSerializer.SerializeToElement(arguments);

    [ApiFact]
    public async Task A_project_is_started_from_several_files_of_two_systems_in_one_build()
    {
        var api = fixture.Client();
        var options = fixture.Factory.Services.GetRequiredService<ApiOptions>();
        var by = options.NewProjectsBy;
        var key = Key();
        var (lena, eve) = ("lena-" + key, "eve-" + key);
        try
        {
            // sending a file is for whoever may start a project
            Assert.Equal(HttpStatusCode.Forbidden, (await RefusedAsync(() => api.SendIncomingAsync(lena, "first.xml", Bytes(Marc(("b1", "Aardvark, Ann"))))) ).Status);
            options.NewProjectsBy = "anyone";

            // each file goes to the sender's own folder and waits there; a file that is not MARC does not stay where only MARC will do
            var first = await api.SendIncomingAsync(lena, @"C:\elsewhere\first.xml", Bytes(Marc(("b1", "Aardvark, Ann"), ("b2", "Badger, Bob"))));
            Assert.Equal(("first.xml", true), (first.Name, first.Marc));
            await api.SendIncomingAsync(lena, "second.xml", Bytes(Marc(("b2", "Badger, Robert"), ("b3", "Crane, Cy"))));
            await api.SendIncomingAsync(lena, "papers.xml", Bytes(Marc(("a1", "Dormouse, Di"))));
            Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.SendIncomingAsync(lena, "notes.json", Bytes("[{\"note\": \"no catalogue\"}]"), marcOnly: true))).Status);
            Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.SendIncomingAsync(lena, "a set.exports", Bytes("first.xml")))).Status);
            Assert.Equal(["first.xml", "papers.xml", "second.xml"], (await api.NewProjectOfferAsync(lena)).Files.Select(f => f.Name).Order(StringComparer.Ordinal));
            Assert.Empty((await api.NewProjectOfferAsync(eve)).Files);

            // another person does not start a project from them
            Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.StartProjectAsync(eve, new(key, "Not hers", Exports: ["first.xml"]), null))).Status);
            // a system for each file or for none; no file twice
            ProjectFromExport Three(params string[] systems) => new(key, "Two sources", Exports: ["first.xml", "second.xml", "papers.xml"], Systems: systems);
            Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.StartProjectAsync(lena, Three("library", "archive"), null, dryRun: true))).Status);
            Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.StartProjectAsync(lena, Three("library", "library", "Not A Name"), null, dryRun: true))).Status);
            Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.StartProjectAsync(lena, new(key, "Twice", Exports: ["first.xml", "first.xml"]), null, dryRun: true))).Status);
            Assert.Null(await api.StartProjectAsync(lena, Three("library", "library", "archive"), null, dryRun: true));
            Assert.Empty(Left(key));

            // started: every file the project's own, the two of one system named by a set, one build asked for with both systems
            var started = (await api.StartProjectAsync(lena, Three("library", "library", "archive"), null))!;
            var set = $"{key}-library.exports";
            Assert.Equal((set, false), (started.Export, started.Sent));
            Assert.Equal([("library", set, 2), ("archive", $"{key}-papers.xml", 1)], started.Exports!.Select(e => (e.System, e.Export!, e.Files.Count)));
            Assert.Equal([$"{key}-first.xml", set, $"{key}-papers.xml", $"{key}-second.xml"], Left(key));
            Assert.Equal([$"{key}-first.xml", $"{key}-second.xml"], ExportProfiler.SetNames(Path.Combine(fixture.Exports, set)));
            Assert.Empty((await api.NewProjectOfferAsync(lena)).Files);

            // ONE build: both systems read, the record two files of the library hold read once (the first stands) and counted; one stop for the families
            var job = await fixture.EndedAsync(api, lena, started.Job, 120);
            Assert.Equal(("build-project", "done"), (job.Kind, job.State));
            Assert.Equal($"archive={key}-papers.xml", job.Arguments.GetProperty("more").GetString());
            var result = job.Result!.Value;
            Assert.Equal("families", result.GetProperty("waitingFor").GetString());
            var collect = result.GetProperty("collect");
            Assert.Equal((4, 1), (collect.GetProperty("records").GetInt32(), collect.GetProperty("repeated").GetInt32()));
            Assert.Equal([("library", 3, 1), ("archive", 1, 0)], collect.GetProperty("systems").EnumerateArray().Select(s => (s.GetProperty("system").GetString()!, s.GetProperty("records").GetInt32(), s.GetProperty("repeated").GetInt32())));
            // the first record of the number stands: Bob, not Robert
            var strings = (await fixture.Store.StringKeysAsync(key)).Keys.Select(k => k.Normalised).ToList();
            Assert.Contains(strings, s => s.Contains("bob"));
            Assert.DoesNotContain(strings, s => s.Contains("robert"));

            // a profile for each system, each written from its own export; the page of exports says the same
            Assert.Equal(set, (await api.OutputProfileAsync(lena, key, "library")).Export);
            Assert.Equal($"{key}-papers.xml", (await api.OutputProfileAsync(lena, key, "archive")).Export);
            var exports = await api.ProjectExportsAsync(lena, key);
            Assert.Equal([("archive", 1, 1, true), ("library", 3, 2, true)], exports.Systems.Select(s => (s.System, s.Records, s.Files.Count, s.Ready)));
            Assert.True(exports is { May: true, Folder: true, OwnRules: false });

            // the files are the project's: removing the project takes them with it
            var rules = ProjectManifest.FromJson((await fixture.Store.GetProjectAsync(key))!.ManifestJson!);
            Assert.Equal(Left(key), ProjectRuns.OwnExportFiles(key, rules, fixture.Exports).Select(Path.GetFileName).Order(StringComparer.Ordinal));
        }
        finally { options.NewProjectsBy = by; }
    }

    [ApiFact]
    public async Task A_file_is_added_to_a_built_project_as_more_of_a_system_and_as_a_new_one()
    {
        var api = fixture.Client();
        var options = fixture.Factory.Services.GetRequiredService<ApiOptions>();
        var by = options.NewProjectsBy;
        var key = Key();
        var (lena, eve) = ("lena-" + key, "eve-" + key);
        try
        {
            options.NewProjectsBy = "anyone";
            var started = (await api.StartProjectAsync(lena, new(key, "A library", File: "first.xml"), Bytes(Marc(("b1", "Aardvark, Ann"), ("b2", "Badger, Bob")))))!;
            Assert.Equal("families", (await fixture.EndedAsync(api, lena, started.Job, 120)).Result!.Value.GetProperty("waitingFor").GetString());
            // built to its end, so that there are decisions to leave alone
            var built = await fixture.EndedAsync(api, lena, (await api.AskAsync(lena, new JobRequest("build-project", key, Asked(new { export = started.Export, from = "reconcile" })))).Id, 120);
            Assert.True(built.Result!.Value.GetProperty("completed").GetBoolean());
            var before = await fixture.Store.CountsAsync(key);
            Assert.True(before.Decided > 0);
            var decisions = await DecisionsAsync(key);

            // what is refused, and by a dry run that moves nothing
            await api.SendIncomingAsync(lena, "second.xml", Bytes(Marc(("b2", "Badger, Robert"), ("b3", "Crane, Cy"))), key);
            await api.SendIncomingAsync(lena, "notes.xml", Bytes("<notes><note>no catalogue</note></notes>"), key);
            Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.AddExportAsync(lena, key, "library", null, null, null, dryRun: true))).Status);
            Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.AddExportAsync(lena, key, "library", null, ["not-there.xml"], null, dryRun: true))).Status);
            Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.AddExportAsync(lena, key, "library", null, ["../" + lena + "/second.xml"], null, dryRun: true))).Status);
            Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.AddExportAsync(lena, key, "Not A Name", null, ["second.xml"], null, dryRun: true))).Status);
            // a file that is neither MARC nor EAD: nobody has said how it is read (SourceReadingApiTests has the reading), as a
            // source of its own or as more of the library
            var notMarc = await RefusedAsync(() => api.AddExportAsync(lena, key, "notes", null, ["notes.xml"], null));
            Assert.Equal(HttpStatusCode.BadRequest, notMarc.Status);
            Assert.Contains("How is this file read?", notMarc.Message);
            Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.AddExportAsync(lena, key, "library", null, ["notes.xml"], null))).Status);
            // somebody who is not of the project adds nothing; an operator of it does not reach another's waiting file
            Assert.Equal(HttpStatusCode.NotFound, (await RefusedAsync(() => api.AddExportAsync(eve, key, "library", null, ["second.xml"], null))).Status);
            await fixture.Store.UpsertUserAsync(eve, null);
            await fixture.Store.SetMembershipAsync(key, eve, ProjectRole.Operator);
            Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.AddExportAsync(eve, key, "library", null, ["second.xml"], null))).Status);
            Assert.Empty((await api.ProjectExportsAsync(eve, key)).Waiting);
            Assert.Equal(["notes.xml", "second.xml"], (await api.ProjectExportsAsync(lena, key)).Waiting.Select(f => f.Name).Order(StringComparer.Ordinal));
            Assert.Null(await api.AddExportAsync(lena, key, "library", null, ["second.xml"], null, dryRun: true));
            Assert.Equal([started.Export], Left(key));

            Assert.Equal(2, (await api.StandingAsync(lena, key)).Records);   // asked before the addition, so that a kept figure is there to go stale
            // MORE OF THE LIBRARY: the system's export becomes a set of the earlier file and this one, and is read again whole
            var added = (await api.AddExportAsync(lena, key, "library", null, ["second.xml"], null))!;
            var set = $"{key}-library.exports";
            Assert.Equal(("library", false, set), (added.System, added.NewSystem, added.Export));
            Assert.Equal([started.Export, $"{key}-second.xml"], added.Files);
            var read = await fixture.EndedAsync(api, lena, added.Job, 120);
            Assert.Equal(("add-export", "done"), (read.Kind, read.State));
            var said = read.Result!.Value;
            // b1 and b2 of the first file still there, b3 new; b2 of the second file passed over
            Assert.Equal((3, 1, 2), (said.GetProperty("records").GetInt32(), said.GetProperty("repeated").GetInt32(), said.GetProperty("files").GetInt32()));
            Assert.True(said.GetProperty("stringsMade").GetInt32() >= 1);
            // how many records are NEW is said, and the front page's count of records follows (a usability run, 2026-12-23: 600
            // on the front page beside 612 in the settings)
            Assert.Equal(1, said.GetProperty("recordsAdded").GetInt32());
            Assert.Equal(3, (await api.StandingAsync(lena, key)).Records);
            // the project was saved by the addition (its files, its profile), and that is no reason to match again: "the rules
            // saved" is said only where what matching reads has changed since the last run (the same usability run)
            var since = (await api.StandingAsync(lena, key)).Since!;
            Assert.NotNull(since.LastRun);
            Assert.Null(since.RulesSaved);
            var library = (await api.ProjectExportsAsync(lena, key)).Systems.Single();
            Assert.Equal(("library", 3, set, true), (library.System, library.Records, library.Export, library.Ready));
            Assert.Equal(set, (await api.OutputProfileAsync(lena, key, "library")).Export);
            // nothing decided was touched, and the new names have no decision yet
            var after = await fixture.Store.CountsAsync(key);
            Assert.Equal(before.Decided, after.Decided);
            Assert.True(after.SourceStrings > before.SourceStrings);
            Assert.Equal(decisions, await DecisionsAsync(key));

            // a file of a name the system already has is not put in its place
            await api.SendIncomingAsync(lena, "second.xml", Bytes(Marc(("b9", "Zebra, Zed"))), key);
            Assert.Equal(HttpStatusCode.Conflict, (await RefusedAsync(() => api.AddExportAsync(lena, key, "library", null, ["second.xml"], null))).Status);

            // A SOURCE NEW TO THE PROJECT, sent with the request
            var papers = (await api.AddExportAsync(lena, key, "archive", "papers.xml", null, Bytes(Marc(("a1", "Dormouse, Di")))))!;
            Assert.Equal(("archive", true, $"{key}-papers.xml"), (papers.System, papers.NewSystem, papers.Export));
            Assert.Equal("done", (await fixture.EndedAsync(api, lena, papers.Job, 120)).State);
            Assert.Equal([("archive", 1), ("library", 3)], (await api.ProjectExportsAsync(lena, key)).Systems.Select(s => (s.System, s.Records)));
            Assert.Equal($"{key}-papers.xml", (await api.OutputProfileAsync(lena, key, "archive")).Export);
            Assert.Equal(decisions, await DecisionsAsync(key));

            // THE NEW NAMES MATCHED: only those with no decision are read, and what was decided stands
            var matched = await fixture.EndedAsync(api, lena, (await api.AskAsync(lena, new JobRequest("match-new", key, Asked(new { })))).Id, 120);
            Assert.Equal("done", matched.State);
            Assert.True(matched.Result!.Value.GetProperty("considered").GetInt32() >= 2);
            Assert.Equal(2, matched.Result.Value.GetProperty("systemsCollectedAgain").GetInt32());
            var now = await DecisionsAsync(key);
            Assert.True(now.Count > decisions.Count);
            Assert.All(decisions, d => Assert.Contains(d, now));
            // read again, the records are as they were
            Assert.Equal([("archive", 1), ("library", 3)], (await api.ProjectExportsAsync(lena, key)).Systems.Select(s => (s.System, s.Records)));

            // a build taken up again reads each system from the export it has now, the added source among them
            var again = await fixture.EndedAsync(api, lena, (await api.AskAsync(lena, new JobRequest("build-project", key, Asked(new { export = started.Export, from = "collect-again" })))).Id, 120);
            Assert.Equal("done", again.State);
            Assert.Equal(3, again.Result!.Value.GetProperty("collectAgain").GetProperty("records").GetInt32());
        }
        finally { options.NewProjectsBy = by; }
    }

    /// <summary>Every string of the project that has a decision, with the entity it stands on: what an added file must leave as it was.</summary>
    private async Task<List<string>> DecisionsAsync(string key)
    {
        var found = new List<string>();
        foreach (var ((context, text), id) in await fixture.Store.StringKeysAsync(key))
            if (await fixture.Store.DecisionForAsync(id) is { } d) found.Add($"{context}|{text}|{d.EntityId}|{d.Method}");
        return [.. found.Order(StringComparer.Ordinal)];
    }
}
