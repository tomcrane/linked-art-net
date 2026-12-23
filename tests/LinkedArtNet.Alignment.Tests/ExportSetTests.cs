using LinkedArtNet.Alignment.Import;
using LinkedArtNet.Alignment.Jobs;
using LinkedArtNet.Alignment.Reconciliation;

namespace LinkedArtNet.Alignment.Tests;

/// <summary>
/// Several files read as ONE export (the owner, 2026-12-23): a set names them, and is read wherever one export file is; the
/// further systems of a build as its argument writes them; and what a project's rules can read.
/// </summary>
public class ExportSetTests
{
    private static string Marc(params string[] numbers) =>
        "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<collection xmlns=\"http://www.loc.gov/MARC21/slim\">\n" + string.Concat(numbers.Select(n =>
            $"<record><leader>00000nam a2200000 a 4500</leader><controlfield tag=\"001\">{n}</controlfield><datafield tag=\"245\" ind1=\"1\" ind2=\"0\"><subfield code=\"a\">Book {n}</subfield></datafield></record>\n")) + "</collection>\n";

    private static string Folder()
    {
        var folder = Path.Combine(Path.GetTempPath(), "export-set-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(folder);
        return folder;
    }

    [Fact]
    public void A_set_is_read_as_one_export_in_its_order()
    {
        var folder = Folder();
        try
        {
            File.WriteAllText(Path.Combine(folder, "one.xml"), Marc("b1", "b2"));
            File.WriteAllText(Path.Combine(folder, "two.xml"), Marc("b2", "b3"));
            var set = Path.Combine(folder, "x-library" + ExportProfiler.SetEnding);
            ExportProfiler.WriteSet(set, ["one.xml", "two.xml"]);
            Assert.True(ExportProfiler.IsSet(set));
            Assert.False(ExportProfiler.IsSet(Path.Combine(folder, "one.xml")));
            Assert.Equal(["one.xml", "two.xml"], ExportProfiler.SetNames(set));
            Assert.True(ExportProfiler.IsMarc(set));
            // every record of every file, in order: whoever reads them passes over a number met before
            Assert.Equal(["b1", "b2", "b2", "b3"], ExportProfiler.MarcRecords(set).Select(r => r.First(f => f.Tag == "001").Text));
            // profiled as one export, a number met before counted once
            var profile = ExportProfiler.Profile(set);
            Assert.Equal((3, ExportProfiler.MarcXml), (profile.Records, profile.Format));
            Assert.Contains(profile.Notes, n => n.Contains("1 records passed over"));
            Assert.Equal(new FileInfo(Path.Combine(folder, "one.xml")).Length + new FileInfo(Path.Combine(folder, "two.xml")).Length, profile.Bytes);

            // a set names files of its own folder by their names alone, and never another set
            foreach (var line in new[] { "../one.xml", "sub/one.xml", "C:\\one.xml", "other.exports" })
            {
                File.WriteAllText(set, line + "\n");
                Assert.Throws<InvalidDataException>(() => ExportProfiler.SetNames(set));
            }
            // a set with a file that is not MARC is not MARC, and no rules read it
            File.WriteAllText(Path.Combine(folder, "notes.xml"), "<notes><note>x</note></notes>");
            ExportProfiler.WriteSet(set, ["one.xml", "notes.xml"]);
            Assert.False(ExportProfiler.IsMarc(set));
            Assert.Contains("only where each is MARC", ProjectRuns.CannotRead(MarcKnowledge.Manifest(), set));
        }
        finally { Directory.Delete(folder, true); }
    }

    [Fact]
    public void What_a_projects_rules_can_read()
    {
        var folder = Folder();
        try
        {
            var marc = Path.Combine(folder, "one.xml");
            var other = Path.Combine(folder, "notes.xml");
            File.WriteAllText(marc, Marc("b1"));
            File.WriteAllText(other, "<notes><note>x</note></notes>");
            // MARC is read whatever the rules; another make only by rules that say which field names a record and which are gathered
            Assert.Null(ProjectRuns.CannotRead(MarcKnowledge.Manifest(), marc));
            Assert.Null(ProjectRuns.CannotRead(new ProjectManifest(), marc));
            Assert.Contains("do not say how to read it", ProjectRuns.CannotRead(MarcKnowledge.Manifest(), other));
        }
        finally { Directory.Delete(folder, true); }
    }

    [Fact]
    public void The_further_systems_of_a_build_are_written_system_equals_export()
    {
        Assert.Empty(ProjectRuns.More((string?)null));
        Assert.Equal([("archive", "x-papers.xml"), ("slides", "x-slides.exports")], ProjectRuns.More("archive=x-papers.xml | slides=x-slides.exports"));
        Assert.Equal("archive=x-papers.xml|slides=x-a=b.mrc", ProjectRuns.More([("archive", "x-papers.xml"), ("slides", "x-a=b.mrc")]));
        Assert.Equal([("slides", "x-a=b.mrc")], ProjectRuns.More("slides=x-a=b.mrc"));
        Assert.Null(ProjectRuns.More(Array.Empty<(string, string)>()));
        foreach (var wrong in new[] { "archive", "=x.xml", "archive=", "Not A Name=x.xml", "archive=a.xml|archive=b.xml" })
            Assert.Throws<JobRefusalException>(() => ProjectRuns.More(wrong));
    }
}
