using System.Net;
using System.Text;
using System.Text.Json;
using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Alignment.Store;
using Microsoft.Extensions.DependencyInjection;

namespace LinkedArtNet.Alignment.Api.Tests;

/// <summary>
/// A project started from an export in one act (the owner, 2026-12-23): the export sent with the request or named where it
/// lies, the project made, the person its first member, the build asked for; and everything that is refused, with nothing
/// left behind.
/// </summary>
[Collection("api")]
public class NewProjectApiTests(ApiFixture fixture)
{
    private const string Records = """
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

    private static string Key() => "new-" + Guid.NewGuid().ToString("N")[..10];
    private static MemoryStream Export(string text = Records) => new(Encoding.UTF8.GetBytes(text));
    private static async Task<AlignmentApiException> RefusedAsync(Func<Task> call) => await Assert.ThrowsAsync<AlignmentApiException>(call);
    private string[] Left(string key) => [.. Directory.EnumerateFiles(fixture.Exports).Select(Path.GetFileName).Where(n => n!.StartsWith(key, StringComparison.Ordinal))!];

    [ApiFact]
    public async Task A_person_starts_a_project_from_an_export_sent_with_the_request()
    {
        var api = fixture.Client();
        var options = fixture.Factory.Services.GetRequiredService<ApiOptions>();
        var (by, largest) = (options.NewProjectsBy, options.LargestUploadMb);
        var key = Key();
        try
        {
            // as a back end is unless it says otherwise: its owners alone
            Assert.False((await api.NewProjectOfferAsync("lena")).May);
            Assert.True((await api.NewProjectOfferAsync("owner")).May);
            Assert.Equal(HttpStatusCode.Forbidden, (await RefusedAsync(() => api.StartProjectAsync("lena", new(key, "Hers", File: "library.xml"), Export()))).Status);
            Assert.Empty(Left(key));

            options.NewProjectsBy = "anyone";
            var offer = await api.NewProjectOfferAsync("lena");
            Assert.True(offer is { May: true, Folder: true });
            Assert.Equal(largest * 1024L * 1024L, offer.LargestUploadBytes);

            // refused without the file, and by a dry run that sends none
            Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.StartProjectAsync("lena", new("Not A Key", "Hers", File: "library.xml"), null, dryRun: true))).Status);
            Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.StartProjectAsync("lena", new(key, " ", File: "library.xml"), null, dryRun: true))).Status);
            Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.StartProjectAsync("lena", new(key, "Hers", Base: "not an address", File: "library.xml"), null, dryRun: true))).Status);
            Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.StartProjectAsync("lena", new(key, "Hers"), null, dryRun: true))).Status);
            Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.StartProjectAsync("lena", new(key, "Hers", File: "a.xml", Export: "b.xml"), null, dryRun: true))).Status);
            Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.StartProjectAsync("lena", new(key, "Hers", Export: "../elsewhere.xml"), null, dryRun: true))).Status);
            Assert.Null(await api.StartProjectAsync("lena", new(key, "Hers", File: "library.xml"), null, dryRun: true));
            Assert.Null(await fixture.Store.GetProjectAsync(key));

            // refused with the file: one that is not MARC, an empty one, one over the limit. Nothing is left of any, and no project
            Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.StartProjectAsync("lena", new(key, "Hers", File: "notes.xml"), Export("<notes><note>not a catalogue</note></notes>")))).Status);
            Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.StartProjectAsync("lena", new(key, "Hers", File: "empty.xml"), Export("")))).Status);
            options.LargestUploadMb = 1;
            var large = new MemoryStream(Encoding.UTF8.GetBytes(Records.Replace("</collection>", new string(' ', 1024 * 1024 + 10) + "</collection>")));
            Assert.Equal(HttpStatusCode.RequestEntityTooLarge, (await RefusedAsync(() => api.StartProjectAsync("lena", new(key, "Hers", File: "large.xml"), large))).Status);
            options.LargestUploadMb = largest;
            Assert.Empty(Left(key));
            Assert.Null(await fixture.Store.GetProjectAsync(key));

            // started: the file whole in the folder under the project's name, the project with MARC's rules, the person its operator, the build asked for
            var started = await api.StartProjectAsync("lena", new(key, "  Her library ", Description: "a test", File: @"C:\somewhere\my library.xml"), Export());
            Assert.NotNull(started);
            Assert.Equal((key, "Her library", "operator", $"https://example.org/{key}/"), (started.Project.Project, started.Project.Name, started.Project.Role, started.Project.Base));
            Assert.Equal(($"{key}-my library.xml", true), (started.Export, started.Sent));
            Assert.Equal([started.Export], Left(key));
            Assert.Equal(Records, File.ReadAllText(Path.Combine(fixture.Exports, started.Export)));
            Assert.Equal("operator", (await api.ProjectAsync("lena", key, figures: false)).Role);
            Assert.Empty((await api.RulesAsync("lena", key, "marc")).Differences!);
            Assert.Equal(HttpStatusCode.NotFound, (await RefusedAsync(() => api.ProjectAsync("mallory", key, figures: false))).Status);

            // the build reads the export, drafts the output profile, and stops for the families: a new project has said nothing of them
            var job = await fixture.EndedAsync(api, "lena", started.Job, 120);
            Assert.Equal(("build-project", "done", "lena"), (job.Kind, job.State, job.AskedBy));
            Assert.Equal("families", job.Result!.Value.GetProperty("waitingFor").GetString());
            Assert.Equal(1, job.Result.Value.GetProperty("collect").GetProperty("records").GetInt32());
            Assert.Equal(started.Export, (await api.OutputProfileAsync("lena", key)).Export);

            // the key is taken now, and the export is that project's
            Assert.Equal(HttpStatusCode.Conflict, (await RefusedAsync(() => api.StartProjectAsync("lena", new(key, "Again", File: "library.xml"), Export()))).Status);
            // the project's export is the project's: it is not offered to her again, and is not a file to start another from
            Assert.Empty((await api.NewProjectOfferAsync("lena")).Files);
            Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.StartProjectAsync("lena", new(Key(), "Another", Export: started.Export), null))).Status);
            Assert.Empty(Directory.EnumerateFiles(Path.Combine(fixture.Exports, "incoming", "lena")));
        }
        finally { options.NewProjectsBy = by; options.LargestUploadMb = largest; }
    }

    private string IncomingOf(string login) => Directory.CreateDirectory(Path.Combine(fixture.Exports, "incoming", NewProjectEndpoints.FolderOf(login))).FullName;

    [ApiFact]
    public async Task A_project_is_started_from_a_file_waiting_in_the_persons_own_incoming_folder()
    {
        var api = fixture.Client();
        var key = Key();
        var name = key + "-waiting.xml";
        var mine = IncomingOf("owner");
        File.WriteAllText(Path.Combine(mine, name), Records);
        File.WriteAllText(Path.Combine(mine, key + "-notes.txt"), "not a catalogue");
        File.WriteAllText(Path.Combine(mine, key + "-half.xml" + NewProjectEndpoints.Arriving), Records);
        // a file in the folder of exports itself is some project's, or nobody's: never offered
        File.WriteAllText(Path.Combine(fixture.Exports, key + "-shared.xml"), Records);

        // offered by name, with whether it reads as MARC; a file still arriving is not
        var offer = await api.NewProjectOfferAsync("owner");
        Assert.Equal("incoming/owner", offer.Incoming);
        var offered = offer.Files.Where(f => f.Name.StartsWith(key, StringComparison.Ordinal)).OrderBy(f => f.Name).ToList();
        Assert.Equal([(key + "-notes.txt", false), (name, true)], offered.Select(f => (f.Name, f.Marc)));
        Assert.Equal(new FileInfo(Path.Combine(mine, name)).Length, offered[1].Bytes);

        Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.StartProjectAsync("owner", new(key, "From the folder", Export: key + "-not-there.xml"), null))).Status);
        Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.StartProjectAsync("owner", new(key, "From the folder", Export: key + "-notes.txt"), null))).Status);
        Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.StartProjectAsync("owner", new(key, "From the folder", Export: key + "-shared.xml"), null))).Status);
        Assert.Null(await fixture.Store.GetProjectAsync(key));
        Assert.True(File.Exists(Path.Combine(mine, name)));

        // taken: moved out of the person's folder to the project's own name, and an owner of the back end owns the project without being made a member
        var started = await api.StartProjectAsync("owner", new(key, "From the folder", Base: $"https://data.example.org/{key}/", Export: name), null);
        Assert.Equal(($"{key}-{name}", false, "owner", $"https://data.example.org/{key}/"), (started!.Export, started.Sent, started.Project.Role, started.Project.Base));
        Assert.False(File.Exists(Path.Combine(mine, name)));
        Assert.Equal(Records, File.ReadAllText(Path.Combine(fixture.Exports, started.Export)));
        Assert.Empty(await fixture.Store.MembershipsAsync(key));
        var job = await fixture.EndedAsync(api, "owner", started.Job, 120);
        Assert.Equal("done", job.State);
        Assert.Equal(started.Export, job.Arguments.GetProperty("export").GetString());
        Assert.DoesNotContain(name, (await api.NewProjectOfferAsync("owner")).Files.Select(f => f.Name));
    }

    [ApiFact]
    public async Task Nobody_lists_or_builds_from_another_persons_file()
    {
        var api = fixture.Client();
        var options = fixture.Factory.Services.GetRequiredService<ApiOptions>();
        var by = options.NewProjectsBy;
        var key = Key();
        var (ada, eve) = ("ada-" + key, "eve-" + key);
        var hers = IncomingOf(ada);
        var name = key + "-adas.xml";
        File.WriteAllText(Path.Combine(hers, name), Records);
        try
        {
            options.NewProjectsBy = "anyone";
            // each is shown their own folder alone, by a name made from their own login
            var adas = await api.NewProjectOfferAsync(ada);
            Assert.Equal("incoming/" + ada, adas.Incoming);
            Assert.Equal([name], adas.Files.Select(f => f.Name));
            var eves = await api.NewProjectOfferAsync(eve);
            Assert.Equal("incoming/" + eve, eves.Incoming);
            Assert.Empty(eves.Files);

            // by its name alone it is not in Eve's folder; by any path to Ada's it is not a name at all
            var full = Path.Combine(hers, name);
            foreach (var reach in new[] { name, $"../{ada}/{name}", $"..\\{ada}\\{name}", $"incoming/{ada}/{name}", $"../incoming/{ada}/{name}", full, full.Replace('\\', '/'), "/" + name, $"{ada}/{name}" })
            {
                var refused = await RefusedAsync(() => api.StartProjectAsync(eve, new(key, "Not hers", Export: reach), null));
                Assert.Equal(HttpStatusCode.BadRequest, refused.Status);
                Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.StartProjectAsync(eve, new(key, "Not hers", Export: reach), null, dryRun: true))).Status);
            }
            // nor does a file she sends, named as a path, land anywhere but under the project's own name
            var sent = await api.StartProjectAsync(eve, new(key, "Eve's own", File: $"../{ada}/{name}"), Export());
            Assert.Equal($"{key}-{name}", sent!.Export);
            Assert.True(File.Exists(Path.Combine(fixture.Exports, sent.Export)));
            Assert.Equal(Records, File.ReadAllText(full)); // Ada's file is as it was, where it was
            Assert.Equal([name], (await api.NewProjectOfferAsync(ada)).Files.Select(f => f.Name));
            await fixture.EndedAsync(api, eve, sent.Job, 120);

            // two logins never share a folder, and none is a way out of "incoming"
            Assert.Equal("tom", NewProjectEndpoints.FolderOf("Tom"));
            Assert.NotEqual(NewProjectEndpoints.FolderOf("a/b"), NewProjectEndpoints.FolderOf("a_b"));
            Assert.NotEqual(NewProjectEndpoints.FolderOf("a~002fb"), NewProjectEndpoints.FolderOf("a/b"));
            foreach (var odd in new[] { "..", ".", "../x", "a/../..", "C:\\x", "", " " })
                Assert.DoesNotContain(NewProjectEndpoints.FolderOf(odd), new[] { "..", ".", "" });
            Assert.All(new[] { "..", "../x", "a\\b", "c:d" }, odd => Assert.Matches("^[a-z0-9._~-]+$", NewProjectEndpoints.FolderOf(odd)));
        }
        finally { options.NewProjectsBy = by; }
    }
}
