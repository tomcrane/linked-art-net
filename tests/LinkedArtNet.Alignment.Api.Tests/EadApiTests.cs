using System.Net;
using System.Text;
using System.Text.Json;
using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Alignment.Import;
using LinkedArtNet.Alignment.Reconciliation;
using Microsoft.Extensions.DependencyInjection;

namespace LinkedArtNet.Alignment.Api.Tests;

/// <summary>
/// AN ARCHIVE'S DESCRIPTIONS AS EAD, taken as MARC is: added to a built project of MARC as a source of its own, with the
/// contexts and the system's entry brought to the saved rules and nothing decided touched; a project started from an EAD file
/// alone; and what is refused (EAD joined to a system of MARC, files of two makes in one system, XML of another make).
/// </summary>
[Collection("api")]
public class EadApiTests(ApiFixture fixture)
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

    /// <summary>An archive of four descriptions on three levels, naming a creator, an index term and two names in its prose.</summary>
    private const string Ead = """
        <?xml version="1.0" encoding="UTF-8"?>
        <!DOCTYPE ead PUBLIC "+//ISBN 1-931666-00-8//DTD ead.dtd (Encoded Archival Description (EAD) Version 2002)//EN" "ead.dtd">
        <ead>
          <eadheader><eadid>papers</eadid></eadheader>
          <archdesc level="fonds">
            <did>
              <unitid>QP</unitid><unittitle>Papers of Quillfeather, Ottoline</unittitle><unitdate normal="1890/1930">1890-1930</unitdate>
              <origination><persname>Quillfeather, Ottoline, 1868-1941</persname></origination>
            </did>
            <scopecontent><p>Letters and notebooks.</p></scopecontent>
            <controlaccess><geogname>Wibblesham (England)</geogname></controlaccess>
            <dsc>
              <c01 level="series">
                <did><unitid>QP/1</unitid><unittitle>Correspondence</unittitle></did>
                <scopecontent><p>Letters from <persname>Zennor Pellow</persname> and from the <corpname>Wibblesham Sketching Club</corpname>.</p></scopecontent>
                <c02 level="file"><did><unittitle>Letters, 1901</unittitle></did></c02>
              </c01>
              <c01 level="series"><did><unitid>QP/2</unitid><unittitle>Notebooks</unittitle></did></c01>
            </dsc>
          </archdesc>
        </ead>
        """;

    private static string Key() => "ead-" + Guid.NewGuid().ToString("N")[..10];
    private static MemoryStream Bytes(string text) => new(Encoding.UTF8.GetBytes(text));
    private static async Task<AlignmentApiException> RefusedAsync(Func<Task> call) => await Assert.ThrowsAsync<AlignmentApiException>(call);
    private static JsonElement Asked(object arguments) => JsonSerializer.SerializeToElement(arguments);

    private async Task<List<string>> DecisionsAsync(string key)
    {
        var found = new List<string>();
        foreach (var ((context, text), id) in await fixture.Store.StringKeysAsync(key))
            if (await fixture.Store.DecisionForAsync(id) is { } d) found.Add($"{context}|{text}|{d.EntityId}|{d.Method}");
        return [.. found.Order(StringComparer.Ordinal)];
    }

    [ApiFact]
    public async Task A_project_of_marc_gains_an_archive_as_a_source_of_its_own()
    {
        var api = fixture.Client();
        var options = fixture.Factory.Services.GetRequiredService<ApiOptions>();
        var by = options.NewProjectsBy;
        var key = Key();
        var lena = "lena-" + key;
        try
        {
            options.NewProjectsBy = "anyone";
            var started = (await api.StartProjectAsync(lena, new(key, "A library", File: "books.xml"), Bytes(Marc(("b1", "Aardvark, Ann"), ("b2", "Badger, Bob")))))!;
            Assert.Equal("families", (await fixture.EndedAsync(api, lena, started.Job, 120)).Result!.Value.GetProperty("waitingFor").GetString());
            var built = await fixture.EndedAsync(api, lena, (await api.AskAsync(lena, new JobRequest("build-project", key, Asked(new { export = started.Export, from = "reconcile" })))).Id, 120);
            Assert.True(built.Result!.Value.GetProperty("completed").GetBoolean());
            var before = await fixture.Store.CountsAsync(key);
            Assert.True(before.Decided > 0);
            var decisions = await DecisionsAsync(key);
            var rulesBefore = ProjectManifest.FromJson((await fixture.Store.GetProjectAsync(key))!.ManifestJson!);
            Assert.DoesNotContain("archperson", rulesBefore.Contexts.Keys);

            // the file waits, and is said to be an archive's descriptions
            var waiting = await api.SendIncomingAsync(lena, "papers.xml", Bytes(Ead), key);
            Assert.Equal(("papers.xml", false, "ead"), (waiting.Name, waiting.Marc, waiting.Format));
            await api.SendIncomingAsync(lena, "notes.xml", Bytes("<notes><note>no catalogue</note></notes>"), key);
            Assert.Equal([("notes.xml", null), ("papers.xml", "ead")], (await api.ProjectExportsAsync(lena, key)).Waiting.Select(f => (f.Name, f.Format)).Order());

            // an archive's descriptions do not join a system of MARC; XML of another make is still read by no rules
            var joined = await RefusedAsync(() => api.AddExportAsync(lena, key, "library", null, ["papers.xml"], null, dryRun: true));
            Assert.Equal(HttpStatusCode.BadRequest, joined.Status);
            Assert.Contains("of one make", joined.Message);
            Assert.Contains("of one make", (await RefusedAsync(() => api.AddExportAsync(lena, key, "library", "sent.xml", null, Bytes(Ead)))).Message);
            var other = await RefusedAsync(() => api.AddExportAsync(lena, key, "notes", null, ["notes.xml"], null));
            Assert.Equal(HttpStatusCode.BadRequest, other.Status);
            Assert.Contains("rules", other.Message);
            Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.AddExportAsync(lena, key, "archive", null, ["papers.xml", "notes.xml"], null, dryRun: true))).Status);
            Assert.Null(await api.AddExportAsync(lena, key, "archive", null, ["papers.xml"], null, dryRun: true));

            // AS A SOURCE OF ITS OWN: every description a record, the names it tags made, undecided
            var added = (await api.AddExportAsync(lena, key, "archive", null, ["papers.xml"], null))!;
            Assert.Equal(("archive", true, $"{key}-papers.xml"), (added.System, added.NewSystem, added.Export));
            var read = await fixture.EndedAsync(api, lena, added.Job, 120);
            Assert.Equal(("add-export", "done"), (read.Kind, read.State));
            var said = read.Result!.Value;
            Assert.Equal(("ead", 4, 4, 4), (said.GetProperty("rules").GetString(), said.GetProperty("records").GetInt32(), said.GetProperty("recordsAdded").GetInt32(), said.GetProperty("stringsMade").GetInt32()));

            // the saved rules have the archive's contexts and its system, and everything they had
            var rules = ProjectManifest.FromJson((await fixture.Store.GetProjectAsync(key))!.ManifestJson!);
            Assert.All(EadKnowledge.Contexts.Keys, k => Assert.Contains(k, rules.Contexts.Keys));
            Assert.All(rulesBefore.Contexts.Keys, k => Assert.Contains(k, rules.Contexts.Keys));
            Assert.Equal(("Archive catalogue", "Library catalogue"), (rules.Systems["archive"].Name, rules.Systems["library"].Name));
            Assert.Equal(rulesBefore.NotNames, rules.NotNames);
            var keys = (await fixture.Store.StringKeysAsync(key)).Keys;
            Assert.Contains(("archperson", StringKey.Normalise("Quillfeather, Ottoline, 1868-1941")), keys);
            Assert.Contains(("archperson", StringKey.Normalise("Zennor Pellow")), keys);
            Assert.Contains(("archbody", StringKey.Normalise("Wibblesham Sketching Club")), keys);
            Assert.Contains(("archplace", StringKey.Normalise("Wibblesham (England)")), keys);

            // nothing decided was touched, and the standing still answers
            Assert.Equal(decisions, await DecisionsAsync(key));
            Assert.Equal(before.Decided, (await fixture.Store.CountsAsync(key)).Decided);
            var standing = await api.StandingAsync(lena, key);
            Assert.Equal(6, standing.Records);
            Assert.Equal([("archive", 4), ("library", 2)], (await api.ProjectExportsAsync(lena, key)).Systems.Select(s => (s.System, s.Records)));

            // its place in the output: the export's name kept, no table of fields, nothing to decide; the library's profile is the one shown unasked
            var archive = await api.OutputProfileAsync(lena, key, "archive");
            Assert.True(archive is { Saved: true, Archive: true, Undecided: 0, Rows.Count: 0, Records: 4 });
            Assert.Equal($"{key}-papers.xml", archive.Export);
            var shown = await api.OutputProfileAsync(lena, key, null);
            Assert.True(shown is { System: "library", Archive: false });
            Assert.Equal(["archive"], shown.Archives);

            // THE NEW NAMES MATCHED: both systems read again, what was decided stands
            var matched = await fixture.EndedAsync(api, lena, (await api.AskAsync(lena, new JobRequest("match-new", key, Asked(new { })))).Id, 120);
            Assert.Equal("done", matched.State);
            Assert.True(matched.Result!.Value.GetProperty("considered").GetInt32() >= 4);
            Assert.Equal(2, matched.Result.Value.GetProperty("systemsCollectedAgain").GetInt32());
            var now = await DecisionsAsync(key);
            Assert.All(decisions, d => Assert.Contains(d, now));
            Assert.Contains(now, d => d.StartsWith("archperson|", StringComparison.Ordinal));
            Assert.Equal([("archive", 4), ("library", 2)], (await api.ProjectExportsAsync(lena, key)).Systems.Select(s => (s.System, s.Records)));
            Assert.NotNull(await api.StandingAsync(lena, key));

            // more of the archive joins it: EAD to EAD
            var more = (await api.AddExportAsync(lena, key, "archive", "more.xml", null, Bytes(Ead.Replace("QP", "RS").Replace("papers", "more"))))!;
            Assert.Equal(("archive", false, $"{key}-archive.exports"), (more.System, more.NewSystem, more.Export));
            var both = await fixture.EndedAsync(api, lena, more.Job, 120);
            Assert.Equal(("done", 8, 2), (both.State, both.Result!.Value.GetProperty("records").GetInt32(), both.Result.Value.GetProperty("files").GetInt32()));
            // and MARC does not
            Assert.Contains("of one make", (await RefusedAsync(() => api.AddExportAsync(lena, key, "archive", "books2.xml", null, Bytes(Marc(("b7", "Gnu, Guy")))))).Message);
        }
        finally { options.NewProjectsBy = by; }
    }

    [ApiFact]
    public async Task A_project_is_started_from_an_archive_alone()
    {
        var api = fixture.Client();
        var options = fixture.Factory.Services.GetRequiredService<ApiOptions>();
        var by = options.NewProjectsBy;
        var key = Key();
        var lena = "lena-" + key;
        try
        {
            options.NewProjectsBy = "anyone";
            // an archive's descriptions stay where a new project's file is sent; XML of another make does not
            var waiting = await api.SendIncomingAsync(lena, "papers.xml", Bytes(Ead), marcOnly: true);
            Assert.Equal((false, "ead"), (waiting.Marc, waiting.Format));
            Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.SendIncomingAsync(lena, "notes.xml", Bytes("<notes><note>no catalogue</note></notes>"), marcOnly: true))).Status);
            await api.SendIncomingAsync(lena, "books.xml", Bytes(Marc(("b1", "Aardvark, Ann"))), marcOnly: true);
            Assert.Equal([("books.xml", "marc"), ("papers.xml", "ead")], (await api.NewProjectOfferAsync(lena)).Files.Select(f => (f.Name, f.Format!)).Order());

            // the files of one system are of one make; a library and an archive together are two systems
            var mixed = await RefusedAsync(() => api.StartProjectAsync(lena, new(key, "Mixed", Exports: ["books.xml", "papers.xml"]), null, dryRun: true));
            Assert.Equal(HttpStatusCode.BadRequest, mixed.Status);
            Assert.Contains("of one make", mixed.Message);
            Assert.Contains("of one make", (await RefusedAsync(() => api.StartProjectAsync(lena, new(key, "Mixed", File: "sent.xml", Exports: ["books.xml"]), Bytes(Ead)))).Message);
            Assert.Null(await fixture.Store.GetProjectAsync(key));
            Assert.Null(await api.StartProjectAsync(lena, new(key, "Both", Exports: ["books.xml", "papers.xml"], Systems: ["library", "archive"]), null, dryRun: true));

            // THE ARCHIVE ALONE
            var started = (await api.StartProjectAsync(lena, new(key, "An archive", Exports: ["papers.xml"], Systems: ["archive"]), null))!;
            Assert.Equal($"{key}-papers.xml", started.Export);
            var rules = ProjectManifest.FromJson((await fixture.Store.GetProjectAsync(key))!.ManifestJson!);
            Assert.Equal(EadKnowledge.Contexts.Keys.Order(), rules.Contexts.Keys.Order());
            Assert.Equal(["archive"], rules.Systems.Keys);
            Assert.Equal("Archive catalogue", rules.Systems["archive"].Name);

            var first = await fixture.EndedAsync(api, lena, started.Job, 120);
            Assert.Equal(("build-project", "done"), (first.Kind, first.State));
            Assert.Equal("families", first.Result!.Value.GetProperty("waitingFor").GetString());
            var collect = first.Result.Value.GetProperty("collect");
            Assert.Equal(("ead", 4, 4), (collect.GetProperty("rules").GetString(), collect.GetProperty("records").GetInt32(), collect.GetProperty("stringsMade").GetInt32()));
            var built = await fixture.EndedAsync(api, lena, (await api.AskAsync(lena, new JobRequest("build-project", key, Asked(new { export = started.Export, system = "archive", from = "reconcile" })))).Id, 120);
            Assert.Equal("done", built.State);
            Assert.True(built.Result!.Value.GetProperty("completed").GetBoolean());
            Assert.Equal(4, built.Result.Value.GetProperty("collectAgain").GetProperty("records").GetInt32());
            Assert.Equal(4, (await fixture.Store.CountsAsync(key)).SourceStrings);

            // the project's pages have what they ask for
            Assert.Equal(4, (await api.StandingAsync(lena, key)).Records);
            Assert.Equal([("archive", 4, true)], (await api.ProjectExportsAsync(lena, key)).Systems.Select(s => (s.System, s.Records, s.Ready)));
            var profile = await api.OutputProfileAsync(lena, key, null);
            Assert.True(profile is { Saved: true, System: "archive", Archive: true, Undecided: 0, Rows.Count: 0 });
            // its output is its descriptions and the entities they name: no records step
            var writing = await fixture.EndedAsync(api, lena, (await api.AskAsync(lena, new JobRequest("write-output", key, Asked(new { export = started.Export, folder = "try", system = "archive" })))).Id, 120);
            Assert.Equal("done", writing.State);
            var wrote = writing.Result!.Value;
            Assert.Equal(JsonValueKind.Null, wrote.GetProperty("records").ValueKind);
            Assert.Equal((4, 4, 0), (wrote.GetProperty("archive").GetProperty("read").GetInt32(), wrote.GetProperty("archive").GetProperty("sets").GetInt32(), wrote.GetProperty("archive").GetProperty("items").GetInt32()));
            var folder = Path.Combine(fixture.Output, key, "try");
            using var top = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "archive", "set", "QP.json")));
            Assert.Equal("Set", top.RootElement.GetProperty("type").GetString());
            Assert.True(top.RootElement.TryGetProperty("created_by", out _));
            Assert.True(File.Exists(Path.Combine(folder, "archive", "set", "QP_1.json")));
        }
        finally { options.NewProjectsBy = by; }
    }

    [ApiFact]
    public async Task A_library_and_an_archive_are_written_together_and_a_description_links_to_the_record_it_gives_the_number_of()
    {
        var api = fixture.Client();
        var options = fixture.Factory.Services.GetRequiredService<ApiOptions>();
        var by = options.NewProjectsBy;
        var key = Key();
        var lena = "lena-" + key;
        try
        {
            options.NewProjectsBy = "anyone";
            var started = (await api.StartProjectAsync(lena, new(key, "A library", File: "books.xml"), Bytes(Marc(("b1", "Aardvark, Ann"), ("b2", "Badger, Bob")))))!;
            await fixture.EndedAsync(api, lena, started.Job, 120);
            Assert.Equal("done", (await fixture.EndedAsync(api, lena, (await api.AskAsync(lena, new JobRequest("build-project", key, Asked(new { export = started.Export, from = "reconcile" })))).Id, 120)).State);
            var ead = Ead.Replace("<did><unitid>QP/2</unitid><unittitle>Notebooks</unittitle></did>",
                "<did><unitid>QP/2</unitid><unittitle>Notebooks</unittitle></did><relatedmaterial><p>Her copy is in the library: <bibref><title>A book</title> <num type=\"library\">b2</num></bibref>.</p></relatedmaterial><c02 level=\"item\"><did><unitid>QP/2/1</unitid><unittitle>A notebook</unittitle><unitdate normal=\"1903-04\">April 1903</unitdate></did></c02>");
            var added = (await api.AddExportAsync(lena, key, "archive", "papers.xml", null, Bytes(ead)))!;
            Assert.Equal("done", (await fixture.EndedAsync(api, lena, added.Job, 120)).State);
            Assert.Equal("done", (await fixture.EndedAsync(api, lena, (await api.AskAsync(lena, new JobRequest("match-new", key, Asked(new { })))).Id, 120)).State);

            // asked for as the workbench asks: the library's export and system; the archive is written after the records
            var writing = await fixture.EndedAsync(api, lena, (await api.AskAsync(lena, new JobRequest("write-output", key, Asked(new { export = started.Export, folder = "both", system = "library", use = "full" })))).Id, 120);
            Assert.Equal("done", writing.State);
            var wrote = writing.Result!.Value;
            Assert.Equal(2, wrote.GetProperty("records").GetProperty("written").GetInt32());
            Assert.Equal((5, 4, 1), (wrote.GetProperty("archive").GetProperty("read").GetInt32(), wrote.GetProperty("archive").GetProperty("sets").GetInt32(), wrote.GetProperty("archive").GetProperty("items").GetInt32()));

            var folder = Path.Combine(fixture.Output, key, "both");
            var project = (await fixture.Store.GetProjectAsync(key))!;
            string FileOf(string address) => Path.Combine(folder, address[project.IdentifierBase.TrimEnd('/').Length..].Trim('/').Replace('/', Path.DirectorySeparatorChar) + ".json");
            using var notebooks = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "archive", "set", "QP_2.json")));
            var link = Assert.Single(notebooks.RootElement.GetProperty("attributed_by").EnumerateArray()).GetProperty("assigned")[0].GetProperty("id").GetString()!;
            Assert.EndsWith("/b2", link);
            Assert.True(File.Exists(FileOf(link)), link);   // the library's record was written, and is what the link leads to
            using var item = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "archive", "item", "QP_2_1.json")));
            Assert.Equal("HumanMadeObject", item.RootElement.GetProperty("type").GetString());
            Assert.EndsWith("archive/set/QP_2", item.RootElement.GetProperty("member_of")[0].GetProperty("id").GetString());
            // who the top description names as its creator is an entity of the project's with a document of its own
            using var top = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "archive", "set", "QP.json")));
            Assert.True(File.Exists(FileOf(top.RootElement.GetProperty("created_by").GetProperty("carried_out_by")[0].GetProperty("id").GetString()!)));

            // what was written is looked through: the sets and the object are counted with the rest
            Assert.DoesNotContain("NOT written", string.Join("\n", (await api.LinesAsync(lena, writing.Id)).Select(l => l.Text)));
        }
        finally { options.NewProjectsBy = by; }
    }
}
