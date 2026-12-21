using LinkedArtNet.Alignment.Store;

namespace LinkedArtNet.Alignment.Reconciliation;

/// <summary>One value that names several bodies: as written, how it is decided today, and the members it would have.</summary>
/// <param name="CutAtAnd">True when a side was cut at "and": proposed only because every piece is a value of the field in its own right, and kept as a stated value when applied.</param>
/// <param name="Known">For each member: "aligned" (a value of the field decided onto an entity that has an authority), "known" (a value of the field), or "new".</param>
public sealed record JoinedName(SourceString String, int Records, string? Method, IReadOnlyList<string> Members, IReadOnlyList<string> Known, bool CutAtAnd);

public sealed record JoinedNamesReport(string Context, int Read, IReadOnlyList<JoinedName> Names, bool RuleSaved)
{
    public IEnumerable<string> Summary()
    {
        yield return $"{Context}: {Read:N0} values read; {Names.Count:N0} name several bodies by a joining phrase or \"for X by Y\" ({Names.Sum(n => n.Records):N0} records){(RuleSaved ? "" : "; the project's rules do not cut them yet")}.";
        foreach (var g in Names.GroupBy(n => n.Members.Count).OrderBy(g => g.Key)) yield return $"  {g.Count(),6:N0}  into {g.Key} bodies";
        yield return $"  {Names.Count(n => n.CutAtAnd),6:N0}  with a side cut at \"and\" (every piece a value of the field in its own right)";
        yield return $"  {Names.Count(n => n.Known.All(k => k == "aligned")),6:N0}  every body aligned to an authority already";
        yield return $"  {Names.Count(n => n.Known.All(k => k != "new") && n.Known.Any(k => k != "aligned")),6:N0}  every body a value of the field already";
        yield return $"  {Names.Count(n => n.Known.Any(k => k == "new") && n.Known.Any(k => k != "new")),6:N0}  some bodies not seen before";
        yield return $"  {Names.Count(n => n.Known.All(k => k == "new")),6:N0}  no body seen before";
        yield return $"  {Names.SelectMany(n => n.Members.Zip(n.Known).Where(m => m.Second == "new").Select(m => StringKey.Normalise(m.First))).Distinct(StringComparer.Ordinal).Count(),6:N0}  distinct names not seen before";
        foreach (var g in Names.GroupBy(n => n.Method ?? "(undecided)").OrderByDescending(g => g.Count())) yield return $"  {g.Count(),6:N0}  decided today as: {g.Key}";
    }

    /// <summary>The list for a person to read: one value a line, tab-separated.</summary>
    public IEnumerable<string> Lines()
    {
        yield return "records\tas written\tdecided today as\tcut at \"and\"\tthe bodies it would name (aligned / known / new)";
        foreach (var n in Names.OrderByDescending(n => n.Records).ThenBy(n => n.String.Raw, StringComparer.OrdinalIgnoreCase))
            yield return $"{n.Records}\t{n.String.Raw.Replace('\t', ' ')}\t{n.Method}\t{(n.CutAtAnd ? "yes" : "")}\t{string.Join(" | ", n.Members.Zip(n.Known).Select(m => $"{m.First} ({m.Second})"))}";
    }
}

/// <summary>
/// The values of a list field that name several bodies in a phrase ("X in association with Y", "Published for X by Y"), which a
/// separator alone leaves as one body of the project's own (the owner, 2026-12-21: modelled so that gathering by a publisher still
/// reaches them). The dry run reads every value and says what each would become, writing nothing. Applying saves the rule on the
/// field (the project's joining phrases cut a list; "for X by Y" does), keeps each cut at "and" as a stated value, and decides the
/// values afresh in one run, which <c>undo-run</c> takes back.
/// "and" is the trap ("Irish Museum of Modern Art and Tate Gallery St Ives" is two, "Thames and Hudson" one): a side is cut there
/// only where every piece is a value of the field in its own right, and each such cut is written down, never made by rule alone.
/// </summary>
public sealed class JoinedNames(IAlignmentStore store)
{
    private static readonly System.Text.RegularExpressions.Regex And = new(@",?\s+(?:and|&)\s+", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant);
    private static readonly System.Text.RegularExpressions.Regex ListAnd = new(@"\s*,\s*(?=.*\s(?:and|&)\s)|,?\s+(?:and|&)\s+", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    /// <summary>The rule the field would have: its own, with the joining phrases and "for X by Y" on.</summary>
    public static PartsRule Proposed(ProjectManifest manifest, string context)
    {
        var now = manifest.Contexts.TryGetValue(context, out var c) && c.Parts is { Shape: PartsShape.List } p ? p : new PartsRuleJson(PartsShape.List, ";");
        return (now with { Joined = true, ForBy = true }).ToRule(manifest.Joiners);
    }

    /// <summary>A side cut at "and" (and, in a list that ends with "and", at its commas) where every piece is known; else the side whole.</summary>
    public static IReadOnlyList<string> CutAtAnd(string side, Func<string, bool> known)
    {
        if (known(side)) return [side];
        foreach (var pattern in new[] { And, ListAnd })
        {
            var pieces = pattern.Split(side).Select(p => p.Trim(' ', ',', ';', ':', '.')).Select(p => p.StartsWith("the ", StringComparison.Ordinal) ? p[4..] : p).Where(p => p.Length > 0).ToList();
            if (pieces.Count > 1 && pieces.All(known)) return pieces;
        }
        return [side];
    }

    /// <summary>What a person is first offered when they say a value names several: the rule's cut, else a cut at "and"; the value alone when neither cuts it.</summary>
    public static IReadOnlyList<string> Suggested(string raw, PartsRule rule) =>
        rule.Pieces(raw) is { Count: >= 2 } pieces ? pieces : CutAtAnd(raw.Trim(), n => !string.Equals(n, raw.Trim(), StringComparison.Ordinal));

    public async Task<JoinedNamesReport> DryRunAsync(string dataset, string context, ProjectManifest manifest, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        var rule = Proposed(manifest, context);
        var saved = manifest.Contexts.TryGetValue(context, out var c) && c.Parts is { Joined: true };
        var strings = new List<SourceString>();
        foreach (var ((ctx, _), id) in await store.StringKeysAsync(dataset, ct))
            if (string.Equals(ctx, context, StringComparison.OrdinalIgnoreCase) && await store.GetSourceStringAsync(id, ct) is { } s) strings.Add(s);
        progress?.Report($"{strings.Count:N0} values of {context} read");
        // a value of the field in its own right: one the rule does not cut
        var own = new Dictionary<string, long>(StringComparer.Ordinal);
        foreach (var s in strings.Where(s => rule.Pieces(s.Raw).Count < 2)) { own.TryAdd(Key(s.Raw), s.Id); }
        bool Known(string name) => own.ContainsKey(Key(name));
        var aligned = new Dictionary<long, bool>();
        async Task<string> StateAsync(string name)
        {
            if (!own.TryGetValue(Key(name), out var id)) return "new";
            if (!aligned.TryGetValue(id, out var yes))
                aligned[id] = yes = await store.DecisionForAsync(id, ct) is { EntityId: { } entity } && (await store.GetEntityAsync(entity, ct))?.Equivalents.Count > 0;
            return yes ? "aligned" : "known";
        }
        var names = new List<JoinedName>();
        foreach (var s in strings)
        {
            var sides = rule.Pieces(s.Raw);
            // only what the phrases cut: a list its separator alone makes is no concern of this pass
            if (sides.Count < 2 || sides.Count == s.Raw.Split(rule.Separator, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Length) continue;
            // what a person stated stands as it is; else each side is offered a cut at "and"
            var stated = rule.Stated?.ContainsKey(s.Raw.Trim()) == true;
            var members = stated ? sides : [.. sides.SelectMany(side => CutAtAnd(side, Known))];
            var states = new List<string>();
            foreach (var m in members) states.Add(await StateAsync(m));
            names.Add(new JoinedName(s, await store.RecordCountAsync(s.Id, ct), (await store.DecisionForAsync(s.Id, ct))?.Method, members, states, !stated && members.Count > sides.Count));
        }
        return new JoinedNamesReport(context, strings.Count, names, saved);

        static string Key(string name) => StringKey.Normalise(name.StartsWith("the ", StringComparison.OrdinalIgnoreCase) ? name[4..] : name);
    }

    /// <summary>The project's rules with the rule on the field and every cut at "and" of the dry run stated.</summary>
    public static ProjectManifest WithRule(ProjectManifest manifest, string context, JoinedNamesReport dryRun)
    {
        var field = manifest.Contexts[context];
        var parts = field.Parts ?? new PartsRuleJson(PartsShape.List, ";");
        var stated = new Dictionary<string, List<string>>(parts.Stated ?? [], StringComparer.Ordinal);
        foreach (var n in dryRun.Names.Where(n => n.CutAtAnd)) stated[n.String.Raw.Trim()] = [.. n.Members];
        var contexts = new Dictionary<string, ContextRuleJson>(manifest.Contexts, StringComparer.OrdinalIgnoreCase) { [context] = field with { Parts = parts with { Joined = true, ForBy = true, Stated = stated.Count > 0 ? stated : null } } };
        return manifest with { Contexts = contexts };
    }
}
