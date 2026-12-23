using System.Text.Json;
using System.Text.RegularExpressions;
using LinkedArtNet.Alignment.Store;

namespace LinkedArtNet.Alignment.Reconciliation;

/// <summary>What the publishers' rules find for one waiting name: the one body among its candidates, and the rule that would decide it or why it is left.</summary>
/// <param name="Method">The rule that would decide (<see cref="PublisherRule.PlaceMethod"/> or <see cref="PublisherRule.BodyMethod"/>); null where the name is left.</param>
/// <param name="Left">Why it is left to a person, where it is.</param>
/// <param name="Reason">What a person is told of the decision, in a sentence.</param>
/// <param name="Records">How many records the name is in.</param>
/// <param name="Places">The places of its records, each with its count of records.</param>
/// <param name="Applied">Whether it was decided, when the rules were applied.</param>
public sealed record PublisherRuleOutcome(SourceString String, string? BodyUri, string? BodyLabel, string? Method, string? Left, string? Reason, int Records,
    IReadOnlyList<(string Place, int Records)> Places, bool Applied = false);

/// <summary>
/// TWO RULES FOR A PUBLISHER THAT WAITS (the owner's word, 2026-12-23, after the second usability run asked "why couldn't the bench":
/// a firm's name waits at the desk beside people of the name, or with one body that is plainly it). They read the candidates a waiting
/// name already has (the ones kept on its decision) and decide only where EXACTLY ONE of them, from the authority sources, is a body:
///   A, <see cref="PlaceMethod"/>: no person is among the candidates, and the body's heading NAMES THE PLACE of at least half of the
///      name's records ("Portal Gallery (London, England)", records published at London). Read 2026-12-23 on a catalogue of art
///      books: of 40 it would decide, none plainly wrong and one arguable; without the place, about 4 in 22 were wrong.
///   B, <see cref="BodyMethod"/>: people are among the candidates; the name is of TWO WORDS OR MORE and begins with no personal title;
///      and the body's heading is written as a firm's (<see cref="FirmForm"/>), not as a person's inverted name, a family or another
///      kind of thing. Read the same day before the limit of two words: of 40, 4 wrong and about 5 that could not be told, nearly all
///      of them names of one word ("Macdonald" given a family, "Spire" another company), which the limit leaves to the desk.
/// Everything else is left exactly as it was: several bodies, a name of one word beside people, a candidate level with the first that
/// the decision did not keep, a name a person set aside or decided record by record. Nothing is changed unless <c>apply</c> is true,
/// and what the rules decided is taken back whole (<see cref="TakeBackAsync"/>): each name then stands as it stood before.
/// The owner the same evening: no further tuning by counts. These are the rules as first proposed, once.
/// </summary>
public sealed class PublisherRule(IAlignmentStore store, Reconciler reconciler, ProjectManifest manifest)
{
    /// <summary>The method of a name decided on its only body because the heading names the place its records were published at.</summary>
    public const string PlaceMethod = "publisher-place";
    /// <summary>The method of a name decided on its only body, a firm, ahead of people of the name.</summary>
    public const string BodyMethod = "publisher-body";

    private static readonly Regex Title = new(@"^(mr|mrs|miss|ms|dr|sir|lord|lady|rev|messrs)\b\.?", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex FirmQualifier = new(@"\((Firm|Gallery|Publisher|Organi[sz]ation|Museum|Society)", RegexOptions.CultureInvariant);
    private static readonly Regex FirmWord = new(
        @"\b(Ltd|Limited|Inc|Co|Company|Sons?|Bros|Brothers|Gallery|Galleries|Press|Verlag|Editions?|Publishers?|Publishing|Books|Museum|Society|Institute|Council|Foundation|Trust|University|Library|Association|Club)\b",
        RegexOptions.CultureInvariant);
    private static readonly Regex OtherKind = new(@"\((Musical group|Schooner|Brig|Ship)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex Inverted = new(@"^[^,(]+, \p{Lu}", RegexOptions.CultureInvariant);

    /// <summary>Whether the name begins with a personal title ("Mr Wright", "Messrs Dowell"): a seller, a person, not a firm's imprint.</summary>
    public static bool HasPersonalTitle(string name) => Title.IsMatch(name.Trim());

    /// <summary>How many words the name is of.</summary>
    public static int Words(string name) => name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;

    /// <summary>
    /// Whether a heading is written as a firm's: a qualifier that says so ("(Firm)"), a word of a firm (Ltd, Sons, Press, Gallery),
    /// an ampersand, or simply not a person's inverted name ("Taylor, John"). A family ("Macdonald family") and a thing of another
    /// kind that a source also classes as a body ("(Musical group)", "(Schooner)", "(Brig)", "(Ship)") are not.
    /// </summary>
    public static bool FirmForm(string? heading)
    {
        if (string.IsNullOrWhiteSpace(heading)) return false;
        var label = heading.Trim();
        if (label.EndsWith("family", StringComparison.OrdinalIgnoreCase) || OtherKind.IsMatch(label)) return false;
        if (FirmQualifier.IsMatch(label) || FirmWord.IsMatch(label) || label.Contains('&')) return true;
        return !Inverted.IsMatch(label);
    }

    private static string Plain(string s) => Regex.Replace(Regex.Replace(s.ToLowerInvariant(), @"[^\p{L}\p{Nd} ]", " "), @"\s+", " ").Trim();

    /// <summary>Whether a heading names a place as whole words: "London" in "Portal Gallery (London, England)". A place of fewer than four letters names nothing.</summary>
    public static bool HeadingNames(string? heading, string place)
    {
        var p = Plain(place);
        return p.Length >= 4 && (" " + Plain(heading ?? "") + " ").Contains(" " + p + " ", StringComparison.Ordinal);
    }

    /// <summary>The places a record's place field gives, one for each value and each part of a value that lists several ("London; New York").</summary>
    private static IEnumerable<string> PlacesOf(StringExample record, string placeField)
    {
        if (record.RecordJson is null) yield break;
        using var doc = JsonDocument.Parse(record.RecordJson);
        if (doc.RootElement.ValueKind != JsonValueKind.Object || !doc.RootElement.TryGetProperty(placeField, out var values) || values.ValueKind != JsonValueKind.Array) yield break;
        foreach (var v in values.EnumerateArray())
        {
            if (v.ValueKind != JsonValueKind.String || v.GetString() is not { Length: > 0 } text) continue;
            yield return text;
            if (text.Contains(';') || text.Contains('/')) foreach (var part in text.Split([';', '/'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)) yield return part;
        }
    }

    /// <summary>The field that says where a record was published, for a field of publishers: the one the manifest groups it by.</summary>
    public string PlaceField(string context) => manifest.GroupBy(context);

    /// <summary>What the rules find for one name that waits; null where its candidates do not hold exactly one body.</summary>
    public async Task<PublisherRuleOutcome?> JudgeAsync(DecidedString item, CancellationToken ct = default)
    {
        var s = item.String;
        if (item.Decision.Method != DecisionMethod.Queued) return null;
        var evidence = ReviewService.ParseEvidence(item.Decision.EvidenceJson);
        // a group is one thing in one or several sources; what it is, is what its first record's source says. The project's own
        // entities (placeholders of earlier names) are no candidate from an authority and are not counted.
        var bodies = new List<EvidenceMember>(); var persons = 0;
        foreach (var g in evidence.Groups)
        {
            if (g.Members is not [{ } first, ..] || first.IsStore || first.Source == "store") continue;
            var type = (await store.GetAuthorityAsync(first.Uri, ct))?.Type;
            if (string.Equals(type, nameof(EntityClass.Group), StringComparison.OrdinalIgnoreCase)) bodies.Add(first);
            else if (string.Equals(type, nameof(EntityClass.Person), StringComparison.OrdinalIgnoreCase)) persons++;
        }
        if (bodies.Count != 1) return null;
        var body = bodies[0];
        var examples = (await store.ExamplesForAsync(s.Id, 5000, ct)).Where(x => x.StringId == s.Id).ToList();
        var byRecord = examples.GroupBy(x => (x.Source, x.RecordId)).ToList();
        var placeField = PlaceField(s.Context);
        var places = byRecord.SelectMany(r => PlacesOf(r.First(), placeField).Where(p => !p.Contains(';') && !p.Contains('/')).Distinct(StringComparer.OrdinalIgnoreCase))
            .GroupBy(p => p, StringComparer.OrdinalIgnoreCase).Select(g => (Place: g.Key, Records: g.Count())).OrderByDescending(x => x.Records).ThenBy(x => x.Place, StringComparer.Ordinal).ToList();
        PublisherRuleOutcome Leave(string why) => new(s, body.Uri, body.Label, null, why, null, byRecord.Count, places);
        if (evidence.Hidden > 0) return Leave("candidates level with the first were not kept: it cannot be said that there is one body");
        if (body.SetAside == true || body.Veto == true) return Leave("the body was ruled out or set aside");
        if (await store.SkippedAtAsync(s.Id, ct) is not null) return Leave("a person set the name aside");
        if ((await store.RecordDecisionsForStringAsync(s.Id, ct)).Count > 0) return Leave("its records are decided one by one already");
        if (persons == 0)
        {
            // A: the heading names the place of at least half of the name's records
            string? named = null; var agree = 0;
            foreach (var r in byRecord)
                if (PlacesOf(r.First(), placeField).FirstOrDefault(p => HeadingNames(body.Label, p)) is { } p) { agree++; named ??= p; }
            if (agree == 0 || agree * 2 < byRecord.Count) return Leave("the body's heading does not name the place of half its records");
            var commonest = places.Where(p => HeadingNames(body.Label, p.Place)).Select(p => p.Place).FirstOrDefault() ?? named!;
            return new(s, body.Uri, body.Label, PlaceMethod, null,
                $"the only body of the name, and its heading names {commonest}, where {agree:N0} of its {byRecord.Count:N0} record{(byRecord.Count == 1 ? "" : "s")} {(agree == 1 ? "was" : "were")} published", byRecord.Count, places);
        }
        // B: the one body ahead of the people of the name
        if (Words(s.Raw) < 2) return Leave("a name of one word beside people of the name");
        if (HasPersonalTitle(s.Raw)) return Leave("the name begins with a personal title");
        if (!FirmForm(body.Label)) return Leave("the body's heading is not written as a firm's");
        return new(s, body.Uri, body.Label, BodyMethod, null,
            $"the only body of the name, written as a firm, ahead of {persons:N0} {(persons == 1 ? "person" : "people")} of the name: a publisher's field names the firm", byRecord.Count, places);
    }

    /// <summary>The rules over a field's names that wait. With <paramref name="apply"/> they decide; without, they only say, and nothing is written.</summary>
    public async Task<IReadOnlyList<PublisherRuleOutcome>> RunAsync(string dataset, string context, bool apply, Action<long>? progress = null, CancellationToken ct = default)
    {
        var outcomes = new List<PublisherRuleOutcome>();
        long after = 0, seen = 0;
        while (true)
        {
            var page = await store.DecidedStringsAsync(dataset, DecisionMethod.Queued, context, after, 500, ct: ct, withoutEntity: true);
            if (page.Count == 0) break;
            foreach (var item in page)
            {
                after = item.String.Id;
                progress?.Invoke(++seen);
                if (await JudgeAsync(item, ct) is not { } found) continue;
                outcomes.Add(apply && found.Method is not null ? await ApplyAsync(dataset, item, found, ct) : found);
            }
        }
        return outcomes;
    }

    /// <summary>
    /// Takes back what the rules decided in the project, or one of the two rules' decisions: each name stands as it stood before
    /// (waiting, with its candidates). What a person has decided since is no longer the rule's and is not touched.
    /// </summary>
    public async Task<int> TakeBackAsync(string dataset, string? method = null, CancellationToken ct = default)
    {
        var taken = 0;
        foreach (var m in new[] { PlaceMethod, BodyMethod }.Where(m => method is null || m == method))
            foreach (var d in await store.DecidedByMethodAsync(dataset, m, null, ct))
                if (d.RecordDecisionId is null && await store.DecisionForAsync(d.StringId, ct) is { } now && now.Method == m && await store.RevertDecisionAsync(d.StringId, ct) is not null) taken++;
        return taken;
    }

    private async Task<PublisherRuleOutcome> ApplyAsync(string dataset, DecidedString item, PublisherRuleOutcome found, CancellationToken ct)
    {
        var reading = reconciler.Read(item.String);
        var entity = await reconciler.EntityForUriAsync(dataset, found.BodyUri!, reading, null, ct);
        var said = new
        {
            rule = found.Method, body = found.BodyUri, bodyLabel = found.BodyLabel, entity = entity.Id, reason = found.Reason, records = found.Records,
            places = found.Places.Take(8).Select(p => new { p.Place, p.Records }),
        };
        await store.DecideAsync(item.String.Id, entity.Id, found.Method!, Reconciler.Evidence(found.Method!, reading, [], said), ct: ct);
        return found with { Applied = true };
    }
}
