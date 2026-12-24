using System.Text.Json;
using LinkedArtNet.Alignment.Import;
using LinkedArtNet.Alignment.Output;
using LinkedArtNet.Alignment.Reconciliation;
using LinkedArtNet.Alignment.Store;

namespace LinkedArtNet.Alignment.Tests;

/// <summary>
/// WHAT A RECORD OF A FILE IS (a text, an image, another object) and WHAT ITS NAMES ARE TO IT (made it, shown in it, what
/// it is about, where it was made), as a person says when confirming how the file is read: neither is assumed of a new
/// reading; a reading saved without them means what it meant; names of two things to a record never share a context;
/// and a record that is an image is written as one object that shows a visual work, which represents what is shown and is
/// about what it is about.
/// </summary>
public sealed class RecordKindTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "record-kind-" + Guid.NewGuid().ToString("n"));
    public RecordKindTests() => Directory.CreateDirectory(_folder);
    public void Dispose() { try { Directory.Delete(_folder, true); } catch (IOException) { } }

    private const string B = "https://data.example.org/x/";

    private const string Prints = "Number,Title,Date,Maker,Sitters,Concerning,Taken at,Scene,Theme,Depicts,Kind,Notes,Kept with\r\n" +
        "P1,The gardener,1934,\"Marsh, Edith\",\"Brook, Tom; Alder, Mary\",\"Quill, Ottoline\",Bath,Wells,Gardening,Wheelbarrows,Portraits,A note,S9\r\n" +
        "P2,The square,c. 1936,\"Marsh, Edith\",,,,Wells,,,,,\r\n";

    private static readonly FieldChoice[] Image =
    [
        new("Number", "number"), new("Title", "title"), new("Date", "date"),
        new("Maker", "person", "surname-first", null, "maker"), new("Sitters", "person", "surname-first", ";", "shown"), new("Concerning", "person", "surname-first", null, "about"),
        new("Taken at", "place", null, null, "made-at"), new("Scene", "place", null, null, "shown"),
        new("Theme", "subject", null, null, "about"), new("Depicts", "subject", null, null, "shown"),
        new("Kind", "genre"), new("Notes", "note"), new("Kept with", "reference"),
    ];

    private static readonly string[] Fields = ["Number", "Title", "Date", "Maker", "Sitters", "Concerning", "Taken at", "Scene", "Theme", "Depicts", "Kind", "Notes", "Kept with"];

    private string Csv() { var path = Path.Combine(_folder, "prints.csv"); File.WriteAllText(path, Prints); return path; }

    [Fact]
    public void Nothing_is_assumed_of_what_a_record_is_or_of_what_its_names_are_to_it()
    {
        FieldChoice[] bare = [new("Number", "number"), new("Maker", "person"), new("Scene", "place"), new("Theme", "subject"), new("Kind", "genre")];
        // what a record is must be said
        Assert.Contains("Say what a record of the file is", SourceReadings.Wrong(bare, Fields, null));
        Assert.Contains("\"picture\" is none of them", SourceReadings.Wrong(bare, Fields, "picture"));
        // of a text, a person made it or is what it is about: said, not assumed; a place and a subject are what it is about, and are not asked
        Assert.Contains("\"Maker\": say what the people in it are to a record: made it, or is what it is about", SourceReadings.Wrong(SourceReadings.Tidy(bare, "text"), Fields, "text"));
        var text = SourceReadings.Tidy(bare.Select(c => c.Field == "Maker" ? c with { Role = "maker" } : c), "text");
        Assert.Null(SourceReadings.Wrong(text, Fields, "text"));
        Assert.Equal(["maker", "about", "about", null], text.Skip(1).Select(c => c.Role));
        Assert.Contains("\"shown\" is none of them", SourceReadings.Wrong(SourceReadings.Tidy(bare.Select(c => c.Field == "Maker" ? c with { Role = "shown" } : c), "text"), Fields, "text"));
        // of an image each is asked: three things may be said of a person and of a place, two of a subject
        var image = SourceReadings.Tidy(bare, "image");
        Assert.Contains("\"Maker\": say what the people in it are to a record: made it, or is shown in it, or is what it is about", SourceReadings.Wrong(image, Fields, "image"));
        Assert.Contains("\"Scene\": say what the places in it are to a record: is shown in it, or is what it is about, or is where it was made",
            SourceReadings.Wrong(SourceReadings.Tidy(bare.Select(c => c.Field == "Maker" ? c with { Role = "maker" } : c), "image"), Fields, "image"));
        Assert.Contains("\"made-at\" is none of them", SourceReadings.Wrong(SourceReadings.Tidy(Image.Select(c => c.Field == "Theme" ? c with { Role = "made-at" } : c), "image"), Fields, "image"));
        Assert.Null(SourceReadings.Wrong(SourceReadings.Tidy(Image, "image"), Fields, "image"));
        // a kind of thing and a note are asked nothing, whatever is given
        Assert.Null(SourceReadings.Tidy([new("Kind", "genre", null, null, "shown"), new("Notes", "note", null, null, "about")], "image")[0].Role);
        // of an object with no image and no text: a person made it and a place is where it was made, unasked; a subject has no place
        var thing = SourceReadings.Tidy(bare.Where(c => c.Is != "subject"), "object");
        Assert.Null(SourceReadings.Wrong(thing, Fields, "object"));
        Assert.Equal(["maker", "made-at"], thing.Where(c => c.Role is not null).Select(c => c.Role));
        Assert.Contains("\"Theme\": a record that is an object with no image and no text has nowhere to say what it is about", SourceReadings.Wrong(SourceReadings.Tidy(bare, "object"), Fields, "object"));

        // Dublin Core's creator, contributor and publisher made it; what a record is, is not offered
        var dc = Path.Combine(_folder, "dc.csv");
        File.WriteAllText(dc, "identifier,title,creator,contributor,publisher,subject,coverage\r\nA1,A title,Ann Ash,Bob Birch,The Press,Trees,Bath\r\n");
        var (preset, offered) = (SourceReadings.Describe(dc).Preset, SourceReadings.Describe(dc).Suggested);
        Assert.Equal(SourceReadings.DublinCore, preset);
        Assert.Equal([("creator", "maker"), ("contributor", "maker"), ("publisher", "maker"), ("subject", null), ("coverage", null)], offered.Where(c => SourceReadings.IsName(c.Is)).Select(c => (c.Field, c.Role)));
    }

    [Fact]
    public void Names_of_two_things_to_a_record_never_share_a_context()
    {
        var (rules, contexts) = SourceReadings.Rules("prints", Image, columns: true, "image");
        Assert.Equal("image", rules.RecordIs);
        string Context(string field) => rules.Readings.Single(r => r.From == field).Context;
        Assert.Equal(("printsperson", "printspersonshown", "printspersonabout"), (Context("Maker"), Context("Sitters"), Context("Concerning")));
        Assert.Equal(("printsplacemadeat", "printsplaceshown"), (Context("Taken at"), Context("Scene")));
        Assert.Equal(("printssubject", "printssubjectshown", "printsgenre"), (Context("Theme"), Context("Depicts"), Context("Kind")));
        Assert.Equal(("person (prints)", "person shown (prints)", "person a record is about (prints)"), (contexts["printsperson"].Label, contexts["printspersonshown"].Label, contexts["printspersonabout"].Label));
        Assert.Equal(("place of making (prints)", "place shown (prints)", "subject shown (prints)"), (contexts["printsplacemadeat"].Label, contexts["printsplaceshown"].Label, contexts["printssubjectshown"].Label));
        // each reads its names as its kind does, whatever they are to the record
        Assert.All(new[] { "printsperson", "printspersonshown", "printspersonabout" }, c => Assert.Equal((EntityClass.Person, 1, "marc"), (contexts[c].Classes[0], contexts[c].Classes.Count, contexts[c].AgentProfile)));
        Assert.True(contexts["printsplaceshown"].Qualified);

        // A READING SAVED BEFORE THIS WAS ASKED says neither: its contexts are the ones it had, a record is a text
        var (old, oldContexts) = SourceReadings.Rules("prints", [.. Image.Select(c => c with { Role = null })], columns: true);
        Assert.Null(old.RecordIs);
        Assert.Equal(["printsgenre", "printsperson", "printsplace", "printssubject"], oldContexts.Keys.Order(StringComparer.Ordinal));
        Assert.Equal(("maker", "about", "about", null), (SourceReadings.RoleOf(new("Maker", "person")), SourceReadings.RoleOf(new("Scene", "place")), SourceReadings.RoleOf(new("Theme", "subject")), SourceReadings.RoleOf(new("Kind", "genre"))));

        // the dry run lists and counts names by what they are to a record
        var trial = SourceReadings.Try(Csv(), "prints", Image);
        Assert.Equal([("person", "maker", 1), ("person", "shown", 2), ("person", "about", 1), ("place", "shown", 1), ("place", "made-at", 1), ("subject", "shown", 1), ("subject", "about", 1), ("genre", null, 1)],
            trial.Names.Select(n => (n.Kind, n.Role, n.Distinct)));
        Assert.Equal(["Brook, Tom", "Alder, Mary"], trial.First[0].Names.Single(n => n is { Kind: "person", Role: "shown" }).Values);
        Assert.Equal(["Marsh, Edith"], trial.First[0].Names.Single(n => n is { Kind: "person", Role: "maker" }).Values);
    }

    [Fact]
    public void The_table_is_drafted_by_what_the_names_are_to_a_record()
    {
        var (rules, _) = SourceReadings.AddTo(new ProjectManifest(), "prints", Image, true, "image");
        var drafted = OutputProfiles.ForReading(OutputProfiles.Draft(ExportProfiler.Profile(Csv()), []), rules!.RulesOf("prints")!, rules.Contexts);
        string? As(string field) => drafted.Row(field)?.As;
        Assert.Equal((OutputKinds.Maker, OutputKinds.Shown, OutputKinds.Subject), (As("printsperson"), As("printspersonshown"), As("printspersonabout")));
        Assert.Equal((OutputKinds.MadeAt, OutputKinds.Shown), (As("printsplacemadeat"), As("printsplaceshown")));
        Assert.Equal((OutputKinds.Subject, OutputKinds.Shown, OutputKinds.Genre), (As("printssubject"), As("printssubjectshown"), As("printsgenre")));
        Assert.Empty(drafted.Undecided);
        Assert.Contains(OutputKinds.Shown, OutputProfiles.Offered);
        Assert.Contains(OutputKinds.MadeAt, OutputProfiles.Offered);
    }

    private static readonly Dictionary<string, RecordName[]> Decided = new()
    {
        ["P1"] =
        [
            new("printsperson", 1, "Marsh, Edith", B + "person/marsh", EntityClass.Person, "Edith Marsh", false),
            new("printspersonshown", 2, "Brook, Tom", B + "person/brook", EntityClass.Person, "Tom Brook", false),
            new("printspersonshown", 3, "Alder, Mary", B + "person/alder", EntityClass.Person, "Mary Alder", false),
            new("printspersonabout", 4, "Quill, Ottoline", B + "person/quill", EntityClass.Person, "Ottoline Quill", false),
            new("printsplacemadeat", 5, "Bath", B + "place/bath", EntityClass.Place, "Bath", false),
            new("printsplaceshown", 6, "Wells", B + "place/wells", EntityClass.Place, "Wells", false),
            new("printssubject", 7, "Gardening", B + "concept/gardening", EntityClass.Type, "Gardening", false),
            new("printssubjectshown", 8, "Wheelbarrows", B + "concept/wheelbarrows", EntityClass.Type, "Wheelbarrows", false),
            new("printsgenre", 9, "Portraits", B + "concept/portraits", EntityClass.Type, "Portraits", false),
        ],
        ["P2"] =
        [
            new("printsperson", 1, "Marsh, Edith", B + "person/marsh", EntityClass.Person, "Edith Marsh", false),
            new("printsplaceshown", 2, "Wells", B + "place/wells", EntityClass.Place, "Wells", false),
        ],
    };

    private static Task<IReadOnlyList<RecordName>> Names(string d, string s, string r, CancellationToken ct) => Task.FromResult<IReadOnlyList<RecordName>>(Decided.GetValueOrDefault(r, []));

    private OutputProfile Profile()
    {
        var (rules, _) = SourceReadings.AddTo(new ProjectManifest(), "prints", Image, true, "image");
        return OutputProfiles.ForReading(OutputProfiles.Draft(ExportProfiler.Profile(Csv()), []), rules!.RulesOf("prints")!, rules.Contexts) with { System = "prints", WorkPath = "prints/work/", CopyPath = "prints/object/" };
    }

    private JsonElement Read(string folder, string relative) => JsonDocument.Parse(File.ReadAllText(Path.Combine(_folder, folder, relative.Replace('/', Path.DirectorySeparatorChar) + ".json"))).RootElement;
    private static string[] Ids(JsonElement doc, string property) => doc.TryGetProperty(property, out var list) ? [.. list.EnumerateArray().Select(x => x.GetProperty("id").GetString()!)] : [];

    [Fact]
    public async Task A_record_that_is_an_image_is_one_object_that_shows_what_it_depicts_and_is_about()
    {
        var others = new Dictionary<string, LinkTarget> { ["S9"] = new(B + "slides/object/S9", "A slide", LinkTarget.Thing) };
        var writer = new RecordOutput(Names) { RecordIs = "image", FirstStands = true, OtherRecords = others };
        var report = await writer.WriteAsync("x", B, Profile(), Csv(), Path.Combine(_folder, "out"));
        Assert.Equal((2, 2, 0, 1, 0), (report.Read, report.Written, report.Copies, report.Links, report.NoRecord));
        Assert.Empty(report.NotPlaced);

        // ONE object for the row, and no text: nothing is written as a work
        Assert.False(Directory.Exists(Path.Combine(_folder, "out", "prints", "work")));
        Assert.Equal(["P1.json", "P2.json"], Directory.GetFiles(Path.Combine(_folder, "out", "prints", "object")).Select(Path.GetFileName).Order());
        var thing = Read("out", "prints/object/P1");
        Assert.Equal(("HumanMadeObject", B + "prints/object/P1", "The gardener"), (thing.GetProperty("type").GetString(), thing.GetProperty("id").GetString(), thing.GetProperty("_label").GetString()));
        Assert.Contains(thing.GetProperty("identified_by").EnumerateArray(), i => i.GetProperty("type").GetString() == "Identifier" && i.GetProperty("content").GetString() == "P1");
        Assert.Contains(thing.GetProperty("identified_by").EnumerateArray(), i => i.GetProperty("type").GetString() == "Name" && i.GetProperty("content").GetString() == "The gardener");
        Assert.Equal("A note", thing.GetProperty("referred_to_by")[0].GetProperty("content").GetString());
        Assert.False(thing.TryGetProperty("carries", out _));
        Assert.False(thing.TryGetProperty("about", out _));

        // the PRODUCTION: the photographer carried it out, where it was made, when; a sitter is no maker
        var made = thing.GetProperty("produced_by");
        Assert.Equal("Production", made.GetProperty("type").GetString());
        Assert.Equal([B + "person/marsh"], Ids(made, "carried_out_by"));
        Assert.Equal([B + "place/bath"], Ids(made, "took_place_at"));
        Assert.StartsWith("1934-01-01", made.GetProperty("timespan").GetProperty("begin_of_the_begin").GetString());
        Assert.Equal("1934", made.GetProperty("timespan").GetProperty("identified_by")[0].GetProperty("content").GetString());
        Assert.False(thing.TryGetProperty("used_for", out _));           // no publishing
        // a kind of thing classifies the object
        Assert.Contains(B + "concept/portraits", Ids(thing, "classified_as"));
        // the link to another record of the project: an object of another source of images
        Assert.Equal(("HumanMadeObject", B + "slides/object/S9"), (thing.GetProperty("attributed_by")[0].GetProperty("assigned")[0].GetProperty("type").GetString(), thing.GetProperty("attributed_by")[0].GetProperty("assigned")[0].GetProperty("id").GetString()));

        // it SHOWS a visual work of its own, written beside it
        Assert.Equal(("VisualItem", B + "prints/image/P1"), (thing.GetProperty("shows")[0].GetProperty("type").GetString(), thing.GetProperty("shows")[0].GetProperty("id").GetString()));
        var visual = Read("out", "prints/image/P1");
        Assert.Equal(("VisualItem", B + "prints/image/P1", "The gardener"), (visual.GetProperty("type").GetString(), visual.GetProperty("id").GetString(), visual.GetProperty("_label").GetString()));
        // which REPRESENTS who and what is shown: the sitters, the place in the picture, the thing depicted
        Assert.Equal([B + "person/brook", B + "person/alder", B + "place/wells", B + "concept/wheelbarrows"], Ids(visual, "represents"));
        Assert.Equal(["Person", "Person", "Place", "Type"], visual.GetProperty("represents").EnumerateArray().Select(x => x.GetProperty("type").GetString()));
        // and is ABOUT what it is about: a person it does not show, and its theme. The place it was made is neither.
        Assert.Equal([B + "person/quill", B + "concept/gardening"], Ids(visual, "about"));
        Assert.DoesNotContain(B + "place/bath", Ids(visual, "represents").Concat(Ids(visual, "about")));
        Assert.DoesNotContain(B + "person/marsh", Ids(visual, "represents").Concat(Ids(visual, "about")));

        // a row with a place shown and none of making; a date with a word in it
        var second = Read("out", "prints/object/P2");
        Assert.False(second.GetProperty("produced_by").TryGetProperty("took_place_at", out _));
        Assert.Equal([B + "place/wells"], Ids(Read("out", "prints/image/P2"), "represents"));
        Assert.False(Read("out", "prints/image/P2").TryGetProperty("about", out _));
        // every entity named is one the entities' writer is then asked for
        Assert.Equal(9, writer.Named.Count);
    }

    [Fact]
    public async Task A_record_that_is_another_object_has_no_visual_work_and_invents_no_place_for_what_it_is_about()
    {
        // the reading refuses these for an object; a table a person set so all the same loses nothing silently
        var report = await new RecordOutput(Names) { RecordIs = "object", FirstStands = true }.WriteAsync("x", B, Profile(), Csv(), Path.Combine(_folder, "thing"));
        Assert.Equal((2, 0), (report.Written, report.Copies));
        Assert.False(Directory.Exists(Path.Combine(_folder, "thing", "prints", "image")));
        var thing = Read("thing", "prints/object/P1");
        Assert.False(thing.TryGetProperty("shows", out _));
        Assert.Equal([B + "person/marsh"], Ids(thing.GetProperty("produced_by"), "carried_out_by"));
        Assert.Equal([B + "place/bath"], Ids(thing.GetProperty("produced_by"), "took_place_at"));
        Assert.Equal(7, report.NotPlaced.Where(kv => kv.Key.Contains("the record is an object with neither")).Sum(kv => kv.Value.Count));
        // with no records told, the number is kept as a note on the object
        Assert.Contains(thing.GetProperty("referred_to_by").EnumerateArray(), s => s.GetProperty("content").GetString() == "S9");
    }

    [Fact]
    public async Task A_reading_that_says_neither_is_written_as_it_always_was()
    {
        // the same file by a reading saved before the questions were asked: a text with its copy, people its makers, places and subjects what it is about
        FieldChoice[] old = [.. Image.Select(c => c with { Role = null })];
        var (rules, _) = SourceReadings.AddTo(new ProjectManifest(), "prints", old, true);
        var source = rules!.RulesOf("prints")!;
        Assert.Null(source.RecordIs);
        var profile = OutputProfiles.ForReading(OutputProfiles.Draft(ExportProfiler.Profile(Csv()), []), source, rules.Contexts) with { System = "prints", WorkPath = "prints/work/", CopyPath = "prints/object/" };
        Assert.Equal((OutputKinds.Maker, OutputKinds.Subject, OutputKinds.Subject, OutputKinds.Genre),
            (profile.Row("printsperson")!.As, profile.Row("printsplace")!.As, profile.Row("printssubject")!.As, profile.Row("printsgenre")!.As));
        Task<IReadOnlyList<RecordName>> AsThen(string d, string s, string r, CancellationToken ct) => Task.FromResult<IReadOnlyList<RecordName>>(r != "P1" ? [] :
        [
            new("printsperson", 1, "Marsh, Edith", B + "person/marsh", EntityClass.Person, "Edith Marsh", false),
            new("printsperson", 2, "Brook, Tom", B + "person/brook", EntityClass.Person, "Tom Brook", false),
            new("printsplace", 3, "Wells", B + "place/wells", EntityClass.Place, "Wells", false),
        ]);
        var report = await new RecordOutput(AsThen) { RecordIs = source.RecordIs, FirstStands = true }.WriteAsync("x", B, profile, Csv(), Path.Combine(_folder, "old"));
        Assert.Equal((2, 2), (report.Written, report.Copies));
        var work = Read("old", "prints/work/P1");
        Assert.Equal("LinguisticObject", work.GetProperty("type").GetString());
        Assert.Equal([B + "person/marsh", B + "person/brook"], work.GetProperty("created_by").GetProperty("part").EnumerateArray().Select(p => p.GetProperty("carried_out_by")[0].GetProperty("id").GetString()));
        Assert.Equal([B + "place/wells"], Ids(work, "about"));
        Assert.Equal("Publishing", work.GetProperty("used_for")[0].GetProperty("classified_as")[0].GetProperty("_label").GetString());   // the date, as it was
        Assert.Equal("HumanMadeObject", Read("old", "prints/object/P1/1").GetProperty("type").GetString());
        Assert.False(Directory.Exists(Path.Combine(_folder, "old", "prints", "image")));
    }
}
