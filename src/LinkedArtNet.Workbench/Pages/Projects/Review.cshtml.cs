using System.Net;
using LinkedArtNet.Alignment.Authorities;
using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Alignment;
using LinkedArtNet.Alignment.Reconciliation;
using LinkedArtNet.Workbench.Services;
using Microsoft.AspNetCore.Mvc;

namespace LinkedArtNet.Workbench.Pages.Projects;

/// <summary>
/// The review desk (design doc 12, section 5): one queued string, the reconciler's evidence beside it, and the
/// actions. Navigation is by string id: <c>id</c> pins an item, <c>after</c> asks for the next one in the filtered
/// queue. Every action redirects to the next item so the reviewer keeps moving; undo pins the item it restored.
/// </summary>
public sealed class ReviewModel(ProjectServices services, ProjectAccess access, IAlignmentApi api) : ProjectPageModel(services, access)
{
    [BindProperty(SupportsGet = true)] public string Method { get; set; } = DecisionMethod.Queued;
    [BindProperty(SupportsGet = true)] public string? Context { get; set; }
    [BindProperty(SupportsGet = true)] public long After { get; set; }
    [BindProperty(SupportsGet = true)] public long? Id { get; set; }
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    /// <summary>The kind the card's search is narrowed to ("Person", "Group", "Place", "Type"); none for every kind (the desk run of 2026-11-25: ULAN's auction house "Greenwood" lost among the painters of the name).</summary>
    [BindProperty(SupportsGet = true)] public string? Kind { get; set; }
    /// <summary>
    /// The entity the card before this one was decided as, when the desk came here straight from it: this string is under the same
    /// name (a role variant, "(author)" then "(compiler)") or was a spelling among that card's candidates. Offered at the head of the
    /// card, once, as "Same as" (the desk run of 2026-11-25: role variants decided one at a time with the entity just chosen nowhere
    /// on the next card; and the jump to a candidate spelling read as if it were the same thing, another year's fair, another Pope).
    /// </summary>
    [BindProperty(SupportsGet = true)] public string? Just { get; set; }
    /// <summary>With <see cref="Just"/>: the desk came by a spelling among the last card's candidates, not by the same name, so the two may well be different things.</summary>
    [BindProperty(SupportsGet = true)] public bool Near { get; set; }
    public Entity? JustEntity { get; private set; }

    /// <summary>Set when the search box held an identifier's address and not a name: the address as the store keeps it, and whether the store has the record.</summary>
    public (string Uri, bool Known)? Pasted { get; private set; }

    private static readonly string[] Kinds = [nameof(EntityClass.Person), nameof(EntityClass.Group), nameof(EntityClass.Place), nameof(EntityClass.Type)];
    /// <summary>The search was run by the desk, not asked for: the card had no candidates.</summary>
    public bool Searched { get; private set; }
    /// <summary>Show the string's evidence as today's rules would give it, deciding nothing.</summary>
    [BindProperty(SupportsGet = true)] public bool Look { get; set; }
    /// <summary>
    /// Show a waiting card as it was when it was queued. Without it a waiting card is shown as the rules read the string NOW (the
    /// owner, 2026-12-01: the card for a spelling of a firm he had just accepted and merged showed the candidates of the day before,
    /// and "Look again" showed the one entity it now is: "It's almost always what you're going to want to see").
    /// </summary>
    [BindProperty(SupportsGet = true)] public bool Stored { get; set; }
    /// <summary>What a source's record of the work says of who made this string's records, as kept; those who may be the string's person first.</summary>
    public IReadOnlyList<WorkSays> WorksSay { get; private set; } = [];
    /// <summary>How many of the string's records the source's works have been asked about, and how many it has.</summary>
    public (int Asked, int Records) WorksAsked { get; private set; }
    /// <summary>The strings the rules settled after the last action, being of the name just decided: each to open and, if wrong, to undo.</summary>
    public IReadOnlyList<(long Id, string Raw, string Field)> Settled { get; private set; } = [];
    /// <summary>
    /// What a helper said of this string's name when it was asked about the name's family (the Families page), read from the
    /// kept answers: someone meeting the card much later sees it (the owner, 2026-12-01, of "the 2 Prague records most probably
    /// mean the National Gallery in Prague").
    /// </summary>
    public IReadOnlyList<SaidOfName> HelperSaid { get; private set; } = [];
    /// <summary>
    /// After an act, the name just decided and what of it still waits at the desk: a person otherwise goes back to the search after
    /// every decision to see what is left (a user's run of thirty things, 2026-12-01: the search-to-check step happened in all thirty).
    /// Under: waiting under the name itself, where the desk goes next; the rest carry the name within them.
    /// </summary>
    public (string Name, IReadOnlyList<(long Id, string Raw, string Field, bool Under)> Waiting, int More)? OfTheName { get; private set; }
    /// <summary>Accepting the ticked together with two or more of the project's own entities among them comes here first: the plan is shown and the reviewer confirms (the owner, 2026-11-06, at "Chris Beetles Ltd").</summary>
    [BindProperty(SupportsGet = true)] public bool Confirm { get; set; }
    [BindProperty(SupportsGet = true)] public string[]? Targets { get; set; }
    [BindProperty(SupportsGet = true)] public string? Survivor { get; set; }
    /// <summary>"Always, in this field" on a group: accepted together and the spelling overridden to the entity in this field.</summary>
    [BindProperty(SupportsGet = true)] public bool Always { get; set; }
    /// <summary>Thumbnails on the cards whose records a pull has given a picture (plan section 7: the desk stays text by default, since pictures slow it and most cards have none).</summary>
    [BindProperty(SupportsGet = true)] public bool Pictures { get; set; }
    /// <summary>The record field the string's records are grouped by under "In the records"; the manifest's choice when not given.</summary>
    [BindProperty(SupportsGet = true)] public string? By { get; set; }

    public ReviewItem? Item { get; private set; }
    public IReadOnlyList<ContextMethodCount> Queue { get; private set; } = [];
    public IReadOnlyList<Entity> EntityMatches { get; private set; } = [];
    public IReadOnlyList<AuthorityRecord> IndexMatches { get; private set; } = [];
    /// <summary>For the entities a search found: where a place is, and how many strings stand on each, so that two of one name can be told apart.</summary>
    public Dictionary<string, (string? Placement, int Strings)> MatchClues { get; } = new(StringComparer.Ordinal);
    /// <summary>For the search's entities shown by a bare label: what one of its own records says it is (<see cref="ReviewService.SaysAsync"/>).</summary>
    public Dictionary<string, string> MatchSays { get; } = new(StringComparer.Ordinal);
    /// <summary>Longer forms of the card's string, in its field, that the project has already decided: "Arno Press" for "Arno".</summary>
    public IReadOnlyList<LongerForm> LongerForms { get; private set; } = [];
    /// <summary>For a queued publisher's string: bodies the indexes hold under its fuller name ("Arno Press" for "Arno"), not already on the card.</summary>
    public IReadOnlyList<AuthorityRecord> FullerNames { get; private set; } = [];
    /// <summary>By the URI of a candidate or a fuller name: what of the project already stands on it (the owner at "Cape", 2026-11-19: "One hint might be how many _other_ records the candidate is in").</summary>
    public IReadOnlyDictionary<string, Standing> StandingOn { get; private set; } = new Dictionary<string, Standing>();
    /// <summary>
    /// By a candidate's URI on the card, the project entity that candidate is or that holds its record now (not the string's own
    /// placeholder). So that one act has one name wherever the card offers it, "Same as X", and a longer form's entity can be told to
    /// be a candidate too (the owner at "Schwabe", 2026-11-20: the hint's "Same as" and the candidate's "Accept" did one thing).
    /// </summary>
    public Dictionary<string, (string Id, string? Label)> CandidateEntity { get; } = new(StringComparer.Ordinal);
    /// <summary>Set when a search of several words matched nothing and the results shown are those of the name alone ("Heaton" for "Heaton Bradford"): absence is then seen, not guessed at (the assistant as a user, 2026-11-19: nothing said whether the indexes had been searched and have none, or the search had failed).</summary>
    public string? NearName { get; private set; }
    public string? Message { get; private set; }
    /// <summary>What accepting the ticked together will do, when the desk is asking the reviewer to confirm it.</summary>
    public TogetherPlan? Plan { get; private set; }
    /// <summary>The entity the previous action made or chose, for the banner's link to it.</summary>
    public (string Id, string Label)? Decided { get; private set; }

    /// <summary>The checks whose lists the string's entity is on, with where each is decided.</summary>
    public IReadOnlyList<CheckHit> OnChecks { get; private set; } = [];

    /// <summary>Something a record of the string may be given to in the panel "Give each record its own": a candidate group of the card, by the entity or record a press would name.</summary>
    /// <param name="Found">Not one of the card's candidates: a result of the search run on the card.</param>
    /// <param name="Cites">The titles of the string's records that the choice's own source cites.</param>
    public sealed record ShareChoice(string Target, string Label, int? Born, int? Died, bool Found = false, IReadOnlySet<string>? Cites = null)
    {
        /// <summary>Whether a person of these dates was of an age to have made something in the year: fifteen at least, and alive (95 where no death is stated).</summary>
        public bool? OfAge(int year) => Born is not { } b ? null : year >= b + NamesakePerson.YearsBefore && year <= (Died ?? b + Reconciler.MakerLifeYears);
    }
    /// <summary>A record of the string in that panel: its selector as the ticks name it, its year, and the choices whose life holds the year.</summary>
    public sealed record ShareRecord(string Selector, string? Title, string? Date, int? Year, RecordDecision? Own, string? Reprint = null);
    public IReadOnlyList<ShareChoice> ShareChoices { get; private set; } = [];
    public IReadOnlyList<ShareRecord> ShareRecords { get; private set; } = [];
    /// <summary>Set when the dates say the string may name two people: a candidate of age for some of its records and too young for others. The panel opens with it.</summary>
    public string? TwoPeople { get; private set; }
    /// <summary>The most records the panel lists: beyond this the ticks and the groups are the way.</summary>
    public const int ShareMost = 40;
    /// <summary>The most search results of each kind (the project's entities, the indexes' records) the panel offers.</summary>
    public const int ShareFound = 6;

    private static int? YearOf(string? date) => date is not null && System.Text.RegularExpressions.Regex.Match(date, @"(1[4-9][0-9]{2}|20[0-2][0-9])") is { Success: true } m ? int.Parse(m.Value, System.Globalization.CultureInfo.InvariantCulture) : null;

    /// <summary>
    /// What the panel "Give each record its own" offers (the owner, 2026-11-27, after "Adam, Robert (author)", two architects in three
    /// records, decided over two cards: "a UI to make that more clear would be good"). The candidate groups not ruled out, each once,
    /// by the project's entity that holds it or its first record; the string's records with their years; and, where a candidate with a
    /// stated birth was of age for some records and too young for others, a sentence that says so before anything is pressed.
    /// </summary>
    private async Task LoadSharesAsync()
    {
        if (Item is null || Item.Decision.Method is not (DecisionMethod.Queued or DecisionMethod.Minted or DecisionMethod.ByRecord)) return;
        var examples = await Services.Store.ExamplesForAsync(Item.String.Id, ShareMost + 1, HttpContext.RequestAborted);
        var records = examples.Where(x => x.StringId == Item.String.Id).DistinctBy(x => x.Source + "|" + x.RecordId).ToList();
        if (records.Count is < 2 or > ShareMost) return;
        var choices = new List<ShareChoice>();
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
            var target = held.Count == 1 ? held[0].Id : first.Uri;
            var cites = live.Where(m => CitedTitles.ContainsKey(m.Uri)).SelectMany(m => CitedTitles[m.Uri]).ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (choices.All(c => c.Target != target)) choices.Add(new ShareChoice(target, label + (held.Count == 1 ? "" : $" ({string.Join(" + ", live.Where(m => !m.IsStore).Select(m => m.Source).Distinct())})"), born, died, Cites: cites.Count > 0 ? cites : null));
        }
        // what the card's search found, the project's own entities first: the right answer is often not among the candidates (the owner,
        // 2026-11-27: Richard Quick the curator, found by search, could not be given to a record from the panel). A few of each, so
        // that the list stays a list
        if (!string.IsNullOrWhiteSpace(Q))
        {
            foreach (var e in EntityMatches.Where(e => e.Status != EntityStatus.Provisional && e.MergedInto is null).Take(ShareFound))
                if (choices.All(c => c.Target != e.Id))
                    choices.Add(new ShareChoice(e.Id, e.Label ?? e.Id, NamesakePerson.BirthInHeading(e.Label) ?? Reconciler.StatedBirthYear(e.Lifespan), null, Found: true));
            foreach (var r in IndexMatches.Take(ShareFound))
            {
                var target = CandidateEntity.TryGetValue(r.Uri, out var holder) ? holder.Id : StandingOn.TryGetValue(r.Uri, out var st) ? st.EntityId : r.Uri;
                if (choices.Any(c => c.Target == target)) continue;
                var label = (r.Label ?? r.Uri) + (r.Label is { } l && !l.Any(char.IsDigit) && r.Lifespan?.Display is { } life ? ", " + life : "") + $" ({r.Source})";
                choices.Add(new ShareChoice(target, label, NamesakePerson.BirthInHeading(r.Label) ?? Reconciler.StatedBirthYear(r.Lifespan),
                    r.Lifespan is { EndEarliest: { } e1, EndLatest: { } e2 } && (e2 - e1).TotalDays <= 800 ? e2.Year : null, Found: true));
            }
        }
        if (choices.Count == 0) return;
        ShareChoices = choices;
        ShareRecords = records.OrderBy(x => YearOf(x.Date) ?? int.MaxValue).ThenBy(x => x.Title, StringComparer.Ordinal)
            .Select(x => new ShareRecord($"rec|{x.Source}|{x.RecordId}", x.Title, x.Date, YearOf(x.Date), RecordDecisions.GetValueOrDefault(x.Source + "|" + x.RecordId), ReprintSign(x))).ToList();
        var years = ShareRecords.Select(r => r.Year).OfType<int>().ToList();
        // two candidates each citing a different record of the string say more than any date: two people, and which record is whose
        var citing = choices.Where(c => c.Cites is { Count: > 0 }).ToList();
        if (citing.Count >= 2 && citing.Select(c => string.Join("|", c.Cites!.Order(StringComparer.OrdinalIgnoreCase))).Distinct().Count() >= 2)
            TwoPeople = $"This string may name {(citing.Count == 2 ? "two" : "several")} people: the sources of {string.Join(" and ", citing.Take(3).Select(c => c.Label))} each cite a different record of it. Under each record below is the one whose source cites it.";
        foreach (var c in choices.Where(c => c.Born is not null && !c.Found))
        {
            if (TwoPeople is not null) break;
            var could = years.Where(y => c.OfAge(y) == true).Distinct().Order().ToList();
            var tooYoung = years.Where(y => y < c.Born + NamesakePerson.YearsBefore).Distinct().Order().ToList();
            if (could.Count == 0 || tooYoung.Count == 0) continue;
            TwoPeople = $"This string may name two people. {c.Label}, born {c.Born}, was of an age for the record{(could.Count == 1 ? "" : "s")} of {string.Join(", ", could)} and not for {(tooYoung.Count == 1 ? "that" : "those")} of {string.Join(", ", tooYoung)}.";
            break;
        }
    }

    /// <summary>
    /// By a candidate record's URI: the title of a record of this string that the record's own source cites as what its heading was made
    /// from (LoC's "Found in: Victorian photography, painting and poetry, 1995" for the string's record of that title). The strongest
    /// thing a card can show for a namesake, and the row is brought to the top for it (the owner, 2026-11-27, at "Smith, Lindsay":
    /// the right heading sat third at 0.85 under two namesakes at 1.00, and he took none of LoC's to be hers). Not in a subject field,
    /// where a book about a person has the name in its title and the test fires on that alone (the desk run of 2026-11-25).
    /// </summary>
    public Dictionary<string, string> NamesRecord { get; } = new(StringComparer.Ordinal);
    /// <summary>By a candidate record's URI: every title of the string's records that its source cites, whole, for the panel that gives each record its own.</summary>
    public Dictionary<string, HashSet<string>> CitedTitles { get; } = new(StringComparer.Ordinal);
    /// <summary>How many candidate records were fetched from their sources on opening this card, unasked.</summary>
    public int AutoFetched { get; private set; }
    /// <summary>The most records a card fetches unasked, and how long it will wait for them all.</summary>
    public const int AutoFetchMost = 6;
    private static readonly TimeSpan AutoFetchBudget = TimeSpan.FromSeconds(4);

    /// <summary>
    /// On opening a queued card with several candidates: what each LoC or ULAN heading was made from is fetched unasked, a few records
    /// and a few seconds at most, once (the store keeps it). It was a button the reviewer had to think to press, and it is what tells
    /// namesakes apart (the desk run of 2026-11-25, line 6; the owner's evening of 2026-11-27).
    /// </summary>
    private async Task FetchSourcesAsync()
    {
        if (Item is null || Look || Item.Decision.Method != DecisionMethod.Queued) return;
        var live = Item.Evidence.Groups.Where(g => g.Members.Any(m => m.Veto != true)).ToList();
        if (live.Count < 2) return;
        var unpulled = live.SelectMany(g => g.Members).Where(m => !m.IsStore && m.Source is "loc" or "ulan" && SourcePull.CanPull(m.Uri)
            && Item.Records.TryGetValue(m.Uri, out var r) && SourcePull.Read(r) is null).Select(m => m.Uri).Distinct().ToList();
        if (unpulled.Count is 0 or > AutoFetchMost) return;
        using var budget = CancellationTokenSource.CreateLinkedTokenSource(HttpContext.RequestAborted);
        budget.CancelAfter(AutoFetchBudget);
        foreach (var uri in unpulled)
        {
            try { if ((await Project.Pull.PullAsync(uri, budget.Token)).Error is null) AutoFetched++; }
            catch (Exception e) when (e is HttpRequestException or OperationCanceledException or InvalidOperationException) { break; }
        }
        if (AutoFetched > 0 && await Project.Desk.GetAsync(Item.String.Id) is { } again) Item = again;
    }

    private async Task FindNamedRecordsAsync()
    {
        if (Item is null || Item.String.Context.StartsWith("keywords", StringComparison.OrdinalIgnoreCase)) return;
        var titles = (await Services.Store.ExamplesForAsync(Item.String.Id, ShareMost + 1, HttpContext.RequestAborted)).Select(x => x.Title).OfType<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (titles.Count == 0) return;
        foreach (var m in Item.Evidence.Groups.SelectMany(g => g.Members).Where(m => !m.IsStore))
        {
            if (!Item.Records.TryGetValue(m.Uri, out var rec) || SourcePull.Read(rec) is not { } pulled) continue;
            var cited = pulled.Facts.Where(f => f.Key == "Found in").Select(f => f.Value).ToList();
            var all = titles.Where(t => cited.Any(w => TitleCitation.Cites(w, t, Item.String.Raw))).ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (all.Count == 0) continue;
            CitedTitles[m.Uri] = all;
            NamesRecord[m.Uri] = all.First().Split(" / ")[0].Trim();
        }
    }

    /// <summary>By "system|record": the year of an earlier record of the catalogue with the same title (see <see cref="IAlignmentStore.EarlierCopiesAsync"/>).</summary>
    public IReadOnlyDictionary<string, int> EarlierCopies { get; private set; } = new Dictionary<string, int>();

    private static readonly System.Text.RegularExpressions.Regex ReprintWords = new(
        @"\b(reprint(ed)?|facsimile|reissued?|new edition|revised edition|enlarged edition|(2nd|3rd|[4-9]th|second|third|fourth|fifth|sixth) ed(ition|n)?\b\.?)",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>
    /// Why a record may be a reprint or a later edition, in words for the card, or null: its title says so, or the catalogue has an earlier
    /// record of the same title. The author of a reprint may be long dead, and a living namesake fits its date (the owner, 2026-11-27,
    /// after "Quick, Richard": a life of 1931 catalogued in an issue of 1970, whose edition statement is "2nd edition").
    /// </summary>
    public string? ReprintSign(StringExample x)
    {
        // the record's own edition statement first: anything but a first edition, or a binding ("Paperback edition", "Library edition")
        if (x.NamingFields().FirstOrDefault(f => f.Name == "edition").Values?.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v)) is { } edition
            && !System.Text.RegularExpressions.Regex.IsMatch(edition, @"^\s*\[?(first|1st|paperback|hardback|library|limited|deluxe|special)", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
            return $"its edition statement is \"{edition.Trim()}\"";
        if (x.Title is { } title && ReprintWords.Match(title) is { Success: true } m) return $"the title says \"{m.Value.Trim()}\"";
        return EarlierCopies.TryGetValue(x.Source + "|" + x.RecordId, out var year) ? $"the catalogue has a record of this title from {year}" : null;
    }

    /// <summary>Most of the string's records are sale catalogues (their medium says "Auction catalogue"): the name on them is an auctioneer's.</summary>
    public bool SaleCatalogues { get; private set; }
    /// <summary>
    /// For a queued name on sale catalogues: ULAN's auction houses of the surname that are not among the card's candidates (the Getty
    /// Provenance Index's sale-catalogue houses are in ULAN as bodies; the desk run of 2026-11-25 found "Mr Stanley" of 61 catalogues
    /// to be ULAN's George Stanley, with painters named Stanley on the card and the house reachable only by guessing its first name).
    /// A hint to read, as the fuller names are: nothing scores or chooses it. Counted 2026-11-28: 62 queued publisher and
    /// corporate-author strings stand mostly on sale catalogues, 16 with an auction house among their candidates and 9 of those
    /// with it below the first row.
    /// </summary>
    public IReadOnlyList<AuthorityRecord> AuctionHouses { get; private set; } = [];

    private static readonly HashSet<string> NotASurname = new(StringComparer.OrdinalIgnoreCase) { "mr", "mrs", "messrs", "mm", "and", "son", "sons", "co", "company", "the", "auctioneer", "auctioneers" };

    /// <summary>Whether a record is one of ULAN's auction houses, by its own description.</summary>
    public static bool IsAuctionHouse(AuthorityRecord? r) => r is { Source: "ulan", DataJson: { } data } && data.Contains("auction", StringComparison.OrdinalIgnoreCase);

    private async Task LoadAuctionHousesAsync()
    {
        if (Item is null || Item.Decision.Method != DecisionMethod.Queued) return;
        if (!(Project.Reconciler.Options.Contexts.TryGetValue(Item.String.Context, out var rule) && rule.Classes.Contains(EntityClass.Group))) return;
        var media = (await Services.Store.ExamplesForAsync(Item.String.Id, ShareMost + 1, HttpContext.RequestAborted)).Where(x => x.StringId == Item.String.Id)
            .Select(x => string.Join(' ', x.NamingFields().Where(f => f.Name == "medium").SelectMany(f => f.Values))).ToList();
        SaleCatalogues = media.Count > 0 && media.Count(m => m.Contains("auction", StringComparison.OrdinalIgnoreCase)) * 2 > media.Count;
        if (!SaleCatalogues) return;
        var name = Item.Evidence.Reading?.Text is { Length: > 0 } read ? read : Item.String.Raw;
        var surname = name.Split([' ', ',', '&', '.'], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault(w => w.Length >= 3 && !NotASurname.Contains(w));
        if (surname is null) return;
        var onCard = Item.Evidence.Groups.SelectMany(g => g.Members).Select(m => m.Uri).ToHashSet(StringComparer.Ordinal);
        // the Provenance Index files a house under the name its catalogues gave ("Mr. Sharpe" for Charles Sharpe of Dublin), so the
        // surname is asked for with the styles a sale catalogue uses as well as bare
        var keys = new[] { surname, "Mr " + surname, "Messrs " + surname, "Mr. " + surname, Item.String.Raw }.SelectMany(NameMatcher.Keys).Distinct(StringComparer.Ordinal).ToList();
        AuctionHouses = (await Services.Store.FindAuthoritiesByLabelsAsync(keys, "ulan", nameof(EntityClass.Group), 80, HttpContext.RequestAborted)).Where(r => IsAuctionHouse(r) && !onCard.Contains(r.Uri)).Take(8).ToList();
    }

    /// <summary>What has been logged for the cataloguers from this string and is still open or sent (the desk run of 2026-11-25: a card logged, skipped and met again said nothing of the log or its suggested reading, and the research was done twice).</summary>
    public IReadOnlyList<Finding> Logged { get; private set; } = [];

    /// <summary>The decisions single records of this string have, by "system|record".</summary>
    public Dictionary<string, RecordDecision> RecordDecisions { get; } = new(StringComparer.Ordinal);
    /// <summary>Queued strings that may be this one written another way: under its name, or a candidate on its card. Ticked, they are decided with it in one act (seen as a user, 2026-11-23: five London street addresses, one card after another).</summary>
    public List<DecidedString> Mates { get; } = [];
    /// <summary>Names the project uses that are one letter from this string's: a hint for a misspelling ("Londo").</summary>
    public IReadOnlyList<(string Id, string Label, int Records)> NearSpellings { get; private set; } = [];

    /// <summary>For a part of a compound heading: the names it would make with the part beside it were the mark between them a hyphen, each with the headings it is read from. Offered as "this is half of a hyphenated name" (2026-11-27).</summary>
    public IReadOnlyList<(string Name, IReadOnlyList<string> Headings)> HyphenJoins { get; private set; } = [];

    public long Remaining => Queue.Where(r => Context is null || r.Context == Context).Sum(r => r.Count);

    public async Task OnGetAsync(string? message = null)
    {
        Message = message ?? TakeFlash();
        Decided = TakeFlashEntity();
        if (string.IsNullOrWhiteSpace(Context)) Context = null;
        Queue = await Project.Desk.QueueCountsAsync(Dataset, Method);
        Item = Id is { } id ? (Look ? await Project.Desk.LookAgainAsync(Dataset, id) : await Project.Desk.GetAsync(id)) : await Project.Desk.NextAsync(Dataset, Method, Context, After);
        if (TempData["FlashName"] is string nameText && nameText.Split('\n') is { Length: >= 2 } nameLines && int.TryParse(nameLines[1], out var moreOfIt))
            OfTheName = (nameLines[0], nameLines.Skip(2).Select(l => l.Split('\t')).Where(p => p.Length == 4 && long.TryParse(p[0], out _))
                .Select(p => (long.Parse(p[0]), p[1], p[2], p[3] == "under")).ToList(), moreOfIt);
        if (Item is not null)
        {
            try
            {
                var names = FamilyFields.Names(Project.Manifest, [(Item.String.Id, Item.String.Context, Item.String.Raw, 0)]).Select(n => string.Join(' ', Families.Fold(n.Raw)));
                HelperSaid = await HttpContext.RequestServices.GetRequiredService<FamilyAdvisor>().SaidOfAsync(Dataset, names, HttpContext.RequestAborted);
            }
            catch (Exception e) when (e is not OperationCanceledException) { HelperSaid = []; }   // a note is never what stops a card
        }
        if (TempData["FlashSettled"] is string settledText)
            Settled = settledText.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => l.Split('\t')).Where(p => p.Length == 3 && long.TryParse(p[0], out _))
                .Select(p => (long.Parse(p[0]), p[1], p[2])).ToList();
        // past the last of the list while strings still wait in it (the last ones skipped, or the place lost by a jump to another
        // field): the list begins again, and says so; "Nothing waiting" beside a count of 1,270 was false (the desk run of 2026-11-25)
        if (Item is null && Id is null && After > 0 && (Item = await Project.Desk.NextAsync(Dataset, Method, Context, 0)) is not null)
            Message = (Message is null ? "" : Message + " ") + "That was the end of this list; it begins again here with what is still waiting.";
        if (Item is { Decision.Method: DecisionMethod.Queued, LookedAgain: null } waitingCard && !Stored)
        {
            try { Item = await Project.Desk.LookAgainAsync(Dataset, waitingCard.String.Id); }
            catch (Exception e) when (e is not OperationCanceledException) { /* the card as it was queued is shown */ }
        }
        if (Item is not null && Item.String.Dataset != Dataset) Item = null;
        await FetchSourcesAsync();
        // what the sources' records of the work say, where they have been asked: a name's own records are the one evidence of who a
        // short or wrong form of it is
        if (Item is not null && (Item.Evidence.Reading?.Text ?? Item.String.Raw) is { } readAs && readAs.Contains(','))
        {
            var (says, asked, records) = await new WorkLookup(Services.Store).ForAsync(Item.String, readAs, HttpContext.RequestAborted);
            WorksSay = says; WorksAsked = (asked, records);
        }
        await FindNamedRecordsAsync();
        await LoadAuctionHousesAsync();
        if (Item is { Decision.Method: DecisionMethod.Queued } && !string.IsNullOrWhiteSpace(Just) && await Services.Store.ResolveEntityAsync(Just, HttpContext.RequestAborted) is { } just && just.Dataset == Dataset && just.Id != Item.Entity?.Id)
            JustEntity = just;
        if (Item?.Entity is { } stands) OnChecks = await CheckLists.ForAsync(Project, stands.Id, HttpContext.RequestAborted);
        // a card with no candidate at all is searched for the reviewer under the string's name (the owner, 2026-11-14, sent from the
        // placeholder "Osterley Park" to its publisher string: "there's nothing to do at the desk"). The rules look only among the
        // kinds the field allows, a person or a body for a publisher; the search looks at every entity of the project and every
        // index, and finds the place "Osterley Park (Middlesex)" to say "Same as" to
        if (Item is not null && Item.Decision.Method == DecisionMethod.Queued) LongerForms = await Services.Store.LongerFormsAsync(Item.String.Id, 8, HttpContext.RequestAborted);
        if (Item is not null && Item.Decision.Method == DecisionMethod.Queued && Item.String.Context == "publisher")
        {
            var onCard = Item.Evidence.Groups.SelectMany(g => g.Members).Select(m => m.Uri).ToHashSet(StringComparer.Ordinal);
            FullerNames = (await Project.Desk.FullerNamesAsync(Item.Evidence.Reading?.Text is { Length: > 0 } read ? read : Item.String.Raw, 12, HttpContext.RequestAborted)).Where(r => !onCard.Contains(r.Uri)).ToList();
        }
        if (Item is not null && Item.Decision.Method == DecisionMethod.Queued)
            StandingOn = await Services.Store.StandingOnAsync(Dataset, Item.Evidence.Groups.SelectMany(g => g.Members).Where(m => !m.IsStore).Select(m => m.Uri).Concat(FullerNames.Select(r => r.Uri)).Distinct().ToList(), HttpContext.RequestAborted);
        if (Item is not null)
            foreach (var m in Item.Evidence.Groups.SelectMany(g => g.Members))
            {
                if (Item.Entities.TryGetValue(m.Uri, out var known)) { if (!known.IsPlaceholder) CandidateEntity[m.Uri] = (known.Entity.Id, known.Entity.Label); }
                else if (Item.Holders is { } hs && hs.TryGetValue(m.Uri, out var holder)) CandidateEntity[m.Uri] = (holder.Entity.Id, holder.Entity.Label);
                else if (StandingOn.TryGetValue(m.Uri, out var st)) CandidateEntity[m.Uri] = (st.EntityId, st.EntityLabel);
            }
        if (Item is not null)
        {
            foreach (var d in await Services.Store.RecordDecisionsForStringAsync(Item.String.Id, HttpContext.RequestAborted)) RecordDecisions[d.System + "|" + d.RecordId] = d;
            Logged = await Services.Store.FindingsForStringAsync(Item.String.Id, HttpContext.RequestAborted);
            if (Item.Decision.Method is DecisionMethod.Queued or DecisionMethod.Minted) EarlierCopies = await Services.Store.EarlierCopiesAsync(Item.String.Id, HttpContext.RequestAborted);
            if (HeadingResplit.PartContexts(Project.Reconciler.Options).Contains(Item.String.Context)) HyphenJoins = await new HeadingResplit(Services.Store).ProposedJoinsAsync(Item.String, HttpContext.RequestAborted);
            if (Item.Decision.Method == DecisionMethod.Queued)
            {
                Mates.AddRange(Item.Siblings.Concat(Item.Evidence.Groups.SelectMany(g => g.Members).Where(m => m.IsStore && Item.Entities.TryGetValue(m.Uri, out var f) && f.IsPlaceholder)
                    .SelectMany(m => Item.Entities[m.Uri].Strings)).Where(x => x.String.Id != Item.String.Id && x.Decision.Method == DecisionMethod.Queued).DistinctBy(x => x.String.Id).Take(12));
                var held = CandidateEntity.Values.Select(c => c.Id).ToHashSet(StringComparer.Ordinal);
                NearSpellings = (await Project.Desk.NearSpellingsAsync(Dataset, Item.Evidence.Reading?.Text is { Length: > 0 } read2 ? read2 : Item.String.Raw, Project.Reconciler.Read(Item.String).Classes, HttpContext.RequestAborted))
                    .Where(n => !held.Contains(n.Id)).ToList();
                // a name the project itself uses is no misspelling of its neighbour: "Hertford (England)", the project's own entity, was told
                // it might be Hereford, one letter away (the desk run of 2026-11-25)
                if (NearSpellings.Count > 0)
                {
                    var asRead = Item.Evidence.Reading?.Text is { Length: > 0 } read3 ? read3 : Item.String.Raw;
                    if ((await Project.Desk.SearchEntitiesAsync(Dataset, asRead, 20)).Any(e => e.Status != EntityStatus.Provisional && e.MergedInto is null
                        && (string.Equals(e.Label, asRead, StringComparison.OrdinalIgnoreCase) || (e.Label ?? "").StartsWith(asRead + " (", StringComparison.OrdinalIgnoreCase) || (e.Label ?? "").StartsWith(asRead + ",", StringComparison.OrdinalIgnoreCase))))
                        NearSpellings = [];
                }
            }
        }
        if (Item is not null && string.IsNullOrWhiteSpace(Q) && Item.Evidence.Groups.Count == 0)
        {
            Q = Item.Evidence.Reading?.Text is { Length: > 0 } name ? name : Item.String.Raw;
            Searched = true;
            // not for a letter or two: "S" in a place of publication brought forty things of no use (seen as a user, 2026-11-20)
            if (Q.Trim().Length < 3) { Q = null; Searched = false; }
        }
        if (Item is not null && !string.IsNullOrWhiteSpace(Q))
        {
            // the string's own placeholder is under "Currently" already, and "Same as" onto it would decide nothing: left out of the results
            // (the owner, 2026-11-05, "Lawrence" beside its own provisional entity; the desk's form of finding 104)
            // the string's own kind first: a search for a place named "Heaton" opened with five people of that name (seen as a user, 2026-11-19)
            var kind = Project.Reconciler.Read(Item.String).Classes is [var first, ..] ? first : (EntityClass?)null;
            var only = Kinds.FirstOrDefault(k => string.Equals(k, Kind, StringComparison.OrdinalIgnoreCase));
            Kind = only;
            // an identifier's address pasted into the box is that record and nothing else: the reviewer found it outside and wants it here
            // (the desk run of 2026-11-25: a record known by its address could be reached only by guessing the name it is filed under)
            if (Q.Trim() is var pasted && (pasted.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || pasted.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) && !pasted.Contains(' '))
            {
                var uri = AuthorityUris.Canonical(pasted);
                // the forms a browser's address bar gives that the store does not key by
                if (uri.EndsWith(".html", StringComparison.OrdinalIgnoreCase)) uri = uri[..^5];
                foreach (var host in new[] { "id.loc.gov/", "vocab.getty.edu/", "viaf.org/", "www.wikidata.org/" })
                    if (uri.StartsWith("https://" + host, StringComparison.OrdinalIgnoreCase)) uri = "http://" + uri[8..];
                // the Library of Congress's page for the person or body itself ("real world object") is its name authority's record
                // (the owner, 2026-12-01, with id.loc.gov/rwo/agents/no2001057148.html in hand and no way to give it to the desk)
                uri = uri.Replace("http://id.loc.gov/rwo/agents/", "http://id.loc.gov/authorities/names/", StringComparison.OrdinalIgnoreCase);
                uri = uri.Replace("http://www.wikidata.org/wiki/", AuthorityUris.Wikidata, StringComparison.OrdinalIgnoreCase).Replace("http://vocab.getty.edu/page/", "http://vocab.getty.edu/", StringComparison.OrdinalIgnoreCase).TrimEnd('/');
                var record = await Services.Store.GetAuthorityAsync(uri, HttpContext.RequestAborted);
                Pasted = (uri, record is not null);
                EntityMatches = (await Services.Store.FindEntitiesByEquivalentAsync(uri, HttpContext.RequestAborted)).Where(e => e.Dataset == Dataset && e.MergedInto is null && e.Id != Item.Entity?.Id).ToList();
                IndexMatches = record is null ? [] : [record];
                foreach (var e in EntityMatches) MatchClues[e.Id] = await Project.Desk.ClueAsync(e, HttpContext.RequestAborted);
                await LoadSharesAsync();
                return;
            }
            EntityMatches = (await Project.Desk.SearchEntitiesAsync(Dataset, Q)).Where(e => e.Id != Item.Entity?.Id && (only is null || e.Class.ToString() == only)).OrderByDescending(e => e.Class == kind ? 1 : 0).ToList();
            IndexMatches = (await Project.Desk.SearchIndexesAsync(Q, null, only)).OrderByDescending(r => kind is not null && string.Equals(r.Type, kind.ToString(), StringComparison.OrdinalIgnoreCase) ? 1 : 0).ToList();
            foreach (var e in EntityMatches.Take(15)) MatchClues[e.Id] = await Project.Desk.ClueAsync(e, HttpContext.RequestAborted);
            var words = Q.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            // a name and a word of where it is ("Newport Wales") finds the project's entity of the name that is there, as it finds an
            // index's record (seen as a user, 2026-11-23: the project's Newport in Wales not found, and a second made beside it)
            for (var k = words.Length - 1; k >= 1; k--)
            {
                var telling = words[k..].Select(w => w.Trim(',', '(', ')', '.').ToLowerInvariant()).Where(w => w.Length > 0).ToList();
                var placed = new List<Entity>();
                foreach (var e in (await Project.Desk.SearchEntitiesAsync(Dataset, string.Join(' ', words[..k]), 40)).Where(e => e.Id != Item.Entity?.Id && e.Status != EntityStatus.Provisional && EntityMatches.All(x => x.Id != e.Id)))
                {
                    var clue = await Project.Desk.ClueAsync(e, HttpContext.RequestAborted);
                    var says = ((e.Label ?? "") + " " + (clue.Placement ?? "")).ToLowerInvariant();
                    if (telling.All(says.Contains)) { placed.Add(e); MatchClues[e.Id] = clue; }
                }
                if (placed.Count > 0) { EntityMatches = placed.Concat(EntityMatches).ToList(); break; }
            }
            // what is exactly the words searched leads, then the string's own kind, then what a person or a source has aligned before a
            // placeholder; the rest as found (seen as a user, 2026-11-24: "Washington D.C." listed Decatur House, an embassy heading and
            // three bodies above the confirmed place Washington (D.C.), and "Cambridge England" a village above Cambridge (England))
            var asked = NameMatcher.Keys(Q).ToHashSet(StringComparer.Ordinal);
            bool Exactly(Entity e) => e.Labels.Append(e.Label ?? "").Any(l => l.Length > 0 && NameMatcher.Keys(l).Any(asked.Contains));
            EntityMatches = EntityMatches.OrderBy(e => Exactly(e) ? 0 : 1).ThenBy(e => e.Class == kind ? 0 : 1).ThenBy(e => e.Status == EntityStatus.Provisional ? 1 : 0).ToList();
            foreach (var e in EntityMatches.Take(15)) if (!MatchClues.ContainsKey(e.Id)) MatchClues[e.Id] = await Project.Desk.ClueAsync(e, HttpContext.RequestAborted);
            foreach (var e in EntityMatches.Take(15)) if (await Project.Desk.SaysAsync(e, HttpContext.RequestAborted) is { } says) MatchSays[e.Id] = says;
            for (var k = words.Length - 1; k >= 1 && EntityMatches.Count == 0 && IndexMatches.Count == 0; k--)
            {
                var name = string.Join(' ', words[..k]);
                IndexMatches = (await Project.Desk.SearchIndexesAsync(name, null, 12)).OrderByDescending(r => kind is not null && string.Equals(r.Type, kind.ToString(), StringComparison.OrdinalIgnoreCase) ? 1 : 0).ToList();
                if (IndexMatches.Count > 0) NearName = name;
            }
        }
        // after the search, whose results are choices too
        if (Item is not null) await LoadSharesAsync();
        if (Item is not null && Confirm && Targets is { Length: > 0 })
        {
            try { Plan = await Project.Desk.PlanTogetherAsync(Dataset, Item.String.Id, Targets, Survivor); }
            catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException or ArgumentException) { Message = e.Message; }
        }
    }

    /// <summary>The choice in the panel that is none of the card's candidates: a new local authority.</summary>
    public const string ShareLocal = "@local";
    public const string ShareNothingChosen = "Nothing was chosen, so nothing was decided: every record was left at \"leave it\". Choose who or what a record names, or \"none of these\" to keep it as a local authority.";

    // THE ACTS: each is done by the back end (the API split, piece 3, 2026-12-11), which says what was done and where the desk goes
    // next; the page carries that to the card it lands on.

    /// <summary>
    /// Sends an act to the back end and goes where it says: a card (this one again, or the next of the name), on down the list, or the
    /// list from its front. What it said travels with the redirect; a refusal comes back to the card in the back end's words.
    /// </summary>
    private async Task<IActionResult> DoAsync(long id, string act, DeskAct said, string? fragment = null, string? q = null)
    {
        DeskDone done;
        try { done = await api.DeskActAsync(Reviewer, Dataset, id, act, said, HttpContext.RequestAborted); }
        catch (AlignmentApiException refused) when (refused.Status is HttpStatusCode.NotFound or HttpStatusCode.Conflict or HttpStatusCode.BadRequest or HttpStatusCode.ServiceUnavailable)
        {
            TempData["Flash"] = refused.Message;
            return RedirectToPage(new { dataset = Dataset, method = Method, context = Context, id });
        }
        // two or more of the project's own entities among the ticked are a merge: shown first, done on the reviewer's word. The confirm
        // step lands in view: the page scrolls to it, and a line at the top says it is there (the owner, 2026-11-07: "I'd be lost")
        if (done.ToConfirm is { } toConfirm)
            return RedirectToPage(pageName: null, pageHandler: null, routeValues: new { dataset = Dataset, method = Method, context = Context, id, confirm = true, targets = toConfirm.ToArray(), survivor = said.Survivor, always = said.Always }, fragment: "confirm-together");
        if (done.Said.Length > 0) TempData["Flash"] = done.Said;
        TempData["FlashEntityId"] = done.Entity?.Id;
        TempData["FlashEntityLabel"] = done.Entity?.Label;
        static string One(string x) => x.Replace('\t', ' ').Replace('\n', ' ');
        if (done.Settled is { Count: > 0 } settled) TempData["FlashSettled"] = string.Join('\n', settled.Select(x => $"{x.Id}\t{One(x.Text)}\t{x.Field}"));
        if (done.OfTheName is { } name)
            TempData["FlashName"] = string.Join('\n', new[] { One(name.Name), name.More.ToString() }.Concat(name.Waiting.Select(w => $"{w.Id}\t{One(w.Text)}\t{w.Field}\t{(w.Under ? "under" : "within")}")));
        object route = done.Open is { } open
            ? open == id ? new { dataset = Dataset, method = Method, context = Context, id = open, q } : new { dataset = Dataset, method = Method, context = Context, id = open, just = done.Just, near = done.Near ? true : (bool?)null }
            : done.After is { } after ? new { dataset = Dataset, method = Method, context = Context, after } : new { dataset = Dataset, method = Method, context = Context };
        return done.Open == id && fragment is not null ? RedirectToPage(pageName: null, pageHandler: null, routeValues: route, fragment: fragment) : RedirectToPage(route);
    }

    public Task<IActionResult> OnPostAcceptAsync(long id, string target, string? note, string[]? records, long[]? also) =>
        DoAsync(id, "accept", new DeskAct(Target: target, Note: note, Records: records, Also: also));

    /// <summary>The panel "Give each record its own": every record given a choice is decided as that choice, for itself, in one press.</summary>
    public Task<IActionResult> OnPostShareAsync(long id, string[]? pick, string? note, string? local)
    {
        // a record left at "leave it" posts an empty value, which arrives as null
        var picks = (pick ?? []).Where(p => !string.IsNullOrEmpty(p)).Select(p => p.Split("=>", 2)).Where(p => p.Length == 2 && p[0].Length > 0 && p[1].Length > 0).Select(p => new RecordPick(p[0], p[1])).ToList();
        if (picks.Count == 0)
        {
            TempData["Flash"] = ShareNothingChosen;
            return Task.FromResult<IActionResult>(RedirectToPage(pageName: null, pageHandler: null, routeValues: new { dataset = Dataset, method = Method, context = Context, id }, fragment: "share"));
        }
        return DoAsync(id, "share", new DeskAct(Picks: picks, Note: note, Local: local), q: string.IsNullOrWhiteSpace(Q) ? null : Q);
    }

    public Task<IActionResult> OnPostRecordUndoAsync(long id, long decision) => DoAsync(id, "record-undo", new DeskAct(Decision: decision));

    public Task<IActionResult> OnPostAcceptTogetherAsync(long id, string[]? targets, string? note, string? survivor, bool confirmed, bool always, string? cls = null, string[]? records = null, long[]? also = null) =>
        DoAsync(id, "accept-together", new DeskAct(Targets: targets, Note: note, Survivor: survivor, Confirmed: confirmed, Always: always, Class: cls, Records: records, Also: also));

    public Task<IActionResult> OnPostSameAsAsync(long id, string entity, string? note, string[]? records, long[]? also) =>
        DoAsync(id, "same-as", new DeskAct(Entity: entity, Note: note, Records: records, Also: also));

    /// <summary>Asks the sources for the records named (LoC's and ULAN's among a card's candidates) so that the card can show what each heading was made from; decides nothing.</summary>
    public Task<IActionResult> OnPostWorksAsync(long id, string[]? uris) => DoAsync(id, "fetch", new DeskAct(Uris: uris));

    /// <summary>Kept as a local authority: the string, with the strings ticked as the same thing; or, with records ticked, those records only, on a new local entity.</summary>
    public Task<IActionResult> OnPostLocalAsync(long id, string? label, string? note, string? url, string? cls, string[]? records, long[]? also) =>
        DoAsync(id, "local", new DeskAct(Label: label, Note: note, Url: url, Class: cls, Records: records, Also: also));

    /// <summary>The string is not a name (the owner, 2026-11-22): no entity, and it leaves the queue.</summary>
    public Task<IActionResult> OnPostNotANameAsync(long id, string? reason, string? note, long[]? also) => DoAsync(id, "not-a-name", new DeskAct(Reason: reason, Note: note, Also: also));

    /// <summary>A way out: the record is wrong. The finding is raised, and the card comes back searched for what the text should have read.</summary>
    public Task<IActionResult> OnPostRecordWrongAsync(long id, string kind, string? shouldRead, string? note) =>
        string.IsNullOrWhiteSpace(shouldRead) ? DoAsync(id, "record-wrong", new DeskAct(Kind: kind, Note: note))
            : DoAsync(id, "record-wrong", new DeskAct(Kind: kind, ShouldRead: shouldRead, Note: note), "something-else", shouldRead.Trim());

    /// <summary>A way out for half of a hyphenated name ("Drury" of "Drury--Lowe family").</summary>
    public Task<IActionResult> OnPostJoinHyphenAsync(long id, string name) => DoAsync(id, "join-hyphen", new DeskAct(Name: name));

    /// <summary>A way out: set aside, as different things in different records or with a question. The desk goes on.</summary>
    public Task<IActionResult> OnPostSetAsideAsync(long id, bool mixed, string? text, long[]? also) => DoAsync(id, "set-aside", new DeskAct(Mixed: mixed, Text: text, Also: also));

    /// <summary>A way out: an entity of the project is wrong. A note on the entity; the card stays.</summary>
    public Task<IActionResult> OnPostReportEntityAsync(long id, string entity, string? text) => DoAsync(id, "report-entity", new DeskAct(Entity: entity, Text: text));

    public Task<IActionResult> OnPostOverrideAsync(long id, string target, string? note) => DoAsync(id, "override", new DeskAct(Target: target, Note: note));

    /// <summary>Asks the Library of Congress's records of works about this string's records and keeps what they say; the card then shows it. Decides nothing.</summary>
    public Task<IActionResult> OnPostAskWorksAsync(long id) => DoAsync(id, "ask-works", new DeskAct(), "works-say");

    public Task<IActionResult> OnPostFlagAsync(long id, string text) => DoAsync(id, "note", new DeskAct(Text: text));

    /// <summary>Skip sends the string to the back of the desk's order, kept in the store, so it does not come back to the front next session (the owner, 2026-11-07).</summary>
    public Task<IActionResult> OnPostSkipAsync(long id) => DoAsync(id, "skip", new DeskAct());

    public Task<IActionResult> OnPostUnskipAsync(long id) => DoAsync(id, "unskip", new DeskAct());

    public Task<IActionResult> OnPostUndoAsync(long id) => DoAsync(id, "undo", new DeskAct());
}
