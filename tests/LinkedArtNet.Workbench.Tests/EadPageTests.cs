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
/// An archive's descriptions as EAD, from the workbench alone: a project of MARC is built, an EAD file is added from
/// Settings as a source of its own, and the project's pages (its front page, the table of what each field becomes, the
/// output and its writing) answer for a project that has such a source.
/// </summary>
[Collection("workbench")]
public class EadPageTests(WorkbenchFixture wb)
{
    private const string Marc = """
        <?xml version="1.0" encoding="UTF-8"?>
        <collection xmlns="http://www.loc.gov/MARC21/slim">
          <record>
            <leader>00000nam a2200000 a 4500</leader>
            <controlfield tag="001">b1</controlfield>
            <datafield tag="100" ind1="1" ind2=" "><subfield code="a">Aardvark, Ann</subfield></datafield>
            <datafield tag="245" ind1="1" ind2="0"><subfield code="a">A book /</subfield><subfield code="c">by Ann Aardvark.</subfield></datafield>
          </record>
        </collection>
        """;

    private const string Ead = """
        <?xml version="1.0" encoding="UTF-8"?>
        <ead>
          <archdesc level="fonds">
            <did><unitid>QP</unitid><unittitle>Papers of Quillfeather, Ottoline</unittitle><origination><persname>Quillfeather, Ottoline, 1868-1941</persname></origination></did>
            <dsc>
              <c01 level="series"><did><unitid>QP/1</unitid><unittitle>Correspondence</unittitle></did>
                <scopecontent><p>Letters from <persname>Zennor Pellow</persname>.</p></scopecontent></c01>
              <c01 level="series"><did><unitid>QP/2</unitid><unittitle>Enquiries</unittitle></did>
                <accessrestrict><p>Closed until 2054.</p></accessrestrict>
                <c02 level="file"><did><unitid>QP/2/1</unitid><unittitle>Letters from readers</unittitle></did></c02></c01>
            </dsc>
          </archdesc>
        </ead>
        """;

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
    public async Task An_archive_is_added_from_settings_and_the_output_pages_answer()
    {
        var options = wb.Backend.Services.GetRequiredService<ApiOptions>();
        var by = options.NewProjectsBy;
        var ds = "ea" + IdMinter.Generate(6).ToLowerInvariant();
        var lena = await wb.SignedInAsync("lena-" + ds);
        var exports = wb.Backend.Services.GetRequiredService<IConfiguration>()["Api:Folders:Exports"]!;
        try
        {
            options.NewProjectsBy = "anyone";
            Assert.Contains("an archive's descriptions as EAD", await lena.GetStringAsync("/projects/new"));
            var started = await SendAsync(lena, "/projects/new", "/projects/new/start", ("name", "A library and its archive", null), ("project", ds, null),
                ("sent-system", "library", null), ("file", Marc, "books.xml"));
            Assert.Equal($"/p/{ds}/build", started.Headers.Location!.OriginalString);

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
            Assert.Contains("The families of names come next", await WhenAsync(h => h.Contains("The project is being built")));
            Assert.Equal(HttpStatusCode.Redirect, (await WorkbenchFixture.PostFormAsync(lena, $"/p/{ds}/build?handler=CarryOn", $"/p/{ds}/build", [])).StatusCode);
            Assert.Contains("The project is built", await WhenAsync(h => h.Contains("The project is being built")));

            // Settings offers an archive's descriptions, and does not join them to the library
            Assert.Contains("an archive's descriptions as EAD", await lena.GetStringAsync($"/p/{ds}/settings"));
            var joined = await SendAsync(lena, $"/p/{ds}/settings", $"/p/{ds}/exports/add", ("system", "library", null), ("new-system", "", null), ("file", Ead, "papers.xml"));
            Assert.Equal($"/p/{ds}/settings#files", joined.Headers.Location!.OriginalString);
            var refused = await lena.GetStringAsync($"/p/{ds}/settings");
            Assert.Contains("No file was added", refused);
            Assert.Contains("of one make", refused);
            Assert.False(File.Exists(Path.Combine(exports, ds + "-papers.xml")));

            // as a source the project does not have yet
            var added = await SendAsync(lena, $"/p/{ds}/settings", $"/p/{ds}/exports/add", ("system", "+", null), ("new-system", "archive", null), ("file", Ead, "papers.xml"));
            Assert.Equal($"/p/{ds}/build", added.Headers.Location!.OriginalString);
            var read = await WhenAsync(h => h.Contains("The files added are being read"));
            Assert.Contains("The files added are read", read);
            Assert.True(File.Exists(Path.Combine(exports, ds + "-papers.xml")));
            var settings = await lena.GetStringAsync($"/p/{ds}/settings");
            Assert.Contains($"<code>{ds}-papers.xml</code>", settings);
            Assert.Contains("more of \"archive\"", settings);

            // the project's pages answer for a project with an archive
            Assert.Equal(HttpStatusCode.OK, (await lena.GetAsync($"/p/{ds}")).StatusCode);
            var table = await lena.GetStringAsync($"/p/{ds}/output-profile");
            Assert.Contains("What each field becomes", table);
            Assert.DoesNotContain("id=\"archive\"", table);
            var archive = await lena.GetStringAsync($"/p/{ds}/output-profile?system=archive");
            Assert.Contains("id=\"archive\"", archive);
            Assert.Contains("has no table of fields", archive);
            Assert.DoesNotContain("Not decided yet", archive);
            var output = await lena.GetStringAsync($"/p/{ds}/output");
            Assert.Contains("Write the output</button>", output);
            Assert.Contains("id=\"archive-written\"", output);

            // the output is written: the library's records, then the archive's descriptions
            Assert.Equal(HttpStatusCode.Redirect, (await WorkbenchFixture.PostFormAsync(lena, $"/p/{ds}/output?handler=Write", $"/p/{ds}/output", [])).StatusCode);
            var written = "";
            for (var until = DateTime.UtcNow.AddSeconds(120); DateTime.UtcNow < until; await Task.Delay(500))
            {
                written = await lena.GetStringAsync($"/p/{ds}/output");
                if (!written.Contains("The output is being written")) break;
            }
            Assert.Contains("The last writing ended at", written);
            Assert.DoesNotContain("did not finish", written);
            // what it holds counts the archive's sets with the rest, and a set's page answers
            var output2 = wb.Backend.Services.GetRequiredService<IConfiguration>()["Api:Folders:Output"]!;
            var set = Directory.EnumerateFiles(Path.Combine(output2, ds), "QP_1.json", SearchOption.AllDirectories).Single();
            var folder = Path.GetFileName(Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(set)!)!)!);
            Assert.Matches(@"set \(\d+\)", written);
            var page = await lena.GetAsync($"/p/{ds}/output/{folder}?id=archive/set/QP_1");
            Assert.Equal(HttpStatusCode.OK, page.StatusCode);
            Assert.Contains("Correspondence", await page.Content.ReadAsStringAsync());
            Assert.True(File.Exists(Path.Combine(output2, ds, folder, "archive", "set", "QP_2_1.json")));

            // DESCRIPTIONS THAT ARE NOT WRITTEN, on the archive's page: no rule yet, and the fields the descriptions have
            var rulesPage = $"/p/{ds}/output-profile?system=archive";
            Assert.Contains("id=\"left-out\"", archive);
            Assert.Contains("id=\"no-rules\"", archive);
            Assert.Contains("Conditions governing access (accessrestrict) · in 1 description", archive);
            Assert.DoesNotContain("Save this rule", archive);
            Assert.DoesNotContain("id=\"left-out\"", table);
            // a rule is shown before it is saved: what it holds for, and what goes with that from beneath
            var rule = new Dictionary<string, string> { ["rule.Field"] = "accessrestrict", ["rule.Test"] = "starts", ["rule.Value"] = "Closed", ["rule.Reason"] = "closed to readers" };
            var tried = await WorkbenchFixture.PostFormAsync(lena, $"/p/{ds}/output-profile?system=archive&handler=Try", rulesPage, new(rule));
            Assert.Equal(HttpStatusCode.OK, tried.StatusCode);
            var trial = await tried.Content.ReadAsStringAsync();
            Assert.Contains("id=\"trial-counts\"", trial);
            Assert.Contains("<strong>1 description</strong>, and <strong>1 more</strong>", trial);
            Assert.Contains("<code>QP/2</code>", trial);
            Assert.Contains("Closed until 2054.", trial);
            Assert.Contains("beneath <code>QP/2</code>, and left out with it", trial);
            Assert.Contains("Save this rule</button>", trial);
            Assert.DoesNotContain("id=\"trial-top\"", trial);
            Assert.Contains("id=\"no-rules\"", await lena.GetStringAsync(rulesPage));   // nothing was saved by looking
            // a rule that would leave the whole archive out says so, and one with no reason is refused in words
            var whole = await (await WorkbenchFixture.PostFormAsync(lena, $"/p/{ds}/output-profile?system=archive&handler=Try", rulesPage,
                new() { ["rule.Field"] = "level", ["rule.Test"] = "is", ["rule.Value"] = "fonds", ["rule.Reason"] = "all of it" })).Content.ReadAsStringAsync();
            Assert.Contains("id=\"trial-top\"", whole);
            var noReason = await (await WorkbenchFixture.PostFormAsync(lena, $"/p/{ds}/output-profile?system=archive&handler=Try", rulesPage,
                new() { ["rule.Field"] = "level", ["rule.Test"] = "is", ["rule.Value"] = "fonds", ["rule.Reason"] = "" })).Content.ReadAsStringAsync();
            Assert.Contains("Nothing was saved.", noReason);
            // saved: the rule is in force with its counts, and the Output page says what the rules leave out
            Assert.Equal(HttpStatusCode.Redirect, (await WorkbenchFixture.PostFormAsync(lena, $"/p/{ds}/output-profile?system=archive&handler=SaveRule", rulesPage, new(rule))).StatusCode);
            var inForce = await lena.GetStringAsync(rulesPage);
            Assert.Contains("The rule is saved: 2 descriptions are left out", inForce);
            Assert.Contains("id=\"rules-in-force\"", inForce);
            Assert.Contains("Conditions governing access (accessrestrict) starts &quot;Closed&quot;", inForce);
            Assert.Contains("closed to readers", inForce);
            Assert.Contains("Remove this rule</button>", inForce);
            var says = await lena.GetStringAsync($"/p/{ds}/output");
            Assert.Contains("id=\"archive-left-out\"", says);
            Assert.Contains("leave 2 of the archive", says);
            // removed: every description is written again
            Assert.Equal(HttpStatusCode.Redirect, (await WorkbenchFixture.PostFormAsync(lena, $"/p/{ds}/output-profile?system=archive&handler=RemoveRule", rulesPage,
                new() { ["index"] = "0", ["removing"] = "accessrestrict starts \"Closed\"" })).StatusCode);
            var gone = await lena.GetStringAsync(rulesPage);
            Assert.Contains("The rule is removed", gone);
            Assert.Contains("id=\"no-rules\"", await lena.GetStringAsync(rulesPage));
            Assert.DoesNotContain("id=\"archive-left-out\"", await lena.GetStringAsync($"/p/{ds}/output"));
        }
        finally { options.NewProjectsBy = by; }
    }
}
