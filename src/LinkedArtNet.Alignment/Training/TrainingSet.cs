using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace LinkedArtNet.Alignment.Training;

/// <summary>One field of a training record: a MARC tag, its indicators and its subfields in order.</summary>
/// <param name="Answer">For a field that holds a name: what the name is. An authority record's address; "own" for one no authority holds (the project's own); null where the field is no name.</param>
/// <param name="Alone">Whether the rules are expected to settle it with no person: the walk's "most of it is done before you sit down".</param>
/// <param name="Why">The key's reason, in a sentence a learner reads when their decision differs.</param>
/// <param name="Or">A second answer the key takes (an authority's record of this one name of a body that has several).</param>
public sealed record TrainingField(string Tag, string Ind, List<string[]> Sub, string? Answer = null, bool Alone = true, string? Why = null, string? Or = null)
{
    /// <summary>The name the field holds: of an imprint, the publisher as written ($b, without the comma that ends it); of any other, the field as written.</summary>
    [JsonIgnore] public string Name => Tag == "260" ? string.Join(' ', Sub.Where(s => s[0] == "b").Select(s => s[1].TrimEnd(',', ' '))) : Written;
    /// <summary>The field as the collector reads a heading: its subfields joined by a space.</summary>
    [JsonIgnore] public string Written => string.Join(' ', Sub.Select(s => s[1]));
}

/// <summary>A record of the training catalogue. <c>lesson</c> 0 is an ordinary record: nothing planted in it.</summary>
public sealed record TrainingRecord(string Id, int Lesson, string? Year, List<TrainingField> Fields, string? About = null);

/// <summary>One line of the answer key: a name in a record, and what it is.</summary>
/// <param name="Or">A second answer the key takes.</param>
public sealed record KeyLine(string Record, int Lesson, string Tag, string Written, string Answer, bool Alone, string? Why, string? Or = null);

/// <summary>
/// THE TRAINING CATALOGUE (docs/20): the records of a made-up library whose people, bodies, publishers and subjects are real,
/// made by one generator from two things, so that records and key cannot drift apart: the LESSONS, a hand-written table of
/// records each planted to show one kind of decision, with the right answer for every name in them; and the ORDINARY records,
/// made in bulk from real headings written plainly, which the rules settle alone (the owner, 2026-12-22: "many of the strings
/// are automatically resolved and they are typically dealing with the residue"). The same seed makes the same catalogue.
/// The headings are from the authority files (training/sources, credited there); every title is invented.
/// </summary>
public static class TrainingSet
{
    public sealed record Person(string Loc, string Heading, string Described)
    {
        public string Uri => "http://id.loc.gov/authorities/names/" + Loc;
        private static readonly Regex Parts = new(@"^(?<name>.+), (?<born>\d{4})-(?<died>\d{4})$", RegexOptions.Compiled);
        public string Name => Parts.Match(Heading).Groups["name"].Value;
        public int Born => int.Parse(Parts.Match(Heading).Groups["born"].Value, CultureInfo.InvariantCulture);
        public int Died => int.Parse(Parts.Match(Heading).Groups["died"].Value, CultureInfo.InvariantCulture);
        /// <summary>"Jekyll, Gertrude" as "Gertrude Jekyll"; a name with no comma as it stands.</summary>
        public string Direct => Regex.Replace(Name, @"\s*\([^)]*\)", "").Split(", ", 2) is [var last, var first] ? $"{first.TrimEnd(',')} {last}" : Name;
        /// <summary>Whether an ordinary record is made of them: those who wrote and were written of in English.</summary>
        public bool OfTheShelf => Regex.IsMatch(Described, "^(British|English|Scottish|Welsh|Irish|American) ");
        public string Surname => Name.Split(',')[0];
        /// <summary>The name as a card of the 1950s has it: the surname and the initials of the forenames ("Bunning, J. B."), no title and no dates.</summary>
        public string OnACard => Regex.Replace(Name, @"\s*\([^)]*\)", "").Split(", ") is [var last, var first, ..]
            ? $"{last}, {string.Join(' ', first.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(w => char.ToUpperInvariant(w[0]) + "."))}" : Name;
        public bool OfGardens => Regex.IsMatch(Described, "landscape|garden|horticultur|nursery|botanical", RegexOptions.IgnoreCase);
    }

    public sealed record Named(string Kind, string Of, string Uri, string Heading);

    /// <summary>A publisher: its heading, the name as an imprint gives it, its town, and the years it published under that name (the last two from general knowledge: see training/README.md).</summary>
    public sealed record Publisher(string Uri, string Heading, string Imprint, string Town, int From, int To);

    public static List<Publisher> Publishers(string path) =>
        [.. File.ReadLines(path).Skip(1).Select(l => l.Split('\t')).Where(p => p.Length >= 6)
            .Select(p => new Publisher(p[0], p[1], p[2], p[3], int.Parse(p[4], CultureInfo.InvariantCulture), int.Parse(p[5], CultureInfo.InvariantCulture)))];

    public static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = global::System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping, PropertyNameCaseInsensitive = true,
    };

    public static List<Person> People(string path) =>
        [.. File.ReadLines(path).Skip(1).Select(l => l.Split('\t')).Where(p => p.Length >= 4).Select(p => new Person(p[0], p[2], p[3]))];

    public static List<Named> Names(string path) =>
        [.. File.ReadLines(path).Skip(1).Select(l => l.Split('\t')).Where(p => p.Length >= 4).Select(p => new Named(p[0], p[1], p[2], p[3]))];

    /// <summary>A name of a planted record as the table writes it: the tag, the name ($a), dates ($d) and role ($e), and the key's line for it.</summary>
    /// <param name="Answer">An authority record by its short number ("n82020050", "sh85053109"), or "own".</param>
    /// <param name="Had">The identifier an earlier catalogue had written on the name ($0), by its short number: right or wrong. The rules take a
    /// record's own identifier as its cataloguer's decision, so a wrong one is the mistake of an import, for the checks to find.</param>
    public sealed record PlantedName(string Tag, string A, string? D, string? E, string Answer, bool Alone, string Why, string? Had = null);

    /// <summary>A planted record as the table writes it (training/lessons.json): short, for a person to write and read.</summary>
    /// <param name="Imprint">Place and publisher as the card has them.</param>
    /// <param name="Subjects">Subject headings by their heading in sources/names.tsv.</param>
    /// <param name="About">What makes this one harder than the lesson's example, for the guide.</param>
    public sealed record Planted(string Id, int Lesson, string Year, string Title, string? By, List<string> Imprint, List<PlantedName> Names, List<string>? Subjects = null, string? About = null);

    public static string Address(string answer) => answer.StartsWith("own", StringComparison.Ordinal) ? answer
        : answer.StartsWith("sh", StringComparison.Ordinal) ? "http://id.loc.gov/authorities/subjects/" + answer : "http://id.loc.gov/authorities/names/" + answer;

    /// <summary>The planted records, each made into the fields of a record; a subject the sources do not have is refused by name.</summary>
    public static List<TrainingRecord> Lessons(string path, IReadOnlyList<Named> names)
    {
        if (!File.Exists(path)) return [];
        var planted = JsonSerializer.Deserialize<List<Planted>>(File.ReadAllText(path), Json) ?? [];
        return [.. planted.Select(p =>
        {
            var fields = new List<TrainingField>();
            foreach (var n in p.Names)
            {
                var person = n.Tag is "100" or "600" or "700";
                var sub = new List<string[]> { new[] { "a", n.A + (n.D is null ? "" : ",") } };
                if (n.D is not null) sub.Add(["d", n.D]);
                if (n.E is not null) sub.Add(["e", n.E]);
                if (n.Had is not null) sub.Add(["0", Address(n.Had)]);
                fields.Add(new(n.Tag, person ? "1 " : "2 ", sub, Address(n.Answer), n.Alone, n.Why));
            }
            fields.Add(new("245", "10", p.By is null ? [["a", p.Title + "."]] : [["a", p.Title + " /"], ["c", p.By + "."]]));
            fields.Add(new("260", "  ", [["a", p.Imprint[0] + " :"], ["b", p.Imprint[1] + ","], ["c", p.Year + "."]]));
            foreach (var heading in p.Subjects ?? [])
                fields.Add(Subject(names.FirstOrDefault(s => s.Kind == "subject" && s.Heading == heading) ?? throw new InvalidOperationException($"{p.Id}: the sources have no subject \"{heading}\".")));
            return new TrainingRecord(p.Id, p.Lesson, p.Year, fields, p.About);
        })];
    }

    // every title is invented; the words are only there to make a shelf that reads like one
    private static readonly string[] GardenThings = ["the herbaceous border", "walled gardens", "the rock garden", "orchard and kitchen garden", "water in the garden", "the woodland walk", "hardy perennials", "terraces and steps", "the rose garden", "hedges and topiary", "the wild garden", "bulbs for naturalising", "the small town garden", "garden ornament", "the cottage garden", "flowering shrubs"];
    private static readonly string[] BuildingThings = ["the smaller country house", "farm buildings", "cottages for rural labourers", "the English parish church", "town halls and market houses", "staircases and chimneypieces", "lodges and gateways", "almshouses", "village schools", "the timber roof", "brickwork", "the garden front", "stables and coach-houses", "shopfronts", "bridges", "the plaster ceiling"];
    private static readonly string[] ByGarden = ["Notes on {0}", "{0}: a practical treatise", "On the making of {0}", "Some remarks upon {0}", "{0}, with plans and planting lists", "A gardener's book of {0}", "{0} for amateurs", "Thirty years among {0}"];
    private static readonly string[] ByBuilding = ["Designs for {0}", "{0}: measured drawings and details", "An essay on {0}", "{0}, with plans and elevations", "Lectures on {0}", "{0}: a handbook for students", "Observations on {0}", "Examples of {0}"];
    private static readonly string[] AboutOne = ["{0}: a memoir", "The work of {0}", "{0} and his circle", "{0}, {1}-{2}: an exhibition", "The gardens and buildings of {0}", "{0}: drawings from the collection", "A catalogue of the designs of {0}", "{0}: a centenary appreciation", "Letters of {0}"];

    /// <summary>The ordinary records: <paramref name="count"/> of them, the same for the same seed.</summary>
    public static List<TrainingRecord> Ordinary(IReadOnlyList<Person> people, IReadOnlyList<Named> names, IReadOnlyList<Publisher> publishers, int count, int seed)
    {
        var random = new Random(seed);
        T Pick<T>(IReadOnlyList<T> from) => from[random.Next(from.Count)];
        var bodies = names.Where(n => n.Kind == "body").ToList();
        var subjects = names.Where(n => n.Kind == "subject").ToList();
        var shelf = people.Where(p => p.OfTheShelf).OrderBy(_ => random.Next()).ToList();
        var records = new List<TrainingRecord>();
        string Sentence(string s) => char.ToUpperInvariant(s[0]) + s[1..];
        TrainingField Heading(string tag, Person p) => new(tag, "1 ", [["a", p.Name + ","], ["d", $"{p.Born}-{p.Died}"]], p.Uri);
        for (var i = 0; i < count; i++)
        {
            var one = shelf[i % shelf.Count];
            // four in ten are books about someone, by someone who outlived them (where the shelf has one); the rest are by them
            var writers = shelf.Where(w => w.Loc != one.Loc && w.Died >= one.Died + 4 && w.Born + 30 <= Math.Min(w.Died, 2015)).ToList();
            var about = random.Next(10) < 4 && writers.Count > 0;
            var fields = new List<TrainingField>();
            string title; int year; var card = false;
            if (about)
            {
                var writer = Pick(writers);
                year = random.Next(Math.Max(one.Died + 3, writer.Born + 30), Math.Max(one.Died + 4, Math.Min(writer.Died, 2015)) + 1);
                title = string.Format(CultureInfo.InvariantCulture, Pick(AboutOne), one.Direct, one.Born, one.Died);
                fields.Add(Heading("100", writer));
                fields.Add(new("245", "10", [["a", title + " /"], ["c", $"by {writer.Direct}."]]));
                fields.Add(Heading("600", one) with { Ind = "10" });
            }
            else
            {
                year = random.Next(one.Born + 28, Math.Max(one.Born + 29, Math.Min(one.Died, one.Born + 72)) + 1);
                title = Sentence(string.Format(CultureInfo.InvariantCulture, Pick(one.OfGardens ? ByGarden : ByBuilding), Pick(one.OfGardens ? GardenThings : BuildingThings)));
                // one book in seven is on a card of Miss Calloway's (the history, 1951 to 1958): surname and initials, no dates,
                // and the title page not copied. The work of the residue: the key knows who it is, the rules may not.
                card = random.Next(7) == 0;
                fields.Add(card
                    ? new("100", "1 ", [["a", one.OnACard]], one.Uri, false, $"Miss Calloway's card: a surname and initials, no dates. A book on {(one.OfGardens ? "gardens" : "building")} of {year} by that name is {one.Heading}.")
                    : Heading("100", one));
                fields.Add(card ? new("245", "10", [["a", title + "."]]) : new("245", "10", [["a", title + " /"], ["c", $"by {one.Direct}."]]));
            }
            // a publisher that was publishing that year, in its own town (before any of them: the eldest)
            var inPrint = publishers.Where(p => p.From <= year && year <= p.To).ToList();
            var publisher = inPrint.Count > 0 ? Pick(inPrint) : publishers.OrderBy(p => p.From).First();
            fields.Add(new("260", "  ", [["a", (card && publisher.Town == "London" ? "Lond." : publisher.Town) + " :"], ["b", publisher.Imprint + ","], ["c", year.ToString(CultureInfo.InvariantCulture) + "."]]));
            var ofGardens = one.OfGardens;
            if (about) fields.Add(Subject(names.First(n => n.Heading == (ofGardens ? "Landscape architecture" : "Architecture--Great Britain"))));
            foreach (var subject in subjects.Where(s => s.Of == (ofGardens ? "garden" : "building")).OrderBy(_ => random.Next()).Take(1 + random.Next(2)))
            {
                if (fields.Any(f => f.Answer == subject.Uri)) continue;
                fields.Add(Subject(subject));
            }
            if (random.Next(4) == 0) { var body = Pick(bodies); fields.Add(new("710", "2 ", [["a", body.Heading]], body.Uri)); }
            records.Add(new($"ELA{i + 1:D5}", 0, year.ToString(CultureInfo.InvariantCulture), fields));
        }
        return records;
    }

    /// <summary>One way a house was written (training/houses.json), and what the key says of it.</summary>
    /// <param name="Tag">260 for an imprint, 110 or 710 for a body named in the record.</param>
    /// <param name="Is">"same" (the house under another name), "part" (a part of it) or "apart" (another thing).</param>
    /// <param name="Answer">An authority record by its short number, or "own:" and a name the key gives the project's own thing.</param>
    /// <param name="Or">A second record the key takes: an authority's record of this name alone, where it keeps one for each name of a body.</param>
    public sealed record HouseName(string Written, string Tag, string Is, string Answer, int Records, int From, int To, string Why, string? Town = null, string? Or = null);

    /// <summary>A planted house: names that share a word, some of them one thing written several ways, some parts, some apart.</summary>
    /// <param name="What">The answer in a paragraph, for the key and the guide.</param>
    public sealed record House(string Id, string Title, string What, List<HouseName> Names);

    public static List<House> Houses(string path) =>
        File.Exists(path) ? JsonSerializer.Deserialize<List<House>>(File.ReadAllText(path), Json) ?? [] : [];

    private static readonly string[] OfABody = ["Transactions", "Report of the council for the year", "A catalogue of the library", "Proceedings at the annual meeting", "List of fellows and members", "Rules and regulations", "Journal", "A guide for visitors", "Papers read before the members", "Annual report"];

    /// <summary>The records of the planted houses: each name in as many records as its line says, in the years it was used. Lesson 6.</summary>
    public static List<TrainingRecord> OfHouses(IReadOnlyList<House> houses, IReadOnlyList<Person> people, IReadOnlyList<Named> names, IReadOnlyList<Publisher> publishers, int seed)
    {
        var random = new Random(seed + 6);
        T Pick<T>(IReadOnlyList<T> from) => from[random.Next(from.Count)];
        var shelf = people.Where(p => p.OfTheShelf).ToList();
        var subjects = names.Where(n => n.Kind == "subject").ToList();
        var records = new List<TrainingRecord>();
        for (var h = 0; h < houses.Count; h++)
        {
            var number = 0;
            foreach (var name in houses[h].Names)
                for (var k = 0; k < name.Records; k++)
                {
                    var year = random.Next(name.From, name.To + 1);
                    var fields = new List<TrainingField>();
                    var house = new TrainingField(name.Tag, "2 ", [["a", name.Written]], Address(name.Answer), false, name.Why, name.Or is null ? null : Address(name.Or));
                    // an imprint is on somebody's book; a body named as the author has a report or a list of its own; a body added is beside an author
                    var writers = shelf.Where(w => w.Born + 28 <= year && year <= w.Died).ToList();
                    var writer = name.Tag == "110" || writers.Count == 0 ? null : Pick(writers);
                    var ofGardens = writer?.OfGardens ?? random.Next(2) == 0;
                    string title;
                    if (writer is null) title = name.Tag == "260" ? "A collection of pieces by several hands" : Pick(OfABody);
                    else
                    {
                        title = string.Format(CultureInfo.InvariantCulture, Pick(ofGardens ? ByGarden : ByBuilding), Pick(ofGardens ? GardenThings : BuildingThings));
                        title = char.ToUpperInvariant(title[0]) + title[1..];
                        fields.Add(new("100", "1 ", [["a", writer.Name + ","], ["d", $"{writer.Born}-{writer.Died}"]], writer.Uri));
                    }
                    fields.Add(writer is null ? new("245", "10", [["a", title + "."]]) : new("245", "10", [["a", title + " /"], ["c", $"by {writer.Direct}."]]));
                    if (name.Tag == "260")
                        fields.Add(house with { Ind = "  ", Sub = [["a", (name.Town ?? "London") + " :"], ["b", name.Written + ","], ["c", year.ToString(CultureInfo.InvariantCulture) + "."]] });
                    else
                    {
                        fields.Add(house);
                        var inPrint = publishers.Where(p => p.From <= year && year <= p.To).ToList();
                        var publisher = inPrint.Count > 0 ? Pick(inPrint) : publishers.OrderBy(p => p.From).First();
                        fields.Add(new("260", "  ", [["a", publisher.Town + " :"], ["b", publisher.Imprint + ","], ["c", year.ToString(CultureInfo.InvariantCulture) + "."]]));
                    }
                    fields.Add(Subject(Pick(subjects.Where(s => s.Of == (ofGardens ? "garden" : "building")).ToList())));
                    records.Add(new($"ELA-H{h + 1:D2}{++number:D2}", 6, year.ToString(CultureInfo.InvariantCulture), fields));
                }
        }
        return records;
    }

    private static TrainingField Subject(Named subject)
    {
        var pieces = subject.Heading.Split("--");
        var sub = new List<string[]> { new[] { "a", pieces[0] } };
        foreach (var piece in pieces.Skip(1)) sub.Add([piece is "England" or "Great Britain" or "Scotland" ? "z" : "x", piece]);
        return new("650", " 0", sub, subject.Uri);
    }

    private static readonly XNamespace Slim = "http://www.loc.gov/MARC21/slim";

    /// <summary>The records as MARCXML, in order of their numbers.</summary>
    public static XDocument MarcXml(IEnumerable<TrainingRecord> records) => new(new XElement(Slim + "collection", records.OrderBy(r => r.Id, StringComparer.Ordinal).Select(r =>
        new XElement(Slim + "record",
            new XElement(Slim + "leader", "00000nam a2200000 a 4500"),
            new XElement(Slim + "controlfield", new XAttribute("tag", "001"), r.Id),
            new XElement(Slim + "controlfield", new XAttribute("tag", "008"), $"900101s{(r.Year is { Length: 4 } y ? y : "    ")}    enk           000 0 eng d"),
            r.Fields.OrderBy(f => f.Tag, StringComparer.Ordinal).Select(f => new XElement(Slim + "datafield", new XAttribute("tag", f.Tag),
                new XAttribute("ind1", f.Ind.PadRight(2)[0]), new XAttribute("ind2", f.Ind.PadRight(2)[1]),
                f.Sub.Select(s => new XElement(Slim + "subfield", new XAttribute("code", s[0]), s[1]))))))));

    /// <summary>The answer key: a line for every field that holds a name.</summary>
    public static List<KeyLine> Key(IEnumerable<TrainingRecord> records) =>
        [.. records.OrderBy(r => r.Id, StringComparer.Ordinal).SelectMany(r => r.Fields.Where(f => f.Answer is not null)
            .Select(f => new KeyLine(r.Id, r.Lesson, f.Tag, f.Name, f.Answer!, f.Alone, f.Why, f.Or)))];

    /// <summary>Makes the catalogue's files in <paramref name="folder"/> from the sources and lessons beside them: <c>library.marcxml</c> and <c>key.json</c>,
    /// the archive's (<see cref="TrainingArchive"/>), whose descriptions point at records of the library by their numbers, and the photographs'
    /// (<see cref="TrainingPhotographs"/>), whose rows point at descriptions of the archive by their references.</summary>
    public static (int Ordinary, int Planted, int Names, int Alone, int Descriptions, int ArchiveNames, int Photographs, int PhotographNames) Make(string folder, int ordinary, int seed)
    {
        var people = People(Path.Combine(folder, "sources", "people.tsv"));
        var names = Names(Path.Combine(folder, "sources", "names.tsv"));
        var planted = Lessons(Path.Combine(folder, "lessons.json"), names);
        var publishers = Publishers(Path.Combine(folder, "sources", "publishers.tsv"));
        planted.AddRange(OfHouses(Houses(Path.Combine(folder, "houses.json")), people, names, publishers, seed));
        var records = Ordinary(people, names, publishers, ordinary, seed).Concat(planted).ToList();
        if (records.GroupBy(r => r.Id).FirstOrDefault(g => g.Count() > 1) is { } twice) throw new InvalidOperationException($"Two records are numbered {twice.Key}.");
        MarcXml(records).Save(Path.Combine(folder, "library.marcxml"));
        var key = Key(records);
        File.WriteAllText(Path.Combine(folder, "key.json"), JsonSerializer.Serialize(key, Json));
        var titles = records.ToDictionary(r => r.Id, r => r.Fields.FirstOrDefault(f => f.Tag == "245")?.Sub.FirstOrDefault(s => s[0] == "a")?[1], StringComparer.Ordinal);
        var archive = TrainingArchive.Make(folder, id => titles.GetValueOrDefault(id));
        var references = TrainingArchive.Walk(TrainingArchive.Read(Path.Combine(folder, "archive.json"))).Select(d => d.Ref).ToHashSet(StringComparer.Ordinal);
        var photographs = TrainingPhotographs.Make(folder, references.Contains);
        return (ordinary, planted.Count, key.Count, key.Count(k => k.Alone), archive.Descriptions, archive.Names, photographs.Rows, photographs.Names);
    }
}
