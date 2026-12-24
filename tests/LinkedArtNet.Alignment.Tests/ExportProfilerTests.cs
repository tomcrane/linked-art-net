using System.Text;
using LinkedArtNet.Alignment.Import;

namespace LinkedArtNet.Alignment.Tests;

public class ExportProfilerTests
{
    private static string Temp(string name, byte[] bytes)
    {
        var path = Path.Combine(Path.GetTempPath(), $"profile-{Guid.NewGuid():N}-{name}");
        File.WriteAllBytes(path, bytes);
        return path;
    }

    /// <summary>One ISO 2709 record: the leader, the directory, the fields.</summary>
    private static byte[] MarcRecord(params (string Tag, string Field)[] fields)
    {
        var directory = new StringBuilder(); var data = new MemoryStream();
        foreach (var (tag, field) in fields)
        {
            var bytes = Encoding.UTF8.GetBytes(field.Replace('$', '\u001F') + "\u001E");
            directory.Append(tag).Append(bytes.Length.ToString("0000")).Append(data.Length.ToString("00000"));
            data.Write(bytes);
        }
        var dir = Encoding.ASCII.GetBytes(directory + "\u001E");
        var length = 24 + dir.Length + (int)data.Length + 1;
        var leader = Encoding.ASCII.GetBytes($"{length:00000}nam a22{24 + dir.Length:00000} a 4500");
        return [.. leader, .. dir, .. data.ToArray(), 0x1D];
    }

    [Fact]
    public void A_binary_marc_file_is_recognised_and_its_fields_counted()
    {
        var path = Temp("a.mrc", [
            .. MarcRecord(("001", "ocm1"), ("100", "1 $aHodgkin, Eliot,$d1905-1987$0http://id.loc.gov/authorities/names/n50012345"), ("650", " 0$aPainting, British$y20th century"), ("650", " 7$aArt.$2fast$0(OCoLC)fst00815000")),
            .. MarcRecord(("001", "ocm2"), ("110", "2 $aBonhams (Firm : 2001)"), ("650", " 0$aAuctions$zEngland$zLondon")),
        ]);
        try
        {
            var p = ExportProfiler.Profile(path);
            Assert.Equal(ExportProfiler.Marc, p.Format);
            Assert.Equal(2, p.Records);
            Assert.Empty(p.Notes);
            var f100 = p.Fields.Single(f => f.Path == "100");
            Assert.Equal(1, f100.Records);
            Assert.Equal(1, f100.Subfields["0"]);
            Assert.Equal(1, f100.Indicators["1 "]);
            Assert.Contains("$a Hodgkin, Eliot, $d 1905-1987", f100.Samples[0]);
            var f650 = p.Fields.Single(f => f.Path == "650");
            Assert.Equal(2, f650.Records);
            Assert.Equal(3, f650.Values);
            Assert.Equal(2, f650.MostInARecord);
            Assert.Equal(2, f650.Subfields["a"] - 1);
            Assert.True(p.Fields.Single(f => f.Path == "001").EveryRecordItsOwn);
            Assert.Contains("650: in 2 of 2 records", p.ToText());
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Marcxml_reads_as_the_same_fields()
    {
        var xml = """
            <?xml version="1.0" encoding="UTF-8"?>
            <collection xmlns="http://www.loc.gov/MARC21/slim">
              <record><leader>00000nam a2200000 a 4500</leader><controlfield tag="001">a1</controlfield>
                <datafield tag="710" ind1="2" ind2=" "><subfield code="a">Christie, Manson &amp; Woods.</subfield><subfield code="0">http://viaf.org/viaf/123456</subfield></datafield></record>
              <record><controlfield tag="001">a2</controlfield>
                <datafield tag="710" ind1="2" ind2=" "><subfield code="a">Sotheby's (Firm)</subfield></datafield></record>
            </collection>
            """;
        var path = Temp("a.xml", Encoding.UTF8.GetBytes(xml));
        try
        {
            var p = ExportProfiler.Profile(path);
            Assert.Equal(ExportProfiler.MarcXml, p.Format);
            Assert.Equal(2, p.Records);
            var f = p.Fields.Single(x => x.Path == "710");
            Assert.Equal(2, f.Records);
            Assert.Equal(2, f.Indicators["2 "]);
            Assert.Equal(1, f.Subfields["0"]);
            Assert.Contains(f.Samples, s => s == "$a Christie, Manson & Woods. $0 http://viaf.org/viaf/123456");
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void An_unknown_xml_export_has_its_record_found_and_its_fields_described()
    {
        var sb = new StringBuilder("<?xml version=\"1.0\"?>\n<!DOCTYPE export SYSTEM \"not-there.dtd\">\n<export file=\"CAT\"><header><made>today</made></header><records>");
        for (var i = 0; i < 40; i++)
            sb.Append($"<item ID=\"r{i}\"><no>r{i}</no><author>{(i % 2 == 0 ? $"Smith, John, 18{i:00}-1900 (author)" : "")}</author>")
              .Append($"<subjects>Painting ; Portraits{(i % 4 == 0 ? " ; VIAF ID: 1234567" : "")}</subjects><subjects>Sculpture</subjects><loc><shelf>A{i % 3}</shelf></loc></item>");
        sb.Append("</records></export>");
        var path = Temp("b.xml", Encoding.UTF8.GetBytes(sb.ToString()));
        try
        {
            var p = ExportProfiler.Profile(path);
            Assert.Equal(ExportProfiler.Xml, p.Format);
            Assert.Equal("item", p.RecordElement);
            Assert.Equal(40, p.Records);
            Assert.True(p.Fields.Single(f => f.Path == "@ID").EveryRecordItsOwn);
            Assert.True(p.Fields.Single(f => f.Path == "no").EveryRecordItsOwn);
            var author = p.Fields.Single(f => f.Path == "author");
            Assert.Equal(20, author.Records);
            Assert.Equal(20, author.Empty);
            Assert.Equal(20, author.Shapes["a name, surname first"]);
            Assert.Equal(20, author.Shapes["with a span of years or a life date"]);
            Assert.Equal(20, author.Shapes["ends with lower-case words in brackets (a role?)"]);
            var subjects = p.Fields.Single(f => f.Path == "subjects");
            Assert.Equal(40, subjects.Records);
            Assert.Equal(80, subjects.Values);
            Assert.Equal(2, subjects.MostInARecord);
            Assert.Equal(40, subjects.Separators[";"]);
            Assert.Equal(10, subjects.Identifiers["VIAF"]);
            Assert.False(subjects.EveryRecordItsOwn);
            Assert.Equal(3, p.Fields.Single(f => f.Path == "loc/shelf").Distinct);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void A_badly_made_xml_export_is_still_read_and_its_faults_said()
    {
        // declares Latin-1 and is UTF-8; uses a named character of HTML; holds a byte that is no UTF-8 in a second file
        var xml = "<?xml version=\"1.0\" encoding=\"ISO-8859-1\" ?>\n<db><rec><name>Haldin; Daphne (1899&ndash;1973)</name><firm>Bergé &amp; associés</firm></rec><rec><name>Other</name><firm>X</firm></rec></db>";
        var path = Temp("d.xml", Encoding.UTF8.GetBytes(xml));
        var second = Temp("e.xml", [.. Encoding.ASCII.GetBytes("<db><rec><name>Caf"), 0xE9, .. Encoding.ASCII.GetBytes("</name></rec><rec><name>B</name></rec></db>")]);
        try
        {
            var p = ExportProfiler.Profile(path);
            Assert.Equal(2, p.Records);
            Assert.Contains(p.Fields.Single(f => f.Path == "name").Samples, v => v == "Haldin; Daphne (1899\u20131973)");
            Assert.Contains(p.Fields.Single(f => f.Path == "firm").Samples, v => v == "Bergé & associés");
            Assert.Contains(p.Notes, n => n.Contains("read as UTF-8"));
            Assert.Contains(p.Notes, n => n.Contains("&ndash;"));
            var q = ExportProfiler.Profile(second);
            Assert.Equal(2, q.Records);
            Assert.Contains(q.Notes, n => n.StartsWith("1 bytes are not valid UTF-8"));
        }
        finally { File.Delete(path); File.Delete(second); }
    }

    [Fact]
    public void An_export_that_is_not_marc_is_read_by_rules_made_from_the_helpers_answer()
    {
        // the helper's answer (as advise-export keeps it) made into rules, and a record read by them and by nothing else
        var advice = ExportAdvice.Parse("""
            {"summary": "a catalogue", "record_id": {"field": "@ID", "reason": "unique"},
             "gather": [
               {"field": "maker", "holds": "person", "context": "makers", "label": "Maker", "about": "Who made it.", "list_separator": "", "subdivision_separator": "", "role": "brackets_at_end", "habits": "surname first", "confidence": "high", "reason": ""},
               {"field": "where", "holds": "place", "context": "places", "label": "Place", "about": "", "list_separator": "; ", "subdivision_separator": "", "role": "none", "habits": "", "confidence": "high", "reason": ""},
               {"field": "about", "holds": "subject", "context": "subjects", "label": "Subject", "about": "", "list_separator": "", "subdivision_separator": "--", "role": "none", "habits": "", "confidence": "high", "reason": ""},
               {"field": "shelf", "holds": "other", "context": "shelf", "label": "", "about": "", "list_separator": "", "subdivision_separator": "", "role": "none", "habits": "", "confidence": "low", "reason": ""}],
             "leave_alone": [], "record_kinds": [{"field": "kind", "reason": "books and files"}], "not_names": ["n/a"], "questions": []}
            """, "test");
        var None = new Dictionary<string, int>();
        ExportProfile Profile(params string[] paths) => new("x.xml", 0, "XML", "item", 1, [.. paths.Select(p => new FieldProfile(p, 1, 1, 0, 1, false, false, 1, 1, 1, [], [], None, None, None, None, None))], []);
        var (rules, notes) = advice.ToRules(Profile("@ID", "title", "date", "maker", "where", "about", "shelf", "kind"));
        Assert.Equal(new RecordReading("@ID", "title", "date"), rules.Record);
        Assert.Equal(["maker", "where", "about"], rules.Readings.Select(r => r.From));
        Assert.True(rules.Readings[0].RoleAtEnd); Assert.False(rules.Readings[1].RoleAtEnd);
        Assert.Equal(["about", "about:head", "about:sub", "maker", "where"], rules.Contexts.Keys.OrderBy(k => k, StringComparer.Ordinal));
        Assert.Equal(LinkedArtNet.Alignment.Reconciliation.PartsShape.List, rules.Contexts["where"].Parts!.Shape);
        Assert.Equal(";", rules.Contexts["where"].Parts!.Separator);
        Assert.Equal(["n/a"], rules.NotNames);
        Assert.Contains(notes, n => n.StartsWith("shelf:") && n.Contains("NOT in the rules"));   // what no context reads is said, not dropped in silence
        Assert.Contains(notes, n => n.Contains("GUESSED") && n.Contains("\"title\""));
        Assert.Contains(notes, n => n.StartsWith("kind sorts the records"));
        // the rules go to a file and come back the same
        var saved = LinkedArtNet.Alignment.Reconciliation.ProjectManifest.FromJson(rules.ToJson());
        Assert.Equal(rules.Record, saved.Record);

        var record = new List<(string, string)> { ("@ID", " B12 "), ("title", "A  book"), ("date", "printed 1907"), ("maker", "Doe, Jane [1850-1920] (editor)"), ("maker", "Roe, John"),
            ("where", "London; New York"), ("about", "Painting--Exhibitions"), ("shelf", "Q1"), ("maker", "  ") };
        var read = ExportCollector.ReadRecord(record, saved.Record!, saved.Readings, saved.Contexts)!;
        Assert.Equal(("B12", "A book", "1907"), (read.Id, read.Title, read.Year));
        Assert.Equal(["maker: Doe, Jane [1850-1920] [editor]", "maker: Roe, John", "where: London; New York", "where: London", "where: New York", "about: Painting--Exhibitions", "about:head: Painting", "about:sub: Exhibitions"],
            read.Names.Select(n => $"{n.Context}: {n.Text}" + (n.Roles.Count > 0 ? $" [{string.Join(", ", n.Roles)}]" : "")));
        Assert.Contains("\"role\":[\"Doe, Jane [1850-1920] (editor)\"]", read.FieldsJson);
        Assert.Null(ExportCollector.ReadRecord([("title", "no identifier")], saved.Record!, saved.Readings, saved.Contexts));
        // a value wholly in square brackets was supplied by the cataloguer: the name is within, the doubt and the supplying said beside it
        Assert.Equal(("Lyon", "supplied by the cataloguer"), MarcKnowledge.Supplied("[Lyon]"));
        Assert.Equal(("New York", "supplied by the cataloguer, in doubt"), MarcKnowledge.Supplied("[New York?]"));
        Assert.Equal(("Doe, Jane [1850-1920]", null), MarcKnowledge.Supplied("Doe, Jane [1850-1920]"));
        Assert.Equal(("[London] [Paris]", null), MarcKnowledge.Supplied("[London] [Paris]"));
        var supplied = ExportCollector.ReadRecord([("@ID", "B13"), ("where", "[Leicester?]")], saved.Record!, saved.Readings, saved.Contexts)!;
        Assert.Equal("Leicester", Assert.Single(supplied.Names).Text);
        Assert.Contains("Leicester (supplied by the cataloguer, in doubt)", supplied.FieldsJson);
        var imprintSupplied = MarcKnowledge.Subfields("$a [New York] : $b [The Gilliss Press], $c 1911.");
        Assert.Equal(["New York"], MarcKnowledge.Read(MarcKnowledge.Readings.First(r => r.Reading is { From: "264", Context: "place" }).Reading, imprintSupplied).Select(v => v.Text));
        Assert.Equal(["The Gilliss Press | supplied by the cataloguer"], MarcKnowledge.Read(MarcKnowledge.Readings.First(r => r.Reading is { From: "264", Context: "publisher" }).Reading, imprintSupplied).Select(v => v.Text + " | " + string.Join(", ", v.Roles)));
    }

    [Fact]
    public void A_phrase_round_a_name_is_kept_as_a_role_and_the_name_within_is_read()
    {
        // a project's own reading of a field MARC cannot settle (653 as former owners): the owner, 2026-12-04
        var owners = new FieldReading("653", "owner", "a", Around: ["The Estate of *", "Estate of *", "Collection of *", "* Estate", "* Collection"]);
        ReadValue Read(string written) => Assert.Single(MarcKnowledge.Read(owners, MarcKnowledge.Subfields(written)));
        static string Said(ReadValue v) => v.Text + " | " + string.Join(", ", v.Roles);
        Assert.Equal("Jane Doe | estate of", Said(Read("$a Estate of Jane Doe.")));
        Assert.Equal("Jane Doe | estate", Said(Read("$a Jane Doe Estate")));
        Assert.Equal("John and Mary Roe | collection", Said(Read("$a John and Mary Roe collection")));
        Assert.Equal("Jane Doe", Read("$a Jane Doe").Text);
        Assert.Empty(Read("$a Jane Doe").Roles);
        Assert.Equal("Estate of", Read("$a Estate of").Text);   // a phrase must leave a name
        // and the manifest carries a project's readings there and back
        var manifest = LinkedArtNet.Alignment.Reconciliation.ProjectManifest.FromJson((MarcKnowledge.Manifest() with { Readings = [owners] }).ToJson());
        Assert.Equal(owners.Around, Assert.Single(manifest.Readings).Around);
        Assert.Equal("653", manifest.Readings[0].From);
    }

    [Fact]
    public void Marc_fields_are_read_as_marc_means_them()
    {
        ReadValue One(string tag, string context, string written, string? indicators = null)
        {
            var reading = MarcKnowledge.Readings.Select(r => r.Reading).First(r => r.From == tag && r.Context == context && r.Holds(indicators));
            return Assert.Single(MarcKnowledge.Read(reading, MarcKnowledge.Subfields(written)));
        }
        var hodgkin = One("100", "person", "$a Hodgkin, Eliot, $d 1905-1987, $e author. $0 http://id.loc.gov/authorities/names/n50012345.", "1 ");
        Assert.Equal("Hodgkin, Eliot, 1905-1987", hodgkin.Text);
        Assert.Equal(["author"], hodgkin.Roles);
        Assert.Equal(["http://id.loc.gov/authorities/names/n50012345"], hodgkin.Identifiers);
        Assert.Equal("Bonhams (Firm : 2001)", One("110", "body", "$a Bonhams (Firm : 2001)").Text);
        Assert.Equal("Christie, Manson & Woods International Inc.", One("110", "body", "$a Christie, Manson & Woods International Inc.").Text);
        Assert.Equal("Christie, Manson & Woods", One("110", "body", "$a Christie, Manson & Woods.").Text);
        // the stop between a body and its part is the heading's own, as the authority file writes it
        Assert.Equal("Metropolitan Museum of Art (New York, N.Y.). Department of Drawings and Prints", One("710", "body", "$a Metropolitan Museum of Art (New York, N.Y.). $b Department of Drawings and Prints.").Text);
        Assert.Equal("Antique auctions--England--Oxford--Catalogs", One("650", "subject", "$a Antique auctions $z England $z Oxford $v Catalogs.").Text);
        Assert.Equal("Gadd, Jan--Art collections--Catalogs", One("600", "subject", "$a Gadd, Jan $x Art collections $v Catalogs.").Text);
        Assert.Equal("Smith, J.", One("700", "person", "$a Smith, J.", "1 ").Text);

        var imprint = MarcKnowledge.Subfields("$a London : $b Bonhams ; $a New York : $b Christie's, $c [2020]");
        Assert.Equal(["London", "New York"], MarcKnowledge.Read(MarcKnowledge.Readings.First(r => r.Reading is { From: "264", Context: "place" }).Reading, imprint).Select(v => v.Text));
        Assert.Equal(["Bonhams", "Christie's"], MarcKnowledge.Read(MarcKnowledge.Readings.First(r => r.Reading is { From: "264", Context: "publisher" }).Reading, imprint).Select(v => v.Text));
        // a family is told from a person by the first indicator
        Assert.Equal("family", MarcKnowledge.Readings.Select(r => r.Reading).First(r => r.From == "100" && r.Holds("3 ")).Context);
    }

    [Fact]
    public void A_marc_profile_leads_to_readings_and_another_export_to_fields_worth_a_look()
    {
        var path = Temp("p.mrc", [
            .. MarcRecord(("001", "ocm1"), ("100", "1 $aHodgkin, Eliot,$d1905-1987$0http://id.loc.gov/authorities/names/n50012345"), ("264", " 1$aLondon :$bBonhams,$c2015."), ("264", " 4$c©2015"), ("653", "  $aCollection of A. Person."), ("830", " 0$aSeries of things")),
            .. MarcRecord(("001", "ocm2"), ("110", "2 $aBonhams (Firm : 2001)"), ("650", " 0$aAuctions$zEngland$zLondon"), ("264", " 1$aLondon :$bBonhams,$c2016.")),
        ]);
        var other = Temp("p.xml", Encoding.UTF8.GetBytes("<db>" + string.Concat(Enumerable.Range(0, 30).Select(i => $"<r n=\"{i}\"><who>Smith, John, 18{i:00}-1900 (author)</who><what>Painting ; Portraits</what><when>19{i:00}</when></r>")) + "</db>"));
        try
        {
            var p = ExportProposer.Propose(ExportProfiler.Profile(path));
            Assert.Equal("001", p.RecordId);
            Assert.Equal(["100 person", "110 body", "264 place", "264 publisher", "650 subject"], p.Readings.Select(r => $"{r.Reading.From} {r.Reading.Context}"));
            Assert.Equal(2, p.Readings.Single(r => r.Reading is { From: "264", Context: "place" }).Fields); // the copyright date's 264 is not counted
            Assert.Equal(1, p.Readings.Single(r => r.Reading.From == "100").WithIdentifier);
            Assert.Contains("subject:sub", p.Contexts.Keys);
            Assert.DoesNotContain("genre", p.Contexts.Keys);
            Assert.Contains(p.ForAPerson, x => x.StartsWith("653:"));
            Assert.Contains(p.NotRead, x => x.StartsWith("830:"));
            Assert.Contains("= Hodgkin, Eliot, 1905-1987", p.ToText());

            var q = ExportProposer.Propose(ExportProfiler.Profile(other));
            Assert.Empty(q.Readings);
            Assert.Equal("@n", q.RecordId);
            Assert.Contains(q.ForAPerson, x => x.StartsWith("who:") && x.Contains("surname first") && x.Contains("role in brackets"));
            Assert.Contains(q.ForAPerson, x => x.StartsWith("what:") && x.Contains("a list?"));
            Assert.DoesNotContain(q.ForAPerson, x => x.StartsWith("when:"));
        }
        finally { File.Delete(path); File.Delete(other); }
    }

    [Fact]
    public void A_models_reading_of_a_profile_is_asked_for_in_a_fixed_shape_and_read_back()
    {
        var schema = ExportAdvice.Schema();
        Assert.Equal("object", schema["type"].GetString());
        Assert.False(schema["additionalProperties"].GetBoolean());
        Assert.Contains("gather", schema["required"].EnumerateArray().Select(x => x.GetString()));
        Assert.DoesNotContain("Christie", ExportAdvice.Instructions); // the instructions name no one project's data
        var advice = ExportAdvice.Parse("""
            {"summary":"A library catalogue.","record_id":{"field":"@ID","reason":"unique"},
             "gather":[{"field":"keywords","holds":"subject","context":"subject","label":"subject heading","about":"What the item is about.","list_separator":"","subdivision_separator":"-","role":"none","habits":"","confidence":"high","reason":"LCSH forms"}],
             "leave_alone":[{"field":"title","reason":"a title"}],"record_kinds":[{"field":"class","reason":"shelf classes"}],"not_names":["s.n."],"questions":["What is afilecsvx?"],"changes":[]}
            """, "a-model");
        // a second answer that words things differently and would have software do the same agrees; one with another divider does not
        string Second(string divider) => $$"""
            {"summary":"Another wording.","record_id":{"field":"@ID","reason":"every record has its own"},
             "gather":[{"field":"keywords","holds":"subject","context":"subjects","label":"subjects","about":"Subjects.","list_separator":"","subdivision_separator":"{{divider}}","role":"none","habits":"x","confidence":"medium","reason":"y"}],
             "leave_alone":[],"record_kinds":[{"field":"class","reason":"z"}],"not_names":[],"questions":[],"changes":["a divider"]}
            """;
        Assert.Empty(ExportAdvice.Parse(Second(" - "), "b-model").Differences(advice));
        var differs = ExportAdvice.Parse(Second("--"), "b-model");
        Assert.Equal(2, differs.Differences(advice).Count);
        Assert.Equal(["a divider"], differs.Changes);
        Assert.Contains("Another model's answer, to be checked", ExportAdvice.Compose(new ExportProfile("x.xml", 1, ExportProfiler.Xml, "r", 0, [], []), "{}"));
        Assert.Equal("@ID", advice.RecordId.Field);
        Assert.Equal("-", Assert.Single(advice.Gather).SubdivisionSeparator);
        Assert.Equal(["s.n."], advice.NotNames);
        Assert.Contains("subdivisions after \"-\"", advice.ToText());
    }

    [Fact]
    public void A_marc_record_yields_its_names_by_the_readings()
    {
        var path = Temp("c.mrc", MarcRecord(("001", "ocm9"), ("008", "150101s2015    enk           000 0 eng d"),
            ("100", "1 $aHodgkin, Eliot,$d1905-1987,$eauthor.$0http://id.loc.gov/authorities/names/n50012345"),
            ("245", "10$aEliot Hodgkin :$bpainter and collector /$cby someone."), ("250", "  $a2nd ed."),
            ("264", " 1$aLondon :$bHazlitt, Gooden & Fox,$c[2015]"), ("264", " 4$c©2015"),
            ("650", " 0$aPainting, British$y20th century$vExhibitions."), ("650", " 7$aPainting, British.$2fast$0(OCoLC)fst01050123"),
            ("700", "1 $aHandel, George Frideric,$d1685-1759.$tMessiah.$0http://id.loc.gov/authorities/names/no2004007336"),
            ("710", "2 $aHazlitt, Gooden & Fox.")));
        try
        {
            var record = Assert.Single(ExportProfiler.MarcRecords(path));
            var read = MarcCollector.ReadRecord(record, [.. MarcKnowledge.Readings.Select(r => r.Reading)], MarcKnowledge.Contexts)!;
            Assert.Equal("ocm9", read.Id);
            Assert.Equal("Eliot Hodgkin : painter and collector", read.Title);
            Assert.Equal("2015", read.Year);
            Assert.Equal([
                "person|Hodgkin, Eliot, 1905-1987|", "place|London|", "publisher|Hazlitt, Gooden & Fox|",
                "subject|Painting, British--20th century--Exhibitions|", "subject:head|Painting, British|subject", "subject:sub|20th century|subject", "subject:sub|Exhibitions|subject",
                "subject|Painting, British|", "person|Handel, George Frideric, 1685-1759|", "body|Hazlitt, Gooden & Fox|"],
                read.Names.Select(n => $"{n.Context}|{n.Text}|{n.Whole?.Context}"));
            Assert.Equal(["author"], read.Names[0].Roles);
            using var fields = System.Text.Json.JsonDocument.Parse(read.FieldsJson);
            Assert.Equal("2nd ed", fields.RootElement.GetProperty("edition")[0].GetString());
            Assert.Equal(["person: Hodgkin, Eliot, 1905-1987 = http://id.loc.gov/authorities/names/n50012345", "subject: Painting, British = (OCoLC)fst01050123"],
                fields.RootElement.GetProperty("identifiers").EnumerateArray().Select(x => x.GetString()));
            Assert.Equal(["Hodgkin, Eliot, 1905-1987 (author)"], fields.RootElement.GetProperty("role").EnumerateArray().Select(x => x.GetString()));
            // an identifier is its own name's: the person's line for the person's string, nothing for another name or an unknown scheme
            var line = "person: Hodgkin, Eliot, 1905-1987 = http://id.loc.gov/authorities/names/n50012345";
            Assert.Equal(["http://id.loc.gov/authorities/names/n50012345"], LinkedArtNet.Alignment.Reconciliation.Reconciler.AssertedFor(line, "person", StringKey.Normalise("Hodgkin, Eliot, 1905-1987")));
            Assert.Empty(LinkedArtNet.Alignment.Reconciliation.Reconciler.AssertedFor(line, "person", StringKey.Normalise("Hazlitt, Gooden & Fox")));
            Assert.Empty(LinkedArtNet.Alignment.Reconciliation.Reconciler.AssertedFor(line, "body", StringKey.Normalise("Hodgkin, Eliot, 1905-1987")));
            Assert.Empty(LinkedArtNet.Alignment.Reconciliation.Reconciler.AssertedFor("subject: Painting, British = (ICU)123456", "subject", StringKey.Normalise("Painting, British")));
            Assert.Equal(["http://viaf.org/viaf/12345"], LinkedArtNet.Alignment.Reconciliation.Reconciler.AssertedFor("VIAF: 12345", "person", "x"));
            Assert.Equal("identifiers", MarcKnowledge.Contexts["person"].AssertedField);
            // the rules a MARC project starts with name no collection's own knowledge
            var manifest = MarcKnowledge.Manifest();
            Assert.Null(manifest.HomePlace); Assert.Empty(manifest.Houses); Assert.Empty(manifest.BodyWords); Assert.Empty(manifest.LeaveOut);
            Assert.Contains("subject:sub", manifest.Contexts.Keys);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void A_fast_record_is_read_with_the_heading_it_was_made_from()
    {
        var path = Temp("f.mrc", (byte[])[.. MarcRecord(("001", "fst01050830"), ("150", "  $aPainting, French"), ("450", "  $aFrench painting"), ("750", " 0$aPainting, French$0(DLC)sh 85096698")),
            .. MarcRecord(("001", "fst00032029"), ("100", "1 $aDegas, Edgar,$d1834-1917"), ("700", "10$aDegas, Edgar,$d1834-1917$0(DLC)n  79045091")),
            .. MarcRecord(("001", "fst00815314"), ("150", "  $aArt$xPrivate collections"), ("750", " 0$aArt$0(DLC)sh 85007461"), ("750", " 0$aPrivate collections$0(DLC)sh2002006524"), ("750", " 7$aArt$0(uri)http://www.wikidata.org/entity/Q735")),
            .. MarcRecord(("001", "fst01356000"), ("130", " 0$aBible"))]);
        try
        {
            var read = ExportProfiler.MarcRecords(path).Select(r => LinkedArtNet.Alignment.Authorities.FastLoader.Read(r, DateTimeOffset.UnixEpoch, "t")).ToList();
            Assert.Equal("http://id.worldcat.org/fast/1050830", read[0]!.Uri);
            Assert.Equal(("fast", "Painting, French", "Type"), (read[0]!.Source, read[0]!.Label, read[0]!.Type));
            Assert.Equal(["Painting, French", "French painting"], read[0]!.Labels);
            Assert.Equal(["http://id.loc.gov/authorities/subjects/sh85096698"], read[0]!.SameAs);
            Assert.Equal(("Person", "http://id.loc.gov/authorities/names/n79045091", 1834), (read[1]!.Type, read[1]!.SameAs[0], read[1]!.Lifespan!.BeginEarliest!.Value.Year));
            Assert.Contains("Degas, Edgar", read[1]!.Labels);
            Assert.Equal("Art--Private collections", read[2]!.Label);
            // made of two headings, and a looser link beside them: the same as none of them
            Assert.Empty(read[2]!.SameAs);
            Assert.Contains("http://www.wikidata.org/entity/Q735", read[2]!.DataJson);
            Assert.Null(read[3]);
            // a record's own way of writing the number is the same address
            Assert.Equal(["http://id.worldcat.org/fast/1050830"], LinkedArtNet.Alignment.Reconciliation.Reconciler.AssertedFor("subject: Painting, French = (OCoLC)fst01050830", "subject", StringKey.Normalise("Painting, French")));
            Assert.Equal("fast", AuthorityUris.SourceOf(AuthorityUris.Canonical("http://id.worldcat.org/fast/01050830/")));
            Assert.Equal("http://id.loc.gov/authorities/genreForms/gf2014026098", LinkedArtNet.Alignment.Authorities.FastLoader.Link("(DLC)gf2014026098"));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void A_file_of_no_make_is_refused_plainly_and_delimited_text_is_described()
    {
        // JSON is not read; delimited text with a row of names is (SourceReadingTests has the rest)
        var path = Temp("c.json", Encoding.UTF8.GetBytes("[{\"id\": 1, \"name\": \"Smith\"}]"));
        var csv = Temp("c.csv", Encoding.UTF8.GetBytes("id,name\n1,Smith\n"));
        try
        {
            Assert.Throws<NotSupportedException>(() => ExportProfiler.Profile(path));
            Assert.Equal((ExportProfiler.Delimited, 1), (ExportProfiler.Profile(csv).Format, ExportProfiler.Profile(csv).Records));
        }
        finally { File.Delete(path); File.Delete(csv); }
    }
}
