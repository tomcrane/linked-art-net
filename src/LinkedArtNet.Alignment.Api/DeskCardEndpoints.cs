using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using LinkedArtNet.Alignment.Authorities;
using LinkedArtNet.Alignment.Jobs;
using LinkedArtNet.Alignment.Reconciliation;
using LinkedArtNet.Alignment.Store;
using Wire = LinkedArtNet.Alignment.Client;

namespace LinkedArtNet.Alignment.Api;

/// <summary>What was asked of the desk: which card, and what is to be looked at with it.</summary>
public sealed record CardAsked(string Method, string? Context, long After, long? Id, string? Q, string? Kind, string? Just, bool Look, bool Stored, string[]? Targets, string? Survivor, string? By, bool AllRecords = false);

/// <summary>
/// THE DESK'S CARD (the API split, piece 3, 2026-12-11): one string as the review desk shows it, with everything the desk
/// knows that bears on deciding it. The whole of what the workbench's Review page read from the store, moved here; what
/// needed the library to work out (what a record says, where it is, what its heading was made from, the signs of a reprint,
/// who holds what) is worked out before the card is sent.
/// </summary>
public sealed class DeskCardBuilder(ProjectContext p, IAlignmentStore store, FamilyAdvisor advisor, CardAsked asked, bool mayFetch, CancellationToken ct, DeskAdvisor? deskAdvisor = null, bool mayAsk = false)
{
    private const int ShareMost = 40, ShareFound = 6, AutoFetchMost = 6;
    private static readonly TimeSpan AutoFetchBudget = TimeSpan.FromSeconds(4);
    private static readonly string[] Kinds = [nameof(EntityClass.Person), nameof(EntityClass.Group), nameof(EntityClass.Place), nameof(EntityClass.Type)];
    private static readonly HashSet<string> NotASurname = new(StringComparer.OrdinalIgnoreCase) { "mr", "mrs", "messrs", "mm", "and", "son", "sons", "co", "company", "the", "auctioneer", "auctioneers" };
    private static readonly Regex ReprintWords = new(
        @"\b(reprint(ed)?|facsimile|reissued?|new edition|revised edition|enlarged edition|(2nd|3rd|[4-9]th|second|third|fourth|fifth|sixth) ed(ition|n)?\b\.?)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private string Dataset => p.Project.Dataset;
    private string? Q = asked.Q;
    private string? Kind = asked.Kind;
    private string? said;
    private ReviewItem? Item;
    private IReadOnlyList<SaidOfName> HelperSaid = [];
    private IReadOnlyList<WorkSays> WorksSay = [];
    private (int Asked, int Records) WorksAsked;
    private Entity? JustEntity;
    private (string Uri, bool Known)? Pasted;
    private bool Searched;
    private IReadOnlyList<Entity> EntityMatches = [];
    private IReadOnlyList<AuthorityRecord> IndexMatches = [];
    private readonly Dictionary<string, (string? Placement, int Strings)> MatchClues = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> MatchSays = new(StringComparer.Ordinal);
    private IReadOnlyList<LongerForm> LongerForms = [];
    private IReadOnlyList<AuthorityRecord> FullerNames = [];
    private IReadOnlyDictionary<string, Standing> StandingOn = new Dictionary<string, Standing>();
    private readonly Dictionary<string, (string Id, string? Label)> CandidateEntity = new(StringComparer.Ordinal);
    private string? NearName;
    private string? ByInitials;
    // what the card's search says of a found person beside the string's dated records, and the project's entity that holds a found record
    private readonly Dictionary<string, (string Says, bool? Could)> FoundAtRecords = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Entity> FoundHeldBy = new(StringComparer.Ordinal);
    private TogetherPlan? Plan;
    private string? planRefused;
    private IReadOnlyList<CheckHit> OnChecks = [];
    // what the checks say of the project's entities among the CANDIDATES (the owner, 2026-12-14, at an entity holding a writer on art
    // and a designer of the same name: "the top candidate groups them together so the instinct is to just accept")
    private readonly Dictionary<string, IReadOnlyList<CheckHit>> CandidateChecks = new(StringComparer.Ordinal);
    private sealed record Choice(string Target, string Label, int? Born, int? Died, bool Found = false, IReadOnlySet<string>? Cites = null)
    {
        /// <summary>Whether a person of these dates was of an age to have made something in the year: fifteen at least, and alive (95 where no death is stated).</summary>
        public bool? OfAge(int year) => Born is not { } b ? null : year >= b + NamesakePerson.YearsBefore && year <= (Died ?? b + Reconciler.MakerLifeYears);
    }
    private sealed record ShareRow(string Selector, string? Title, string? Date, int? Year, RecordDecision? Own, string? Reprint);
    private IReadOnlyList<Choice> ShareChoices = [];
    private IReadOnlyList<ShareRow> ShareRecords = [];
    private string? TwoPeople;
    private readonly Dictionary<string, string> NamesRecord = new(StringComparer.Ordinal);
    private readonly Dictionary<string, HashSet<string>> CitedTitles = new(StringComparer.Ordinal);
    private int AutoFetched;
    private IReadOnlyDictionary<string, int> EarlierCopies = new Dictionary<string, int>();
    private bool SaleCatalogues;
    // candidates whose life ended long before the string's first record, and those alive at its records' dates, in a field that names
    // who made the record (see the layout: the first stand behind the second)
    private readonly HashSet<string> LongDead = new(StringComparer.Ordinal), AliveAtRecords = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> PublishedElsewhere = new(StringComparer.Ordinal);
    private IReadOnlyList<AuthorityRecord> AuctionHouses = [];
    private IReadOnlyList<Finding> Logged = [];
    private readonly Dictionary<string, RecordDecision> RecordDecisions = new(StringComparer.Ordinal);
    private readonly List<DecidedString> Mates = [];
    private IReadOnlyList<(string Id, string Label, int Records)> NearSpellings = [];
    private IReadOnlyList<(string Name, IReadOnlyList<string> Headings)> HyphenJoins = [];
    private IReadOnlyList<string>? Members;
    private IReadOnlyList<SourceString> MembersNow = [];

    private static int? YearOf(string? date) => date is not null && Regex.Match(date, @"(1[4-9][0-9]{2}|20[0-2][0-9])") is { Success: true } m ? int.Parse(m.Value, CultureInfo.InvariantCulture) : null;

    /// <summary>Whether a record is one of ULAN's auction houses, by its own description.</summary>
    private static bool IsAuctionHouse(AuthorityRecord? r) => r is { Source: "ulan", DataJson: { } data } && data.Contains("auction", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Why a record may be a reprint or a later edition, in words for the card, or null: its edition statement or its title says so, or
    /// the catalogue has an earlier record of the same title. The author of a reprint may be long dead, and a living namesake fits its
    /// date (the owner, 2026-11-27, after "Quick, Richard").
    /// </summary>
    private string? ReprintSign(StringExample x)
    {
        // the record's own edition statement first: anything but a first edition, or a binding ("Paperback edition", "Library edition")
        if (x.NamingFields().FirstOrDefault(f => f.Name == "edition").Values?.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v)) is { } edition
            && !Regex.IsMatch(edition, @"^\s*\[?(first|1st|paperback|hardback|library|limited|deluxe|special)", RegexOptions.IgnoreCase))
            return $"its edition statement is \"{edition.Trim()}\"";
        if (x.Title is { } title && ReprintWords.Match(title) is { Success: true } m) return $"the title says \"{m.Value.Trim()}\"";
        return EarlierCopies.TryGetValue(x.Source + "|" + x.RecordId, out var year) ? $"the catalogue has a record of this title from {year}" : null;
    }

    /// <summary>
    /// On opening a queued card with several candidates: what each LoC or ULAN heading was made from is fetched unasked, a few records
    /// and a few seconds at most, once (the store keeps it). It is what tells namesakes apart (the desk run of 2026-11-25, line 6).
    /// Not while the back end is in maintenance.
    /// </summary>
    private async Task FetchSourcesAsync()
    {
        if (!mayFetch || Item is null || asked.Look || Item.Decision.Method != DecisionMethod.Queued) return;
        var live = Item.Evidence.Groups.Where(g => g.Members.Any(m => m.Veto != true)).ToList();
        if (live.Count < 2) return;
        var unpulled = live.SelectMany(g => g.Members).Where(m => !m.IsStore && m.Source is "loc" or "ulan" && SourcePull.CanPull(m.Uri)
            && Item.Records.TryGetValue(m.Uri, out var r) && SourcePull.Read(r) is null).Select(m => m.Uri).Distinct().ToList();
        if (unpulled.Count is 0 or > AutoFetchMost) return;
        using var budget = CancellationTokenSource.CreateLinkedTokenSource(ct);
        budget.CancelAfter(AutoFetchBudget);
        foreach (var uri in unpulled)
        {
            try { if ((await p.Pull.PullAsync(uri, budget.Token)).Error is null) AutoFetched++; }
            catch (Exception e) when (e is HttpRequestException or OperationCanceledException or InvalidOperationException) { break; }
        }
        ct.ThrowIfCancellationRequested();
        // the card read again with what was fetched, AS IT WAS BEING SHOWN: a card read under today's rules stays so. It used to come
        // back as it was queued, so the first opening of a card (which fetched) and the second (which had nothing to fetch) showed
        // different candidates, and the first without saying which they were (found 2026-12-11 behind a test that failed by the network)
        if (AutoFetched == 0) return;
        ReviewItem? again = null;
        if (Item.LookedAgain is not null)
        {
            try { again = await p.Desk.LookAgainAsync(Dataset, Item.String.Id); }
            catch (Exception e) when (e is not OperationCanceledException) { /* as it was queued, below */ }
        }
        if ((again ?? await p.Desk.GetAsync(Item.String.Id)) is { } read) Item = read;
    }

    /// <summary>
    /// By a candidate record: the title of a record of this string that the record's own source cites as what its heading was made from.
    /// The strongest thing a card can show for a namesake (the owner, 2026-11-27, at "Smith, Lindsay"). Not in a subject field, where a
    /// book about a person has the name in its title.
    /// </summary>
    private async Task FindNamedRecordsAsync()
    {
        if (Item is null || Item.String.Context.StartsWith("keywords", StringComparison.OrdinalIgnoreCase)) return;
        var titles = (await store.ExamplesForAsync(Item.String.Id, ShareMost + 1, ct)).Select(x => x.Title).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (titles.Count == 0) return;
        foreach (var m in Item.Evidence.Groups.SelectMany(g => g.Members).Where(m => !m.IsStore))
        {
            if (!Item.Records.TryGetValue(m.Uri, out var rec) || SourcePull.Read(rec) is not { } pulled) continue;
            var cited = pulled.Facts.Where(f => f.Key == "Found in").Select(f => f.Value).ToList();
            // a heading that stands for several people of one name cites each one's work: that it cites this record says an author of
            // the name wrote it, not that the heading is this person (seen at "Reynolds, Simon", 2026-12-13: such a heading led the card
            // under "one candidate's own source cites a record of this string", above its own warning)
            if (TitleCitation.CatchAll(cited)) continue;
            var all = titles.Where(t => cited.Any(w => TitleCitation.Cites(w, t, Item.String.Raw))).ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (all.Count == 0) continue;
            CitedTitles[m.Uri] = all;
            NamesRecord[m.Uri] = all.First().Split(" / ")[0].Trim();
        }
    }

    /// <summary>For a queued name on sale catalogues: ULAN's auction houses of the surname that are not among the card's candidates. A hint to read: nothing scores or chooses it.</summary>
    private async Task LoadAuctionHousesAsync()
    {
        if (Item is null || Item.Decision.Method != DecisionMethod.Queued) return;
        if (!(p.Reconciler.Options.Contexts.TryGetValue(Item.String.Context, out var rule) && rule.Classes.Contains(EntityClass.Group))) return;
        var media = (await store.ExamplesForAsync(Item.String.Id, ShareMost + 1, ct)).Where(x => x.StringId == Item.String.Id)
            .Select(x => string.Join(' ', x.NamingFields().Where(f => f.Name == "medium").SelectMany(f => f.Values))).ToList();
        SaleCatalogues = media.Count > 0 && media.Count(m => m.Contains("auction", StringComparison.OrdinalIgnoreCase)) * 2 > media.Count;
        if (!SaleCatalogues) return;
        var name = Item.Evidence.Reading?.Text is { Length: > 0 } read ? read : Item.String.Raw;
        var surname = name.Split([' ', ',', '&', '.'], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault(w => w.Length >= 3 && !NotASurname.Contains(w));
        if (surname is null) return;
        var onCard = Item.Evidence.Groups.SelectMany(g => g.Members).Select(m => m.Uri).ToHashSet(StringComparer.Ordinal);
        // the Provenance Index files a house under the name its catalogues gave ("Mr. Sharpe" for Charles Sharpe of Dublin)
        var keys = new[] { surname, "Mr " + surname, "Messrs " + surname, "Mr. " + surname, Item.String.Raw }.SelectMany(NameMatcher.Keys).Distinct(StringComparer.Ordinal).ToList();
        AuctionHouses = (await store.FindAuthoritiesByLabelsAsync(keys, "ulan", nameof(EntityClass.Group), 80, ct)).Where(r => IsAuctionHouse(r) && !onCard.Contains(r.Uri)).Take(8).ToList();
    }

    /// <summary>
    /// What "Give each record its own" offers (the owner, 2026-11-27, after "Adam, Robert (author)"): the candidate groups not ruled out,
    /// each once, by the project's entity that holds it or its first record; the string's records with their years; and, where the
    /// dates or the sources' citations say the string may name two people, a sentence that says so before anything is pressed.
    /// </summary>
    /// <summary>
    /// What kind of place a gazetteer's record is, in its own word made singular ("inhabited place", "unitary authority", "county"):
    /// two records of one name, one inside the other, were told apart by nothing a reader could see (the owner, 2026-12-13, at
    /// "Southampton": the town and the unitary authority around it, both TGN, both 1.00).
    /// </summary>
    private readonly Dictionary<string, string?> placeKinds = new(StringComparer.Ordinal);
    private async Task<string?> PlaceKindAsync(AuthorityRecord? r)
    {
        if (r?.DataJson is not { } data || !data.Contains("\"placeType\"", StringComparison.Ordinal)) return null;
        string? uri = null;
        try { using var doc = JsonDocument.Parse(data); if (doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("placeType", out var t) && t.ValueKind == JsonValueKind.String) uri = t.GetString(); }
        catch (JsonException) { }
        if (uri is null) return null;
        if (placeKinds.TryGetValue(uri, out var known)) return known;
        var label = uri.StartsWith("http", StringComparison.Ordinal) ? (await store.GetAuthorityAsync(uri, ct))?.Label : uri;
        if (label is not null) label = label.EndsWith("ies", StringComparison.Ordinal) ? label[..^3] + "y" : label.EndsWith('s') && !label.EndsWith("ss", StringComparison.Ordinal) ? label[..^1] : label;
        return placeKinds[uri] = label;
    }

    private async Task LoadSharesAsync()
    {
        if (Item is null || Item.Decision.Method is not (DecisionMethod.Queued or DecisionMethod.Minted or DecisionMethod.ByRecord)) return;
        var examples = await store.ExamplesForAsync(Item.String.Id, ShareMost + 1, ct);
        var records = examples.Where(x => x.StringId == Item.String.Id).DistinctBy(x => x.Source + "|" + x.RecordId).ToList();
        if (records.Count is < 2 or > ShareMost) return;
        var choices = new List<Choice>();
        foreach (var g in Item.Evidence.Groups.Take(12))
        {
            var live = g.Members.Where(m => m.Veto != true && m.SetAside != true).ToList();
            if (live.Count == 0) continue;
            var held = live.Where(m => CandidateEntity.ContainsKey(m.Uri)).Select(m => CandidateEntity[m.Uri]).DistinctBy(x => x.Id).ToList();
            // a placeholder of the string's own is no choice: it is what the string stands on until it is decided
            if (held.Count == 0 && live.All(m => m.IsStore)) continue;
            int? born = null, died = null;
            string? dated = null;
            foreach (var m in live)
            {
                Item.Records.TryGetValue(m.Uri, out var rec);
                born ??= NamesakePerson.BirthInHeading(rec?.Label ?? m.Label) ?? Reconciler.StatedBirthYear(rec?.Lifespan);
                if (died is null && rec?.Lifespan is { EndEarliest: { } e1, EndLatest: { } e2 } && (e2 - e1).TotalDays <= 800) died = e2.Year;
                if (dated is null && (rec?.Label ?? m.Label) is { } l && l.Any(char.IsDigit)) dated = l;
            }
            var first = live.FirstOrDefault(m => !m.IsStore) ?? live[0];
            Item.Records.TryGetValue(first.Uri, out var firstRec);
            var label = held.Count == 1 ? held[0].Label ?? held[0].Id : dated ?? (first.Label ?? firstRec?.Label ?? first.Uri) + (firstRec?.Lifespan?.Display is { } life ? ", " + life : "");
            // namesake places are told apart by what kind of place each is and where: six choices read "Southampton (tgn)" (the owner, 2026-12-13)
            if (held.Count != 1 && live.Select(m => Item.Records.GetValueOrDefault(m.Uri)).FirstOrDefault(r => r is not null && r.Type == "Place" && Coordinates.Parents(r) is not null) is { } placeRec)
                label += ": " + string.Join(" in ", new[] { await PlaceKindAsync(placeRec), string.Join(", ", Coordinates.Parents(placeRec)!.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0 && x != "World").Take(2)) }.Where(x => !string.IsNullOrEmpty(x)));
            var target = held.Count == 1 ? held[0].Id : first.Uri;
            var cites = live.Where(m => CitedTitles.ContainsKey(m.Uri)).SelectMany(m => CitedTitles[m.Uri]).ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (choices.All(c => c.Target != target)) choices.Add(new Choice(target, label + (held.Count == 1 ? "" : $" ({string.Join(" + ", live.Where(m => !m.IsStore).Select(m => m.Source).Distinct())})"), born, died, Cites: cites.Count > 0 ? cites : null));
        }
        // what the card's search found, the project's own entities first: the right answer is often not among the candidates (the owner,
        // 2026-11-27: Richard Quick the curator, found by search, could not be given to a record from the panel)
        if (!string.IsNullOrWhiteSpace(Q))
        {
            foreach (var e in EntityMatches.Where(e => e.Status != EntityStatus.Provisional && e.MergedInto is null).Take(ShareFound))
                if (choices.All(c => c.Target != e.Id))
                    choices.Add(new Choice(e.Id, e.Label ?? e.Id, NamesakePerson.BirthInHeading(e.Label) ?? Reconciler.StatedBirthYear(e.Lifespan), null, Found: true));
            foreach (var r in IndexMatches.Take(ShareFound))
            {
                var target = CandidateEntity.TryGetValue(r.Uri, out var holder) ? holder.Id : StandingOn.TryGetValue(r.Uri, out var st) ? st.EntityId : r.Uri;
                if (choices.Any(c => c.Target == target)) continue;
                var label = (r.Label ?? r.Uri) + (r.Label is { } l && !l.Any(char.IsDigit) && r.Lifespan?.Display is { } life ? ", " + life : "") + $" ({r.Source})";
                choices.Add(new Choice(target, label, NamesakePerson.BirthInHeading(r.Label) ?? Reconciler.StatedBirthYear(r.Lifespan),
                    r.Lifespan is { EndEarliest: { } e1, EndLatest: { } e2 } && (e2 - e1).TotalDays <= 800 ? e2.Year : null, Found: true));
            }
        }
        if (choices.Count == 0) return;
        ShareChoices = choices;
        ShareRecords = records.OrderBy(x => YearOf(x.Date) ?? int.MaxValue).ThenBy(x => x.Title, StringComparer.Ordinal)
            .Select(x => new ShareRow($"rec|{x.Source}|{x.RecordId}", x.Title, x.Date, YearOf(x.Date), RecordDecisions.GetValueOrDefault(x.Source + "|" + x.RecordId), ReprintSign(x))).ToList();
        var years = ShareRecords.Select(r => r.Year).OfType<int>().ToList();
        // two candidates each citing a different record of the string say more than any date: two people, and which record is whose
        var citing = choices.Where(c => c.Cites is { Count: > 0 }).ToList();
        if (citing.Count >= 2 && citing.Select(c => string.Join("|", c.Cites!.Order(StringComparer.OrdinalIgnoreCase))).Distinct().Count() >= 2)
            TwoPeople = $"This string may name {(citing.Count == 2 ? "two" : "several")} people: the sources of {string.Join(" and ", citing.Take(3).Select(c => c.Label))} each cite a different record of it. Under each record below is the one whose source cites it.";
        // by dates, only of the choice that leads the card: any namesake born between the string's records "was of an age for some and
        // not others", and the alarm was raised of an unlikely one four times in four (the second usability run, 2026-12-13)
        foreach (var c in choices.Take(1).Where(c => c.Born is not null && !c.Found))
        {
            if (TwoPeople is not null) break;
            var could = years.Where(y => c.OfAge(y) == true).Distinct().Order().ToList();
            var tooYoung = years.Where(y => y < c.Born + NamesakePerson.YearsBefore).Distinct().Order().ToList();
            if (could.Count == 0 || tooYoung.Count == 0) continue;
            TwoPeople = $"This string may name two people. {c.Label}, born {c.Born}, was of an age for the record{(could.Count == 1 ? "" : "s")} of {string.Join(", ", could)} and not for {(tooYoung.Count == 1 ? "that" : "those")} of {string.Join(", ", tooYoung)}.";
            break;
        }
    }

    /// <summary>A stage of the card's making, timed where one is being kept.</summary>
    private Action<string> lap = _ => { };

    private async Task SearchAsync()
    {
        if (Item is null) return;
        // a card with no candidate at all is searched for the reviewer under the string's name (the owner, 2026-11-14): the rules look
        // only among the kinds the field allows; the search looks at every entity of the project and every index
        if (string.IsNullOrWhiteSpace(Q) && Item.Evidence.Groups.Count == 0)
        {
            Q = Item.Evidence.Reading?.Text is { Length: > 0 } name ? name : Item.String.Raw;
            Searched = true;
            // not for a letter or two: "S" in a place of publication brought forty things of no use (seen as a user, 2026-11-20)
            if (Q.Trim().Length < 3) { Q = null; Searched = false; }
        }
        if (string.IsNullOrWhiteSpace(Q)) return;
        // the string's own kind first: a search for a place named "Heaton" opened with five people of that name (seen as a user, 2026-11-19)
        var kind = p.Reconciler.Read(Item.String).Classes is [var first, ..] ? first : (EntityClass?)null;
        var only = Kinds.FirstOrDefault(k => string.Equals(k, Kind, StringComparison.OrdinalIgnoreCase));
        Kind = only;
        // an identifier's address pasted into the box is that record and nothing else (the desk run of 2026-11-25)
        if (Q.Trim() is var pasted && (pasted.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || pasted.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) && !pasted.Contains(' '))
        {
            var uri = AuthorityUris.Canonical(pasted);
            // the forms a browser's address bar gives that the store does not key by
            if (uri.EndsWith(".html", StringComparison.OrdinalIgnoreCase)) uri = uri[..^5];
            foreach (var host in new[] { "id.loc.gov/", "vocab.getty.edu/", "viaf.org/", "www.wikidata.org/" })
                if (uri.StartsWith("https://" + host, StringComparison.OrdinalIgnoreCase)) uri = "http://" + uri[8..];
            // the Library of Congress's page for the person or body itself ("real world object") is its name authority's record
            uri = uri.Replace("http://id.loc.gov/rwo/agents/", "http://id.loc.gov/authorities/names/", StringComparison.OrdinalIgnoreCase);
            uri = uri.Replace("http://www.wikidata.org/wiki/", AuthorityUris.Wikidata, StringComparison.OrdinalIgnoreCase).Replace("http://vocab.getty.edu/page/", "http://vocab.getty.edu/", StringComparison.OrdinalIgnoreCase).TrimEnd('/');
            var record = await store.GetAuthorityAsync(uri, ct);
            Pasted = (uri, record is not null);
            EntityMatches = (await store.FindEntitiesByEquivalentAsync(uri, ct)).Where(e => e.Dataset == Dataset && e.MergedInto is null && e.Id != Item.Entity?.Id).ToList();
            IndexMatches = record is null ? [] : [record];
            foreach (var e in EntityMatches) MatchClues[e.Id] = await p.Desk.ClueAsync(e, ct);
            return;
        }
        // the string's own placeholder is under "Currently" already, and "Same as" onto it would decide nothing: left out of the results
        EntityMatches = (await p.Desk.SearchEntitiesAsync(Dataset, Q)).Where(e => e.Id != Item.Entity?.Id && (only is null || e.Class.ToString() == only)).OrderByDescending(e => e.Class == kind ? 1 : 0).ToList();
        lap("the search: the project's entities");
        IndexMatches = (await p.Desk.SearchIndexesAsync(Q, null, only)).OrderByDescending(r => kind is not null && string.Equals(r.Type, kind.ToString(), StringComparison.OrdinalIgnoreCase) ? 1 : 0).ToList();
        lap("the search: the authority indexes");
        // a surname and initials ("Bryce, D."): the people of that surname whose forenames so begin, the project's own first (a
        // usability run, 2026-12-23: the right person was never offered for such a name, though four times in fifteen the project had them)
        if ((only is null || only == nameof(EntityClass.Person)) && ReviewService.SurnameAndInitials(Q) is { } named)
        {
            // those the plain search found too are said to be found by their initials all the same, and come first
            var own = (await p.Desk.EntitiesByInitialsAsync(Dataset, named.Surname, named.Initials, 20, ct)).Where(e => e.Id != Item.Entity?.Id).ToList();
            var indexed = (await p.Desk.IndexesByInitialsAsync(named.Surname, named.Initials, 36, ct)).Where(r => IndexMatches.All(x => x.Uri != r.Uri)).ToList();
            if (own.Count + indexed.Count > 0)
            {
                EntityMatches = [.. own, .. EntityMatches.Where(x => own.All(o => o.Id != x.Id))];
                IndexMatches = [.. IndexMatches, .. indexed];
                ByInitials = $"{named.Surname}, {string.Join(' ', named.Initials.Select(i => char.ToUpperInvariant(i) + "."))}";
            }
            lap("the search: a surname and initials");
        }
        // an index's record the project already holds (found by a name its source gives it and the project does not: initials of a
        // society, an earlier name) is the project's entity first: accepting the record would only find that entity again
        foreach (var r in IndexMatches.Take(20))
            if ((await store.FindEntitiesByEquivalentAsync(r.Uri, ct)).FirstOrDefault(e => e.Dataset == Dataset && e.MergedInto is null && e.Id != Item.Entity?.Id) is { } holder)
            {
                FoundHeldBy[r.Uri] = holder;
                if (EntityMatches.All(x => x.Id != holder.Id)) EntityMatches = [.. EntityMatches, holder];
            }
        lap("the search: which found records the project holds");
        foreach (var e in EntityMatches.Take(15)) MatchClues[e.Id] = await p.Desk.ClueAsync(e, ct);
        lap("the search: what tells the first fifteen apart");
        var words = Q.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        // a name and a word of where it is ("Newport Wales") finds the project's entity of the name that is there, as it finds an
        // index's record (seen as a user, 2026-11-23: the project's Newport in Wales not found, and a second made beside it)
        // a search nobody asked for (a card with nothing found, under the string's own name) tries only the last word as the telling
        // one: a publisher's line of fourteen words made thirteen searches, each with up to forty entities read (timed 2026-12-18:
        // 1 to 3 s of such a card)
        for (var k = words.Length - 1; k >= (Searched ? Math.Max(1, words.Length - 1) : 1); k--)
        {
            var telling = words[k..].Select(w => w.Trim(',', '(', ')', '.').ToLowerInvariant()).Where(w => w.Length > 0).ToList();
            var placed = new List<Entity>();
            foreach (var e in (await p.Desk.SearchEntitiesAsync(Dataset, string.Join(' ', words[..k]), 40)).Where(e => e.Id != Item.Entity?.Id && e.Status != EntityStatus.Provisional && EntityMatches.All(x => x.Id != e.Id)))
            {
                var clue = await p.Desk.ClueAsync(e, ct);
                var says = ((e.Label ?? "") + " " + (clue.Placement ?? "")).ToLowerInvariant();
                if (telling.All(says.Contains)) { placed.Add(e); MatchClues[e.Id] = clue; }
            }
            if (placed.Count > 0) { EntityMatches = placed.Concat(EntityMatches).ToList(); break; }
        }
        lap("the search: a name and a word of where it is");
        // what is exactly the words searched leads, then the string's own kind, then what a person or a source has aligned before a
        // placeholder; the rest as found (seen as a user, 2026-11-24: "Washington D.C.", "Cambridge England")
        var askedFor = NameMatcher.Keys(Q).ToHashSet(StringComparer.Ordinal);
        bool Exactly(Entity e) => e.Labels.Append(e.Label ?? "").Any(l => l.Length > 0 && NameMatcher.Keys(l).Any(askedFor.Contains));
        EntityMatches = EntityMatches.OrderBy(e => Exactly(e) ? 0 : 1).ThenBy(e => e.Class == kind ? 0 : 1).ThenBy(e => e.Status == EntityStatus.Provisional ? 1 : 0).ToList();
        foreach (var e in EntityMatches.Take(15)) if (!MatchClues.ContainsKey(e.Id)) MatchClues[e.Id] = await p.Desk.ClueAsync(e, ct);
        foreach (var e in EntityMatches.Take(15)) if (await p.Desk.SaysAsync(e, ct) is { } says) MatchSays[e.Id] = says;
        lap("the search: what the found entities say");
        await AtRecordsAsync();
        // a shorter form of the search is tried only where it still holds a word that could tell a name: "J. P. Thackwray" was
        // once shortened to "J. P.", and everything so named offered (the owner, 2026-12-23: "This might now be too broad");
        // initials before a surname are dropped first, so that the surname is what is looked for
        static bool Telling(string w) => w.Count(char.IsLetter) >= 3;
        var shorter = new List<string>();
        var lead = words.TakeWhile(w => !Telling(w)).Count();
        if (lead > 0 && lead < words.Length) shorter.Add(string.Join(' ', words[lead..]));
        for (var k = words.Length - 1; k >= 1; k--) if (words[..k].Any(Telling)) shorter.Add(string.Join(' ', words[..k]));
        foreach (var name in shorter.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (EntityMatches.Count > 0 || IndexMatches.Count > 0) break;
            IndexMatches = (await p.Desk.SearchIndexesAsync(name, null, 12)).OrderByDescending(r => kind is not null && string.Equals(r.Type, kind.ToString(), StringComparison.OrdinalIgnoreCase) ? 1 : 0).ToList();
            // the project's own entities of the shorter name too: a firm the project has under another form of its name
            EntityMatches = (await p.Desk.SearchEntitiesAsync(Dataset, name)).Where(e => e.Id != Item.Entity?.Id && (only is null || e.Class.ToString() == only)).ToList();
            foreach (var e in EntityMatches.Take(15)) MatchClues[e.Id] = await p.Desk.ClueAsync(e, ct);
            if (IndexMatches.Count + EntityMatches.Count > 0) NearName = name;
        }
    }

    /// <summary>
    /// What each person the search found was to the string's dated records, in a field that names who made or issued the record:
    /// alive and of age, dead before them, a child at them. Said beside the result, and those who could have made the records are
    /// put before those who could not: an order and a sentence, nothing chosen and nothing ruled out (a later edition is by a dead
    /// author). The years are the heading's own, read one way (<see cref="Wire.HeadingYears"/>), then the source's date field.
    /// </summary>
    private async Task AtRecordsAsync()
    {
        if (Item is null || !p.Reconciler.Options.Contexts.TryGetValue(Item.String.Context, out var rule) || !(rule.NamesMakers || rule.NamesAgents)) return;
        if (await store.RecordYearsAsync(Item.String.Id, ct) is not { } years) return;
        (string, bool?)? At(string? label, Lifespan? life)
        {
            var (born, died) = Wire.HeadingYears.Read(label);
            // a source's date field may hold the heading's one year as a birth when the heading gave it as a death: the heading is believed
            if (born is null && died is null) born = Reconciler.StatedBirthYear(life);
            if (died is null && life is { EndEarliest: { } from, EndLatest: { } to } && (to - from).TotalDays <= 800 && to.Year != born) died = to.Year;
            return Wire.HeadingYears.At(born, died, years.First, years.Last, NamesakePerson.YearsBefore);
        }
        foreach (var e in EntityMatches.Where(e => e.Class == EntityClass.Person))
            if (At(e.Label, e.Lifespan) is { } said) FoundAtRecords[e.Id] = said;
        foreach (var r in IndexMatches.Where(r => string.Equals(r.Type, nameof(EntityClass.Person), StringComparison.OrdinalIgnoreCase)))
            if (At(r.Label, r.Lifespan) is { } said) FoundAtRecords[r.Uri] = said;
        // a stable order: those who could have, then those the years say nothing of, then those who could not
        int Rank(string key) => FoundAtRecords.TryGetValue(key, out var x) ? x.Could switch { true => 0, null => 1, false => 2 } : 1;
        EntityMatches = [.. EntityMatches.OrderBy(e => Rank(e.Id))];
        IndexMatches = [.. IndexMatches.OrderBy(r => Rank(r.Uri))];
        lap("the search: who was alive at the records");
    }

    /// <summary>For a waiting card: the question's hash as the card stands, and what a helper last said of the string, if anything.</summary>
    private async Task<Wire.CardHelp?> HelpAsync()
    {
        if (deskAdvisor is null || Item is not { IsQueued: true }) return null;
        try
        {
            var question = DeskHelpEndpoints.Compose(p, Item, WorksSay);
            var said = await deskAdvisor.LatestAsync(Dataset, Item.String.Id, ct);
            return new Wire.CardHelp(deskAdvisor.HasKey, mayAsk, deskAdvisor.Model, question.Hash, said is null ? null : DeskHelpEndpoints.Of(said, question.Hash));
        }
        catch (Exception e) when (e is not OperationCanceledException) { return null; }   // help is never what stops a card
    }

    public async Task<Wire.DeskCard> BuildAsync()
    {
        var method = string.IsNullOrWhiteSpace(asked.Method) ? DecisionMethod.Queued : asked.Method;
        var context = string.IsNullOrWhiteSpace(asked.Context) ? null : asked.Context;
        var queue = await p.Desk.QueueCountsAsync(Dataset, method);
        // WHERE A CARD'S TIME GOES (the owner, 2026-12-12: a card takes 2 to 4 seconds, "what takes the time on this load?"): the stages
        // timed and sent with the card, for the page to show at its foot. A measure, read by a person; nothing depends on it
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var laps = new List<Wire.CardTiming>();
        void Lap(string stage) { laps.Add(new(stage, (int)clock.ElapsedMilliseconds)); clock.Restart(); }
        lap = Lap;
        Lap("the lists' counts");
        Item = asked.Id is { } id ? (asked.Look ? await p.Desk.LookAgainAsync(Dataset, id) : await p.Desk.GetAsync(id)) : await p.Desk.NextAsync(Dataset, method, context, asked.After);
        if (Item is not null)
        {
            try
            {
                var names = FamilyFields.Names(p.Manifest, [(Item.String.Id, Item.String.Context, Item.String.Raw, 0)]).Select(n => string.Join(' ', Families.Fold(n.Raw)));
                HelperSaid = await advisor.SaidOfAsync(Dataset, names, ct);
            }
            catch (Exception e) when (e is not OperationCanceledException) { HelperSaid = []; }   // a note is never what stops a card
        }
        Lap("the string, its decision and its stored candidates");
        // past the last of the list while strings still wait in it (the last ones skipped, or the place lost by a jump to another
        // field): the list begins again, and says so; "Nothing waiting" beside a count of 1,270 was false (the desk run of 2026-11-25)
        if (Item is null && asked.Id is null && asked.After > 0 && (Item = await p.Desk.NextAsync(Dataset, method, context, 0)) is not null)
            said = "That was the end of this list; it begins again here with what is still waiting.";
        // a waiting card is shown as the rules read the string NOW, unless the card as it was queued is asked for (the owner, 2026-12-01)
        if (Item is { Decision.Method: DecisionMethod.Queued, LookedAgain: null } waitingCard && !asked.Stored)
        {
            try { Item = await p.Desk.LookAgainAsync(Dataset, waitingCard.String.Id); }
            catch (Exception e) when (e is not OperationCanceledException) { /* the card as it was queued is shown */ }
        }
        Lap("read again under today's rules");
        if (Item is not null && Item.String.Dataset != Dataset) Item = null;
        await FetchSourcesAsync();
        Lap("records fetched from their sources");
        // what the sources' records of the work say, where they have been asked: a name's own records are the one evidence of who a
        // short or wrong form of it is
        if (Item is not null && (Item.Evidence.Reading?.Text ?? Item.String.Raw) is { } readAs && readAs.Contains(','))
        {
            var (says, askedOf, ofRecords) = await new WorkLookup(store).ForAsync(Item.String, readAs, ct);
            WorksSay = says; WorksAsked = (askedOf, ofRecords);
        }
        await FindNamedRecordsAsync();
        await LoadAuctionHousesAsync();
        Lap("what the works' records say, records naming this string, auction houses");
        if (Item is { Decision.Method: DecisionMethod.Queued } && !string.IsNullOrWhiteSpace(asked.Just) && await store.ResolveEntityAsync(asked.Just, ct) is { } just && just.Dataset == Dataset && just.Id != Item.Entity?.Id)
            JustEntity = just;
        if (Item?.Entity is { } stands) OnChecks = await CheckLists.ForAsync(p, stands.Id, ct);
        if (Item is { Decision.Method: DecisionMethod.Queued } && p.Reconciler.Options.Contexts.TryGetValue(Item.String.Context, out var fieldRule) && fieldRule.NamesMakers
            && await store.RecordYearsAsync(Item.String.Id, ct) is { } recordYears)
            foreach (var (uri, r) in Item.Records)
            {
                var born = NamesakePerson.BirthInHeading(r.Label) ?? Reconciler.StatedBirthYear(r.Lifespan);
                int? died = r.Lifespan is { EndEarliest: { } endFrom, EndLatest: { } endTo } && (endTo - endFrom).TotalDays <= 800 ? endTo.Year : null;
                if ((died ?? born + Reconciler.MakerLifeYears) is not { } ended) continue;
                if (recordYears.First - ended > Reconciler.LongDeadYears) LongDead.Add(uri);
                else if (born is { } b && b + NamesakePerson.YearsBefore <= recordYears.Last && ended >= recordYears.First) AliveAtRecords.Add(uri);
            }
        // a candidate whose heading names a country, where most of the string's records were published in another: said, not ruled
        // (a usability run, 2026-12-15: "Stationery Office", eleven of twelve records Dublin's, "would be accepted" as Great Britain's)
        if (Item is { Decision.Method: DecisionMethod.Queued or DecisionMethod.Minted } && FamilyFields.PlaceField(p.Manifest) is { } placeField && placeField != Item.String.Context
            && Item.Records.Select(r => (r.Key, r.Value.Label)).Concat(Item.Entities.Select(f => (f.Key, f.Value.Entity.Label))).Where(x => HeadingCountry.Of(x.Label) is not null).ToList() is { Count: > 0 } national
            && await store.PlacesOfRecordsAsync(Item.String.Id, placeField, ct) is { Count: > 0 } published)
            foreach (var (uri, label) in national)
                if (HeadingCountry.Caution(label, published) is { } caution) PublishedElsewhere[uri] = $"{label}: {caution}";
        if (Item is { Decision.Method: DecisionMethod.Queued })
            foreach (var candidate in Item.Entities.Values.Select(f => f.Entity.Id).Distinct(StringComparer.Ordinal).Where(x => x != Item.Entity?.Id).ToList())
                if (await CheckLists.ForAsync(p, candidate, ct) is { Count: > 0 } hits) CandidateChecks[candidate] = hits;
        if (Item is not null && Item.Decision.Method == DecisionMethod.Queued) LongerForms = await store.LongerFormsAsync(Item.String.Id, 8, ct);
        if (Item is not null && Item.Decision.Method == DecisionMethod.Queued && Item.String.Context == "publisher")
        {
            var onCard = Item.Evidence.Groups.SelectMany(g => g.Members).Select(m => m.Uri).ToHashSet(StringComparer.Ordinal);
            FullerNames = (await p.Desk.FullerNamesAsync(Item.Evidence.Reading?.Text is { Length: > 0 } read ? read : Item.String.Raw, 12, ct)).Where(r => !onCard.Contains(r.Uri)).ToList();
        }
        if (Item is not null && Item.Decision.Method == DecisionMethod.Queued)
            StandingOn = await store.StandingOnAsync(Dataset, Item.Evidence.Groups.SelectMany(g => g.Members).Where(m => !m.IsStore).Select(m => m.Uri).Concat(FullerNames.Select(r => r.Uri)).Distinct().ToList(), ct);
        Lap("checks, longer forms, fuller names, what the candidates stand on");
        if (Item is not null)
            foreach (var m in Item.Evidence.Groups.SelectMany(g => g.Members))
            {
                if (Item.Entities.TryGetValue(m.Uri, out var known)) { if (!known.IsPlaceholder) CandidateEntity[m.Uri] = (known.Entity.Id, known.Entity.Label); }
                else if (Item.Holders is { } hs && hs.TryGetValue(m.Uri, out var holder)) CandidateEntity[m.Uri] = (holder.Entity.Id, holder.Entity.Label);
                else if (StandingOn.TryGetValue(m.Uri, out var st)) CandidateEntity[m.Uri] = (st.EntityId, st.EntityLabel);
            }
        if (Item is not null)
        {
            foreach (var d in await store.RecordDecisionsForStringAsync(Item.String.Id, ct)) RecordDecisions[d.System + "|" + d.RecordId] = d;
            Logged = await store.FindingsForStringAsync(Item.String.Id, ct);
            if (Item.Decision.Method is DecisionMethod.Queued or DecisionMethod.Minted) EarlierCopies = await store.EarlierCopiesAsync(Item.String.Id, ct);
            if (p.Reconciler.Options.Contexts.TryGetValue(Item.String.Context, out var listRule) && listRule.Parts is { Shape: PartsShape.List } listParts)
            {
                if (Item.Decision.Method == DecisionMethod.List) MembersNow = await store.PartsAsync(Item.String.Id, ct);
                else Members = JoinedNames.Suggested(Item.String.Raw, listParts);
            }
            if (HeadingResplit.PartContexts(p.Reconciler.Options).Contains(Item.String.Context)) HyphenJoins = await new HeadingResplit(store).ProposedJoinsAsync(Item.String, ct);
            if (Item.Decision.Method == DecisionMethod.Queued)
            {
                Mates.AddRange(Item.Siblings.Concat(Item.Evidence.Groups.SelectMany(g => g.Members).Where(m => m.IsStore && Item.Entities.TryGetValue(m.Uri, out var f) && f.IsPlaceholder)
                    .SelectMany(m => Item.Entities[m.Uri].Strings)).Where(x => x.String.Id != Item.String.Id && x.Decision.Method == DecisionMethod.Queued).DistinctBy(x => x.String.Id).Take(12));
                var held = CandidateEntity.Values.Select(c => c.Id).ToHashSet(StringComparer.Ordinal);
                var asRead = Item.Evidence.Reading?.Text is { Length: > 0 } read2 ? read2 : Item.String.Raw;
                NearSpellings = (await p.Desk.NearSpellingsAsync(Dataset, asRead, p.Reconciler.Read(Item.String).Classes, ct)).Where(n => !held.Contains(n.Id)).ToList();
                // a name the project itself uses is no misspelling of its neighbour: "Hertford (England)", the project's own entity, was told
                // it might be Hereford, one letter away (the desk run of 2026-11-25)
                if (NearSpellings.Count > 0 && (await p.Desk.SearchEntitiesAsync(Dataset, asRead, 20)).Any(e => e.Status != EntityStatus.Provisional && e.MergedInto is null
                        && (string.Equals(e.Label, asRead, StringComparison.OrdinalIgnoreCase) || (e.Label ?? "").StartsWith(asRead + " (", StringComparison.OrdinalIgnoreCase) || (e.Label ?? "").StartsWith(asRead + ",", StringComparison.OrdinalIgnoreCase))))
                    NearSpellings = [];
            }
        }
        Lap("record decisions, findings, earlier copies, hyphens, near spellings");
        await SearchAsync();
        Lap("the search: the rest");
        // after the search, whose results are choices too
        if (Item is not null) await LoadSharesAsync();
        if (Item is not null && asked.Targets is { Length: > 0 })
        {
            try { Plan = await p.Desk.PlanTogetherAsync(Dataset, Item.String.Id, asked.Targets, asked.Survivor); }
            catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException or ArgumentException) { planRefused = e.Message; }
        }
        Lap("shares, a merge's plan");
        var records = Item is null ? null : await p.Desk.RecordsForAsync(Item.String, asked.By, p.Manifest, groups: asked.AllRecords ? 40 : 8, perGroup: asked.AllRecords ? 500 : 3, ct: ct);
        if (Item is not null) foreach (var r in Item.Records.Values) await PlaceKindAsync(r);
        var card = ToWire(queue, method, records) with { Help = await HelpAsync() };
        // what people have decided from the open list so far, for the notice over it: the measure of whether its offer is right
        if (DeskLists.All.Any(l => l.Key == method))
        {
            var (decidedFrom, onNamed) = await store.DecidedFromAsync(Dataset, method, ct);
            card = card with { Tally = new(decidedFrom, WorksNames.IsList(method) ? onNamed : null) };
        }
        Lap("the catalogue records, the card put together, the helper");
        var layout = DeskCardLayout.Of(card);
        // the sentence counts the candidates level at the top score, and in a body's field a body may be shown before them: said, so that
        // "2 candidates are level at 1.00" does not stand over a first card at 0.97 (the Opus run, 2026-12-12: 3 of 15 publisher cards)
        if (layout is not null && card.WhyItWaits is { } why && card.Item is { } shown && layout.Order.Count > 0 && layout.BodiesLead)
        {
            var firstShown = shown.Evidence.Groups[layout.Order[0]];
            if (firstShown.Score < shown.Evidence.Groups.Where(g => g.Members.Any(m => m.Veto != true && m.SetAside != true)).Max(g => g.Score) - 0.001)
                card = card with { WhyItWaits = why + $" The first shown here scores {firstShown.Score:0.00}: it is a body, and this field names bodies, where the candidates above it in score are persons." };
        }
        Lap("the layout and the map");
        return card with { Layout = layout, Timings = laps };
    }

    // AS THE WIRE HAS IT

    private Wire.StringRef Ref(SourceString s) => new(s.Id, s.Raw, s.Context, p.Manifest.FieldName(s.Context));
    private static Wire.CardEntity Of(Entity e) => new(e.Id, e.Label, EntityEndpoints.Word(e.Class), EntityEndpoints.Word(e.Status), [.. e.Equivalents.Select(q => new Wire.EntityIdentifier(q.Source, q.Uri))]);

    private static Wire.CardRecord Of(AuthorityRecord r)
    {
        string? description = null, parentString = null;
        if (r.DataJson is { } data)
        {
            try
            {
                using var doc = JsonDocument.Parse(data);
                if (doc.RootElement.ValueKind == JsonValueKind.Object)
                {
                    if (doc.RootElement.TryGetProperty("description", out var d) && d.ValueKind == JsonValueKind.String) description = d.GetString();
                    if (doc.RootElement.TryGetProperty("parentString", out var ps) && ps.ValueKind == JsonValueKind.String) parentString = ps.GetString();
                }
            }
            catch (JsonException) { }
        }
        var pulled = SourcePull.Read(r);
        return new(r.Uri, r.Source, r.Label, r.Labels, r.Type, r.Lifespan?.Display, RecordSummary.Says(r), Coordinates.Parents(r), description, parentString, IsAuctionHouse(r),
            pulled is null ? null : new(pulled.Source, pulled.At, pulled.Description, [.. pulled.Facts.Where(f => f.Key is "Found in" or "Occupation").Select(f => f.Value)],
                pulled.Picture is { } pic ? new(pic.ThumbUrl, pic.FilePage, pic.FileName, pic.Attribution) : null), Told: RecordSummary.Told(r));
    }

    private static Wire.CardRecordDecision Of(RecordDecision d) => new(d.Id, d.System + "|" + d.RecordId, d.EntityId, d.EntityLabel, d.Reviewer, d.DecidedAt);

    private Wire.CardSourceRecord Of(StringExample x) =>
        new(x.Source, p.Manifest.SystemName(x.Source), x.RecordId, p.Manifest.RecordUrl(x.Source, x.RecordId), x.Title, x.Date, x.Field, [.. x.NamingFields().Select(f => new Wire.NamedValues(f.Name, f.Values))], ReprintSign(x));

    private static bool Live(EvidenceMember m) => m.Veto != true && m.SetAside != true;

    /// <summary>
    /// A reason every live candidate shares, to be said once for the card and not on each (the assistant as a user, 2026-11-19: "Athens"
    /// said one sentence thirty times; the owner: "show what they need to see and not more"). Never the name's score, which is each one's own.
    /// </summary>
    private static List<string> SaidOfAllOf(ReviewItem item)
    {
        var reasons = item.Evidence.Groups.SelectMany(g => g.Members).Where(m => Live(m) && !string.IsNullOrWhiteSpace(m.Reason) && !m.Reason!.Contains("a placeholder awaiting review", StringComparison.Ordinal)).Select(m => System.Text.RegularExpressions.Regex.Split(m.Reason!, @"; (?![^()]*\))")).ToList(); // a "; " inside brackets is within one reason: "(11, 0 sitelinks; this one 11)" was cut at it and said as "(11, 0 sitelinks." (the Opus run, 2026-12-12)
        return reasons.Count >= 3 ? reasons[0].Where(c => !c.StartsWith("name ", StringComparison.Ordinal) && reasons.All(r => r.Contains(c))).ToList() : [];
    }

    /// <summary>
    /// Why the card waits for a person, read from its evidence (the owner, 2026-11-19: "say why card is queued"). Said of the card as
    /// it was queued and of the card as the rules read it now, when they would still leave it to a person. (It was worked out in the
    /// page until 2026-12-11, and there only for the card as queued: since a waiting card is read afresh by default, 2026-12-01, the
    /// sentence had not been shown on an ordinary waiting card at all.)
    /// </summary>
    private string? WhyItWaits(ReviewItem item, List<string> saidOfAll)
    {
        if (item.Decision.Method != DecisionMethod.Queued) return null;
        // a string today's rules would decide waits only for the next run, and the card said nothing of why (the Opus run, 2026-12-12, at "Koriyama?")
        if (item.LookedAgain is not (null or "queued")) return "the last run left it for a person, and the rules as they are now would decide it (as said above). It waits only until the next run, or until someone decides it here.";
        var ev = item.Evidence;
        var live = ev.Groups.Where(g => g.Members.Any(Live)).ToList();
        if (ev.Groups.Count == 0) return "the indexes and the project's entities offered nothing for it.";
        if (live.Count == 0) return "every candidate found was ruled out, each for the reason it gives.";
        var top = live.Max(g => g.Score);
        var level = live.Count(g => g.Score >= top - 0.001);
        var acceptAt = p.Manifest.AcceptScore;
        var common = saidOfAll.Count > 0 ? ": " + string.Join("; ", saidOfAll) + "." : null;
        // a string that says where it is does tell them apart: it is the candidates that are not known to be there (the Opus run, 2026-12-12:
        // "St. Andrew's Church (Weaverthorpe, Yorkshire, England)" was told that nothing in the string tells its candidates apart)
        if (level >= 2 && !string.IsNullOrWhiteSpace(ev.Reading?.Qualifier)
            && live.Where(g => g.Score >= top - 0.001).SelectMany(g => g.Members).Where(Live).All(m => !(m.Reason ?? "").Contains("qualifier places it", StringComparison.Ordinal)))
            return $"{level} candidates are level at {top:0.00}. The string says where it is ({ev.Reading!.Qualifier}), and none of them is known to be there: it may be none of these.";
        if (level >= 2) return $"{level} candidates are level at {top:0.00}, and nothing in the string tells them apart" + (common ?? ". The records above may.");
        if (top < acceptAt) return $"its best candidate scores {top:0.00}, under the {acceptAt:0.00} at which a rule may accept.";
        var first = live.First(g => g.Score >= top - 0.001);
        if (first.Sources.Count == 0 && first.Members.Any(m => CandidateEntity.ContainsKey(m.Uri)))
            return item.LookedAgain is null
                ? $"its top candidate at {top:0.00} was another string's placeholder when this card was written; that string has since been decided, and the entity it went to is offered below."
                : $"its top candidate at {top:0.00} is an entity of this project that carries no identifier (a local authority, or one a person made): a person says whether this string is that.";
        if (first.Sources.Count == 0) return $"its top candidate at {top:0.00} is another string's placeholder in this project, which carries no identifier: a person says whether the two strings are one thing, or which of the records below both are.";
        if (first.Sources.Count < 2) return $"its one candidate at {top:0.00} comes from a single source ({string.Join(", ", first.Sources)}). " + OneSource(first, ev.Reading);
        return "the rules did not accept its best candidate" + (common ?? ".");
    }

    /// <summary>
    /// One source carries a string only where the string's own date or place bears the record out; said by what this string has (the
    /// desk run of 2026-11-25: "Gillespie, Michael, 1929-" was told it carried no date, and "Stafford House (London)" no place).
    /// </summary>
    private static string OneSource(EvidenceGroup g, EvidenceReading? reading)
    {
        var said = string.Join("; ", g.Members.Where(Live).Select(m => m.Reason ?? ""));
        const string rule = "A rule accepts on one source only where the string's own date or place bears the record out";
        if (!string.IsNullOrWhiteSpace(reading?.Lifespan))
            return said.Contains("dates near", StringComparison.Ordinal) ? $"{rule}. The string's dates ({reading.Lifespan}) are a year or two from the record's, which is no conflict and no agreement, so a person confirms it."
                : said.Contains("dates not comparable", StringComparison.Ordinal) ? $"{rule}. The string has dates ({reading.Lifespan}) and so has the record, but of different kinds (a life against working years, or one side each), so neither bears the other out and a person confirms it."
                : said.Contains("dates agree", StringComparison.Ordinal) ? "The dates agree, which should have borne it out; the reasons kept with the candidate do not say why the run left it."
                : $"{rule}. The string has dates ({reading.Lifespan}) and the record gives none to compare them with, so a person confirms it.";
        if (!string.IsNullOrWhiteSpace(reading?.Qualifier))
            return said.Contains("qualifier places it", StringComparison.Ordinal) ? "The string's place bears it out; the reasons kept with the candidate do not say why the run left it."
                : said.Contains("qualifier not placed", StringComparison.Ordinal) ? $"{rule}. The string says where it is ({reading.Qualifier}) and the record says somewhere the two cannot be told to agree on, so a person confirms it."
                : $"{rule}. The string says where it is ({reading.Qualifier}) and the record does not say where it is, so a person confirms it.";
        return $"{rule}; this string carries neither, so a person confirms it.";
    }

    private Wire.DeskCard ToWire(IReadOnlyList<ContextMethodCount> queue, string method, StringRecords? recs)
    {
        var fields = p.Manifest.Contexts.Keys.ToDictionary(k => k, k => new Wire.FieldSaid(p.Manifest.FieldName(k), p.Manifest.FieldAbout(k)), StringComparer.Ordinal);
        var card = new Wire.DeskCard
        {
            Method = method,
            Queue = [.. queue.Select(q => new Wire.QueueCount(q.Context, q.Count))],
            Lists = [.. DeskLists.All.Select(l => new Wire.DeskList(l.Key, l.Title, DeskLists.Count(Dataset, l.Key), l.Kind))],
            KnownDiffer = KnownNames.IfKept(Dataset) is { } all ? (all.TryGetValue(KnownNames.Differ, out var differing) ? differing.Length : 0) : null,
            Said = said,
            Fields = fields,
            HomePlace = p.Manifest.HomePlace,
            AcceptScore = p.Manifest.AcceptScore,
            IdentifierBase = p.Project.IdentifierBase ?? "",
            DeskKinds = Finding.DeskKinds,
        };
        if (Item is null) return card;
        var item = Item;
        var saidOfAll = SaidOfAllOf(item);
        string? notNameReason = item.Decision.Method == DecisionMethod.NotAName && item.Evidence.Extra is { } nx && nx.ValueKind == JsonValueKind.Object && nx.TryGetProperty("reason", out var nr) ? nr.GetString() : null;
        // what each identifier held on the card is, in a phrase: its record's own words, or the record on the card that gives it
        var heldSays = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var uri in item.Entities.Values.Select(f => f.Entity).Concat(item.Entity is null ? [] : [item.Entity]).Concat(Plan?.Ours ?? []).SelectMany(e => e.Equivalents.Select(q => q.Uri)).Concat(Plan?.Identifiers ?? []).Distinct(StringComparer.Ordinal))
        {
            var says = item.Records.TryGetValue(uri, out var r) ? RecordSummary.Says(r)
                : IdentifierSets.CitedBy(uri, item.Records.Values) is { } giver ? $"given by {giver.Source}'s {giver.Uri.TrimEnd('/').Split('/').Last()}" : null;
            if (says is not null) heldSays[uri] = says;
        }
        var fieldKinds = p.Manifest.Contexts.TryGetValue(item.String.Context, out var rule) ? rule.Classes : [];
        var isNow = item.Entity?.Class ?? (fieldKinds.Count > 0 ? fieldKinds[0] : EntityClass.Group);
        var groupFields = recs is null ? [] : recs.Groups.SelectMany(g => g.First).SelectMany(x => x.NamingFields().Select(f => f.Name)).Append("medium").Append("class").Distinct().Where(f => f != recs.By).ToList();
        return card with
        {
            Item = new(Ref(item.String), new(item.Decision.Method, item.Decision.Reviewer, item.Decision.DecidedAt, notNameReason, ReviewService.MadeByRun(item.Decision)),
                new(item.Evidence.Reading is { } rd ? new(rd.Text, rd.Classes, rd.Lifespan, rd.Nationalities, rd.Roles, rd.Qualifier) : null,
                    [.. item.Evidence.Groups.Select(g => new Wire.CardGroup(g.Score, g.Sources, [.. g.Members.Select(m => new Wire.CardMember(m.Uri, m.Source, m.Label, m.Score, m.Veto, m.Reason, m.SetAside, m.IsStore))]))], item.Evidence.Hidden),
                item.Entity is null ? null : Of(item.Entity),
                [.. item.Notes.Select(n => new Wire.CardNote(n.Author, n.CreatedAt, n.Text))],
                item.Records.ToDictionary(kv => kv.Key, kv => Of(kv.Value) with { PlaceKind = PlaceKindAsync(kv.Value) is { IsCompletedSuccessfully: true } kind ? kind.Result : null }, StringComparer.Ordinal),
                item.Entities.ToDictionary(kv => kv.Key, kv => new Wire.CardEntityFacts(Of(kv.Value.Entity), kv.Value.Strings.Count,
                    kv.Value.Strings.OrderByDescending(s => s.String.Occurrences).FirstOrDefault() is { } fs ? Ref(fs.String) : null,
                    [.. kv.Value.Contexts.Select(p.Manifest.FieldName)], [.. kv.Value.Examples.Select(x => (x.Title ?? x.RecordId) + (x.Date is null ? "" : $" ({x.Date})"))], kv.Value.Placement, kv.Value.IsPlaceholder,
                    CandidateChecks.TryGetValue(kv.Value.Entity.Id, out var hits) ? [.. hits.Select(h => new Wire.OnCheck(h.Check, h.Title, h.Says, h.Entities))] : null), StringComparer.Ordinal),
                [.. item.Siblings.Select(s => Ref(s.String))], item.LookedAgain, item.SkippedAt,
                (item.Placed ?? new Dictionary<string, Placed>()).ToDictionary(kv => kv.Key, kv => new Wire.CardPlaced(kv.Value.Lat, kv.Value.Long, kv.Value.Near, kv.Value.Via, kv.Value.Approximate), StringComparer.Ordinal)) { WouldTake = item.WouldTake, WouldBy = item.WouldBy },
            Records = recs is null ? null : new(recs.Count, recs.By, groupFields,
                [.. recs.Groups.Select(g => new Wire.CardRecordGroup(g.Value, g.Records,
                    g.Value is not null && recs.Hints.TryGetValue(g.Value, out var hints) ? [.. hints.Select(h => new Wire.CardHint(h.From, h.Place, h.Text, h.Uri, h.EntityId))] : [], [.. g.First.Select(Of)]))],
                recs.Via is null ? null : Ref(recs.Via),
                recs.Profile is not { } pf ? null : new(pf.Read, pf.From, pf.To, pf.Dated, [.. pf.Fields.Select(f => new Wire.CardProfileField(f.Field, f.Distinct, f.Without, [.. f.Top.Select(t => new Wire.CardProfileValue(t.Value, t.Records))]))],
                    [.. pf.Apart.Select(a => new Wire.CardProfileApart(a.System, a.RecordId, a.Title, a.Date, a.Why))], pf.ApartInAll)),
            HelperSaid = [.. HelperSaid.Select(h => new Wire.CardHelperSaid(h.Family, h.Model, h.At, h.Kind, h.Reason, [.. h.Records.Select(r => new Wire.CardAdvised(r.Place, r.Probably, r.Reason))]))],
            OnChecks = [.. OnChecks.Select(h => new Wire.OnCheck(h.Check, h.Title, h.Says, h.Entities))],
            LongerForms = [.. LongerForms.Select(f => new Wire.CardLongerForm(f.StringId, f.Raw, f.Records, f.EntityId, f.EntityLabel))],
            FullerNames = [.. FullerNames.Select(Of)],
            SaleCatalogues = SaleCatalogues,
            LongDead = [.. LongDead], AliveAtRecords = [.. AliveAtRecords], PublishedElsewhere = PublishedElsewhere,
            AuctionHouses = [.. AuctionHouses.Select(Of)],
            Families = FamilyDesk.Of(p, store, item.String.Id)?.Select(x => new Wire.CardFamily(x.Key, x.Label, x.Names, x.Records,
                x.Said is null ? null : x.Said.Left ? "left" : "kept", x.Said?.By, x.Said?.ThingOf(x.Folded)?.Name, x.Said?.ThingOf(x.Folded)?.Names.Count ?? 0)).ToList(),
            StandingOn = StandingOn.ToDictionary(kv => kv.Key, kv => new Wire.CardStanding(kv.Value.EntityId, kv.Value.EntityLabel, kv.Value.Strings, kv.Value.Records), StringComparer.Ordinal),
            CandidateEntity = CandidateEntity.ToDictionary(kv => kv.Key, kv => new Wire.EntityNameRef(kv.Value.Id, kv.Value.Label), StringComparer.Ordinal),
            NearSpellings = [.. NearSpellings.Select(n => new Wire.CardNear(n.Id, n.Label, n.Records))],
            Mates = [.. Mates.Select(m => Ref(m.String))],
            HyphenJoins = [.. HyphenJoins.Select(j => new Wire.CardJoin(j.Name, j.Headings))],
            Members = Members, MembersNow = [.. MembersNow.Select(m => new Wire.CardNamed(m.Id, m.Raw))],
            Logged = [.. Logged.Select(f => new Wire.CardLogged(f.Kind, f.Suggestion, f.Why, f.RaisedBy, f.RaisedAt, f.Status))],
            RecordDecisions = [.. RecordDecisions.Values.Select(Of)],
            Just = JustEntity is null ? null : new(JustEntity.Id, JustEntity.Label),
            Q = Q, Searched = Searched, Kind = Kind, PastedUri = Pasted?.Uri, PastedKnown = Pasted?.Known ?? false,
            EntityMatches = [.. EntityMatches.Select(e => new Wire.CardMatch(Of(e), MatchClues.TryGetValue(e.Id, out var clue) ? clue.Placement : null, MatchClues.TryGetValue(e.Id, out var clue2) ? clue2.Strings : null, MatchSays.GetValueOrDefault(e.Id), FoundAtRecords.TryGetValue(e.Id, out var eAt) ? eAt.Says : null))],
            IndexMatches = [.. IndexMatches.Select(r => Of(r) with { AtRecords = FoundAtRecords.TryGetValue(r.Uri, out var rAt) ? rAt.Says : null, HeldBy = FoundHeldBy.TryGetValue(r.Uri, out var holder) ? new Wire.EntityRef(holder.Id, holder.Label, EntityEndpoints.Word(holder.Class), EntityEndpoints.Word(holder.Status)) : null })],
            NearName = NearName, ByInitials = ByInitials,
            FieldNamesMakers = p.Reconciler.Options.Contexts.TryGetValue(item.String.Context, out var itsField) && (itsField.NamesMakers || itsField.NamesAgents),
            Plan = Plan is null ? null : new(Plan.Survivor.Id, EntityEndpoints.Word(Plan.Survivor.Class), [.. Plan.Ours.Select(Of)], [.. Plan.Identifiers.Select(u => new Wire.EntityIdentifier(AuthorityUris.SourceOf(u), u))], Plan.Merging.Count),
            PlanRefused = planRefused,
            ShareChoices = [.. ShareChoices.Select(c => new Wire.CardShareChoice(c.Target, c.Label, c.Born, c.Found))],
            ShareRecords = [.. ShareRecords.Select(r => new Wire.CardShareRecord(r.Selector, r.Title, r.Date, r.Year, r.Own is null ? null : Of(r.Own), r.Reprint,
                r.Year is { } y ? [.. ShareChoices.Where(c => c.OfAge(y) == true).Select(c => c.Label)] : [],
                r.Title is null ? [] : [.. ShareChoices.Where(c => c.Cites is not null && c.Cites.Contains(r.Title)).Select(c => c.Label)]))],
            TwoPeople = TwoPeople,
            NamesRecord = NamesRecord,
            AutoFetched = AutoFetched,
            WorksSay = [.. WorksSay.Select(x => new Wire.CardWorkSays(x.Agent.AgentUri, x.Agent.AgentLabel, x.Agent.WorkUri, x.Agent.WorkTitle, x.Agent.RecordTitle, x.MayBe, x.CatchAll))],
            WorksAsked = WorksAsked.Asked, WorksRecords = WorksAsked.Records,
            Held = heldSays,
            LocalKinds = [.. fieldKinds.Concat(Enum.GetValues<EntityClass>()).Distinct().Select(k => new Wire.CardKind(EntityEndpoints.Word(k), fieldKinds.Contains(k)))],
            LocalIsNow = EntityEndpoints.Word(isNow),
            WhyItWaits = WhyItWaits(item, saidOfAll),
            SaidOfAll = saidOfAll,
            NotANameLooksLike = Regex.IsMatch(item.String.Raw, @"^\W*(s\W*[nl]|.*not identified|\p{L}\??|\P{L}+)\W*$", RegexOptions.IgnoreCase) ? CurationService.SuggestedReason([item.String.Raw]) : null,
        };
    }
}

public static class DeskCardEndpoints
{
    public static void Map(RouteGroupBuilder v1)
    {
        v1.MapGet("/projects/{project}/desk", async (string project, string? method, string? context, long? after, long? id, string? q, string? kind, string? just, bool? look, bool? stored, string[]? targets, string? survivor, string? by, bool? allRecords,
                HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, FamilyAdvisor advisor, DeskAdvisor deskAdvisor, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            {
                var (p, role, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Reviewer, ct);
                if (refused is not null) return refused;
                var context_ = (await projects.GetAsync(p!.Dataset, ct))!;
                var mayFetch = await Maintaining.NowAsync(jobs, runner, ct) is null;
                return Results.Ok(await new DeskCardBuilder(context_, store, advisor, new(method ?? "", context, after ?? 0, id, q, kind, just, look ?? false, stored ?? false, targets, survivor, by, allRecords ?? false), mayFetch, ct, deskAdvisor, ProjectRole.Covers(role, ProjectRole.Operator)).BuildAsync());
            })
            .WithName("desk-card").WithTags("Desk").WithSummary("A card of the review desk")
            .WithDescription("One string as the desk shows it: the next of a list (`method`, `context`, `after`) or one by its `id`, with its records, its candidates and everything the desk knows that bears on deciding it. `q` and `kind` search for something else; `look` shows it as today's rules read it; `stored` a waiting card as it was queued; `targets` and `survivor` ask what accepting those together would do; `by` groups its records by another field. On opening a waiting card with several candidates a few records may be fetched from their sources (not in maintenance).")
            .Produces<Wire.DeskCard>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status404NotFound);
    }
}
