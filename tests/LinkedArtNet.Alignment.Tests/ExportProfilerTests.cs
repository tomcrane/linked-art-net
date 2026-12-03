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
            Assert.Equal(40, subjects.Separators[" ; "]);
            Assert.False(subjects.Separators.ContainsKey(";"));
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
    public void A_file_that_is_neither_is_refused_plainly()
    {
        var path = Temp("c.csv", Encoding.UTF8.GetBytes("id,name\n1,Smith\n"));
        try { Assert.Throws<NotSupportedException>(() => ExportProfiler.Profile(path)); }
        finally { File.Delete(path); }
    }
}
