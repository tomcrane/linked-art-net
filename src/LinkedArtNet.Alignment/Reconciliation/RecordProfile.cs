using System.Globalization;
using System.Text.RegularExpressions;

namespace LinkedArtNet.Alignment.Reconciliation;

/// <summary>One record a string occurs in, as the profile reads it: its date and what each of its fields says.</summary>
public sealed record ProfiledRecord(string System, string RecordId, string? Title, string? Date, IReadOnlyDictionary<string, IReadOnlyList<string>> Fields);

/// <summary>What a field says across a string's records: its commonest values, how many values it has in all, how many records lack it.</summary>
public sealed record ProfileField(string Field, int Distinct, int Without, IReadOnlyList<(string Value, int Records)> Top);

/// <summary>A record that stands apart from the string's others, and in what.</summary>
public sealed record ProfileApart(string System, string RecordId, string? Title, string? Date, string Why);

/// <summary>
/// A PROFILE OF ALL A STRING'S RECORDS (agreed with the owner, 2026-12-13): how many, over what years, what their other fields most
/// often say, and which records stand apart from the rest by their date. The desk showed the first three records of each group by place, the
/// first group open, which made that group look like THE evidence ("the better clues may be later (or contain records we'd want to
/// exclude)"). Reading the records is how a cataloguer gets the feel of the field a name is in and spots the outlier; this says
/// it of every record at once. Counts and nothing else: no field is named here, so it holds for any project's records. A field
/// is shown when some value of it is shared by two records or more; the string's own field, and fields that only repeat the date,
/// are left out.
/// </summary>
public sealed record RecordProfile(int Records, int Read, int? From, int? To, int Dated, IReadOnlyList<ProfileField> Fields, IReadOnlyList<ProfileApart> Apart)
{
    /// <summary>Under this many records there is nothing to profile: they are read as they stand.</summary>
    public const int Least = 4;
    private const int TopValues = 3, MostApart = 6;

    public static int? YearOf(string? date) => date is not null && Regex.Match(date, @"(1[0-9]{3}|20[0-9]{2})") is { Success: true } m ? int.Parse(m.Value, CultureInfo.InvariantCulture) : null;

    public static RecordProfile? Of(IReadOnlyList<ProfiledRecord> records, int count, string ownField)
    {
        if (records.Count < Least) return null;
        var years = records.Select(r => YearOf(r.Date)).ToList();
        var dated = years.OfType<int>().OrderBy(y => y).ToList();
        var apart = new Dictionary<int, string>();

        // A DATE FAR FROM THE REST: outside the middle half of the dates by three times its width, and by 25 years at least
        if (dated.Count >= Least)
        {
            int q1 = dated[(dated.Count - 1) / 4], q3 = dated[(dated.Count - 1) * 3 / 4];
            var fence = Math.Max(25, 3 * (q3 - q1));
            var inside = dated.Where(y => y >= q1 - fence && y <= q3 + fence).ToList();
            for (var i = 0; i < records.Count; i++)
                if (years[i] is { } y && (y < q1 - fence || y > q3 + fence))
                    apart[i] = inside.Count == 0 ? $"dated {y}" : inside[0] == inside[^1] ? $"dated {y}, where the rest are {inside[0]}" : $"dated {y}, where the rest are {inside[0]} to {inside[^1]}";
        }

        var names = records.SelectMany(r => r.Fields.Keys).Distinct(StringComparer.Ordinal).Where(f => !string.Equals(f, ownField, StringComparison.Ordinal)).OrderBy(f => f, StringComparer.Ordinal).ToList();
        var fields = new List<ProfileField>();
        foreach (var f in names)
        {
            var mine = new Dictionary<string, List<int>>(StringComparer.OrdinalIgnoreCase);
            var without = 0;
            for (var i = 0; i < records.Count; i++)
            {
                var vs = records[i].Fields.TryGetValue(f, out var got) ? got.Select(v => v.Trim()).Where(v => v.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList() : [];
                if (vs.Count == 0) { without++; continue; }
                foreach (var v in vs) { if (!mine.TryGetValue(v, out var l)) mine[v] = l = []; l.Add(i); }
            }
            // a field that only says the date again, or in which no two records agree (a title, a number), profiles nothing
            // nor one in which nine records in ten say something no other does
            var alone = Enumerable.Range(0, records.Count).Count(i => mine.Values.Any(l => l.Contains(i)) && !mine.Values.Any(l => l.Count >= 2 && l.Contains(i)));
            if (mine.Count == 0 || mine.Keys.All(v => v.Length <= 14 && Regex.IsMatch(v, @"\d{3}")) || mine.Values.Max(l => l.Count) < 2 || alone * 10 >= (records.Count - without) * 9) continue;
            fields.Add(new ProfileField(f, mine.Count, without, [.. mine.OrderByDescending(kv => kv.Value.Count).ThenBy(kv => kv.Key, StringComparer.OrdinalIgnoreCase).Take(TopValues).Select(kv => (kv.Key, kv.Value.Count))]));
        }

        // NOT SAID: "shares nothing with any other record". Tried on fifty waiting strings of one project (2026-12-13): it named a
        // record for having a shelfmark and a corporate author of its own, which is true of most records and tells a reader nothing.
        // The date is the one thing here that stands a record apart by counting alone
        fields = [.. fields.OrderByDescending(f => f.Top.Count > 0 && f.Distinct > 1 ? 1 : 0).ThenBy(f => f.Without).ThenBy(f => f.Field, StringComparer.Ordinal)];
        return new RecordProfile(count, records.Count, dated.Count == 0 ? null : dated[0], dated.Count == 0 ? null : dated[^1], dated.Count, fields,
            [.. apart.OrderBy(kv => kv.Key).Take(MostApart).Select(kv => new ProfileApart(records[kv.Key].System, records[kv.Key].RecordId, records[kv.Key].Title, records[kv.Key].Date, kv.Value))])
        { ApartInAll = apart.Count };
    }

    /// <summary>How many records stand apart in all; <see cref="Apart"/> names the first few.</summary>
    public int ApartInAll { get; init; }
}
