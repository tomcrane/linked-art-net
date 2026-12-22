using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using Anthropic;
using Anthropic.Models.Messages;
namespace LinkedArtNet.Alignment.Reconciliation;

// Moved here from the workbench (the API split, piece 3, 2026-12-11): the back end asks the helper; the workbench still reads what it said for the desk's cards.

/// <summary>What the helper proposes for one family: nothing is kept by it; a person keeps or changes the letters.</summary>
/// <param name="Things">Names that are one thing written several ways, each set with the helper's reason.</param>
/// <param name="Apart">Names that are things of their own, where the helper had something to say of one.</param>
/// <param name="NotOfFamily">Names that hold the family's word and are nothing to do with it.</param>
/// <param name="AlsoLookFor">Other ways the things may be written that are not among the names (an abbreviation, an earlier name).</param>
/// <param name="ByPlace">Where a name means different things by where a record was published, how; empty otherwise.</param>
public sealed record FamilyAdvice(string Key, IReadOnlyList<AdvisedThing> Things, IReadOnlyList<AdvisedName> Apart, IReadOnlyList<AdvisedName> NotOfFamily,
    IReadOnlyList<string> AlsoLookFor, string ByPlace, string Summary, string Model, DateTimeOffset At, string? Failed = null)
{
    /// <summary>What the helper said of SOME records of a name, by where they were published ("the 2 Prague records most probably mean the National Gallery in Prague"): to be met at the desk on that name's card.</summary>
    public IReadOnlyList<AdvisedRecords> Records { get; init; } = [];
    /// <summary>
    /// How this answer sorts the names, to compare with another answer whatever either says in prose: each thing by its names,
    /// the names apart, the names not of the family.
    /// </summary>
    public string Sorting() => string.Join(" | ", Things.Select(t => string.Join(";", t.Names.Order(StringComparer.Ordinal))).Order(StringComparer.Ordinal));
    /// <summary>The answers before this one, the first asked first: each checked by the next.</summary>
    public IReadOnlyList<FamilyAdvice> Before() { var list = new List<FamilyAdvice>(); for (var a = Checked; a is not null; a = a.Checked) list.Insert(0, a); return list; }
    /// <summary>The names this answer sorts otherwise than the answer it checked (into another thing, apart, or out of the family); empty when it checked none.</summary>
    /// <param name="whatIsKept">
    /// Only the names that themselves went into or out of a thing: each thing of this answer is paired with the thing of the
    /// other answer it shares most names with, and a name is counted when it is in one of the pair and not the other, or in a
    /// thing that has no pair. (Counting every name whose companions changed made fifteen of what were eight, the whole of a
    /// thing for the one name that left it.) "Apart" and "not of the family" are kept alike, a name in no thing, so a move
    /// between those two is not counted here.
    /// </param>
    public IReadOnlyList<string> SortedOtherwise(bool whatIsKept = false)
    {
        if (Checked is null) return [];
        if (whatIsKept)
        {
            var mine = Things.Select(t => t.Names.ToHashSet(StringComparer.Ordinal)).ToList();
            var theirs = Checked.Things.Select(t => t.Names.ToHashSet(StringComparer.Ordinal)).ToList();
            var moved = new SortedSet<string>(StringComparer.Ordinal);
            var paired = new HashSet<int>();
            foreach (var (thing, _) in mine.Select(m => (m, Best: theirs.Max(t => (int?)t.Count(m.Contains)) ?? 0)).OrderByDescending(x => x.Best))
            {
                var with = theirs.Select((t, k) => (t, k)).Where(x => !paired.Contains(x.k) && x.t.Overlaps(thing)).OrderByDescending(x => x.t.Count(thing.Contains)).Select(x => (int?)x.k).FirstOrDefault();
                if (with is not { } k) { moved.UnionWith(thing); continue; }
                paired.Add(k);
                moved.UnionWith(thing.Except(theirs[k]));
                moved.UnionWith(theirs[k].Except(thing));
            }
            for (var k = 0; k < theirs.Count; k++) if (!paired.Contains(k)) moved.UnionWith(theirs[k]);
            return moved.ToList();
        }
        string Where(FamilyAdvice a, string name) => a.Things.FirstOrDefault(t => t.Names.Contains(name)) is { } t ? "with " + string.Join(";", t.Names.Where(n => n != name).Order(StringComparer.Ordinal))
            : a.NotOfFamily.Any(x => x.Name == name) ? "not of the family" : "apart";
        var names = Things.SelectMany(t => t.Names).Concat(Apart.Select(x => x.Name)).Concat(NotOfFamily.Select(x => x.Name))
            .Concat(Checked.Things.SelectMany(t => t.Names)).Concat(Checked.Apart.Select(x => x.Name)).Concat(Checked.NotOfFamily.Select(x => x.Name)).Distinct(StringComparer.Ordinal);
        return names.Where(n => Where(this, n) != Where(Checked, n)).Order(StringComparer.Ordinal).ToList();
    }
    /// <summary>What the call took: the tokens sent and returned (the model's thinking is among those returned) and the seconds it ran.</summary>
    public long InputTokens { get; init; }
    public long OutputTokens { get; init; }
    public double Seconds { get; init; }
    /// <summary>
    /// Roughly what the call cost in US dollars, at the list prices for a million tokens known when this was written (2026-11:
    /// claude-opus-5-5 4 in and 20 out, claude-fable-5-2 8 and 40); null for a model whose price is not known here. claude-opus-5-6, asked first by default since 2026-12-22, is counted at claude-opus-5-5's price: the owner's understanding that day ("the same cost as 5.5 afaik"), not a price list read.
    /// </summary>
    public double? Dollars => Model switch
    {
        "claude-opus-5-5" or "claude-opus-5-6" => (InputTokens * 4 + OutputTokens * 20) / 1_000_000.0,
        "claude-fable-5-2" => (InputTokens * 8 + OutputTokens * 40) / 1_000_000.0,
        _ => null,
    };
    /// <summary>How the bodies of the family are connected, as the helper told it: for a person to keep or strike.</summary>
    public IReadOnlyList<FamilyRelation> Relations { get; init; } = [];
    /// <summary>Whether the helper was told that a body renamed is one thing (the tick on the page when it was asked).</summary>
    public bool? RenamedIsOne { get; init; }
    /// <summary>Where this answer differs from the one it was asked to check, each with its reason; empty when it checked none or agrees throughout.</summary>
    public IReadOnlyList<string> Changes { get; init; } = [];
    /// <summary>The answer this one was asked to check: another model's, so that one checks the other (the owner, 2026-12-01).</summary>
    public FamilyAdvice? Checked { get; init; }
}

public sealed record AdvisedThing(string Label, IReadOnlyList<string> Names, string Reason);
public sealed record AdvisedName(string Name, string Reason);
/// <param name="Name">The name (folded) whose records these are.</param>
/// <param name="Place">The place of publication that marks them, as the records give it.</param>
/// <param name="Probably">What those records probably mean.</param>
public sealed record AdvisedRecords(string Name, string Place, string Probably, string Reason);

/// <summary>What a helper said that bears on one name, for the name's card at the desk.</summary>
public sealed record SaidOfName(string Family, string Model, DateTimeOffset At, string Kind, string Reason, IReadOnlyList<AdvisedRecords> Records);

/// <summary>
/// "Ask AI" at the families (the owner, 2026-12-01: "a crucial decision point"; "asking an agent to chase down all the Christie
/// variants (and spot false positives) would be a great help"; "this particular step needs a model with a good general knowledge").
/// One call: the family's names with their fields, records and places of publication go to the model, which answers from what it
/// knows of the bodies named. It has no tools yet and saves nothing. The key is ANTHROPIC_API_KEY, in the environment of the program that asks: the back end (deploy/api/.env serves).
/// </summary>
public sealed class FamilyAdvisor(string? firstModel = null, string? secondModel = null, LinkedArtNet.Alignment.Store.IAlignmentStore? store = null)
{
    private readonly ConcurrentDictionary<string, FamilyAdvice> _latest = new(StringComparer.Ordinal);
    private readonly Lazy<AnthropicClient> _client = new(() => new AnthropicClient());

    public string Model => firstModel is { Length: > 0 } m ? m : "claude-opus-5-6";
    /// <summary>The second model, which checks the first's answer or is asked first and checked by it.</summary>
    public string CheckModel => secondModel is { Length: > 0 } m ? m : "claude-fable-5-2";
    /// <summary>The model that is not the one given: the one to check its answer.</summary>
    public string Other(string model) => model == Model ? CheckModel : Model;
    public bool HasKey => !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY"));
    public FamilyAdvice? Latest(string dataset, string key) => _latest.TryGetValue(dataset + "|" + key, out var a) ? a : null;

    /// <summary>The latest answer for a family: this run's, or the one kept in the store from before a restart.</summary>
    public async Task<FamilyAdvice?> LatestAsync(string dataset, string key, CancellationToken ct = default)
    {
        if (Latest(dataset, key) is { } here) return here;
        if (store is null || AskingSince(dataset, key) is not null) return null;
        try
        {
            if (await store.GetFamilyAdviceAsync(dataset, key, ct) is not { } json || JsonSerializer.Deserialize<FamilyAdvice>(json) is not { } kept) return null;
            return _latest.GetOrAdd(dataset + "|" + key, kept);
        }
        catch (JsonException) { return null; }
    }

    /// <summary>
    /// What the helpers have said of a name, from the answers kept in the store (read as they stand, not copied: a later answer
    /// for the family is what the card then shows). For the string's card at the desk, which may be met much later.
    /// </summary>
    public async Task<IReadOnlyList<SaidOfName>> SaidOfAsync(string dataset, IEnumerable<string> foldedNames, CancellationToken ct = default)
    {
        if (store is null) return [];
        var said = new List<SaidOfName>();
        foreach (var name in foldedNames.Where(n => n.Length > 0).Distinct(StringComparer.Ordinal))
            foreach (var (family, json) in await store.FamilyAdviceHoldingAsync(dataset, name, ct))
            {
                FamilyAdvice? a;
                try { a = JsonSerializer.Deserialize<FamilyAdvice>(json); } catch (JsonException) { continue; }
                if (a is null) continue;
                var records = a.Records.Where(r => r.Name == name).ToList();
                var (kind, reason) = a.Things.FirstOrDefault(t => t.Names.Contains(name)) is { } thing ? ($"one of \u201c{thing.Label}\u201d, with {thing.Names.Count - 1} other name{(thing.Names.Count == 2 ? "" : "s")}", thing.Reason)
                    : a.NotOfFamily.FirstOrDefault(x => x.Name == name) is { } not ? ("not of the family it was found in", not.Reason)
                    : a.Apart.FirstOrDefault(x => x.Name == name) is { } apart ? ("a thing of its own", apart.Reason) : ("", "");
                if (kind.Length > 0 || records.Count > 0) said.Add(new SaidOfName(family, a.Model, a.At, kind, reason, records));
            }
        return said;
    }

    private readonly ConcurrentDictionary<string, FamilyAdvice> _failed = new(StringComparer.Ordinal);
    /// <summary>The last try for a family that came to nothing, if the latest try did: said beside the answer that still stands.</summary>
    public FamilyAdvice? FailedLatest(string dataset, string key) => _failed.TryGetValue(dataset + "|" + key, out var f) ? f : null;

    private async Task KeepAsync(string dataset, FamilyAdvice advice)
    {
        // a try that came to nothing does not take the place of the answer that stands (the owner, 2026-12-01: the second model's
        // check failed and the first model's answer was gone from the page)
        if (advice.Failed is not null) { _failed[dataset + "|" + advice.Key] = advice; return; }
        _failed.TryRemove(dataset + "|" + advice.Key, out _);
        _latest[dataset + "|" + advice.Key] = advice;
        // an answer is kept; a failure is not, so that the answer before it still stands after a restart
        if (store is not null && advice.Failed is null)
            try { await store.PutFamilyAdviceAsync(dataset, advice.Key, JsonSerializer.Serialize(advice)); } catch (Exception) { /* the answer is still on the page for this run */ }
    }

    private readonly ConcurrentDictionary<string, (DateTimeOffset Since, string Model, string? Checking)> _asking = new(StringComparer.Ordinal);
    /// <summary>When the helper was asked about a family it has not yet answered for; null when it is not being asked.</summary>
    public DateTimeOffset? AskingSince(string dataset, string key) => _asking.TryGetValue(dataset + "|" + key, out var a) ? a.Since : null;
    /// <summary>Which model is being asked, and whose answer it is checking, if any.</summary>
    public (DateTimeOffset Since, string Model, string? Checking)? AskingNow(string dataset, string key) => _asking.TryGetValue(dataset + "|" + key, out var a) ? a : null;

    /// <summary>
    /// The helper is asked behind the page, which comes back at once and looks again until the answer is there (the owner,
    /// 2026-12-01: "the long wait may cause a timeout in some environments, maybe the call is more than a POST"). A family
    /// already being asked about is not asked twice. False when it was already being asked.
    /// </summary>
    public bool Start(string dataset, Family family, IReadOnlyDictionary<string, IReadOnlyList<(string Place, int Records)>> places, string? about, Func<string, string> fieldName, string? model = null, FamilyAdvice? check = null, bool renamedIsOne = true)
    {
        model = model == CheckModel ? CheckModel : Model;   // only the two configured models are ever asked
        var id = dataset + "|" + family.Key;
        if (!_asking.TryAdd(id, (DateTimeOffset.UtcNow, model, check?.Model))) return false;
        if (check is null) _latest.TryRemove(id, out _);
        _ = Task.Run(async () =>
        {
            try { await AskAsync(dataset, family, places, about, fieldName, CancellationToken.None, model, check, renamedIsOne); }
            catch (Exception e) { _failed[id] = new FamilyAdvice(family.Key, [], [], [], [], "", "", model, DateTimeOffset.UtcNow, "The helper failed: " + e.Message) { Checked = check }; }
            finally { _asking.TryRemove(id, out _); }
        });
        return true;
    }

    public const string Instructions =
        "You are helping a cataloguer who is aligning the names in a library's records (corporate authors and publishers) with authority records. " +
        "Before any matching is done, the names have been gathered into \"families\": names that share a word or phrase. A family mixes several things: " +
        "one body written several ways, distinct bodies with similar names, successive firms, branches, and names that merely happen to contain the word.\n\n" +
        "The cataloguer must say, for one family, which names are the same thing written several ways and which are different things. This matters because " +
        "whatever is put together will be published as one entity, and whatever is kept apart will never be merged merely for looking alike. Putting two " +
        "different bodies together is the worse mistake: when you are not sure two names are one body, keep them apart and say what would settle it.\n\n" +
        "Use what you know of the bodies named: their histories, branches, successors and the usual forms of their names in library catalogues. Use the " +
        "places of publication and the record counts as evidence. A name with no qualifier usually means what readers of this library would take it to mean; " +
        "a name with a place or a qualifier is to be taken at its word. A branch, a subsidiary, a publishing arm, a \"Friends of\" society or a successor " +
        "under another name is a different thing from its parent unless you know them to be the same body. Say plainly where you are relying on general " +
        "knowledge you cannot check here.\n\n" +
        "Answer for every name by its number. Each name goes in exactly one of: a thing of two or more names, apart (its own thing), or not of the family.\n\n" +
        "Besides the sorting, say how the bodies are CONNECTED, in \"relations\". This is knowledge the catalogue does not hold and will be published: the chain of an " +
        "organisation's history, so that a reader can later find everything sold or published by a house in all its forms. Keeping two bodies apart and saying how they are " +
        "related are not in conflict: distinct bodies stay distinct and the relation joins them. Give one relation for each connection you know of between two bodies, each " +
        "named by the number of one of its names (any one name stands for its whole thing): renamed_to (the same body under a later name), succeeded_by (a different body " +
        "that took its place), merged_into (two bodies made one), absorbed (this body took the other over), part_of (a branch, subsidiary, department or publishing arm of a " +
        "larger body), joint_venture_of (an imprint or company that two bodies ran together: one relation to each of them), published_with (two bodies named together on a " +
        "publication, as in 'X in association with Y'), or other. Where the other body is not among the names (a parent company, an earlier firm), give its usual name and " +
        "leave its number null. Give the date or years when you know them and say 'about' or 'uncertain' when you do not know them exactly: a wrong date is worse than none. " +
        "Do not give a relation between two names you have put in the same thing unless it is renamed_to.";

    /// <summary>
    /// The message a model is sent about a family: the same text whoever is asked, the API or an agent given it to read (the owner,
    /// 2026-12-02: the families done again "ideally via the exact same API calls"). With <paramref name="check"/>, the other
    /// model's answer follows, to be checked.
    /// </summary>
    public string Compose(Family family, IReadOnlyDictionary<string, IReadOnlyList<(string Place, int Records)>> places, string? about, Func<string, string> fieldName, FamilyAdvice? check = null, bool renamedIsOne = true)
    {
        var names = family.Names;
        var sb = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(about)) sb.AppendLine("The library: " + about.Trim()).AppendLine();
        sb.AppendLine(renamedIsOne
            ? "For this family the cataloguer has decided: a body that changed its name and remained the same institution is ONE thing under both names; put such names together and say when the name changed. A successor that is a different body (a merger, a new foundation, a firm bought by another) is still a different thing."
            : "For this family the cataloguer has decided: a body that changed its name is kept as SEPARATE things, one for each name, even where it remained the same institution; say that they are earlier and later names of one body, and keep them apart.").AppendLine();
        sb.AppendLine($"The family was found by: {string.Join(", ", family.Seeds.Take(8).Select(s => "\"" + s + "\""))}.").AppendLine();
        sb.AppendLine("Its names (number. name | fields | records | places of publication of those records, with counts):");
        for (var k = 0; k < names.Count; k++)
        {
            var n = names[k];
            var where = places.TryGetValue(n.Folded, out var p) ? string.Join("; ", p.Take(5).Select(x => $"{(x.Place.Length == 0 ? "(none given)" : x.Place)} {x.Records}")) : "";
            sb.AppendLine($"{k + 1}. {n.Raw} | {string.Join(", ", n.Fields.Select(fieldName))} | {n.Records} | {where}");
        }
        if (check is not null)
        {
            // the other model's answer, by the same numbers, to be checked and not deferred to
            var number = names.Select((n, k) => (n.Folded, k)).ToDictionary(x => x.Folded, x => x.k + 1, StringComparer.Ordinal);
            string Numbers(IEnumerable<string> folded) => string.Join(", ", folded.Where(number.ContainsKey).Select(f => number[f]));
            sb.AppendLine().AppendLine("ANOTHER MODEL HAS ALREADY ANSWERED, as below. Check its answer; do not defer to it. First work out your own answer from the names above, then compare. Keep what it got right. Where you differ, give your own answer and say in \"changes\" what you changed and why, one point each; if it was right throughout, \"changes\" is empty. Begin each point with \"SORTING: \" when it moves a name (into a thing, apart, or out of the family) and with \"FACT: \" when it only corrects or doubts something said in a reason and moves no name. Do not list a difference of wording, or a date you merely remember differently and cannot settle: say once that it needs checking. Look especially for different bodies it put together, names it wrongly set aside, and facts it stated that you believe are wrong. Your answer replaces it.").AppendLine();
            sb.AppendLine("Its summary: " + check.Summary);
            foreach (var t in check.Things) sb.AppendLine($"It put together as \"{t.Label}\": names {Numbers(t.Names)}. Its reason: {t.Reason}");
            foreach (var a in check.Apart) sb.AppendLine($"It kept apart name {Numbers([a.Name])}: {a.Reason}");
            foreach (var a in check.NotOfFamily) sb.AppendLine($"It said name {Numbers([a.Name])} is not of the family: {a.Reason}");
            if (check.ByPlace.Length > 0) sb.AppendLine("By place, it said: " + check.ByPlace);
            if (check.AlsoLookFor.Count > 0) sb.AppendLine("Other forms it said to look for: " + string.Join("; ", check.AlsoLookFor));
            foreach (var r in check.Relations) sb.AppendLine($"It gave the relation: name {Numbers([r.From])} {r.Kind} {(r.To is not null ? "name " + Numbers([r.To]) : "\"" + r.ToLabel + "\" (not among the names)")}{(r.When.Length > 0 ? ", " + r.When : "")}. {r.Note}");
        }
        return sb.ToString();
    }

    /// <summary>The shape an answer must have, as the API is told it (JSON Schema).</summary>
    public static string SchemaJson() => JsonSerializer.Serialize(Schema(), new JsonSerializerOptions { WriteIndented = true });

    /// <summary>
    /// An answer made elsewhere (an agent given the same message) read as the API's is, and kept or not as asked. Its model is
    /// written with "agent" before it, so that it is never taken for the API's own.
    /// </summary>
    public async Task<FamilyAdvice> TakeAsync(string dataset, Family family, string json, string model, FamilyAdvice? check, bool renamedIsOne, bool keep)
    {
        var advice = Parse(family, json, "agent " + model) with { Checked = check, RenamedIsOne = renamedIsOne };
        if (keep) await KeepAsync(dataset, advice);
        return advice;
    }

    public async Task<FamilyAdvice> AskAsync(string dataset, Family family, IReadOnlyDictionary<string, IReadOnlyList<(string Place, int Records)>> places, string? about, Func<string, string> fieldName, CancellationToken ct, string? model = null, FamilyAdvice? check = null, bool renamedIsOne = true)
    {
        model ??= Model;
        var user = Compose(family, places, about, fieldName, check, renamedIsOne);
        FamilyAdvice Fail(string why) => new(family.Key, [], [], [], [], "", "", model, DateTimeOffset.UtcNow, why) { Checked = check };
        FamilyAdvice advice;
        try
        {
            var parameters = new MessageCreateParams
            {
                Model = model,
                // the model's thinking is counted with its answer: 16,000 cut a long family's answer off in the middle of its JSON
                // (Sotheby's, 2026-12-01). With this much room the answer is taken as a stream, as the SDK asks of a long reply
                MaxTokens = 64000,
                System = new List<TextBlockParam> { new() { Text = Instructions } },
                Messages = [new() { Role = Role.User, Content = user }],
                OutputConfig = new OutputConfig { Effort = Effort.High, Format = new JsonOutputFormat { Schema = Schema() } },
            };
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromMinutes(15));
            var began = DateTimeOffset.UtcNow;
            var written = new StringBuilder();
            string? stop = null;
            long sent = 0, returned = 0;
            await foreach (var streamEvent in _client.Value.Messages.CreateStreaming(parameters, cancellationToken: timeout.Token))
            {
                if (streamEvent.TryPickStart(out var started)) sent = started.Message.Usage.InputTokens;
                else if (streamEvent.TryPickContentBlockDelta(out var delta) && delta.Delta.TryPickText(out var piece)) written.Append(piece.Text);
                else if (streamEvent.TryPickDelta(out var ending)) { stop = ending.Delta.StopReason?.ToString() ?? stop; returned = ending.Usage.OutputTokens; }
            }
            var text = written.ToString();
            var cut = stop is not null && stop.Replace("_", "").Equals("maxtokens", StringComparison.OrdinalIgnoreCase);
            advice = stop is not null && stop.Equals("refusal", StringComparison.OrdinalIgnoreCase) ? Fail("The model declined to answer.")
                : cut ? Fail("The answer was cut short: the family is too long for one call, even with the room it now has.")
                : string.IsNullOrWhiteSpace(text) ? Fail("The model gave no answer.")
                : Parse(family, text, model) with { Checked = check, RenamedIsOne = renamedIsOne, InputTokens = sent, OutputTokens = returned, Seconds = Math.Round((DateTimeOffset.UtcNow - began).TotalSeconds, 1) };
        }
        catch (Exception e) when (e is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            advice = Fail("The helper could not be reached: " + e.GetType().Name + ": " + e.Message);
        }
        await KeepAsync(dataset, advice);
        return advice;
    }

    /// <summary>The model's JSON as advice: a name answered twice keeps its first answer, a thing of one name is that name apart.</summary>
    public FamilyAdvice Parse(Family family, string json, string? model = null)
    {
        model ??= Model;
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            string? Name(JsonElement number) => number.ValueKind == JsonValueKind.Number && number.TryGetInt32(out var k) && k >= 1 && k <= family.Names.Count ? family.Names[k - 1].Folded : null;
            static string Text(JsonElement e, string property) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(property, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
            IEnumerable<JsonElement> Items(string property) => root.TryGetProperty(property, out var v) && v.ValueKind == JsonValueKind.Array ? v.EnumerateArray().ToList() : [];
            var taken = new HashSet<string>(StringComparer.Ordinal);
            var things = new List<AdvisedThing>();
            foreach (var t in Items("things"))
            {
                var members = (t.TryGetProperty("names", out var ns) && ns.ValueKind == JsonValueKind.Array ? ns.EnumerateArray().Select(Name).ToList() : []).OfType<string>().Where(taken.Add).ToList();
                if (members.Count >= 2) things.Add(new AdvisedThing(Text(t, "label"), members, Text(t, "reason")));
                else foreach (var m in members) taken.Remove(m);
            }
            List<AdvisedName> Singles(string property) => Items(property).Select(x => (Name: x.TryGetProperty("name", out var n) ? Name(n) : null, Reason: Text(x, "reason")))
                .Where(x => x.Name is not null && taken.Add(x.Name)).Select(x => new AdvisedName(x.Name!, x.Reason)).ToList();
            var not = Singles("not_of_family");
            var apart = Singles("apart");
            return new FamilyAdvice(family.Key, things, apart, not, Items("also_look_for").Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()!).ToList(),
                Text(root, "by_place"), Text(root, "summary"), model, DateTimeOffset.UtcNow)
                {
                    Changes = Items("changes").Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()!).Where(x => x.Length > 0).ToList(),
                    Relations = Items("relations").Select(x => (From: x.TryGetProperty("from", out var fr) ? Name(fr) : null, x)).Where(r => r.From is not null)
                        .Select(r => (r.From, r.x, To: r.x.TryGetProperty("to", out var to) ? Name(to) : null))
                        // the names as written: a name of the family by its own text, a body outside it by the name the helper gave
                        .Select(r => new FamilyRelation(r.From!, FamilyRelation.Kinds.Any(k => k.Kind == Text(r.x, "kind")) ? Text(r.x, "kind") : "other",
                            r.To, r.To is not null ? family.Names.First(n => n.Folded == r.To).Raw : Text(r.x, "to_label"), Text(r.x, "when"), Text(r.x, "reason"), model)
                            { FromLabel = family.Names.First(n => n.Folded == r.From).Raw, InWords = Text(r.x, "in_words") })
                        .Where(r => r.ToLabel.Length > 0 || r.To is not null).Where(r => r.To != r.From).DistinctBy(r => r.Same).ToList(),
                    Records = Items("records_to_check").Select(x => (Name: x.TryGetProperty("name", out var n) ? Name(n) : null, x)).Where(r => r.Name is not null)
                        .Select(r => new AdvisedRecords(r.Name!, Text(r.x, "place"), Text(r.x, "probably"), Text(r.x, "reason"))).ToList(),
                };
        }
        catch (JsonException e)
        {
            return new FamilyAdvice(family.Key, [], [], [], [], "", "", model, DateTimeOffset.UtcNow, "The answer could not be read: " + e.Message);
        }
    }

    private static Dictionary<string, JsonElement> Schema()
    {
        static object Single(string reason) => new
        {
            type = "object", additionalProperties = false, required = new[] { "name", "reason" },
            properties = new { name = new { type = "integer" }, reason = new { type = "string", description = reason } },
        };
        var schema = new
        {
            type = "object", additionalProperties = false,
            required = new[] { "summary", "things", "apart", "not_of_family", "also_look_for", "by_place", "changes", "records_to_check", "relations" },
            properties = new
            {
                summary = new { type = "string", description = "Two or three sentences: what this family is and the main distinctions in it." },
                things = new
                {
                    type = "array", description = "Each a body written two or more ways among the names.",
                    items = new
                    {
                        type = "object", additionalProperties = false, required = new[] { "label", "names", "reason" },
                        properties = new { label = new { type = "string", description = "The body's usual name." }, names = new { type = "array", items = new { type = "integer" } }, reason = new { type = "string" } },
                    },
                },
                apart = new { type = "array", description = "Names of the family that are a thing of their own.", items = Single("What it is, briefly, and what it must not be taken for.") },
                not_of_family = new { type = "array", description = "Names that only happen to hold the word.", items = Single("Why it does not belong.") },
                also_look_for = new { type = "array", description = "Other forms these bodies are written in that are not among the names: abbreviations, earlier or later names.", items = new { type = "string" } },
                relations = new
                {
                    type = "array",
                    description = "How the bodies are connected: one entry for each connection between two bodies. Empty when you know of none.",
                    items = new
                    {
                        type = "object", additionalProperties = false, required = new[] { "from", "kind", "to", "to_label", "when", "reason", "in_words" },
                        properties = new
                        {
                            from = new { type = "integer", description = "The number of a name of the body the relation starts from." },
                            kind = new { type = "string", @enum = FamilyRelation.Kinds.Select(k => k.Kind).ToArray() },
                            to = new { type = new[] { "integer", "null" }, description = "The number of a name of the other body, or null when it is not among the names." },
                            to_label = new { type = "string", description = "The other body's usual name." },
                            when = new { type = "string", description = "The year or years, with 'about' or 'uncertain' where not known exactly; empty when unknown." },
                            reason = new { type = "string", description = "What you know of it, briefly, and whether it rests on general knowledge." },
                            in_words = new { type = "string", description = "The connection as one plain sentence of fact naming both bodies, as a reference work would put it and as it could be printed on a public page about either: \"Christie & Ansell became Christie, Manson & Woods in 1859.\" Nothing of the list, the numbers or your reasoning; no hedging beyond 'about' on a date." },
                        },
                    },
                },
                records_to_check = new
                {
                    type = "array",
                    description = "Each finding about SOME of the records of one name, told by their place of publication: records that probably mean a different body from the rest of that name's records, or that need checking. One entry for each name and place. These are shown later to whoever decides that name, so each must stand on its own. Empty when there are none.",
                    items = new
                    {
                        type = "object", additionalProperties = false, required = new[] { "name", "place", "probably", "reason" },
                        properties = new
                        {
                            name = new { type = "integer" },
                            place = new { type = "string", description = "The place exactly as it is written in the list for that name." },
                            probably = new { type = "string", description = "The body those records probably mean, by its usual name." },
                            reason = new { type = "string" },
                        },
                    },
                },
                changes = new { type = "array", description = "Only when you were given another model's answer to check: each point where your answer differs from it, with the reason. Empty otherwise, or when you agree throughout.", items = new { type = "string" } },
                by_place = new { type = "string", description = "If one name means different bodies according to where a record was published (an auction house's branches), say which name and which places mean which body; otherwise an empty string." },
            },
        };
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(schema));
        return doc.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.Clone());
    }
}
