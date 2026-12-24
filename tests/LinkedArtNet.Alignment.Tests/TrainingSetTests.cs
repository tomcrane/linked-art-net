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

    [Fact]
    public void A_planted_house_is_in_as_many_records_as_its_line_says_and_the_key_names_the_publisher_alone()
    {
        var people = new List<TrainingSet.Person> { new("n1", "Ash, Mary, 1800-1880", "English landscape architect") };
        var names = new List<TrainingSet.Named> { new("subject", "garden", "http://id.loc.gov/authorities/subjects/sh1", "Gardens"), new("subject", "building", "http://id.loc.gov/authorities/subjects/sh2", "Architecture") };
        var publishers = new List<TrainingSet.Publisher> { new("http://id.loc.gov/authorities/names/n9", "Oak (Firm)", "Oak", "London", 1700, 2000) };
        var houses = new List<TrainingSet.House> { new("ash", "Ash", "One firm.", [
            new("Ash and Sons", "260", "same", "own:ash", 3, 1850, 1860, "The firm.", "Exeter"),
            new("Ash Society", "710", "apart", "n7", 2, 1850, 1860, "Another body.", null, "n8") ]) };

        var records = TrainingSet.OfHouses(houses, people, names, publishers, 1);
        var key = TrainingSet.Key(records);

        Assert.Equal(5, records.Count);
        Assert.All(records, r => Assert.Equal(6, r.Lesson));
        var firm = key.Where(k => k.Tag == "260").ToList();
        Assert.Equal(3, firm.Count);
        Assert.All(firm, k => { Assert.Equal("Ash and Sons", k.Written); Assert.Equal("own:ash", k.Answer); });
        var society = key.Where(k => k.Tag == "710").ToList();
        Assert.Equal(2, society.Count);
        Assert.All(society, k => { Assert.Equal("http://id.loc.gov/authorities/names/n7", k.Answer); Assert.Equal("http://id.loc.gov/authorities/names/n8", k.Or); });
        Assert.Equal(TrainingSet.Key(TrainingSet.OfHouses(houses, people, names, publishers, 1)).Select(k => k.Record + k.Written), key.Select(k => k.Record + k.Written));
    }

    [Fact]
    public void The_archive_is_made_as_EAD_the_reader_reads_with_a_key_line_for_every_name_it_tags()
    {
        var top = new TrainingArchive.Node("collection", "Papers of Mary Ash", "1850-1880", Ref: "ASH", Normal: "1850/1880",
            Bioghist: "She wrote to <corpname>Oak & Sons</corpname> for forty years.",
            Names: [new("persname", "Ash, Mary, 1800-1880", "n1", "creator"), new("corpname", "Oak & Sons", "own:oak", "text")],
            Children: [new("series", "Letters", "1850-1860", N: 1, Names: [new("persname", "Elm, John", "n2", Cites: "lcnaf:n2"), new("geogname", "Exeter", "tgn:7011953")],
                Children: [new("item", "To Mr. Elm", "n.d.", N: 1, Link: ["L1"]), new("item", "To the same", "3 May 1851", N: 2, Normal: "1851-05-03", Access: "Closed.")])]);
        var key = TrainingArchive.Key(top);
        Assert.Equal(["ASH", "ASH", "ASH/1", "ASH/1"], key.Select(k => k.Record));
        Assert.Equal("http://vocab.getty.edu/tgn/7011953", key[3].Answer);
        Assert.Throws<InvalidDataException>(() => TrainingArchive.Ead(top, _ => null));   // a link the library does not have
        Assert.Throws<InvalidDataException>(() => TrainingArchive.Ead(top with { Bioghist = "Nothing tagged." }, _ => "A book."));

        var file = Path.Combine(Path.GetTempPath(), "training-" + Guid.NewGuid().ToString("N") + ".xml");
        try
        {
            TrainingArchive.Ead(top, _ => "A book.").Save(file);
            Assert.True(ExportProfiler.IsEad(file));
            var read = EadReader.Records(file).Select(r => r!).ToList();
            Assert.Equal(["ASH", "ASH/1", "ASH/1/1", "ASH/1/2"], read.Select(r => r.Id));
            // every name the key has is a name the reader yields from that description, written the same; nothing is copied down
            foreach (var line in key) Assert.Contains(read.Single(r => r.Id == line.Record).Names, n => n.Text == line.Written);
            Assert.Empty(read[2].Names);
            Assert.Contains("L1", read[2].FieldsJson);
        }
        finally { File.Delete(file); }
    }

    [Fact]
    public void The_photographs_are_made_as_a_spreadsheet_a_confirmed_reading_reads_with_a_key_line_for_every_name()
    {
        List<TrainingPhotographs.Row> rows =
        [
            new("F/1", "The border, \"grey\"", "H. Fenn", "July 1908", "Otterleigh, nr Taunton", "Miss Wynter; Mrs Prowse", Archive: "ASH/1",
                Answers: [new("Photographer", "H. Fenn", "own:fenn"), new("Place", "Otterleigh, nr Taunton", "own:otterleigh", Or: "tgn:7011240"),
                    new("People shown", "Miss Wynter", "own:wynter", false), new("People shown", "Mrs Prowse", "own:prowse", false)]),
            new("F/2", "The lawn", "H. Fenn", "1909", "Bath", "Miss Wynter and Miss Marsh",
                Answers: [new("Photographer", "H. Fenn", "own:fenn"), new("Place", "Bath", "tgn:7011197"), new("People shown", "Miss Wynter and Miss Marsh", "own:wynter", false, Or: "own:marsh")]),
        ];
        var key = TrainingPhotographs.Key(rows);
        Assert.Equal(["F/1", "F/1", "F/1", "F/1", "F/2", "F/2", "F/2"], key.Select(k => k.Record));
        Assert.Equal(("http://vocab.getty.edu/tgn/7011197", TrainingPhotographs.Lesson), (key[5].Answer, key[5].Lesson));
        Assert.Throws<InvalidDataException>(() => TrainingPhotographs.Key([rows[0] with { People = "Miss Wynter" }]));   // an answer for a name the cell does not have

        var file = Path.Combine(Path.GetTempPath(), "training-" + Guid.NewGuid().ToString("N") + ".csv");
        try
        {
            File.WriteAllText(file, TrainingPhotographs.Csv(rows));
            var described = SourceReadings.Describe(file);
            Assert.Equal((SourceReadings.Delimited, 2), (described.Format, described.Records));
            Assert.Equal(TrainingPhotographs.Columns, described.Fields.Select(f => f.Name));
            var trial = SourceReadings.Try(file, "photographs", [new("Number", "number"), new("Title", "title"), new("Date", "date"),
                new("Photographer", "person"), new("People shown", "person", Separator: ";"), new("Place", "place")]);
            Assert.Equal((2, 0, 0), (trial.Records, trial.NoNumber, trial.Repeated));
            Assert.Equal("The border, \"grey\"", trial.First[0].Title);
            // every name the key has is a name the reading yields from that row, written the same: the cell joined by "and" comes whole
            foreach (var line in key) Assert.Contains(trial.First.Single(r => r.Number == line.Record).Names.SelectMany(n => n.Values), v => v == line.Written);
        }
        finally { File.Delete(file); }
    }
}
