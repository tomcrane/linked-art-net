using System.Text;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;
using LinkedArtNet.Alignment.Store;

namespace LinkedArtNet.Alignment.Import;

/// <summary>
/// The collect of an archive catalogued in DScribe, as the Paul Mellon Centre's is exported (looked at 2026-11-28; design in
/// docs/00-plan.md, "The archive's collector"): an authority file of the people and families the archive names (ISAAR records: a
/// structured name, a code, dates, an activity, and where a cataloguer gave one an identifier in another authority, written into a
/// text field) and the descriptions (ISAD(G) records: reference number, title, date, level), which name an authority by its code.
/// <para>
/// Unlike the library's collect, which finds the records of strings an earlier import made, this one MAKES the strings: each
/// authority's name is a string of the field <see cref="NameContext"/> (a family's of <see cref="FamilyContext"/>), standing in its
/// own authority record (system <see cref="AuthoritySystem"/>, the record's identifier its code) and in every description that
/// relates to it (system <see cref="DescriptionSystem"/>, the identifier the reference number). The authority record keeps the
/// identifier as the cataloguer wrote it, in the field <see cref="IdentifierField"/>, which the manifest names as the field's
/// asserted identifier (<see cref="Reconciliation.ContextRule.AssertedField"/>), and the export's own record id, by which the
/// earlier pipeline published the authority.
/// </para>
/// </summary>
public sealed class DScribeArchiveCollector(IAlignmentStore store)
{
    public const string AuthoritySystem = "archive-authority", DescriptionSystem = "archive";
    public const string NameContext = "archive.name", FamilyContext = "archive.family";
    public const string IdentifierField = "identifier";

    public sealed record Report(int Authorities, int NewStrings, int Descriptions, int Occurrences, int Related, int UnknownCodes, int GoneAuthorities, int GoneDescriptions);

    private static IEnumerable<string> Values(XElement record, string field) =>
        record.Elements().Where(e => e.Name.LocalName == field).Select(e => e.Value.Trim()).Where(v => v.Length > 0);

    private static string Json(params (string Name, IEnumerable<string> Values)[] fields)
    {
        var kept = new Dictionary<string, string[]>(StringComparer.Ordinal);
        foreach (var (name, values) in fields)
            if (values.Where(v => !string.IsNullOrWhiteSpace(v)).Distinct(StringComparer.Ordinal).ToArray() is { Length: > 0 } some) kept[name] = some;
        return JsonSerializer.Serialize(kept);
    }

    private static async IAsyncEnumerable<XElement> RecordsAsync(string path, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct)
    {
        // read as UTF-8 with invalid bytes replaced, not refused, as the library's export is
        using var text = new StreamReader(path, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: false), detectEncodingFromByteOrderMarks: true);
        using var reader = XmlReader.Create(text, new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore, IgnoreWhitespace = true, Async = true });
        while (!reader.EOF)
        {
            ct.ThrowIfCancellationRequested();
            if (reader.NodeType != XmlNodeType.Element || reader.LocalName != "DScribeRecord") { await reader.ReadAsync(); continue; }
            yield return (XElement)XNode.ReadFrom(reader);
        }
    }

    /// <summary>
    /// Reads the authority file, then the descriptions when given. <paramref name="collect"/> names this reading (the export's date);
    /// a record of either system that it did not read is marked gone. The caller clears the two systems' earlier occurrences first.
    /// </summary>
    public async Task<Report> CollectAsync(string dataset, string authoritiesPath, string? descriptionsPath, string collect, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        var known = await store.StringKeysAsync(dataset, ct);
        var byCode = new Dictionary<string, (long StringId, string Name)>(StringComparer.OrdinalIgnoreCase);
        var rows = new List<SourceRecord>();
        var examples = new List<StringExample>();
        int authorities = 0, created = 0, occurrences = 0;
        await foreach (var record in RecordsAsync(authoritiesPath, ct))
        {
            var code = Values(record, "Code").FirstOrDefault();
            var name = Values(record, "PersonName").FirstOrDefault() ?? Values(record, "FamilyName").FirstOrDefault() ?? Values(record, "CorporateName").FirstOrDefault();
            if (code is null || name is null) continue;
            authorities++;
            var type = Values(record, "RecordType").FirstOrDefault() ?? "Person";
            var context = type.Equals("Person", StringComparison.OrdinalIgnoreCase) ? NameContext : FamilyContext;
            var isNew = !known.ContainsKey((context, StringKey.Normalise(name)));
            var s = await store.CollectAsync(dataset, context, name, ct: ct, count: isNew);
            if (isNew) created++;
            byCode[code] = (s.Id, name);
            var dates = Values(record, "Dates").FirstOrDefault();
            var json = Json(("name", [name]), ("dates", Values(record, "Dates")), ("activity", Values(record, "Activity")), ("epithet", Values(record, "Epithet")),
                ("title", Values(record, "PreTitle").Concat(Values(record, "Title"))), ("otherforms", Values(record, "ParallelEntry").Concat(Values(record, "NonPreferredTerm"))),
                ("nationality", Values(record, "Nationality")), (IdentifierField, Values(record, "Text")), ("kind", [type]), ("recordid", Values(record, "RecordID")));
            rows.Add(new SourceRecord(AuthoritySystem, code, name, dates, json, HeritageExampleCollector.Fingerprint(json)));
            examples.Add(new StringExample(s.Id, code, AuthoritySystem, name, dates, "name", json));
            occurrences++;
        }
        await store.PutRecordsAsync(dataset, collect, rows, ct);
        await store.PutExamplesAsync(examples, ct);
        progress?.Report($"{authorities:N0} authority records, {created:N0} new strings");
        var goneAuthorities = await store.MarkRecordsGoneAsync(dataset, AuthoritySystem, collect, ct);

        int descriptions = 0, related = 0, unknown = 0, goneDescriptions = 0;
        if (descriptionsPath is not null)
        {
            rows.Clear(); examples.Clear();
            await foreach (var record in RecordsAsync(descriptionsPath, ct))
            {
                var refNo = Values(record, "RefNo").FirstOrDefault();
                if (refNo is null) continue;
                descriptions++;
                var title = Values(record, "Title").FirstOrDefault();
                var date = Values(record, "Date").FirstOrDefault();
                var codes = Values(record, "RelatedNameCode").SelectMany(c => c.Split(['|', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                var names = codes.Where(byCode.ContainsKey).Select(c => byCode[c].Name).ToList();
                unknown += codes.Count(c => !byCode.ContainsKey(c));
                var json = Json(("title", title is null ? [] : [title]), ("date", date is null ? [] : [date]), ("level", Values(record, "Level")), ("names", names.Concat(Values(record, "CreatorName"))));
                rows.Add(new SourceRecord(DescriptionSystem, refNo, title, date, json, HeritageExampleCollector.Fingerprint(json)));
                var position = 0;
                foreach (var code in codes.Where(byCode.ContainsKey))
                {
                    examples.Add(new StringExample(byCode[code].StringId, refNo, DescriptionSystem, title, date, "names", json, null, ++position));
                    related++; occurrences++;
                }
                if (rows.Count >= 500)
                {
                    await store.PutRecordsAsync(dataset, collect, rows, ct); rows.Clear();
                    await store.PutExamplesAsync(examples, ct); examples.Clear();
                }
                if (descriptions % 2000 == 0) progress?.Report($"{descriptions:N0} descriptions read, {related:N0} relations to an authority");
            }
            await store.PutRecordsAsync(dataset, collect, rows, ct);
            if (examples.Count > 0) await store.PutExamplesAsync(examples, ct);
            goneDescriptions = await store.MarkRecordsGoneAsync(dataset, DescriptionSystem, collect, ct);
        }
        return new Report(authorities, created, descriptions, occurrences, related, unknown, goneAuthorities, goneDescriptions);
    }
}
