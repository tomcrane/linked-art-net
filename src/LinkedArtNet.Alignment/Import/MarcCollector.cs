using System.Text.Json;
using System.Text.RegularExpressions;
using LinkedArtNet.Alignment.Reconciliation;
using LinkedArtNet.Alignment.Store;

namespace LinkedArtNet.Alignment.Import;

/// <summary>
/// Gathers a MARC export (binary or MARCXML) as one collect of one source system, by readings and not by code written for the
/// export: each record's row, each name a reading takes from it as a string of the reading's context, and each occurrence. The
/// readings are <see cref="MarcKnowledge.Readings"/> unless the project gives its own. What a record's own identifiers say of a
/// name ($0, $1) is kept in the record's fields ("identifiers": "context: name = identifier"), and the reconcile reads it as the
/// cataloguer's decision (<see cref="Reconciliation.ContextRule.AssertedField"/>, <see cref="Reconciliation.DecisionMethod.Asserted"/>).
/// </summary>
public sealed class MarcCollector(IAlignmentStore store)
{
    public sealed record Report(int Records, int Repeated, int Created, int Occurrences, int StringsCovered, int NamesWithIdentifier, IReadOnlyDictionary<string, int> ByContext);

    /// <summary>One name a record yields: the context, the text, the record field it is shown under, the whole it is a part of, and the identifiers the record carries for it.</summary>
    public sealed record Yielded(string Context, string Text, string Field, (string Context, string Text)? Whole, IReadOnlyList<string> Roles, IReadOnlyList<string> Identifiers);

    /// <summary>A record as the store keeps it and the names it yields. Null when the record has no control number (001).</summary>
    public sealed record Read(string Id, string? Title, string? Year, string FieldsJson, IReadOnlyList<Yielded> Names);

    private static readonly Regex FourDigits = new(@"\b(1[0-9]{3}|20[0-9]{2})\b", RegexOptions.Compiled);

    /// <summary>
    /// What one record says, by the readings. A whole value comes first, then the parts its context's rule divides it into (a
    /// subject's main heading and subdivisions; the members of a list), each carrying the whole. The record's fields for the desk
    /// are keyed by context ("person", "publisher", "place"), with its title, year and edition.
    /// </summary>
    public static Read? ReadRecord(IReadOnlyList<MarcDataField> record, IReadOnlyList<FieldReading> readings, IReadOnlyDictionary<string, ContextRuleJson> contexts)
    {
        var id = record.FirstOrDefault(f => f.Tag == "001")?.Text.Trim();
        if (string.IsNullOrEmpty(id)) return null;
        string? Sub(string tag, string codes, Func<MarcDataField, bool>? when = null) => record.Where(f => f.Tag == tag && (when is null || when(f)))
            .Select(f => MarcKnowledge.Tidy(string.Join(' ', f.Subfields.Where(s => codes.Contains(s.Code)).Select(s => s.Text)))).FirstOrDefault(t => t.Length > 0);
        var title = Sub("245", "ab");
        var imprintDate = Sub("264", "c", f => f.Indicators is { Length: 2 } i && i[1] == '1') ?? Sub("260", "c");
        var year = imprintDate is not null && FourDigits.Match(imprintDate) is { Success: true } m ? m.Value
            : record.FirstOrDefault(f => f.Tag == "008")?.Text is { Length: >= 11 } fixedField && FourDigits.IsMatch(fixedField[7..11]) ? fixedField[7..11] : null;

        var names = new List<Yielded>();
        var fields = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        void Field(string key, string value) { if (!fields.TryGetValue(key, out var l)) fields[key] = l = []; if (!l.Contains(value)) l.Add(value); }
        if (title is not null) Field("title", title);
        if (year is not null) Field("year", year);
        if (Sub("250", "ab") is { } edition) Field("edition", edition);
        foreach (var f in record)
            foreach (var reading in readings)
            {
                if (reading.From != f.Tag || !reading.Holds(f.Indicators)) continue;
                foreach (var v in MarcKnowledge.Read(reading, f.Subfields)) Yield(reading.Context, v, contexts, names, Field);
            }
        return new(id, title, year, JsonSerializer.Serialize(fields), names);
    }

    /// <summary>
    /// One value of a context taken into a record's names and its fields for the desk: the whole value, its role and identifiers,
    /// then the parts its context's rule divides it into. The same for a MARC field and for any other export's (<see cref="ExportCollector"/>).
    /// </summary>
    public static void Yield(string context, ReadValue v, IReadOnlyDictionary<string, ContextRuleJson> contexts, List<Yielded> names, Action<string, string> field)
    {
            field(context, v.Text);
            foreach (var role in v.Roles) field("role", $"{v.Text} ({role})");
            foreach (var identifier in v.Identifiers) field("identifiers", $"{context}: {v.Text} = {identifier}");
            names.Add(new(context, v.Text, context, null, v.Roles, v.Identifiers));
            if (!contexts.TryGetValue(context, out var rule) || rule.Parts is not { } parts) return;
            var pieces = v.Text.Split(parts.Separator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (pieces.Length < 2) return;
            for (var i = 0; i < pieces.Length; i++)
                names.Add(new(parts.Shape == PartsShape.Compound ? (i == 0 ? parts.HeadContext ?? context : parts.Context ?? context) : context,
                    pieces[i], context, (context, v.Text), [], []));
    }

    /// <param name="create">Make the strings the export yields that the store lacks (the wholes only: the reconcile makes the parts as it decides a whole); without it only known strings gain their records, as when collecting again after a reconcile.</param>
    public Task<Report> CollectAsync(string dataset, string path, string system, string collect, IReadOnlyDictionary<string, ContextRuleJson> contexts, bool create,
        IReadOnlyList<FieldReading>? readings = null, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        readings ??= [.. MarcKnowledge.Readings.Select(r => r.Reading)];
        return CollectReadsAsync(dataset, ExportProfiler.MarcRecords(path).Select(r => ReadRecord(r, readings, contexts)), system, collect, create, progress, ct);
    }

    /// <summary>The records of one collect, already read by whatever reads the export, written to the store: each record's row, the strings made when asked, and every occurrence.</summary>
    public async Task<Report> CollectReadsAsync(string dataset, IEnumerable<Read?> reads, string system, string collect, bool create, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        var keys = new Dictionary<(string Context, string Normalised), long>(await store.StringKeysAsync(dataset, ct));
        var rows = new List<SourceRecord>(); var batch = new List<StringExample>();
        var covered = new HashSet<long>(); var byContext = new Dictionary<string, int>(StringComparer.Ordinal);
        int records = 0, created = 0, occurrences = 0, identified = 0, repeated = 0;
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var maybe in reads)
        {
            ct.ThrowIfCancellationRequested();
            if (maybe is not { } read) continue;
            // an export may hold one control number twice (the first trial's did): the first record of a number stands, the rest are counted
            if (!ids.Add(read.Id)) { repeated++; continue; }
            records++;
            rows.Add(new SourceRecord(system, read.Id, read.Title, read.Year, read.FieldsJson, HeritageExampleCollector.Fingerprint(read.FieldsJson)));
            var seen = new HashSet<long>(); var position = 0;
            foreach (var n in read.Names)
            {
                position++;
                if (StringKey.Normalise(n.Text) is not { Length: > 0 } key) continue;
                if (!keys.TryGetValue((n.Context, key), out var stringId))
                {
                    if (!create || n.Whole is not null) continue;
                    keys[(n.Context, key)] = stringId = (await store.CollectAsync(dataset, n.Context, n.Text, ct: ct, count: false)).Id;
                    created++; byContext[n.Context] = byContext.GetValueOrDefault(n.Context) + 1;
                }
                if (!seen.Add(stringId)) continue;
                if (n.Identifiers.Count > 0) identified++;
                covered.Add(stringId);
                long? parent = n.Whole is { } w && keys.TryGetValue((w.Context, StringKey.Normalise(w.Text)), out var parentId) && parentId != stringId ? parentId : null;
                batch.Add(new StringExample(stringId, read.Id, system, read.Title, read.Year, n.Field, read.FieldsJson, parent, position));
                occurrences++;
            }
            if (rows.Count >= 500)
            {
                await store.PutRecordsAsync(dataset, collect, rows, ct); rows.Clear();
                await store.PutExamplesAsync(batch, ct); batch.Clear();
            }
            if (records % 5000 == 0) progress?.Report($"{records:N0} records read, {occurrences:N0} occurrences of {covered.Count:N0} strings");
        }
        await store.PutRecordsAsync(dataset, collect, rows, ct);
        if (batch.Count > 0) await store.PutExamplesAsync(batch, ct);
        await store.MarkRecordsGoneAsync(dataset, system, collect, ct);
        await store.CountStringRecordsAsync(dataset, ct);
        return new Report(records, repeated, created, occurrences, covered.Count, identified, byContext);
    }
}
