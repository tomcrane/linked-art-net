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
    /// <summary>The field of an occurrence that names who created what a description describes (its <c>CreatorName</c>), as against who it is about ("names").</summary>
    public const string CreatorField = "creator";

    public sealed record Report(int Authorities, int NewStrings, int Descriptions, int Occurrences, int Related, int UnknownCodes, int GoneAuthorities, int GoneDescriptions, int Creators = 0);

    private static readonly System.Text.RegularExpressions.Regex NamedCharacter = new(@"&([A-Za-z][A-Za-z0-9]{1,10});", System.Text.RegularExpressions.RegexOptions.Compiled);

    private static IEnumerable<string> Values(XElement record, string field) =>
        record.Elements().Where(e => e.Name.LocalName == field).Select(e => e.Value.Trim()).Where(v => v.Length > 0);

    private static List<SourceRecord> Once(List<SourceRecord> rows) => rows.GroupBy(r => (r.System, r.RecordId)).Select(g => g.Last()).ToList();
    private static List<StringExample> Once(List<StringExample> examples) => examples.GroupBy(x => (x.StringId, x.Source, x.RecordId, x.Field)).Select(g => g.Last()).ToList();

    private static string Json(params (string Name, IEnumerable<string> Values)[] fields)
    {
        var kept = new Dictionary<string, string[]>(StringComparer.Ordinal);
        foreach (var (name, values) in fields)
            if (values.Where(v => !string.IsNullOrWhiteSpace(v)).Distinct(StringComparer.Ordinal).ToArray() is { Length: > 0 } some) kept[name] = some;
        return JsonSerializer.Serialize(kept);
    }

    /// <summary>
    /// What an authority record of this system says of its person, family or body in plain words, from the fields kept of it:
    /// what they did ("Art Historian and Museum Director: ...") and any epithet. Null when it says nothing.
    /// </summary>
    public static string? SaidOf(string fieldsJson)
    {
        using var doc = JsonDocument.Parse(fieldsJson);
        IEnumerable<string> Of(string field) => doc.RootElement.TryGetProperty(field, out var v) && v.ValueKind == JsonValueKind.Array
            ? v.EnumerateArray().Select(x => x.GetString()?.Trim() ?? "").Where(x => x.Length > 0) : [];
        var said = Of("activity").Concat(Of("epithet")).Distinct(StringComparer.Ordinal).ToList();
        return said.Count == 0 ? null : string.Join("; ", said);
    }

    /// <summary>The records of an export of this system, one element each.</summary>
    public static async IAsyncEnumerable<XElement> RecordsAsync(string path, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct)
    {
        // read as UTF-8 with invalid bytes replaced, not refused, as the library's export is
        // and with the named characters of HTML turned into themselves: the export writes "Haldin; Daphne Louise (1899&ndash;1973)",
        // which XML does not know without the DTD's declarations (the first collect stopped at the fifth record, 2026-11-28). The five
        // XML knows are left for the reader. The files are tens of megabytes, read whole
        string all;
        using (var file = new StreamReader(path, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: false), detectEncodingFromByteOrderMarks: true))
            all = await file.ReadToEndAsync(ct);
        all = NamedCharacter.Replace(all, m => m.Groups[1].Value is "amp" or "lt" or "gt" or "quot" or "apos" ? m.Value
            : System.Net.WebUtility.HtmlDecode(m.Value) is var decoded && decoded != m.Value ? System.Security.SecurityElement.Escape(decoded) : " ");
        using var text = new StringReader(all);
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
        var byName = new Dictionary<string, long>(StringComparer.Ordinal);
        var creators = 0;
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
            byName.TryAdd(name, s.Id);
            var json = Json(("name", [name]), ("dates", Values(record, "Dates")), ("activity", Values(record, "Activity")), ("epithet", Values(record, "Epithet")),
                ("title", Values(record, "PreTitle").Concat(Values(record, "Title"))), ("otherforms", Values(record, "ParallelEntry").Concat(Values(record, "NonPreferredTerm"))),
                ("nationality", Values(record, "Nationality")), (IdentifierField, Values(record, "Text")), ("kind", [type]), ("recordid", Values(record, "RecordID")));
            // an authority record has no date of its own: the person's dates are a field of it, and are not when the record was made
            // (the first preview read "1774-1837" as the year of a record and ruled its own person out as born too late for it)
            rows.Add(new SourceRecord(AuthoritySystem, code, name, null, json, HeritageExampleCollector.Fingerprint(json)));
            examples.Add(new StringExample(s.Id, code, AuthoritySystem, name, null, "name", json));
            occurrences++;
        }
        // an export may give one code or reference number twice (the Centre's authority file has a code on two records): the later
        // record is the one kept, as a later collect's would be
        await store.PutRecordsAsync(dataset, collect, Once(rows), ct);
        await store.PutExamplesAsync(Once(examples), ct);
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
                // who created it: a name written out, with no code. Written exactly as the authority file has a name, it is that
                // name's string; else a string of its own, to be decided like any other
                foreach (var creator in Values(record, "CreatorName").Distinct(StringComparer.Ordinal))
                {
                    if (!byName.TryGetValue(creator, out var stringId))
                    {
                        var isNew = !known.ContainsKey((NameContext, StringKey.Normalise(creator)));
                        stringId = (await store.CollectAsync(dataset, NameContext, creator, ct: ct, count: isNew)).Id;
                        if (isNew) created++;
                        byName[creator] = stringId;
                    }
                    examples.Add(new StringExample(stringId, refNo, DescriptionSystem, title, date, CreatorField, json, null, ++position));
                    creators++; occurrences++;
                }
                if (rows.Count >= 500)
                {
                    await store.PutRecordsAsync(dataset, collect, Once(rows), ct); rows.Clear();
                    await store.PutExamplesAsync(Once(examples), ct); examples.Clear();
                }
                if (descriptions % 2000 == 0) progress?.Report($"{descriptions:N0} descriptions read, {related:N0} relations to an authority");
            }
            await store.PutRecordsAsync(dataset, collect, Once(rows), ct);
            if (examples.Count > 0) await store.PutExamplesAsync(Once(examples), ct);
            goneDescriptions = await store.MarkRecordsGoneAsync(dataset, DescriptionSystem, collect, ct);
        }
        await store.CountStringRecordsAsync(dataset, ct);
        return new Report(authorities, created, descriptions, occurrences, related, unknown, goneAuthorities, goneDescriptions, creators);
    }
}
