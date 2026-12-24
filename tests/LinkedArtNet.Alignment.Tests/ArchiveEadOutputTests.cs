using System.Text.Json;
using LinkedArtNet.Alignment.Output;
using LinkedArtNet.Alignment.Store;

namespace LinkedArtNet.Alignment.Tests;

/// <summary>
/// An archive read from EAD written as Linked Art: the same documents as for the first archive system (levels as sets, items as
/// objects, each a member of the level above), with the level above taken from the file's own nesting, the prose under the
/// archive's headings, the date from its machine form, a creator apart from what a description is about, a number of a record
/// of another source as a link, and the project's rules for what is left out read by the reader's names of the fields.
/// </summary>
public sealed class ArchiveEadOutputTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "archive-ead-out-" + Guid.NewGuid().ToString("n"));

    public ArchiveEadOutputTests() => Directory.CreateDirectory(_folder);
    public void Dispose() { try { Directory.Delete(_folder, true); } catch (IOException) { } }

    private string Export()
    {
        var path = Path.Combine(_folder, "papers.xml");
        File.WriteAllText(path, """
            <?xml version="1.0" encoding="UTF-8"?>
            <ead>
              <eadheader><eadid>papers</eadid></eadheader>
              <archdesc level="collection">
                <did>
                  <unitid>QP</unitid><unittitle>Papers of Ottoline Quillfeather</unittitle><unitdate normal="1890/1930">1890-1930</unitdate>
                  <physdesc><extent>3 boxes</extent></physdesc><repository>The Wibblesham Record Office</repository>
                  <origination><persname>Quillfeather, Ottoline, 1868-1941</persname></origination>
                </did>
                <bioghist><p>She drew.</p></bioghist>
                <scopecontent><p>Letters and notebooks.</p></scopecontent>
                <controlaccess><geogname>Wibblesham (England)</geogname></controlaccess>
                <dsc>
                  <c level="series">
                    <did><unitid>LETTERS</unitid><unittitle>Correspondence</unittitle><unitdate>about the turn of the century</unitdate></did>
                    <scopecontent><p>Letters from <persname>Zennor Pellow</persname>.</p></scopecontent>
                    <c level="file">
                      <did><unittitle>Letters, 1901</unittitle><unitdate normal="1901">1901</unitdate></did>
                      <c level="item">
                        <did><unitid>L/1</unitid><unittitle>To Mr. Pellow</unittitle><unitdate normal="1901-05-03">3 May 1901</unitdate></did>
                        <relatedmaterial><p>The book she writes of is in the library: <bibref><title>A book</title> <num type="library">b1</num></bibref>, and see box <num>7</num>.</p></relatedmaterial>
                      </c>
                      <c level="Item">
                        <did><unitid>L/2</unitid><unittitle>A drawing</unittitle><origination><persname>Pellow, Zennor</persname></origination></did>
                      </c>
                    </c>
                  </c>
                  <c level="series">
                    <did><unitid>CLOSED</unitid><unittitle>Enquiries</unittitle></did>
                    <accessrestrict><p>Closed until 2054.</p></accessrestrict>
                    <c level="file"><did><unitid>CLOSED/1</unitid><unittitle>Letters from researchers</unittitle></did></c>
                  </c>
                </dsc>
              </archdesc>
            </ead>
            """);
        return path;
    }

    private const string B = "https://data.example.org/x/";
    private static readonly List<string> Asked = [];

    private static Task<IReadOnlyList<RecordName>> Names(string dataset, string system, string record, CancellationToken ct)
    {
        lock (Asked) Asked.Add(system);
        return Task.FromResult<IReadOnlyList<RecordName>>(record switch
        {
            "QP" => [new("creator", 1, "Quillfeather, Ottoline, 1868-1941", B + "person/p9", EntityClass.Person, "Ottoline Quillfeather", false),
                     new("names", 2, "Wibblesham (England)", B + "place/w1", EntityClass.Place, "Wibblesham", false)],
            "LETTERS" => [new("text", 3, "Zennor Pellow", B + "person/p1", EntityClass.Person, "Zennor Pellow", false)],
            "L/2" => [new("creator", 4, "Pellow, Zennor", B + "person/p1", EntityClass.Person, "Zennor Pellow", false)],
            _ => [],
        });
    }

    private JsonElement Read(string relative) => JsonDocument.Parse(File.ReadAllText(Path.Combine(_folder, "out", "archive", relative.Replace('/', Path.DirectorySeparatorChar)))).RootElement;

    private static string? Note(JsonElement doc, string heading) => doc.TryGetProperty("referred_to_by", out var notes)
        ? notes.EnumerateArray().Where(s => s.TryGetProperty("identified_by", out var n) && n[0].GetProperty("content").GetString() == heading).Select(s => s.GetProperty("content").GetString()).FirstOrDefault() : null;

    [Fact]
    public async Task Each_level_is_a_set_in_the_level_the_file_nests_it_in_and_an_item_is_an_object()
    {
        var others = new Dictionary<string, (string, string?)> { ["B1"] = (B + "library/text/b1", "A book") };
        var report = await new ArchiveOutput(Names) { SourceSystem = "papers", OtherRecords = others }.WriteAsync("x", B, Export(), Path.Combine(_folder, "out"));
        Assert.Equal((7, 5, 2, 1), (report.Read, report.Sets, report.Items, report.NoParent));
        lock (Asked) Assert.Contains("papers", Asked);

        // the top: a set, its creator who made or gathered it, its place what it is about, its prose under the archive's headings
        var top = Read("set/QP.json");
        Assert.Equal(("Set", "Papers of Ottoline Quillfeather"), (top.GetProperty("type").GetString(), top.GetProperty("_label").GetString()));
        Assert.Contains(top.GetProperty("identified_by").EnumerateArray(), i => i.GetProperty("content").GetString() == "QP");
        Assert.Equal(B + "person/p9", top.GetProperty("created_by").GetProperty("carried_out_by")[0].GetProperty("id").GetString());
        Assert.Equal([B + "place/w1"], top.GetProperty("about").EnumerateArray().Select(a => a.GetProperty("id").GetString()));
        Assert.Equal("Letters and notebooks.", Note(top, "Scope and content"));
        Assert.Equal("She drew.", Note(top, "Administrative or biographical history"));
        Assert.Equal("3 boxes", Note(top, "Extent"));
        Assert.Equal(B + "archive", top.GetProperty("member_of")[0].GetProperty("id").GetString());   // who keeps it: one set of the whole
        Assert.Contains("Wibblesham Record Office", Read("../archive.json").GetProperty("_label").GetString());
        var span = top.GetProperty("members_exemplified_by")[0].GetProperty("produced_by").GetProperty("timespan");
        Assert.StartsWith("1890-01-01", span.GetProperty("begin_of_the_begin").GetString());
        Assert.StartsWith("1930-12-31", span.GetProperty("end_of_the_end").GetString());

        // the level above is the one the file nests it in, whatever the references are; a date that cannot be read is kept as written
        var series = Read("set/LETTERS.json");
        Assert.Equal(B + "archive/set/QP", series.GetProperty("member_of")[0].GetProperty("id").GetString());
        Assert.Equal("about the turn of the century", Note(series, "Dates"));
        Assert.False(series.TryGetProperty("members_exemplified_by", out _));
        Assert.Equal([B + "person/p1"], series.GetProperty("about").EnumerateArray().Select(a => a.GetProperty("id").GetString()));   // a name tagged in its prose
        var file = Read("set/LETTERS__1_.json");   // no reference of its own: its place under the series
        Assert.Equal(B + "archive/set/LETTERS", file.GetProperty("member_of")[0].GetProperty("id").GetString());
        Assert.StartsWith("Zennor Pellow (from LETTERS, Correspondence)", Note(file, "Names given at a level above this one"));

        // an item: an object in its file, its date a day; the library's record it gives the number of is a link, and its prose stays
        var letter = Read("item/L_1.json");
        Assert.Equal("HumanMadeObject", letter.GetProperty("type").GetString());
        Assert.Equal(B + "archive/set/LETTERS__1_", letter.GetProperty("member_of")[0].GetProperty("id").GetString());
        Assert.StartsWith("1901-05-03", letter.GetProperty("produced_by").GetProperty("timespan").GetProperty("begin_of_the_begin").GetString());
        var link = Assert.Single(letter.GetProperty("attributed_by").EnumerateArray());
        Assert.Equal(B + "library/text/b1", link.GetProperty("assigned")[0].GetProperty("id").GetString());
        Assert.Equal(1, report.Related);
        Assert.Contains("b1", Note(letter, "Related material"));

        // an item's creator is who made it; "Item" in capitals is an item too
        var drawing = Read("item/L_2.json");
        Assert.Equal(B + "person/p1", drawing.GetProperty("produced_by").GetProperty("carried_out_by")[0].GetProperty("id").GetString());
        Assert.False(drawing.TryGetProperty("carries", out _));
        Assert.DoesNotContain(report.NotPlaced.Keys, k => !k.StartsWith("names:", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_rule_on_a_field_as_the_reader_names_it_leaves_a_description_out_with_everything_under_it()
    {
        LeaveOut[] rules = [new("accessrestrict", StartsWith: "Closed", Reason: "closed")];
        var report = await new ArchiveOutput(Names) { LeaveOut = rules }.WriteAsync("x", B, Export(), Path.Combine(_folder, "out"));
        Assert.Equal(new Dictionary<string, int> { ["closed"] = 1 }, report.LeftOutWhole);
        Assert.Equal((1, 2, 5), (report.AboveLeftOut, report.LeftOutCount, report.Read));
        Assert.False(File.Exists(Path.Combine(_folder, "out", "archive", "set", "CLOSED.json")));
        Assert.False(File.Exists(Path.Combine(_folder, "out", "archive", "set", "CLOSED_1.json")));
        Assert.True(File.Exists(Path.Combine(_folder, "out", "archive", "set", "LETTERS.json")));
    }

    /// <summary>What a page shows before a rule is saved is what the writer then leaves out: one piece of code makes both.</summary>
    [Fact]
    public async Task What_the_rules_leave_out_is_found_by_the_code_the_writer_uses_and_the_two_agree()
    {
        var (read, make) = await ArchiveOutput.ReadAsync(Export());
        var (records, order) = ArchiveOutput.Once(read);
        IReadOnlyList<ArchiveOutput.LeftOutDescription> Left(params LeaveOut[] rules) => ArchiveOutput.LeftOutOf(records, order, make, rules);
        string[] Refs(IEnumerable<ArchiveOutput.LeftOutDescription> left) => [.. left.Select(l => l.Under is null ? l.Reference : $"{l.Reference} under {l.Under}")];

        Assert.Empty(Left());
        // starts with: the series, and the file beneath it with it
        var closed = new LeaveOut("accessrestrict", StartsWith: "Closed", Reason: "closed");
        Assert.Equal(["CLOSED", "CLOSED/1 under CLOSED"], Refs(Left(closed)));
        // is exactly: only a value that is the whole of it
        Assert.Empty(Left(new LeaveOut("accessrestrict", Is: "Closed", Reason: "closed")));
        Assert.Equal(["CLOSED", "CLOSED/1 under CLOSED"], Refs(Left(new LeaveOut("accessrestrict", Is: "Closed until 2054.", Reason: "closed"))));
        // has no value: the descriptions with no date of their own, each for itself (a rule that holds for one is not "beneath")
        var undated = Left(new LeaveOut("date", Blank: true, Reason: "undated"));
        Assert.Equal(["L/2", "CLOSED", "CLOSED/1"], Refs(undated));
        // is anything but: everything that is not an item, and the items go with what they sit beneath
        var notItems = Left(new LeaveOut("level", IsNot: "item", Reason: "not an item"));
        Assert.Contains(notItems, l => l.Reference == "QP" && l.Under is null);
        Assert.Contains(notItems, l => l.Reference == "L/1" && l.Under is not null);
        Assert.Equal(order.Count, notItems.Count);
        // the top description: everything goes, each under the top or a nearer one the rule holds for
        var top = Left(new LeaveOut("level", Is: "collection", Reason: "the whole"));
        Assert.Equal(order.Count, top.Count);
        Assert.Equal("QP", Assert.Single(top, l => l.Under is null).Reference);
        Assert.DoesNotContain(ArchiveOutput.Above("QP", records, make), records.ContainsKey);
        // of two rules, a description is counted under the first that holds for it, and what sits beneath goes with that rule
        var two = Left(new LeaveOut("level", Is: "file", Reason: "files"), closed);
        Assert.Equal(0, two.Single(l => l.Reference == "CLOSED/1").Rule);
        Assert.Null(two.Single(l => l.Reference == "CLOSED/1").Under);
        Assert.Equal(1, two.Single(l => l.Reference == "CLOSED").Rule);

        // the writer's report says the same counts
        foreach (var rules in new LeaveOut[][] { [closed], [new("date", Blank: true, Reason: "undated")], [new("level", Is: "file", Reason: "files"), closed] })
        {
            var left = Left(rules);
            var report = await new ArchiveOutput(Names) { LeaveOut = rules }.WriteAsync("x", B, Export(), Path.Combine(_folder, "out-" + Guid.NewGuid().ToString("n")));
            Assert.Equal(left.Count(l => l.Under is null), report.LeftOutWhole!.Values.Sum());
            Assert.Equal(left.Count(l => l.Under is not null), report.AboveLeftOut);
            Assert.Equal(order.Count - left.Count, report.Read);
            foreach (var (reason, count) in report.LeftOutWhole) Assert.Equal(left.Count(l => l.Under is null && rules[l.Rule].Reason == reason), count);
        }
        Assert.Equal("Conditions governing access", ArchiveOutput.HeadingOf(make, "accessrestrict"));
        Assert.Equal("accessrestrict starts \"Closed\"", closed.Words());
    }

    [Fact]
    public void A_date_as_a_machine_reads_it_is_a_span_from_the_start_of_the_first_to_the_end_of_the_last()
    {
        Assert.Null(ArchiveOutput.Normal("1900/1901/1902"));
        Assert.Null(ArchiveOutput.Normal("19000101"));
        Assert.Null(ArchiveOutput.Normal("1901/1900"));
        Assert.Null(ArchiveOutput.Normal("1900-02-30"));
        Assert.NotNull(ArchiveOutput.Normal("1894-03/1895"));
        Assert.NotNull(ArchiveOutput.Normal("1900-01-08"));
    }
}
