using LinkedArtNet.Alignment;
using LinkedArtNet.Alignment.Reconciliation;
using LinkedArtNet.Workbench.Services;
using Microsoft.AspNetCore.Mvc;

namespace LinkedArtNet.Workbench.Pages.Projects;

/// <summary>
/// The families among the project's names of bodies: names that hold the same core word or phrase, found from the strings alone
/// (the owner, 2026-12-01: house rules "would almost emerge from an initial-stage parse of all the strings"). A stage before the
/// reconcile: a person sees a family's names, their records and where those were published, and says which of them are one thing
/// written several ways (each such set a "thing", lettered on the page), which stand apart, or that the family is left. What is
/// said is kept in the project's manifest; the reconcile does not yet read it.
/// </summary>
public sealed class FamiliesModel(ProjectServices services, ProjectAccess access, FamilyAdvisor advisor) : ProjectPageModel(services, access)
{
    public const int PageSize = 50;

    /// <summary>The family to show whole, by any of its seeds.</summary>
    [BindProperty(SupportsGet = true)] public string? Seed { get; set; }
    [BindProperty(SupportsGet = true)] public int Skip { get; set; }
    /// <summary>Another word or phrase whose names are brought into the family shown.</summary>
    [BindProperty(SupportsGet = true)] public string? Also { get; set; }

    /// <summary>More names than this holding a word asked for is no family a person could sort: a longer phrase is asked for.</summary>
    public const int MostOnAsking = 300;
    /// <summary>The family shown was not found from the strings alone: it is the names that hold the word asked for.</summary>
    public bool OnAsking { get; private set; }
    /// <summary>The other words whose names were brought into the family shown.</summary>
    public IReadOnlyList<string> Joined { get; private set; } = [];
    /// <summary>The family shown, as the pages and forms name it: its key and the words brought in.</summary>
    public string SeedWhole { get; private set; } = "";
    /// <summary>For a name that came from a subject field with a bracket added: the family's name it holds, a first guess of its thing.</summary>
    public IReadOnlyDictionary<string, string> SubjectBase { get; private set; } = new Dictionary<string, string>();
    public IReadOnlyList<string> SubjectFields { get; private set; } = [];
    /// <summary>Why nothing, or less than was asked, is shown.</summary>
    public string? Notice { get; private set; }

    public IReadOnlyList<string> Fields { get; private set; } = [];
    public IReadOnlyList<Family> All { get; private set; } = [];
    public Family? One { get; private set; }
    public string? PlaceField { get; private set; }
    /// <summary>For the family shown whole: where the records of each name were published, the place of most records first.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<(string Place, int Records)>> Places { get; private set; } = new Dictionary<string, IReadOnlyList<(string, int)>>();

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, (DateTimeOffset At, string Shape, List<(long Id, string Field, string Raw, int Records)> Names, IReadOnlyList<Family> All, IReadOnlyList<(long Id, string Field, string Raw, int Records)> Subjects)> Held = new(StringComparer.Ordinal);

    public const string Letters = "ABCDEFGHIJKL";
    public string? Message { get; private set; }
    /// <summary>What was said of each family, by its key.</summary>
    public IReadOnlyDictionary<string, FamilyRule> Said { get; private set; } = new Dictionary<string, FamilyRule>();
    public bool MaySay => Can(ProjectRole.Operator);

    public FamilyAdvisor Advisor => advisor;
    /// <summary>What the helper last proposed for the family shown, since the workbench started.</summary>
    public FamilyAdvice? Advice { get; private set; }
    /// <summary>When the helper was asked about the family shown and has not yet answered.</summary>
    public DateTimeOffset? Asking { get; private set; }
    /// <summary>Which model is being asked and whose answer it is checking.</summary>
    public (DateTimeOffset Since, string Model, string? Checking)? AskingNow { get; private set; }

    /// <summary>
    /// The very message the helper would be sent about a family, the instructions and the answer's shape with it: for an agent to
    /// be given in place of the API. With check, the latest kept answer follows, as the checking model is sent it. Reads only.
    /// </summary>
    public async Task<IActionResult> OnGetPromptAsync(string seed, bool check = false, bool renamedIsOne = true)
    {
        if (!Can(ProjectRole.Operator)) return Forbid();
        Seed = seed;
        await OnGetAsync();
        if (One is null) return NotFound();
        return new JsonResult(new
        {
            family = One.Key, names = One.Names.Count, records = One.Records,
            system = FamilyAdvisor.Instructions,
            user = advisor.Compose(One, Places, Project.Project.Description, Project.Manifest.FieldName, check ? Advice : null, renamedIsOne),
            schema = FamilyAdvisor.SchemaJson(),
            checking = check ? Advice?.Model : null,
        });
    }

    /// <summary>Whether the helper is still being asked about a family: what the waiting page asks every few seconds, without the page being built again.</summary>
    public IActionResult OnGetStatus(string family) => new JsonResult(new { asking = advisor.AskingSince(Dataset, family) is not null });
    /// <summary>Why the helper's last try for the family shown came to nothing.</summary>
    public string? AdviceFailed { get; private set; }
    /// <summary>What the helper said of a name, to show on its row.</summary>
    public (string Kind, string Reason)? Advised(string folded)
    {
        if (Advice is null) return null;
        if (Advice.Things.FirstOrDefault(t => t.Names.Contains(folded)) is { } thing) return ("one of " + thing.Label, "");   // the thing's reason is said once, above the table
        if (Advice.NotOfFamily.FirstOrDefault(x => x.Name == folded) is { } not) return ("not of this family", not.Reason);
        if (Advice.Apart.FirstOrDefault(x => x.Name == folded) is { } apart) return ("apart", apart.Reason);
        return null;
    }

    /// <summary>The helper is asked about the family shown. It proposes; nothing is kept until a person presses.</summary>
    public async Task<IActionResult> OnPostAskAsync(string seed, string? with = null, bool check = false, bool renamedIsOne = false)
    {
        if (!Can(ProjectRole.Operator)) return Forbid();
        Seed = seed;
        await OnGetAsync();
        if (One is null) return Flash("No family holds that word.", new { dataset = Dataset });
        if (!advisor.HasKey) return Flash("The helper has no key: put ANTHROPIC_API_KEY=... in deploy/workbench/.env (see the .env.example beside it) and start the workbench again.", new { dataset = Dataset, seed = SeedWhole });
        var manifest = Project.Manifest;
        // check: the model that did not give the answer on the page is asked to check it, so that one checks the other
        var standing = check ? Advice : null;
        advisor.Start(Dataset, One, Places, Project.Project.Description, manifest.FieldName, standing is not null ? advisor.Other(standing.Model) : with, standing, renamedIsOne);
        return RedirectToPage(new { dataset = Dataset, seed = SeedWhole });
    }

    /// <summary>For a family not yet spoken of: a first sorting of its names, to correct. Name to letter.</summary>
    public IReadOnlyDictionary<string, string> Suggested { get; private set; } = new Dictionary<string, string>();

    /// <summary>The letter of the thing a name was put in when the family was last spoken of (none where it stands apart); the suggested one where it has not been spoken of.</summary>
    /// <summary>The letters a row offers: those in use on the page and two more, for a thing not yet begun.</summary>
    public IReadOnlyList<char> LettersOffered(FamilyRule? rule) =>
        One is null ? [] : Letters.Take(Math.Min(Letters.Length, One.Names.Select(n => LetterOf(rule, n.Folded)).Where(l => l.Length == 1).Select(l => Letters.IndexOf(l[0]) + 1).DefaultIfEmpty(0).Max() + 2)).ToList();

    public string LetterOf(FamilyRule? rule, string folded) =>
        // a subject's name not yet spoken of is offered with the name it holds: to correct where the bracket makes it another body
        !(rule?.Names.Contains(folded, StringComparer.Ordinal) ?? false) && !Suggested.ContainsKey(folded) && SubjectBase.TryGetValue(folded, out var held) ? LetterOf(rule, held) :
        rule is null || Advice is not null ? Suggested.GetValueOrDefault(folded, "") : rule.Things.FindIndex(t => t.Names.Contains(folded, StringComparer.Ordinal)) is >= 0 and var k && k < Letters.Length ? Letters[k].ToString() : "";

    /// <summary>
    /// The names given the same letter are one thing; a name with no letter stands apart. Nothing is decided at the desk by this:
    /// it is the project's knowledge of the family, in its manifest.
    /// </summary>
    /// <summary>
    /// The relations to offer for the family shown: those kept before, and those the helper's latest answer gives that are not
    /// among them. Each with whether it is kept now.
    /// </summary>
    public IReadOnlyList<(string Key, FamilyRelation Relation, bool Kept)> RelationsOffered(FamilyRule? said)
    {
        var kept = said?.Relations ?? [];
        var list = kept.Select((r, k) => ("k:" + k, r, true)).ToList();
        var have = kept.Select(r => r.Same).ToHashSet(StringComparer.Ordinal);
        if (Advice is not null) list.AddRange(Advice.Relations.Select((r, k) => (Key: "a:" + k, r)).Where(x => have.Add(x.r.Same)).Select(x => (x.Key, x.r, false)));
        return list;
    }

    public async Task<IActionResult> OnPostSayAsync(string seed, string[] name, string[] letter, bool left = false, string[]? relation = null,
        string? newFrom = null, string? newKind = null, string? newTo = null, string? newToLabel = null, string? newWhen = null, string? newNote = null)
    {
        if (!Can(ProjectRole.Operator)) return Forbid();
        await OnGetAsync();
        if (One is null) return Flash("No family holds that word.", new { dataset = Dataset });
        var known = One.Names.ToDictionary(n => n.Folded, StringComparer.Ordinal);
        var things = new List<FamilyThing>();
        if (!left)
            foreach (var group in name.Zip(letter).Where(x => x.Second is { Length: 1 } && Letters.Contains(x.Second) && known.ContainsKey(x.First)).GroupBy(x => x.Second, StringComparer.Ordinal).OrderBy(g => g.Key, StringComparer.Ordinal))
            {
                var names = group.Select(x => x.First).Distinct(StringComparer.Ordinal).ToList();
                things.Add(new FamilyThing(names.Select(n => known[n]).OrderByDescending(n => n.Records).First().Raw, names));
            }
        // the relations ticked are kept: those kept before that are still ticked, and the helper's that were ticked now
        var before = Project.Manifest.Families.LastOrDefault(f => f.Key == One.Key || One.Seeds.Contains(f.Key));
        var relations = left ? [] : RelationsOffered(before).Where(x => (relation ?? []).Contains(x.Key)).Select(x => x.Relation).ToList();
        // a relation told by the person: between two names of the family, or from one to a body named in words (a house the
        // family has no string of, a parent company)
        if (!left && newFrom is { Length: > 0 } && known.TryGetValue(newFrom, out var fromName) && FamilyRelation.Kinds.Any(k => k.Kind == newKind))
        {
            var toName = newTo is { Length: > 0 } && known.TryGetValue(newTo, out var t) && t.Folded != fromName.Folded ? t : null;
            var label = toName?.Raw ?? newToLabel?.Trim() ?? "";
            if (label.Length > 0)
            {
                var told = new FamilyRelation(fromName.Folded, newKind!, toName?.Folded, label, newWhen?.Trim() ?? "", newNote?.Trim() ?? "", Reviewer) { FromLabel = fromName.Raw };
                if (relations.All(r => r.Same != told.Same)) relations.Add(told);
            }
        }
        var rule = new FamilyRule(One.Key, things, One.Names.Select(n => n.Folded).ToList(), left, Reviewer, DateTimeOffset.UtcNow, relations.Count > 0 ? relations : null) { Also = Joined.Count > 0 ? [.. Joined] : null };
        var manifest = Project.Manifest with { Families = [.. Project.Manifest.Families.Where(f => f.Key != One.Key && !One.Seeds.Contains(f.Key)), rule] };
        await Services.Store.UpsertProjectAsync(Project.Project with { ManifestJson = manifest.ToJson(), UpdatedAt = DateTimeOffset.UtcNow });
        Services.Invalidate(Dataset);
        // the family's word now stands for its names: an override that said what one of them is (a row of the 2024 lookup table,
        // or an "always" made at the desk before the family was kept) is retired, so that it no longer forces the name at a
        // later reconcile (the owner, 2026-12-02: the families are "a mechanism for creating the equivalent of that table in
        // advance"). The strings stay decided as they stand. Not when the family is only left.
        var retired = 0;
        if (!left)
        {
            var mine = One.Names.Select(n => n.Folded).ToHashSet(StringComparer.Ordinal);
            foreach (var o in await Services.Store.OverridesAsync(Dataset, HttpContext.RequestAborted))
                if (mine.Contains(string.Join(' ', Families.Fold(o.Normalised))) && await Services.Store.RemoveOverrideAsync(Dataset, o.Context, o.Normalised, HttpContext.RequestAborted)) retired++;
        }
        var apart = One.Names.Count - things.Sum(t => t.Names.Count);
        // the page lands on what was kept, at its top: the browser otherwise comes back to where the button was, at the foot of a
        // long table, and "seems like nothing happened when in fact it did" (the owner, 2026-12-01)
        TempData["Flash"] = (left ? $"The family of \u201c{One.Key}\u201d is left: looked at, nothing said of it."
            : $"Kept: {things.Count} thing{(things.Count == 1 ? "" : "s")} of several names ({string.Join("; ", things.Select(t => $"{t.Name}, {t.Names.Count} names"))}); {apart} name{(apart == 1 ? "" : "s")} standing apart.{(relations.Count > 0 ? $" {relations.Count} relation{(relations.Count == 1 ? "" : "s")} between the bodies kept." : "")}{(retired > 0 ? $" {retired} override{(retired == 1 ? "" : "s")} that said what a name of this family is {(retired == 1 ? "is" : "are")} retired: the family says it now." : "")}");
        return RedirectToPage(pageName: null, pageHandler: null, routeValues: new { dataset = Dataset, seed = SeedWhole }, fragment: "kept");
    }

    public async Task OnGetAsync()
    {
        Message ??= TakeFlash();
        var said = Project.Manifest.Families.GroupBy(f => f.Key, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Last(), StringComparer.Ordinal);
        // a word brought into a kept family is spoken of with it
        foreach (var rule in said.Values.ToList()) foreach (var word in rule.Also ?? []) said.TryAdd(word, rule);
        Said = said;
        var ct = HttpContext.RequestAborted;
        var (bodies, others) = FamilyFields.Of(Project.Manifest);
        Fields = bodies.Select(Project.Manifest.FieldName).ToList();
        // the project's names and its families are the same from one page to the next while a person works through them (a
        // decision changes no string): read once and held a few minutes, so that each family's page does not read sixty
        // thousand strings again (seven seconds a page, 2026-12-02)
        var subjectFields = FamilyFields.Subjects(Project.Manifest);
        var shape = string.Join("|", bodies) + "/" + string.Join("|", others) + "/" + string.Join("|", subjectFields) + "/" + string.Join("|", Project.Manifest.Joiners);
        if (!Held.TryGetValue(Dataset, out var held) || held.Shape != shape || DateTimeOffset.UtcNow - held.At > TimeSpan.FromMinutes(10))
        {
            var read = FamilyFields.Names(Project.Manifest, await Services.Store.StringsWithRecordsAsync(Dataset, bodies, ct)).ToList();
            Held[Dataset] = held = (DateTimeOffset.UtcNow, shape, read, Families.Find(read, await Services.Store.StringTextsAsync(Dataset, others, ct)),
                subjectFields.Count > 0 ? await Services.Store.StringsWithRecordsAsync(Dataset, subjectFields, ct) : []);
        }
        var names = held.Names;
        All = held.All;
        // the family asked for: a word or phrase, and any others to bring in with it ("a + b", or the page's "bring in" box)
        var words = ((Seed ?? "") + "+" + (Also ?? "")).Split('+', ',').Select(w => string.Join(' ', Families.Fold(w))).Where(w => w.Length > 0).Distinct(StringComparer.Ordinal).ToList();
        if (words.Count == 0) return;
        // a word that was brought into a kept family opens that family
        if (said.TryGetValue(words[0], out var home) && home.Key != words[0]) words.Insert(0, home.Key);
        // found from the strings alone, or, failing that, every name that holds the word: a person who knows the body is there
        // asks for it by name, however few its names
        Family? Of(string w) => All.FirstOrDefault(f => f.Seeds.Contains(w)) ?? Families.Holding(names, w);
        One = Of(words[0]);
        if (One is null) { Notice = $"No name holds \u201c{words[0]}\u201d."; return; }
        OnAsking = !All.Any(f => f.Seeds.Contains(words[0]));
        var joined = new List<string>();
        foreach (var w in words.Skip(1).Concat(said.GetValueOrDefault(One.Key)?.Also ?? []).Distinct(StringComparer.Ordinal).ToList())
        {
            if (One.Seeds.Contains(w)) continue;
            if (Of(w) is { } more) { One = Families.Join(One, more); joined.Add(w); }
            else Notice = $"No name holds \u201c{w}\u201d: nothing was brought in for it.";
        }
        if (One.Names.Count > MostOnAsking && (OnAsking || joined.Count > 0))
        {
            Notice = $"{One.Names.Count:N0} names hold \u201c{string.Join(" + ", words)}\u201d: too many to sort as one family. Ask for a longer phrase.";
            One = null; return;
        }
        Joined = joined;
        // the same bodies named as what a record is about: a kept family speaks for them there too (the owner, 2026-12-02)
        if (subjectFields.Count > 0)
        {
            (One, SubjectBase) = Families.WithSubjects(One, FamilyFields.SubjectNames(One.Names.Select(n => n.Folded), held.Subjects));
            SubjectFields = subjectFields.Where(f => !f.Contains(':')).Select(Project.Manifest.FieldName).ToList();
        }
        SeedWhole = string.Join(" + ", new[] { One.Key }.Concat(joined));
        Advice = One is null ? null : await advisor.LatestAsync(Dataset, One.Key, HttpContext.RequestAborted) is { Failed: null } a ? a : null;
        Asking = One is null ? null : advisor.AskingSince(Dataset, One.Key);
        AskingNow = One is null ? null : advisor.AskingNow(Dataset, One.Key);
        AdviceFailed = One is null || Asking is not null ? null : advisor.FailedLatest(Dataset, One.Key) is { } failed ? $"{failed.Model}{(failed.Checked is { } c ? $", checking {c.Model}'s answer" : "")}, at {failed.At.ToLocalTime():HH:mm}: {failed.Failed}" : null;
        if (Advice is not null)
            Suggested = Advice.Things.Take(Letters.Length).SelectMany((t, k) => t.Names.Select(n => (Folded: n, Letter: Letters[k].ToString()))).ToDictionary(x => x.Folded, x => x.Letter, StringComparer.Ordinal);
        else if (One is not null)
            Suggested = Families.SuggestThings(One).Take(Letters.Length).SelectMany((names, k) => names.Select(n => (n.Folded, Letter: Letters[k].ToString()))).ToDictionary(x => x.Folded, x => x.Letter, StringComparer.Ordinal);
        PlaceField = FamilyFields.PlaceField(Project.Manifest);
        if (One is null || PlaceField is null) return;
        // one string may hold two names of the family (a list: "Tate Gallery; Tate Publishing"), and one name may be met twice in a
        // string: its records count for each name it holds, once (the Tate family's page failed on a string counted twice, 2026-12-01)
        var owners = One.Names.SelectMany(n => n.StringIds.Distinct().Select(id => (id, n.Folded))).ToLookup(x => x.id, x => x.Folded);
        var rows = await Services.Store.FieldOfRecordsAsync(owners.Select(g => g.Key).ToList(), PlaceField, ct);
        Places = rows.SelectMany(r => owners[r.StringId].Distinct(StringComparer.Ordinal).Select(name => (Name: name, r.Value, r.Records))).GroupBy(r => r.Name, StringComparer.Ordinal).ToDictionary(g => g.Key,
            g => (IReadOnlyList<(string, int)>)g.GroupBy(r => r.Value, StringComparer.Ordinal).Select(v => (v.Key, v.Sum(x => x.Records))).OrderByDescending(v => v.Item2).ThenBy(v => v.Key, StringComparer.Ordinal).ToList(), StringComparer.Ordinal);
    }
}
