using System.Net;
using System.Text;
using System.Text.Json;
using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Alignment.Jobs;
using LinkedArtNet.Alignment.Reconciliation;
using Microsoft.Extensions.DependencyInjection;

namespace LinkedArtNet.Alignment.Api.Tests;

/// <summary>
/// A FILE THAT IS NEITHER MARC NOR EAD, READ AS A PERSON CONFIRMS (the owner, 2026-12-24): described and tried while it
/// waits, refused without a reading and with one that cannot stand, added to a built MARC project as a source of its own
/// with nothing decided touched, written to the output from the table drafted by its reading, its reading changed, and a
/// project started from such a file alone.
/// </summary>
[Collection("api")]
public class SourceReadingApiTests(ApiFixture fixture)
{
    private const string Photographs = "Number,Title,Date,Photographer,Sitters,Place,Subject,Notes\r\n" +
        "P1,\"Harvest, \"\"the last load\"\"\",1934,\"Fenn, Ada\",\"Brook, Tom; Alder, Mary\",Bath,Harvesting,\"Two lines\r\nof note\"\r\n" +
        "P2,Market day,c. 1936,\"Fenn, Ada\",,\"Wells, Somerset\",Markets; Horses,\r\n" +
        ",No number here,1937,,,,,\r\n" +
        "P1,A second P1,1938,,,,,\r\n" +
        "P3,Undated,no date,\"Brook, Tom\",\"Combe, Ruth\",Bath,,\r\n";

    private static readonly ReadingChoices Reading = new(
    [
        new("Number", "number"), new("Title", "title"), new("Date", "date"), new("Photographer", "person", "surname-first"),
        new("Sitters", "person", "surname-first", ";"), new("Place", "place"), new("Subject", "subject", null, ";"), new("Notes", "note"),
    ]);

    private static string Marc(params (string Id, string Author)[] records) =>
        "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<collection xmlns=\"http://www.loc.gov/MARC21/slim\">\n" + string.Concat(records.Select(r => $"""
              <record>
                <leader>00000nam a2200000 a 4500</leader>
                <controlfield tag="001">{r.Id}</controlfield>
                <datafield tag="100" ind1="1" ind2=" "><subfield code="a">{r.Author}</subfield></datafield>
                <datafield tag="245" ind1="1" ind2="0"><subfield code="a">A book numbered {r.Id} /</subfield><subfield code="c">by {r.Author}.</subfield></datafield>
              </record>

            """)) + "</collection>\n";

    private static string Key() => "rdg-" + Guid.NewGuid().ToString("N")[..10];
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
    public async Task A_MARC_project_gains_a_delimited_source_by_a_confirmed_reading()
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
            var built = await fixture.EndedAsync(api, lena, (await api.AskAsync(lena, new JobRequest("build-project", key, Asked(new { export = started.Export, from = "reconcile" })))).Id, 120);
            Assert.True(built.Result!.Value.GetProperty("completed").GetBoolean());
            var decisions = await DecisionsAsync(key);
            Assert.NotEmpty(decisions);

            // THE FILE WAITS, and says what it is
            var sent = await api.SendIncomingAsync(lena, "photographs.csv", Bytes(Photographs), key);
            Assert.Equal(("photographs.csv", false, "delimited"), (sent.Name, sent.Marc, sent.Format));
            Assert.Equal("delimited", (await api.ProjectExportsAsync(lena, key)).Waiting.Single().Format);

            // WITHOUT A READING it is refused, and the refusal points to where one is made; a dry run refuses only what needs no reading
            var unread = await RefusedAsync(() => api.AddExportAsync(lena, key, "photographs", null, ["photographs.csv"], null));
            Assert.Equal(HttpStatusCode.BadRequest, unread.Status);
            Assert.Contains("How is this file read?", unread.Message);
            Assert.Contains("/v1/incoming/reading", unread.Message);
            Assert.Null(await api.AddExportAsync(lena, key, "photographs", null, ["photographs.csv"], null, dryRun: true));
            // never as more of a system read another way, nor sent in the request's body, where no reading could have been made of it
            Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.AddExportAsync(lena, key, "library", null, ["photographs.csv"], null, false, default, Reading))).Status);
            Assert.Contains("How is this file read?", (await RefusedAsync(() => api.AddExportAsync(lena, key, "slides", "slides.csv", null, Bytes(Photographs)))).Message);

            // DESCRIBED: its columns counted, with samples, and what is offered to start from (here a guess from two names)
            var described = await api.IncomingReadingAsync(lena, "photographs.csv", "photographs", key);
            Assert.Equal(("photographs", "delimited", 5, 8, "guess", false), (described.System, described.Format, described.Records, described.Fields.Count, described.Preset, described.Saved));
            Assert.Equal([("Title", "title"), ("Date", "date")], described.Choices.Select(c => (c.Field, c.Is)));
            var sitters = described.Fields.Single(f => f.Name == "Sitters");
            Assert.Equal((2, 2), (sitters.Records, sitters.Distinct));
            Assert.Contains("Brook, Tom; Alder, Mary", sitters.Samples);
            Assert.Equal(["number", "title", "date", "person", "body", "place", "subject", "genre", "note"], described.Kinds.Select(k => k.Is));
            // somebody else has no such file; a file that is MARC is not described this way
            Assert.Equal(HttpStatusCode.NotFound, (await RefusedAsync(() => api.IncomingReadingAsync(eve, "photographs.csv", "photographs"))).Status);
            await api.SendIncomingAsync(lena, "more.xml", Bytes(Marc(("b7", "Gnu, Guy"))), key);
            Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.IncomingReadingAsync(lena, "more.xml", "library", key))).Status);

            // TRIED: nothing saved; a reading that cannot stand is refused in words
            var trial = await api.TryIncomingReadingAsync(lena, "photographs.csv", "photographs", key, Reading);
            Assert.Equal((5, 3, 1, 1, 1), (trial.Rows, trial.Records, trial.NoNumber, trial.Repeated, trial.NoYear));
            Assert.Equal(["row 4"], trial.NoNumberExamples);
            Assert.Equal(["P1"], trial.RepeatedExamples);
            Assert.Equal([("person", 4), ("place", 2), ("subject", 3)], trial.Names.Select(n => (n.Kind, n.Distinct)));
            Assert.Equal(["Fenn, Ada", "Brook, Tom", "Alder, Mary"], trial.First[0].Names.Single(n => n.Kind == "person").Values);
            var twoNumbers = await RefusedAsync(() => api.TryIncomingReadingAsync(lena, "photographs.csv", "photographs", key, new([new("Number", "number"), new("Title", "number")])));
            Assert.Equal(HttpStatusCode.BadRequest, twoNumbers.Status);
            Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.AddExportAsync(lena, key, "photographs", null, ["photographs.csv"], null, false, default, new([new("Title", "title")])))).Status);
            Assert.Null(ProjectManifest.FromJson((await fixture.Store.GetProjectAsync(key))!.ManifestJson!).SourceRules);
            Assert.Equal(HttpStatusCode.NotFound, (await RefusedAsync(() => api.SourceReadingAsync(lena, key, "library"))).Status);   // the library is not read this way

            // CONFIRMED: the source's rules and contexts are saved and the file read by them
            var added = (await api.AddExportAsync(lena, key, "photographs", null, ["photographs.csv"], null, false, default, Reading))!;
            Assert.Equal(("photographs", true, $"{key}-photographs.csv"), (added.System, added.NewSystem, added.Export));
            var read = await fixture.EndedAsync(api, lena, added.Job, 120);
            Assert.Equal(("add-export", "done"), (read.Kind, read.State));
            var said = read.Result!.Value;
            Assert.Equal(("source", 3, 1, 9), (said.GetProperty("rules").GetString(), said.GetProperty("records").GetInt32(), said.GetProperty("repeated").GetInt32(), said.GetProperty("stringsMade").GetInt32()));
            var rules = ProjectManifest.FromJson((await fixture.Store.GetProjectAsync(key))!.ManifestJson!);
            var own = rules.RulesOf("photographs")!;
            Assert.Equal(new LinkedArtNet.Alignment.Import.RecordReading("Number", "Title", "Date"), own.Record);
            Assert.Equal(Reading.Fields.Select(c => (c.Field, c.Is, c.Names, c.Separator)), own.Fields!.Select(c => (c.Field, c.Is, c.Names, c.Separator)));
            Assert.Equal(("marc", true), (rules.Contexts["photographsperson"].AgentProfile, rules.Contexts["photographsplace"].Qualified));
            Assert.Contains("photographssubject", rules.Contexts.Keys);
            Assert.Contains("person", rules.Contexts.Keys);                           // MARC's contexts are as they were
            Assert.Null(rules.Record);                                                // and the older slot is not used
            // exactly as the rules are written (the store keeps them as JSON and may order a thing's properties otherwise)
            using (var manifest = JsonDocument.Parse(rules.ToJson()))
            {
                static string Close(JsonElement e) => JsonSerializer.Serialize(e, new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
                var source = manifest.RootElement.GetProperty("sourceRules").GetProperty("photographs");
                Assert.Equal("""{"id":"Number","title":"Title","year":"Date"}""", Close(source.GetProperty("record")));
                Assert.Equal("""{"from":"Sitters","context":"photographsperson","each":false,"roleAtEnd":false,"separator":";"}""", Close(source.GetProperty("readings")[1]));
                Assert.Equal("""{"field":"Sitters","is":"person","names":"surname-first","separator":";"}""", Close(source.GetProperty("fields")[4]));
                Assert.Equal("""{"field":"Number","is":"number"}""", Close(source.GetProperty("fields")[0]));
            }

            // the names are gathered, undecided; nothing decided was touched; the project lists the source as read this way
            var keys = await fixture.Store.StringKeysAsync(key);
            Assert.Equal(4, keys.Keys.Count(k => k.Context == "photographsperson"));
            Assert.Equal(decisions, await DecisionsAsync(key));
            var exports = await api.ProjectExportsAsync(lena, key);
            Assert.Equal([("library", 2), ("photographs", 3)], exports.Systems.Select(s => (s.System, s.Records)));
            Assert.Equal(["photographs"], exports.Read);
            Assert.Equal(["more.xml"], exports.Waiting.Select(f => f.Name));
            var saved = await api.SourceReadingAsync(lena, key, "photographs");
            Assert.Equal((true, "saved", 5), (saved.Saved, saved.Preset, saved.Records));
            Assert.Equal(Reading.Fields, saved.Choices);

            // MATCHING IS OFFERED for the new names, and decides nothing that was decided
            var matched = await fixture.EndedAsync(api, lena, (await api.AskAsync(lena, new JobRequest("match-new", key, Asked(new { })))).Id, 120);
            Assert.Equal("done", matched.State);
            Assert.True(matched.Result!.Value.GetProperty("considered").GetInt32() >= 9);
            var now = await DecisionsAsync(key);
            Assert.All(decisions, d => Assert.Contains(d, now));

            // THE OUTPUT: the table of what each field becomes is drafted with the reading decided, and a row is written with nobody opening it
            var table = await api.OutputProfileAsync(lena, key, "photographs");
            Assert.Equal($"{key}-photographs.csv", table.Export);
            var writing = await fixture.EndedAsync(api, lena, (await api.AskAsync(lena, new JobRequest("write-output", key, Asked(new { export = started.Export, folder = "both", system = "library", use = "full" })))).Id, 120);
            Assert.Equal("done", writing.State);
            var wrote = writing.Result!.Value;
            Assert.Equal(2, wrote.GetProperty("records").GetProperty("written").GetInt32());
            var other = wrote.GetProperty("otherRecords")[0];
            Assert.Equal(("photographs", 5, 3, 2), (other.GetProperty("system").GetString(), other.GetProperty("read").GetInt32(), other.GetProperty("written").GetInt32(), other.GetProperty("leftOut").GetInt32()));
            var work = await api.OutputDocumentAsync(lena, key, "both", "photographs/work/P1");
            var json = work.Json.GetRawText();
            Assert.Contains("Harvest, \\\"the last load\\\"", json);
            Assert.Contains("Two lines", json);
            Assert.True(File.Exists(Path.Combine(fixture.Output, key, "both", "photographs", "object", "P3", "1.json")));
            Assert.True(File.Exists(Path.Combine(fixture.Output, key, "both", "work", "b1.json")));

            // THE READING CHANGED: the source is read again; a name it no longer yields stays, and nothing decided is touched
            Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.ChangeSourceReadingAsync(lena, key, "photographs", new([new("Title", "title")])))).Status);
            await fixture.Store.UpsertUserAsync(eve, null);
            await fixture.Store.SetMembershipAsync(key, eve, ProjectRole.Reviewer);
            Assert.Equal(HttpStatusCode.Forbidden, (await RefusedAsync(() => api.ChangeSourceReadingAsync(eve, key, "photographs", Reading))).Status);
            Assert.True((await api.SourceReadingAsync(eve, key, "photographs")).Saved);   // a reviewer sees how it is read
            var whole = new ReadingChoices([.. Reading.Fields.Where(c => c.Is != "subject").Select(c => c.Field == "Sitters" ? c with { Separator = null } : c)]);
            Assert.Equal(4, (await api.TrySourceReadingAsync(lena, key, "photographs", whole)).Names.Single(n => n.Kind == "person").Distinct);
            var changed = await api.ChangeSourceReadingAsync(lena, key, "photographs", whole);
            Assert.Equal(("photographs", false), (changed.System, changed.NewSystem));
            var again = await fixture.EndedAsync(api, lena, changed.Job, 120);
            Assert.Equal("done", again.State);
            Assert.Equal((3, 1), (again.Result!.Value.GetProperty("records").GetInt32(), again.Result.Value.GetProperty("stringsMade").GetInt32()));   // the two sitters as one name
            Assert.Equal(whole.Fields, (await api.SourceReadingAsync(lena, key, "photographs")).Choices);
            Assert.Equal([("library", 2, 0), ("photographs", 3, 0)], (await fixture.Store.RecordSystemsAsync(key)).Select(s => (s.System, s.Records, s.Gone)));
            keys = await fixture.Store.StringKeysAsync(key);
            Assert.Contains(keys.Keys, k => k.Context == "photographsperson" && k.Normalised == StringKey.Normalise("Alder, Mary"));   // still recorded
            Assert.Empty(await fixture.Store.ExamplesForAsync(keys[("photographsperson", StringKey.Normalise("Alder, Mary"))], 10));  // and in no record now
            Assert.Empty(await fixture.Store.ExamplesForAsync(keys[("photographssubject", StringKey.Normalise("Horses"))], 10));
            Assert.All(now, d => Assert.Contains(d, DecisionsAsync(key).Result));
            // the table follows the reading: the subject column is no longer a field of names
            var after = ProjectManifest.FromJson((await fixture.Store.GetProjectAsync(key))!.ManifestJson!);
            Assert.Null(after.Output["photographs"].Row("Subject")!.As);   // though the project has MARC's kind of name "subject"
            Assert.Contains("photographssubject", after.Contexts.Keys);
        }
        finally { options.NewProjectsBy = by; }
    }

    [ApiFact]
    public async Task A_project_is_started_from_a_delimited_file_alone()
    {
        var api = fixture.Client();
        var options = fixture.Factory.Services.GetRequiredService<ApiOptions>();
        var by = options.NewProjectsBy;
        var key = Key();
        var lena = "lena-" + key;
        try
        {
            options.NewProjectsBy = "anyone";
            // where only MARC will do, it does not stay; otherwise it waits and is listed with its make
            Assert.Equal(HttpStatusCode.BadRequest, (await RefusedAsync(() => api.SendIncomingAsync(lena, "notes.json", Bytes("[{\"a\": 1}]"), marcOnly: true))).Status);
            await api.SendIncomingAsync(lena, "photographs.csv", Bytes(Photographs));
            Assert.Contains((await api.NewProjectOfferAsync(lena)).Files, f => f.Name == "photographs.csv" && f.Format == "delimited");
            var asked = new ProjectFromExport(key, "Photographs", Exports: ["photographs.csv"], Systems: ["photographs"]);

            // without a reading: refused with the pointer, and nothing made; a dry run passes what needs no reading
            var unread = await RefusedAsync(() => api.StartProjectAsync(lena, asked, null));
            Assert.Equal(HttpStatusCode.BadRequest, unread.Status);
            Assert.Contains("How is this file read?", unread.Message);
            Assert.Null(await fixture.Store.GetProjectAsync(key));
            Assert.Null(await api.StartProjectAsync(lena, asked, null, dryRun: true));
            // in the request's body it is refused the same way
            Assert.Contains("How is this file read?", (await RefusedAsync(() => api.StartProjectAsync(lena, new(key, "Photographs", File: "photographs.csv"), Bytes(Photographs)))).Message);
            // described with no project, by whoever may start one
            Assert.Equal(("photographs", 5), ((await api.IncomingReadingAsync(lena, "photographs.csv", "photographs")).System, (await api.IncomingReadingAsync(lena, "photographs.csv", "photographs")).Records));
            Assert.Equal(3, (await api.TryIncomingReadingAsync(lena, "photographs.csv", "photographs", null, Reading)).Records);

            var started = (await api.StartProjectAsync(lena, asked, null, false, default, new ConfirmedReadings(new Dictionary<string, ReadingChoices> { ["photographs"] = Reading })))!;
            Assert.Equal(key, started.Project.Project);
            var job = await fixture.EndedAsync(api, lena, started.Job, 120);
            Assert.Equal("done", job.State);
            Assert.Equal(3, job.Result!.Value.GetProperty("collect").GetProperty("records").GetInt32());
            var rules = ProjectManifest.FromJson((await fixture.Store.GetProjectAsync(key))!.ManifestJson!);
            Assert.NotNull(rules.RulesOf("photographs"));
            Assert.DoesNotContain("person", rules.Contexts.Keys);                     // no MARC in the project: no MARC contexts
            Assert.Equal(["photographsperson", "photographsplace", "photographssubject"], rules.Contexts.Keys.Order(StringComparer.Ordinal));
            Assert.Equal(9, (await fixture.Store.StringKeysAsync(key)).Count);
            var exports = await api.ProjectExportsAsync(lena, key);
            Assert.Equal([("photographs", 3)], exports.Systems.Select(s => (s.System, s.Records)));
            Assert.Equal(["photographs"], exports.Read);
            Assert.Empty(exports.Waiting);

            // written without anyone opening the table
            var writing = await fixture.EndedAsync(api, lena, (await api.AskAsync(lena, new JobRequest("write-output", key, Asked(new { export = started.Export, folder = "first", system = "photographs", use = "full" })))).Id, 120);
            Assert.Equal("done", writing.State);
            Assert.Equal(3, writing.Result!.Value.GetProperty("records").GetProperty("written").GetInt32());
            Assert.Contains("Market day", (await api.OutputDocumentAsync(lena, key, "first", "photographs/work/P2")).Json.GetRawText());
        }
        finally { options.NewProjectsBy = by; }
    }
}
