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
        new("Number", "number"), new("Title", "title"), new("Date", "date"), new("Photographer", "person", "surname-first", Role: "maker"),
        new("Sitters", "person", "surname-first", ";", "maker"), new("Place", "place", Role: "about"), new("Subject", "subject", null, ";", "about"), new("Notes", "note"),
    ], "text");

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
            Assert.Equal(["number", "title", "date", "person", "body", "place", "subject", "genre", "note", "reference", "other-number", "material", "technique", "location", "collection", "language", "iiif-manifest", "iiif-image", "image-file", "web-page"], described.Kinds.Select(k => k.Is));
            Assert.Equal(["person", "body", "place", "subject", "genre", "reference", "material", "technique", "collection", "language", "iiif-manifest", "iiif-image", "image-file", "web-page"], described.Kinds.Where(k => k.Several).Select(k => k.Is));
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
            // WHAT A RECORD IS, and what its people are to it, are not assumed: a reading that does not say is refused in words
            var noKind = await RefusedAsync(() => api.TryIncomingReadingAsync(lena, "photographs.csv", "photographs", key, Reading with { RecordIs = null }));
            Assert.Equal(HttpStatusCode.BadRequest, noKind.Status);
            Assert.Contains("Say what a record of the file is", noKind.Message);
            var noRole = await RefusedAsync(() => api.TryIncomingReadingAsync(lena, "photographs.csv", "photographs", key, Reading with { Fields = [.. Reading.Fields.Select(c => c.Field == "Sitters" ? c with { Role = null } : c)] }));
            Assert.Contains("\"Sitters\": say what the people in it are to a record: made it, or is what it is about", noRole.Message);
            Assert.Contains("\"shown\" is none of them", (await RefusedAsync(() => api.TryIncomingReadingAsync(lena, "photographs.csv", "photographs", key, Reading with { Fields = [.. Reading.Fields.Select(c => c.Field == "Sitters" ? c with { Role = "shown" } : c)] }))).Message);
            // what is offered, by the kind of record and of name; where one thing may be said it need not be given
            Assert.Equal(["text", "image", "object"], described.RecordKinds!.Select(k => k.Is));
            Assert.Null(described.RecordIs);
            Assert.Equal(["shown", "about", "made-at"], described.Roles!.Where(r => r is { RecordIs: "image", Kind: "place" }).Select(r => r.Role));
            Assert.Equal(["maker", "about"], described.Roles!.Where(r => r is { RecordIs: "text", Kind: "person" }).Select(r => r.Role));
            Assert.Equal(3, (await api.TryIncomingReadingAsync(lena, "photographs.csv", "photographs", key, Reading with { Fields = [.. Reading.Fields.Select(c => c.Is is "place" or "subject" ? c with { Role = null } : c)] })).Records);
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
                Assert.Equal("""{"field":"Sitters","is":"person","names":"surname-first","separator":";","role":"maker"}""", Close(source.GetProperty("fields")[4]));
                Assert.Equal("text", source.GetProperty("recordIs").GetString());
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
            Assert.Equal("text", saved.RecordIs);

            // MATCHING IS OFFERED for the new names, and decides nothing that was decided
            var matched = await fixture.EndedAsync(api, lena, (await api.AskAsync(lena, new JobRequest("match-new", key, Asked(new { })))).Id, 120);
            Assert.Equal("done", matched.State);
            Assert.True(matched.Result!.Value.GetProperty("considered").GetInt32() >= 9);
            var now = await DecisionsAsync(key);
            Assert.All(decisions, d => Assert.Contains(d, now));

            // THE OUTPUT: the table of what each field becomes is drafted with the reading decided, and a row is written with nobody opening it
            var table = await api.OutputProfileAsync(lena, key, "photographs");
            Assert.Equal($"{key}-photographs.csv", table.Export);
            Assert.Equal("text", table.RecordIs);
            // the library's own view says the photographs are written too, by a table of their own, with what of it is undecided
            var first = await api.OutputProfileAsync(lena, key, null);
            Assert.Equal(("library", null), (first.System, first.RecordIs));
            Assert.Equal([("photographs", "text", table.Rows.Count, table.Undecided)], first.Others!.Select(o => (o.System, o.RecordIs, o.Fields, o.Undecided)));
            Assert.Empty(table.Others!);   // the library is MARC: it is not one of the sources written beside another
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
            var whole = new ReadingChoices([.. Reading.Fields.Where(c => c.Is != "subject").Select(c => c.Field == "Sitters" ? c with { Separator = null } : c)], "text");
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

    /// <summary>
    /// A file whose records are IMAGES: said so, with what each column's names are to a record; written as one object for
    /// each row that shows a visual work, and no text.
    /// </summary>
    [ApiFact]
    public async Task A_file_of_images_is_written_as_objects_that_show_what_they_depict()
    {
        var api = fixture.Client();
        var options = fixture.Factory.Services.GetRequiredService<ApiOptions>();
        var by = options.NewProjectsBy;
        var key = Key();
        var lena = "lena-" + key;
        try
        {
            options.NewProjectsBy = "anyone";
            await api.SendIncomingAsync(lena, "photographs.csv", Bytes(Photographs));
            var image = new ReadingChoices(
            [
                new("Number", "number"), new("Title", "title"), new("Date", "date"), new("Photographer", "person", "surname-first", Role: "maker"),
                new("Sitters", "person", "surname-first", ";", "shown"), new("Place", "place", Role: "shown"), new("Subject", "subject", null, ";", "about"), new("Notes", "note"),
            ], "image");
            // the dry run lists the names by what they are to a record
            var trial = await api.TryIncomingReadingAsync(lena, "photographs.csv", "photographs", null, image);
            Assert.Equal([("person", "maker", 2), ("person", "shown", 3), ("place", "shown", 2), ("subject", "about", 3)], trial.Names.Select(n => (n.Kind, n.Role, n.Distinct)));
            Assert.Equal(["Brook, Tom", "Alder, Mary"], trial.First[0].Names.Single(n => n is { Kind: "person", Role: "shown" }).Values);
            // a place of an image is asked: shown, what it is about, or where it was made
            Assert.Contains("\"Place\": say what the places in it are to a record", (await RefusedAsync(() => api.TryIncomingReadingAsync(lena, "photographs.csv", "photographs", null, image with { Fields = [.. image.Fields.Select(c => c.Field == "Place" ? c with { Role = null } : c)] }))).Message);

            var started = (await api.StartProjectAsync(lena, new ProjectFromExport(key, "Photographs", Exports: ["photographs.csv"], Systems: ["photographs"]), null, false, default,
                new ConfirmedReadings(new Dictionary<string, ReadingChoices> { ["photographs"] = image })))!;
            Assert.Equal("done", (await fixture.EndedAsync(api, lena, started.Job, 120)).State);
            var rules = ProjectManifest.FromJson((await fixture.Store.GetProjectAsync(key))!.ManifestJson!);
            Assert.Equal("image", rules.RulesOf("photographs")!.RecordIs);
            Assert.Equal(["photographsperson", "photographspersonshown", "photographsplaceshown", "photographssubject"], rules.Contexts.Keys.Order(StringComparer.Ordinal));
            var saved = await api.SourceReadingAsync(lena, key, "photographs");
            Assert.Equal("image", saved.RecordIs);
            Assert.Equal(image.Fields, saved.Choices);

            var table = await api.OutputProfileAsync(lena, key, "photographs");
            Assert.Equal("image", table.RecordIs);
            string? As(string field) => table.Rows.Single(r => r.Field == field).As;
            Assert.Equal(("maker", "shown", "shown", "subject"), (As("photographsperson"), As("photographspersonshown"), As("photographsplaceshown"), As("photographssubject")));
            Assert.Equal(0, table.Undecided);

            var writing = await fixture.EndedAsync(api, lena, (await api.AskAsync(lena, new JobRequest("write-output", key, Asked(new { export = started.Export, folder = "img", system = "photographs", use = "full" })))).Id, 120);
            Assert.Equal("done", writing.State);
            Assert.Equal((3, 0), (writing.Result!.Value.GetProperty("records").GetProperty("written").GetInt32(), writing.Result.Value.GetProperty("records").GetProperty("copies").GetInt32()));
            var root = Path.Combine(fixture.Output, key, "img", "photographs");
            Assert.False(Directory.Exists(Path.Combine(root, "work")));
            Assert.Equal(3, Directory.GetFiles(Path.Combine(root, "object")).Length);
            Assert.Equal(3, Directory.GetFiles(Path.Combine(root, "image")).Length);
            // the output's browsing opens both, and knows what points where
            var thing = (await api.OutputDocumentAsync(lena, key, "img", "photographs/object/P1")).Json;
            Assert.Equal("HumanMadeObject", thing.GetProperty("type").GetString());
            Assert.EndsWith("/photographs/image/P1", thing.GetProperty("shows")[0].GetProperty("id").GetString());
            Assert.StartsWith("1934", thing.GetProperty("produced_by").GetProperty("timespan").GetProperty("begin_of_the_begin").GetString());
            var visual = await api.OutputDocumentAsync(lena, key, "img", "photographs/image/P1");
            Assert.Equal("VisualItem", visual.Json.GetProperty("type").GetString());
            Assert.Contains((await api.OutputAsync(lena, key, "img")).Kinds, k => k.Type == "VisualItem" && k.Count == 3);
        }
        finally { options.NewProjectsBy = by; }
    }

    private const string Lantern = "Number,Title,Old no,Made of,Box,Album,Tongue,Manifest,Picture,Page\r\n" +
        "L1,The weir,o-17,glass,Box 4,River views; Loans,English,https://iiif.example.org/m/L1,https://img.example.org/L1.jpg | https://img.example.org/L1b.jpg,see the album\r\n" +
        "L2,The lock,,glass,Box 4,River views,,,not yet scanned,https://example.org/page/L2\r\n";

    /// <summary>
    /// What else a person can say of a file's fields: another number, what it is made of, where it is kept, the collection
    /// it belongs to, and a web address of its picture or page: listed for the page, tried with no address asked for,
    /// drafted in the table, and written where the examples put each.
    /// </summary>
    [ApiFact]
    public async Task A_files_other_fields_are_said_tried_drafted_and_written()
    {
        var api = fixture.Client();
        var options = fixture.Factory.Services.GetRequiredService<ApiOptions>();
        var by = options.NewProjectsBy;
        var key = Key();
        var lena = "lena-" + key;
        try
        {
            options.NewProjectsBy = "anyone";
            await api.SendIncomingAsync(lena, "lantern.csv", Bytes(Lantern));
            // the kinds are listed with the heading each stands under, and the kinds of record each may be said of
            var described = await api.IncomingReadingAsync(lena, "lantern.csv", "lantern");
            Assert.Equal(["The record itself", "Names, gathered and matched", "Kept as written", "On the web"], described.Kinds.Select(k => k.Group).Distinct().OrderBy(g => g == "The record itself" ? 0 : g == "Names, gathered and matched" ? 1 : g == "Kept as written" ? 2 : 3));
            Assert.Equal(["iiif-manifest", "iiif-image", "image-file", "web-page"], described.Kinds.Where(k => k.Group == "On the web").Select(k => k.Is));
            Assert.Equal(["text"], described.Kinds.Single(k => k.Is == "language").RecordKinds);
            Assert.Equal(["image", "object"], described.Kinds.Single(k => k.Is == "material").RecordKinds);
            Assert.Equal((true, true, false), (described.Kinds.Single(k => k.Is == "material").Name, described.Kinds.Single(k => k.Is == "collection").Several, described.Kinds.Single(k => k.Is == "other-number").Several));

            var image = new ReadingChoices(
            [
                new("Number", "number"), new("Title", "title"), new("Old no", "other-number"), new("Made of", "material"), new("Box", "location"), new("Album", "collection", null, ";"),
                new("Manifest", "iiif-manifest"), new("Picture", "image-file", null, "|"), new("Page", "web-page"),
            ], "image");
            // THE DRY RUN: the addresses counted, what is no address listed; one material, named in two records
            var trial = await api.TryIncomingReadingAsync(lena, "lantern.csv", "lantern", null, image);
            Assert.Equal([("Manifest", "iiif-manifest", 1, 1, 0), ("Picture", "image-file", 2, 3, 1), ("Page", "web-page", 2, 2, 1)], trial.Addresses!.Select(a => (a.Field, a.Kind, a.Records, a.Values, a.NotAddresses)));
            Assert.Equal(["not yet scanned"], trial.Addresses![1].NotAddressExamples);
            Assert.Equal([("material", 1, 2)], trial.Names.Select(n => (n.Kind, n.Distinct, n.Occurrences)));
            // a language is a text's: refused of an image, in words
            Assert.Contains("\"Tongue\": a language is said of a text", (await RefusedAsync(() => api.TryIncomingReadingAsync(lena, "lantern.csv", "lantern", null, image with { Fields = [.. image.Fields, new("Tongue", "language")] }))).Message);
            Assert.Contains("\"Made of\": what a thing is made of", (await RefusedAsync(() => api.TryIncomingReadingAsync(lena, "lantern.csv", "lantern", null, image with { RecordIs = "text" }))).Message);

            var started = (await api.StartProjectAsync(lena, new ProjectFromExport(key, "Lantern slides", Exports: ["lantern.csv"], Systems: ["lantern"]), null, false, default,
                new ConfirmedReadings(new Dictionary<string, ReadingChoices> { ["lantern"] = image })))!;
            Assert.Equal("done", (await fixture.EndedAsync(api, lena, started.Job, 120)).State);
            var rules = ProjectManifest.FromJson((await fixture.Store.GetProjectAsync(key))!.ManifestJson!);
            Assert.Equal(["lanternmaterial"], rules.Contexts.Keys);
            Assert.Equal(image.Fields, (await api.SourceReadingAsync(lena, key, "lantern")).Choices);

            // THE TABLE is drafted from what was said, each of them one of the things offered on it
            var table = await api.OutputProfileAsync(lena, key, "lantern");
            (string? As, string? Label, bool Changeable) Row(string field) => table.Rows.Where(r => r.Field == field).Select(r => (r.As, r.Label, r.Changeable)).Single();
            Assert.Equal(("identifier", "Old no", true), Row("Old no"));
            Assert.Equal((("location", null, true), ("series", null, true), ("material", null, true)), (Row("Box"), Row("Album"), Row("lanternmaterial")));
            Assert.Equal((("iiif-manifest", null, true), ("image-file", null, true), ("web-page", null, true)), (Row("Manifest"), Row("Picture"), Row("Page")));
            Assert.Equal(1, table.Undecided);                                   // the language, which was not read
            Assert.All(new[] { "location", "series", "language", "material", "technique", "iiif-manifest", "iiif-image", "image-file", "web-page" }, k => Assert.True(table.Kinds.Single(x => x.As == k).Offered));
            Assert.False(table.Kinds.Single(x => x.As == "medium").Offered);

            // WRITTEN: one object a row, with its other number, where it is kept, what it belongs to, and its picture and pages
            var writing = await fixture.EndedAsync(api, lena, (await api.AskAsync(lena, new JobRequest("write-output", key, Asked(new { export = started.Export, folder = "more", system = "lantern", use = "full" })))).Id, 120);
            Assert.Equal("done", writing.State);
            var root = Path.Combine(fixture.Output, key, "more", "lantern");
            Assert.Equal((2, 1, 2), (Directory.GetFiles(Path.Combine(root, "object")).Length, Directory.GetFiles(Path.Combine(root, "place")).Length, Directory.GetFiles(Path.Combine(root, "set")).Length));
            var thing = (await api.OutputDocumentAsync(lena, key, "more", "lantern/object/L1")).Json;
            Assert.Contains(thing.GetProperty("identified_by").EnumerateArray(), i => i.GetProperty("content").GetString() == "o-17" && i.GetProperty("_label").GetString() == "Old no");
            Assert.Equal(("Place", "Box 4"), (thing.GetProperty("current_location").GetProperty("type").GetString(), thing.GetProperty("current_location").GetProperty("_label").GetString()));
            Assert.Equal(["River views", "Loans"], thing.GetProperty("member_of").EnumerateArray().Select(m => m.GetProperty("_label").GetString()));
            Assert.Equal("https://iiif.example.org/m/L1", thing.GetProperty("subject_of")[0].GetProperty("digitally_carried_by")[0].GetProperty("access_point")[0].GetProperty("id").GetString());
            Assert.Equal(["https://img.example.org/L1.jpg", "https://img.example.org/L1b.jpg"],
                thing.GetProperty("representation").EnumerateArray().Select(v => v.GetProperty("digitally_shown_by")[0].GetProperty("access_point")[0].GetProperty("id").GetString()));
            Assert.Contains(thing.GetProperty("referred_to_by").EnumerateArray(), n => n.GetProperty("content").GetString() == "see the album");
            // the output's browsing opens the place and the collection it wrote
            Assert.Contains((await api.OutputAsync(lena, key, "more")).Kinds, k => k.Type == "Set" && k.Count == 2);
            Assert.Contains((await api.OutputAsync(lena, key, "more")).Kinds, k => k.Type == "Place" && k.Count >= 1);
        }
        finally { options.NewProjectsBy = by; }
    }

    private const string Papers = """
        <?xml version="1.0" encoding="UTF-8"?>
        <ead>
          <eadheader><eadid>papers</eadid></eadheader>
          <archdesc level="collection">
            <did><unitid>QP</unitid><unittitle>Papers of Ottoline Quillfeather</unittitle></did>
            <dsc>
              <c level="series">
                <did><unitid>QP/2</unitid><unittitle>Garden records</unittitle></did>
                <c level="file">
                  <did><unitid>QP/2/1</unitid><unittitle>Planting plans</unittitle></did>
                  <c level="item"><did><unitid>QP/2/1/3</unitid><unittitle>Plan of the long border</unittitle></did></c>
                </c>
              </c>
              <c level="series">
                <did><unitid>QP/9</unitid><unittitle>Enquiries</unittitle></did>
                <accessrestrict><p>Closed until 2054.</p></accessrestrict>
                <c level="file"><did><unitid>QP/9/1</unitid><unittitle>Letters from researchers</unittitle></did></c>
              </c>
            </dsc>
          </archdesc>
        </ead>
        """;

    private const string Slides = "Number,Title,Kept with\r\n" +
        "S1,The long border,QP/2/1; qp/2/1/3\r\n" +
        "S2,The kitchen garden,QP/77\r\n" +
        "S3,The yew walk,QP/9/1\r\n";

    /// <summary>
    /// A column said to hold the number of another record of the project: counted and looked up by the dry run, drafted as
    /// a link in the table, and written as a link to the archive's descriptions where the archive's writer puts them.
    /// </summary>
    [ApiFact]
    public async Task A_column_of_another_records_number_links_the_two_records_in_the_output()
    {
        var api = fixture.Client();
        var options = fixture.Factory.Services.GetRequiredService<ApiOptions>();
        var by = options.NewProjectsBy;
        var key = Key();
        var lena = "lena-" + key;
        try
        {
            options.NewProjectsBy = "anyone";
            await api.SendIncomingAsync(lena, "papers.xml", Bytes(Papers));
            var started = (await api.StartProjectAsync(lena, new(key, "An archive", Exports: ["papers.xml"], Systems: ["archive"]), null))!;
            Assert.Equal("done", (await fixture.EndedAsync(api, lena, started.Job, 120)).State);
            await api.ChangeArchiveLeaveOutAsync(lena, key, new(Add: new ArchiveLeaveOutRule("accessrestrict", "starts", "Closed", "closed to readers")));

            var reading = new ReadingChoices([new("Number", "number"), new("Title", "title"), new("Kept with", "reference", null, ";")], "text");
            await api.SendIncomingAsync(lena, "slides.csv", Bytes(Slides), key);
            // tried with no project named: counted, and nothing said of whether the numbers are records'
            var bare = Assert.Single((await api.TryIncomingReadingAsync(lena, "slides.csv", "slides", null, reading)).References!);
            Assert.Equal(("Kept with", 3, 4, null), (bare.Field, bare.Records, bare.Distinct, bare.Found));
            // tried for the project: looked up among the records it holds of its other sources (the archive's descriptions, by reference)
            var trial = await api.TryIncomingReadingAsync(lena, "slides.csv", "slides", key, reading);
            var looked = Assert.Single(trial.References!);
            Assert.Equal((3, 4, 3), (looked.Records, looked.Distinct, looked.Found));
            Assert.Equal(["QP/77"], looked.NotFound);
            Assert.Empty(trial.Names);

            var added = (await api.AddExportAsync(lena, key, "slides", null, ["slides.csv"], null, false, default, reading))!;
            Assert.Equal("done", (await fixture.EndedAsync(api, lena, added.Job, 120)).State);
            var rules = ProjectManifest.FromJson((await fixture.Store.GetProjectAsync(key))!.ManifestJson!);
            Assert.Empty(rules.RulesOf("slides")!.Readings);
            Assert.DoesNotContain(rules.Contexts.Keys, c => c.StartsWith("slides", StringComparison.Ordinal));
            Assert.Equal(["QP/77"], (await api.TrySourceReadingAsync(lena, key, "slides", reading)).References!.Single().NotFound);

            // the table: drafted as a link, and a kind a person may choose
            var table = await api.OutputProfileAsync(lena, key, "slides");
            var row = table.Rows.Single(r => r.Field == "Kept with");
            Assert.Equal(("link", "said to be the number of another record when the file's reading was confirmed"), (row.As, row.Reason));
            Assert.True(table.Kinds.Single(k => k.As == "link").Offered);

            // written: the slides before the archive, linked to where the archive's descriptions then are
            var writing = await fixture.EndedAsync(api, lena, (await api.AskAsync(lena, new JobRequest("write-output", key, Asked(new { export = added.Export, folder = "linked", system = "slides" })))).Id, 120);
            Assert.Equal("done", writing.State);
            var wrote = writing.Result!.Value.GetProperty("records");
            Assert.Equal((3, 2, 2), (wrote.GetProperty("written").GetInt32(), wrote.GetProperty("links").GetInt32(), wrote.GetProperty("noRecord").GetInt32()));
            Assert.Contains(await api.LinesAsync(lena, writing.Id), l => l.ToString().Contains("links to the project's other records: 2; numbers no record has: 2"));
            static List<(string Type, string Id, string Label)> Links(JsonElement doc) => !doc.TryGetProperty("attributed_by", out var said) ? [] :
                [.. said.EnumerateArray().Where(a => a.GetProperty("identified_by")[0].GetProperty("content").GetString() == "Related record")
                    .Select(a => (a.GetProperty("assigned")[0].GetProperty("type").GetString()!, a.GetProperty("assigned")[0].GetProperty("id").GetString()!, a.GetProperty("assigned")[0].GetProperty("_label").GetString()!))];
            static List<string> Notes(JsonElement doc) => !doc.TryGetProperty("referred_to_by", out var said) ? [] :
                [.. said.EnumerateArray().Select(s => s.GetProperty("identified_by")[0].GetProperty("content").GetString() + ": " + s.GetProperty("content").GetString())];
            var first = (await api.OutputDocumentAsync(lena, key, "linked", "slides/work/S1")).Json;
            var links = Links(first);
            Assert.Equal([("Set", "Planting plans"), ("HumanMadeObject", "Plan of the long border")], links.Select(l => (l.Type, l.Label)));
            Assert.EndsWith("/archive/set/QP_2_1", links[0].Id);
            Assert.EndsWith("/archive/item/QP_2_1_3", links[1].Id);
            Assert.Empty(Notes(first));
            // each address is a document the archive's writer wrote
            Assert.Equal("Planting plans", (await api.OutputDocumentAsync(lena, key, "linked", "archive/set/QP_2_1")).Json.GetProperty("_label").GetString());
            Assert.Equal("HumanMadeObject", (await api.OutputDocumentAsync(lena, key, "linked", "archive/item/QP_2_1_3")).Json.GetProperty("type").GetString());
            // a number nothing has, and the number of a description the project leaves out: kept as a note, no link
            var stray = (await api.OutputDocumentAsync(lena, key, "linked", "slides/work/S2")).Json;
            Assert.Empty(Links(stray));
            Assert.Equal(["Kept with: QP/77"], Notes(stray));
            var leftOut = (await api.OutputDocumentAsync(lena, key, "linked", "slides/work/S3")).Json;
            Assert.Empty(Links(leftOut));
            Assert.Equal(["Kept with: QP/9/1"], Notes(leftOut));
            Assert.False(File.Exists(Path.Combine(fixture.Output, key, "linked", "archive", "set", "QP_9_1.json")));
        }
        finally { options.NewProjectsBy = by; }
    }
}
