using System.Net;
using System.Text.Json;
using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Alignment.Output;
using LinkedArtNet.Alignment.Reconciliation;
using Microsoft.Extensions.DependencyInjection;

namespace LinkedArtNet.Alignment.Api.Tests;

/// <summary>
/// The back end's first piece (the API split, 2026-12-08): who may call, the state, the kinds of job, and a job asked for,
/// followed by its lines to its end, listed, and stopped. Through the typed client, as a front end calls.
/// </summary>
[Collection("api")]
public class JobsApiTests(ApiFixture fixture)
{
    private static JsonElement Args(object arguments) => JsonSerializer.SerializeToElement(arguments, AlignmentClient.Json);

    /// <summary>A project of its own with a saved output profile, and an export of three records in the back end's folder of exports.</summary>
    private async Task<(string Project, string Export)> ProjectAsync(string? reviewer = null, string? operatorLogin = null)
    {
        var project = "api-" + Guid.NewGuid().ToString("N")[..10];
        var profile = new OutputProfile
        {
            System = "library", WorkPath = "library/work/", CopyPath = "library/object/",
            LeaveOut = [new("status", Is: "MISSING", Reason: "missing")],
            Rows = [new("@ID", As: OutputKinds.Id), new("title", As: OutputKinds.Title), new("shelf", As: OutputKinds.Location, On: "copy", Administrative: true), new("entered")],
        };
        var rules = ProjectManifest.FromJson(null) with { Output = new(StringComparer.OrdinalIgnoreCase) { ["library"] = profile } };
        var now = DateTimeOffset.UtcNow;
        await fixture.Store.UpsertProjectAsync(new Project(project, "A project for the API's tests", null, $"https://data.example.org/{project}/", rules.ToJson(), now, now));
        foreach (var (login, role) in new[] { (reviewer, ProjectRole.Reviewer), (operatorLogin, ProjectRole.Operator) })
            if (login is not null) { await fixture.Store.UpsertUserAsync(login, null); await fixture.Store.SetMembershipAsync(project, login, role); }
        var export = project + ".xml";
        File.WriteAllText(Path.Combine(fixture.Exports, export), """
            <?xml version="1.0" encoding="utf-8"?>
            <records>
              <record ID="A1"><title>A sale of pictures</title><shelf>LS1</shelf><entered>1 Jan 2001</entered></record>
              <record ID="A2"><title>Another book</title><status>MISSING</status></record>
              <record ID="A3"><title>A third book</title></record>
            </records>
            """);
        return (project, export);
    }

    [ApiFact]
    public async Task A_request_without_a_known_clients_key_is_refused_and_one_made_for_nobody_is_told_so()
    {
        using var none = fixture.Factory.CreateClient();
        var refused = await none.GetAsync("/v1/state");
        Assert.Equal(HttpStatusCode.Unauthorized, refused.StatusCode);
        Assert.Equal("application/problem+json", refused.Content.Headers.ContentType?.MediaType);

        var wrong = await Assert.ThrowsAsync<AlignmentApiException>(() => fixture.Client("not-a-key").StateAsync());
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.Status);
        Assert.Contains("bearer", wrong.Message, StringComparison.OrdinalIgnoreCase);

        // the state needs a client and no person; the projects are a person's
        var state = await fixture.Client().StateAsync();
        Assert.Equal("v1", state.Version);
        Assert.Equal(LinkedArtNet.Alignment.Store.PostgresAlignmentStore.SchemaVersion, state.Schema);
        Assert.Null(state.Maintenance);
        using var keyed = fixture.Factory.CreateClient();
        keyed.DefaultRequestHeaders.Authorization = new("Bearer", fixture.BenchKey);
        var nobody = await keyed.GetAsync("/v1/projects");
        Assert.Equal(HttpStatusCode.BadRequest, nobody.StatusCode);
        Assert.Contains(AlignmentClient.ActingForHeader, await nobody.Content.ReadAsStringAsync());

        // the health check is open, and says nothing of the store
        Assert.Equal(HttpStatusCode.OK, (await none.GetAsync("/healthz")).StatusCode);
    }

    [ApiFact]
    public async Task A_person_sees_the_projects_they_have_a_role_in_and_an_owner_sees_all()
    {
        var (project, _) = await ProjectAsync(reviewer: "rosa");
        var client = fixture.Client();
        var hers = await client.ProjectsAsync("rosa");
        Assert.Equal(ProjectRole.Reviewer, Assert.Single(hers, p => p.Project == project).Role);
        Assert.Equal($"https://data.example.org/{project}/", hers.Single(p => p.Project == project).Base);
        Assert.Equal(ProjectRole.Owner, Assert.Single(await client.ProjectsAsync("owner"), p => p.Project == project).Role);
        Assert.DoesNotContain(await client.ProjectsAsync("a-stranger"), p => p.Project == project);
    }

    [ApiFact]
    public async Task The_kinds_of_job_say_what_each_does_and_takes()
    {
        var kinds = await fixture.Client().JobKindsAsync();
        var output = Assert.Single(kinds, k => k.Kind == "write-output");
        Assert.Equal("reads", output.Nature);
        Assert.Equal(ProjectRole.Operator, output.Role);
        Assert.True(output.NeedsProject);
        Assert.Equal(["records", "archive", "entities", "index", "keep"], output.Steps);
        Assert.True(output.Arguments.Single(a => a.Name == "export").Required);
        Assert.Equal("integer", output.Arguments.Single(a => a.Name == "limit").Type);
        Assert.All(output.Arguments, a => Assert.False(string.IsNullOrWhiteSpace(a.About)));
    }

    [ApiFact]
    public async Task An_output_asked_for_as_a_job_is_written_followed_by_its_lines_and_kept_as_a_version()
    {
        var (project, export) = await ProjectAsync(operatorLogin: "olga");
        var client = fixture.Client();

        var asked = await client.AskAsync("olga", new JobRequest("write-output", project, Args(new { export, folder = "first", keep = true, note = "the first whole run" })));
        Assert.Equal("write-output", asked.Kind);
        Assert.Equal(project, asked.Project);
        Assert.Equal("olga", asked.AskedBy);
        Assert.Equal("bench", asked.Client);
        Assert.Contains(asked.State, new[] { "waiting", "running", "done" });

        var done = await fixture.EndedAsync(client, "olga", asked.Id);
        Assert.True(done.State == "done", done.Error);
        Assert.NotNull(done.StartedAt);
        Assert.NotNull(done.EndedAt);
        Assert.Equal("keep", done.Step);
        var result = done.Result!.Value;
        Assert.Equal(3, result.GetProperty("records").GetProperty("read").GetInt32());
        Assert.Equal(2, result.GetProperty("records").GetProperty("written").GetInt32());     // one is missing: left out whole
        Assert.Equal(1, result.GetProperty("records").GetProperty("leftOut").GetInt32());
        Assert.True(result.GetProperty("records").GetProperty("notPlaced").GetInt32() >= 1);   // "entered": nobody has decided; counted, not lost
        Assert.EndsWith(".version.json", result.GetProperty("version").GetString());

        // the documents are below the back end's folder of output, in the project's own folder; the version beside the others kept
        var folder = Path.Combine(fixture.Output, project, "first");
        Assert.True(File.Exists(Path.Combine(folder, "library", "work", "A1.json")));
        Assert.False(File.Exists(Path.Combine(folder, "library", "work", "A2.json")));
        Assert.Single(Directory.GetFiles(Path.Combine(fixture.Versions, project), "*.version.json"));

        // its lines: numbered from 1 in the order said; each step begins with a line that names it; asked for again after the last seen
        var lines = await client.LinesAsync("olga", asked.Id);
        Assert.Equal(done.Lines, lines.Count);
        Assert.Equal(Enumerable.Range(1, lines.Count), lines.Select(l => l.Number));
        Assert.Equal(["records", "entities", "index", "keep"], lines.Where(l => l.Step is not null).Select(l => l.Step!));
        Assert.Contains(lines, l => l.Text.Contains("3 records read", StringComparison.Ordinal));
        Assert.Contains(lines, l => l.Text.StartsWith("kept:", StringComparison.Ordinal));
        // the lines name the folder as it was asked for, never a path of the back end's machine
        Assert.Contains(lines, l => l.Text.Contains($"to {project}/first", StringComparison.Ordinal));
        Assert.DoesNotContain(lines, l => l.Text.Contains(fixture.Root, StringComparison.OrdinalIgnoreCase));
        var later = await client.LinesAsync("olga", asked.Id, after: lines.Count - 2);
        Assert.Equal([lines.Count - 1, lines.Count], later.Select(l => l.Number));
        Assert.Empty(await client.LinesAsync("olga", asked.Id, after: lines.Count));

        // WHAT WAS WRITTEN, TO LOOK THROUGH: the folder is listed with its index made; a document comes as it was written, found by
        // its path or its address, with what points at it
        var folders = await client.OutputFoldersAsync("olga", project);
        var first = Assert.Single(folders, f => f.Name == "first");
        Assert.True(first.Indexed && !first.Stale && first.Written is not null);
        var overview = await client.OutputAsync("olga", project, "first", q: "a");
        Assert.Equal("ready", overview.State);
        Assert.True(overview.Documents >= 2);
        Assert.Contains(overview.Kinds, k => k.Type == "LinguisticObject");
        var work = await client.OutputDocumentAsync("olga", project, "first", "library/work/A1");
        Assert.Equal("LinguisticObject", work.Document.Type);
        Assert.Equal(work.Document.Address, work.Json.GetProperty("id").GetString());
        Assert.Equal(work.Document.Address, (await client.OutputDocumentAsync("olga", project, "first", work.Document.Address)).Document.Address);
        var carried = Assert.Single(work.Inbound, g => g.By == "carries");   // its copy points at it
        var pointing = await client.OutputPointingAsync("olga", project, "first", "library/work/A1", carried.By, carried.Type);
        Assert.Equal(carried.Count, pointing.Items.Count);
        Assert.Equal(HttpStatusCode.NotFound, (await Assert.ThrowsAsync<AlignmentApiException>(() => client.OutputDocumentAsync("olga", project, "first", "library/work/A2"))).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await Assert.ThrowsAsync<AlignmentApiException>(() => client.OutputAsync("olga", project, "no-such"))).Status);

        // listed with the project's jobs, the latest first, a page at a time
        var second = await client.AskAsync("olga", new JobRequest("write-output", project, Args(new { export, folder = "second", limit = 1 })));
        Assert.Equal("done", (await fixture.EndedAsync(client, "olga", second.Id)).State);
        var page = await client.JobsAsync("olga", project, limit: 1);
        Assert.Equal(second.Id, Assert.Single(page.Items).Id);
        Assert.NotNull(page.Next);
        var next = await client.JobsAsync("olga", project, before: page.Next, limit: 1);
        Assert.Equal(asked.Id, Assert.Single(next.Items).Id);

        // an archive's descriptions written with the records, as sets and objects: a description whose address looks up a record
        // that was WRITTEN is linked to its document; one for a record the profile left out stays a web page
        var descriptions = $"archive-{Guid.NewGuid():N}.xml";
        static string R(string refNo, string level, string title, string more = "") =>
            $"<DScribeRecord><RecordType>Component</RecordType><RefNo>{refNo}</RefNo><Title>{title}</Title><Level>{level}</Level>{more}</DScribeRecord>";
        File.WriteAllText(Path.Combine(fixture.Exports, descriptions), "<?xml version=\"1.0\"?><DScribeDatabase>"
            + R("AB", "Collection", "The papers of A. B.")
            + R("AB/1", "File", "Letters", "<URL>http://catalogue.example.org/search?searchterm=A1</URL>")
            + R("AB/2", "File", "Bills", "<URL>http://catalogue.example.org/search?searchterm=A2</URL>")
            + R("AB/1/1", "Item", "A letter")
            + "</DScribeDatabase>");
        var withArchive = await client.AskAsync("olga", new JobRequest("write-output", project, Args(new { export, archive = descriptions, folder = "third" })));
        var third = await fixture.EndedAsync(client, "olga", withArchive.Id);
        Assert.True(third.State == "done", third.Error);
        Assert.Equal(4, third.Result!.Value.GetProperty("archive").GetProperty("read").GetInt32());
        Assert.Equal(["records", "archive", "entities", "index"], (await client.LinesAsync("olga", withArchive.Id)).Where(l => l.Step is not null).Select(l => l.Step!));
        var thirdFolder = Path.Combine(fixture.Output, project, "third");
        Assert.Contains("/library/work/A1\"", File.ReadAllText(Path.Combine(thirdFolder, "archive", "set", "AB_1.json")));
        Assert.DoesNotContain("/library/work/A2\"", File.ReadAllText(Path.Combine(thirdFolder, "archive", "set", "AB_2.json")));
        Assert.True(File.Exists(Path.Combine(thirdFolder, "archive", "item", "AB_1_1.json")));
        // and the output page's index holds both sides: the record is pointed at by the file of letters
        var pointed = await client.OutputDocumentAsync("olga", project, "third", "library/work/A1");
        Assert.Contains(pointed.Inbound, i => i.Type == "Set");
        Assert.Null(next.Next);
        Assert.Equal(3, (await client.JobsAsync("olga", project, state: "done")).Items.Count);
        Assert.Empty((await client.JobsAsync("olga", project, state: "failed")).Items);

        // someone with no role in the project does not see that it has jobs at all
        Assert.Equal(HttpStatusCode.NotFound, (await Assert.ThrowsAsync<AlignmentApiException>(() => client.JobAsync("a-stranger", asked.Id))).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await Assert.ThrowsAsync<AlignmentApiException>(() => client.JobsAsync("a-stranger", project))).Status);
        Assert.DoesNotContain((await client.JobsAsync("a-stranger")).Items, j => j.Project == project);
    }

    [ApiFact]
    public async Task What_is_wrong_with_a_request_is_said_at_once_and_what_goes_wrong_in_the_run_is_the_jobs_error()
    {
        var (project, export) = await ProjectAsync(reviewer: "rosa", operatorLogin: "olga");
        var client = fixture.Client();
        async Task<AlignmentApiException> Refused(string login, JobRequest request) => await Assert.ThrowsAsync<AlignmentApiException>(() => client.AskAsync(login, request));

        var unknown = await Refused("olga", new JobRequest("make-tea", project, null));
        Assert.Equal(HttpStatusCode.BadRequest, unknown.Status);
        Assert.Contains("write-output", unknown.Message);

        Assert.Contains("\"export\"", (await Refused("olga", new JobRequest("write-output", project, Args(new { folder = "x" })))).Message);
        Assert.Contains("whole number", (await Refused("olga", new JobRequest("write-output", project, Args(new { export, folder = "x", limit = "ten" })))).Message);
        Assert.Contains("not an argument", (await Refused("olga", new JobRequest("write-output", project, Args(new { export, folder = "x", colour = "red" })))).Message);
        Assert.Contains("say which", (await Refused("olga", new JobRequest("write-output", null, Args(new { export, folder = "x" })))).Message);

        // a reviewer may not ask for it; a stranger is told there is no such project
        Assert.Equal(HttpStatusCode.Forbidden, (await Refused("rosa", new JobRequest("write-output", project, Args(new { export, folder = "x" })))).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await Refused("a-stranger", new JobRequest("write-output", project, Args(new { export, folder = "x" })))).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await Refused("olga", new JobRequest("write-output", "no-such-project", Args(new { export, folder = "x" })))).Status);

        // a name that would climb out of the back end's folders, an export that is not there, a part that cannot be kept: the job fails, saying why
        foreach (var (arguments, says) in new (object, string)[]
        {
            (new { export = "../" + export, folder = "x" }, "not a name below"),
            (new { export, folder = "../x" }, "letters, digits"),
            (new { export = "not-there.xml", folder = "x" }, "No export file"),
            (new { export, folder = "x", limit = 1, keep = true }, "cannot be kept"),
        })
        {
            var job = await fixture.EndedAsync(client, "olga", (await client.AskAsync("olga", new JobRequest("write-output", project, Args(arguments)))).Id);
            Assert.Equal("failed", job.State);
            Assert.Contains(says, job.Error);
        }
        Assert.False(Directory.Exists(Path.Combine(fixture.Root, "x")));
    }

    [ApiFact]
    public async Task A_job_is_stopped_by_the_one_who_asked_or_one_who_could_have_and_a_projects_writes_run_one_at_a_time()
    {
        var (project, _) = await ProjectAsync(reviewer: "rosa", operatorLogin: "olga");
        var client = fixture.Client();
        var first = await client.AskAsync("olga", new JobRequest("test-write", project, null));
        var second = await client.AskAsync("olga", new JobRequest("test-write", project, null));

        // the first is taken; the second waits behind it
        var until = DateTime.UtcNow.AddSeconds(30);
        while ((await client.JobAsync("olga", first.Id)).Lines < 2 && DateTime.UtcNow < until) await Task.Delay(100);
        var running = await client.JobAsync("olga", first.Id);
        Assert.Equal("running", running.State);
        Assert.Equal("waiting", running.Step);
        Assert.Equal("waiting", (await client.JobAsync("olga", second.Id)).State);
        var state = await client.StateAsync();
        Assert.True(state.Jobs.Running >= 1 && state.Jobs.Waiting >= 1);

        // a reviewer who did not ask for it may not stop it
        Assert.Equal(HttpStatusCode.Forbidden, (await Assert.ThrowsAsync<AlignmentApiException>(() => client.StopAsync("rosa", second.Id))).Status);

        // a waiting job is stopped at once; a running one within a moment
        Assert.Equal("stopped", (await client.StopAsync("olga", second.Id)).State);
        var asked = await client.StopAsync("owner", first.Id);
        Assert.True(asked.StopAsked || asked.State == "stopped");
        var stopped = await fixture.EndedAsync(client, "olga", first.Id);
        Assert.Equal("stopped", stopped.State);
        Assert.False(stopped.StopAsked);
        Assert.Contains("Stopped as asked", stopped.Error);

        // there is nothing left to stop
        Assert.Equal(HttpStatusCode.Conflict, (await Assert.ThrowsAsync<AlignmentApiException>(() => client.StopAsync("olga", first.Id))).Status);
    }

    [ApiFact]
    public async Task A_job_left_running_by_a_back_end_that_is_gone_is_marked_interrupted()
    {
        var (project, _) = await ProjectAsync();
        // as a back end that died would leave it: asked for and taken, never ended (made directly in the store, in the past, so the runner here does not take it)
        var db = fixture.Factory.Services.GetRequiredService<LinkedArtNet.Alignment.Store.PostgresAlignmentStore>().DataSource;
        var id = "jtest" + Guid.NewGuid().ToString("N")[..8];
        await using (var cmd = db.CreateCommand("insert into jobs (id, kind, dataset, asked_by, state, started_at) values (@id, 'write-output', @d, 'owner', 'running', now())"))
        {
            cmd.Parameters.AddWithValue("id", id); cmd.Parameters.AddWithValue("d", project);
            await cmd.ExecuteNonQueryAsync();
        }
        Assert.True(await fixture.Jobs.InterruptRunningAsync() >= 0); // what a back end does when it starts (another test's job may be running here: it is asked of this one below only)
        var job = await fixture.Client().JobAsync("owner", id);
        Assert.Equal("interrupted", job.State);
        Assert.NotNull(job.EndedAt);
        Assert.Contains("back end stopped", job.Error);
    }

    [ApiFact]
    public async Task The_api_describes_itself_and_the_description_kept_with_the_documentation_is_the_one_served()
    {
        using var http = fixture.Factory.CreateClient();
        var served = await http.GetStringAsync("/v1/openapi.json");
        using var document = JsonDocument.Parse(served);
        var paths = document.RootElement.GetProperty("paths");
        foreach (var path in new[] { "/v1/state", "/v1/projects", "/v1/job-kinds", "/v1/jobs", "/v1/jobs/{id}", "/v1/jobs/{id}/lines", "/v1/jobs/{id}/stop" })
            Assert.True(paths.TryGetProperty(path, out _), path);
        // every operation says what it is for
        foreach (var path in paths.EnumerateObject())
            foreach (var operation in path.Value.EnumerateObject())
            {
                Assert.False(string.IsNullOrWhiteSpace(operation.Value.GetProperty("summary").GetString()), $"{operation.Name} {path.Name}");
                Assert.False(string.IsNullOrWhiteSpace(operation.Value.GetProperty("description").GetString()), $"{operation.Name} {path.Name}");
            }

        // the copy the documentation site is built from (api-docs/public/openapi/v1.json) is this document: run the tests with
        // UPDATE_OPENAPI=1 to write it again after the API changes, and commit it with the change
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "linked-art-net.slnx"))) root = root.Parent;
        Assert.NotNull(root);
        var kept = Path.Combine(root.FullName, "api-docs", "public", "openapi", "v1.json");
        // A description taken from a documentation comment of several lines carries the line endings of the SOURCE FILE as it was
        // checked out: "\r\n" on Windows, "\n" on the build server. Inside a JSON string those are the written escapes, which
        // ReplaceLineEndings does not see, so the copy made on Windows never equalled what Linux serves (CI failed on this from
        // 2026-12-11 to 2026-12-23). Both are brought to "\n" here, in the copy and in what is compared.
        static string Same(string json) => json.ReplaceLineEndings("\n").Replace("\\r\\n", "\\n");
        var pretty = Same(JsonSerializer.Serialize(document.RootElement, new JsonSerializerOptions { WriteIndented = true })) + "\n";
        if (Environment.GetEnvironmentVariable("UPDATE_OPENAPI") == "1")
        {
            Directory.CreateDirectory(Path.GetDirectoryName(kept)!);
            File.WriteAllText(kept, pretty);
        }
        Assert.True(File.Exists(kept), "api-docs/public/openapi/v1.json is missing: run the tests once with UPDATE_OPENAPI=1");
        Assert.True(pretty == Same(File.ReadAllText(kept)), "The API has changed and api-docs/public/openapi/v1.json has not: run the tests with UPDATE_OPENAPI=1, read the difference, and commit it with the documentation's pages.");
    }
}
