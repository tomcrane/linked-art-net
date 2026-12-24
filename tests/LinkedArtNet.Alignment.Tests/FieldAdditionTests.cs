using System.Text.Json;
using LinkedArtNet.Alignment.Import;
using LinkedArtNet.Alignment.Output;
using LinkedArtNet.Alignment.Reconciliation;
using LinkedArtNet.Alignment.Store;

namespace LinkedArtNet.Alignment.Tests;

/// <summary>
/// WHAT ELSE A PERSON CAN SAY OF A FILE'S FIELDS, of what Linked Art has a place for: a web address of the record's
/// picture or page (a IIIF manifest, a IIIF image service, an image file, a web page); where it is kept, the collection
/// or series it belongs to, the language of a text; what it is made of and how it was made, as names that are gathered
/// and matched; and another number of the record. Each is written in the shape of this library's example of it, on an
/// image, on another object and, where it is said of one, on a text. A reading that says none of them, and a profile
/// made before them, are written as they were.
/// </summary>
public sealed class FieldAdditionTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "field-additions-" + Guid.NewGuid().ToString("n"));
    public FieldAdditionTests() => Directory.CreateDirectory(_folder);
    public void Dispose() { try { Directory.Delete(_folder, true); } catch (IOException) { } }

    private const string B = "https://data.example.org/x/";

    private const string Slides = "Number,Title,Old no,Accession,Made of,Process,Box,Album,Tongue,Manifest,Service,Picture,Page\r\n" +
        "S1,The weir,o-17,1934.5,oil on canvas,Painting; Gilding,Box 4,River views; Loans,English; la,https://iiif.example.org/m/S1,https://iiif.example.org/i/S1,https://img.example.org/S1.jpg | https://img.example.org/S1b.jpg,see the album\r\n" +
        "S2,The lock,,,paper,,Box 4,River views,Welsh,,,not yet scanned,https://example.org/page/S2\r\n";

    private static readonly string[] Fields = ["Number", "Title", "Old no", "Accession", "Made of", "Process", "Box", "Album", "Tongue", "Manifest", "Service", "Picture", "Page"];

    /// <summary>The file read as images (or other objects): everything but the language, which is a text's.</summary>
    private static readonly FieldChoice[] Things =
    [
        new("Number", "number"), new("Title", "title"), new("Old no", "other-number"), new("Accession", "other-number"),
        new("Made of", "material"), new("Process", "technique", null, ";"), new("Box", "location"), new("Album", "collection", null, ";"),
        new("Manifest", "iiif-manifest"), new("Service", "iiif-image"), new("Picture", "image-file", null, "|"), new("Page", "web-page"),
    ];

    /// <summary>The file read as texts: everything but what a thing is made of and how it was made, which are a thing's.</summary>
    private static readonly FieldChoice[] Texts =
    [
        new("Number", "number"), new("Title", "title"), new("Old no", "other-number"), new("Box", "location"), new("Album", "collection", null, ";"), new("Tongue", "language", null, ";"),
        new("Manifest", "iiif-manifest"), new("Service", "iiif-image"), new("Picture", "image-file", null, "|"), new("Page", "web-page"),
    ];

    private string Csv() { var path = Path.Combine(_folder, "slides.csv"); File.WriteAllText(path, Slides); return path; }

    [Fact]
    public void What_is_said_only_of_some_records_is_refused_of_the_others_in_words()
    {
        Assert.Null(SourceReadings.Wrong(SourceReadings.Tidy(Things, "image"), Fields, "image"));
        Assert.Null(SourceReadings.Wrong(SourceReadings.Tidy(Things, "object"), Fields, "object"));
        Assert.Null(SourceReadings.Wrong(SourceReadings.Tidy(Texts, "text"), Fields, "text"));
        // a language is a text's
        Assert.Contains("\"Tongue\": a language is said of a text, and a record of this file is an image", SourceReadings.Wrong(SourceReadings.Tidy([.. Things, new("Tongue", "language")], "image"), Fields, "image"));
        Assert.Contains("\"Tongue\": a language is said of a text", SourceReadings.Wrong(SourceReadings.Tidy([.. Things, new("Tongue", "language")], "object"), Fields, "object"));
        // what it is made of, and how it was made, are a thing's
        Assert.Contains("\"Made of\": what a thing is made of, and how it was made, are said of an image or another object, and a record of this file is a text", SourceReadings.Wrong(SourceReadings.Tidy([.. Texts, new("Made of", "material")], "text"), Fields, "text"));
        Assert.Contains("\"Process\": what a thing is made of", SourceReadings.Wrong(SourceReadings.Tidy([.. Texts, new("Process", "technique")], "text"), Fields, "text"));
        Assert.Equal(["text"], SourceReadings.RecordsFor("language"));
        Assert.Equal(["image", "object"], SourceReadings.RecordsFor("material"));
        Assert.Equal(["image", "object"], SourceReadings.RecordsFor("technique"));
        Assert.Null(SourceReadings.RecordsFor("location"));

        // ANY NUMBER of fields may be another number, and the record's own number is still exactly one
        Assert.Equal(2, SourceReadings.Tidy(Things, "image").Count(c => c.Is == "other-number"));
        Assert.Contains("Say which field is the record's number", SourceReadings.Wrong(SourceReadings.Tidy(Things.Where(c => c.Is != "number"), "image"), Fields, "image"));
        // a mark is kept where a value may hold several, and nowhere else; nothing is divided that the person did not say is
        var kept = SourceReadings.Tidy([new("Old no", "other-number", null, ";"), new("Box", "location", null, ";"), new("Album", "collection", null, ";"), new("Picture", "image-file", null, "|"), new("Made of", "material")], "image");
        Assert.Equal([null, null, ";", "|", null], kept.Select(c => c.Separator));
        Assert.All(new[] { "material", "technique", "collection", "language", "iiif-manifest", "iiif-image", "image-file", "web-page" }, k => Assert.True(SourceReadings.MayHoldSeveral(k)));
        // every kind has words a person chooses it by, and a heading it is listed under
        Assert.All(SourceReadings.Kinds, k => Assert.False(string.IsNullOrWhiteSpace(SourceReadings.GroupOf(k.Is))));
        Assert.Equal("another number of the record (an accession number, an old number)", SourceReadings.Says("other-number"));
    }

    [Fact]
    public void Materials_and_techniques_are_names_gathered_in_contexts_of_their_own()
    {
        var (rules, contexts) = SourceReadings.Rules("slides", Things, columns: true, "image");
        // only they are gathered: a number, a place it is kept, a collection and an address name nothing to match
        Assert.Equal([("Made of", "slidesmaterial"), ("Process", "slidestechnique")], rules.Readings.Select(r => (r.From, r.Context)));
        Assert.Equal(["slidesmaterial", "slidestechnique"], contexts.Keys.Order(StringComparer.Ordinal));
        // as a kind of thing is: terms, and nothing else
        var genre = SourceReadings.Rules("slides", [new("Number", "number"), new("Title", "genre")], true).Contexts["slidesgenre"];
        Assert.All(new[] { "slidesmaterial", "slidestechnique" }, c =>
        {
            Assert.Equal(genre.Classes, contexts[c].Classes);
            Assert.Equal((genre.Home, genre.AgentProfile, genre.Qualified), (contexts[c].Home, contexts[c].AgentProfile, contexts[c].Qualified));
        });
        Assert.Equal(("material (slides)", "technique (slides)"), (contexts["slidesmaterial"].Label, contexts["slidestechnique"].Label));

        var trial = SourceReadings.Try(Csv(), "slides", Things);
        // "oil on canvas" is ONE material: no mark was said; the techniques are divided at the mark that was
        Assert.Equal([("material", 2, 2), ("technique", 2, 2)], trial.Names.Select(n => (n.Kind, n.Distinct, n.Occurrences)));
        Assert.Equal(["oil on canvas"], trial.First[0].Names.Single(n => n.Kind == "material").Values);
        Assert.Equal(["Painting", "Gilding"], trial.First[0].Names.Single(n => n.Kind == "technique").Values);
    }

    [Fact]
    public void The_dry_run_counts_web_addresses_and_lists_what_is_not_one()
    {
        var trial = SourceReadings.Try(Csv(), "slides", Things);
        Assert.Equal(["Manifest", "Service", "Picture", "Page"], trial.Addresses.Select(a => a.Field));
        Assert.Equal(["iiif-manifest", "iiif-image", "image-file", "web-page"], trial.Addresses.Select(a => a.Kind));
        // a value holds several where the person said a mark does
        Assert.Equal([(1, 1, 0), (1, 1, 0), (2, 3, 1), (2, 2, 1)], trial.Addresses.Select(a => (a.Records, a.Values, a.NotAddresses)));
        Assert.Equal(["not yet scanned"], trial.Addresses[2].NotAddressExamples);
        Assert.Equal(["see the album"], trial.Addresses[3].NotAddressExamples);
        // an address is absolute, http or https, and holds no space: judged by looking, with nothing asked of it
        Assert.All(new[] { "https://example.org/a", "http://example.org/a?b=c" }, a => Assert.True(SourceReadings.IsWebAddress(a)));
        Assert.All(new[] { "example.org/a", "/a/b", "ftp://example.org/a", "file:///c:/a.jpg", "https://example.org/a b", "see the album", "" }, a => Assert.False(SourceReadings.IsWebAddress(a)));
        // a reading with no such field has none to tell of
        Assert.Empty(SourceReadings.Try(Csv(), "slides", [new("Number", "number")]).Addresses);
    }

    private OutputProfile Profile(FieldChoice[] choices, string recordIs)
    {
        var (rules, _) = SourceReadings.AddTo(new ProjectManifest(), "slides", SourceReadings.Tidy(choices, recordIs), true, recordIs);
        return OutputProfiles.ForReading(OutputProfiles.Draft(ExportProfiler.Profile(Csv()), []), rules!.RulesOf("slides")!, rules.Contexts) with { System = "slides", WorkPath = "slides/work/", CopyPath = "slides/object/" };
    }

    private static IReadOnlyDictionary<string, string> Marks(FieldChoice[] choices) =>
        choices.Where(c => !SourceReadings.IsName(c.Is) && c.Separator is not null).ToDictionary(c => c.Field, c => c.Separator!, StringComparer.OrdinalIgnoreCase);

    [Fact]
    public void The_table_is_drafted_from_what_was_said_and_keeps_what_a_person_then_decides()
    {
        var drafted = Profile(Things, "image");
        string? As(string field) => drafted.Row(field)?.As;
        Assert.Equal((OutputKinds.Identifier, OutputKinds.Identifier, OutputKinds.Location, OutputKinds.Series), (As("Old no"), As("Accession"), As("Box"), As("Album")));
        Assert.Equal((OutputKinds.Manifest, OutputKinds.ImageService, OutputKinds.ImageFile, OutputKinds.WebPage), (As("Manifest"), As("Service"), As("Picture"), As("Page")));
        Assert.Equal((OutputKinds.Names, OutputKinds.Names, OutputKinds.Material, OutputKinds.Technique), (As("Made of"), As("Process"), As("slidesmaterial"), As("slidestechnique")));
        // another number is called what its column is called, and is no number of a kind until a person says which
        Assert.Equal(("Old no", null), (drafted.Row("Old no")!.Label, drafted.Row("Old no")!.Kind));
        // what was not read stays undecided: nothing is drafted for it
        Assert.Equal(["Tongue"], drafted.Undecided.Select(r => r.Field));
        Assert.Equal(OutputKinds.Language, Profile(Texts, "text").Row("Tongue")!.As);

        // each is offered on the table, with a few words and a sentence
        Assert.All(new[] { OutputKinds.Location, OutputKinds.Series, OutputKinds.Language, OutputKinds.Material, OutputKinds.Technique, OutputKinds.Manifest, OutputKinds.ImageService, OutputKinds.ImageFile, OutputKinds.WebPage },
            k => { Assert.Contains(k, OutputProfiles.Offered); Assert.Contains(": ", OutputKinds.All[k]); });
        Assert.DoesNotContain(OutputKinds.Medium, OutputProfiles.Offered);       // a table of kinds of thing: still the file's
        Assert.DoesNotContain(OutputKinds.Access, OutputProfiles.Offered);       // an online copy of a text, with its note: as it was

        // a person says which kind of number it is: the kind stays when the reading is said again, and so does the name
        var at = drafted.Rows.FindIndex(r => r.Field == "Accession");
        var accession = OutputProfiles.ConceptsFor(OutputKinds.Identifier).First(c => c.Id == LinkedArtNet.Vocabulary.Aat.AccessionNumber.Id);
        var decided = OutputProfiles.Decide(drafted, [new RowDecision(at, "Accession", null, OutputKinds.Identifier, accession.Id, Reason: drafted.Rows[at].Reason)]);
        Assert.Equal((accession.Id, "Accession"), (decided.Rows[at].Kind?.Id, decided.Rows[at].Label));
        var (rules, _) = SourceReadings.AddTo(new ProjectManifest(), "slides", SourceReadings.Tidy(Things, "image"), true, "image");
        var again = OutputProfiles.ForReading(decided, rules!.RulesOf("slides")!, rules.Contexts);
        Assert.Equal((OutputKinds.Identifier, accession.Id, "Accession"), (again.Rows[at].As, again.Rows[at].Kind?.Id, again.Rows[at].Label));
        // a field no longer said to be anything is undecided again, where the reading had set it
        var (fewer, _) = SourceReadings.AddTo(new ProjectManifest(), "slides", SourceReadings.Tidy(Things.Where(c => c.Field is not ("Box" or "Page" or "Accession")), "image"), true, "image");
        var less = OutputProfiles.ForReading(again, fewer!.RulesOf("slides")!, fewer.Contexts);
        Assert.Equal(["Accession", "Box", "Tongue", "Page"], less.Undecided.Select(r => r.Field));
        Assert.Null(less.Row("Accession")!.Label);
    }

    private static readonly Dictionary<string, RecordName[]> Decided = new()
    {
        ["S1"] =
        [
            new("slidesmaterial", 1, "oil on canvas", B + "concept/oil-on-canvas", EntityClass.Type, "oil on canvas", false),
            new("slidestechnique", 2, "Painting", B + "concept/painting", EntityClass.Type, "painting", false),
            new("slidestechnique", 3, "Gilding", B + "concept/gilding", EntityClass.Type, "gilding", false),
        ],
        ["S2"] = [new("slidesmaterial", 1, "paper", B + "concept/paper", EntityClass.Type, "paper", false)],
    };

    private static Task<IReadOnlyList<RecordName>> Names(string d, string s, string r, CancellationToken ct) => Task.FromResult<IReadOnlyList<RecordName>>(Decided.GetValueOrDefault(r, []));
    private static Task<IReadOnlyList<RecordName>> NoNames(string d, string s, string r, CancellationToken ct) => Task.FromResult<IReadOnlyList<RecordName>>([]);

    private JsonElement Read(string folder, string relative) => JsonDocument.Parse(File.ReadAllText(Path.Combine(_folder, folder, relative.Replace('/', Path.DirectorySeparatorChar) + ".json"))).RootElement;
    private static string[] Ids(JsonElement doc, string property) => doc.TryGetProperty(property, out var list) ? [.. list.EnumerateArray().Select(x => x.GetProperty("id").GetString()!)] : [];
    private static string Key(string title) => RecordOutput.SeriesKey(title);

    /// <summary>What the four kinds of web address look like on an object, as the examples have them.</summary>
    private static void HasItsPictureAndPages(JsonElement thing)
    {
        // a IIIF manifest (object/spring/10): the subject of a text carried by a digital object that conforms to the Presentation API
        var subjectOf = thing.GetProperty("subject_of").EnumerateArray().ToList();
        Assert.All(subjectOf, s => Assert.Equal("LinguisticObject", s.GetProperty("type").GetString()));
        var manifest = subjectOf.Select(s => s.GetProperty("digitally_carried_by")[0]).Single(d => d.TryGetProperty("conforms_to", out _));
        Assert.Equal(("DigitalObject", "https://iiif.example.org/m/S1", "http://iiif.io/api/presentation/"),
            (manifest.GetProperty("type").GetString(), manifest.GetProperty("access_point")[0].GetProperty("id").GetString(), manifest.GetProperty("conforms_to")[0].GetProperty("id").GetString()));
        Assert.False(manifest.TryGetProperty("format", out _));                  // which version of the API is not known from an address, and is not guessed
        // an image file (person/rembrandt/15) and an image service (object/spring/11): a representation digitally shown by a digital image
        var shownBy = thing.GetProperty("representation").EnumerateArray().Select(v => { Assert.Equal("VisualItem", v.GetProperty("type").GetString()); return v.GetProperty("digitally_shown_by")[0]; }).ToList();
        Assert.All(shownBy, d => Assert.Equal(("DigitalObject", "Digital Image"), (d.GetProperty("type").GetString(), d.GetProperty("classified_as")[0].GetProperty("_label").GetString())));
        var service = shownBy.Single(d => d.TryGetProperty("digitally_available_via", out _)).GetProperty("digitally_available_via")[0];
        Assert.Equal(("DigitalService", "https://iiif.example.org/i/S1", "http://iiif.io/api/image"),
            (service.GetProperty("type").GetString(), service.GetProperty("access_point")[0].GetProperty("id").GetString(), service.GetProperty("conforms_to")[0].GetProperty("id").GetString()));
        // two image files in one value, divided at the mark the person said
        Assert.Equal(["https://img.example.org/S1.jpg", "https://img.example.org/S1b.jpg"], shownBy.Where(d => d.TryGetProperty("access_point", out _)).Select(d => d.GetProperty("access_point")[0].GetProperty("id").GetString()));
    }

    /// <summary>A web page about it (object/spring/9): the subject of a text carried by a digital object that is a web page.</summary>
    private static void HasItsWebPage(JsonElement thing, string address)
    {
        var page = thing.GetProperty("subject_of").EnumerateArray().Select(s => s.GetProperty("digitally_carried_by")[0]).Single(d => d.TryGetProperty("format", out _));
        Assert.Equal(("DigitalObject", "text/html", "Web Page", address),
            (page.GetProperty("type").GetString(), page.GetProperty("format").GetString(), page.GetProperty("classified_as")[0].GetProperty("_label").GetString(), page.GetProperty("access_point")[0].GetProperty("id").GetString()));
    }

    [Theory]
    [InlineData("image")]
    [InlineData("object")]
    public async Task An_image_or_another_object_says_each_where_the_examples_put_it(string recordIs)
    {
        var writer = new RecordOutput(Names) { RecordIs = recordIs, FirstStands = true, LinkMarks = Marks(Things) };
        var report = await writer.WriteAsync("x", B, Profile(Things, recordIs), Csv(), Path.Combine(_folder, recordIs));
        Assert.Equal((2, 2, 0), (report.Read, report.Written, report.Copies));
        // the one field that was not read is the one thing not placed
        Assert.Equal(["Tongue: undecided"], report.NotPlaced.Keys);
        var thing = Read(recordIs, "slides/object/S1");
        Assert.Equal("HumanMadeObject", thing.GetProperty("type").GetString());

        // ANOTHER NUMBER (object/nightwatch/2): an identifier beside the record's own, called what its column is called; the record's number is its own still
        var numbers = thing.GetProperty("identified_by").EnumerateArray().Where(i => i.GetProperty("type").GetString() == "Identifier").ToList();
        Assert.Equal(["S1", "o-17", "1934.5"], numbers.Select(i => i.GetProperty("content").GetString()));
        Assert.Equal([null, "Old no", "Accession"], numbers.Select(i => i.TryGetProperty("_label", out var l) ? l.GetString() : null));
        Assert.Equal(B + "slides/object/S1", thing.GetProperty("id").GetString());
        Assert.True(numbers[0].TryGetProperty("classified_as", out _));
        Assert.False(numbers[1].TryGetProperty("classified_as", out _));         // which kind of number is a person's to say on the table

        // WHAT IT IS MADE OF (object/nightwatch/12) and HOW IT WAS MADE (object/bust/1)
        Assert.Equal([("Material", B + "concept/oil-on-canvas")], thing.GetProperty("made_of").EnumerateArray().Select(m => (m.GetProperty("type").GetString()!, m.GetProperty("id").GetString()!)));
        Assert.Equal("Production", thing.GetProperty("produced_by").GetProperty("type").GetString());
        Assert.Equal([B + "concept/painting", B + "concept/gilding"], Ids(thing.GetProperty("produced_by"), "technique"));
        Assert.Equal("Type", thing.GetProperty("produced_by").GetProperty("technique")[0].GetProperty("type").GetString());
        Assert.DoesNotContain(B + "concept/oil-on-canvas", Ids(thing, "classified_as"));
        Assert.Equal(4, writer.Named.Count);

        // WHERE IT IS KEPT (object/spring/7): its current location, a place written beside the objects, once for the two that share it
        var box = B + "slides/place/" + Key("Box 4");
        Assert.Equal(("Place", box, "Box 4"), (thing.GetProperty("current_location").GetProperty("type").GetString(), thing.GetProperty("current_location").GetProperty("id").GetString(), thing.GetProperty("current_location").GetProperty("_label").GetString()));
        Assert.Equal(box, Read(recordIs, "slides/object/S2").GetProperty("current_location").GetProperty("id").GetString());
        var place = Read(recordIs, "slides/place/" + Key("Box 4"));
        Assert.Equal(("Place", box, "Box 4"), (place.GetProperty("type").GetString(), place.GetProperty("id").GetString(), place.GetProperty("identified_by")[0].GetProperty("content").GetString()));
        Assert.Single(Directory.GetFiles(Path.Combine(_folder, recordIs, "slides", "place")));

        // THE COLLECTION IT BELONGS TO (object/spring/13, object/nightwatch/16): a member of a set, written beside the objects; two in one value
        Assert.Equal([B + "slides/set/" + Key("River views"), B + "slides/set/" + Key("Loans")], Ids(thing, "member_of"));
        Assert.All(thing.GetProperty("member_of").EnumerateArray(), m => Assert.Equal("Set", m.GetProperty("type").GetString()));
        var set = Read(recordIs, "slides/set/" + Key("River views"));
        Assert.Equal(("Set", "River views"), (set.GetProperty("type").GetString(), set.GetProperty("identified_by")[0].GetProperty("content").GetString()));
        Assert.Equal(2, Directory.GetFiles(Path.Combine(_folder, recordIs, "slides", "set")).Length);
        Assert.False(thing.TryGetProperty("part_of", out _));

        // ITS PICTURE AND ITS PAGES, on the object
        HasItsPictureAndPages(thing);
        HasItsWebPage(Read(recordIs, "slides/object/S2"), "https://example.org/page/S2");
        // what is not an address is kept in its words, named by its column, and counted; nothing is made of it
        var notes = thing.GetProperty("referred_to_by").EnumerateArray().ToList();
        Assert.Equal([("see the album", "Page")], notes.Select(n => (n.GetProperty("content").GetString()!, n.GetProperty("identified_by")[0].GetProperty("content").GetString()!)));
        Assert.Equal((1, 1), (report.Placed["Page: not an address on the web, kept as a note"], report.Placed["Picture: not an address on the web, kept as a note"]));
        Assert.False(Read(recordIs, "slides/object/S2").TryGetProperty("representation", out _));

        // an image still shows its visual work, and the picture of the photograph is said of the object, as the examples say it
        Assert.Equal(recordIs == "image", thing.TryGetProperty("shows", out _));
        if (recordIs == "image") Assert.False(Read(recordIs, "slides/image/S1").TryGetProperty("digitally_shown_by", out _));
    }

    [Fact]
    public async Task A_second_place_it_is_kept_and_what_is_a_texts_are_counted_and_not_written()
    {
        // a table a person set against the reading's refusals loses nothing silently
        var profile = Profile(Things, "image");
        profile = profile with { Rows = [.. profile.Rows.Select(r => r.Field == "Tongue" ? r with { As = OutputKinds.Language } : r.Field == "Old no" ? r with { As = OutputKinds.Location, Label = null } : r)] };
        var report = await new RecordOutput(Names) { RecordIs = "object", FirstStands = true, LinkMarks = Marks(Things) }.WriteAsync("x", B, profile, Csv(), Path.Combine(_folder, "second"));
        Assert.Equal(1, report.NotPlaced["Box: a second place it is kept, and an object has one current location"].Count);
        Assert.Equal(2, report.NotPlaced["Tongue: \"language\" is said of a text and its copies, and the record is an object"].Count);
        Assert.Equal("o-17", Read("second", "slides/object/S1").GetProperty("current_location").GetProperty("_label").GetString());
    }

    [Fact]
    public async Task A_text_says_what_is_said_of_a_text_and_of_its_copy()
    {
        var writer = new RecordOutput(NoNames) { RecordIs = "text", FirstStands = true, LinkMarks = Marks(Texts) };
        var report = await writer.WriteAsync("x", B, Profile(Texts, "text"), Csv(), Path.Combine(_folder, "text"));
        Assert.Equal((2, 2, 2), (report.Read, report.Written, report.Copies));
        Assert.Equal(["Accession: undecided", "Made of: undecided", "Process: undecided"], report.NotPlaced.Keys);
        var work = Read("text", "slides/work/S1");
        Assert.Equal("LinguisticObject", work.GetProperty("type").GetString());

        // another number: on the work, beside the record's own
        var numbers = work.GetProperty("identified_by").EnumerateArray().Where(i => i.GetProperty("type").GetString() == "Identifier").ToList();
        Assert.Equal([("S1", null), ("o-17", "Old no")], numbers.Select(i => (i.GetProperty("content").GetString()!, i.TryGetProperty("_label", out var l) ? l.GetString() : null)));

        // THE LANGUAGE (text/koot_nightwatch/2): by its name or its two-letter code, among those linked.art publishes a term for
        Assert.Equal([("Language", "http://vocab.getty.edu/aat/300388277", "English"), ("Language", "http://vocab.getty.edu/aat/300388693", "Latin")],
            work.GetProperty("language").EnumerateArray().Select(l => (l.GetProperty("type").GetString()!, l.GetProperty("id").GetString()!, l.GetProperty("_label").GetString()!)));
        Assert.Equal(["http://vocab.getty.edu/aat/300389555"], Ids(Read("text", "slides/work/S2"), "language"));

        // the series it is one of: a text of its own, as a series always was
        Assert.Equal([B + "series/" + Key("River views"), B + "series/" + Key("Loans")], Ids(work, "part_of"));
        Assert.Equal("LinguisticObject", Read("text", "series/" + Key("Loans")).GetProperty("type").GetString());

        // where it is kept: the copy's current location, at a place the value names (the reading has no table of places)
        var copy = Read("text", "slides/object/S1/accloc_Box 4");
        Assert.Equal(("HumanMadeObject", B + "slides/place/" + Key("Box 4")), (copy.GetProperty("type").GetString(), copy.GetProperty("current_location").GetProperty("id").GetString()));
        Assert.Equal("Place", Read("text", "slides/place/" + Key("Box 4")).GetProperty("type").GetString());
        Assert.Equal(work.GetProperty("id").GetString(), copy.GetProperty("carries")[0].GetProperty("id").GetString());

        // its picture and its pages: of the thing on the shelf, as the examples say them of an object; not of the work
        HasItsPictureAndPages(copy);
        HasItsWebPage(Read("text", "slides/object/S2/accloc_Box 4"), "https://example.org/page/S2");
        Assert.False(work.TryGetProperty("subject_of", out _));
        Assert.False(work.TryGetProperty("representation", out _));
        Assert.Contains(work.GetProperty("referred_to_by").EnumerateArray(), n => n.GetProperty("content").GetString() == "see the album");
        Assert.False(Directory.Exists(Path.Combine(_folder, "text", "slides", "digital")));   // no online copy of the text was said: that is another thing ("access")
    }

    [Fact]
    public async Task A_profile_made_before_these_is_written_as_it_was()
    {
        // a profile set by hand, of a source no person confirmed a reading of: a place not in its table and a language not in
        // its table are counted, as they were; an identifier has no label; a value is not divided
        var profile = new OutputProfile
        {
            System = "slides", WorkPath = "slides/work/", CopyPath = "slides/object/",
            Rows =
            [
                new("Number", As: OutputKinds.Id), new("Title", As: OutputKinds.Title), new("Old no", As: OutputKinds.Identifier), new("Box", As: OutputKinds.Location),
                new("Album", As: OutputKinds.Series), new("Tongue", As: OutputKinds.Language),
                .. new[] { "Accession", "Made of", "Process", "Manifest", "Service", "Picture", "Page" }.Select(f => new OutputRow(f, As: OutputKinds.Nothing, Reason: "not wanted")),
            ],
        };
        var report = await new RecordOutput(NoNames).WriteAsync("x", B, profile, Csv(), Path.Combine(_folder, "before"));
        Assert.Equal((2, 2), (report.Written, report.Copies));
        Assert.Equal((2, 2), (report.NotPlaced["a copy's location: not in the profile's table of places"].Count, report.NotPlaced["Tongue: a language code not in the table"].Count));
        var work = Read("before", "slides/work/S1");
        Assert.False(work.TryGetProperty("language", out _));
        Assert.All(work.GetProperty("identified_by").EnumerateArray(), i => Assert.False(i.TryGetProperty("_label", out _)));
        Assert.Equal([B + "series/" + Key("River views; Loans")], Ids(work, "part_of"));
        Assert.False(Read("before", "slides/object/S1/accloc_Box 4").TryGetProperty("current_location", out _));
        Assert.False(Directory.Exists(Path.Combine(_folder, "before", "slides", "place")));
    }
}
