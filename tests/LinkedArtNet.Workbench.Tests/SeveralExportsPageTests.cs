extern alias backend;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;
using LinkedArtNet.Alignment;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ApiOptions = backend::LinkedArtNet.Alignment.Api.ApiOptions;

namespace LinkedArtNet.Workbench.Tests;

/// <summary>
/// Several exports into one project, from the workbench alone (the owner, 2026-12-23): two files sent in one form, each
/// said to be of a source system; one build; then a file added from Settings as more of a system, read, and its new names
/// matched from the build's page.
/// </summary>
[Collection("workbench")]
public class SeveralExportsPageTests(WorkbenchFixture wb)
{
    private static string Marc(params (string Id, string Author)[] records) =>
        "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<collection xmlns=\"http://www.loc.gov/MARC21/slim\">\n" + string.Concat(records.Select(r => $"""
              <record>
                <leader>00000nam a2200000 a 4500</leader>
                <controlfield tag="001">{r.Id}</controlfield>
                <datafield tag="100" ind1="1" ind2=" "><subfield code="a">{r.Author}</subfield></datafield>
                <datafield tag="245" ind1="1" ind2="0"><subfield code="a">A book numbered {r.Id} /</subfield><subfield code="c">by {r.Author}.</subfield></datafield>
              </record>

            """)) + "</collection>\n";

    /// <summary>A form as a browser sends it, in the form's own order: the token first, then each part as given (a file where it has a file's name).</summary>
    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, string page, string to, params (string Name, string Value, string? FileName)[] parts)
    {
        var html = await client.GetStringAsync(page);
        var token = Regex.Match(html, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;
        Assert.NotEqual("", token);
        var form = new MultipartFormDataContent { { new StringContent(token), "__RequestVerificationToken" } };
        foreach (var (name, value, fileName) in parts)
        {
            if (fileName is null) { form.Add(new StringContent(value), name); continue; }
            var part = new ByteArrayContent(Encoding.UTF8.GetBytes(value));
            part.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            form.Add(part, name, fileName);
        }
        return await client.PostAsync(to, form);
    }

    [WorkbenchFact]
    public async Task Two_files_start_a_project_and_a_third_is_added_from_settings()
    {
        var options = wb.Backend.Services.GetRequiredService<ApiOptions>();
        var by = options.NewProjectsBy;
        var ds = "sx" + IdMinter.Generate(6).ToLowerInvariant();
        var lena = await wb.SignedInAsync("lena-" + ds);
        var exports = wb.Backend.Services.GetRequiredService<IConfiguration>()["Api:Folders:Exports"]!;
        try
        {
            options.NewProjectsBy = "anyone";
            var page = await lena.GetStringAsync("/projects/new");
            Assert.Contains("name=\"file\" multiple", page);
            Assert.Contains("name=\"sent-system\"", page);
            // the system's field stands before its files: the form is read in its order
            Assert.True(page.IndexOf("name=\"sent-system\"", StringComparison.Ordinal) < page.IndexOf("name=\"file\"", StringComparison.Ordinal));

            // one form, two files, each of the system named before it; a bad name for a system is refused in the back end's words and the file waits
            var wrong = await SendAsync(lena, "/projects/new", "/projects/new/start", ("name", "Two sources", null), ("project", ds, null),
                ("sent-system", "Not A Name", null), ("file", Marc(("b1", "Aardvark, Ann")), "one.xml"));
            var said = await lena.GetStringAsync(wrong.Headers.Location!.OriginalString);
            Assert.Contains("The project was not started", said);
            Assert.Equal(HttpStatusCode.NotFound, (await lena.GetAsync($"/p/{ds}")).StatusCode);

            var started = await SendAsync(lena, "/projects/new", "/projects/new/start", ("name", "Two sources", null), ("project", ds, null),
                ("sent-system", "library", null), ("file", Marc(("b1", "Aardvark, Ann"), ("b2", "Badger, Bob")), "one.xml"),
                ("sent-system", "archive", null), ("file", Marc(("a1", "Dormouse, Di")), "papers.xml"));
            Assert.Equal(HttpStatusCode.Redirect, started.StatusCode);
            Assert.Equal($"/p/{ds}/build", started.Headers.Location!.OriginalString);
            Assert.True(File.Exists(Path.Combine(exports, ds + "-one.xml")));
            Assert.True(File.Exists(Path.Combine(exports, ds + "-papers.xml")));

            async Task<string> WhenAsync(Func<string, bool> still)
            {
                var html = "";
                for (var until = DateTime.UtcNow.AddSeconds(120); DateTime.UtcNow < until; await Task.Delay(500))
                {
                    html = await lena.GetStringAsync($"/p/{ds}/build");
                    if (!still(html)) break;
                }
                return html;
            }

            // one build, one stop for the families, with the records of both sources read
            var stopped = await WhenAsync(h => h.Contains("The project is being built"));
            Assert.Contains("The families of names come next", stopped);
            Assert.Contains("3 records were read", stopped);
            Assert.Equal(HttpStatusCode.Redirect, (await WorkbenchFixture.PostFormAsync(lena, $"/p/{ds}/build?handler=CarryOn", $"/p/{ds}/build", [])).StatusCode);
            Assert.Contains("The project is built", await WhenAsync(h => h.Contains("The project is being built")));

            // Settings says what the project is read from, and takes a file
            var settings = await lena.GetStringAsync($"/p/{ds}/settings");
            Assert.Contains("The files the project is read from", settings);
            Assert.Contains($"<code>{ds}-one.xml</code>", settings);
            Assert.Contains($"<code>{ds}-papers.xml</code>", settings);
            Assert.Contains("more of \"library\"", settings);
            Assert.Contains("Add to the project</button>", settings);

            // nothing chosen: said on the page, nothing asked for
            var none = await SendAsync(lena, $"/p/{ds}/settings", $"/p/{ds}/exports/add", ("system", "library", null));
            Assert.Equal($"/p/{ds}/settings#files", none.Headers.Location!.OriginalString);
            Assert.Contains("No file was added", await lena.GetStringAsync($"/p/{ds}/settings"));

            // more of the library: read with its first file, a record of the same number passed over and said
            var added = await SendAsync(lena, $"/p/{ds}/settings", $"/p/{ds}/exports/add", ("system", "library", null), ("new-system", "", null),
                ("file", Marc(("b2", "Badger, Robert"), ("b3", "Crane, Cy")), "two.xml"));
            Assert.Equal($"/p/{ds}/build", added.Headers.Location!.OriginalString);
            var read = await WhenAsync(h => h.Contains("The files added are being read"));
            Assert.Contains("The files added are read", read);
            Assert.Contains("its 2 files", read);
            Assert.Contains("3 records", read);
            Assert.Contains("1 more passed over", read);
            Assert.Contains("Match the new names</button>", read);
            settings = await lena.GetStringAsync($"/p/{ds}/settings");
            Assert.Contains("2 files, read together in this order", settings);

            // the new names matched from the build's page
            Assert.Equal(HttpStatusCode.Redirect, (await WorkbenchFixture.PostFormAsync(lena, $"/p/{ds}/build?handler=MatchNew", $"/p/{ds}/build", [])).StatusCode);
            var matched = await WhenAsync(h => h.Contains("The new names are being matched"));
            Assert.Contains("The new names are matched", matched);
            Assert.DoesNotContain("Match the new names</button>", matched);

            // somebody who only reviews is offered no form
            var store = wb.Backend.Services.GetRequiredService<LinkedArtNet.Alignment.Store.IAlignmentStore>();
            await store.UpsertUserAsync("rev-" + ds, null);
            await store.SetMembershipAsync(ds, "rev-" + ds, ProjectRole.Reviewer);
            var reviewer = await wb.SignedInAsync("rev-" + ds);
            var theirs = await reviewer.GetStringAsync($"/p/{ds}/settings");
            Assert.Contains("The files the project is read from", theirs);
            Assert.DoesNotContain("Add to the project</button>", theirs);
        }
        finally { options.NewProjectsBy = by; }
    }
}
