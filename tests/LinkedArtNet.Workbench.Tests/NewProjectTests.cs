extern alias backend;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;
using LinkedArtNet.Alignment;
using LinkedArtNet.Alignment.Store;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ApiOptions = backend::LinkedArtNet.Alignment.Api.ApiOptions;

namespace LinkedArtNet.Workbench.Tests;

/// <summary>
/// A project started from the workbench alone (the owner, 2026-12-23): a person who owns nothing sends an export from the
/// "New project" page, follows the build, is stopped for the families, carries on, and has a project built.
/// </summary>
[Collection("workbench")]
public class NewProjectTests(WorkbenchFixture wb)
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

    /// <summary>The form as a browser sends it: the token first, the words, the file last.</summary>
    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, Dictionary<string, string> fields, string? fileName, byte[]? file)
    {
        var page = await client.GetStringAsync("/projects/new");
        var token = Regex.Match(page, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;
        Assert.NotEqual("", token);
        Assert.True(page.IndexOf("__RequestVerificationToken", StringComparison.Ordinal) < page.IndexOf("type=\"file\"", StringComparison.Ordinal), "the token is the form's first part");
        var form = new MultipartFormDataContent { { new StringContent(token), "__RequestVerificationToken" } };
        foreach (var (name, value) in fields) form.Add(new StringContent(value), name);
        var part = new ByteArrayContent(file ?? []);
        part.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        // a browser sends the file's part with an empty name where none was chosen
        if (fileName is null) { part.Headers.ContentDisposition = new ContentDispositionHeaderValue("form-data") { Name = "\"file\"", FileName = "\"\"" }; form.Add(part); }
        else form.Add(part, "file", fileName);
        return await client.PostAsync("/projects/new/start", form);
    }

    [WorkbenchFact]
    public async Task A_person_starts_a_project_from_an_export_and_follows_its_build()
    {
        var options = wb.Backend.Services.GetRequiredService<ApiOptions>();
        var by = options.NewProjectsBy;
        var ds = "np" + IdMinter.Generate(6).ToLowerInvariant();
        var lena = await wb.SignedInAsync("lena-" + ds);
        try
        {
            // on a back end whose owners alone start projects, the page says so and the list offers nothing
            Assert.Contains("You cannot start a project here", await lena.GetStringAsync("/projects/new"));
            Assert.DoesNotContain("href=\"/projects/new\"", await lena.GetStringAsync("/"));

            options.NewProjectsBy = "anyone";
            Assert.Contains("href=\"/projects/new\"", await lena.GetStringAsync("/"));
            var form = await lena.GetStringAsync("/projects/new");
            Assert.Contains("Start the project</button>", form);

            // no file: back to the form, with what was typed kept
            var none = await SendAsync(lena, new() { ["name"] = "A library", ["project"] = ds }, null, null);
            Assert.Equal(HttpStatusCode.Redirect, none.StatusCode);
            Assert.StartsWith("/projects/new?", none.Headers.Location!.OriginalString);
            var again = await lena.GetStringAsync(none.Headers.Location.OriginalString);
            Assert.Contains("Choose the export", again);
            Assert.Contains($"value=\"{ds}\"", again);

            // a file that is not a catalogue: refused in the back end's words, nothing made
            var wrong = await SendAsync(lena, new() { ["name"] = "A library", ["project"] = ds }, "notes.xml", Encoding.UTF8.GetBytes("<notes/>"));
            Assert.Contains("The project was not started", await lena.GetStringAsync(wrong.Headers.Location!.OriginalString));
            Assert.Equal(HttpStatusCode.NotFound, (await lena.GetAsync($"/p/{ds}")).StatusCode);

            // without the form's token nothing is taken
            var bare = new MultipartFormDataContent { { new StringContent("A library"), "name" }, { new StringContent(ds), "project" }, { new ByteArrayContent(Encoding.UTF8.GetBytes(Records)), "file", "library.xml" } };
            Assert.Equal(HttpStatusCode.BadRequest, (await lena.PostAsync("/projects/new/start", bare)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await lena.GetAsync($"/p/{ds}")).StatusCode);

            // started: on to the build's page, the file in the back end's folder, the person a member
            var started = await SendAsync(lena, new() { ["name"] = "A library", ["project"] = ds }, "library.xml", Encoding.UTF8.GetBytes(Records));
            Assert.Equal(HttpStatusCode.Redirect, started.StatusCode);
            Assert.Equal($"/p/{ds}/build", started.Headers.Location!.OriginalString);
            var exports = wb.Backend.Services.GetRequiredService<IConfiguration>()["Api:Folders:Exports"]!;
            Assert.Equal(Records, File.ReadAllText(Path.Combine(exports, ds + "-library.xml")));
            Assert.Contains("A library", await lena.GetStringAsync("/"));

            async Task<string> BuiltAsync()
            {
                var page = "";
                for (var until = DateTime.UtcNow.AddSeconds(120); DateTime.UtcNow < until; await Task.Delay(500))
                {
                    page = await lena.GetStringAsync($"/p/{ds}/build");
                    if (!page.Contains("The project is being built")) break;
                }
                return page;
            }

            // it stops for the families, says why, and the project's front page points back here
            var stopped = await BuiltAsync();
            Assert.Contains("The families of names come next", stopped);
            Assert.Contains("1 records were read", stopped);
            Assert.Contains("Carry on with the build</button>", stopped);
            Assert.Contains("build has stopped for the families", await lena.GetStringAsync($"/p/{ds}"));

            // carried on: from the reconcile to the end
            var on = await WorkbenchFixture.PostFormAsync(lena, $"/p/{ds}/build?handler=CarryOn", $"/p/{ds}/build", []);
            Assert.Equal(HttpStatusCode.Redirect, on.StatusCode);
            var built = await BuiltAsync();
            Assert.Contains("The project is built", built);
            Assert.DoesNotContain("Carry on with the build</button>", built);
            var home = await lena.GetStringAsync($"/p/{ds}");
            Assert.DoesNotContain("href=\"/p/" + ds + "/build\"", home);

            // the output can be written from the workbench: the build left the profile and the export's name
            Assert.Contains("Write the output</button>", await lena.GetStringAsync($"/p/{ds}/output"));
            var store = wb.Backend.Services.GetRequiredService<IAlignmentStore>();
            Assert.Equal(["operator"], (await store.MembershipsAsync(ds)).Select(m => m.Role));
        }
        finally { options.NewProjectsBy = by; }
    }
}
