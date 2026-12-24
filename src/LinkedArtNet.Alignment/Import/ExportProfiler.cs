using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace LinkedArtNet.Alignment.Import;

/// <summary>A value of a field and how many times the export has it.</summary>
public sealed record Counted(string Value, int Count);

/// <summary>
/// What one field of an export holds, counted and not interpreted. For XML the path is the element's path below the record
/// ("corpauthor", "names/name", "@ID" for an attribute); for MARC it is the tag ("100"), and a data field's value is written with
/// its subfields ("$a Hodgkin, Eliot, $d 1905-1987").
/// </summary>
/// <param name="Records">Records with at least one non-empty value of the field.</param>
/// <param name="Values">Non-empty values in all (a field may repeat in a record).</param>
/// <param name="Empty">Occurrences with nothing in them.</param>
/// <param name="Distinct">Different values seen; when <paramref name="DistinctCapped"/>, at least this many.</param>
/// <param name="EveryRecordItsOwn">Every record has exactly one value and no two records share one: a record identifier, or a title.</param>
/// <param name="Separators">Marks that may divide a list held in one value, with the number of values that contain each.</param>
/// <param name="Identifiers">Authority identifiers recognised in the values, by authority, with the number of values that carry one.</param>
/// <param name="Shapes">How the values are written (an inverted name, years, a role in brackets ...), with the number of values of each shape.</param>
/// <param name="Subfields">MARC only: each subfield code with the number of fields that have it.</param>
/// <param name="Indicators">MARC only: each pair of indicators ("1 ", " 0") with the number of fields that have it.</param>
public sealed record FieldProfile(
    string Path, int Records, long Values, int Empty, int Distinct, bool DistinctCapped, bool EveryRecordItsOwn, int MostInARecord, double MeanLength, int Longest,
    IReadOnlyList<Counted> Commonest, IReadOnlyList<string> Samples,
    IReadOnlyDictionary<string, int> Separators, IReadOnlyDictionary<string, int> Identifiers, IReadOnlyDictionary<string, int> Shapes,
    IReadOnlyDictionary<string, int> Subfields, IReadOnlyDictionary<string, int> Indicators);

/// <summary>One field of a MARC record: a control field has only its text; a data field has its indicators and its subfields in order.</summary>
public sealed record MarcDataField(string Tag, string? Indicators, string Text, IReadOnlyList<(char Code, string Text)> Subfields);

/// <summary>An export described without knowing it: its format, its records, and every field with counts and samples.</summary>
/// <param name="Format">One of <see cref="ExportProfiler.Marc"/>, <see cref="ExportProfiler.MarcXml"/>, <see cref="ExportProfiler.Xml"/>.</param>
/// <param name="RecordElement">XML only: the element taken to be one record, and why is in <paramref name="Notes"/>.</param>
public sealed record ExportProfile(string File, long Bytes, string Format, string? RecordElement, int Records, IReadOnlyList<FieldProfile> Fields, IReadOnlyList<string> Notes)
{
    /// <summary>The profile as a page of text: the fields in the order met, each with its counts, what was observed of its values, and samples.</summary>
    public string ToText(int samples = 5)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"{System.IO.Path.GetFileName(File)}: {Format}, {Records:N0} records, {Bytes:N0} bytes" + (RecordElement is null ? "" : $"; a record is <{RecordElement}>"));
        foreach (var n in Notes) sb.AppendLine($"  note: {n}");
        foreach (var f in Fields)
        {
            sb.AppendLine();
            sb.Append($"{f.Path}: in {f.Records:N0} of {Records:N0} records ({(Records == 0 ? 0 : 100.0 * f.Records / Records):0.#}%), {f.Values:N0} values, {f.Distinct:N0}{(f.DistinctCapped ? "+" : "")} different");
            if (f.MostInARecord > 1) sb.Append($", up to {f.MostInARecord} in a record");
            if (f.Empty > 0) sb.Append($", {f.Empty:N0} empty");
            if (f.Values > 0) sb.Append($"; length about {f.MeanLength:0}, longest {f.Longest:N0}");
            if (f.EveryRecordItsOwn) sb.Append("; every record has its own");
            sb.AppendLine();
            Line("subfields", f.Subfields, f.Path.Length == 3 ? "$" : "");
            Line("indicators", f.Indicators, "", quote: true);
            Line("written as", f.Shapes);
            Line("may divide a list", f.Separators, "", quote: true);
            Line("identifiers", f.Identifiers);
            if (f.Commonest.Count > 0 && f.Commonest[0].Count > 1)
                sb.AppendLine("  commonest: " + string.Join(" | ", f.Commonest.Where(c => c.Count > 1).Take(samples).Select(c => $"{Short(c.Value)} ({c.Count:N0})")));
            foreach (var s in f.Samples.Take(samples)) sb.AppendLine("    " + Short(s));
        }
        return sb.ToString();

        void Line(string what, IReadOnlyDictionary<string, int> counts, string prefix = "", bool quote = false)
        {
            if (counts.Count == 0) return;
            sb.AppendLine($"  {what}: " + string.Join(", ", counts.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key, StringComparer.Ordinal)
                .Select(kv => $"{(quote ? "\"" : "")}{prefix}{kv.Key}{(quote ? "\"" : "")} {kv.Value:N0}")));
        }
        static string Short(string v) => (v.Length > 140 ? v[..140] + "…" : v).Replace('\n', ' ').Replace('\r', ' ');
    }
}

/// <summary>
/// The first step of a project, "what do we actually have here": reads an export it has not been told about and describes it. It
/// recognises binary MARC (ISO 2709), MARCXML and any other XML made of repeated record elements; for each field it counts how many
/// records fill it, how many different values it has, how its values are written, what might divide a list inside one, and which
/// authority identifiers appear. It decides nothing: which fields are worth gathering is proposed from this profile and confirmed by
/// a person. The file is streamed; a record is held whole, one at a time.
/// </summary>
/// <remarks>
/// The MARC readings (the leader's record length and base address, the directory's twelve-character entries, the field and subfield
/// marks, leader position 9 for Unicode) are from my own knowledge of ISO 2709 and MARC 21, to be checked against the Library of
/// Congress's "MARC 21 Format for Bibliographic Data" (https://www.loc.gov/marc/bibliographic/) and its record structure
/// specification (https://www.loc.gov/marc/specifications/specrecstruc.html). The identifier patterns are likewise mine.
/// </remarks>
public static class ExportProfiler
{
    public const string Marc = "MARC (binary, ISO 2709)";
    public const string MarcXml = "MARCXML";
    public const string Xml = "XML";
    /// <summary>An archive's descriptions as Encoded Archival Description (EAD 2002 or EAD3): read by <see cref="EadReader"/>.</summary>
    public const string Ead = "EAD";
    /// <summary>Delimited text with a header row (CSV, tab-separated): each row a record, each column a field; read by <see cref="DelimitedText"/>.</summary>
    public const string Delimited = "Delimited text";
    private const string Ead2002Namespace = "urn:isbn:1-931666-22-9", Ead3Namespace = "http://ead3.archivists.org/schema/";

    /// <summary>The most different values counted for one field; past it only values already met are counted and the field says "at least".</summary>
    public const int MostDistinct = 100_000;
    private const int KeyLength = 160;
    private const string MarcNamespace = "http://www.loc.gov/MARC21/slim";

    public static ExportProfile Profile(string path, IProgress<string>? progress = null)
    {
        if (IsEad(path)) return ProfileEad(path, progress);
        if (IsSet(path)) return ProfileSet(path, progress);
        var bytes = new FileInfo(path).Length;
        var head = new byte[4096];
        int read;
        using (var f = File.OpenRead(path)) read = f.Read(head, 0, head.Length);
        var notes = new List<string>();
        var fields = new Dictionary<string, Tally>(StringComparer.Ordinal);
        var order = new List<string>();
        Tally Field(string p) { if (!fields.TryGetValue(p, out var t)) { fields[p] = t = new Tally(); order.Add(p); } return t; }

        string format; string? recordElement = null; int records;
        if (LooksLikeMarc(head, read))
        {
            format = Marc;
            records = 0; var notUnicode = 0; var broken = 0;
            foreach (var r in ReadMarc(path))
            {
                if (r is null) { broken++; continue; }
                records++;
                if (!r.Unicode) notUnicode++;
                Count(r.Fields, Field, records);
                if (records % 50_000 == 0) progress?.Report($"{records:N0} records");
            }
            if (notUnicode > 0) notes.Add($"{notUnicode:N0} records do not declare Unicode (leader position 9): read as Latin-1, so characters of MARC-8 beyond ASCII are not right");
            if (broken > 0) notes.Add($"{broken:N0} stretches of the file could not be read as a record and were passed over");
        }
        else
        {
            var text = Encoding.UTF8.GetString(head, 0, read);
            if (!text.TrimStart('﻿', ' ', '\r', '\n', '\t').StartsWith('<'))
            {
                if (!DelimitedText.Is(path)) throw new NotSupportedException("Neither binary MARC, nor XML, nor delimited text with a header row: the file begins with neither a MARC leader nor '<', and its first row has fewer than two fields divided by commas or by tabs.");
                var make = DelimitedText.Of(path);
                notes.Add($"delimited text: fields divided by {(make.Delimiter == '\t' ? "tabs" : "commas")}; the first row names the {make.Columns.Count} columns, each row after it is a record");
                if (make.Fallback) notes.Add("some bytes are not valid UTF-8: the file is read as Windows-1252");
                // every column is a field, one no row fills too
                foreach (var column in make.Columns) Field(column);
                records = 0;
                foreach (var record in DelimitedText.Records(path))
                {
                    records++;
                    Count(record.Select(f => new Value(f.Path, f.Text)), Field, records);
                    if (records % 50_000 == 0) progress?.Report($"{records:N0} records");
                }
                return new ExportProfile(path, bytes, Delimited, null, records, [.. order.Select(p => fields[p].ToProfile(p, records))], notes);
            }
            var source = new XmlSource(path, text);
            notes.AddRange(source.Notes);
            if (text.Contains(MarcNamespace, StringComparison.Ordinal))
            {
                format = MarcXml;
                records = 0;
                foreach (var r in ReadMarcXml(source)) { records++; Count(r.Fields, Field, records); if (records % 50_000 == 0) progress?.Report($"{records:N0} records"); }
            }
            else
            {
                format = Xml;
                var (depth, name, why) = RecordElementOf(source);
                recordElement = name; notes.Add(why);
                records = 0;
                foreach (var record in XmlRecords(source, depth, name))
                {
                    records++;
                    Count(Leaves(record), Field, records);
                    if (records % 50_000 == 0) progress?.Report($"{records:N0} records");
                }
            }
            if (source.NamedCharacters > 0) notes.Add($"{source.NamedCharacters:N0} named characters of HTML that XML does not know (such as &{source.FirstNamedCharacter};) were read as the characters they name");
        }
        return new ExportProfile(path, bytes, format, recordElement, records, [.. order.Select(p => fields[p].ToProfile(p, records))], notes);
    }

    // ---- counting, the same for every format ----

    private sealed record Value(string Path, string Text, string? Indicators = null, string? SubfieldCodes = null, IReadOnlyList<(char Code, string Text)>? Subs = null);

    private static void Count(IEnumerable<Value> values, Func<string, Tally> field, int record)
    {
        foreach (var v in values)
        {
            var t = field(v.Path);
            t.Add(v.Text.Trim(), record);
            if (v.Indicators is not null) Bump(t.Indicators, v.Indicators);
            if (v.SubfieldCodes is not null) foreach (var c in v.SubfieldCodes.Distinct()) Bump(t.Subfields, c.ToString());
        }
    }

    private static void Bump(Dictionary<string, int> d, string k) => d[k] = d.GetValueOrDefault(k) + 1;

    private sealed class Tally
    {
        private readonly Dictionary<string, int> _values = new(StringComparer.Ordinal);
        private readonly List<string> _samples = [];
        private readonly Random _random = new(17);
        private long _count, _length; private int _empty, _longest, _records, _lastRecord, _inThisRecord, _most; private bool _capped, _repeated;
        public readonly Dictionary<string, int> Separators = new(StringComparer.Ordinal), Identifiers = new(StringComparer.Ordinal), Shapes = new(StringComparer.Ordinal),
            Subfields = new(StringComparer.Ordinal), Indicators = new(StringComparer.Ordinal);

        public void Add(string v, int record)
        {
            if (v.Length == 0) { _empty++; return; }
            if (record != _lastRecord) { _records++; _lastRecord = record; _inThisRecord = 0; }
            if (++_inThisRecord > _most) _most = _inThisRecord;
            if (_inThisRecord > 1) _repeated = true;
            _count++; _length += v.Length; if (v.Length > _longest) _longest = v.Length;
            var key = v.Length > KeyLength ? v[..KeyLength] : v;
            if (_values.TryGetValue(key, out var n)) _values[key] = n + 1;
            else if (_values.Count < MostDistinct)
            {
                _values[key] = 1;
                // a spread of the different values, not the first few: each new value has an even chance of being one of the twelve kept
                if (_samples.Count < 12) _samples.Add(v); else if (_random.Next(_values.Count) is var i and < 12) _samples[i] = v;
            }
            else _capped = true;
            foreach (var s in SeparatorsIn(v)) Bump(Separators, s);
            foreach (var s in IdentifiersIn(v)) Bump(Identifiers, s);
            foreach (var s in ShapesOf(v)) Bump(Shapes, s);
        }

        public FieldProfile ToProfile(string path, int records) => new(path, _records, _count, _empty, _values.Count, _capped,
            !_capped && !_repeated && _records == records && records > 1 && _values.Count == records, _most, _count == 0 ? 0 : (double)_length / _count, _longest,
            [.. _values.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key, StringComparer.Ordinal).Take(8).Select(kv => new Counted(kv.Key, kv.Value))],
            [.. _samples], Kept(Separators), Kept(Identifiers), Kept(Shapes), Subfields, Indicators);

        // an observation is worth showing when it holds of more than a stray value: at least two values and one in two hundred
        private Dictionary<string, int> Kept(Dictionary<string, int> d) => d.Where(kv => kv.Value >= 2 && kv.Value * 200L >= _count).ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.Ordinal);
    }

    // a mark is counted whether or not spaces stand round it: counted apart, "a; b" and "a ; b" each fell under the share that is shown
    private static readonly string[] SeparatorMarks = ["||", "|", ";", "--", " / ", " and ", " & ", " : "];

    /// <summary>The marks in a value that may divide a list; of two marks one of which contains the other ("||" and "|", " ; " and ";") only the longer.</summary>
    public static IEnumerable<string> SeparatorsIn(string v)
    {
        var found = SeparatorMarks.Where(m => v.Contains(m, StringComparison.Ordinal)).ToList();
        return found.Where(m => !found.Any(o => o.Length > m.Length && o.Contains(m.Trim(), StringComparison.Ordinal)));
    }

    private static readonly (string Name, Regex Pattern)[] IdentifierPatterns =
    [
        ("VIAF", new(@"viaf\.org/viaf/\d+|\bVIAF(?:\s*ID)?\s*:?\s*\d{4,22}\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)),
        ("Getty ULAN", new(@"vocab\.getty\.edu/(?:page/)?ulan/\d+|\bULAN(?:\s*ID)?\s*:?\s*\d{6,12}\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)),
        ("Getty AAT", new(@"vocab\.getty\.edu/(?:page/)?aat/\d+|\(AAT\)\s*\d+", RegexOptions.IgnoreCase | RegexOptions.Compiled)),
        ("Getty TGN", new(@"vocab\.getty\.edu/(?:page/)?tgn/\d+", RegexOptions.IgnoreCase | RegexOptions.Compiled)),
        ("Library of Congress names", new(@"id\.loc\.gov/authorities/names/\w+|\(DLC\)\s*n[a-z]{0,2}\s?\d{8,10}\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)),
        ("Library of Congress subjects", new(@"id\.loc\.gov/authorities/subjects/\w+|\(DLC\)\s*sh\s?\d{8,10}\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)),
        ("Library of Congress genre/form", new(@"id\.loc\.gov/authorities/genreForms/\w+", RegexOptions.IgnoreCase | RegexOptions.Compiled)),
        ("FAST", new(@"id\.worldcat\.org/fast/\d+|\(OCoLC\)\s*fst\d+", RegexOptions.IgnoreCase | RegexOptions.Compiled)),
        ("Wikidata", new(@"wikidata\.org/(?:wiki|entity)/Q\d+", RegexOptions.IgnoreCase | RegexOptions.Compiled)),
        ("ISNI", new(@"isni\.org/isni/\d{15}[\dX]|\bISNI\s*:?\s*(?:\d{4}\s?){3}\d{3}[\dX]\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)),
        ("ORCID", new(@"orcid\.org/\d{4}-\d{4}-\d{4}-\d{3}[\dX]", RegexOptions.IgnoreCase | RegexOptions.Compiled)),
        ("GeoNames", new(@"geonames\.org/\d+", RegexOptions.IgnoreCase | RegexOptions.Compiled)),
        ("German National Library (GND)", new(@"d-nb\.info/gnd/[\dX-]+|\(DE-588\)[\dX-]+", RegexOptions.IgnoreCase | RegexOptions.Compiled)),
    ];

    /// <summary>The authorities whose identifiers a value carries, by address or by the labels cataloguers write ("VIAF ID: 123", "(OCoLC)fst0123").</summary>
    public static IEnumerable<string> IdentifiersIn(string v)
    {
        if (v.Length < 6 || !v.Any(char.IsDigit)) yield break;
        foreach (var (name, pattern) in IdentifierPatterns) if (pattern.IsMatch(v)) yield return name;
    }

    private static readonly Regex Inverted = new(@"^(?:\$a )?\p{Lu}[\p{L}'’\-]+(?: \p{L}[\p{L}'’\-]+)?, \p{Lu}", RegexOptions.Compiled);
    private static readonly Regex Years = new(@"\b1[0-9]{3}\b|\b20[0-2][0-9]\b", RegexOptions.Compiled);
    private static readonly Regex Lifespan = new(@"\b1[0-9]{3}\??\s*-\s*(?:(?:1[0-9]|20)[0-9]{2}\??)?(?=$|[\s)\].,;])|\b(?:b|d|fl|active|born|died)\.? ?(?:ca?\.? ?)?1[0-9]{3}\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex RoleInBrackets = new(@"\((?:[a-z][a-z .,&/-]{2,30})\)\s*\.?$", RegexOptions.Compiled);
    private static readonly Regex Qualifier = new(@"\((?:\p{Lu}[^()]{1,60})\)", RegexOptions.Compiled);
    private static readonly Regex OnlyNumber = new(@"^[\d\s.,/-]+$", RegexOptions.Compiled);
    private static readonly Regex Dated = new(@"^\d{1,2} \p{L}{3,9} \d{4}$|^\d{4}-\d{2}-\d{2}|^\d{1,2}/\d{1,2}/\d{2,4}$", RegexOptions.Compiled);

    /// <summary>How a value is written, as far as can be told without knowing what it means. A value may be of several shapes.</summary>
    public static IEnumerable<string> ShapesOf(string v)
    {
        if (Dated.IsMatch(v)) { yield return "a date"; yield break; }
        if (OnlyNumber.IsMatch(v)) { yield return "a number"; yield break; }
        if (v.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || v.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) { yield return "a web address"; yield break; }
        if (v.Length > 300) yield return "long text";
        if (Inverted.IsMatch(v)) yield return "a name, surname first";
        if (Lifespan.IsMatch(v)) yield return "with a span of years or a life date";
        else if (Years.IsMatch(v)) yield return "with a year";
        if (RoleInBrackets.IsMatch(v)) yield return "ends with lower-case words in brackets (a role?)";
        if (Qualifier.IsMatch(v)) yield return "with a capitalised word in brackets (a qualifier?)";
        if (v.StartsWith('[') || v.EndsWith(']')) yield return "in square brackets";
        if (v.Length <= 3 || (v.Length <= 8 && v.All(c => char.IsUpper(c) || char.IsDigit(c) || c is '/' or '-' or '.'))) yield return "a code";
    }

    // ---- several files as one export ----

    /// <summary>
    /// The ending of A SET OF EXPORTS (the owner, 2026-12-23: "a user might want to upload more than one export file before
    /// they even start aligning"): a small text file that names, one to a line, the files of ONE source system that are read
    /// together as one export, in the order to read them. Each is named by its own name alone and lies in the set's folder.
    /// A set is read wherever one export file is (collected, profiled, written from), so nothing that names "the export" of
    /// a system needs to know whether it came as one file or several. The files of a set are all MARC, or all EAD.
    /// </summary>
    public const string SetEnding = ".exports";

    public static bool IsSet(string path) => path.EndsWith(SetEnding, StringComparison.OrdinalIgnoreCase);

    /// <summary>The files a set names, by their own names, in its order; a line that is no plain file name is refused.</summary>
    public static IReadOnlyList<string> SetNames(string path)
    {
        var names = new List<string>();
        foreach (var line in File.ReadLines(path, Encoding.UTF8))
        {
            var name = line.Trim().TrimStart('\uFEFF');
            if (name.Length == 0) continue;
            if (name.IndexOfAny(['/', '\\', ':']) >= 0 || name is "." or ".." || IsSet(name)) throw new InvalidDataException($"A set of exports names its files by their own names, in its own folder: \"{name}\" is not such a name.");
            if (!names.Contains(name, StringComparer.OrdinalIgnoreCase)) names.Add(name);
        }
        return names;
    }

    /// <summary>The files of an export: a set's members by their full paths, in its order; of any other file, itself.</summary>
    public static IReadOnlyList<string> SetFiles(string path) =>
        !IsSet(path) ? [path] : [.. SetNames(path).Select(n => Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, n))];

    /// <summary>Writes a set: the names of its files, in the order to read them. Whole or not at all.</summary>
    public static void WriteSet(string path, IEnumerable<string> names)
    {
        var arriving = path + ".writing";
        File.WriteAllLines(arriving, names, new UTF8Encoding(false));
        File.Move(arriving, path, overwrite: true);
    }

    /// <summary>
    /// A set profiled as one export: every field counted over the records of every file. A record whose number an earlier
    /// record of the set had is passed over, as a collect passes it over: the first stands.
    /// </summary>
    private static ExportProfile ProfileSet(string path, IProgress<string>? progress)
    {
        var files = SetFiles(path);
        if (files.Count == 0) throw new InvalidDataException("The set of exports names no file.");
        var notes = new List<string> { $"{files.Count} files read together as one export: {string.Join(", ", files.Select(Path.GetFileName))}" };
        var fields = new Dictionary<string, Tally>(StringComparer.Ordinal);
        var order = new List<string>();
        Tally Field(string p) { if (!fields.TryGetValue(p, out var t)) { fields[p] = t = new Tally(); order.Add(p); } return t; }
        int records = 0, repeated = 0, binary = 0;
        var numbers = new HashSet<string>(StringComparer.Ordinal);
        foreach (var file in files)
        {
            var head = new byte[4096];
            int read;
            using (var f = File.OpenRead(file)) read = f.Read(head, 0, head.Length);
            var text = Encoding.UTF8.GetString(head, 0, read);
            var isBinary = LooksLikeMarc(head, read);
            if (!isBinary && !text.Contains(MarcNamespace, StringComparison.Ordinal)) throw new NotSupportedException($"Several files are read together as one export only where each is MARC, or each is EAD: \"{Path.GetFileName(file)}\" is not MARC.");
            if (isBinary) binary++;
            foreach (var r in isBinary ? ReadMarc(file) : ReadMarcXml(new XmlSource(file, text)))
            {
                if (r is null) continue;
                if (r.Fields.FirstOrDefault(v => v.Path == "001")?.Text.Trim() is { Length: > 0 } number && !numbers.Add(number)) { repeated++; continue; }
                records++;
                Count(r.Fields, Field, records);
                if (records % 50_000 == 0) progress?.Report($"{records:N0} records");
            }
        }
        if (repeated > 0) notes.Add($"{repeated:N0} records passed over: their number was already read (the first record of a number stands)");
        return new ExportProfile(path, files.Sum(f => new FileInfo(f).Length), binary == files.Count ? Marc : MarcXml, null, records, [.. order.Select(p => fields[p].ToProfile(p, records))], notes);
    }

    /// <summary>Whether the file is MARC: binary (a leader at its head) or MARCXML (the MARC 21 namespace in its first lines).</summary>
    public static bool IsMarc(string path)
    {
        if (IsSet(path)) { var files = SetFiles(path); return files.Count > 0 && files.All(IsMarc); }
        var head = new byte[4096];
        int read;
        using (var f = File.OpenRead(path)) read = f.Read(head, 0, head.Length);
        return LooksLikeMarc(head, read) || Encoding.UTF8.GetString(head, 0, read).Contains("http://www.loc.gov/MARC21/slim", StringComparison.Ordinal);
    }

    private static readonly Regex BeforeRoot = new(@"\A(?:\s|\uFEFF|<\?.*?\?>|<!--.*?-->|<!DOCTYPE(?:[^>\[]|\[.*?\])*>)*", RegexOptions.Compiled | RegexOptions.Singleline);
    private static readonly Regex RootTag = new(@"\G<(?:([A-Za-z_][\w.-]*):)?([A-Za-z_][\w.-]*)((?:[^>""']|""[^""]*""|'[^']*')*)>", RegexOptions.Compiled | RegexOptions.Singleline);

    /// <summary>
    /// Whether the file is an archive's descriptions as EAD: an XML file whose root element is "ead", in no namespace (EAD 2002
    /// by its DTD, named or not), in EAD 2002's namespace (by its schema), or in EAD3's. Only the file's head is read, and a
    /// DTD it names is not fetched. A set is EAD only if every file of it is.
    /// </summary>
    public static bool IsEad(string path)
    {
        if (IsSet(path)) { var files = SetFiles(path); return files.Count > 0 && files.All(IsEad); }
        var head = new byte[1 << 16];
        int read;
        using (var f = File.OpenRead(path)) read = f.ReadAtLeast(head, head.Length, throwOnEndOfStream: false);
        if (LooksLikeMarc(head, read)) return false;
        var text = Encoding.UTF8.GetString(head, 0, read);
        if (RootTag.Match(text, BeforeRoot.Match(text).Length) is not { Success: true } root || root.Groups[2].Value != "ead") return false;
        var prefix = root.Groups[1].Value;
        var declared = Regex.Match(root.Groups[3].Value, (prefix.Length == 0 ? @"\sxmlns" : @"\sxmlns:" + Regex.Escape(prefix)) + @"\s*=\s*[""']([^""']*)[""']");
        // EAD3 has two schemas (the plain one, and the one that keeps elements it deprecated), each under the same address
        return declared.Success ? declared.Groups[1].Value == Ead2002Namespace || declared.Groups[1].Value.StartsWith(Ead3Namespace, StringComparison.Ordinal) : prefix.Length == 0;
    }

    /// <summary>
    /// An XML file whole, opened as real exports need (the encoding it is really in, the named characters of HTML): for a
    /// reader that needs the nesting of its elements. A DTD it names is neither read nor fetched.
    /// </summary>
    internal static XDocument LoadXml(string path)
    {
        var head = new byte[4096];
        int read;
        using (var f = File.OpenRead(path)) read = f.Read(head, 0, head.Length);
        using var text = new XmlSource(path, Encoding.UTF8.GetString(head, 0, read)).Open();
        using var reader = XmlReader.Create(text, Settings);
        return XDocument.Load(reader);
    }

    /// <summary>
    /// An archive's descriptions profiled: one record for each description (the top one and every component), and the fields
    /// the reader keeps of each (<see cref="EadReader"/>) counted as any export's are.
    /// </summary>
    private static ExportProfile ProfileEad(string path, IProgress<string>? progress)
    {
        var files = SetFiles(path);
        var notes = new List<string>();
        if (IsSet(path)) notes.Add($"{files.Count} files read together as one export: {string.Join(", ", files.Select(Path.GetFileName))}");
        notes.Add("An archive's descriptions (EAD): each description, at every level, is a record; the fields are those the reader keeps of it.");
        var fields = new Dictionary<string, Tally>(StringComparer.Ordinal);
        var order = new List<string>();
        Tally Field(string p) { if (!fields.TryGetValue(p, out var t)) { fields[p] = t = new Tally(); order.Add(p); } return t; }
        int records = 0, repeated = 0;
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var r in EadReader.Records(path))
        {
            if (!ids.Add(r.Id)) { repeated++; continue; }
            records++;
            using var json = System.Text.Json.JsonDocument.Parse(r.FieldsJson);
            Count(json.RootElement.EnumerateObject().SelectMany(p => p.Value.EnumerateArray().Select(v => new Value(p.Name, v.GetString() ?? ""))).ToList(), Field, records);
            if (records % 50_000 == 0) progress?.Report($"{records:N0} records");
        }
        if (repeated > 0) notes.Add($"{repeated:N0} descriptions passed over: their reference code was already read in another file (the first stands)");
        return new ExportProfile(path, files.Sum(f => new FileInfo(f).Length), Ead, null, records, [.. order.Select(p => fields[p].ToProfile(p, records))], notes);
    }

    /// <summary>The records of a MARC file, binary or MARCXML, each as its fields in the record's order. A stretch of a binary file that is no record is passed over.</summary>
    public static IEnumerable<IReadOnlyList<MarcDataField>> MarcRecords(string path)
    {
        if (IsSet(path))
        {
            // every record of every file, in the set's order: whoever reads them says what a number met twice means
            foreach (var file in SetFiles(path)) foreach (var record in MarcRecords(file)) yield return record;
            yield break;
        }
        var head = new byte[4096];
        int read;
        using (var f = File.OpenRead(path)) read = f.Read(head, 0, head.Length);
        var records = LooksLikeMarc(head, read) ? ReadMarc(path) : ReadMarcXml(new XmlSource(path, Encoding.UTF8.GetString(head, 0, read)));
        foreach (var r in records)
            if (r is not null) yield return [.. r.Fields.Select(v => new MarcDataField(v.Path, v.Indicators, v.Text, v.Subs ?? []))];
    }

    /// <summary>
    /// The records of an XML export that is not MARC, each as its fields in the order written and by the names the profile gives
    /// them ("@ID" an attribute of the record, "keywords" an element below it, "a/b" one below that): for a reader of the export
    /// that needs what the profile learned of its make (which element is a record; the characters XML does not know).
    /// </summary>
    public static IEnumerable<IReadOnlyList<(string Path, string Text)>> XmlRecordFields(string path)
    {
        var head = new byte[4096];
        int read;
        using (var f = File.OpenRead(path)) read = f.Read(head, 0, head.Length);
        var text = Encoding.UTF8.GetString(head, 0, read);
        var (depth, name, _) = RecordElementOf(new XmlSource(path, text));
        foreach (var record in XmlRecords(new XmlSource(path, text), depth, name)) yield return [.. Leaves(record).Select(v => (v.Path, v.Text))];
    }

    /// <summary>
    /// THE RECORDS OF A FILE THAT IS NEITHER MARC NOR EAD, each as its (field, value) pairs in the order written: the rows of
    /// delimited text, each cell under its column's name (<see cref="DelimitedText"/>), or the records of any other XML, each
    /// value under its path (<see cref="XmlRecordFields"/>). The one reading of such a file: whoever describes it, gathers
    /// its names or writes its records reads it through here, so that a field is the same field to all three.
    /// </summary>
    public static IEnumerable<IReadOnlyList<(string Path, string Text)>> RecordFields(string path) =>
        BeginsAsXml(path) || !DelimitedText.Is(path) ? XmlRecordFields(path) : DelimitedText.Records(path);

    /// <summary>Whether the file's first character, a byte order mark and white space apart, is '&lt;'.</summary>
    public static bool BeginsAsXml(string path)
    {
        var head = new byte[4096];
        int read;
        using (var f = File.OpenRead(path)) read = f.Read(head, 0, head.Length);
        return Encoding.UTF8.GetString(head, 0, read).TrimStart('\uFEFF', ' ', '\r', '\n', '\t').StartsWith('<');
    }

    // ---- binary MARC ----

    private sealed record MarcRecord(bool Unicode, List<Value> Fields);

    private static bool LooksLikeMarc(byte[] head, int read) =>
        read >= 24 && head.Take(5).All(b => b is >= (byte)'0' and <= (byte)'9') && head.Skip(12).Take(5).All(b => b is >= (byte)'0' and <= (byte)'9') && head[10] == (byte)'2' && head[11] == (byte)'2';

    private static IEnumerable<MarcRecord?> ReadMarc(string path)
    {
        using var f = new BufferedStream(File.OpenRead(path), 1 << 16);
        var leader = new byte[24];
        while (true)
        {
            int first;
            do first = f.ReadByte(); while (first is '\r' or '\n' or 0x1D or ' '); // what stands between records in some files
            if (first < 0) yield break;
            leader[0] = (byte)first;
            if (!Fill(f, leader, 1, 23)) yield break;
            if (!int.TryParse(Encoding.ASCII.GetString(leader, 0, 5), out var length) || length < 25 || !int.TryParse(Encoding.ASCII.GetString(leader, 12, 5), out var data) || data < 25 || data > length)
            {
                // not a leader: go on to the next record mark and say one stretch was passed over
                int b; do b = f.ReadByte(); while (b >= 0 && b != 0x1D);
                yield return null;
                if (b < 0) yield break;
                continue;
            }
            var rest = new byte[length - 24];
            if (!Fill(f, rest, 0, rest.Length)) { yield return null; yield break; }
            var unicode = leader[9] == (byte)'a';
            var encoding = unicode ? Encoding.UTF8 : Encoding.Latin1;
            var fields = new List<Value>();
            for (var d = 0; d + 12 <= data - 24 - 1 && rest[d] != 0x1E; d += 12)
            {
                var tag = Encoding.ASCII.GetString(rest, d, 3);
                if (!int.TryParse(Encoding.ASCII.GetString(rest, d + 3, 4), out var len) || !int.TryParse(Encoding.ASCII.GetString(rest, d + 7, 5), out var start)) break;
                var at = data - 24 + start;
                if (len < 1 || at < 0 || at + len > rest.Length) continue;
                fields.Add(MarcField(tag, rest.AsSpan(at, len - 1), encoding));
            }
            yield return new MarcRecord(unicode, fields);
        }
    }

    private static bool Fill(Stream s, byte[] buffer, int offset, int count)
    {
        while (count > 0) { var n = s.Read(buffer, offset, count); if (n <= 0) return false; offset += n; count -= n; }
        return true;
    }

    private static Value MarcField(string tag, ReadOnlySpan<byte> field, Encoding encoding)
    {
        if (tag.StartsWith("00", StringComparison.Ordinal) || field.Length < 3 || field.IndexOf((byte)0x1F) < 0) return new Value(tag, encoding.GetString(field));
        var indicators = Encoding.ASCII.GetString(field[..2]);
        var sb = new StringBuilder(); var codes = new StringBuilder(); var subs = new List<(char Code, string Text)>();
        foreach (var part in encoding.GetString(field[2..]).Split('\u001F', StringSplitOptions.RemoveEmptyEntries))
        {
            codes.Append(part[0]); subs.Add((part[0], part[1..].Trim()));
            if (sb.Length > 0) sb.Append(' ');
            sb.Append('$').Append(part[0]).Append(' ').Append(part.AsSpan(1).Trim());
        }
        return new Value(tag, sb.ToString(), indicators, codes.ToString(), subs);
    }

    // ---- MARCXML ----

    private static XmlReaderSettings Settings => new() { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null, IgnoreComments = true, IgnoreProcessingInstructions = true, IgnoreWhitespace = false, CheckCharacters = false };

    private static IEnumerable<MarcRecord> ReadMarcXml(XmlSource source)
    {
        using var text = source.Open();
        using var reader = XmlReader.Create(text, Settings);
        reader.MoveToContent();
        while (!reader.EOF)
        {
            if (reader.NodeType != XmlNodeType.Element || reader.LocalName != "record" || reader.NamespaceURI != MarcNamespace) { reader.Read(); continue; }
            var record = (XElement)XNode.ReadFrom(reader);
            var fields = new List<Value>();
            foreach (var e in record.Elements())
            {
                var tag = (string?)e.Attribute("tag") ?? "";
                if (e.Name.LocalName == "controlfield") fields.Add(new Value(tag, e.Value));
                else if (e.Name.LocalName == "datafield")
                {
                    var subs = e.Elements().Where(s => s.Name.LocalName == "subfield").Select(s => (Code: ((string?)s.Attribute("code") ?? "?").PadRight(1)[0], Text: s.Value.Trim())).ToList();
                    fields.Add(new Value(tag, string.Join(' ', subs.Select(s => $"${s.Code} {s.Text}")), ((string?)e.Attribute("ind1") ?? " ").PadRight(1)[..1] + ((string?)e.Attribute("ind2") ?? " ").PadRight(1)[..1], new string([.. subs.Select(s => s.Code)]), [.. subs.Select(s => (s.Code, s.Text))]));
                }
            }
            yield return new MarcRecord(true, fields);
        }
    }

    // ---- XML as exports really are ----

    /// <summary>
    /// An XML file opened as real exports need: they declare one encoding and are written in another, hold bytes that are no character
    /// of either, and use the named characters of HTML ("&amp;ndash;") without the declarations XML wants. None of that stops the
    /// reading; each is counted and said in the profile's notes. The encoding: UTF-8 when the whole file is valid UTF-8, whatever it
    /// declares; otherwise the encoding it declares, when the system knows it; otherwise UTF-8 with each bad byte read as U+FFFD.
    /// </summary>
    private sealed class XmlSource
    {
        private readonly string _path; private readonly Encoding _encoding;
        public List<string> Notes { get; } = [];
        public int NamedCharacters; public string? FirstNamedCharacter;

        public XmlSource(string path, string head)
        {
            _path = path;
            var declared = Regex.Match(head, @"<\?xml[^>]*encoding\s*=\s*[""']([^""']+)[""']").Groups[1].Value;
            var (bad, beyondAscii) = Utf8Faults(path);
            Encoding? named = null;
            if (declared.Length > 0) try { named = Encoding.GetEncoding(declared); } catch (ArgumentException) { Notes.Add($"declares the encoding {declared}, which this system does not know"); }
            if (bad == 0)
            {
                _encoding = new UTF8Encoding(false, false);
                if (named is not null && named.CodePage != Encoding.UTF8.CodePage && named.CodePage != Encoding.ASCII.CodePage && beyondAscii)
                    Notes.Add($"declares the encoding {declared} but every byte of it is valid UTF-8: read as UTF-8");
            }
            else if (named is not null && named.CodePage != Encoding.UTF8.CodePage)
                _encoding = named;
            else
            {
                _encoding = new UTF8Encoding(false, false);
                Notes.Add($"{bad:N0} bytes are not valid UTF-8 and no other encoding is declared: each is read as the replacement character");
            }
        }

        public TextReader Open() => new NamedCharacterReader(new StreamReader(_path, _encoding, detectEncodingFromByteOrderMarks: true), this);

        private static (long Bad, bool BeyondAscii) Utf8Faults(string path)
        {
            var decoder = new UTF8Encoding(false, false).GetDecoder();
            var bytes = new byte[1 << 16]; var chars = new char[(1 << 16) + 8];
            long bad = 0; var beyond = false;
            using var f = File.OpenRead(path);
            int n;
            while ((n = f.Read(bytes, 0, bytes.Length)) > 0)
            {
                if (!beyond && bytes.AsSpan(0, n).ContainsAnyInRange((byte)0x80, (byte)0xFF)) beyond = true;
                var c = decoder.GetChars(bytes, 0, n, chars, 0, flush: false);
                bad += chars.AsSpan(0, c).Count('\uFFFD');
            }
            return (bad, beyond);
        }
    }

    /// <summary>Passes text through, turning each named character XML does not know into the character it names (escaped where XML needs it), or a space when HTML does not know it either.</summary>
    private sealed class NamedCharacterReader(TextReader inner, XmlSource source) : TextReader
    {
        private static readonly Regex Named = new(@"&([A-Za-z][A-Za-z0-9]{1,10});", RegexOptions.Compiled);
        private readonly char[] _chunk = new char[1 << 15];
        private string _ready = "", _held = ""; private int _at; private bool _ended;

        public override int Read(char[] buffer, int index, int count)
        {
            while (_at >= _ready.Length)
            {
                if (_ended) return 0;
                var n = inner.Read(_chunk, 0, _chunk.Length);
                var text = _held + new string(_chunk, 0, n);
                _held = "";
                if (n == 0) _ended = true;
                else if (text.LastIndexOf('&') is var amp and >= 0 && amp > text.Length - 13 && text.IndexOf(';', amp) < 0) { _held = text[amp..]; text = text[..amp]; } // a name cut by the chunk's end waits for the rest
                _ready = Named.Replace(text, m =>
                {
                    if (m.Groups[1].Value is "amp" or "lt" or "gt" or "quot" or "apos") return m.Value;
                    source.NamedCharacters++; source.FirstNamedCharacter ??= m.Groups[1].Value;
                    return System.Net.WebUtility.HtmlDecode(m.Value) is var decoded && decoded != m.Value ? System.Security.SecurityElement.Escape(decoded) ?? " " : " ";
                });
                _at = 0;
            }
            var take = Math.Min(count, _ready.Length - _at);
            _ready.CopyTo(_at, buffer, index, take);
            _at += take;
            return take;
        }

        public override int Read() { var one = new char[1]; return Read(one, 0, 1) == 0 ? -1 : one[0]; }
        public override int Peek() => -1;
        protected override void Dispose(bool disposing) { if (disposing) inner.Dispose(); base.Dispose(disposing); }
    }

    // ---- any other XML ----

    /// <summary>
    /// The element that is one record: at the shallowest depth below the root where one element name repeats, the name that repeats
    /// most. An export of ten thousand records has ten thousand of them side by side; the wrappers above them occur once.
    /// </summary>
    private static (int Depth, string Name, string Why) RecordElementOf(XmlSource source)
    {
        var counts = new Dictionary<(int Depth, string Name), int>();
        using (var text = source.Open())
        using (var reader = XmlReader.Create(text, Settings))
            while (reader.Read())
                if (reader.NodeType == XmlNodeType.Element && reader.Depth is >= 1 and <= 4) counts[(reader.Depth, reader.LocalName)] = counts.GetValueOrDefault((reader.Depth, reader.LocalName)) + 1;
        if (counts.Count == 0) throw new NotSupportedException("The XML has a root element and nothing below it.");
        foreach (var depth in counts.Keys.Select(k => k.Depth).Distinct().Order())
        {
            var (key, n) = counts.Where(kv => kv.Key.Depth == depth).OrderByDescending(kv => kv.Value).Select(kv => (kv.Key, kv.Value)).First();
            if (n >= 2) return (depth, key.Name, $"a record is taken to be <{key.Name}>: {n:N0} of them stand side by side {depth} level{(depth == 1 ? "" : "s")} below the root, the shallowest element that repeats");
        }
        var only = counts.Keys.OrderBy(k => k.Depth).First();
        return (only.Depth, only.Name, $"no element repeats: <{only.Name}> is taken to be the one record");
    }

    private static IEnumerable<XElement> XmlRecords(XmlSource source, int depth, string name)
    {
        using var text = source.Open();
        using var reader = XmlReader.Create(text, Settings);
        reader.MoveToContent();
        while (!reader.EOF)
        {
            if (reader.NodeType == XmlNodeType.Element && reader.Depth == depth && reader.LocalName == name) yield return (XElement)XNode.ReadFrom(reader);
            else reader.Read();
        }
    }

    /// <summary>A record's values by path: each attribute, and each element that holds text and no elements (an element with both gives its own text too).</summary>
    private static IEnumerable<Value> Leaves(XElement record)
    {
        foreach (var a in record.Attributes().Where(a => !a.IsNamespaceDeclaration)) yield return new Value("@" + a.Name.LocalName, a.Value);
        foreach (var v in Below(record, "")) yield return v;

        static IEnumerable<Value> Below(XElement parent, string prefix)
        {
            foreach (var e in parent.Elements())
            {
                var p = prefix + e.Name.LocalName;
                foreach (var a in e.Attributes().Where(a => !a.IsNamespaceDeclaration)) yield return new Value(p + "/@" + a.Name.LocalName, a.Value);
                if (!e.HasElements) yield return new Value(p, e.Value);
                else
                {
                    var own = string.Concat(e.Nodes().OfType<XText>().Select(t => t.Value)).Trim();
                    if (own.Length > 0) yield return new Value(p, own);
                    foreach (var v in Below(e, p + "/")) yield return v;
                }
            }
        }
    }
}
