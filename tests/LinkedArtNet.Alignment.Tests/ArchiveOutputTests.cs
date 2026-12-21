using System.Text.Json;
using LinkedArtNet.Alignment.Output;
using LinkedArtNet.Alignment.Store;

namespace LinkedArtNet.Alignment.Tests;

/// <summary>An archive's descriptions as Linked Art: levels as sets, items as objects, each a member of the level above.</summary>
public sealed class ArchiveOutputTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "archive-out-" + Guid.NewGuid().ToString("n"));

    public ArchiveOutputTests() => Directory.CreateDirectory(_folder);
    public void Dispose() { try { Directory.Delete(_folder, true); } catch (IOException) { } }

    [Fact]
    public async Task What_the_projects_rules_leave_out_is_no_document_and_what_sits_under_it_goes_with_it()
    {
        var export = Export();
        File.WriteAllText(export, File.ReadAllText(export)
            .Replace("<RefNo>AB/1</RefNo>", "<RefNo>AB/1</RefNo><CatalogueStatus>Draft</CatalogueStatus>")
            .Replace("<RefNo>AB/1/1</RefNo>", "<RefNo>AB/1/1</RefNo><CatalogueStatus>Catalogued</CatalogueStatus>")
            .Replace("<RefNo>AB/1/1/1</RefNo>", "<RefNo>AB/1/1/1</RefNo><CatalogueStatus>Catalogued</CatalogueStatus><Group>OWN RECORDS</Group>")
            .Replace("<RefNo>AB/1/1/2</RefNo>", "<RefNo>AB/1/1/2</RefNo><CatalogueStatus>Catalogued</CatalogueStatus>")
            .Replace("<RefNo>AB</RefNo>", "<RefNo>AB</RefNo><CatalogueStatus>Catalogued</CatalogueStatus>")
            .Replace("</DScribeDatabase>", "<DScribeRecord><RefNo>T1</RefNo><Title>A test</Title><CatalogueStatus>Catalogued</CatalogueStatus></DScribeRecord></DScribeDatabase>"));
        LeaveOut[] rules =
        [
            new("CatalogueStatus", IsNot: "Catalogued", Reason: "not finished"),
            new("Level", Blank: true, Reason: "no level"),
            new("Group", Is: "OWN RECORDS", Reason: "the keeper's own records"),
        ];
        var report = await new ArchiveOutput(Names) { LeaveOut = rules }.WriteAsync("x", "https://data.example.org/x/", export, Path.Combine(_folder, "out"));

        Assert.Equal(1, report.Read);
        Assert.Equal(new Dictionary<string, int> { ["no level"] = 1, ["not finished"] = 1, ["the keeper's own records"] = 1 }, report.LeftOutWhole);
        Assert.Equal(2, report.AboveLeftOut);
        Assert.Equal(5, report.LeftOutCount);
        foreach (var gone in new[] { "set/AB_1.json", "set/T1.json", "item/AB_1_1_1.json", "set/AB_1_1.json", "item/AB_1_1_2.json" })
            Assert.False(File.Exists(Path.Combine(_folder, "out", "archive", gone.Replace('/', Path.DirectorySeparatorChar))), gone);
        // what sits under the draft series goes with it
        Assert.True(File.Exists(Path.Combine(_folder, "out", "archive", "set", "AB.json")));
        Assert.Contains("descriptions left out whole by the project's rules: 5", report.Summary());
    }

    private string Export()
    {
        static string R(string refNo, string level, string title, string more = "") =>
            $"<DScribeRecord><RecordType>Component</RecordType><RefNo>{refNo}</RefNo><Title>{title}</Title><Level>{level}</Level>{more}</DScribeRecord>";
        var path = Path.Combine(_folder, "archive.xml");
        File.WriteAllText(path, "<?xml version=\"1.0\"?><DScribeDatabase>"
            + R("AB", "Collection", "The papers of A. B&eacute;", "<Date>1900-1950</Date><Extent>3 boxes</Extent><Modifier>someone</Modifier><Thumbnail>AB.jpg</Thumbnail>")
            + R("AB/1", "Series", "Letters about a painter", "<RelatedNameCode>P1</RelatedNameCode><Description>Letters.</Description>")
            + R("AB/1/1", "File", "Letters, first bundle", "<Date>some time</Date><URL>http://catalogue.example.org/search?searchterm=d12&amp;Fields=%40</URL><URL>https://example.org/guides/a-painter</URL>")
            + R("AB/1/1/1", "Item", "Letter", "<Date>3 May 1921</Date>")
            + R("AB/1/1/2", "Item", "Letter to a friend", "<RelatedNameCode>P2</RelatedNameCode>")
            + "</DScribeDatabase>");
        return path;
    }

    private static Task<IReadOnlyList<RecordName>> Names(string dataset, string system, string record, CancellationToken ct) => Task.FromResult<IReadOnlyList<RecordName>>(record switch
    {
        "AB" => [new("creator", 1, "A. Bé", "https://data.example.org/x/person/p9", EntityClass.Person, "Bé, A.", false)],
        "AB/1" => [new("names", 1, "Painter; A", "https://data.example.org/x/person/p1", EntityClass.Person, "A Painter", false)],
        "AB/1/1/2" => [new("names", 1, "Friend; B", "https://data.example.org/x/person/p2", EntityClass.Person, "B Friend", false)],
        _ => [],
    });

    private JsonElement Read(string relative) => JsonDocument.Parse(File.ReadAllText(Path.Combine(_folder, "out", "archive", relative.Replace('/', Path.DirectorySeparatorChar)))).RootElement;

    [Fact]
    public async Task Levels_are_sets_items_are_objects_and_each_is_a_member_of_the_level_above()
    {
        var report = await new ArchiveOutput(Names).WriteAsync("x", "https://data.example.org/x/", Export(), Path.Combine(_folder, "out"));
        Assert.Equal((5, 3, 2, 1), (report.Read, report.Sets, report.Items, report.NoParent));

        var top = Read("set/AB.json");
        Assert.Equal("Set", top.GetProperty("type").GetString());
        Assert.Equal("The papers of A. Bé", top.GetProperty("_label").GetString());
        Assert.False(top.TryGetProperty("member_of", out _));   // the export names nobody as its keeper: no set of the whole
        Assert.Contains(top.GetProperty("classified_as").EnumerateArray(), c => c.GetProperty("id").GetString() == "http://vocab.getty.edu/aat/300404022");
        Assert.StartsWith("1900", top.GetProperty("members_exemplified_by")[0].GetProperty("produced_by").GetProperty("timespan").GetProperty("begin_of_the_begin").GetString());

        var series = Read("set/AB_1.json");
        Assert.Equal("https://data.example.org/x/archive/set/AB", series.GetProperty("member_of")[0].GetProperty("id").GetString());
        Assert.Equal("https://data.example.org/x/person/p1", series.GetProperty("about")[0].GetProperty("id").GetString());
        Assert.Contains(series.GetProperty("classified_as").EnumerateArray(), c => c.GetProperty("id").GetString() == "http://vocab.getty.edu/aat/300404023");
        Assert.Contains(series.GetProperty("classified_as").EnumerateArray(), c => c.GetProperty("_label").GetString() == "Series");

        var item = Read("item/AB_1_1_1.json");
        Assert.Equal("HumanMadeObject", item.GetProperty("type").GetString());
        Assert.Equal("https://data.example.org/x/archive/set/AB_1_1", item.GetProperty("member_of")[0].GetProperty("id").GetString());
        Assert.StartsWith("1921-05-03", item.GetProperty("produced_by").GetProperty("timespan").GetProperty("begin_of_the_begin").GetString());
    }

    [Fact]
    public async Task A_scant_item_is_told_the_names_of_a_level_above_as_a_note_and_claims_nothing_itself()
    {
        var report = await new ArchiveOutput(Names).WriteAsync("x", "https://data.example.org/x/", Export(), Path.Combine(_folder, "out"));
        Assert.Equal((2, 2), (report.AboutOwn, report.AboutFromAbove));   // the series and one item; the file and the other item from above

        var scant = Read("item/AB_1_1_1.json");
        Assert.False(scant.TryGetProperty("carries", out _));
        var note = Assert.Single(scant.GetProperty("referred_to_by").EnumerateArray(), s => s.GetProperty("identified_by")[0].GetProperty("content").GetString() == "Names given at a level above this one");
        Assert.Equal("A Painter (from AB/1, Letters about a painter)", note.GetProperty("content").GetString());

        // an item with a name of its own: the name is said of its text, a document of its own that the object carries
        var named = Read("item/AB_1_1_2.json");
        Assert.Equal("https://data.example.org/x/archive/text/AB_1_1_2", named.GetProperty("carries")[0].GetProperty("id").GetString());
        Assert.Equal("https://data.example.org/x/person/p2", Read("text/AB_1_1_2.json").GetProperty("about")[0].GetProperty("id").GetString());
        Assert.Equal(1, report.Texts);
    }

    [Fact]
    public async Task An_address_that_looks_up_a_record_of_the_project_is_a_link_to_it_and_any_other_is_a_web_page()
    {
        var others = new Dictionary<string, (string, string?)> { ["D12"] = ("https://data.example.org/x/library/work/D12", "A book about a painter") };
        var report = await new ArchiveOutput(Names) { OtherRecords = others }.WriteAsync("x", "https://data.example.org/x/", Export(), Path.Combine(_folder, "out"));
        Assert.Equal(1, report.Related);
        var file = Read("set/AB_1_1.json");
        var link = Assert.Single(file.GetProperty("attributed_by").EnumerateArray());
        Assert.Equal("https://data.example.org/x/library/work/D12", link.GetProperty("assigned")[0].GetProperty("id").GetString());
        Assert.Equal("A book about a painter", link.GetProperty("assigned")[0].GetProperty("_label").GetString());
        Assert.Equal("https://example.org/guides/a-painter", Assert.Single(file.GetProperty("subject_of").EnumerateArray()).GetProperty("digitally_carried_by")[0].GetProperty("access_point")[0].GetProperty("id").GetString());
        // with a keeper named, the tops are members of one set for the whole archive; a creator is said as written
        var export = Export();
        File.WriteAllText(export, File.ReadAllText(export).Replace("<Extent>3 boxes</Extent>", "<Extent>3 boxes</Extent><Repository>A Centre</Repository><CreatorName>A. Bé</CreatorName>"));
        await new ArchiveOutput(Names).WriteAsync("x", "https://data.example.org/x/", export, Path.Combine(_folder, "out"));
        Assert.Equal("https://data.example.org/x/archive", Read("set/AB.json").GetProperty("member_of")[0].GetProperty("id").GetString());
        // its creator, decided, is a link; it is not what the collection is about, and the name as written stays
        Assert.Equal("https://data.example.org/x/person/p9", Read("set/AB.json").GetProperty("created_by").GetProperty("carried_out_by")[0].GetProperty("id").GetString());
        Assert.False(Read("set/AB.json").TryGetProperty("about", out _));
        Assert.Equal("Archives: A Centre", JsonDocument.Parse(File.ReadAllText(Path.Combine(_folder, "out", "archive.json"))).RootElement.GetProperty("_label").GetString());
        Assert.Contains(Read("set/AB.json").GetProperty("referred_to_by").EnumerateArray(), s => s.GetProperty("content").GetString() == "A. Bé" && s.GetProperty("identified_by")[0].GetProperty("content").GetString() == "Creator");
        // its place among its fellows, as text that sorts
        Assert.Equal("AB/000001/000010", ArchiveOutput.SortValue("AB/1/10"));
        Assert.Contains(file.GetProperty("identified_by").EnumerateArray(), i => i.GetProperty("content").GetString() == "AB/000001/000001");
    }

    [Fact]
    public async Task What_is_housekeeping_is_left_out_and_what_has_no_place_is_counted()
    {
        var report = await new ArchiveOutput(Names).WriteAsync("x", "https://data.example.org/x/", Export(), Path.Combine(_folder, "out"));
        Assert.Equal(1, report.LeftOut["Modifier"]);
        Assert.Equal(1, report.NotPlaced["Thumbnail"].Count);
        Assert.Equal((2, 1), (report.DatesRead, report.DatesNotRead));
        // a date that is not read as a span is kept as written
        Assert.Contains(Read("set/AB_1_1.json").GetProperty("referred_to_by").EnumerateArray(), s => s.GetProperty("content").GetString() == "some time");
    }
}
