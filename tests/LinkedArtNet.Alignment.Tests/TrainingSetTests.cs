using LinkedArtNet.Alignment.Import;
using LinkedArtNet.Alignment.Reconciliation;
using LinkedArtNet.Alignment.Training;

namespace LinkedArtNet.Alignment.Tests;

public class TrainingSetTests
{
    private static readonly List<TrainingSet.Person> People =
    [
        new("n82020050", "Jekyll, Gertrude, 1843-1932", "English landscape architect and gardener, 1843-1932"),
        new("n50035115", "Adam, Robert, 1728-1792", "Scottish architect, 1728-1792"),
        new("n0", "Bunning, J. B. (James Bunstone), 1802-1863", "British architect, 1802-1863"),
        new("n1", "Lesser, Ludwig, 1869-1957", "German landscape architect, 1869-1957"),
    ];
    private static readonly List<TrainingSet.Named> Names =
    [
        new("subject", "garden", "http://id.loc.gov/authorities/subjects/sh85053109", "Gardens--England"),
        new("subject", "garden", "http://id.loc.gov/authorities/subjects/sh85074398", "Landscape architecture"),
        new("subject", "building", "http://id.loc.gov/authorities/subjects/sh85006653", "Architecture--Great Britain"),
        new("body", "any", "http://id.loc.gov/authorities/names/n80125844", "Royal Institute of British Architects"),
    ];
    private static readonly List<TrainingSet.Publisher> Publishers =
    [
        new("http://id.loc.gov/authorities/names/n50034267", "John Murray (Firm)", "John Murray", "London", 1780, 2000),
        new("http://id.loc.gov/authorities/names/n86066833", "Thames and Hudson", "Thames and Hudson", "London", 1949, 2015),
    ];

    [Fact]
    public void The_same_seed_makes_the_same_records_and_a_key_line_for_every_name()
    {
        var once = TrainingSet.Ordinary(People, Names, Publishers, 40, 7);
        var again = TrainingSet.Ordinary(People, Names, Publishers, 40, 7);
        Assert.Equal(TrainingSet.MarcXml(once).ToString(), TrainingSet.MarcXml(again).ToString());
        Assert.NotEqual(TrainingSet.MarcXml(once).ToString(), TrainingSet.MarcXml(TrainingSet.Ordinary(People, Names, Publishers, 40, 8)).ToString());

        var key = TrainingSet.Key(once);
        Assert.Equal(once.Sum(r => r.Fields.Count(f => f.Tag is "100" or "600" or "650" or "710")), key.Count);
        Assert.All(key, k => Assert.StartsWith("http://id.loc.gov/authorities/", k.Answer));
        // an ordinary record is of those written of in English, and by a publisher that was publishing that year
        Assert.DoesNotContain(key, k => k.Written.StartsWith("Lesser"));
        Assert.All(once, r => Assert.True(int.Parse(r.Year!) >= 1949 || !r.Fields.Any(f => f.Tag == "260" && f.Written.Contains("Thames"))));
        Assert.Equal("J. B. Bunning", People[2].Direct);
    }

    [Fact]
    public void The_collector_reads_from_the_file_the_names_the_key_has()
    {
        var records = TrainingSet.Ordinary(People, Names, Publishers, 25, 3);
        var key = TrainingSet.Key(records);
        var contexts = MarcKnowledge.Manifest().Contexts;
        var readings = MarcKnowledge.Readings.Select(r => r.Reading).ToList();
        var file = Path.Combine(Path.GetTempPath(), "training-" + Guid.NewGuid().ToString("N") + ".xml");
        try
        {
            TrainingSet.MarcXml(records).Save(file);
            var read = ExportProfiler.MarcRecords(file).Select(fields => MarcCollector.ReadRecord(fields, readings, contexts)!).ToList();
            Assert.Equal(25, read.Count);
            // every person and body the key has for a record is a name the collector yields from it, written the same
            foreach (var line in key.Where(k => k.Tag is "100" or "600" or "710"))
                Assert.Contains(read.Single(r => r.Id == line.Record).Names, n => n.Text == line.Written);
        }
        finally { File.Delete(file); }
    }
}
