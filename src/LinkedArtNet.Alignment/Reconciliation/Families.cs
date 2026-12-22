using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace LinkedArtNet.Alignment.Reconciliation;

/// <summary>One name of a family: a string as it was written (its first spelling), the fields it is in, its records.</summary>
/// <param name="Folded">The name without case, accents, "'s" or a leading "The": what the family was found by.</param>
/// <param name="Bare">The name is a seed of the family and nothing more ("National Gallery" in the family of that name).</param>
public sealed record FamilyName(string Folded, string Raw, IReadOnlyList<long> StringIds, IReadOnlyList<string> Fields, int Records, bool Bare);

/// <summary>Names that hold the same core word or phrase: found from the strings alone, for a person to say what they are.</summary>
/// <param name="Seeds">The words and phrases the names share, the one of most records first.</param>
public sealed record Family(IReadOnlyList<string> Seeds, IReadOnlyList<FamilyName> Names)
{
    public string Key => Seeds[0];
    public int Records => Names.Sum(n => n.Records);
}

/// <summary>
/// The families among a project's names of bodies, found before anything is reconciled (the owner, 2026-12-01: the 2024 lookup table
/// "would almost emerge from an initial-stage parse of all the strings, find common ones or variants of common ones (more complex
/// than just distance, finding 'christie' in the string for example even if much longer)"). No authority is asked and no decision
/// read. A name is folded; a COMMON word is one found in more than a share of the names (from the data, no list); a word met far
/// more often in the other fields (persons, places) is left out; a SEED is an uncommon word in several names, or a short name that
/// is itself a common string and sits inside several others ("national gallery", both of whose words are common); seeds whose names
/// mostly coincide are one family ("christie", "manson", "woods").
/// </summary>
public static partial class Families
{
    /// <param name="CommonShare">A word in more than this share of the names is common.</param>
    /// <param name="CommonFloor">On a large project a word is never common for being in this many names or fewer.</param>
    /// <param name="SmallShare">On a small project the floor is this share of the names instead, where that is less: with a hundred
    /// names "and" is in a quarter of them and was a seed under a floor of forty (the owner, 2026-12-22: the threshold should scale
    /// down, by "some proportion that still leaves meaningful work"). One name in eight; the floor of forty is met at 320 names.</param>
    /// <param name="SmallFloor">The least the scaled floor falls to, so that a seed's few names are never all it takes to be common.</param>
    /// <param name="MinNames">A seed is in at least this many names.</param>
    /// <param name="ElsewhereTimes">A word met this many times as often in the other fields as in the names is not a seed.</param>
    /// <param name="PhraseRecords">A whole name is a seed only when it is in at least this many records.</param>
    public sealed record Options(double CommonShare = 0.004, int CommonFloor = 40, int MinNames = 5, int ElsewhereTimes = 4, int PhraseRecords = 10, double SmallShare = 0.125, int SmallFloor = 10)
    {
        /// <summary>A word in more names than this is common, among <paramref name="names"/> distinct names.</summary>
        public int Common(int names) => Math.Max(Math.Min(CommonFloor, Math.Max(SmallFloor, (int)(names * SmallShare))), (int)(names * CommonShare));
    }

    public static IReadOnlyList<string> Fold(string raw)
    {
        var s = raw.ToLowerInvariant().Replace('’', '\'').Normalize(NormalizationForm.FormKD);
        var sb = new StringBuilder(s.Length);
        foreach (var c in s) if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
        s = NotWord().Replace(Possessive().Replace(sb.ToString(), ""), " ");
        var words = s.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
        if (words.Count > 1 && words[0] == "the") words.RemoveAt(0);
        return words;
    }

    /// <param name="names">The strings of the fields that name bodies: id, field, text, records.</param>
    /// <param name="elsewhere">The strings of the other fields, to know a word of persons and places.</param>
    public static IReadOnlyList<Family> Find(IEnumerable<(long Id, string Field, string Raw, int Records)> names, IEnumerable<string> elsewhere, Options? options = null)
    {
        var o = options ?? new Options();
        var texts = new Dictionary<string, (List<long> Ids, SortedSet<string> Raws, SortedSet<string> Fields, int Records)>(StringComparer.Ordinal);
        foreach (var (id, field, raw, records) in names)
        {
            var words = Fold(raw);
            if (words.Count == 0) continue;
            var key = string.Join(' ', words);
            var t = texts.TryGetValue(key, out var have) ? have : (new List<long>(), new SortedSet<string>(StringComparer.Ordinal), new SortedSet<string>(StringComparer.Ordinal), 0);
            t.Item1.Add(id); t.Item2.Add(raw.Trim()); t.Item3.Add(field);
            texts[key] = (t.Item1, t.Item2, t.Item3, t.Item4 + records);
        }
        var index = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        foreach (var text in texts.Keys)
            foreach (var w in text.Split(' ').Distinct(StringComparer.Ordinal))
                (index.TryGetValue(w, out var set) ? set : index[w] = new HashSet<string>(StringComparer.Ordinal)).Add(text);
        var other = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var raw in elsewhere)
            foreach (var w in Fold(raw).Distinct(StringComparer.Ordinal)) other[w] = other.GetValueOrDefault(w) + 1;

        var common = o.Common(texts.Count);
        int RecordsOf(IEnumerable<string> members) => members.Sum(m => texts[m].Records);

        var seeds = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        foreach (var (w, members) in index)
            if (members.Count >= o.MinNames && members.Count <= common && w.Length >= 3 && !w.All(char.IsDigit) && other.GetValueOrDefault(w) <= o.ElsewhereTimes * members.Count)
                seeds[w] = members;
        foreach (var (text, t) in texts)
        {
            var words = text.Split(' ');
            if (words.Length is < 2 or > 4 || t.Records < o.PhraseRecords || seeds.ContainsKey(text)) continue;
            HashSet<string>? candidates = null;
            foreach (var w in words) { if (candidates is null) candidates = [.. index[w]]; else candidates.IntersectWith(index[w]); }
            var within = candidates!.Where(c => c == text || c.StartsWith(text + " ", StringComparison.Ordinal) || c.EndsWith(" " + text, StringComparison.Ordinal) || c.Contains(" " + text + " ", StringComparison.Ordinal)).ToHashSet(StringComparer.Ordinal);
            if (within.Count >= o.MinNames) seeds[text] = within;
        }

        // seeds whose names mostly coincide, by count and by records, are one family: the larger takes the smaller in
        var families = new List<(List<string> Seeds, HashSet<string> Members)>();
        foreach (var (seed, members) in seeds.OrderByDescending(s => RecordsOf(s.Value)).ThenBy(s => s.Key, StringComparer.Ordinal))
        {
            var home = families.FirstOrDefault(f =>
            {
                var shared = members.Where(f.Members.Contains).ToList();
                return shared.Count >= 0.6 * Math.Min(members.Count, f.Members.Count) && RecordsOf(shared) >= 0.6 * Math.Min(RecordsOf(members), RecordsOf(f.Members));
            });
            if (home.Seeds is null) families.Add(([seed], [.. members]));
            else { home.Seeds.Add(seed); home.Members.UnionWith(members); }
        }
        return families.Select(f => new Family(f.Seeds, f.Members
                .Select(m => new FamilyName(m, texts[m].Raws.First(), texts[m].Ids, texts[m].Fields.ToList(), texts[m].Records, f.Seeds.Contains(m)))
                .OrderByDescending(n => n.Records).ThenBy(n => n.Folded, StringComparer.Ordinal).ToList()))
            .OrderByDescending(f => f.Records).ThenBy(f => f.Key, StringComparer.Ordinal).ToList();
    }

    /// <summary>
    /// A first sorting of a family's names into things, for a person to correct (the owner, 2026-12-01: "the UI has to help you
    /// partition strings into the correct buckets - there may be several strings for one subdivision"): the family's longer
    /// phrases that are in no more than half its names each gather the names that hold them ("national gallery of art" gathers
    /// "National Gallery of Art, Washington" and "National Gallery of Art (U.S.)"), the longest phrase first. Only sets of two
    /// names or more; a name no phrase gathers is left for the person. Rough by its nature: a guess to start from.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<FamilyName>> SuggestThings(Family family)
    {
        static bool Holds(string name, string phrase) => (" " + name + " ").Contains(" " + phrase + " ", StringComparison.Ordinal);
        var phrases = family.Seeds.Where(s => s.Contains(' ') && family.Names.Count(n => Holds(n.Folded, s)) * 2 <= family.Names.Count)
            .OrderByDescending(s => s.Split(' ').Length).ThenByDescending(s => family.Names.Where(n => Holds(n.Folded, s)).Sum(n => n.Records)).ToList();
        var taken = new HashSet<string>(StringComparer.Ordinal);
        var things = new List<IReadOnlyList<FamilyName>>();
        foreach (var phrase in phrases)
        {
            var names = family.Names.Where(n => !taken.Contains(n.Folded) && Holds(n.Folded, phrase)).ToList();
            if (names.Count < 2) continue;
            foreach (var n in names) taken.Add(n.Folded);
            things.Add(names);
        }
        return things.OrderByDescending(t => t.Sum(n => n.Records)).ToList();
    }

    /// <summary>
    /// A family ON ASKING: every name that holds a word or phrase, whatever their number (the finding above passes over a word of
    /// fewer than five names, and a common word; a person who knows the body is there asks for it by name). A word is taken with
    /// or without a final "s", so that asking for a house by its plural name gathers the possessive too, which folds to the
    /// singular. Null where no name holds it.
    /// </summary>
    public static Family? Holding(IEnumerable<(long Id, string Field, string Raw, int Records)> names, string phrase)
    {
        var want = Fold(phrase);
        if (want.Count == 0) return null;
        static bool Like(string a, string b) => a == b || a == b + "s" || b == a + "s";
        var texts = new Dictionary<string, (List<long> Ids, SortedSet<string> Raws, SortedSet<string> Fields, int Records)>(StringComparer.Ordinal);
        foreach (var (id, field, raw, records) in names)
        {
            var words = Fold(raw);
            var holds = false;
            for (var i = 0; i + want.Count <= words.Count && !holds; i++)
            {
                holds = true;
                for (var k = 0; k < want.Count && holds; k++) holds = Like(words[i + k], want[k]);
            }
            if (!holds) continue;
            var key = string.Join(' ', words);
            var t = texts.TryGetValue(key, out var have) ? have : (new List<long>(), new SortedSet<string>(StringComparer.Ordinal), new SortedSet<string>(StringComparer.Ordinal), 0);
            t.Item1.Add(id); t.Item2.Add(raw.Trim()); t.Item3.Add(field);
            texts[key] = (t.Item1, t.Item2, t.Item3, t.Item4 + records);
        }
        if (texts.Count == 0) return null;
        var seed = string.Join(' ', want);
        return new Family([seed], texts.Select(t => new FamilyName(t.Key, t.Value.Raws.First(), t.Value.Ids, t.Value.Fields.ToList(), t.Value.Records, t.Key == seed))
            .OrderByDescending(n => n.Records).ThenBy(n => n.Folded, StringComparer.Ordinal).ToList());
    }

    /// <summary>
    /// A family with the subject strings that name its bodies (<see cref="FamilyFields.SubjectNames"/>): a string whose text is
    /// already a name of the family adds its strings and records to that name; one with a bracket added is a name of its own, for
    /// a person to place (BaseOf says which name it was known by: a first guess of where it goes, no more).
    /// </summary>
    public static (Family Family, IReadOnlyDictionary<string, string> BaseOf) WithSubjects(Family family, IEnumerable<(long Id, string Field, string Raw, int Records, string Folded, string Base)> subjects)
    {
        var names = family.Names.ToDictionary(n => n.Folded, StringComparer.Ordinal);
        var baseOf = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var g in subjects.GroupBy(x => x.Folded, StringComparer.Ordinal))
        {
            var fields = g.Select(x => x.Field).Distinct(StringComparer.Ordinal);
            if (names.TryGetValue(g.Key, out var have))
                names[g.Key] = have with { StringIds = [.. have.StringIds, .. g.Select(x => x.Id).Where(id => !have.StringIds.Contains(id))], Fields = have.Fields.Concat(fields).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList(), Records = have.Records + g.Sum(x => x.Records) };
            else
            {
                names[g.Key] = new FamilyName(g.Key, g.First().Raw.Trim(), g.Select(x => x.Id).ToList(), fields.Order(StringComparer.Ordinal).ToList(), g.Sum(x => x.Records), false);
                baseOf[g.Key] = g.First().Base;
            }
        }
        return (new Family(family.Seeds, names.Values.OrderByDescending(n => n.Records).ThenBy(n => n.Folded, StringComparer.Ordinal).ToList()), baseOf);
    }

    /// <summary>Two families as one, the first giving the key: a body and its abbreviation share no word, and are joined by a person who knows.</summary>
    public static Family Join(Family a, Family b) =>
        new([.. a.Seeds, .. b.Seeds.Where(s => !a.Seeds.Contains(s))],
            a.Names.Concat(b.Names.Where(n => a.Names.All(x => x.Folded != n.Folded))).OrderByDescending(n => n.Records).ThenBy(n => n.Folded, StringComparer.Ordinal).ToList());

    [GeneratedRegex(@"'s\b")] private static partial Regex Possessive();
    [GeneratedRegex(@"[^a-z0-9 ]+")] private static partial Regex NotWord();
}
