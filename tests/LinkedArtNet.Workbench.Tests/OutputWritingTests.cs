using System.Net;
using System.Text.RegularExpressions;
using LinkedArtNet.Alignment;
using LinkedArtNet.Alignment.Import;
using LinkedArtNet.Alignment.Output;
using LinkedArtNet.Alignment.Store;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LinkedArtNet.Workbench.Tests;

/// <summary>
/// The output from the workbench alone (the owner, 2026-12-23): the profile a build drafted is read as a table, its undecided
/// rows are decided on the page, and "Write the output" starts the job, shows it, and then shows the folder it wrote.
/// </summary>
[Collection("workbench")]
public class OutputWritingTests(WorkbenchFixture wb)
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

    [WorkbenchFact]
    public async Task The_profile_is_decided_on_its_page_and_the_output_written_from_the_output_page()
    {
        var ds = "wb" + IdMinter.Generate(6);
        var owner = await wb.SignedInAsync("owner");
        var created = await WorkbenchFixture.PostFormAsync(owner, "/", "/", new() { ["dataset"] = ds, ["name"] = "Output test", ["identifierBase"] = "https://data.example.org/" + ds + "/", ["description"] = "a test project" });
        Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
        var store = wb.Backend.Services.GetRequiredService<IAlignmentStore>();
        var project = (await store.GetProjectAsync(ds))!;
        await store.UpsertProjectAsync(project with { ManifestJson = MarcKnowledge.Manifest().ToJson() });

        // no profile yet: both pages say so, and there is no button
        Assert.Contains("no output profile yet", await owner.GetStringAsync($"/p/{ds}/output-profile"));
        var nothing = await owner.GetStringAsync($"/p/{ds}/output");
        Assert.Contains("Nothing has been written yet", nothing);
        Assert.DoesNotContain("Write the output</button>", nothing);

        // a profile whose export is not in the back end's folder: said, with no button
        var exports = wb.Backend.Services.GetRequiredService<IConfiguration>()["Api:Folders:Exports"]!;
        Directory.CreateDirectory(exports);
        var name = ds + "-records.xml";
        var elsewhere = Path.Combine(Path.GetTempPath(), name);
        File.WriteAllText(elsewhere, Records);
        try
        {
            await OutputRuns.DraftForProjectAsync(store, ds, elsewhere, "library", name);
            var missing = await owner.GetStringAsync($"/p/{ds}/output");
            Assert.Contains("holds no file named", missing);
            Assert.DoesNotContain("Write the output</button>", missing);
            File.Copy(elsewhere, Path.Combine(exports, name));
        }
        finally { File.Delete(elsewhere); }

        // the table: the undecided row with its plain name and a choice; the output page counts it and offers the writing
        var table = await owner.GetStringAsync($"/p/{ds}/output-profile");
        Assert.Contains("Not decided yet (", table);
        Assert.Contains("statement of responsibility", table);
        var waiting = await owner.GetStringAsync($"/p/{ds}/output");
        Assert.Matches("of the \\d+ fields ha(s|ve) not been decided", waiting);
        Assert.Contains("Write the output</button>", waiting);
        // what still waits for a person is said beside the button: here nothing (the checks may still be being counted)
        Assert.Matches("Nothing waits at the desk, and the checks list nothing|the checks, which are still being counted", waiting);

        // decide every undecided row the page offers: left out with no reason is refused and nothing saved; with one, saved
        var slots = Regex.Matches(table, "name=\"rows\\[(\\d+)\\]\\.Index\" value=\"(\\d+)\"").Select(m => (Slot: m.Groups[1].Value, Index: m.Groups[2].Value)).ToList();
        Assert.NotEmpty(slots);
        Dictionary<string, string> Form(string? reason)
        {
            var form = new Dictionary<string, string>();
            foreach (var (slot, index) in slots)
            {
                string Hidden(string field) => WebUtility.HtmlDecode(Regex.Match(table, $"name=\"rows\\[{slot}\\]\\.{field}\" value=\"([^\"]*)\"").Groups[1].Value);
                form[$"rows[{slot}].Index"] = index; form[$"rows[{slot}].Field"] = Hidden("Field"); form[$"rows[{slot}].Code"] = Hidden("Code"); form[$"rows[{slot}].Was"] = Hidden("Was");
                form[$"rows[{slot}].As"] = "nothing"; form[$"rows[{slot}].On"] = "work";
                if (reason is not null) form[$"rows[{slot}].Reason"] = reason;
            }
            return form;
        }
        var refused = await WorkbenchFixture.PostFormAsync(owner, $"/p/{ds}/output-profile", $"/p/{ds}/output-profile", Form(null));
        Assert.Equal(HttpStatusCode.OK, refused.StatusCode);
        Assert.Contains("Nothing was saved", await refused.Content.ReadAsStringAsync());
        var saved = await WorkbenchFixture.PostFormAsync(owner, $"/p/{ds}/output-profile", $"/p/{ds}/output-profile", Form("not wanted in this test"));
        Assert.Equal(HttpStatusCode.Redirect, saved.StatusCode);
        var decided = await owner.GetStringAsync($"/p/{ds}/output-profile");
        Assert.Contains("Not decided yet (0)", decided);
        Assert.Contains("not wanted in this test", decided);

        // the writing: started from the page, shown while it goes, and then the folder it wrote
        // a name waits at the desk: the page says so before the button, with a link, and still offers the writing
        await store.DecideAsync((await store.CollectAsync(ds, "names", "Somebody, Waiting")).Id, null, DecisionMethod.Queued, "{}");
        var ready = await owner.GetStringAsync($"/p/{ds}/output");
        Assert.Contains("Every field is decided", ready);
        Assert.Contains("Still waiting for a person", ready);
        Assert.Matches($"<a href=\"/p/{ds}/review\">1 name at the desk</a>", ready);
        Assert.Contains("Write the output</button>", ready);
        var asked = await WorkbenchFixture.PostFormAsync(owner, $"/p/{ds}/output?handler=Write", $"/p/{ds}/output", []);
        Assert.Equal(HttpStatusCode.Redirect, asked.StatusCode);
        var page = "";
        for (var until = DateTime.UtcNow.AddSeconds(90); DateTime.UtcNow < until; await Task.Delay(500))
        {
            page = await owner.GetStringAsync($"/p/{ds}/output");
            if (!page.Contains("The output is being written")) break;
            Assert.DoesNotContain("Write the output</button>", page); // one writing at a time: the writing shows instead of the button
        }
        Assert.Contains("The last writing ended", page);
        var folder = Regex.Match(page, $"href=\"/p/{ds}/output/(\\d{{4}}-\\d\\d-\\d\\d-\\d{{6}})\"").Groups[1].Value;
        Assert.NotEqual("", folder);
        Assert.True(Directory.Exists(Path.Combine(wb.Backend.Services.GetRequiredService<IConfiguration>()["Api:Folders:Output"]!, ds, folder)));
        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync($"/p/{ds}/output/{folder}")).StatusCode);
    }
}
