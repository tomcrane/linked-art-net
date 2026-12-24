using System.Text;
using System.Text.Json;
using LinkedArtNet.Alignment.Import;
using LinkedArtNet.Alignment.Jobs;
using LinkedArtNet.Alignment.Output;
using LinkedArtNet.Alignment.Reconciliation;

namespace LinkedArtNet.Alignment.Tests;

/// <summary>
/// A file that is neither MARC nor EAD, read as a person confirms (the owner, 2026-12-24): delimited text read to its
/// records, what is offered to start from (Dublin Core's names, or a guess from the names alone), what a reading tried
/// gives, and the rules of one source system beside the project's one older slot.
/// </summary>
public class SourceReadingTests
{
    internal const string Photographs = "Number,Title,Date,Photographer,Sitters,Place,Subject,Notes\r\n" +
        "P1,\"Harvest, \"\"the last load\"\"\",1934,\"Fenn, Ada\",\"Brook, Tom; Alder, Mary\",Bath,Harvesting,\"Two lines\r\nof note\"\r\n" +
        "P2,Market day,c. 1936,\"Fenn, Ada\",,\"Wells, Somerset\",Markets; Horses,\r\n" +
        ",No number here,1937,,,,,\r\n" +
        "P1,A second P1,1938,,,,,\r\n" +
        "P3,Undated,no date,\"Brook, Tom\",\"Combe, Ruth\",Bath,,\r\n";

    internal static readonly FieldChoice[] Reading =
    [
        new("Number", "number"), new("Title", "title"), new("Date", "date"), new("Photographer", "person", "surname-first"),
        new("Sitters", "person", "surname-first", ";"), new("Place", "place"), new("Subject", "subject", null, ";"), new("Notes", "note"),
    ];

    private static string Temp(string ending, byte[] bytes)
    {
        var file = Path.Combine(Path.GetTempPath(), "reading-" + Guid.NewGuid().ToString("N") + ending);
        File.WriteAllBytes(file, bytes);
        return file;
    }
    private static string Temp(string ending, string text) => Temp(ending, new UTF8Encoding(false).GetBytes(text));

    private static List<IReadOnlyList<string>> Rows(string text, char delimiter = ',') { using var r = new StringReader(text); return [.. DelimitedText.Rows(r, delimiter)]; }

    [Fact]
    public void Quoted_fields_hold_delimiters_line_breaks_and_doubled_quotes()
    {
        var rows = Rows("a,b,c\r\n\"x, y\",\"say \"\"hello\"\"\",\"one\r\ntwo\"\n\n1,,3\n,,\n\"\"\nlast");
        Assert.Equal(6, rows.Count);
        Assert.Equal(["x, y", "say \"hello\"", "one\ntwo"], rows[1]);
        Assert.Equal(["1", "", "3"], rows[2]);
        Assert.Equal(["", "", ""], rows[3]);      // a row of delimiters alone is a row of empty fields
        Assert.Equal([""], rows[4]);              // and so is a quoted nothing; a line with nothing on it is no row
        Assert.Equal(["last"], rows[5]);          // the last line need not end
        // tabs divide where the caller says; a comma is then a character
        Assert.Equal(["Fenn, Ada", "Bath"], Rows("Name\tPlace\nFenn, Ada\tBath", '\t')[1]);
        // a quote inside an unquoted field is a character, and text after a closing quote is kept
        Assert.Equal(["5\" plate", "ab"], Rows("5\" plate,\"a\"b")[0]);
    }

    [Fact]
    public void Blank_and_repeated_headers_are_named_by_their_place()
    {
        Assert.Equal(["Number", "column 2", "Name", "column 4", "column 5"], DelimitedText.Columns(["Number", " ", "Name", "name", ""]));
        // a made name never takes a name a person gave
        Assert.Equal(["column 2", "column 2 (2)"], DelimitedText.Columns(["column 2", ""]));
    }

    [Fact]
    public void A_file_is_read_with_or_without_a_mark_in_utf8_or_windows_1252_by_commas_or_tabs()
    {
        var files = new List<string>();
        try
        {
            var withMark = Temp(".csv", [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes("Número,Título\nP1,Café\n")]);
            var windows = Temp(".csv", Encoding.Latin1.GetBytes("Number,Title\nP1,Caf\u00e9 \u0097 the \u0093best\u0094\n"));
            var tabs = Temp(".txt", "Number\tTitle, as written\tPlace\nP1\tA, B\tBath\nP2\tshort\n\nP3\tthree\tx\textra\n");
            files.AddRange([withMark, windows, tabs]);

            Assert.True(DelimitedText.Is(withMark));
            Assert.Equal(["Número", "Título"], DelimitedText.Of(withMark).Columns);
            Assert.Equal([("Número", "P1"), ("Título", "Café")], DelimitedText.Records(withMark).Single());

            var make = DelimitedText.Of(windows);
            Assert.True(make.Fallback);
            Assert.Equal("Café — the “best”", DelimitedText.Records(windows).Single()[1].Text);   // 0x97, 0x93, 0x94 are Windows-1252's dash and quotes
            Assert.Contains(ExportProfiler.Profile(windows).Notes, n => n.Contains("Windows-1252"));

            Assert.Equal('\t', DelimitedText.Of(tabs).Delimiter);
            var records = DelimitedText.Records(tabs).ToList();
            Assert.Equal(3, records.Count);                                                        // the empty line is no record
            Assert.Equal([("Number", "P1"), ("Title, as written", "A, B"), ("Place", "Bath")], records[0]);
            Assert.Equal([("Number", "P2"), ("Title, as written", "short")], records[1]);          // a short row has no value of the column it lacks
            Assert.Equal(("column 4", "extra"), records[2][3]);                                    // a cell past the last header is named by its place

            // described: every column a field, counted; one reading for whoever describes, collects or writes
            var profile = ExportProfiler.Profile(tabs);
            Assert.Equal((ExportProfiler.Delimited, 3), (profile.Format, profile.Records));
            Assert.Equal(["Number", "Title, as written", "Place", "column 4"], profile.Fields.Select(f => f.Path));
            Assert.Equal(2, profile.Fields.Single(f => f.Path == "Place").Records);
            Assert.Equal(records.Select(r => r.Count), ExportProfiler.RecordFields(tabs).Select(r => r.Count));

            // what is not delimited text: XML, JSON, prose of one field, a binary file
            foreach (var (ending, text) in new[] { (".xml", "<a><b>1</b></a>"), (".json", "[{\"a\": 1, \"b\": 2}]"), (".txt", "One line of prose\nand another\n") })
            {
                var other = Temp(ending, text);
                files.Add(other);
                Assert.False(DelimitedText.Is(other));
            }
            var binary = Temp(".bin", [65, 44, 66, 0, 10, 1, 2]);
            files.Add(binary);
            Assert.False(DelimitedText.Is(binary));
            Assert.Throws<NotSupportedException>(() => ExportProfiler.Profile(binary));
        }
        finally { foreach (var f in files) File.Delete(f); }
    }

    [Fact]
    public void Dublin_Core_names_arrive_chosen_and_other_names_are_only_guessed_at()
    {
        var files = new List<string>();
        try
        {
            // names with the prefix, in any case
            var prefixed = Temp(".csv", "dc:identifier,DC:Title,dcterms:created,dc:creator,dc:contributor,dc:publisher,dc:subject,dcterms:spatial,dc:type,dc:description,dc:rights\nA1,One,1901,\"Fenn, Ada\",x,y,z,Bath,Photograph,words,free\n");
            files.Add(prefixed);
            var described = SourceReadings.Describe(prefixed);
            Assert.Equal((SourceReadings.Delimited, SourceReadings.DublinCore, 1), (described.Format, described.Preset, described.Records));
            Assert.Equal(
                [("dc:identifier", "number"), ("DC:Title", "title"), ("dcterms:created", "date"), ("dc:creator", "person"), ("dc:contributor", "person"), ("dc:publisher", "body"), ("dc:subject", "subject"), ("dcterms:spatial", "place"), ("dc:type", "genre"), ("dc:description", "note")],
                described.Suggested.Select(c => (c.Field, c.Is)));
            Assert.All(described.Suggested.Where(c => c.Is is "person" or "body"), c => Assert.Equal(SourceReadings.Plain, c.Names));
            Assert.Null(SourceReadings.Wrong(SourceReadings.Tidy(described.Suggested), described.Fields.Select(f => f.Name)));

            // bare names: three of the elements are enough; of two that could be the number or the date, the first
            var bare = Temp(".csv", "Identifier,Title,Creator,Date,Created,Identifier,Coverage,Height\nA1,One,Ada,1901,1900,zz,Bath,10\nA2,Two,Tom,1902,1900,zz,Wells,12\n");
            files.Add(bare);
            described = SourceReadings.Describe(bare);
            Assert.Equal(SourceReadings.DublinCore, described.Preset);
            Assert.Equal([("Identifier", "number"), ("Title", "title"), ("Creator", "person"), ("Date", "date"), ("Coverage", "place")], described.Suggested.Select(c => (c.Field, c.Is)));

            // not Dublin Core: a guess from the names alone, and nothing from the values (a column of names is not guessed to be one)
            var plain = Temp(".csv", "Ref No,Title,Date,Photographer,Width\nP1,One,1901,\"Fenn, Ada\",10\nP2,Two,1902,\"Fenn, Ada\",10\n");
            files.Add(plain);
            described = SourceReadings.Describe(plain);
            Assert.Equal(SourceReadings.Guess, described.Preset);
            Assert.Equal([("Ref No", "number"), ("Title", "title"), ("Date", "date")], described.Suggested.Select(c => (c.Field, c.Is)));
            // a list with a title, a date and a subject is any list: three of the commonest names do not make it Dublin Core
            var ordinary = Temp(".csv", Photographs);
            files.Add(ordinary);
            described = SourceReadings.Describe(ordinary);
            Assert.Equal(SourceReadings.Guess, described.Preset);
            Assert.Equal([("Title", "title"), ("Date", "date")], described.Suggested.Select(c => (c.Field, c.Is)));   // "Number" has a gap and a repeat: not offered
            // a column named like a number whose values repeat is not offered as the number
            var repeats = Temp(".csv", "Box number,Maker\n1,Ada\n1,Tom\n");
            files.Add(repeats);
            Assert.Equal((SourceReadings.None, 0), (SourceReadings.Describe(repeats).Preset, SourceReadings.Describe(repeats).Suggested.Count));

            // an oai_dc record: each element a field under its own name, whatever stands above it
            var oai = Temp(".xml", """
                <?xml version="1.0" encoding="UTF-8"?>
                <records xmlns:oai_dc="http://www.openarchives.org/OAI/2.0/oai_dc/" xmlns:dc="http://purl.org/dc/elements/1.1/">
                  <oai_dc:dc><dc:identifier>A1</dc:identifier><dc:title>One</dc:title><dc:creator>Fenn, Ada</dc:creator><dc:creator>Brook, Tom</dc:creator><dc:date>1901</dc:date><dc:format>print</dc:format></oai_dc:dc>
                  <oai_dc:dc><dc:identifier>A2</dc:identifier><dc:title>Two</dc:title><dc:subject>Harvesting</dc:subject><dc:date>1902</dc:date></oai_dc:dc>
                </records>
                """);
            files.Add(oai);
            described = SourceReadings.Describe(oai);
            Assert.Equal((SourceReadings.Xml, SourceReadings.DublinCore, 2, "dc"), (described.Format, described.Preset, described.Records, described.RecordElement));
            Assert.Equal([("identifier", "number"), ("title", "title"), ("creator", "person"), ("date", "date"), ("subject", "subject")], described.Suggested.Select(c => (c.Field, c.Is)));
            // an element that repeats is several values already: both creators are gathered with no mark said
            var trial = SourceReadings.Try(oai, "prints", SourceReadings.Tidy(described.Suggested));
            Assert.Equal((2, 2, 0, 0), (trial.Rows, trial.Records, trial.NoNumber, trial.Repeated));
            Assert.Equal(["Fenn, Ada", "Brook, Tom"], trial.First[0].Names.Single(n => n.Kind == "person").Values);
        }
        finally { foreach (var f in files) File.Delete(f); }
    }

    [Fact]
    public void A_reading_that_cannot_stand_is_refused_in_words()
    {
        string[] fields = ["Number", "Title", "Other title", "Date", "Maker"];
        Assert.Contains("which field is the record's number", SourceReadings.Wrong([new("Title", "title")], fields));
        Assert.Contains("2 are said to be", SourceReadings.Wrong([new("Number", "number"), new("Title", "number")], fields));
        Assert.Contains("At most one field is the record's title", SourceReadings.Wrong([new("Number", "number"), new("Title", "title"), new("Other title", "title")], fields));
        Assert.Contains("no field \"Makers\"", SourceReadings.Wrong([new("Number", "number"), new("Makers", "person")], fields));
        Assert.Contains("not one of", SourceReadings.Wrong([new("Number", "number"), new("Maker", "artist")], fields));
        Assert.Contains("said twice", SourceReadings.Wrong([new("Number", "number"), new("Maker", "person"), new("Maker", "body")], fields));
        Assert.Null(SourceReadings.Wrong([new("Number", "number"), new("Maker", "person", "surname-first", ";")], fields));
        // as kept: a field not read is dropped, a word that divides names stands between spaces, a note has no mark
        var tidy = SourceReadings.Tidy([new(" Number ", "Number"), new("Title", ""), new("Date", "none"), new("Maker", "person", null, "and"), new("Other title", "note", "plain", ";")]);
        Assert.Equal([new("Number", "number"), new("Maker", "person", "plain", " and "), new("Other title", "note")], tidy);
        Assert.Equal(("\n", ";", null), (SourceReadings.Mark("\r\n"), SourceReadings.Mark(" ; "), SourceReadings.Mark("  ")));
    }

    [Fact]
    public void A_dry_run_counts_what_would_be_read_and_shows_names_as_divided()
    {
        var file = Temp(".csv", Photographs);
        try
        {
            var trial = SourceReadings.Try(file, "photographs", Reading);
            Assert.Equal((5, 3), (trial.Rows, trial.Records));
            Assert.Equal((1, "row 4"), (trial.NoNumber, trial.NoNumberExamples.Single()));        // the header is row 1; a line break within a quoted field is not a row
            Assert.Equal((1, "P1"), (trial.Repeated, trial.RepeatedExamples.Single()));           // the first P1 stands
            Assert.Equal((1, "no date"), (trial.NoYear, trial.NoYearExamples.Single()));
            Assert.Equal([new("person", 4, 6), new("place", 2, 3), new("subject", 3, 3)], trial.Names);
            var first = trial.First[0];
            Assert.Equal(("P1", "Harvest, \"the last load\"", "1934", "1934"), (first.Number, first.Title, first.Date, first.Year));
            Assert.Equal(["Fenn, Ada", "Brook, Tom", "Alder, Mary"], first.Names.Single(n => n.Kind == "person").Values);
            Assert.Equal(("c. 1936", "1936"), (trial.First[1].Date, trial.First[1].Year));
            Assert.Equal(["Markets", "Horses"], trial.First[1].Names.Single(n => n.Kind == "subject").Values);
            Assert.Equal(3, trial.First.Count);
            Assert.Equal(["Alder, Mary", "Combe, Ruth", "Brook, Tom"], trial.Longest.Single(l => l.Field == "Sitters").Values);

            // the mark left out: the cell is one name, and the longest values show it
            var whole = SourceReadings.Try(file, "photographs", [.. Reading.Select(c => c.Field == "Sitters" ? c with { Separator = null } : c)]);
            Assert.Equal("Brook, Tom; Alder, Mary", whole.Longest.Single(l => l.Field == "Sitters").Values[0]);
            Assert.Equal(4, whole.Names.Single(k => k.Kind == "person").Distinct);                 // Fenn, Brook, Combe, and the two as one

            // names one to a line
            var lines = Temp(".csv", "No,Who\n1,\"Fenn, Ada\nBrook, Tom\"\n");
            try
            {
                var byLine = SourceReadings.Try(lines, "s", [new("No", "number"), new("Who", "person", "surname-first", "\n")]);
                Assert.Equal(["Fenn, Ada", "Brook, Tom"], byLine.First[0].Names.Single().Values);
            }
            finally { File.Delete(lines); }
            // a reading with no field of names reads the records and gathers nothing
            var none = SourceReadings.Try(file, "photographs", [new("Number", "number"), new("Title", "title")]);
            Assert.Equal((3, 0, 0), (none.Records, none.Names.Count, none.Longest.Count));
        }
        finally { File.Delete(file); }
    }

    [Fact]
    public void A_source_has_rules_and_contexts_of_its_own_and_the_older_slot_keeps_its_meaning()
    {
        // a project with the one older slot (an XML export read by rules of the project's own) and MARC's contexts
        var old = MarcKnowledge.Manifest() with { Record = new RecordReading("@ID", "title", "year"), Readings = [new FieldReading("author", "person")] };
        Assert.DoesNotContain("sourceRules", old.ToJson());                                        // nothing is written where no source has rules: a saved project is as it was
        var (with, refusal) = SourceReadings.AddTo(old, "photographs", Reading, columns: true);
        Assert.Null(refusal);
        var rules = ProjectManifest.FromJson(with!.ToJson());                                      // as saved and read back

        // the source is read by its own rules; any other source by the older slot, as before
        var own = rules.ReadingOf("photographs")!.Value;
        Assert.True(own.OfSource);
        Assert.Equal(new RecordReading("Number", "Title", "Date"), own.Record);
        Assert.Equal([("Photographer", "photographsperson", null), ("Sitters", "photographsperson", ";"), ("Place", "photographsplace", null), ("Subject", "photographssubject", ";")],
            own.Readings.Select(r => (r.From, r.Context, r.Separator)));
        var slot = rules.ReadingOf("library")!.Value;
        Assert.False(slot.OfSource);
        Assert.Equal((new RecordReading("@ID", "title", "year"), "author"), (slot.Record, slot.Readings.Single().From));
        Assert.Equal(Reading, rules.RulesOf("PHOTOGRAPHS")!.Fields);

        // its contexts: named from the source and the kind, in letters; a person's names read surname first; a place qualified
        var person = rules.Contexts["photographsperson"];
        Assert.Equal(("marc", "person (photographs)"), (person.AgentProfile, person.Label));
        Assert.Equal("A person named in the columns \"Photographer\" and \"Sitters\" of the source \"photographs\". Names are written surname first.", person.About);
        Assert.Equal([EntityClass.Person], person.Classes);
        Assert.Equal((true, "place (photographs)"), (rules.Contexts["photographsplace"].Qualified, rules.Contexts["photographsplace"].Label));
        Assert.Equal("What a record is about, as the column \"Subject\" of the source \"photographs\" says.", rules.Contexts["photographssubject"].About);
        Assert.Contains("person", rules.Contexts.Keys);                                            // what the project had, it has
        Assert.Equal(("Library catalogue", "the column \"Number\""), (rules.Systems["library"].Name, rules.Systems["photographs"].Identifier));
        // the reconciler is given the contexts as any others
        Assert.Equal("marc", rules.ToOptions().Contexts["photographsperson"].AgentProfile);

        // what can and cannot be read: the source by its rules; another by the older slot; neither where neither says
        var file = Temp(".csv", Photographs);
        try
        {
            Assert.Null(ProjectRuns.CannotRead(rules, file, "photographs"));
            Assert.Null(ProjectRuns.CannotRead(rules, file, "library"));
            Assert.NotNull(ProjectRuns.CannotRead(SourceReadings.AddTo(MarcKnowledge.Manifest(), "photographs", Reading, true).Rules!, file, "slides"));
            Assert.Null(ProjectRuns.CannotRead(SourceReadings.AddTo(MarcKnowledge.Manifest(), "photographs", Reading, true).Rules!, file, "photographs"));
        }
        finally { File.Delete(file); }

        // people written both ways in one file: the second way has a context of its own; plain names are read by the plain profile
        var (both, contexts) = SourceReadings.Rules("glass-plates 2", [new("N", "number"), new("Maker", "person"), new("Sitter", "person", "surname-first"), new("Firm", "body"), new("Kind", "genre")], columns: false);
        Assert.Equal(["glassplatesperson", "glassplatespersonsurnamefirst", "glassplatesbody", "glassplatesgenre"], both.Readings.Select(r => r.Context));
        Assert.Equal(("default", "marc", "default"), (contexts["glassplatesperson"].AgentProfile, contexts["glassplatespersonsurnamefirst"].AgentProfile, contexts["glassplatesbody"].AgentProfile));
        Assert.Equal("person, surname first (glass-plates 2)", contexts["glassplatespersonsurnamefirst"].Label);
        Assert.StartsWith("An organisation named in the field \"Firm\"", contexts["glassplatesbody"].About);

        // a reading changed: a context the source no longer uses stays; one it still uses says what is now true of it
        var (changed, _) = SourceReadings.AddTo(rules, "photographs", [new("Number", "number"), new("Photographer", "person")], true);
        Assert.Equal("default", changed!.Contexts["photographsperson"].AgentProfile);
        Assert.Contains("photographsplace", changed.Contexts.Keys);
        Assert.Single(changed.RulesOf("photographs")!.Readings);
        // a source whose contexts would be another's is refused, in words
        var (_, clash) = SourceReadings.AddTo(EadKnowledge.AddTo(new ProjectManifest(), "archive"), "arch", [new("N", "number"), new("Who", "person")], true);
        Assert.Contains("already has a kind of name called \"archperson\"", clash);
    }

    [Fact]
    public void The_table_of_what_each_field_becomes_is_drafted_with_the_reading_decided()
    {
        var file = Temp(".csv", Photographs);
        try
        {
            var (rules, _) = SourceReadings.AddTo(new ProjectManifest(), "photographs", Reading, true);
            var source = rules!.RulesOf("photographs")!;
            var drafted = OutputProfiles.ForReading(OutputProfiles.Draft(ExportProfiler.Profile(file), []), source, rules.Contexts);
            string? As(string field) => drafted.Row(field)?.As;
            Assert.Equal((OutputKinds.Id, OutputKinds.Title, OutputKinds.Year), (As("Number"), As("Title"), As("Date")));
            Assert.Equal((OutputKinds.Names, OutputKinds.Names, OutputKinds.Names), (As("Photographer"), As("Sitters"), As("Place")));
            Assert.Equal(OutputKinds.Statement, As("Notes"));
            Assert.Equal(LinkedArtNet.Vocabulary.Aat.Note.Id, drafted.Row("Notes")!.Kind!.Id);
            Assert.Equal((OutputKinds.Maker, OutputKinds.Subject, OutputKinds.Subject), (As("photographsperson"), As("photographsplace"), As("photographssubject")));
            Assert.Empty(drafted.Undecided);

            // a person decides rows; the reading then changes: what the reading set follows it, what the person decided stays
            var decided = drafted with { Rows = [.. drafted.Rows.Select(r => r.Field == "photographsplace" ? r with { As = OutputKinds.Place } : r)] };
            var (changedRules, _) = SourceReadings.AddTo(rules, "photographs", [new("Title", "number"), new("Photographer", "person", "surname-first")], true);
            var changed = OutputProfiles.ForReading(decided, changedRules!.RulesOf("photographs")!, changedRules.Contexts);
            Assert.Equal((null, OutputKinds.Id, null, null, null), (changed.Row("Number")!.As, changed.Row("Title")!.As, changed.Row("Date")!.As, changed.Row("Sitters")!.As, changed.Row("Notes")!.As));
            Assert.Equal((OutputKinds.Names, OutputKinds.Place), (changed.Row("Photographer")!.As, changed.Row("photographsplace")!.As));
            Assert.Null(changed.Row("Subject")!.As);
            Assert.Null(changed.Row("Place")!.As);
        }
        finally { File.Delete(file); }
    }
}

[Collection("postgres")]
public class SourceReadingCollectTests(PostgresFixture pg)
{
    [PostgresFact]
    public async Task A_delimited_file_is_collected_by_its_confirmed_reading_and_collected_again()
    {
        var ds = "csv-" + Guid.NewGuid().ToString("N")[..6];
        var folder = Path.Combine(Path.GetTempPath(), "csv-collect-" + ds);
        Directory.CreateDirectory(folder);
        try
        {
            var store = pg.Store;
            var now = DateTimeOffset.UtcNow;
            var (rules, _) = SourceReadings.AddTo(MarcKnowledge.Manifest(), "photographs", SourceReadingTests.Reading, columns: true);
            await store.UpsertProjectAsync(new Project(ds, "Photographs", null, $"https://data.example.org/{ds}/", rules!.ToJson(), now, now));
            var file = Path.Combine(folder, "photographs.csv");
            await File.WriteAllTextAsync(file, SourceReadingTests.Photographs);

            (_, rules, _) = await ProjectRuns.SavedAsync(store, ds);
            var first = await ProjectRuns.CollectAsync(store, ds, rules, file, "photographs", "one", create: true);
            Assert.Equal(("source", 3, 1, 9), (first.Rules, first.Report.Records, first.Report.Repeated, first.Report.Created));
            var keys = await store.StringKeysAsync(ds);
            long Id(string context, string text) => keys[(context, StringKey.Normalise(text))];
            Assert.Equal(9, keys.Count);
            // a cell of several names is several strings, each in the record; the record is known by its number, with its title and year
            var brook = await store.ExamplesForAsync(Id("photographsperson", "Brook, Tom"), 10);
            Assert.Equal([("P1", "Harvest, \"the last load\"", "1934"), ("P3", "Undated", "")], brook.Select(x => (x.RecordId, x.Title ?? "", x.Date ?? "")).Order());
            Assert.Equal(["P2"], (await store.ExamplesForAsync(Id("photographssubject", "Horses"), 10)).Select(x => x.RecordId));
            Assert.Equal(["P2"], (await store.ExamplesForAsync(Id("photographsplace", "Wells, Somerset"), 10)).Select(x => x.RecordId));
            Assert.Equal([("photographs", 3, 0)], (await store.RecordSystemsAsync(ds)).Select(s => (s.System, s.Records, s.Gone)));

            // the same file again: nothing new, nothing gone
            var again = await ProjectRuns.CollectAsync(store, ds, rules, file, "photographs", "two", create: true);
            Assert.Equal((3, 0, first.Report.Occurrences, first.Report.Occurrences), (again.Report.Records, again.Report.Created, again.Report.Occurrences, again.Cleared));
            Assert.Equal([("photographs", 3, 0)], (await store.RecordSystemsAsync(ds)).Select(s => (s.System, s.Records, s.Gone)));

            // a changed file: a row gone, a sitter added to another
            await File.WriteAllTextAsync(file, SourceReadingTests.Photographs.Replace("P3,Undated,no date,\"Brook, Tom\",\"Combe, Ruth\",Bath,,\r\n", "").Replace("\"Fenn, Ada\",,\"Wells", "\"Fenn, Ada\",\"Pym, Jo\",\"Wells"));
            var changed = await ProjectRuns.CollectAsync(store, ds, rules, file, "photographs", "three", create: true);
            Assert.Equal((2, 1), (changed.Report.Records, changed.Report.Created));
            Assert.Equal([("photographs", 3, 1)], (await store.RecordSystemsAsync(ds)).Select(s => (s.System, s.Records, s.Gone)));
            keys = await store.StringKeysAsync(ds);
            Assert.Equal(["P2"], (await store.ExamplesForAsync(Id("photographsperson", "Pym, Jo"), 10)).Select(x => x.RecordId));
            Assert.Equal(["P1"], (await store.ExamplesForAsync(Id("photographsperson", "Brook, Tom"), 10)).Select(x => x.RecordId));
        }
        finally { Directory.Delete(folder, true); }
    }
}
