extern alias backend;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;
using LinkedArtNet.Alignment;
using Microsoft.Extensions.DependencyInjection;
using ApiOptions = backend::LinkedArtNet.Alignment.Api.ApiOptions;

namespace LinkedArtNet.Workbench.Tests;

/// <summary>
/// "How is this file read?" from the workbench alone (the owner, 2026-12-24): a CSV added in Settings as a source the
/// project does not have leads to the page; the reading is tried, then confirmed; the file is read and the project lists the
/// source, with a way back to how it is read. And a project started from a CSV alone goes by the same page.
/// </summary>
[Collection("workbench")]
public class FileReadingPageTests(WorkbenchFixture wb)
{
    private const string Photographs = "Number,Title,Date,Photographer,Sitters,Place,Notes\r\n" +
        "P1,\"Harvest, \"\"the last load\"\"\",1934,\"Fenn, Ada\",\"Brook, Tom; Alder, Mary\",Bath,\"Two lines\r\nof note\"\r\n" +
        "P2,Market day,c. 1936,\"Fenn, Ada\",,\"Wells, Somerset\",\r\n" +
        ",No number here,1937,,,,\r\n" +
        "P1,A second P1,1938,,,,\r\n" +
        "P3,Undated,no date,\"Brook, Tom\",\"Combe, Ruth\",Bath,\r\n";

    private static string Marc(params (string Id, string Author)[] records) =>
        "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<collection xmlns=\"http://www.loc.gov/MARC21/slim\">\n" + string.Concat(records.Select(r => $"""
              <record>
                <leader>00000nam a2200000 a 4500</leader>
                <controlfield tag="001">{r.Id}</controlfield>
                <datafield tag="100" ind1="1" ind2=" "><subfield code="a">{r.Author}</subfield></datafield>
                <datafield tag="245" ind1="1" ind2="0"><subfield code="a">A book numbered {r.Id} /</subfield><subfield code="c">by {r.Author}.</subfield></datafield>
              </record>

            """)) + "</collection>\n";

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

    /// <summary>The page's first form as a person would fill it: each column's choice, by the column's name.</summary>
    /// <param name="recordIs">What a record of the file is said to be; nothing where the person has not said.</param>
    /// <param name="roles">What a column's names are to a record, by the column's name, where the person said.</param>
    private static Dictionary<string, string> Chosen(string page, Dictionary<string, (string Is, string Names, string Sep)> choices, string? recordIs = "image", Dictionary<string, string>? roles = null)
    {
        var fields = new Dictionary<string, string> { ["recordIs"] = recordIs ?? "" };
        foreach (Match m in Regex.Matches(page, "name=\"rows\\[(\\d+)\\]\\.Field\" value=\"([^\"]*)\""))
        {
            var (i, name) = (m.Groups[1].Value, WebUtility.HtmlDecode(m.Groups[2].Value));
            fields[$"rows[{i}].Field"] = name;
            var (kind, names, sep) = choices.GetValueOrDefault(name, ("", "plain", ""));
            fields[$"rows[{i}].Is"] = kind; fields[$"rows[{i}].Names"] = names; fields[$"rows[{i}].Sep"] = sep; fields[$"rows[{i}].Other"] = "";
            fields[$"rows[{i}].Role"] = (roles ?? Roles).GetValueOrDefault(name, "");
        }
        foreach (Match m in Regex.Matches(Regex.Match(page, "<form[^>]*id=\"reading-choices\".*?</form>", RegexOptions.Singleline).Value, "<input type=\"hidden\" name=\"(\\w+)\" value=\"([^\"]*)\""))
            if (m.Groups[1].Value != "__RequestVerificationToken") fields[m.Groups[1].Value] = WebUtility.HtmlDecode(m.Groups[2].Value);
        return fields;
    }

    /// <summary>The second form, as the page carries it: the reading that was shown, and what else it carries.</summary>
    private static Dictionary<string, string> Confirming(string page)
    {
        var form = Regex.Match(page, "<form[^>]*id=\"reading-confirm\".*?</form>", RegexOptions.Singleline).Value;
        Assert.NotEqual("", form);
        return Regex.Matches(form, "<input type=\"hidden\" name=\"(\\w+)\" value=\"([^\"]*)\"").Where(m => m.Groups[1].Value != "__RequestVerificationToken")
            .ToDictionary(m => m.Groups[1].Value, m => WebUtility.HtmlDecode(m.Groups[2].Value));
    }

    private static readonly Dictionary<string, (string Is, string Names, string Sep)> Reading = new()
    {
        ["Number"] = ("number", "plain", ""), ["Title"] = ("title", "plain", ""), ["Date"] = ("date", "plain", ""),
        ["Photographer"] = ("person", "surname-first", ""), ["Sitters"] = ("person", "surname-first", ";"), ["Place"] = ("place", "plain", ""), ["Notes"] = ("note", "plain", ""),
    };

    /// <summary>The rows are photographs: the photographer made each, the sitters and the place are shown in it.</summary>
    private static readonly Dictionary<string, string> Roles = new() { ["Photographer"] = "maker", ["Sitters"] = "shown", ["Place"] = "shown" };

    [WorkbenchFact]
    public async Task A_csv_added_in_settings_is_read_as_confirmed_on_the_page()
    {
        var options = wb.Backend.Services.GetRequiredService<ApiOptions>();
        var by = options.NewProjectsBy;
        var ds = "fr" + IdMinter.Generate(6).ToLowerInvariant();
        var lena = await wb.SignedInAsync("lena-" + ds);
        try
        {
            options.NewProjectsBy = "anyone";
            async Task<string> WhenAsync(string project, Func<string, bool> still)
            {
                var html = "";
                for (var until = DateTime.UtcNow.AddSeconds(120); DateTime.UtcNow < until; await Task.Delay(500))
                {
                    html = await lena.GetStringAsync($"/p/{project}/build");
                    if (!still(html)) break;
                }
                return html;
            }
            var started = await SendAsync(lena, "/projects/new", "/projects/new/start", ("name", "A library", null), ("project", ds, null),
                ("sent-system", "library", null), ("file", Marc(("b1", "Aardvark, Ann"), ("b2", "Badger, Bob")), "one.xml"));
            Assert.Equal($"/p/{ds}/build", started.Headers.Location!.OriginalString);
            Assert.Contains("The families of names come next", await WhenAsync(ds, h => h.Contains("The project is being built")));
            Assert.Equal(HttpStatusCode.Redirect, (await WorkbenchFixture.PostFormAsync(lena, $"/p/{ds}/build?handler=CarryOn", $"/p/{ds}/build", [])).StatusCode);
            Assert.Contains("The project is built", await WhenAsync(ds, h => h.Contains("The project is being built")));

            // Settings says such a file is taken, alone, as a source of its own; as more of the library it is not, and waits
            var settings = await lena.GetStringAsync($"/p/{ds}/settings");
            Assert.Contains("the next page asks you how it is read", settings);
            var more = await SendAsync(lena, $"/p/{ds}/settings", $"/p/{ds}/exports/add", ("system", "library", null), ("new-system", "", null), ("file", Photographs, "slides.csv"));
            Assert.Equal($"/p/{ds}/settings#files", more.Headers.Location!.OriginalString);
            settings = await lena.GetStringAsync($"/p/{ds}/settings");
            Assert.Contains("No file was added", settings);
            Assert.Contains("delimited text: read as you confirm", settings);

            // as a source the project does not have: on to the page, and nothing read yet
            var added = await SendAsync(lena, $"/p/{ds}/settings", $"/p/{ds}/exports/add", ("system", "+", null), ("new-system", "photographs", null), ("file", Photographs, "photographs.csv"));
            Assert.Equal(HttpStatusCode.Redirect, added.StatusCode);
            var address = added.Headers.Location!.OriginalString;
            Assert.Equal($"/p/{ds}/reading?system=photographs&file=photographs.csv", address);
            var page = await lena.GetStringAsync(address);
            Assert.Contains("<h1>How is this file read?</h1>", page);
            Assert.Contains("delimited text with <strong>5</strong> rows and <strong>7</strong> columns", page);
            Assert.Contains("named &quot;photographs&quot;", page);
            Assert.Contains("Brook, Tom; Alder, Mary", page);                 // the file's own values are the samples
            Assert.Contains("id=\"reading-preset\"", page);
            Assert.Contains("<strong>a guess</strong>", page);
            Assert.Contains("Show what this reading gives</button>", page);
            Assert.DoesNotContain("Read the file this way</button>", page);
            Assert.DoesNotContain("photographs", await lena.GetStringAsync($"/p/{ds}/settings").ContinueWith(t => Regex.Match(t.Result, "<table[^>]*id=\"files-systems\".*?</table>", RegexOptions.Singleline).Value));

            // a reading that cannot stand is said on the page; nothing to confirm
            var twice = await WorkbenchFixture.PostFormAsync(lena, $"/p/{ds}/reading?handler=Try", address, Chosen(page, new() { ["Number"] = ("number", "plain", ""), ["Title"] = ("number", "plain", "") }));
            var refused = await twice.Content.ReadAsStringAsync();
            Assert.Contains("id=\"reading-refused\"", refused);
            Assert.DoesNotContain("Read the file this way</button>", refused);

            // WHAT A ROW IS, and what its people and places are to it, are asked and not assumed: the page offers both, and a reading that does not say is refused in words
            Assert.Contains("What is a row of this file?", page);
            Assert.Contains("<option value=\"image\">an image (a photograph, a print, a drawing)</option>", page);
            Assert.Contains("data-for=\"image:person image:body image:place image:subject\">is shown in it</option>", page);
            Assert.Contains("A building, or another named thing, is given as a place or as a subject", page);
            var unsaid = await (await WorkbenchFixture.PostFormAsync(lena, $"/p/{ds}/reading?handler=Try", address, Chosen(page, Reading, recordIs: null))).Content.ReadAsStringAsync();
            Assert.Contains("Say what a record of the file is", unsaid);
            Assert.DoesNotContain("Read the file this way</button>", unsaid);
            var noRole = await (await WorkbenchFixture.PostFormAsync(lena, $"/p/{ds}/reading?handler=Try", address, Chosen(page, Reading, roles: new() { ["Photographer"] = "maker", ["Place"] = "shown" }))).Content.ReadAsStringAsync();
            Assert.Contains("&quot;Sitters&quot;: say what the people in it are to a record: made it, or is shown in it, or is what it is about", noRole);
            Assert.Contains("<option value=\"image\" selected=\"selected\">", noRole);                 // what was said stays said
            Assert.Contains("<option value=\"maker\" selected=\"selected\"", noRole);

            // WHAT ELSE CAN BE SAID of a column: listed under headings, what is said only of some records marked with which; and a
            // column of web addresses is counted by the dry run, with what is no address listed, and nothing asked of any
            Assert.Contains("<optgroup label=\"On the web\">", page);
            Assert.Contains("data-records=\"\">another number of the record (an accession number, an old number)</option>", page);
            Assert.Contains("data-records=\"image object\">what it is made of (materials)</option>", page);
            Assert.Contains("data-records=\"image object\">how it was made (technique)</option>", page);
            Assert.Contains("data-records=\"text\">the language of a text</option>", page);
            Assert.Contains(">where it is kept (a place, a room, a box)</option>", page);
            Assert.Contains(">the collection or series it belongs to</option>", page);
            Assert.Contains(">a web address: a IIIF manifest of it</option>", page);
            Assert.Contains(">a web address: a IIIF image service of it</option>", page);
            Assert.Contains(">a web address: an image file of it</option>", page);
            Assert.Contains(">a web address: a web page about it</option>", page);
            var asPage = new Dictionary<string, (string Is, string Names, string Sep)>(Reading) { ["Notes"] = ("web-page", "plain", ""), ["Title"] = ("other-number", "plain", "") };
            var addresses = await (await WorkbenchFixture.PostFormAsync(lena, $"/p/{ds}/reading?handler=Try", address, Chosen(page, asPage))).Content.ReadAsStringAsync();
            Assert.Contains("id=\"trial-addresses\"", addresses);
            Assert.Contains("<td>a web address: a web page about it</td><td>1</td><td>1</td>", addresses);
            Assert.Contains("data-not-address", addresses);
            Assert.Contains("No address is asked for", addresses);
            Assert.Contains("<option value=\"web-page\" selected=\"selected\"", addresses);
            Assert.Contains("<option value=\"other-number\" selected=\"selected\"", addresses);
            var asText = await (await WorkbenchFixture.PostFormAsync(lena, $"/p/{ds}/reading?handler=Try", address, Chosen(page, new(Reading) { ["Notes"] = ("language", "plain", "") }))).Content.ReadAsStringAsync();
            Assert.Contains("&quot;Notes&quot;: a language is said of a text, and a record of this file is an image", asText);
            Assert.DoesNotContain("id=\"reading-trial\"", asText);

            // THE DRY RUN: what would be read, what would not, the names, the first records, the longest values
            var tried = await WorkbenchFixture.PostFormAsync(lena, $"/p/{ds}/reading?handler=Try", address, Chosen(page, Reading));
            Assert.Equal(HttpStatusCode.OK, tried.StatusCode);
            var trial = await tried.Content.ReadAsStringAsync();
            Assert.Contains("What this reading gives", trial);
            Assert.Contains("<strong>3</strong> of the file's 5 rows would be read", trial);
            Assert.Contains("id=\"trial-no-number\"", trial);
            Assert.Contains("row 4", trial);
            Assert.Contains("id=\"trial-repeated\"", trial);
            Assert.Contains("id=\"trial-no-year\"", trial);
            Assert.Contains("<li style=\"overflow-wrap:anywhere\">Alder, Mary</li>", trial);        // the two sitters, each a name
            Assert.Contains("Sitters (surname first) (several, divided by", trial);
            Assert.Contains("and written as an image (a photograph, a print, a drawing)", trial);
            Assert.Contains("<td>a person</td><td>made it</td>", trial);                                // the names by what they are to a record
            Assert.Contains("<td>a person</td><td>is shown in it</td>", trial);
            Assert.Contains("<span class=\"muted\">a person, is shown in it:</span>", trial);
            Assert.Contains("The longest names", trial);
            Assert.Contains("Read the file this way</button>", trial);
            Assert.Contains("<option value=\"surname-first\" selected=\"selected\">", trial);          // the choices stay as made
            Assert.Equal(1, (await lena.GetStringAsync($"/p/{ds}/settings")).Split("<code>" + ds + "-").Length - 1);   // nothing was added by trying

            // CONFIRMED: read by the reading that was shown
            var read = await WorkbenchFixture.PostFormAsync(lena, $"/p/{ds}/reading?handler=Read", address, Confirming(trial));
            Assert.Equal(HttpStatusCode.Redirect, read.StatusCode);
            Assert.Equal($"/p/{ds}/build", read.Headers.Location!.OriginalString);
            var done = await WhenAsync(ds, h => h.Contains("The files added are being read"));
            Assert.Contains("The files added are read", done);
            Assert.Contains("Match the new names</button>", done);

            // the project lists the source, and leads back to how it is read
            settings = await lena.GetStringAsync($"/p/{ds}/settings");
            Assert.Contains($"<code>{ds}-photographs.csv</code>", settings);
            Assert.Contains($"href=\"/p/{ds}/reading?system=photographs\"", settings);
            var saved = await lena.GetStringAsync($"/p/{ds}/reading?system=photographs");
            Assert.Contains("id=\"reading-saved\"", saved);
            Assert.Contains("<option value=\"number\" selected=\"selected\"", saved);
            Assert.Contains("<option value=\"image\" selected=\"selected\">", saved);                  // the saved reading says what a row is, and what the sitters are to it
            Assert.Contains("<option value=\"shown\" selected=\"selected\"", saved);
            // THE OUTPUT PAGE says the photographs are written too, as what they are, and names each source's undecided fields
            var output = await lena.GetStringAsync($"/p/{ds}/output");
            Assert.Contains("data-other-source=\"photographs\"", output);
            Assert.Contains("each as one object, with what the image shows and what it is about", output);
            Assert.Contains($"href=\"/p/{ds}/output-profile?system=photographs\"", output);
            // changing it says what becomes of decisions already made
            var changing = await (await WorkbenchFixture.PostFormAsync(lena, $"/p/{ds}/reading?handler=Try", $"/p/{ds}/reading?system=photographs", Chosen(saved, Reading))).Content.ReadAsStringAsync();
            Assert.Contains("id=\"reading-change-says\"", changing);
            Assert.Contains("stay recorded, but those names are no longer in this source", changing);
            // the library is not read this way, and the page says so in the back end's words
            Assert.Contains("id=\"reading-none\"", await lena.GetStringAsync($"/p/{ds}/reading?system=library"));

            // somebody who only reviews sees how it is read and is offered no button
            var store = wb.Backend.Services.GetRequiredService<LinkedArtNet.Alignment.Store.IAlignmentStore>();
            await store.UpsertUserAsync("rev-" + ds, null);
            await store.SetMembershipAsync(ds, "rev-" + ds, ProjectRole.Reviewer);
            var reviewer = await wb.SignedInAsync("rev-" + ds);
            var theirs = await reviewer.GetStringAsync($"/p/{ds}/reading?system=photographs");
            Assert.Contains("id=\"reading-saved\"", theirs);
            Assert.DoesNotContain("Show what this reading gives</button>", theirs);

            // A NEW PROJECT FROM A CSV ALONE: the form leads to the same page, and the project is made when the reading is confirmed
            var other = "fq" + IdMinter.Generate(6).ToLowerInvariant();
            Assert.Contains("starts a project alone", await lena.GetStringAsync("/projects/new"));
            var asked = await SendAsync(lena, "/projects/new", "/projects/new/start", ("name", "Photographs", null), ("project", other, null), ("sent-system", "photographs", null), ("file", Photographs, "prints.csv"));
            Assert.Equal(HttpStatusCode.Redirect, asked.StatusCode);
            var newAddress = asked.Headers.Location!.OriginalString;
            Assert.StartsWith("/projects/new/reading?file=prints.csv&system=photographs&project=" + other, newAddress);
            Assert.Equal(HttpStatusCode.NotFound, (await lena.GetAsync($"/p/{other}")).StatusCode);
            var first = await lena.GetStringAsync(newAddress);
            Assert.Contains("to start the project &quot;Photographs&quot;", first);
            var shown = await (await WorkbenchFixture.PostFormAsync(lena, "/projects/new/reading?handler=Try", newAddress, Chosen(first, Reading))).Content.ReadAsStringAsync();
            Assert.Contains("<strong>3</strong> of the file's 5 rows would be read", shown);
            Assert.Equal(HttpStatusCode.NotFound, (await lena.GetAsync($"/p/{other}")).StatusCode);
            var made = await WorkbenchFixture.PostFormAsync(lena, "/projects/new/reading?handler=Read", newAddress, Confirming(shown));
            Assert.Equal($"/p/{other}/build", made.Headers.Location!.OriginalString);
            var built = await WhenAsync(other, h => h.Contains("The project is being built"));
            Assert.Contains("3 records were read", built);
            Assert.Contains($"href=\"/p/{other}/reading?system=photographs\"", await lena.GetStringAsync($"/p/{other}/settings"));
        }
        finally { options.NewProjectsBy = by; }
    }
}
