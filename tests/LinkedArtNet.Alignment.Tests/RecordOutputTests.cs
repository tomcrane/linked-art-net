using LinkedArtNet.Alignment.Reconciliation;
using System.Text.Json;
using System.Text.RegularExpressions;
using LinkedArtNet.Alignment.Import;
using LinkedArtNet.Alignment.Output;

namespace LinkedArtNet.Alignment.Tests;

/// <summary>
/// A project's output profile and the record documents written by it (step 4): what a field becomes is a row a person decides;
/// nothing is left out by accident, and what is not placed is counted.
/// </summary>
public class RecordOutputTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "la-out-" + Guid.NewGuid().ToString("N"));
    public RecordOutputTests() => Directory.CreateDirectory(_folder);
    public void Dispose() { try { Directory.Delete(_folder, true); } catch (IOException) { } }

    private const string Notes = @"^\(([A-Z]+)\) (.*)$";

    private string Export()
    {
        var path = Path.Combine(_folder, "export.xml");
        File.WriteAllText(path, """
            <?xml version="1.0" encoding="utf-8"?>
            <records>
              <record ID="A1"><title>A sale of pictures</title><author>Hawkes, Dean (editor)</author><keywords>Country homes--England</keywords><year>1935</year>
                <shelf>LS1</shelf><shelf>LS2</shelf><accno>B1</accno><accno>B2</accno><entered>1 Jan 2001</entered>
                <notes>(SEL) G H Stuart-Bunning Esq || (COP) Signed by the author || (ZZZ) never seen before || no code here</notes></record>
              <record ID="A2"><title>*A working record</title><shelf>LS1</shelf></record>
              <record ID="A3"><title>Another book</title><author>Nobody Known</author><status>MISSING</status></record>
              <record ID="A4"><title>A third book</title><author>Nobody Known</author></record>
            </records>
            """);
        return path;
    }

    private static OutputProfile Profile() => new()
    {
        System = "library", WorkPath = "library/work/", CopyPath = "library/object/",
        Coded = [new("notes", "||", Notes)],
        LeaveOut = [new("title", StartsWith: "*", Reason: "a working record"), new("status", Is: "MISSING", Reason: "missing")],
        Rows =
        [
            new("@ID", As: OutputKinds.Id), new("title", As: OutputKinds.Title), new("author", As: OutputKinds.Maker, RoleInBrackets: true),
            new("keywords", As: OutputKinds.Subject), new("year", As: OutputKinds.Year),
            new("shelf", As: OutputKinds.Location, On: "copy", Administrative: true), new("accno", As: OutputKinds.Accession, On: "copy", Administrative: true),
            new("entered"),   // nobody has decided
            new("notes", "SEL", As: OutputKinds.Statement, Kind: new("http://vocab.getty.edu/aat/300027200", "Note"), Label: "Seller"),
            new("notes", "COP", As: OutputKinds.Statement, Kind: new("http://vocab.getty.edu/aat/300027200", "Note"), On: "copy"),
        ],
        Roles = { ["editor"] = new("http://vocab.getty.edu/aat/300025526", "editor", "Creation") },
    };

    private static Task<IReadOnlyList<RecordName>> Names(string dataset, string system, string record, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<RecordName>>(record switch
        {
            "A1" =>
            [
                new("author", 1, "Hawkes, Dean (editor)", "https://data.example.org/x/person/h1", EntityClass.Person, "Hawkes, Dean", false, "vote"),
                new("keywords", 2, "Country homes--England", "https://data.example.org/x/concept/c1", EntityClass.Type, "Country homes--England", false, "composite"),
                new("keywords", 3, "England", "https://data.example.org/x/place/p1", EntityClass.Place, "England", true, "exact-name"),
            ],
            _ => [new("author", 1, "Nobody Known", null, null, null, false, null)],
        });

    private JsonElement Read(string relative) => JsonDocument.Parse(File.ReadAllText(Path.Combine(_folder, "out", relative.Replace('/', Path.DirectorySeparatorChar)))).RootElement;

    [Fact]
    public async Task A_record_is_a_work_and_a_copy_for_each_place_it_is_kept_and_what_is_not_placed_is_counted()
    {
        var report = await new RecordOutput(Names).WriteAsync("x", "https://data.example.org/x/", Profile(), Export(), Path.Combine(_folder, "out"));

        Assert.Equal(4, report.Read);
        Assert.Equal(2, report.Written);
        Assert.Equal(1, report.LeftOut["a working record"]);
        Assert.Equal(1, report.LeftOut["missing"]);

        var work = Read("library/work/A1.json");
        Assert.Equal("LinguisticObject", work.GetProperty("type").GetString());
        Assert.Equal("https://data.example.org/x/library/work/A1", work.GetProperty("id").GetString());
        // the maker is the entity the store decided, with the part played beside the name
        var part = work.GetProperty("created_by").GetProperty("part")[0];
        Assert.Equal("https://data.example.org/x/person/h1", part.GetProperty("carried_out_by")[0].GetProperty("id").GetString());
        Assert.Equal("http://vocab.getty.edu/aat/300025526", part.GetProperty("classified_as")[0].GetProperty("id").GetString());
        // about the heading whole; its part (itself an entity) is reached through the heading's own document
        Assert.Equal("https://data.example.org/x/concept/c1", Assert.Single(work.GetProperty("about").EnumerateArray()).GetProperty("id").GetString());
        Assert.StartsWith("1935", work.GetProperty("used_for")[0].GetProperty("timespan").GetProperty("begin_of_the_begin").GetString());
        var seller = Assert.Single(work.GetProperty("referred_to_by").EnumerateArray());
        Assert.Equal("G H Stuart-Bunning Esq", seller.GetProperty("content").GetString());
        Assert.Equal("Seller", seller.GetProperty("identified_by")[0].GetProperty("content").GetString());

        // two shelves, two accession numbers: two copies, addressed as the first converter addressed them, each carrying the work
        var copy = Read("library/object/A1/accno_B1.json");
        Assert.Equal("HumanMadeObject", copy.GetProperty("type").GetString());
        Assert.Equal("https://data.example.org/x/library/work/A1", copy.GetProperty("carries")[0].GetProperty("id").GetString());
        Assert.Contains(copy.GetProperty("identified_by").EnumerateArray(), i => i.GetProperty("content").GetString() == "B1");
        Assert.Equal("Signed by the author", copy.GetProperty("referred_to_by")[0].GetProperty("content").GetString());
        Assert.True(File.Exists(Path.Combine(_folder, "out", "library", "object", "A1", "accno_B2.json")));
        // no shelf given: one copy all the same
        Assert.True(File.Exists(Path.Combine(_folder, "out", "library", "object", "A4", "1.json")));

        // said, not silent: the row nobody decided, the code and the uncoded part the profile does not know, the name with no entity
        Assert.Equal(1, report.NotPlaced["entered: undecided"].Count);
        Assert.Equal(1, report.NotPlaced["notes (ZZZ): not in the profile"].Count);
        Assert.Equal(1, report.NotPlaced["notes (no code): not in the profile"].Count);
        Assert.Equal(1, report.NotPlaced["author: a name with no entity yet"].Count);
    }

    [Fact]
    public async Task Another_use_leaves_out_what_is_administrative_and_keeps_the_copies_and_their_addresses()
    {
        await new RecordOutput(Names).WriteAsync("x", "https://data.example.org/x/", Profile(), Export(), Path.Combine(_folder, "out"), use: "discovery");
        var copy = Read("library/object/A1/accno_B1.json");
        Assert.DoesNotContain(copy.GetProperty("identified_by").EnumerateArray(), i => i.GetProperty("content").GetString() == "B1");
        Assert.True(File.Exists(Path.Combine(_folder, "out", "library", "object", "A1", "accno_B2.json")));
    }

    [Fact]
    public void A_drafted_profile_has_every_field_and_every_code_undecided_and_is_read_back_as_written()
    {
        var export = Export();
        var draft = OutputProfiles.Draft(ExportProfiler.Profile(export), [new("notes", "||", Notes)]);
        Assert.All(draft.Rows, r => Assert.Null(r.As));
        Assert.Contains(draft.Rows, r => r.Field == "title" && r.Code is null && r.Records == 4);
        Assert.DoesNotContain(draft.Rows, r => r.Field == "notes" && r.Code is null);   // a coded field's rows are its codes
        Assert.Equal(["", "COP", "SEL", "ZZZ"], draft.Rows.Where(r => r.Field == "notes").Select(r => r.Code!).Order(StringComparer.Ordinal));

        var path = Path.Combine(_folder, "profile.json");
        var decided = draft with { Rows = [.. draft.Rows.Select(r => r.Field == "title" ? r with { As = OutputKinds.Title } : r)] };
        decided.Write(path);
        var back = OutputProfile.Read(path);
        Assert.Equal(OutputKinds.Title, back.Row("title")!.As);
        Assert.Equal(draft.Rows.Count - 1, back.Undecided.Count());
        Assert.Contains("UNDECIDED", OutputProfiles.Text(back));
    }

    [Fact]
    public void A_profile_is_kept_with_the_projects_rules_and_comes_back_whole_with_its_tables_found_whatever_the_case()
    {
        var withLanguage = Profile();
        withLanguage.Languages["ENG"] = new("http://vocab.getty.edu/aat/300388277");
        var rules = new LinkedArtNet.Alignment.Reconciliation.ProjectManifest { Output = { ["library"] = withLanguage } };
        var back = LinkedArtNet.Alignment.Reconciliation.ProjectManifest.FromJson(rules.ToJson());
        var profile = back.Output["library"];
        Assert.Equal(Profile().Rows.Count, profile.Rows.Count);
        Assert.Equal("Seller", profile.Row("notes", "SEL")!.Label);
        Assert.True(profile.Row("author")!.RoleInBrackets);
        Assert.Equal("Creation", profile.RoleOf("Editor")!.Activity);
        Assert.NotNull(profile.LanguageOf("eng"));
        // rules written before there was an output profile read as having none
        Assert.Empty(LinkedArtNet.Alignment.Reconciliation.ProjectManifest.FromJson("{}").Output);
    }

    [Fact]
    public async Task One_named_in_a_role_is_a_maker_or_what_the_work_is_about_by_the_table_then_the_records_own_subjects_then_a_persons_word()
    {
        var export = Path.Combine(_folder, "roles.xml");
        File.WriteAllText(export, """
            <?xml version="1.0" encoding="utf-8"?>
            <records>
              <record ID="A1"><title>A catalogue of a painter's show</title><persauthorfull>Old, Painter (artist)</persauthorfull><persauthorfull>Writer, A. (author)</persauthorfull><keywords>Old, Painter--Exhibitions</keywords></record>
              <record ID="A2"><title>A book the painter drew for</title><persauthorfull>Old, Painter (artist)</persauthorfull><keywords>Normandy</keywords></record>
              <record ID="A3"><title>An author who is also the subject</title><persauthorfull>Writer, A. (author)</persauthorfull><keywords>Writer, A.</keywords></record>
            </records>
            """);
        const string old = "https://data.example.org/x/person/old", writer = "https://data.example.org/x/person/writer", heading = "https://data.example.org/x/concept/h", normandy = "https://data.example.org/x/place/n";
        Task<IReadOnlyList<RecordName>> Named(string d, string s, string r, CancellationToken ct) => Task.FromResult<IReadOnlyList<RecordName>>(r switch
        {
            // the heading is a concept whole; its part, the person, is a name of the record too, under it
            "A1" => [new("persauthorfull", 1, "Old, Painter (artist)", old, EntityClass.Person, "Old, Painter", false), new("persauthorfull", 2, "Writer, A. (author)", writer, EntityClass.Person, "Writer, A.", false),
                     new("keywords", 3, "Old, Painter--Exhibitions", heading, EntityClass.Type, "Old, Painter--Exhibitions", false), new("keywords", 3, "Old, Painter", old, EntityClass.Person, "Old, Painter", true)],
            "A2" => [new("persauthorfull", 1, "Old, Painter (artist)", old, EntityClass.Person, "Old, Painter", false), new("keywords", 2, "Normandy", normandy, EntityClass.Place, "Normandy", false)],
            _ => [new("persauthorfull", 1, "Writer, A. (author)", writer, EntityClass.Person, "Writer, A.", false), new("keywords", 2, "Writer, A.", writer, EntityClass.Person, "Writer, A.", false)],
        });
        var rows = new List<OutputRow> { new("@ID", As: OutputKinds.Id), new("title", As: OutputKinds.Title), new("keywords", As: OutputKinds.Subject), new("persauthorfull", As: OutputKinds.Maker, RoleInBrackets: true) };
        OutputProfile P(bool rule, Dictionary<string, Dictionary<string, string>>? said = null) => new()
        {
            Rows = rows, RolesOfEntities = said ?? [],
            Roles = new() { ["artist"] = new("http://vocab.getty.edu/aat/300025103", "artist", "Creation", rule), ["author"] = new("http://vocab.getty.edu/aat/300025492", "author", "Creation") },
        };
        string[] Makers(string file) => Read(file).TryGetProperty("created_by", out var c) ? [.. c.GetProperty("part").EnumerateArray().Select(p => p.GetProperty("carried_out_by")[0].GetProperty("id").GetString()!)] : [];
        string[] About(string file) => Read(file).TryGetProperty("about", out var a) ? [.. a.EnumerateArray().Select(x => x.GetProperty("id").GetString()!)] : [];
        var folder = Path.Combine(_folder, "out");

        // the table alone: everyone named as an artist made the work
        await new RecordOutput(Named).WriteAsync("x", "https://data.example.org/x/", P(rule: false), export, folder);
        Assert.Equal([old, writer], Makers("work/A1.json"));
        Assert.Equal([heading], About("work/A1.json"));

        // the rule: the record's own subject heading names the artist, so the work is about them; with no such heading they made it;
        // a role the rule is not on for is untouched, and a subject is never written twice
        var report = await new RecordOutput(Named).WriteAsync("x", "https://data.example.org/x/", P(rule: true), export, folder);
        Assert.Equal([writer], Makers("work/A1.json"));
        Assert.Equal([old, heading], About("work/A1.json"));
        Assert.Equal([old], Makers("work/A2.json"));
        Assert.Equal([writer], Makers("work/A3.json"));
        Assert.Equal([writer], About("work/A3.json"));
        Assert.Equal(1, report.Placed["persauthorfull: a role written as what the work is about, the record's subjects naming them too (artist)"]);

        // a word in the profile on one entity is over both
        await new RecordOutput(Named).WriteAsync("x", "https://data.example.org/x/", P(rule: true, new() { [old] = new() { ["artist"] = "Creation" } }), export, folder);
        Assert.Equal([old, writer], Makers("work/A1.json"));
    }

    [Fact]
    public async Task A_record_number_that_passes_an_ISBNs_check_is_written_as_an_ISBN_too_where_the_profile_says_the_catalogue_did_so()
    {
        var export = Path.Combine(_folder, "isbn.xml");
        File.WriteAllText(export, """
            <?xml version="1.0" encoding="utf-8"?>
            <records>
              <record ID="0300104723"><title>Passes the check</title></record>
              <record ID="0300104724"><title>Has the form, fails the check</title></record>
              <record ID="0713437707"><title>States its 13-digit form</title><isbn>978-0-7134-3770-6</isbn></record>
              <record ID="D10686"><title>The catalogue's own number</title></record>
            </records>
            """);
        var rows = new List<OutputRow> { new("@ID", As: OutputKinds.Id), new("title", As: OutputKinds.Title), new("isbn", As: OutputKinds.Identifier, Kind: new("http://vocab.getty.edu/aat/300417443", "ISBN")) };
        Task<IReadOnlyList<RecordName>> None(string d, string s, string r, CancellationToken ct) => Task.FromResult<IReadOnlyList<RecordName>>([]);
        int Isbns(string file) => Read(file).GetProperty("identified_by").EnumerateArray().Count(i => i.TryGetProperty("classified_as", out var c) && c.EnumerateArray().Any(k => k.GetProperty("id").GetString()!.EndsWith("300417443")));

        var report = await new RecordOutput(None).WriteAsync("x", "https://data.example.org/x/", new OutputProfile { Rows = rows, RecordNumberMayBeIsbn = true }, export, Path.Combine(_folder, "out"));
        Assert.Equal(1, Isbns("work/0300104723.json"));
        Assert.Equal(0, Isbns("work/0300104724.json"));
        Assert.Equal(1, Isbns("work/0713437707.json"));          // its own, not a second
        Assert.Equal(0, Isbns("work/D10686.json"));
        Assert.Equal(1, report.Placed["record number: written as an ISBN too"]);
        Assert.Equal(1, report.Placed["record number: has an ISBN's form and fails its check digit (not written as an ISBN)"]);
        Assert.Equal(1, report.Placed["record number: the ISBN the record already states"]);

        // a profile that does not say so writes no ISBN from a record number
        await new RecordOutput(None).WriteAsync("x", "https://data.example.org/x/", new OutputProfile { Rows = rows }, export, Path.Combine(_folder, "out"));
        Assert.Equal(0, Isbns("work/0300104723.json"));
    }

    [Fact]
    public async Task Accession_numbers_in_a_note_go_to_the_copies_only_where_it_can_be_told_which()
    {
        var export = Path.Combine(_folder, "acn.xml");
        File.WriteAllText(export, """
            <?xml version="1.0" encoding="utf-8"?>
            <records>
              <record ID="B1"><title>One copy</title><notes>(ACN) 2014.0683 All</notes></record>
              <record ID="B2"><title>Two copies, two numbers</title><shelf>LS1</shelf><shelf>LS2</shelf><notes>(ACN) 2001.1, 2001.2 Archive</notes></record>
              <record ID="B3"><title>Two copies, three numbers</title><shelf>LS1</shelf><shelf>LS2</shelf><notes>(ACN) 1, 2, 3</notes></record>
              <record ID="B4"><title>Filler</title></record>
            </records>
            """);
        var profile = new OutputProfile
        {
            Coded = [new("notes", "||", Notes)], AccessionNoteWords = ["All", "Archive"],
            Rows = [new("@ID", As: OutputKinds.Id), new("title", As: OutputKinds.Title), new("shelf", As: OutputKinds.Location, On: "copy"), new("notes", "ACN", As: OutputKinds.AccessionNote, On: "copy")],
        };
        Task<IReadOnlyList<RecordName>> None(string d, string s, string r, CancellationToken ct) => Task.FromResult<IReadOnlyList<RecordName>>([]);
        var report = await new RecordOutput(None).WriteAsync("x", "https://data.example.org/x/", profile, export, Path.Combine(_folder, "out"));
        bool Has(string file, string number) => Read(file).TryGetProperty("identified_by", out var ids) && ids.EnumerateArray().Any(i => i.GetProperty("type").GetString() == "Identifier" && i.GetProperty("content").GetString() == number);
        Assert.True(Has("object/B1/1.json", "2014.0683 All"));          // one copy: the note whole, as the first converter wrote it
        Assert.True(Has("object/B2/accloc_LS1.json", "2001.1"));
        Assert.True(Has("object/B2/accloc_LS2.json", "2001.2"));
        Assert.False(Has("object/B3/accloc_LS1.json", "1"));
        Assert.Equal(1, report.NotPlaced["accession numbers in a note: more numbers than copies, not shared out"].Count);
    }

    [Fact]
    public async Task A_field_whose_values_are_of_several_kinds_has_a_row_for_each_and_a_copy_is_kept_in_a_place_of_the_table()
    {
        var export = Path.Combine(_folder, "class.xml");
        File.WriteAllText(export, """
            <?xml version="1.0" encoding="utf-8"?>
            <records>
              <record ID="C1"><title>A pamphlet</title><class>(PAMPHLET)</class><class>IN PROCESS - SOMEONE</class><class>708.2 LON</class><shelf>LS1</shelf></record>
              <record ID="C2"><title>Elsewhere</title><shelf>ZZ</shelf></record>
              <record ID="C3"><title>Filler</title></record>
              <record ID="C4"><title>Filler</title></record>
            </records>
            """);
        var profile = new OutputProfile
        {
            Rows =
            [
                new("@ID", As: OutputKinds.Id), new("title", As: OutputKinds.Title), new("shelf", As: OutputKinds.Location, On: "copy"),
                new("class", As: OutputKinds.Identifier, Kind: new("http://vocab.getty.edu/aat/300435444", "Class")),     // the rest: written first, tried last
                new("class", As: OutputKinds.Medium, Matches: @"^\(?PAMPHLET\)?$"),
                new("class", As: OutputKinds.Nothing, Matches: "^IN PROCESS", Reason: "housekeeping"),
            ],
            Media = { ["(PAMPHLET)"] = new(Copy: new("http://vocab.getty.edu/aat/300220572", "Pamphlet")) },
            Locations = { ["LS1"] = new("place/LS1", "Library Store 1") }, LocationsWithin = new("place/home", "The library"),
        };
        Task<IReadOnlyList<RecordName>> None(string d, string s, string r, CancellationToken ct) => Task.FromResult<IReadOnlyList<RecordName>>([]);
        var report = await new RecordOutput(None).WriteAsync("x", "https://data.example.org/x/", profile, export, Path.Combine(_folder, "out"));

        var work = Read("work/C1.json");
        Assert.Contains(work.GetProperty("identified_by").EnumerateArray(), i => i.GetProperty("content").GetString() == "708.2 LON");
        Assert.DoesNotContain(work.GetProperty("identified_by").EnumerateArray(), i => i.GetProperty("content").GetString()!.StartsWith("IN PROCESS"));
        var copy = Read("object/C1/accloc_LS1.json");
        Assert.Equal("Pamphlet", copy.GetProperty("classified_as")[0].GetProperty("_label").GetString());
        Assert.Equal("https://data.example.org/x/place/LS1", copy.GetProperty("current_location").GetProperty("id").GetString());
        // the place has a document of its own, within the one all the library's places lie in
        Assert.Equal("https://data.example.org/x/place/home", Read("place/LS1.json").GetProperty("part_of")[0].GetProperty("id").GetString());
        Assert.True(File.Exists(Path.Combine(_folder, "out", "place", "home.json")));
        Assert.Equal(1, report.NotPlaced["a copy's location: not in the profile's table of places"].Count);
    }

    [Fact]
    public async Task A_MARC_record_is_written_by_rows_of_tag_and_subfields_and_its_names_by_the_rows_of_what_they_were_gathered_as()
    {
        var export = Path.Combine(_folder, "marc.xml");
        File.WriteAllText(export, """
            <?xml version="1.0" encoding="UTF-8"?>
            <collection xmlns="http://www.loc.gov/MARC21/slim">
              <record><leader>00000nam a2200000 a 4500</leader>
                <controlfield tag="001">M1</controlfield>
                <datafield tag="041" ind1=" " ind2=" "><subfield code="a">fre</subfield><subfield code="a">eng</subfield></datafield>
                <datafield tag="110" ind1="2" ind2=" "><subfield code="a">Bonhams (Firm)</subfield></datafield>
                <datafield tag="245" ind1="1" ind2="0"><subfield code="a">Fine jewellery :</subfield><subfield code="b">the property of a lady /</subfield><subfield code="c">Bonhams.</subfield></datafield>
                <datafield tag="264" ind1=" " ind2="1"><subfield code="a">London :</subfield><subfield code="b">Bonhams,</subfield><subfield code="c">2015.</subfield></datafield>
                <datafield tag="500" ind1=" " ind2=" "><subfield code="a">Title from cover.</subfield></datafield>
                <datafield tag="655" ind1=" " ind2="7"><subfield code="a">Auction catalogs.</subfield><subfield code="2">lcgft</subfield></datafield>
                <datafield tag="999" ind1=" " ind2=" "><subfield code="a">local</subfield></datafield>
              </record>
            </collection>
            """);
        Assert.True(ExportProfiler.IsMarc(export));
        var draft = OutputProfiles.Draft(ExportProfiler.Profile(export), []);
        Assert.Contains(draft.Rows, r => r.Field == "245" && r.Code == "b");
        var profile = OutputProfiles.MarcDefaults(draft, MarcKnowledge.Readings.Select(r => r.Reading)) with { Languages = new() { ["fre"] = new("http://vocab.getty.edu/aat/300388306"), ["eng"] = new("http://vocab.getty.edu/aat/300388277") } };
        Assert.Equal(OutputKinds.Title, profile.Row("245", "ab")!.As);          // the subfields of a title taken together
        Assert.Equal(OutputKinds.Names, profile.Row("110", "a")!.As);           // read by the alignment
        Assert.Equal(OutputKinds.Genre, profile.Row("genre")!.As);
        Assert.Null(profile.Row("999", "a")!.As);                               // a library's own field: for a person

        Task<IReadOnlyList<RecordName>> Names(string d, string s, string r, CancellationToken ct) => Task.FromResult<IReadOnlyList<RecordName>>(
        [
            new("body", 1, "Bonhams (Firm)", "https://data.example.org/x/group/b1", EntityClass.Group, "Bonhams", false, "vote"),
            new("genre", 2, "Auction catalogs", "https://data.example.org/x/concept/g1", EntityClass.Type, "Auction catalogs", false, "exact-name"),
            new("owner", 3, "A Lady", "https://data.example.org/x/person/o1", EntityClass.Person, "A Lady", false, "minted"),
        ]);
        var report = await new RecordOutput(Names).WriteAsync("x", "https://data.example.org/x/", profile, export, Path.Combine(_folder, "out"));

        var work = Read("work/M1.json");
        Assert.Equal("Fine jewellery : the property of a lady", work.GetProperty("_label").GetString());     // the punctuation that ends the element gone
        Assert.Equal(2, work.GetProperty("language").GetArrayLength());                                      // each subfield a value
        Assert.Equal("https://data.example.org/x/group/b1", work.GetProperty("created_by").GetProperty("part")[0].GetProperty("carried_out_by")[0].GetProperty("id").GetString());
        Assert.Contains(work.GetProperty("classified_as").EnumerateArray(), t => t.GetProperty("id").GetString() == "https://data.example.org/x/concept/g1");
        Assert.StartsWith("2015", work.GetProperty("used_for")[0].GetProperty("timespan").GetProperty("begin_of_the_begin").GetString());
        Assert.Equal("Title from cover.", work.GetProperty("referred_to_by")[0].GetProperty("content").GetString());   // a statement as written
        Assert.Equal(1, report.NotPlaced["245 (c): undecided"].Count);
        Assert.Equal(1, report.NotPlaced["999 (a): undecided"].Count);
        Assert.Equal(1, report.NotPlaced["owner: names with no row of the profile saying what they are to the record"].Count);
    }

    [Fact]
    public void A_kept_version_is_compared_with_the_one_before_by_its_marks_and_a_look_of_a_part_is_not_kept()
    {
        string Folder(string name, params (string Path, string Json)[] documents)
        {
            var folder = Path.Combine(_folder, name);
            foreach (var (path, json) in documents)
            {
                var file = Path.Combine(folder, path.Replace('/', Path.DirectorySeparatorChar) + ".json");
                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                File.WriteAllText(file, json);
            }
            return folder;
        }
        const string Plain = """{"type":"Person","_label":"A"}""", Aligned = """{"type":"Person","_label":"A","equivalent":[{"id":"http://vocab.getty.edu/ulan/1"}]}""";
        var first = Folder("v1", ("person/a", Plain), ("person/b", Plain), ("person/c", Plain), ("library/work/1", """{"type":"LinguisticObject"}"""), ("library/object/1/1", """{"type":"HumanMadeObject"}"""));
        var second = Folder("v2", ("person/a", Aligned), ("person/b", Plain), ("person/d", Plain), ("library/work/1", """{"type":"LinguisticObject"}"""), ("library/object/1/1", """{"type":"HumanMadeObject","x":1}"""));

        // nothing says what the folder holds: not kept; nor a run of a part
        Assert.NotNull(OutputVersion.RunsOf(first).Refusal);
        OutputVersion.RecordRun(first, "_entities", new { command = "write-entities", limit = 10 });
        Assert.Contains("only a part", OutputVersion.RunsOf(first).Refusal);
        OutputVersion.RecordRun(first, "_entities", new { command = "write-entities", limit = (int?)null, written = 3 });
        Assert.Null(OutputVersion.RunsOf(first).Refusal);

        var file = Path.Combine(_folder, "one.version.json");
        OutputVersion.Make(first, "x", "the first").Write(file);
        var before = OutputVersion.Read(file);
        Assert.Equal(5, before.Documents.Count);
        Assert.Single(before.Runs);
        var change = VersionChange.Between(before, OutputVersion.Make(second, "x", null));
        Assert.Equal(["person/a"], change.GainedIdentifier);
        Assert.Equal(["person/c"], change.GoneDocuments);
        Assert.Equal(["person/d"], change.AddedDocuments);
        Assert.Equal(1, change.Changed["library/object"]);       // counted under its first two folders where the first holds few
        Assert.Equal(1, change.Same["library/work"]);
        Assert.Equal(1, change.Same["person"]);
        Assert.Contains("person/c  ->  person/b", change.Text(before, before, new Dictionary<string, string> { ["person/c"] = "person/b" }));
    }

    [Fact]
    public async Task A_role_that_is_not_a_part_in_making_the_work_goes_to_the_copy_the_publishing_or_the_subject()
    {
        var export = Path.Combine(_folder, "roles.xml");
        File.WriteAllText(export, """
            <?xml version="1.0" encoding="utf-8"?>
            <records>
              <record ID="R1"><title>A bound book</title><shelf>LS1</shelf><shelf>LS2</shelf></record>
              <record ID="R2"><title>Filler</title></record><record ID="R3"><title>Filler</title></record><record ID="R4"><title>Filler</title></record>
            </records>
            """);
        var profile = new OutputProfile
        {
            Rows = [new("@ID", As: OutputKinds.Id), new("title", As: OutputKinds.Title), new("shelf", As: OutputKinds.Location, On: "copy"), new("author", As: OutputKinds.Maker, RoleInBrackets: true)],
            Roles =
            {
                ["printer"] = new("http://vocab.getty.edu/aat/300025733", "printer", "Production"), ["former owner"] = new("http://id.loc.gov/vocabulary/relators/fmo", "former owner", "Provenance"),
                ["publisher"] = new("http://vocab.getty.edu/aat/300025574", "publisher", "Activity"), ["bookseller"] = new("http://vocab.getty.edu/aat/300025244", "bookseller", "Publication"),
                ["addressee"] = new("http://id.loc.gov/vocabulary/relators/rcp", "addressee", "Other"),
            },
        };
        static RecordName N(int at, string raw, string id) => new("author", at, raw, "https://data.example.org/x/" + id, id.StartsWith("group") ? EntityClass.Group : EntityClass.Person, raw[..raw.IndexOf(" (")], false, "vote");
        Task<IReadOnlyList<RecordName>> Names(string d, string s, string r, CancellationToken ct) => Task.FromResult<IReadOnlyList<RecordName>>(r != "R1" ? [] :
        [
            N(1, "Heitz, Johann (printer)", "person/p1"), N(2, "Taunton School (Former owner)", "group/o1"), N(3, "Bell & Sons (Publisher)", "group/b1"),
            N(4, "Bell, John (bookseller)", "person/s1"), N(5, "Repton, Humphry (addressee)", "person/a1"),
        ]);
        var writer = new RecordOutput(Names);
        var report = await writer.WriteAsync("x", "https://data.example.org/x/", profile, export, Path.Combine(_folder, "out"));
        Assert.DoesNotContain(report.NotPlaced.Keys, k => k.Contains("role"));

        var work = Read("work/R1.json");
        Assert.False(work.TryGetProperty("created_by", out _));                                   // none of them made the work
        var publishing = work.GetProperty("used_for")[0];
        Assert.Equal("https://data.example.org/x/group/b1", publishing.GetProperty("carried_out_by")[0].GetProperty("id").GetString());
        Assert.False(publishing.TryGetProperty("part", out _));                                    // the schema allows an activity under used_for no parts
        var selling = work.GetProperty("used_for")[1];                                             // the bookseller's: a second activity, of the role's kind
        Assert.Equal("bookseller", selling.GetProperty("classified_as")[0].GetProperty("_label").GetString());
        Assert.Equal("https://data.example.org/x/person/s1", selling.GetProperty("carried_out_by")[0].GetProperty("id").GetString());
        Assert.Equal("https://data.example.org/x/person/a1", work.GetProperty("about")[0].GetProperty("id").GetString());
        foreach (var place in new[] { "LS1", "LS2" })                                             // every copy
        {
            var copy = Read($"object/R1/accloc_{place}.json");
            var made = copy.GetProperty("produced_by").GetProperty("part")[0];
            Assert.Equal("printer", made.GetProperty("classified_as")[0].GetProperty("_label").GetString());
            Assert.Equal("https://data.example.org/x/person/p1", made.GetProperty("carried_out_by")[0].GetProperty("id").GetString());
            Assert.Contains(copy.GetProperty("referred_to_by").EnumerateArray(), st => st.GetProperty("content").GetString() == "Taunton School (Former owner)"
                && st.GetProperty("classified_as")[0].GetProperty("_label").GetString() == "Provenance Statement");
        }
        Assert.Equal(5, writer.Named.Count);                                                      // what an output of only the named entities writes
    }

    [Fact]
    public async Task Two_fields_are_written_as_one_and_the_second_alone_is_counted()
    {
        var export = Path.Combine(_folder, "series.xml");
        File.WriteAllText(export, """
            <?xml version="1.0" encoding="utf-8"?>
            <records>
              <record ID="S1"><title>One</title><series>Studies in British Art</series><seriesno>17</seriesno></record>
              <record ID="S2"><title>Two</title><series>Studies in British Art</series><seriesno></seriesno></record>
              <record ID="S3"><title>Three</title><series></series><seriesno>4</seriesno></record>
              <record ID="S4"><title>Four</title><series></series><seriesno></seriesno></record>
            </records>
            """);
        var profile = new OutputProfile
        {
            Rows =
            [
                new("@ID", As: OutputKinds.Id), new("title", As: OutputKinds.Title),
                new("series", As: OutputKinds.Name, Kind: new("http://vocab.getty.edu/aat/300417214", "Series title"), Then: "seriesno", ThenWith: ", number "),
                new("seriesno", As: OutputKinds.Joined, Then: "series"),
            ],
        };
        Task<IReadOnlyList<RecordName>> None(string d, string s, string r, CancellationToken ct) => Task.FromResult<IReadOnlyList<RecordName>>([]);
        var report = await new RecordOutput(None).WriteAsync("x", "https://data.example.org/x/", profile, export, Path.Combine(_folder, "out"));
        Assert.Contains(Read("work/S1.json").GetProperty("identified_by").EnumerateArray(), n => n.GetProperty("content").GetString() == "Studies in British Art, number 17");
        Assert.Contains(Read("work/S2.json").GetProperty("identified_by").EnumerateArray(), n => n.GetProperty("content").GetString() == "Studies in British Art");
        Assert.Equal(1, report.NotPlaced["seriesno: written with series, and the record has none"].Count);
        Assert.Single(report.NotPlaced);
    }

    [Fact]
    public void A_project_may_say_the_shape_of_its_addresses_and_one_with_no_class_in_it_does_not_say_the_class()
    {
        var usual = new ProjectManifest().Scheme("https://data.example.org/x/");
        Assert.StartsWith("https://data.example.org/x/person/", usual.Mint(EntityClass.Person));
        Assert.Equal(EntityClass.Type, usual.ClassOf("https://data.example.org/x/concept/abc"));

        var neutral = ProjectManifest.FromJson(new ProjectManifest { Addresses = new() { ["*"] = "entity", ["place"] = "place" } }.ToJson()).Scheme("https://data.example.org/x/");
        Assert.StartsWith("https://data.example.org/x/entity/", neutral.Mint(EntityClass.Person));
        Assert.StartsWith("https://data.example.org/x/entity/", neutral.Mint(EntityClass.Group));
        Assert.StartsWith("https://data.example.org/x/place/", neutral.Mint(EntityClass.Place));
        Assert.Null(neutral.ClassOf("https://data.example.org/x/entity/abc"));            // a person that becomes a group keeps a true address
        Assert.Equal(EntityClass.Place, neutral.ClassOf("https://data.example.org/x/place/abc"));
    }

    [Fact]
    public async Task A_series_is_a_text_of_its_own_that_the_work_is_a_part_of_and_its_number_an_identifier_on_the_work()
    {
        var export = Path.Combine(_folder, "series2.xml");
        File.WriteAllText(export, """
            <?xml version="1.0" encoding="utf-8"?>
            <records>
              <record ID="S1"><title>One</title><series>Studies in British Art</series><seriesno>17</seriesno><collation>200 p. ; 24 cm.</collation></record>
              <record ID="S2"><title>Two</title><series>Studies in British art.</series><seriesno></seriesno><collation></collation></record>
              <record ID="S3"><title>Three</title><series>Another series</series><seriesno></seriesno><collation></collation><link>http://site.example.org/three [AVAILABLE ON THE WEBSITE. CLICK HERE]|</link></record>
            </records>
            """);
        var profile = new OutputProfile
        {
            SeriesPath = "library/series/",
            Rows =
            [
                new("link", As: OutputKinds.Access, Matches: @"(?i)\[AVAILABLE ON"),
                new("@ID", As: OutputKinds.Id), new("title", As: OutputKinds.Title),
                new("series", As: OutputKinds.Series, Then: "seriesno", ThenWith: ", number "),
                new("seriesno", As: OutputKinds.Joined, Then: "series"),
                new("collation", As: OutputKinds.Statement, Kind: new("http://vocab.getty.edu/aat/300435452", "Physical Statement"), On: "copy"),
            ],
        };
        Task<IReadOnlyList<RecordName>> None(string d, string s, string r, CancellationToken ct) => Task.FromResult<IReadOnlyList<RecordName>>([]);
        var report = await new RecordOutput(None).WriteAsync("x", "https://data.example.org/x/", profile, export, Path.Combine(_folder, "out"));
        Assert.Empty(report.NotPlaced);

        var one = Read("work/S1.json");
        var series = one.GetProperty("part_of")[0];
        Assert.Equal("LinguisticObject", series.GetProperty("type").GetString());
        var address = series.GetProperty("id").GetString()!;
        Assert.StartsWith("https://data.example.org/x/library/series/studies-in-british-art-", address);
        Assert.Equal(address, Read("work/S2.json").GetProperty("part_of")[0].GetProperty("id").GetString());         // two spellings that differ in capitals and a full stop: one series
        Assert.NotEqual(address, Read("work/S3.json").GetProperty("part_of")[0].GetProperty("id").GetString());
        // the number: an identifier on the work, named with the series as the catalogue wrote it; the series is no longer a name of the work
        var number = one.GetProperty("identified_by").EnumerateArray().Single(i => i.GetProperty("content").GetString() == "17");
        Assert.Equal("Identifier", number.GetProperty("type").GetString());
        Assert.Equal("Studies in British Art, number 17", number.GetProperty("identified_by")[0].GetProperty("content").GetString());
        Assert.DoesNotContain(one.GetProperty("identified_by").EnumerateArray(), n => n.GetProperty("content").GetString()!.StartsWith("Studies"));
        // the series has a document of its own, named as first met
        var doc = Read(address["https://data.example.org/x/".Length..] + ".json");
        Assert.Equal("Studies in British Art", doc.GetProperty("_label").GetString());
        Assert.Equal("LinguisticObject", doc.GetProperty("type").GetString());
        // an address with words after it in one field: the address is where the online copy is read, the words its note
        var online = Read("digital/S3/1.json");
        Assert.Equal("http://site.example.org/three", online.GetProperty("access_point")[0].GetProperty("id").GetString());
        Assert.Equal("AVAILABLE ON THE WEBSITE. CLICK HERE", online.GetProperty("referred_to_by")[0].GetProperty("content").GetString());
        Assert.False(Directory.Exists(Path.Combine(_folder, "out", "object", "S3")));
        // pages and size are said of the copy, not of the work
        Assert.False(one.TryGetProperty("referred_to_by", out _));
        Assert.Equal("200 p. ; 24 cm.", Read("object/S1/1.json").GetProperty("referred_to_by")[0].GetProperty("content").GetString());
    }

    [Fact]
    public async Task An_address_where_the_text_is_read_online_is_a_digital_copy_and_any_other_address_a_statement()
    {
        var export = Path.Combine(_folder, "online.xml");
        File.WriteAllText(export, """
            <?xml version="1.0" encoding="UTF-8"?>
            <collection xmlns="http://www.loc.gov/MARC21/slim">
              <record><leader>00000nam a2200000 a 4500</leader>
                <controlfield tag="001">D1</controlfield>
                <datafield tag="245" ind1="1" ind2="0"><subfield code="a">The oak interior.</subfield></datafield>
                <datafield tag="300" ind1=" " ind2=" "><subfield code="a">1 online resource (324 PDF pages) :</subfield><subfield code="b">illustrations.</subfield></datafield>
                <datafield tag="490" ind1="1" ind2=" "><subfield code="a">Sale catalogues ;</subfield><subfield code="v">no. 22</subfield></datafield>
                <datafield tag="856" ind1="4" ind2="0"><subfield code="u">http://files.example.org/D1.pdf</subfield><subfield code="z">Full text PDF</subfield></datafield>
                <datafield tag="856" ind1="4" ind2="2"><subfield code="u">http://prices.example.org/D1.pdf</subfield><subfield code="z">Check for price list</subfield></datafield>
              </record>
              <record><leader>00000nam a2200000 a 4500</leader>
                <controlfield tag="001">D2</controlfield>
                <datafield tag="245" ind1="1" ind2="0"><subfield code="a">On paper only.</subfield></datafield>
                <datafield tag="300" ind1=" " ind2=" "><subfield code="a">20 pages</subfield></datafield>
              </record>
            </collection>
            """);
        var draft = OutputProfiles.MarcDefaults(OutputProfiles.Draft(ExportProfiler.Profile(export), []), MarcKnowledge.Readings.Select(r => r.Reading));
        Assert.Equal("copy", draft.Rows.Single(r => r.Field == "300").On);                    // MARC itself settles that pages and size are the copy's
        var access = new Concept("http://vocab.getty.edu/aat/300133046", "Access Statement");
        var profile = draft with
        {
            Rows =
            [
                .. draft.Rows.Where(r => r.Field is not ("490" or "856")),
                new("490", "av", As: OutputKinds.Series),
                new("856", "uz", As: OutputKinds.Access, Matches: "(?i)full ?text"),
                new("856", "uz", As: OutputKinds.Statement, Kind: access),
            ],
        };
        Task<IReadOnlyList<RecordName>> None(string d, string s, string r, CancellationToken ct) => Task.FromResult<IReadOnlyList<RecordName>>([]);
        var report = await new RecordOutput(None).WriteAsync("x", "https://data.example.org/x/", profile, export, Path.Combine(_folder, "out"));
        Assert.Empty(report.NotPlaced);
        Assert.Equal(2, report.Copies);

        // the record that is only online: no copy on a shelf; a digital object that carries the work, read at the address
        Assert.False(Directory.Exists(Path.Combine(_folder, "out", "object", "D1")));
        var online = Read("digital/D1/1.json");
        Assert.Equal("DigitalObject", online.GetProperty("type").GetString());
        Assert.Equal("https://data.example.org/x/work/D1", online.GetProperty("digitally_carries")[0].GetProperty("id").GetString());
        Assert.Equal("http://files.example.org/D1.pdf", online.GetProperty("access_point")[0].GetProperty("id").GetString());
        Assert.Equal("DigitalObject", online.GetProperty("access_point")[0].GetProperty("type").GetString());
        var said = online.GetProperty("referred_to_by").EnumerateArray().Select(s => s.GetProperty("content").GetString()).ToList();
        Assert.Contains("1 online resource (324 PDF pages) : illustrations.", said);              // its extent is the copy's
        Assert.Contains("Full text PDF", said);
        Assert.False(File.Exists(Path.Combine(_folder, "out", "digital", "D1", "2.json")));       // the price list is not a copy of the work
        var work = Read("work/D1.json");
        Assert.Equal("http://prices.example.org/D1.pdf Check for price list", work.GetProperty("referred_to_by").EnumerateArray().Single().GetProperty("content").GetString());
        // a MARC series: the title its first subfield, the number the other
        Assert.StartsWith("https://data.example.org/x/series/sale-catalogues-", work.GetProperty("part_of")[0].GetProperty("id").GetString());
        Assert.Contains(work.GetProperty("identified_by").EnumerateArray(), i => i.GetProperty("content").GetString() == "no. 22");
        // the record with no address is a copy on a shelf as before
        Assert.Equal("HumanMadeObject", Read("object/D2/1.json").GetProperty("type").GetString());
    }

    [Fact]
    public void Copies_are_addressed_by_accession_number_then_by_place_then_counted()
    {
        Assert.Equal(["1"], RecordOutput.CopyKeys([], ["B1"]));
        Assert.Equal(["accno_B1", "accno_B2"], RecordOutput.CopyKeys(["LS1", "LS1"], ["B1", "B2"]));
        Assert.Equal(["accloc_LS1", "accloc_UO"], RecordOutput.CopyKeys(["LS1", "UO"], ["B1"]));
        Assert.Equal(["1", "2"], RecordOutput.CopyKeys(["LS1", "LS1"], []));
        Assert.Equal([("SEL", "A seller"), ("", "loose text")], OutputProfiles.Parts("(SEL) A seller || loose text", "||", new Regex(Notes)));
    }

    [Fact]
    public void A_record_is_left_out_whole_only_when_a_rule_of_the_profile_says_so()
    {
        var profile = new OutputProfile { LeaveOut = [new("class", Is: "PHOTOGRAPHIC ARCHIVE", Loosely: true, Reason: "the photographs", AndField: "corpauthor", AndStartsWith: "Paul Mellon"), new("class", StartsWith: "JOURNALS", Loosely: true, Reason: "a journal")] };
        Assert.Equal("the photographs", RecordOutput.LeftOut(profile, [("class", "(Photographic Archive)"), ("corpauthor", "Paul Mellon Centre")]));
        Assert.Null(RecordOutput.LeftOut(profile, [("class", "(Photographic Archive)"), ("corpauthor", "Courtauld Institute")]));
        Assert.Equal("a journal", RecordOutput.LeftOut(profile, [("class", "Journals - current")]));
        Assert.Null(RecordOutput.LeftOut(profile, [("class", "708.2 LON")]));
    }
}
