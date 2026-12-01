using LinkedArtNet.Alignment.Authorities;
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
public sealed class ReviewModel(ProjectServices services, ProjectAccess access) : ProjectPageModel(services, access)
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

    public Task<IActionResult> OnPostAcceptAsync(long id, string target, string? note, string[]? records, long[]? also) =>
        records is { Length: > 0 } ? ByRecord(id, records, target, note)
        : Act(id, async () => ("Accepted.", await Project.Desk.AcceptAsync(Dataset, id, target, Reviewer, note)), also);

    /// <summary>Records were ticked: they are decided, each for itself, and the string is not; the card comes back to show it (design doc 12 section 14.3).</summary>
    private async Task<IActionResult> ByRecord(long id, string[] records, string target, string? note)
    {
        try
        {
            var (entity, n, all) = await Project.Desk.DecideRecordsAsync(Dataset, id, records, target, Reviewer, note, HttpContext.RequestAborted);
            var said = $"{n} record{(n == 1 ? "" : "s")} decided as {entity.Label}, for {(n == 1 ? "that record" : "those records")} only.";
            return all
                ? Flash(said + " Every record of this string now has its own decision, so the string has left the queue.", new { dataset = Dataset, method = Method, context = Context, after = id }, entity)
                : Flash(said + " " + await StillToDecideAsync(id), new { dataset = Dataset, method = Method, context = Context, id }, entity);
        }
        catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException or ArgumentException) { return Flash(e.Message, new { dataset = Dataset, method = Method, context = Context, id }); }
    }

    /// <summary>How far a string decided record by record has got, in words for the banner: the order of the presses does not matter, and the card says so (the owner, 2026-11-27: "my concern would be which way round to do it").</summary>
    private async Task<string> StillToDecideAsync(long id)
    {
        var total = await Services.Store.RecordCountAsync(id, HttpContext.RequestAborted);
        var have = (await Services.Store.RecordDecisionsForStringAsync(id, HttpContext.RequestAborted)).Select(d => d.System + "|" + d.RecordId).Distinct().Count();
        var left = Math.Max(total - have, 0);
        return $"{have} of this string's {total} records {(have == 1 ? "has" : "have")} a decision of {(have == 1 ? "its" : "their")} own now; the other {(left == 1 ? "one waits" : left + " wait")} here. Decide {(left == 1 ? "it" : "them")} the same way, in any order: each record's decision stands by itself.";
    }

    /// <summary>The choice in the panel that is none of the card's candidates: a new local authority.</summary>
    public const string ShareLocal = "@local";
    public const string ShareNothingChosen = "Nothing was chosen, so nothing was decided: every record was left at \"leave it\". Choose who or what a record names, or \"none of these\" to keep it as a local authority.";

    /// <summary>The panel "Give each record its own": every record given a choice is decided as that choice, for itself, in one press.</summary>
    public async Task<IActionResult> OnPostShareAsync(long id, string[]? pick, string? note, string? local)
    {
        // a record left at "leave it" posts an empty value, which arrives as null
        var chosen = (pick ?? []).Where(p => !string.IsNullOrEmpty(p)).Select(p => p.Split("=>", 2)).Where(p => p.Length == 2 && p[0].Length > 0 && p[1].Length > 0).GroupBy(p => p[1], p => p[0], StringComparer.Ordinal).ToList();
        if (chosen.Count == 0) return FlashAt(ShareNothingChosen, new { dataset = Dataset, method = Method, context = Context, id }, "share");
        try
        {
            var said = new List<string>();
            var everyOne = false;
            Entity? last = null;
            foreach (var g in chosen)
            {
                // "none of these": the records so chosen are kept together on one new local authority of the string's name, as "Keep as a
                // local authority" does with records ticked (the owner, 2026-11-27: the last record had no right candidate, and the panel
                // came back for ever)
                var target = g.Key == ShareLocal ? (await Project.Desk.NewLocalAsync(Dataset, id, local, null, HttpContext.RequestAborted)).Id : g.Key;
                var (entity, n, all) = await Project.Desk.DecideRecordsAsync(Dataset, id, g.Distinct(StringComparer.Ordinal).ToList(), target, Reviewer, note, HttpContext.RequestAborted);
                said.Add($"{n} as {entity.Label}");
                everyOne = all; last = entity; note = null;
            }
            var total = chosen.Sum(g => g.Distinct(StringComparer.Ordinal).Count());
            var message = $"{total} record{(total == 1 ? "" : "s")} decided, each for itself: {string.Join("; ", said)}.";
            return everyOne
                ? Flash(message + " Every record of this string now has its own decision, so the string has left the queue.", new { dataset = Dataset, method = Method, context = Context, after = id }, last)
                : Flash(message + " " + await StillToDecideAsync(id), new { dataset = Dataset, method = Method, context = Context, id, q = string.IsNullOrWhiteSpace(Q) ? null : Q }, last);
        }
        catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException or ArgumentException) { return Flash(e.Message, new { dataset = Dataset, method = Method, context = Context, id }); }
    }

    public async Task<IActionResult> OnPostRecordUndoAsync(long id, long decision)
    {
        var undone = await Project.Desk.UndoRecordDecisionAsync(Dataset, id, decision, HttpContext.RequestAborted);
        return Flash(undone ? "That record's own decision is taken back; the string's decision stands for it again." : "Nothing to undo.", new { dataset = Dataset, method = Method, context = Context, id });
    }

    public async Task<IActionResult> OnPostAcceptTogetherAsync(long id, string[]? targets, string? note, string? survivor, bool confirmed, bool always, EntityClass? cls = null, string[]? records = null, long[]? also = null)
    {
        // a group's tick carries its members' URIs in one value, space-joined (the group is the card, 2026-11-06)
        var all = (targets ?? []).SelectMany(t => t.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)).Distinct(StringComparer.Ordinal).ToArray();
        if (all.Length == 0) return Flash("Tick the records that are the thing first.", new { dataset = Dataset, method = Method, context = Context, id });
        // records ticked: decided for themselves onto the group's entity of the project, or its first record
        if (records is { Length: > 0 }) return await ByRecord(id, records, all.FirstOrDefault(Project.Scheme.Owns) ?? all[0], note);
        // two or more of the project's own entities among the ticked are a merge: shown first, done on the reviewer's word. Entities, not
        // URIs: two rows for one entity (a merge since the evidence was written) are no merge (the owner, 2026-11-06, sent to a confirm
        // step with one entity on it)
        var merging = false;
        if (all.Count(Project.Scheme.Owns) > 1 && !confirmed)
        {
            try { merging = (await Project.Desk.PlanTogetherAsync(Dataset, id, all, survivor)).Merging.Count > 0; }
            catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException or ArgumentException) { return Flash(e.Message, new { dataset = Dataset, method = Method, context = Context, id }); }
            // the confirm step lands in view: the page scrolls to it, and a line at the top says it is there (the owner, 2026-11-07: "I'd be lost")
            if (merging) return RedirectToPage(pageName: null, pageHandler: null, routeValues: new { dataset = Dataset, method = Method, context = Context, id, confirm = true, targets = all, survivor, always }, fragment: "confirm-together");
        }
        return await Act(id, async () =>
        {
            var entity = await Project.Desk.AcceptTogetherAsync(Dataset, id, all, Reviewer, note, survivor, mergeOurs: true, always, cls);
            var message = confirmed ? $"Merged and accepted together: {entity.Label}, with {entity.Equivalents.Count} identifiers." : $"Accepted together, with {entity.Equivalents.Count} identifiers.";
            return (always ? message + " This spelling will always mean it in this field." : message, entity);
        }, also);
    }

    public Task<IActionResult> OnPostSameAsAsync(long id, string entity, string? note, string[]? records, long[]? also) =>
        records is { Length: > 0 } ? ByRecord(id, records, entity, note)
        : Act(id, async () => ("Accepted: the same as the project's entity.", await Project.Desk.SameAsAsync(Dataset, id, entity, Reviewer, note)), also);

    /// <summary>Pulls the records named (LoC's and ULAN's among a card's candidates, twelve at most) so that the card can show what each heading was made from; decides nothing.</summary>
    public async Task<IActionResult> OnPostWorksAsync(long id, string[]? uris)
    {
        var failed = 0;
        foreach (var uri in (uris ?? []).Where(LinkedArtNet.Alignment.Authorities.SourcePull.CanPull).Distinct().Take(12))
        {
            try { if ((await Project.Pull.PullAsync(uri, HttpContext.RequestAborted)).Error is not null) failed++; }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException or InvalidOperationException) { failed++; }
        }
        TempData["Flash"] = failed == 0 ? "Fetched: each candidate now says what its heading was made from, where its source says." : $"Fetched, but {failed} could not be reached just now.";
        return RedirectToPage(new { dataset = Dataset, method = Method, context = Context, id });
    }

    /// <summary>Kept as a local authority: the string, with the strings ticked as the same thing; or, with records ticked, those records only, on a new local entity (the ticks are honoured as Accept honours them: 2026-11-27).</summary>
    public async Task<IActionResult> OnPostLocalAsync(long id, string? label, string? note, string? url, EntityClass? cls, string[]? records, long[]? also)
    {
        if (records is not { Length: > 0 })
            return await Act(id, async () => (string.IsNullOrWhiteSpace(url) ? "Kept as a local authority." : "Kept as a local authority, with the URL as its identifier.", await Project.Desk.KeepLocalAsync(Dataset, id, Reviewer, label, note, url, cls)), also);
        if (!string.IsNullOrWhiteSpace(url)) return Flash("With records ticked, keep them as a local authority first; its identifier is added on the entity's page.", new { dataset = Dataset, method = Method, context = Context, id });
        try { return await ByRecord(id, records, (await Project.Desk.NewLocalAsync(Dataset, id, label, cls, HttpContext.RequestAborted)).Id, note); }
        catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException or ArgumentException) { return Flash(e.Message, new { dataset = Dataset, method = Method, context = Context, id }); }
    }

    /// <summary>The string is not a name (the owner, 2026-11-22): no entity, and it leaves the queue. The reason is one of two, and the desk goes on.</summary>
    public async Task<IActionResult> OnPostNotANameAsync(long id, string? reason, string? note, long[]? also)
    {
        var with = 0;
        try
        {
            await Project.Curation.NotANameAsync(Dataset, id, Reviewer, reason ?? "", note, HttpContext.RequestAborted);
            // the strings ticked as the same thing written another way are not names either, in the one act
            foreach (var other in (also ?? []).Distinct().Where(x => x != id)) { await Project.Curation.NotANameAsync(Dataset, other, Reviewer, reason ?? "", note, HttpContext.RequestAborted); with++; }
        }
        catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException or ArgumentException) { return Flash(e.Message, new { dataset = Dataset, method = Method, context = Context, id }); }
        return Flash((reason == CurationService.NothingKnown
            ? "Decided: not a name, the cataloguer's way of saying nothing is known. No entity stands for it."
            : "Decided: not a name, and its record wants fixing. No entity stands for it.") + (with == 0 ? "" : $" {with} more string{(with == 1 ? "" : "s")} decided with it."), new { dataset = Dataset, method = Method, context = Context, after = id });
    }

    /// <summary>A way out: the record is wrong. The finding is raised, and the card comes back searched for what the text should have read.</summary>
    public async Task<IActionResult> OnPostRecordWrongAsync(long id, string kind, string? shouldRead, string? note)
    {
        int raised;
        try { raised = await Project.Desk.RecordWrongAsync(Dataset, id, Reviewer, kind, shouldRead, note, HttpContext.RequestAborted); }
        catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException or ArgumentException) { return Flash(e.Message, new { dataset = Dataset, method = Method, context = Context, id }); }
        var said = raised == 0 ? "Already on the cataloguers' list for this." : $"Logged for the cataloguers, on {raised} record{(raised == 1 ? "" : "s")}.";
        return string.IsNullOrWhiteSpace(shouldRead)
            ? Flash(said + " The string is still to decide.", new { dataset = Dataset, method = Method, context = Context, id })
            : FlashAt(said + $" Now choose what it should have been, from the results for \"{shouldRead.Trim()}\" below.", new { dataset = Dataset, method = Method, context = Context, id, q = shouldRead.Trim() }, "something-else");
    }

    /// <summary>
    /// A way out for half of a hyphenated name ("Drury" of "Drury--Lowe family"): the name is kept as the reviewer's, every heading that
    /// carries it is read again with it joined and decided now, and the fragment goes with its card. The desk goes on.
    /// </summary>
    public async Task<IActionResult> OnPostJoinHyphenAsync(long id, string name)
    {
        var part = await Services.Store.GetSourceStringAsync(id, HttpContext.RequestAborted);
        if (part is null || part.Dataset != Dataset) return NotFound();
        var resplit = new HeadingResplit(Services.Store);
        if (!(await resplit.ProposedJoinsAsync(part, HttpContext.RequestAborted)).Any(j => string.Equals(j.Name, name, StringComparison.OrdinalIgnoreCase)))
            return Flash("That name is not one this string's headings would make.", new { dataset = Dataset, method = Method, context = Context, id });
        var read = await resplit.JoinNameAsync(Dataset, name, Reviewer, Project.Reconciler, HttpContext.RequestAborted);
        var gone = await Services.Store.GetSourceStringAsync(id, HttpContext.RequestAborted) is null;
        var said = $"\"{name}\" is kept as one name: {read} heading{(read == 1 ? "" : "s")} read again with it joined.";
        return gone
            ? Flash(said + " This string was only its half, and has gone from the desk.", new { dataset = Dataset, method = Method, context = Context, after = id })
            : Flash(said + " Other headings still carry this string, so it stays.", new { dataset = Dataset, method = Method, context = Context, id });
    }

    /// <summary>A way out: set aside, as different things in different records or with a question. The desk goes on.</summary>
    public async Task<IActionResult> OnPostSetAsideAsync(long id, bool mixed, string? text, long[]? also)
    {
        try
        {
            await Project.Desk.SetAsideAsync(Dataset, id, Reviewer, mixed, text, HttpContext.RequestAborted);
            foreach (var other in (also ?? []).Distinct().Where(x => x != id)) await Project.Desk.SetAsideAsync(Dataset, other, Reviewer, mixed, text, HttpContext.RequestAborted);
        }
        catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException or ArgumentException) { return Flash(e.Message, new { dataset = Dataset, method = Method, context = Context, id }); }
        return Flash(mixed ? "Set aside: it wants deciding record by record. It is on the Set aside list." : "Set aside with your question. It is on the Set aside list.", new { dataset = Dataset, method = Method, context = Context });
    }

    /// <summary>A way out: an entity of the project is wrong. A note on the entity; the card stays.</summary>
    public async Task<IActionResult> OnPostReportEntityAsync(long id, string entity, string? text)
    {
        try
        {
            var reported = await Project.Desk.ReportEntityAsync(Dataset, id, entity, Reviewer, text, HttpContext.RequestAborted);
            return Flash($"\"{reported.Label}\" reported as wrong, with your note on it. It is on the Set aside list. The string is still to decide.", new { dataset = Dataset, method = Method, context = Context, id }, reported);
        }
        catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException or ArgumentException) { return Flash(e.Message, new { dataset = Dataset, method = Method, context = Context, id }); }
    }

    public Task<IActionResult> OnPostOverrideAsync(long id, string target, string? note) =>
        Act(id, async () => ("Override saved and applied.", await Project.Desk.OverrideAsync(Dataset, id, target, Reviewer, note)));

    /// <summary>
    /// Asks the Library of Congress's records of works about this string's records (a few, three seconds a call) and keeps what they
    /// say; the card then shows it. Decides nothing.
    /// </summary>
    public async Task<IActionResult> OnPostAskWorksAsync(long id)
    {
        if (await Project.Desk.GetAsync(id) is not { } card || card.String.Dataset != Dataset) return NotFound();
        var asked = await new WorkLookup(Services.Store).AskAsync(card.String, 3, HttpContext.RequestAborted);
        return FlashAt(asked == 0 ? "Every record of this string has been asked about already." : $"Asked the Library of Congress's records of works about {asked} record{(asked == 1 ? "" : "s")} of this string; what they say is below.",
            new { dataset = Dataset, method = Method, context = Context, id }, "works-say");
    }

    public async Task<IActionResult> OnPostFlagAsync(long id, string text)
    {
        if (!string.IsNullOrWhiteSpace(text)) await Project.Desk.FlagAsync(Dataset, id, Reviewer, text.Trim());
        return Flash("Note added.", new { dataset = Dataset, method = Method, context = Context, id });
    }

    /// <summary>Skip sends the string to the back of the desk's order, kept in the store, so it does not come back to the front next session (the owner, 2026-11-07).</summary>
    public async Task<IActionResult> OnPostSkipAsync(long id)
    {
        try { await Project.Desk.SkipAsync(Dataset, id); }
        catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException) { return Flash(e.Message, new { dataset = Dataset, method = Method, context = Context, id }); }
        // from the front: the skipped string is now at the back, and the next unskipped one is the desk's next
        return RedirectToPage(new { dataset = Dataset, method = Method, context = Context });
    }

    public async Task<IActionResult> OnPostUnskipAsync(long id)
    {
        try { await Project.Desk.UnskipAsync(Dataset, id); }
        catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException) { return Flash(e.Message, new { dataset = Dataset, method = Method, context = Context, id }); }
        return Flash("Back in its place.", new { dataset = Dataset, method = Method, context = Context, id });
    }

    public async Task<IActionResult> OnPostUndoAsync(long id)
    {
        Decision? restored;
        try { restored = await Project.Desk.UndoAsync(Dataset, id); }
        catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException) { return Flash(e.Message, new { dataset = Dataset, method = Method, context = Context, id }); }
        return Flash(restored is null ? "Nothing to undo." : $"Undone; the earlier decision ({restored.Method}) stands again.", new { dataset = Dataset, method = Method, context = Context, id });
    }

    /// <summary>A flash that lands at a part of the page, where what it speaks of is.</summary>
    private IActionResult FlashAt(string message, object routeValues, string fragment)
    {
        TempData["Flash"] = message;
        return RedirectToPage(pageName: null, pageHandler: null, routeValues: routeValues, fragment: fragment);
    }

    private async Task<IActionResult> Act(long id, Func<Task<(string Message, Entity Entity)>> action, long[]? also = null)
    {
        // the queued strings whose placeholders stand among this card's candidates, read before the card is decided: a spelling near
        // enough to be offered is the next thing to settle (seen as a user, 2026-11-20: after "Allen and Unwin" the desk left "Allen and
        // Unwin [etc.]", a candidate on that card, and went on down the list)
        List<DecidedString> cardmates = [];
        var correcting = false;
        string? named = null;
        if (await Project.Desk.GetAsync(id) is { } card && card.String.Dataset == Dataset)
        {
            // a string that was not waiting is being corrected: the person wants to see the card they changed, not the queue
            // (seen as a user, 2026-11-22, moving "Charterhouse": the desk went on to a string of the queue)
            correcting = card.Decision.Method is not (DecisionMethod.Queued or DecisionMethod.Minted);
            named = Project.Reconciler.Read(card.String).Text;
            cardmates = card.Evidence.Groups.SelectMany(g => g.Members).Where(m => m.IsStore && card.Entities.TryGetValue(m.Uri, out var f) && f.IsPlaceholder)
                .SelectMany(m => card.Entities[m.Uri].Strings).Where(x => x.String.Id != id && x.Decision.Method == DecisionMethod.Queued).DistinctBy(x => x.String.Id).ToList();
        }
        (string Message, Entity Entity) done;
        try { done = await action(); }
        catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException or ArgumentException)
        {
            return Flash(e.Message, new { dataset = Dataset, method = Method, context = Context, id });
        }
        // the desk finishes a name before it leaves it: the other queued strings under this one's name come next, in list order, and only
        // then the list goes on (the owner, 2026-11-06, after the first merge at "Chris Beetles Ltd")
        // the strings ticked as the same thing written another way are decided with it, in the one act
        var with = 0;
        foreach (var other in (also ?? []).Distinct().Where(x => x != id))
        {
            try { await Project.Desk.SameAsAsync(Dataset, other, done.Entity.Id, Reviewer, $"decided with string {id}, as the same thing"); with++; }
            catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException or ArgumentException) { }
        }
        if (with > 0) done = (done.Message + $" {with} more string{(with == 1 ? "" : "s")} decided with it.", done.Entity);
        if (correcting) return Flash(done.Message + " This card shows it as it now stands.", new { dataset = Dataset, method = Method, context = Context, id }, done.Entity);
        // what the act has settled besides: the strings still waiting under this name, and the spellings that were among the card's
        // candidates, are looked at again as a run's second pass looks at them, and those the rules now decide are decided, each
        // named in the banner so that it can be opened and undone (the owner, 2026-12-01: a subject heading of the firm he had just
        // accepted and merged still waited, though the rules would by then have matched it; "as long as it reports what it just did
        // clearly, the user can see and decide whether to undo the automatic actions")
        var settledNow = new List<string>();
        foreach (var waiting in (await Project.Desk.SiblingsAsync(Dataset, id, done.Entity)).Concat(cardmates).DistinctBy(x => x.String.Id).Take(25))
        {
            try
            {
                if (await Project.Desk.GetAsync(waiting.String.Id) is not { Decision.Method: DecisionMethod.Queued }) continue;
                // only onto the entity just decided, and only a string whose field may name a thing of its kind: "Chris Beetles" as a
                // personal author is not settled onto the firm of the name because the firm's records carry a vote there; the desk goes
                // to that card, as it always did (the workbench's own test of the desk, which this first broke)
                var would = await Project.Reconciler.EvaluateAsync(Dataset, waiting.String, ct: HttpContext.RequestAborted);
                var onIt = would.Outcome == Outcome.MatchedStore ? would.StoreMatch?.Id == done.Entity.Id
                    : would.Outcome == Outcome.Accepted && would.TargetUris.Any(u => u == done.Entity.Id || done.Entity.Equivalents.Any(q => q.Uri == u));
                var makersField = Project.Reconciler.Options.Contexts.TryGetValue(waiting.String.Context, out var itsRule) && itsRule.NamesMakers;
                if (!onIt || !Project.Reconciler.Read(waiting.String).Classes.Contains(done.Entity.Class) || (makersField && done.Entity.Class != EntityClass.Person)) continue;
                var again = await Project.Reconciler.ReconsiderQueuedAsync(Dataset, waiting.String, ct: HttpContext.RequestAborted);
                if (again.Outcome is Outcome.MatchedStore or Outcome.Accepted)
                    settledNow.Add($"{waiting.String.Id}\t{waiting.String.Raw.Replace('\t', ' ').Replace('\n', ' ')}\t{Project.Manifest.FieldName(waiting.String.Context)}");
            }
            catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException or ArgumentException) { }
        }
        if (settledNow.Count > 0) TempData["FlashSettled"] = string.Join('\n', settledNow);
        var siblings = await Project.Desk.SiblingsAsync(Dataset, id, done.Entity);
        // what of the name still waits, said on the page the act lands on: those under the name (the desk goes to them next) and
        // the waiting strings that carry the name within them, found as the project's search finds them (without accents, the name
        // turned round, a role or a date after it, "The" before it). A name of fewer than five letters is in too many strings to say.
        if (named is { Length: >= 5 })
        {
            const int Shown = 12;
            static string Line(SourceString s, string field, bool under) => $"{s.Id}\t{s.Raw.Replace('\t', ' ').Replace('\n', ' ')}\t{field}\t{(under ? "under" : "within")}";
            var lines = siblings.Select(x => Line(x.String, Project.Manifest.FieldName(x.String.Context), true)).ToList();
            var seen = siblings.Select(x => x.String.Id).Append(id).ToHashSet();
            var within = new List<SourceString>();
            foreach (var text in new[] { named, done.Entity.Label }.OfType<string>().Where(t => t.Length >= 5).Distinct(StringComparer.OrdinalIgnoreCase))
                foreach (var hit in await Services.Store.SearchStringsAsync(Dataset, text, 60, HttpContext.RequestAborted))
                    if (hit.Method == DecisionMethod.Queued && seen.Add(hit.String.Id)) within.Add(hit.String);
            lines.AddRange(within.Select(s => Line(s, Project.Manifest.FieldName(s.Context), false)));
            TempData["FlashName"] = string.Join('\n', new[] { named.Replace('\n', ' '), Math.Max(0, lines.Count - Shown).ToString() }.Concat(lines.Take(Shown)));
        }
        if (siblings.Count == 0)
        {
            foreach (var mate in cardmates)
            {
                // still waiting, the decision just made not having settled it too
                if (await Project.Desk.GetAsync(mate.String.Id) is not { Decision.Method: DecisionMethod.Queued }) continue;
                return Flash($"{done.Message} Next: \"{mate.String.Raw}\" in {mate.String.Context}, a spelling that was among that card's candidates.", new { dataset = Dataset, method = Method, context = Context, id = mate.String.Id, just = done.Entity.Id, near = true }, done.Entity);
            }
            return Flash(done.Message, new { dataset = Dataset, method = Method, context = Context, after = id }, done.Entity);
        }
        var next = siblings[0];
        var more = siblings.Count - 1;
        return Flash($"{done.Message} Next: \"{next.String.Raw}\" in {next.String.Context}, also under this name{(more == 0 ? "" : $" ({more} more)")}.", new { dataset = Dataset, method = Method, context = Context, id = next.String.Id, just = done.Entity.Id }, done.Entity);
    }
}
