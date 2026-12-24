using System.Text.Json;
using LinkedArtNet.Alignment.Import;
using LinkedArtNet.Alignment.Jobs;
using LinkedArtNet.Alignment.Reconciliation;

namespace LinkedArtNet.Alignment.Tests;

/// <summary>
/// An archive's descriptions as EAD, read without rules of a project's own: what is recognised as EAD, the record made of
/// each description at every level, the names it tags and where, and several files as one export.
/// </summary>
public class EadReaderTests
{
    internal const string Ead2002 = """
        <?xml version="1.0" encoding="UTF-8"?>
        <!DOCTYPE ead PUBLIC "+//ISBN 1-931666-00-8//DTD ead.dtd (Encoded Archival Description (EAD) Version 2002)//EN" "http://127.0.0.1:1/never-fetched/ead.dtd">
        <!-- a finding aid made for a test -->
        <ead>
          <eadheader><eadid>test-papers</eadid></eadheader>
          <archdesc level="fonds">
            <did>
              <unitid>TP</unitid>
              <unittitle>Papers of <persname role="creator">Alder, Thomas, 1851-1920</persname></unittitle>
              <unitdate normal="1870/1919">1870-1919</unitdate>
              <physdesc><extent>3 boxes</extent></physdesc>
              <origination><persname source="lcnaf" authfilenumber="n 79021164" role="collector">Alder, Thomas, 1851-1920</persname></origination>
            </did>
            <bioghist><head>Biography</head><p>Thomas Alder was a painter.</p><p>He worked with <corpname>Brook &amp; Sons</corpname>.</p></bioghist>
            <scopecontent><p>Letters and sketchbooks.</p></scopecontent>
            <controlaccess>
              <subject source="lcsh" authfilenumber="sh85098685">Painting, British</subject>
              <controlaccess><geogname source="tgn" authfilenumber="7011781">Bristol (England)</geogname></controlaccess>
              <genreform>Sketchbooks</genreform>
              <famname source="local" authfilenumber="F12">Alder family</famname>
              <name authfilenumber="https://viaf.org/viaf/12345">Somebody Unsorted</name>
            </controlaccess>
            <dsc>
              <c01 level="series">
                <did><unitid>TP/1</unitid><unittitle>Correspondence</unittitle><unitdate>1880-1900</unitdate></did>
                <scopecontent><p>Letters received, among them some from <persname>Mary Combe</persname> of <geogname>Bath</geogname>&mdash;and others.</p></scopecontent>
                <c02 level="file">
                  <did><unittitle>Letters from <persname>Combe, Mary</persname>, <unitdate>about 1885</unitdate></unittitle></did>
                </c02>
                <c02 level="otherlevel" otherlevel="bundle">
                  <did><unitid>TP/1</unitid><unittitle>Undated letters</unittitle></did>
                  <c03><did><unitid>TP/1/2/1</unitid><unittitle>A letter</unittitle></did></c03>
                </c02>
              </c01>
              <c01 level="series"><did><unitid>TP/2</unitid><unittitle>Sketchbooks</unittitle><unitdate normal="19010101">New Year 1901</unitdate></did></c01>
            </dsc>
          </archdesc>
        </ead>
        """;

    internal const string Ead3 = """
        <?xml version="1.0" encoding="UTF-8"?>
        <ead xmlns="http://ead3.archivists.org/schema/">
          <control><recordid>ead3-test</recordid></control>
          <archdesc level="collection">
            <did>
              <unittitle>Records of the works</unittitle>
              <unitdatestructured><daterange><fromdate standarddate="1902">1902</fromdate><todate standarddate="1910">1910</todate></daterange></unitdatestructured>
              <origination><corpname relator="creator" source="viaf" identifier="998877"><part>Dene Ironworks</part><part>Sheffield</part></corpname></origination>
            </did>
            <controlaccess>
              <persname identifier="http://www.wikidata.org/entity/Q42"><part localtype="surname">Dene</part><part localtype="forename">Arthur</part><part localtype="dates">1860-1931</part></persname>
              <persname source="local" identifier="P-17"><part>Nobody Known</part></persname>
            </controlaccess>
            <dsc><c><did><unitid>W/1</unitid><unittitle>Order books kept by <persname><part>Dene</part><part>Arthur</part></persname></unittitle></did></c></dsc>
          </archdesc>
        </ead>
        """;

    private const string Marc = "<?xml version=\"1.0\"?>\n<collection xmlns=\"http://www.loc.gov/MARC21/slim\"><record><leader>00000nam a2200000 a 4500</leader><controlfield tag=\"001\">b1</controlfield></record></collection>";

    private static string Folder()
    {
        var folder = Path.Combine(Path.GetTempPath(), "ead-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(folder);
        return folder;
    }

    private static string Written(string folder, string name, string text)
    {
        var path = Path.Combine(folder, name);
        File.WriteAllText(path, text);
        return path;
    }

    private static IReadOnlyList<string> Field(MarcCollector.Read record, string key)
    {
        using var json = JsonDocument.Parse(record.FieldsJson);
        return json.RootElement.TryGetProperty(key, out var values) ? [.. values.EnumerateArray().Select(v => v.GetString()!)] : [];
    }

    [Fact]
    public void An_ead_file_is_known_by_its_root_element()
    {
        var folder = Folder();
        try
        {
            Assert.True(ExportProfiler.IsEad(Written(folder, "dtd.xml", Ead2002)));
            Assert.True(ExportProfiler.IsEad(Written(folder, "plain.xml", "<ead><archdesc level=\"fonds\"><did><unitid>A</unitid></did></archdesc></ead>")));
            Assert.True(ExportProfiler.IsEad(Written(folder, "schema.xml", "<?xml version=\"1.0\"?><ead xmlns=\"urn:isbn:1-931666-22-9\" xmlns:xlink=\"http://www.w3.org/1999/xlink\"><archdesc/></ead>")));
            Assert.True(ExportProfiler.IsEad(Written(folder, "prefixed.xml", "<e:ead xmlns:e=\"urn:isbn:1-931666-22-9\"><e:archdesc/></e:ead>")));
            Assert.True(ExportProfiler.IsEad(Written(folder, "three.xml", Ead3)));
            Assert.False(ExportProfiler.IsEad(Written(folder, "marc.xml", Marc)));
            Assert.False(ExportProfiler.IsEad(Written(folder, "notes.xml", "<notes><ead>not the root</ead></notes>")));
            Assert.False(ExportProfiler.IsEad(Written(folder, "other.xml", "<ead xmlns=\"http://example.org/another\"><archdesc/></ead>")));
            Assert.False(ExportProfiler.IsEad(Written(folder, "leader.xml", "<leader>ead</leader>")));
            Assert.False(ExportProfiler.IsMarc(Path.Combine(folder, "dtd.xml")));
            // read by what is known of EAD, whatever a project's rules say
            Assert.Null(ProjectRuns.CannotRead(new ProjectManifest(), Path.Combine(folder, "dtd.xml")));
            Assert.Equal(ExportProfiler.Ead, ExportProfiler.Profile(Path.Combine(folder, "dtd.xml")).Format);
            Assert.Equal(6, ExportProfiler.Profile(Path.Combine(folder, "dtd.xml")).Records);
        }
        finally { Directory.Delete(folder, true); }
    }

    [Fact]
    public void Every_description_is_a_record_with_the_names_it_tags()
    {
        var folder = Folder();
        try
        {
            var records = EadReader.Records(Written(folder, "papers.xml", Ead2002)).ToList();
            // the reference code as written; the place among the parent's parts where there is none or the file has it already
            Assert.Equal(["TP", "TP/1", "TP/1/[1]", "TP/1/[2]", "TP/1/2/1", "TP/2"], records.Select(r => r.Id));
            var (top, series, file, bundle, item, sketchbooks) = (records[0], records[1], records[2], records[3], records[4], records[5]);
            Assert.Equal([[], ["TP"], ["TP/1"], ["TP/1"], ["TP/1/[2]"], ["TP"]], records.Select(r => Field(r, "parent")));
            Assert.Equal(["fonds", "series", "file", "bundle", "", "series"], records.Select(r => Field(r, "level").FirstOrDefault() ?? ""));

            // the title as plain text, what its inline elements hold kept; the date as written, the year from "normal" first
            Assert.Equal("Papers of Alder, Thomas, 1851-1920", top.Title);
            Assert.Equal(("1870", "1870-1919", "1870/1919"), (top.Year, Field(top, "date").Single(), Field(top, "datenormal").Single()));
            Assert.Equal(("Letters from Combe, Mary, about 1885", "1885", "about 1885"), (file.Title, file.Year, Field(file, "date").Single()));
            Assert.Equal(("1880", "1901", null), (series.Year, sketchbooks.Year, bundle.Year));
            Assert.Equal(["3 boxes"], Field(top, "extent"));
            Assert.Equal(["Letters and sketchbooks."], Field(top, "scope"));
            Assert.Equal(["Thomas Alder was a painter.\nHe worked with Brook & Sons."], Field(top, "bioghist"));
            // a named character of HTML, which XML does not know
            Assert.Equal(["Letters received, among them some from Mary Combe of Bath\u2014and others."], Field(series, "scope"));

            // who the material came from, the index terms, and the names tagged in the title and the prose: each where it is written
            static (string, string, string)[] Names(MarcCollector.Read r) => [.. r.Names.Select(n => (n.Context, n.Text, n.Field))];
            Assert.Equal(
            [
                ("archperson", "Alder, Thomas, 1851-1920", "creator"),
                ("archsubject", "Painting, British", "names"), ("archplace", "Bristol (England)", "names"), ("archgenre", "Sketchbooks", "names"),
                ("archfamily", "Alder family", "names"), ("archperson", "Somebody Unsorted", "names"),
                ("archperson", "Alder, Thomas, 1851-1920", "text"), ("archbody", "Brook & Sons", "text"),
            ], Names(top));
            Assert.Equal([("archperson", "Mary Combe", "text"), ("archplace", "Bath", "text")], Names(series));
            Assert.Equal([("archperson", "Combe, Mary", "text")], Names(file));
            // nothing said above is repeated below
            Assert.Empty(bundle.Names);
            Assert.Empty(item.Names);
            Assert.Empty(sketchbooks.Names);

            // a role; an authority file's number made its address, a full address taken as it stands, a number of no known file left out
            var creator = top.Names[0];
            Assert.Equal(["collector"], creator.Roles);
            Assert.Equal(["http://id.loc.gov/authorities/names/n79021164"], creator.Identifiers);
            Assert.Equal(["Alder, Thomas, 1851-1920 (collector)", "Alder, Thomas, 1851-1920 (creator)"], Field(top, "role"));
            Assert.Equal(
            [
                "archperson: Alder, Thomas, 1851-1920 = http://id.loc.gov/authorities/names/n79021164",
                "archsubject: Painting, British = http://id.loc.gov/authorities/subjects/sh85098685",
                "archplace: Bristol (England) = http://vocab.getty.edu/tgn/7011781",
                "archperson: Somebody Unsorted = https://viaf.org/viaf/12345",
            ], Field(top, "identifiers"));
            Assert.Empty(top.Names.Single(n => n.Text == "Alder family").Identifiers);
            Assert.Equal(["Alder, Thomas, 1851-1920"], Field(top, "creator"));
            Assert.Equal(["Alder, Thomas, 1851-1920", "Brook & Sons"], Field(top, "text"));
            // the cataloguer's identifier is read for the string it was written of, as a MARC record's is
            Assert.Equal(["http://id.loc.gov/authorities/names/n79021164"], Field(top, "identifiers").SelectMany(v => Reconciler.AssertedFor(v, "archperson", StringKey.Normalise("Alder, Thomas, 1851-1920"))));
        }
        finally { Directory.Delete(folder, true); }
    }

    [Fact]
    public void The_parts_of_an_ead3_name_are_joined()
    {
        var folder = Folder();
        try
        {
            var records = EadReader.Records(Written(folder, "works.xml", Ead3)).ToList();
            // a top description with no reference code is named by the file's own identifier
            Assert.Equal(["ead3-test", "W/1"], records.Select(r => r.Id));
            var top = records[0];
            Assert.Equal(("Records of the works", "1902", "1902 1910"), (top.Title, top.Year, Field(top, "date").Single()));
            Assert.Equal(
                [("archbody", "Dene Ironworks, Sheffield", "creator"), ("archperson", "Dene, Arthur, 1860-1931", "names"), ("archperson", "Nobody Known", "names")],
                top.Names.Select(n => (n.Context, n.Text, n.Field)));
            Assert.Equal(["creator"], top.Names[0].Roles);
            Assert.Equal(["http://viaf.org/viaf/998877"], top.Names[0].Identifiers);
            Assert.Equal(["http://www.wikidata.org/entity/Q42"], top.Names[1].Identifiers);
            Assert.Empty(top.Names[2].Identifiers);
            Assert.Equal("Order books kept by Dene, Arthur", records[1].Title);
            Assert.Equal([("archperson", "Dene, Arthur", "text")], records[1].Names.Select(n => (n.Context, n.Text, n.Field)));
        }
        finally { Directory.Delete(folder, true); }
    }

    [Fact]
    public void Several_ead_files_are_one_export_and_a_mixed_set_is_none()
    {
        var folder = Folder();
        try
        {
            Written(folder, "papers.xml", Ead2002);
            Written(folder, "works.xml", Ead3);
            Written(folder, "books.xml", Marc);
            var set = Path.Combine(folder, "x-archive" + ExportProfiler.SetEnding);
            ExportProfiler.WriteSet(set, ["papers.xml", "works.xml"]);
            Assert.True(ExportProfiler.IsEad(set));
            Assert.False(ExportProfiler.IsMarc(set));
            Assert.Null(ProjectRuns.CannotRead(new ProjectManifest(), set));
            Assert.Equal(["TP", "TP/1", "TP/1/[1]", "TP/1/[2]", "TP/1/2/1", "TP/2", "ead3-test", "W/1"], EadReader.Records(set).Select(r => r.Id));
            var profile = ExportProfiler.Profile(set);
            Assert.Equal((8, ExportProfiler.Ead), (profile.Records, profile.Format));

            // a set of MARC and EAD together is neither, and nothing reads it
            ExportProfiler.WriteSet(set, ["papers.xml", "books.xml"]);
            Assert.False(ExportProfiler.IsEad(set));
            Assert.False(ExportProfiler.IsMarc(set));
            Assert.Contains("not all of one kind", ProjectRuns.CannotRead(MarcKnowledge.Manifest(), set));
        }
        finally { Directory.Delete(folder, true); }
    }

    [Fact]
    public void The_rules_gain_what_an_archive_needs_and_nothing_else()
    {
        var marc = MarcKnowledge.Manifest() with { HomePlace = "England" };
        var with = EadKnowledge.AddTo(marc, "archive");
        Assert.Equal(marc.Contexts.Count + 6, with.Contexts.Count);
        Assert.All(EadKnowledge.Contexts.Keys, k => Assert.Matches("^[a-z]+$", k));
        Assert.Equal(("Archive catalogue", "Library catalogue", "England"), (with.Systems["archive"].Name, with.Systems["library"].Name, with.HomePlace));
        Assert.Equal(marc.NotNames, with.NotNames);
        Assert.Null(with.Contexts["archperson"].NamesMakers);
        // said twice, nothing changes; and what the rules already say of a context or a system stands
        Assert.Same(with, EadKnowledge.AddTo(with, "archive"));
        var own = with with { Contexts = new(with.Contexts, StringComparer.OrdinalIgnoreCase) { ["archplace"] = with.Contexts["archplace"] with { Label = "place, as this archive writes it" } } };
        Assert.Equal("place, as this archive writes it", EadKnowledge.AddTo(own, "papers").Contexts["archplace"].Label);
        Assert.Equal("Library catalogue", EadKnowledge.AddTo(marc, "library").Systems["library"].Name);
    }
}

[Collection("postgres")]
public class EadCollectTests(PostgresFixture pg)
{
    [PostgresFact]
    public async Task An_ead_file_is_collected_and_collected_again()
    {
        var ds = "ead-" + Guid.NewGuid().ToString("N")[..6];
        var folder = Path.Combine(Path.GetTempPath(), "ead-collect-" + ds);
        Directory.CreateDirectory(folder);
        try
        {
            var store = pg.Store;
            var now = DateTimeOffset.UtcNow;
            await store.UpsertProjectAsync(new Project(ds, "An archive", null, $"https://data.example.org/{ds}/", MarcKnowledge.Manifest().ToJson(), now, now));
            var file = Path.Combine(folder, "papers.xml");
            await File.WriteAllTextAsync(file, EadReaderTests.Ead2002);

            var (_, rules, _) = await ProjectRuns.SavedAsync(store, ds);
            var first = await ProjectRuns.CollectAsync(store, ds, rules, file, "archive", "one", create: true);
            Assert.Equal(("ead", 6, 0), (first.Rules, first.Report.Records, first.Report.Repeated));
            // the saved rules have the archive's contexts and its system, and keep what they had
            (_, rules, _) = await ProjectRuns.SavedAsync(store, ds);
            Assert.Equal(("Archive catalogue", "Library catalogue"), (rules.Systems["archive"].Name, rules.Systems["library"].Name));
            Assert.All(EadKnowledge.Contexts.Keys, k => Assert.Contains(k, rules.Contexts.Keys));
            Assert.Contains("person", rules.Contexts.Keys);

            var keys = await store.StringKeysAsync(ds);
            long Id(string context, string text) => keys[(context, StringKey.Normalise(text))];
            Assert.Equal(10, keys.Count);   // Alder once though written three times; Mary Combe twice, being written two ways
            Assert.Equal(first.Report.Created, keys.Count);
            // one occurrence for a string in a record, under the field first written: Alder is the creator, and is in the title too
            var alder = await store.ExamplesForAsync(Id("archperson", "Alder, Thomas, 1851-1920"), 10);
            Assert.Equal([("TP", "creator", "Papers of Alder, Thomas, 1851-1920", "1870")], alder.Select(x => (x.RecordId, x.Field, x.Title ?? "", x.Date ?? "")));
            Assert.Equal(["TP/1"], (await store.ExamplesForAsync(Id("archplace", "Bath"), 10)).Select(x => x.RecordId));
            Assert.Equal(["http://id.loc.gov/authorities/names/n79021164"],
                (await store.RecordFieldValuesAsync(Id("archperson", "Alder, Thomas, 1851-1920"), "identifiers")).SelectMany(v => Reconciler.AssertedFor(v, "archperson", StringKey.Normalise("Alder, Thomas, 1851-1920"))));
            Assert.Equal([("archive", 6, 0)], (await store.RecordSystemsAsync(ds)).Select(s => (s.System, s.Records, s.Gone)));
            var titles = await store.RecordTitlesAsync(ds, "archive");
            Assert.Equal(["TP", "TP/1", "TP/1/2/1", "TP/1/[1]", "TP/1/[2]", "TP/2"], titles.Select(t => t.RecordId).Order(StringComparer.Ordinal));

            // the same file again: nothing new, nothing gone
            var again = await ProjectRuns.CollectAsync(store, ds, rules, file, "archive", "two", create: true);
            Assert.Equal((6, 0, first.Report.Occurrences), (again.Report.Records, again.Report.Created, again.Report.Occurrences));
            Assert.Equal(first.Report.Occurrences, again.Cleared);
            Assert.Equal(10, (await store.StringKeysAsync(ds)).Count);
            Assert.Equal([("archive", 6, 0)], (await store.RecordSystemsAsync(ds)).Select(s => (s.System, s.Records, s.Gone)));

            // a changed file: a series gone, a name added to another
            await File.WriteAllTextAsync(file, EadReaderTests.Ead2002
                .Replace("<c01 level=\"series\"><did><unitid>TP/2</unitid><unittitle>Sketchbooks</unittitle><unitdate normal=\"19010101\">New Year 1901</unitdate></did></c01>", "")
                .Replace("<unittitle>Undated letters</unittitle>", "<unittitle>Undated letters to <persname>Fenn, Ruth</persname></unittitle>"));
            var changed = await ProjectRuns.CollectAsync(store, ds, rules, file, "archive", "three", create: true);
            Assert.Equal((5, 1), (changed.Report.Records, changed.Report.Created));
            Assert.Equal([("archive", 6, 1)], (await store.RecordSystemsAsync(ds)).Select(s => (s.System, s.Records, s.Gone)));
            keys = await store.StringKeysAsync(ds);
            Assert.Equal(["TP/1/[2]"], (await store.ExamplesForAsync(Id("archperson", "Fenn, Ruth"), 10)).Select(x => x.RecordId));
        }
        finally { Directory.Delete(folder, true); }
    }

    [Fact]
    public void EAD3_under_its_second_schema_is_EAD_and_a_container_is_kept_with_its_kind()
    {
        var file = Path.Combine(Path.GetTempPath(), "ead-" + Guid.NewGuid().ToString("N") + ".xml");
        try
        {
            File.WriteAllText(file, """
                <ead xmlns="http://ead3.archivists.org/schema/undeprecated/"><archdesc level="collection"><did><unitid>X</unitid><unittitle>Papers</unittitle></did>
                <dsc><c><did><container type="box">1</container><container type="folder">12</container><unittitle>Letters</unittitle></did></c></dsc></archdesc></ead>
                """, new System.Text.UTF8Encoding(true));
            Assert.True(ExportProfiler.IsEad(file));
            var read = EadReader.Records(file).Select(r => r!).ToList();
            Assert.Equal(2, read.Count);
            Assert.Contains("\"container\":[\"box 1\",\"folder 12\"]", read[1].FieldsJson.Replace(" ", "").Replace("box1", "box 1").Replace("folder12", "folder 12"));
        }
        finally { File.Delete(file); }
    }

    [Fact]
    public void A_component_without_a_reference_code_is_named_by_its_own_id_and_by_its_place_only_without_one()
    {
        var file = Path.Combine(Path.GetTempPath(), "ead-" + Guid.NewGuid().ToString("N") + ".xml");
        string Make(string extra) => $"""
            <ead><eadheader><eadid>MC 1</eadid></eadheader><archdesc level="collection"><did><unitid>MC 1</unitid><unittitle>Papers</unittitle></did>
            <dsc>{extra}<c id="ref7" level="series"><did><unittitle>Letters</unittitle></did>
              <c id="ref8"><did><unittitle>A</unittitle></did></c><c><did><unittitle>B</unittitle></did></c></c></dsc></archdesc></ead>
            """;
        try
        {
            File.WriteAllText(file, Make(""));
            Assert.Equal(["MC 1", "MC 1#ref7", "MC 1#ref8", "MC 1#ref7/[2]"], EadReader.Records(file).Select(r => r!.Id));
            // a series put in before it: the ids from the file hold; only the one made from a place could have moved
            File.WriteAllText(file, Make("<c id=\"ref99\" level=\"series\"><did><unittitle>New</unittitle></did></c>"));
            Assert.Equal(["MC 1", "MC 1#ref99", "MC 1#ref7", "MC 1#ref8", "MC 1#ref7/[2]"], EadReader.Records(file).Select(r => r!.Id));
        }
        finally { File.Delete(file); }
    }
}
