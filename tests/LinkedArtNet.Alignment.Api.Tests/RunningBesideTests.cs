using System.Net;
using System.Text.Json;
using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Alignment.Import;
using LinkedArtNet.Alignment.Jobs;
using LinkedArtNet.Alignment.Store;
using Job = LinkedArtNet.Alignment.Jobs.Job;

namespace LinkedArtNet.Alignment.Api.Tests;

/// <summary>What may run beside what, as the rules say it (no store needed).</summary>
public class JobRulesTests
{
    private static int _n;
    private static Job J(string kind, string? project) => new("j" + Interlocked.Increment(ref _n), kind, project, "{}", "olga", "bench", "waiting", DateTimeOffset.UtcNow, null, null, null, null, null, false, 0);
    private static JobNature Nature(string kind) => kind switch { "load" => JobNature.Loads, "write" => JobNature.Writes, _ => JobNature.Reads };
    private static string? Next(Job[] running, Job[] waiting, int atOnce = 4) => JobRules.Next(running, waiting, Nature, atOnce);

    [Fact]
    public void The_job_asked_for_first_starts_when_nothing_runs()
    {
        var a = J("write", "p"); var b = J("read", "q");
        Assert.Equal(a.Id, Next([], [a, b]));
        Assert.Null(Next([], []));
    }

    [Fact]
    public void A_load_starts_only_when_nothing_runs_and_nothing_starts_beside_it()
    {
        var load = J("load", null); var read = J("read", "p");
        Assert.Equal(load.Id, Next([], [load]));
        Assert.Null(Next([read], [load]));
        Assert.Null(Next([load], [read]));
        Assert.Null(Next([load], [J("load", null)]));
    }

    [Fact]
    public void Nothing_asked_for_after_a_waiting_load_starts_before_it()
    {
        var running = J("read", "p"); var load = J("load", null); var later = J("read", "q");
        Assert.Null(Next([running], [load, later]));
        // what was asked for before the load still starts
        var earlier = J("read", "q");
        Assert.Equal(earlier.Id, Next([running], [earlier, load, later]));
    }

    [Fact]
    public void A_job_that_writes_a_project_runs_beside_no_other_job_of_that_project()
    {
        var writing = J("write", "p"); var reading = J("read", "p");
        Assert.Null(Next([writing], [J("write", "p")]));
        Assert.Null(Next([writing], [J("read", "p")]));
        Assert.Null(Next([reading], [J("write", "p")]));
        var beside = J("read", "p");
        Assert.Equal(beside.Id, Next([reading], [beside]));
    }

    [Fact]
    public void Jobs_of_different_projects_run_beside_each_other()
    {
        var other = J("write", "q"); var read = J("read", "q");
        Assert.Equal(other.Id, Next([J("write", "p")], [other]));
        // a job held for its own project does not hold those of others asked for after it
        Assert.Equal(read.Id, Next([J("write", "p")], [J("write", "p"), read]));
    }

    [Fact]
    public void A_job_does_not_overtake_an_earlier_waiting_job_of_its_own_project()
    {
        // p is being read; a write of p waits for that; a read of p asked for after the write waits behind it
        Assert.Null(Next([J("read", "p")], [J("write", "p"), J("read", "p")]));
    }

    [Fact]
    public void No_more_run_at_once_than_the_back_end_allows()
    {
        Assert.Null(Next([J("read", "p"), J("read", "q")], [J("read", "r")], atOnce: 2));
        Assert.NotNull(Next([J("read", "p"), J("read", "q")], [J("read", "r")], atOnce: 3));
    }
}

/// <summary>The same rules kept by the running back end, the maintenance state, and the kinds that load, collect and reconcile.</summary>
[Collection("api")]
public class RunningBesideTests(ApiFixture fixture)
{
    private static JsonElement Args(object arguments) => JsonSerializer.SerializeToElement(arguments, AlignmentClient.Json);

    private async Task<string> ProjectAsync(string operatorLogin = "olga", bool marc = false)
    {
        var project = "api-" + Guid.NewGuid().ToString("N")[..10];
        var now = DateTimeOffset.UtcNow;
        var rules = marc ? MarcKnowledge.Manifest() with { Sources = ["ulan"] } : LinkedArtNet.Alignment.Reconciliation.ProjectManifest.FromJson(null);
        await fixture.Store.UpsertProjectAsync(new Project(project, "A project for the API's tests", null, $"https://data.example.org/{project}/", rules.ToJson(), now, now));
        await fixture.Store.UpsertUserAsync(operatorLogin, null);
        await fixture.Store.SetMembershipAsync(project, operatorLogin, ProjectRole.Operator);
        return project;
    }

    private async Task<LinkedArtNet.Alignment.Client.Job> StateAsync(AlignmentClient client, string id, string state, int seconds = 30)
    {
        var until = DateTime.UtcNow.AddSeconds(seconds);
        while (true)
        {
            var job = await client.JobAsync("owner", id);
            if (job.State == state) return job;
            if (DateTime.UtcNow > until) throw new TimeoutException($"The job {id} is {job.State}, not {state}, after {seconds} seconds.");
            await Task.Delay(100);
        }
    }

    [ApiFact]
    public async Task A_load_runs_alone_and_the_back_end_says_it_is_in_maintenance_while_it_does()
    {
        var project = await ProjectAsync();
        var client = fixture.Client();
        Assert.Null((await client.StateAsync()).Maintenance);

        // a load is of no one project: an owner's to ask for
        Assert.Equal(HttpStatusCode.Forbidden, (await Assert.ThrowsAsync<AlignmentApiException>(() => client.AskAsync("olga", new JobRequest("test-load", null, null)))).Status);
        var load = await client.AskAsync("owner", new JobRequest("test-load", null, null));
        await StateAsync(client, load.Id, "running");

        var state = await client.StateAsync();
        Assert.NotNull(state.Maintenance);
        Assert.Equal("Loading a file for the tests", state.Maintenance!.What);
        Assert.Equal(load.Id, state.Maintenance.Job);
        Assert.True(state.Maintenance.Since <= DateTimeOffset.UtcNow);

        // nothing is changed by hand meanwhile, and the refusal says why; reading goes on
        var byHand = await Assert.ThrowsAsync<AlignmentApiException>(() => client.EntityActAsync("owner", project, "notes", new NoteToAdd("https://data.example.org/none", "x")));
        Assert.Equal(HttpStatusCode.ServiceUnavailable, byHand.Status);
        Assert.Contains("in maintenance", byHand.Message);
        Assert.Empty((await client.EntitiesAsync("owner", project)).Items);

        // what is asked for meanwhile is taken, and waits
        var asked = await client.AskAsync("olga", new JobRequest("test-wait", project, null));
        await Task.Delay(1500);
        Assert.Equal("waiting", (await client.JobAsync("olga", asked.Id)).State);

        // the load ended, the back end is out of maintenance and the waiting job begins
        await client.StopAsync("owner", load.Id);
        await StateAsync(client, load.Id, "stopped");
        await StateAsync(client, asked.Id, "running");
        Assert.Null((await client.StateAsync()).Maintenance);
        await client.StopAsync("olga", asked.Id);
        await StateAsync(client, asked.Id, "stopped");
    }

    [ApiFact]
    public async Task The_jobs_of_one_project_run_one_at_a_time_unless_they_only_read_and_another_projects_run_beside_them()
    {
        var one = await ProjectAsync(); var two = await ProjectAsync();
        var client = fixture.Client();
        var writing = await client.AskAsync("olga", new JobRequest("test-write", one, null));
        await StateAsync(client, writing.Id, "running");
        var second = await client.AskAsync("olga", new JobRequest("test-write", one, null));
        var reading = await client.AskAsync("olga", new JobRequest("test-wait", one, null));
        var elsewhere = await client.AskAsync("olga", new JobRequest("test-wait", two, null));

        // the other project's job runs beside the write; the first project's wait for it
        await StateAsync(client, elsewhere.Id, "running");
        Assert.Equal("running", (await client.JobAsync("olga", writing.Id)).State);
        Assert.Equal("waiting", (await client.JobAsync("olga", second.Id)).State);
        Assert.Equal("waiting", (await client.JobAsync("olga", reading.Id)).State);

        // the write ended, the next of the project in the order asked begins: the second write, and the read still waits
        await client.StopAsync("olga", writing.Id);
        await StateAsync(client, second.Id, "running");
        Assert.Equal("waiting", (await client.JobAsync("olga", reading.Id)).State);

        foreach (var id in new[] { reading.Id, second.Id, elsewhere.Id }) await client.StopAsync("olga", id);
        foreach (var id in new[] { reading.Id, second.Id, elsewhere.Id }) await StateAsync(client, id, "stopped");
    }

    [ApiFact]
    public async Task An_authority_file_is_loaded_an_export_collected_and_its_names_reconciled_each_as_a_job()
    {
        var client = fixture.Client();
        var kinds = await client.JobKindsAsync();
        var loadKind = Assert.Single(kinds, k => k.Kind == "load-authority");
        Assert.Equal("loads", loadKind.Nature);
        Assert.False(loadKind.NeedsProject);
        Assert.Equal("writes", Assert.Single(kinds, k => k.Kind == "collect").Nature);
        Assert.Equal("writes", Assert.Single(kinds, k => k.Kind == "reconcile").Nature);

        // ---- the load: a small file of the Getty's artist names, in the back end's folder of authority files
        Directory.CreateDirectory(fixture.Authorities);
        File.WriteAllText(Path.Combine(fixture.Authorities, "ulan-sample.nt"), """
            <http://vocab.getty.edu/ulan/500115493> <http://www.w3.org/1999/02/22-rdf-syntax-ns#type> <http://vocab.getty.edu/ontology#PersonConcept> .
            <http://vocab.getty.edu/ulan/500115493> <http://www.w3.org/2008/05/skos-xl#prefLabel> <http://vocab.getty.edu/ulan/term/1500065078-en> .
            <http://vocab.getty.edu/ulan/500115493> <http://vocab.getty.edu/ontology#prefLabelGVP> <http://vocab.getty.edu/ulan/term/1500065078-en> .
            <http://vocab.getty.edu/ulan/term/1500065078-en> <http://www.w3.org/2008/05/skos-xl#literalForm> "Dürer, Albrecht"@en .
            <http://vocab.getty.edu/ulan/500115493> <http://xmlns.com/foaf/0.1/focus> <http://vocab.getty.edu/ulan/500115493-agent> .
            <http://vocab.getty.edu/ulan/500115493-agent> <http://vocab.getty.edu/ontology#biographyPreferred> <http://vocab.getty.edu/ulan/bio/4000168516> .
            <http://vocab.getty.edu/ulan/bio/4000168516> <http://vocab.getty.edu/ontology#estStart> "1471"^^<http://www.w3.org/2001/XMLSchema#gYear> .
            <http://vocab.getty.edu/ulan/bio/4000168516> <http://vocab.getty.edu/ontology#estEnd> "1528"^^<http://www.w3.org/2001/XMLSchema#gYear> .

            """);
        // what is wrong with the request is said at once; a file that is not there, or a name that climbs out, is the job's error
        Assert.Equal(HttpStatusCode.BadRequest, (await Assert.ThrowsAsync<AlignmentApiException>(() => client.AskAsync("owner", new JobRequest("load-authority", null, Args(new { source = "ulan" }))))).Status);
        foreach (var (arguments, says) in new (object, string)[]
        {
            (new { source = "ulan", file = "not-there.nt" }, "There is no"),
            (new { source = "ulan", file = "../ulan-sample.nt" }, "not a name below"),
            (new { source = "nonesuch", file = "ulan-sample.nt" }, "not an authority file"),
            (new { source = "ulan", file = "ulan-sample.nt", sitelinks = "x" }, "Wikidata only"),
        })
        {
            var failed = await fixture.EndedAsync(client, "owner", (await client.AskAsync("owner", new JobRequest("load-authority", null, Args(arguments)))).Id);
            Assert.Equal("failed", failed.State);
            Assert.Contains(says, failed.Error);
        }
        var loaded = await fixture.EndedAsync(client, "owner", (await client.AskAsync("owner", new JobRequest("load-authority", null, Args(new { source = "ulan", file = "ulan-sample.nt", version = "test" })))).Id, 120);
        Assert.True(loaded.State == "done", loaded.Error);
        Assert.Equal("load", loaded.Step);
        Assert.Equal(1, loaded.Result!.Value.GetProperty("records").GetInt32());
        var said = await client.LinesAsync("owner", loaded.Id);
        Assert.DoesNotContain(said, l => l.Text.Contains(fixture.Root, StringComparison.OrdinalIgnoreCase));
        Assert.Null((await client.StateAsync()).Maintenance);

        // ---- the collect: a MARC export of two records, read by MARC's rules
        var project = await ProjectAsync(marc: true);
        var export = project + ".xml";
        File.WriteAllText(Path.Combine(fixture.Exports, export), """
            <?xml version="1.0" encoding="UTF-8"?>
            <collection xmlns="http://www.loc.gov/MARC21/slim">
              <record>
                <leader>00000nam a2200000 a 4500</leader>
                <controlfield tag="001">m1</controlfield>
                <datafield tag="100" ind1="1" ind2=" "><subfield code="a">Dürer, Albrecht,</subfield><subfield code="d">1471-1528.</subfield></datafield>
                <datafield tag="245" ind1="1" ind2="0"><subfield code="a">The complete woodcuts.</subfield></datafield>
              </record>
              <record>
                <leader>00000nam a2200000 a 4500</leader>
                <controlfield tag="001">m2</controlfield>
                <datafield tag="100" ind1="1" ind2=" "><subfield code="a">Nobody, Nemo,</subfield><subfield code="d">1901-1990.</subfield></datafield>
                <datafield tag="245" ind1="1" ind2="0"><subfield code="a">A book by no one known.</subfield></datafield>
              </record>
            </collection>
            """);
        var notThere = await fixture.EndedAsync(client, "olga", (await client.AskAsync("olga", new JobRequest("collect", project, Args(new { export = "nothing.mrc" })))).Id);
        Assert.Equal("failed", notThere.State);
        var collected = await fixture.EndedAsync(client, "olga", (await client.AskAsync("olga", new JobRequest("collect", project, Args(new { export, create = true })))).Id);
        Assert.True(collected.State == "done", collected.Error);
        var c = collected.Result!.Value;
        Assert.Equal("marc", c.GetProperty("rules").GetString());
        Assert.Equal(2, c.GetProperty("records").GetInt32());
        Assert.True(c.GetProperty("stringsMade").GetInt32() >= 2);
        Assert.Equal("library", c.GetProperty("system").GetString());

        // ---- the reconcile: every string the collect made is decided, and the run recorded
        var reconciled = await fixture.EndedAsync(client, "olga", (await client.AskAsync("olga", new JobRequest("reconcile", project, null))).Id, 120);
        Assert.True(reconciled.State == "done", reconciled.Error);
        var r = reconciled.Result!.Value;
        Assert.True(r.GetProperty("considered").GetInt32() >= 2);
        Assert.Equal(1, r.GetProperty("sources").GetInt32());
        var run = Assert.Single(await fixture.Store.RunsAsync(project));
        Assert.Equal(run.Id, r.GetProperty("run").GetString());
        Assert.Contains(await client.LinesAsync("olga", reconciled.Id), l => l.Text.StartsWith("sources: ulan", StringComparison.Ordinal));
        // the name the Getty knows, with the same years, is matched to it
        Assert.True(r.GetProperty("accepted").GetInt32() >= 1, reconciled.Result.Value.GetRawText());
    }

    private const string TwoRecords = """
        <?xml version="1.0" encoding="UTF-8"?>
        <collection xmlns="http://www.loc.gov/MARC21/slim">
          <record>
            <leader>00000nam a2200000 a 4500</leader>
            <controlfield tag="001">b1</controlfield>
            <datafield tag="100" ind1="1" ind2=" "><subfield code="a">Nobody, Nemo,</subfield><subfield code="d">1901-1990.</subfield></datafield>
            <datafield tag="245" ind1="1" ind2="0"><subfield code="a">A book by no one known.</subfield></datafield>
            <datafield tag="710" ind1="2" ind2=" "><subfield code="a">A Firm of Auctioneers.</subfield></datafield>
          </record>
          <record>
            <leader>00000nam a2200000 a 4500</leader>
            <controlfield tag="001">b2</controlfield>
            <datafield tag="100" ind1="1" ind2=" "><subfield code="a">Someone, Else.</subfield></datafield>
            <datafield tag="245" ind1="1" ind2="0"><subfield code="a">Another.</subfield></datafield>
          </record>
        </collection>
        """;

    [ApiFact]
    public async Task A_project_is_built_as_one_job_which_stops_for_a_person_at_the_families_and_is_taken_up_again()
    {
        var client = fixture.Client();
        var kind = Assert.Single(await client.JobKindsAsync(), k => k.Kind == "build-project");
        Assert.Equal("writes", kind.Nature);
        Assert.Equal("collect", kind.Steps[0]);
        Assert.Equal("counts", kind.Steps[^1]);

        var project = await ProjectAsync(marc: true);
        var export = project + ".xml";
        File.WriteAllText(Path.Combine(fixture.Exports, export), TwoRecords);

        // nothing has been said of its families: the build collects, and stops there for a person
        var first = await fixture.EndedAsync(client, "olga", (await client.AskAsync("olga", new JobRequest("build-project", project, Args(new { export, collect = "first" })))).Id, 120);
        Assert.True(first.State == "done", first.Error);
        Assert.Equal("families", first.Step);
        var stopped = first.Result!.Value;
        Assert.False(stopped.GetProperty("completed").GetBoolean());
        Assert.Equal("families", stopped.GetProperty("waitingFor").GetString());
        Assert.Equal("reconcile", stopped.GetProperty("next").GetString());
        Assert.Equal(2, stopped.GetProperty("collect").GetProperty("records").GetInt32());
        Assert.Empty(await fixture.Store.RunsAsync(project));
        var before = await fixture.Store.CountsAsync(project);
        Assert.True(before.SourceStrings >= 3);
        Assert.Equal(0, before.Decided);

        // a step that is not one of the build's is the job's error
        var wrong = await fixture.EndedAsync(client, "olga", (await client.AskAsync("olga", new JobRequest("build-project", project, Args(new { export, from = "nonesuch" })))).Id);
        Assert.Equal("failed", wrong.State);
        Assert.Contains("No step", wrong.Error);

        // taken up again from the reconcile, without the families: every string decided, the records collected again, the counts said
        var second = await fixture.EndedAsync(client, "olga", (await client.AskAsync("olga", new JobRequest("build-project", project, Args(new { export, collect = "first", families = "none", from = "reconcile" })))).Id, 120);
        Assert.True(second.State == "done", second.Error);
        Assert.Equal("counts", second.Step);
        var built = second.Result!.Value;
        Assert.True(built.GetProperty("completed").GetBoolean());
        Assert.Equal(JsonValueKind.Null, built.GetProperty("collect").ValueKind); // passed over: the build began at the reconcile
        Assert.Equal(JsonValueKind.Null, built.GetProperty("families").ValueKind);
        Assert.True(built.GetProperty("reconcile").GetProperty("considered").GetInt32() >= 3);
        Assert.Equal(2, built.GetProperty("collectAgain").GetProperty("records").GetInt32());
        Assert.Equal(0, built.GetProperty("collectAgain").GetProperty("stringsMade").GetInt32());
        Assert.Equal(0, built.GetProperty("counts").GetProperty("onNone").GetInt32());
        Assert.True(built.GetProperty("counts").GetProperty("entities").GetInt32() >= 3);
        Assert.Single(await fixture.Store.RunsAsync(project));
        var steps = (await client.LinesAsync("olga", second.Id)).Where(l => l.Step is not null).Select(l => l.Step!).ToList();
        Assert.Equal(["reconcile", "work-records", "collect-again", "find-cited", "counts"], steps);
    }

    private const string OneRecordWithMore = """
        <?xml version="1.0" encoding="UTF-8"?>
        <collection xmlns="http://www.loc.gov/MARC21/slim">
          <record>
            <leader>00000nam a2200000 a 4500</leader>
            <controlfield tag="001">b1</controlfield>
            <datafield tag="100" ind1="1" ind2=" "><subfield code="a">Nobody, Nemo,</subfield><subfield code="d">1901-1990.</subfield></datafield>
            <datafield tag="245" ind1="1" ind2="0"><subfield code="a">A book by no one known /</subfield><subfield code="c">by Nemo Nobody.</subfield></datafield>
          </record>
        </collection>
        """;

    [ApiFact]
    public async Task A_build_drafts_the_output_profile_whose_undecided_rows_a_person_decides()
    {
        var client = fixture.Client();
        var project = await ProjectAsync(marc: true);

        // before a build there is none, and nothing to decide
        var none = await client.OutputProfileAsync("olga", project);
        Assert.False(none.Saved);
        Assert.Equal("none", none.ExportState);
        Assert.Contains(none.Kinds, k => k.As == "statement" && k.Offered && k.Kinds.Count > 0);
        Assert.Contains(none.Kinds, k => k.As == "names" && !k.Offered);
        Assert.Equal(HttpStatusCode.NotFound, (await Assert.ThrowsAsync<AlignmentApiException>(() => client.DecideOutputRowsAsync("olga", project, new OutputProfileChange(null, [new OutputRowChange(0, "245", "c", "nothing", Reason: "x")])))).Status);

        var export = project + ".xml";
        File.WriteAllText(Path.Combine(fixture.Exports, export), OneRecordWithMore);
        var built = await fixture.EndedAsync(client, "olga", (await client.AskAsync("olga", new JobRequest("build-project", project, Args(new { export, collect = "first", families = "none" })))).Id, 120);
        Assert.True(built.State == "done", built.Error);
        Assert.True(built.Result!.Value.GetProperty("outputProfile").GetProperty("drafted").GetBoolean());
        Assert.Contains(await client.LinesAsync("olga", built.Id), l => l.Text.StartsWith("output profile: drafted", StringComparison.Ordinal));

        // the profile: the export by its name, where the back end reads exports; what MARC settles decided, the rest waiting
        var drafted = await client.OutputProfileAsync("olga", project);
        Assert.True(drafted.Saved);
        Assert.Equal("library", drafted.System);
        Assert.Equal(export, drafted.Export);
        Assert.Equal("ready", drafted.ExportState);
        Assert.Equal(1, drafted.Records);
        Assert.Contains(drafted.Rows, r => r.Field == "245" && r.As == "title");
        var row = Assert.Single(drafted.Rows, r => r.Field == "245" && r.Code == "c");
        Assert.Null(row.As);
        Assert.True(row.Changeable);
        Assert.Contains("responsibility", row.Name);
        Assert.Contains("by Nemo Nobody.", row.Sample); // the field as written, its subfields marked
        Assert.Equal(drafted.Rows.Count(r => r.As is null), drafted.Undecided);

        // what cannot stand is refused, and nothing is saved
        async Task Refused(OutputRowChange change) =>
            Assert.Equal(HttpStatusCode.BadRequest, (await Assert.ThrowsAsync<AlignmentApiException>(() => client.DecideOutputRowsAsync("olga", project, new OutputProfileChange(null, [change])))).Status);
        await Refused(new(row.Index, "245", "c", "statement"));                       // a statement with no kind is written nowhere
        await Refused(new(row.Index, "245", "c", "statement", Kind: "https://example.org/not-offered"));
        await Refused(new(row.Index, "245", "c", "names"));                           // not one a page may choose
        await Refused(new(row.Index, "245", "c", "a-kind-made-up"));
        await Refused(new(row.Index, "245", "c", "nothing"));                         // left out with no reason
        await Refused(new(row.Index, "500", "a", "nothing", Reason: "not that row")); // the profile is not as it was read
        Assert.Equal(drafted.Undecided, (await client.OutputProfileAsync("olga", project)).Undecided);

        // decided: a note of a kind the profile offers
        var note = none.Kinds.Single(k => k.As == "statement").Kinds[0];
        var decided = await client.DecideOutputRowsAsync("olga", project, new OutputProfileChange(null, [new OutputRowChange(row.Index, "245", "c", "statement", Kind: note.Id, Label: "Statement of responsibility")]));
        Assert.Equal(drafted.Undecided - 1, decided.Undecided);
        var now = decided.Rows[row.Index];
        Assert.Equal(("statement", note.Id, note.Label, "Statement of responsibility", "work"), (now.As, now.Kind!.Id, now.Kind.Label, now.Label, now.On));

        // a second build leaves a person's profile as it is
        var again = await fixture.EndedAsync(client, "olga", (await client.AskAsync("olga", new JobRequest("build-project", project, Args(new { export, collect = "first", families = "none" })))).Id, 120);
        Assert.True(again.State == "done", again.Error);
        Assert.False(again.Result!.Value.GetProperty("outputProfile").GetProperty("drafted").GetBoolean());
        Assert.Equal("statement", (await client.OutputProfileAsync("olga", project)).Rows[row.Index].As);

        // left out, with its reason; and undecided again
        var left = await client.DecideOutputRowsAsync("olga", project, new OutputProfileChange("library", [new OutputRowChange(row.Index, "245", "c", "nothing", Reason: "the makers are written from the names")]));
        Assert.Equal(("nothing", (OutputConcept?)null, "the makers are written from the names"), (left.Rows[row.Index].As, left.Rows[row.Index].Kind, left.Rows[row.Index].Reason));
        Assert.Null((await client.DecideOutputRowsAsync("olga", project, new OutputProfileChange(null, [new OutputRowChange(row.Index, "245", "c", null)]))).Rows[row.Index].As);

        // the export gone from the back end's folder: the profile says the output cannot be written from here
        File.Delete(Path.Combine(fixture.Exports, export));
        Assert.Equal("missing", (await client.OutputProfileAsync("olga", project)).ExportState);
    }
}
