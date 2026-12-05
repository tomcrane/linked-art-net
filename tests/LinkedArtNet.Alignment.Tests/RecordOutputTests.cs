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
