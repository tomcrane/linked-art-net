using System.Text.Json;
using System.Text.RegularExpressions;
using LinkedArtNet.Alignment.Reconciliation;

namespace LinkedArtNet.Alignment.Import;

/// <summary>
/// Which fields of an export's record say what the record is: the part of a project's rules that MARC has no need of (its control
/// number, title and imprint date are the format's) and that any other export must be told.
/// </summary>
/// <param name="Id">The field that names a record, as the profile writes fields: an element below the record ("stdno"), or "@ID" for an attribute of the record itself.</param>
/// <param name="Title">The field holding the record's title, shown at the desk beside a string; none when the export has none.</param>
/// <param name="Year">The field a four-figure year is taken from, for the desk and for what the dates of a record say of the people it names.</param>
public sealed record RecordReading(string Id, string? Title = null, string? Year = null);

/// <summary>
/// The ONE general reader of an export that is neither MARC nor EAD: delimited text, or XML of any make
/// (<see cref="ExportProfiler.RecordFields"/>), read by rules and by nothing written for that export. The rules are THE SOURCE
/// SYSTEM'S OWN where the project has them (<see cref="ProjectManifest.SourceRules"/>: how a person confirmed the file is
/// read), else the project's one older slot (<see cref="ProjectManifest.Record"/> and <see cref="ProjectManifest.Readings"/>). What a
/// field's value is made into: the text with its spaces closed up; a role in brackets at its end set beside the name where the
/// reading says so; a value wholly in square brackets taken as supplied by the cataloguer (<see cref="MarcKnowledge.Supplied"/>);
/// the name within a phrase the reading knows. A list in one value and a heading's subdivisions are the context
/// rule's to divide, as for every project: the whole value is gathered and its parts go with it. What it does NOT do, which the
/// reader written by hand for the first library did: send a name to another field by its role, read places out of notes, leave
/// records out by their kind, or mend a habit of punctuation: those are a project's knowledge, to be said in its rules when the
/// rules can say them (the owner, 2026-11-30: a project starts as a dump of records with no special rules).
/// </summary>
public static class ExportCollector
{
    private static readonly Regex TrailingRole = new(@"\s*\(([^()]+)\)$", RegexOptions.Compiled);
    private static readonly Regex FourDigits = new(@"\b(1[0-9]{3}|20[0-9]{2})\b", RegexOptions.Compiled);

    private static string Clean(string v) => string.Join(' ', v.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    /// <summary>A field's value as a reading takes it; null when nothing is left of it.</summary>
    public static ReadValue? Value(FieldReading reading, string written)
    {
        var text = Clean(written);
        var roles = new List<string>();
        if (reading.RoleAtEnd && TrailingRole.Match(text) is { Success: true, Index: > 0 } role) { roles.Add(Clean(role.Groups[1].Value)); text = text[..role.Index].TrimEnd(); }
        if (text.Length == 0) return null;
        (text, var supplied) = MarcKnowledge.Supplied(text);
        if (supplied is not null) roles.Add(supplied);
        var (name, phrase) = MarcKnowledge.Within(text, reading.Around);
        if (phrase is not null) roles.Add(phrase);
        return new ReadValue(name, roles, []);
    }

    /// <summary>What one record says, by the project's rules. Null when the record has nothing in the field that names it.</summary>
    public static MarcCollector.Read? ReadRecord(IReadOnlyList<(string Path, string Text)> record, RecordReading how, IReadOnlyList<FieldReading> readings, IReadOnlyDictionary<string, ContextRuleJson> contexts)
    {
        string? First(string? path) => path is null ? null : record.Where(f => string.Equals(f.Path, path, StringComparison.OrdinalIgnoreCase)).Select(f => Clean(f.Text)).FirstOrDefault(t => t.Length > 0);
        if (First(how.Id) is not { } id) return null;
        var title = First(how.Title);
        var year = First(how.Year) is { } dated && FourDigits.Match(dated) is { Success: true } m ? m.Value : null;
        var names = new List<MarcCollector.Yielded>();
        var fields = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        void Field(string key, string value) { if (!fields.TryGetValue(key, out var l)) fields[key] = l = []; if (!l.Contains(value)) l.Add(value); }
        if (title is not null) Field("title", title);
        if (year is not null) Field("year", year);
        foreach (var f in record)
            foreach (var reading in readings)
                if (string.Equals(reading.From, f.Path, StringComparison.OrdinalIgnoreCase))
                    foreach (var written in Divided(f.Text, reading.Separator))
                        if (Value(reading, written) is { } v) MarcCollector.Yield(reading.Context, v, contexts, names, Field);
        return new(id, title, year, JsonSerializer.Serialize(fields), names);
    }

    /// <summary>
    /// The names one value holds: the value itself where no mark divides it; else its parts, in order, those with nothing in
    /// them dropped. The mark is taken as written ("\n" is a line feed; a line written with a carriage return too is the same line).
    /// </summary>
    public static IEnumerable<string> Divided(string value, string? separator)
    {
        if (string.IsNullOrEmpty(separator)) return [value];
        if (separator == "\n") value = value.Replace("\r\n", "\n").Replace('\r', '\n');
        return value.Split(separator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    /// <summary>One collect of such an export by the rules that hold for its source system; the store is written as for a MARC export.</summary>
    public static Task<MarcCollector.Report> CollectAsync(MarcCollector collector, string dataset, string path, string system, string collect, ProjectManifest manifest, bool create,
        IProgress<string>? progress = null, CancellationToken ct = default)
    {
        if (manifest.ReadingOf(system) is not { } how) throw new InvalidOperationException("The project's rules do not say which field names a record (\"record\": { \"id\": ... }).");
        // the project's one older slot gathers nothing without readings; a source read as a person confirmed may name no names at all
        if (how.Readings.Count == 0 && !how.OfSource) throw new InvalidOperationException("The project's rules have no readings: nothing says which fields to gather.");
        return collector.CollectReadsAsync(dataset, ExportProfiler.RecordFields(path).Select(r => ReadRecord(r, how.Record, how.Readings, manifest.Contexts)), system, collect, create, progress, ct);
    }
}
