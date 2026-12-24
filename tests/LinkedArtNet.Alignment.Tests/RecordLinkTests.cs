using System.Text.Json;
using LinkedArtNet.Alignment.Import;
using LinkedArtNet.Alignment.Output;
using LinkedArtNet.Alignment.Reconciliation;
using LinkedArtNet.Alignment.Store;

namespace LinkedArtNet.Alignment.Tests;

/// <summary>
/// A field said to hold THE NUMBER OF ANOTHER RECORD OF THE PROJECT: the reading knows the kind and gathers no names from
/// it, the dry run counts it, the table of what each field becomes drafts it as a link, and the written record is linked to
/// the record the number is of (a description of an archive, where the archive's writer puts it; a library's record), a
/// number no record has being kept as a note and counted.
/// </summary>
public sealed class RecordLinkTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "record-link-" + Guid.NewGuid().ToString("n"));
    public RecordLinkTests() => Directory.CreateDirectory(_folder);
    public void Dispose() { try { Directory.Delete(_folder, true); } catch (IOException) { } }

    private const string B = "https://data.example.org/x/";

    internal const string Slides = "Number,Title,Maker,Kept with\r\n" +
        "S1,The long border,\"Marsh, Edith\",QP/2/1; qp/2/1/3\r\n" +
        "S2,The kitchen garden,\"Marsh, Edith\",QP/77\r\n" +
        "S3,The yew walk,,QP/9/1 ; b1\r\n" +
        "S4,No reference,,\r\n";

    internal static readonly FieldChoice[] Reading =
        [new("Number", "number"), new("Title", "title"), new("Maker", "person", "surname-first"), new("Kept with", "reference", null, ";")];

    internal const string Papers = """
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

    private string File_(string name, string text) { var path = Path.Combine(_folder, name); File.WriteAllText(path, text); return path; }

    private static Task<IReadOnlyList<RecordName>> None(string d, string s, string r, CancellationToken ct) => Task.FromResult<IReadOnlyList<RecordName>>([]);

    [Fact]
    public void The_kind_is_one_a_field_can_be_and_may_hold_several_and_gathers_no_names()
    {
        string[] fields = ["Number", "Title", "Maker", "Kept with", "Also with"];
        Assert.Contains(SourceReadings.Kinds, k => k.Is == SourceReadings.Reference && k.Says == "the number of another record in this project");
        Assert.False(SourceReadings.IsName(SourceReadings.Reference));
        Assert.True(SourceReadings.MayHoldSeveral(SourceReadings.Reference));
        // any number of fields may be one; the mark is kept for it, as for names, and not for a title
        var tidy = SourceReadings.Tidy([new("Number", "number"), new("Title", "title", null, ";"), new("Kept with", "Reference", "surname-first", "and"), new("Also with", "reference")]);
        Assert.Null(SourceReadings.Wrong(tidy, fields));
        Assert.Equal([null, null, " and ", null], tidy.Select(c => c.Separator));
        Assert.All(tidy, c => Assert.Null(c.Names));

        // the rules: no reading and no context for the field, and the choice is kept with the others
        var (rules, contexts) = SourceReadings.Rules("slides", Reading, columns: true);
        Assert.DoesNotContain(rules.Readings, r => r.From == "Kept with");
        Assert.Equal(["slidesperson"], contexts.Keys);
        Assert.Contains(rules.Fields!, f => f is { Field: "Kept with", Is: "reference", Separator: ";" });
    }

    [Fact]
    public void A_dry_run_counts_the_numbers_and_says_which_are_records_only_where_it_is_told_the_records()
    {
        var file = File_("slides.csv", Slides);
        var trial = SourceReadings.Try(file, "slides", Reading);
        var kept = Assert.Single(trial.References);
        // three rows have a number; five different ones, a capital and a small letter being one
        Assert.Equal(("Kept with", 3, 5), (kept.Field, kept.Records, kept.Distinct));
        Assert.Equal(["QP/2/1", "qp/2/1/3", "QP/77", "QP/9/1", "b1"], kept.Examples);
        Assert.Null(kept.Found); Assert.Null(kept.NotFound);
        // no name comes of them
        Assert.Equal([("person", 1)], trial.Names.Select(n => (n.Kind, n.Distinct)));
        Assert.DoesNotContain(trial.First.SelectMany(r => r.Names), n => n.Values.Contains("QP/77"));

        string[] has = ["QP/2/1", "QP/2/1/3", "B1"];
        var looked = Assert.Single(SourceReadings.Looked(trial, n => has.Contains(n, StringComparer.OrdinalIgnoreCase)).References);
        Assert.Equal(3, looked.Found);
        Assert.Equal(["QP/77", "QP/9/1"], looked.NotFound);

        // the whole value one number, where no mark is said
        var whole = Assert.Single(SourceReadings.Try(file, "slides", [new("Number", "number"), new("Kept with", "reference")]).References);
        Assert.Equal(3, whole.Distinct);
        // a reading with no such field says nothing of them
        Assert.Empty(SourceReadings.Try(file, "slides", [new("Number", "number")]).References);
    }

    [Fact]
    public void The_table_drafts_the_field_as_a_link_and_resets_it_when_the_reading_changes()
    {
        var file = File_("slides.csv", Slides);
        var (rules, _) = SourceReadings.AddTo(new ProjectManifest(), "slides", Reading, true);
        var drafted = OutputProfiles.ForReading(OutputProfiles.Draft(ExportProfiler.Profile(file), []), rules!.RulesOf("slides")!, rules.Contexts);
        var row = drafted.Row("Kept with")!;
        Assert.Equal((OutputKinds.Link, "said to be the number of another record when the file's reading was confirmed"), (row.As, row.Reason));
        Assert.Null(row.Kind);
        Assert.Empty(drafted.Undecided);
        Assert.Contains(OutputKinds.Link, OutputProfiles.Offered);
        Assert.StartsWith("a link to another record of the project", OutputKinds.All[OutputKinds.Link]);

        // the field is no longer said to be one: undecided again
        var (changedRules, _) = SourceReadings.AddTo(rules, "slides", [new("Number", "number"), new("Title", "title")], true);
        var changed = OutputProfiles.ForReading(drafted, changedRules!.RulesOf("slides")!, changedRules.Contexts);
        Assert.Null(changed.Row("Kept with")!.As);
        // a link a PERSON chose for a field stays when the reading changes
        var chosen = drafted with { Rows = [.. drafted.Rows.Select(r => r.Field == "Title" ? r with { As = OutputKinds.Link, Reason = "the title is the other record's number" } : r)] };
        var kept = OutputProfiles.ForReading(chosen, changedRules.RulesOf("slides")!, changedRules.Contexts);
        Assert.Equal(OutputKinds.Link, kept.Row("Title")!.As);
    }

    [Fact]
    public async Task The_written_record_is_linked_to_the_records_its_numbers_are_of_and_keeps_a_number_no_record_has()
    {
        var csv = File_("slides.csv", Slides);
        var ead = File_("papers.xml", Papers);
        // where the archive's descriptions are written, found with the archive not written; what a rule leaves out is not among them
        var (descriptions, make) = await ArchiveOutput.ReadAsync(ead);
        var targets = ArchiveOutput.Addresses(B, descriptions, make, [new LeaveOut("accessrestrict", StartsWith: "Closed", Reason: "closed")]);
        Assert.Equal(["QP", "QP/2", "QP/2/1", "QP/2/1/3"], targets.Keys.Order(StringComparer.Ordinal));
        Assert.Equal(new LinkTarget(B + "archive/set/QP_2_1", "Planting plans", LinkTarget.Set), targets["QP/2/1"]);
        Assert.Equal(new LinkTarget(B + "archive/item/QP_2_1_3", "Plan of the long border", LinkTarget.Thing), targets["QP/2/1/3"]);
        // a record of another record source, as its writer addresses it
        targets["B1"] = new(B + "library/work/b1", "A book");

        var profile = new OutputProfile { System = "slides", WorkPath = "slides/work/", Rows = [new("Number", As: OutputKinds.Id), new("Title", As: OutputKinds.Title), new("Maker", As: OutputKinds.Nothing), new("Kept with", As: OutputKinds.Link)] };
        var marks = new Dictionary<string, string> { ["Kept with"] = ";" };
        var report = await new RecordOutput(None) { OtherRecords = targets, LinkMarks = marks }.WriteAsync("x", B, profile, csv, Path.Combine(_folder, "out"));
        Assert.Equal((4, 3, 2, "QP/77"), (report.Written, report.Links, report.NoRecord, report.NoRecordExample));

        JsonElement Read(string id) => JsonDocument.Parse(File.ReadAllText(Path.Combine(_folder, "out", "slides", "work", id + ".json"))).RootElement;
        static IEnumerable<(string Name, string Type, string Id, string Label)> Links(JsonElement doc) => !doc.TryGetProperty("attributed_by", out var by) ? [] :
            by.EnumerateArray().Select(a => (a.GetProperty("identified_by")[0].GetProperty("content").GetString()!, a.GetProperty("assigned")[0].GetProperty("type").GetString()!,
                a.GetProperty("assigned")[0].GetProperty("id").GetString()!, a.GetProperty("assigned")[0].GetProperty("_label").GetString()!));
        static IEnumerable<(string Name, string Content)> Notes(JsonElement doc) => !doc.TryGetProperty("referred_to_by", out var by) ? [] :
            by.EnumerateArray().Select(s => (s.GetProperty("identified_by")[0].GetProperty("content").GetString()!, s.GetProperty("content").GetString()!));

        // a file-level and an item-level description, each as the kind of document it is, the number found in any case
        Assert.Equal([("Related record", "Set", B + "archive/set/QP_2_1", "Planting plans"), ("Related record", "HumanMadeObject", B + "archive/item/QP_2_1_3", "Plan of the long border")], Links(Read("S1")));
        Assert.Empty(Notes(Read("S1")));
        // a number nothing has is kept, named by its field
        Assert.Empty(Links(Read("S2")));
        Assert.Equal([("Kept with", "QP/77")], Notes(Read("S2")));
        // a description a rule leaves out is not linked to; a library's record is
        Assert.Equal([("Related record", "LinguisticObject", B + "library/work/b1", "A book")], Links(Read("S3")));
        Assert.Equal([("Kept with", "QP/9/1")], Notes(Read("S3")));
        Assert.False(Read("S4").TryGetProperty("attributed_by", out _));

        // the addresses are the ones the archive's writer then writes at
        Task<IReadOnlyList<RecordName>> Names(string d, string s, string r, CancellationToken ct) => Task.FromResult<IReadOnlyList<RecordName>>([]);
        await new ArchiveOutput(Names) { LeaveOut = [new LeaveOut("accessrestrict", StartsWith: "Closed", Reason: "closed")] }.WriteAsync("x", B, ead, Path.Combine(_folder, "out"));
        foreach (var target in targets.Values.Where(t => t.Type != LinkTarget.Text))
        {
            var written = Path.Combine(_folder, "out", target.Address[B.Length..].Replace('/', Path.DirectorySeparatorChar) + ".json");
            Assert.True(File.Exists(written), target.Address);
            Assert.Equal(target.Type, JsonDocument.Parse(File.ReadAllText(written)).RootElement.GetProperty("type").GetString());
        }
        Assert.False(File.Exists(Path.Combine(_folder, "out", "archive", "set", "QP_9_1.json")));

        // with no records told, every number is kept as a note: nothing is lost
        var alone = await new RecordOutput(None) { LinkMarks = marks }.WriteAsync("x", B, profile, csv, Path.Combine(_folder, "alone"));
        Assert.Equal((0, 5), (alone.Links, alone.NoRecord));
    }
}
