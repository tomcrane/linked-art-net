using System.Collections.Concurrent;
using LinkedArtNet.Alignment.Store;

namespace LinkedArtNet.Alignment.Reconciliation;

/// <summary>What the families page is made from: every family found, what was said of each, and the one asked for, whole.</summary>
/// <param name="Fields">The fields the names were read from, named for a person.</param>
/// <param name="All">Every family found from the strings alone, those of most records first.</param>
/// <param name="Said">What was said of each family, by its key and by any word brought into it.</param>
/// <param name="One">The family asked for; null when none was asked for, or none holds the word.</param>
/// <param name="OnAsking">The family was not found from the strings alone: it is the names that hold the word asked for.</param>
/// <param name="Joined">The other words whose names were brought into it.</param>
/// <param name="SeedWhole">The family as pages and forms name it: its key and the words brought in.</param>
/// <param name="SubjectBase">For a name that came from a subject field with a bracket added: the family's name it holds.</param>
/// <param name="SubjectFields">The subject fields read with it, named for a person.</param>
/// <param name="Notice">Why nothing, or less than was asked, is shown.</param>
/// <param name="PlaceField">The field that says where a record was published, where the project's rules have one.</param>
/// <param name="Places">For the family shown: where the records of each name were published, the place of most records first.</param>
public sealed record FamilyView(IReadOnlyList<string> Fields, IReadOnlyList<Family> All, IReadOnlyDictionary<string, FamilyRule> Said, Family? One, bool OnAsking,
    IReadOnlyList<string> Joined, string SeedWhole, IReadOnlyDictionary<string, string> SubjectBase, IReadOnlyList<string> SubjectFields, string? Notice, string? PlaceField,
    IReadOnlyDictionary<string, IReadOnlyList<(string Place, int Records)>> Places)
{
    /// <summary>For the family shown: the years of each name's records, the earliest and the latest, where its records are dated. A firm's names in their order (the owner's usability run, 2026-12-23: "the years of each name's records").</summary>
    public IReadOnlyDictionary<string, (int First, int Last)> Years { get; init; } = new Dictionary<string, (int, int)>();

    /// <summary>What was said of the family shown: by its key, else by the first of its seeds spoken of.</summary>
    public FamilyRule? SaidOfOne => One is null ? null : Said.TryGetValue(One.Key, out var s) ? s : One.Seeds.Select(x => Said.TryGetValue(x, out var t) ? t : null).FirstOrDefault(x => x is not null);
}

/// <summary>A relation a person tells of: between two names of the family, or from one to a body named in words.</summary>
public sealed record ToldRelation(string? From, string? Kind, string? To, string? ToLabel, string? When, string? Note);

/// <summary>
/// The families among a project's names of bodies, as a person works through them (moved here from the workbench's page, the API
/// split, piece 3, 2026-12-11): the family asked for with what was said of it, and what a person says of it kept in the project's
/// rules. Nothing is decided at the desk by this.
/// </summary>
public static class FamilyDesk
{
    /// <summary>More names than this holding a word asked for is no family a person could sort: a longer phrase is asked for.</summary>
    public const int MostOnAsking = 300;
    public const string Letters = "ABCDEFGHIJKL";

    private static readonly ConcurrentDictionary<string, (DateTimeOffset At, string Shape, List<(long Id, string Field, string Raw, int Records)> Names, IReadOnlyList<Family> All, IReadOnlyList<(long Id, string Field, string Raw, int Records)> Subjects)> Held = new(StringComparer.Ordinal);

    private static readonly ConcurrentDictionary<string, bool> Warming = new(StringComparer.Ordinal);

    /// <summary>
    /// The families a string's name is in, with what was said of each, for a desk card that must not wait for them (Fable's list for
    /// Opus, 2026-12-15: a desk card did not say its name was of a family, so a person deciding it one card at a time never learnt
    /// that one decision on the family's page would settle its siblings too). Null where the families are not held yet: they are then
    /// found behind the page, for its next asking.
    /// </summary>
    public static IReadOnlyList<(string Key, string Label, int Names, int Records, string Folded, FamilyRule? Said)>? Of(ProjectContext project, IAlignmentStore store, long stringId)
    {
        var dataset = project.Project.Dataset;
        if (!Held.TryGetValue(dataset, out var held)) { Warm(project, store); return null; }
        var said = new Dictionary<string, FamilyRule>(StringComparer.Ordinal);
        foreach (var rule in project.Manifest.Families) { said[rule.Key] = rule; foreach (var word in rule.Also ?? []) said.TryAdd(word, rule); }
        var found = new List<(string, string, int, int, string, FamilyRule?)>();
        foreach (var f in held.All)
            if (f.Names.FirstOrDefault(n => n.StringIds.Contains(stringId)) is { } name)
                found.Add((f.Key, Label(f.Seeds), f.Names.Count, f.Records, name.Folded, f.Seeds.Select(seed => said.TryGetValue(seed, out var r) ? r : null).FirstOrDefault(r => r is not null)));
        // a family a person asked for by a word and kept is not among those found from the strings (too few names held the word):
        // known by the names kept with it
        if (held.Names.FirstOrDefault(n => n.Id == stringId) is { Raw: { } raw } && string.Join(' ', Families.Fold(raw)) is { Length: > 0 } folded)
            foreach (var rule in project.Manifest.Families.Where(r => r.Names.Contains(folded, StringComparer.Ordinal)))
                if (!found.Any(x => x.Item6 == rule || x.Item1 == rule.Key))
                {
                    var members = rule.Names.ToHashSet(StringComparer.Ordinal);
                    var records = held.Names.Where(n => members.Contains(string.Join(' ', Families.Fold(n.Raw)))).Sum(n => n.Records);
                    found.Add((rule.Key, Label([rule.Key, .. rule.Also ?? []]), rule.Names.Count, records, folded, rule));
                }
        return found;
        static string Label(IReadOnlyList<string> seeds) => string.Join(" + ", seeds.Take(4)) + (seeds.Count > 4 ? " …" : "");
    }

    private static void Warm(ProjectContext project, IAlignmentStore store)
    {
        var dataset = project.Project.Dataset;
        if (Warming.TryAdd(dataset, true))
            _ = Task.Run(async () =>
            {
                try { await ViewAsync(project, store, null, null, CancellationToken.None); }
                catch (Exception) { /* asked for again by the next page */ }
                finally { Warming.TryRemove(dataset, out _); }
            });
    }

    /// <summary>
    /// The families in figures, for a page that must not wait for them: how many there are, how many a person has spoken of, and the
    /// names and records of the rest. Null where the families are not held yet: they are then found behind the page, for its next asking.
    /// </summary>
    public static (int Total, int Spoken, int Waiting, int WaitingNames, int WaitingRecords)? Figures(ProjectContext project, IAlignmentStore store)
    {
        var dataset = project.Project.Dataset;
        if (!Held.TryGetValue(dataset, out var held)) { Warm(project, store); return null; }
        var said = project.Manifest.Families.Select(f => f.Key).Concat(project.Manifest.Families.SelectMany(f => f.Also ?? [])).ToHashSet(StringComparer.Ordinal);
        var waiting = held.All.Where(f => !f.Seeds.Any(said.Contains)).ToList();
        return (held.All.Count, held.All.Count - waiting.Count, waiting.Count, waiting.Sum(f => f.Names.Count), waiting.Sum(f => f.Records));
    }

    public static async Task<FamilyView> ViewAsync(ProjectContext project, IAlignmentStore store, string? seed, string? also, CancellationToken ct = default)
    {
        var dataset = project.Project.Dataset;
        var manifest = project.Manifest;
        var said = manifest.Families.GroupBy(f => f.Key, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Last(), StringComparer.Ordinal);
        // a word brought into a kept family is spoken of with it
        foreach (var rule in said.Values.ToList()) foreach (var word in rule.Also ?? []) said.TryAdd(word, rule);
        var (bodies, others) = FamilyFields.Of(manifest);
        var fields = bodies.Select(manifest.FieldName).ToList();
        // the project's names and its families are the same from one page to the next while a person works through them (a
        // decision changes no string): read once and held a few minutes, so that each family's page does not read sixty
        // thousand strings again (seven seconds a page, 2026-12-02)
        var subjectFields = FamilyFields.Subjects(manifest);
        var shape = string.Join("|", bodies) + "/" + string.Join("|", others) + "/" + string.Join("|", subjectFields) + "/" + string.Join("|", manifest.Joiners);
        if (!Held.TryGetValue(dataset, out var held) || held.Shape != shape || DateTimeOffset.UtcNow - held.At > TimeSpan.FromMinutes(10))
        {
            var read = FamilyFields.Names(manifest, await store.StringsWithRecordsAsync(dataset, bodies, ct)).ToList();
            Held[dataset] = held = (DateTimeOffset.UtcNow, shape, read, Families.Find(read, await store.StringTextsAsync(dataset, others, ct)),
                subjectFields.Count > 0 ? await store.StringsWithRecordsAsync(dataset, subjectFields, ct) : []);
        }
        var names = held.Names;
        var all = held.All;
        FamilyView Whole(Family? one = null, string? notice = null, bool onAsking = false, IReadOnlyList<string>? joined = null, string seedWhole = "", IReadOnlyDictionary<string, string>? subjectBase = null,
            IReadOnlyList<string>? subjects = null, string? placeField = null, IReadOnlyDictionary<string, IReadOnlyList<(string, int)>>? places = null) =>
            new(fields, all, said, one, onAsking, joined ?? [], seedWhole, subjectBase ?? new Dictionary<string, string>(), subjects ?? [], notice, placeField, places ?? new Dictionary<string, IReadOnlyList<(string, int)>>());

        // the family asked for: a word or phrase, and any others to bring in with it ("a + b", or the page's "bring in" box)
        var words = ((seed ?? "") + "+" + (also ?? "")).Split('+', ',').Select(w => string.Join(' ', Families.Fold(w))).Where(w => w.Length > 0).Distinct(StringComparer.Ordinal).ToList();
        if (words.Count == 0) return Whole();
        // a word that was brought into a kept family opens that family
        if (said.TryGetValue(words[0], out var home) && home.Key != words[0]) words.Insert(0, home.Key);
        // found from the strings alone, or, failing that, every name that holds the word: a person who knows the body is there
        // asks for it by name, however few its names
        Family? Of(string w) => all.FirstOrDefault(f => f.Seeds.Contains(w)) ?? Families.Holding(names, w);
        var one = Of(words[0]);
        if (one is null) return Whole(notice: $"No name holds “{words[0]}”.");
        var onAsking = !all.Any(f => f.Seeds.Contains(words[0]));
        string? notice = null;
        var joined = new List<string>();
        foreach (var w in words.Skip(1).Concat(said.GetValueOrDefault(one.Key)?.Also ?? []).Distinct(StringComparer.Ordinal).ToList())
        {
            if (one.Seeds.Contains(w)) continue;
            if (Of(w) is { } more) { one = Families.Join(one, more); joined.Add(w); }
            else notice = $"No name holds “{w}”: nothing was brought in for it.";
        }
        if (one.Names.Count > MostOnAsking && (onAsking || joined.Count > 0))
            return Whole(notice: $"{one.Names.Count:N0} names hold “{string.Join(" + ", words)}”: too many to sort as one family. Ask for a longer phrase.", onAsking: onAsking);
        // the same bodies named as what a record is about: a kept family speaks for them there too (the owner, 2026-12-02)
        IReadOnlyDictionary<string, string> subjectBase = new Dictionary<string, string>();
        IReadOnlyList<string> subjects = [];
        if (subjectFields.Count > 0)
        {
            (one, subjectBase) = Families.WithSubjects(one, FamilyFields.SubjectNames(one.Names.Select(n => n.Folded), held.Subjects));
            subjects = subjectFields.Where(f => !f.Contains(':')).Select(manifest.FieldName).ToList();
        }
        var seedWhole = string.Join(" + ", new[] { one.Key }.Concat(joined));
        var placeField = FamilyFields.PlaceField(manifest);
        IReadOnlyDictionary<string, IReadOnlyList<(string, int)>>? places = null;
        if (placeField is not null)
        {
            // one string may hold two names of the family (a list: "Tate Gallery; Tate Publishing"), and one name may be met twice in a
            // string: its records count for each name it holds, once (the Tate family's page failed on a string counted twice, 2026-12-01)
            var owners = one.Names.SelectMany(n => n.StringIds.Distinct().Select(id => (id, n.Folded))).ToLookup(x => x.id, x => x.Folded);
            var rows = await store.FieldOfRecordsAsync(owners.Select(g => g.Key).ToList(), placeField, ct);
            places = rows.SelectMany(r => owners[r.StringId].Distinct(StringComparer.Ordinal).Select(name => (Name: name, r.Value, r.Records))).GroupBy(r => r.Name, StringComparer.Ordinal).ToDictionary(g => g.Key,
                g => (IReadOnlyList<(string, int)>)g.GroupBy(r => r.Value, StringComparer.Ordinal).Select(v => (v.Key, v.Sum(x => x.Records))).OrderByDescending(v => v.Item2).ThenBy(v => v.Key, StringComparer.Ordinal).ToList(), StringComparer.Ordinal);
        }
        // the years of each name's records: of all the strings the name was read from
        var dated = await store.YearsOfRecordsAsync(one.Names.SelectMany(n => n.StringIds).Distinct().ToList(), ct);
        var years = new Dictionary<string, (int, int)>(StringComparer.Ordinal);
        foreach (var n in one.Names)
            if (n.StringIds.Where(dated.ContainsKey).Select(id => dated[id]).ToList() is { Count: > 0 } spans) years[n.Folded] = (spans.Min(s => s.First), spans.Max(s => s.Last));
        return Whole(one, notice, onAsking, joined, seedWhole, subjectBase, subjects, placeField, places) with { Years = years };
    }

    /// <summary>For the family shown: a first sorting of its names, to correct. Name to letter. The helper's things where it has answered; else a guess from the longer phrases some names share.</summary>
    public static IReadOnlyDictionary<string, string> Suggested(Family one, FamilyAdvice? advice) =>
        advice is not null
            ? advice.Things.Take(Letters.Length).SelectMany((t, k) => t.Names.Select(n => (Folded: n, Letter: Letters[k].ToString()))).GroupBy(x => x.Folded, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First().Letter, StringComparer.Ordinal)
            : Families.SuggestThings(one).Take(Letters.Length).SelectMany((names, k) => names.Select(n => (n.Folded, Letter: Letters[k].ToString()))).GroupBy(x => x.Folded, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First().Letter, StringComparer.Ordinal);

    /// <summary>The letter of the thing a name was put in when the family was last spoken of (none where it stands apart); the suggested one where it has not been spoken of, or the helper has answered since.</summary>
    public static string LetterOf(FamilyView view, FamilyRule? rule, IReadOnlyDictionary<string, string> suggested, bool advised, string folded) =>
        // a subject's name not yet spoken of is offered with the name it holds: to correct where the bracket makes it another body
        !(rule?.Names.Contains(folded, StringComparer.Ordinal) ?? false) && !suggested.ContainsKey(folded) && view.SubjectBase.TryGetValue(folded, out var held) && held != folded ? LetterOf(view, rule, suggested, advised, held) :
        rule is null || advised ? suggested.GetValueOrDefault(folded, "") : rule.Things.FindIndex(t => t.Names.Contains(folded, StringComparer.Ordinal)) is >= 0 and var k && k < Letters.Length ? Letters[k].ToString() : "";

    /// <summary>The relations to offer for a family: those kept before, and those the helper's latest answer gives that are not among them. Each with whether it is kept now.</summary>
    public static IReadOnlyList<(string Key, FamilyRelation Relation, bool Kept)> RelationsOffered(FamilyRule? said, FamilyAdvice? advice)
    {
        var kept = said?.Relations ?? [];
        var list = kept.Select((r, k) => ("k:" + k, r, true)).ToList();
        var have = kept.Select(r => r.Same).ToHashSet(StringComparer.Ordinal);
        if (advice is not null) list.AddRange(advice.Relations.Select((r, k) => (Key: "a:" + k, r)).Where(x => have.Add(x.r.Same)).Select(x => (x.Key, x.r, false)));
        return list;
    }

    /// <summary>
    /// What a person says of the family shown is kept in the project's rules: the names given the same letter are one thing; a name
    /// with no letter stands apart; or the family is left. Answers with what was kept, in a sentence.
    /// </summary>
    public static async Task<string> SayAsync(ProjectContext project, IAlignmentStore store, ProjectServices services, FamilyView view, FamilyAdvice? advice,
        IEnumerable<(string Name, string Letter)> letters, bool left, IReadOnlyCollection<string> relationKeys, ToldRelation? told, string reviewer, CancellationToken ct = default)
    {
        var one = view.One ?? throw new KeyNotFoundException("No family holds that word.");
        var dataset = project.Project.Dataset;
        var known = one.Names.ToDictionary(n => n.Folded, StringComparer.Ordinal);
        var things = new List<FamilyThing>();
        if (!left)
            foreach (var group in letters.Where(x => x.Letter is { Length: 1 } && Letters.Contains(x.Letter) && known.ContainsKey(x.Name)).GroupBy(x => x.Letter, StringComparer.Ordinal).OrderBy(g => g.Key, StringComparer.Ordinal))
            {
                var names = group.Select(x => x.Name).Distinct(StringComparer.Ordinal).ToList();
                things.Add(new FamilyThing(names.Select(n => known[n]).OrderByDescending(n => n.Records).First().Raw, names));
            }
        // the relations ticked are kept: those kept before that are still ticked, and the helper's that were ticked now
        var before = project.Manifest.Families.LastOrDefault(f => f.Key == one.Key || one.Seeds.Contains(f.Key));
        var relations = left ? [] : RelationsOffered(before, advice).Where(x => relationKeys.Contains(x.Key)).Select(x => x.Relation).ToList();
        // a relation told by the person: between two names of the family, or from one to a body named in words (a house the
        // family has no string of, a parent company)
        if (!left && told?.From is { Length: > 0 } from && known.TryGetValue(from, out var fromName) && FamilyRelation.Kinds.Any(k => k.Kind == told.Kind))
        {
            var toName = told.To is { Length: > 0 } && known.TryGetValue(told.To, out var t) && t.Folded != fromName.Folded ? t : null;
            var label = toName?.Raw ?? told.ToLabel?.Trim() ?? "";
            if (label.Length > 0)
            {
                var relation = new FamilyRelation(fromName.Folded, told.Kind!, toName?.Folded, label, told.When?.Trim() ?? "", told.Note?.Trim() ?? "", reviewer) { FromLabel = fromName.Raw };
                if (relations.All(r => r.Same != relation.Same)) relations.Add(relation);
            }
        }
        var rule = new FamilyRule(one.Key, things, one.Names.Select(n => n.Folded).ToList(), left, reviewer, DateTimeOffset.UtcNow, relations.Count > 0 ? relations : null) { Also = view.Joined.Count > 0 ? [.. view.Joined] : null };
        var manifest = project.Manifest with { Families = [.. project.Manifest.Families.Where(f => f.Key != one.Key && !one.Seeds.Contains(f.Key)), rule] };
        await store.UpsertProjectAsync(project.Project with { ManifestJson = manifest.ToJson(), UpdatedAt = DateTimeOffset.UtcNow }, ct);
        services.Invalidate(dataset);
        // the family's word now stands for its names: an override that said what one of them is (a row of the 2024 lookup table,
        // or an "always" made at the desk before the family was kept) is retired, so that it no longer forces the name at a
        // later reconcile (the owner, 2026-12-02: the families are "a mechanism for creating the equivalent of that table in
        // advance"). The strings stay decided as they stand. Not when the family is only left.
        var retired = 0;
        if (!left)
        {
            var mine = one.Names.Select(n => n.Folded).ToHashSet(StringComparer.Ordinal);
            foreach (var o in await store.OverridesAsync(dataset, ct))
                if (mine.Contains(string.Join(' ', Families.Fold(o.Normalised))) && await store.RemoveOverrideAsync(dataset, o.Context, o.Normalised, ct)) retired++;
        }
        var apart = one.Names.Count - things.Sum(t => t.Names.Count);
        return left ? $"The family of “{one.Key}” is left: looked at, nothing said of it."
            : $"Kept: {things.Count} thing{(things.Count == 1 ? "" : "s")} of several names ({string.Join("; ", things.Select(t => $"{t.Name}, {t.Names.Count} names"))}); {apart} name{(apart == 1 ? "" : "s")} standing apart.{(relations.Count > 0 ? $" {relations.Count} relation{(relations.Count == 1 ? "" : "s")} between the bodies kept." : "")}{(retired > 0 ? $" {retired} override{(retired == 1 ? "" : "s")} that said what a name of this family is {(retired == 1 ? "is" : "are")} retired: the family says it now." : "")}";
    }
}
