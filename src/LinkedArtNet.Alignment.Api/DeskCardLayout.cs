using Wire = LinkedArtNet.Alignment.Client;

namespace LinkedArtNet.Alignment.Api;

/// <summary>
/// HOW A CARD IS LAID OUT (step 6 (c), 2026-12-11): the order its candidates are shown in, which of them a decided card was decided
/// as, and the map with its lettered markers. Worked out in the workbench's page until now, so that another client of the API would
/// have shown the same card in another order; moved here unchanged. Each rule keeps the note of where it was learned.
/// </summary>
public static class DeskCardLayout
{
    public static Wire.CardLayout? Of(Wire.DeskCard card)
    {
        if (card.Item is not { } item) return null;
        var ev = item.Evidence;
        static bool Live(Wire.CardMember m) => m.Veto != true && m.SetAside != true;
        // a decided card shows what was chosen, not a list of things still to choose from (the owner, 2026-11-15, at "Sandy": the green
        // notice said decided, and the map and the candidates below "suggest there is still work to do")
        var decidedCard = item.LookedAgain is null && item.Decision.Method is not ("queued" or "minted") && card.Plan is null;
        var chosenGroup = decidedCard && item.Entity is not null ? ev.Groups.FirstOrDefault(g => g.Members.Any(m => m.Uri == item.Entity.Id || item.Entity.Equivalents.Any(q => q.Uri == m.Uri))) : null;
        // among candidates level in score, one in the project's home place comes first (seen as a user, 2026-11-23: Birmingham in Alabama
        // above Birmingham in England, for a library in the United Kingdom); the order is otherwise as the evidence has it
        var homePlace = card.HomePlace;
        bool AtHome(Wire.CardGroup g) => !string.IsNullOrWhiteSpace(homePlace) && g.Members.Any(m => Live(m)
            && ((item.Records.TryGetValue(m.Uri, out var hr) && (hr.Parents ?? "").Contains(homePlace, StringComparison.OrdinalIgnoreCase))
                || (item.Entities.TryGetValue(m.Uri, out var hf) && ((hf.Placement ?? "").Contains(homePlace, StringComparison.OrdinalIgnoreCase)
                    || hf.Entity.Equivalents.Any(q => item.Records.TryGetValue(q.Uri, out var er) && (er.Parents ?? "").Contains(homePlace, StringComparison.OrdinalIgnoreCase))))));
        // where the rules counted how much is written of each (their reasons say so) the order is theirs, and the place at home leads only
        // when none abroad outweighs it; elsewhere, among level candidates, the one at home leads (seen as a user, 2026-11-24: "New York",
        // in 1,194 records, led by New York in Lincolnshire, and the map opened on Lincolnshire)
        // WHERE THE RULES THEMSELVES SAY PROMINENCE DOES NOT SEPARATE THE CANDIDATES, it does not order them either, and the place at
        // home leads (the second usability run, 2026-12-13: Bangor in Maine first and Gwynedd eleventh, Gloucestershire before Dorset
        // for Sherborne). Counted 2026-12-14 on one project whose home is the United Kingdom: of 181 waiting place cards 24 had a place
        // abroad first with a British one below; read against their publishers, some 21 are British (Falmouth Art Gallery under
        // Falmouth, Kentucky), two or three abroad (Launceston, Tasmania), and in four the FIRST British place is not the right one
        // (Hatfield, Whitby): the order brings the country up, the reader still chooses. The rules' order stands only where they
        // found one place the prominent one, or the string says where it is ("Christchurch, N.Z.")
        var rulesOrdered = ev.Reading?.Qualifier is not null || ev.Groups.Any(g => g.Members.Any(m => (m.Reason ?? "").Contains("the prominent one", StringComparison.Ordinal)));
        // a record whose own source cites a record of this string leads, whatever its score
        bool Cited(Wire.CardGroup g) => g.Members.Any(m => Live(m) && card.NamesRecord.ContainsKey(m.Uri));
        // on sale catalogues, an auction house among level candidates before the painters of its name
        bool House(Wire.CardGroup g) => card.SaleCatalogues && g.Members.Any(m => Live(m) && item.Records.TryGetValue(m.Uri, out var hr2) && hr2.AuctionHouse);
        // IN A FIELD THAT NAMES BODIES, A BODY STANDS BEFORE A PERSON (the owner, 2026-12-12, at "Penguin" the publisher: the first candidate
        // was LoC's runner nicknamed Penguin, whose other form matches the string exactly, 1.00, above "Penguin (Firm)" at 0.97 for its
        // bracket: "a category mistake"). Counted on pmc-2026 that day (reports/q-penguin.sql): a person first with a body below on 137
        // waiting publisher cards and 37 corporate-author cards; of 30 read the body was right on some 22, the person on 3, all three
        // written "Mr ..." (auctioneers). So: where the string is read as a body's first, and is not written with a person's title, a
        // candidate that is a body and scores 0.90 or more comes before the candidates that are persons alone. The order only: no score
        // changes and nothing is decided by it
        var bodysField = ev.Reading?.Classes is { Count: > 0 } readAs && readAs[0] == "Group"
            && !System.Text.RegularExpressions.Regex.IsMatch(item.String.Text, @"^\s*(Mr|Mrs|Miss|Messrs|Sir|Dr|Lord|Lady)\b\.?\s", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        string? ClassOf(Wire.CardMember m) => item.Records.TryGetValue(m.Uri, out var cr) ? cr.Type : item.Entities.TryGetValue(m.Uri, out var ce) ? ce.Entity.Class : null;
        bool Body(Wire.CardGroup g) => g.Score >= 0.90 && g.Members.Any(m => Live(m) && ClassOf(m) == "Group");
        bool PersonsAlone(Wire.CardGroup g) => g.Members.Any(Live) && g.Members.Where(Live).All(m => ClassOf(m) == "Person");
        var bodiesLead = bodysField && ev.Groups.Any(Body) && ev.Groups.Any(PersonsAlone);
        // THE ONE A LIBRARY'S RECORD OF THE WORK NAMES COMES NEXT, where its heading is dated or qualified and does not stand for several
        // people. Counted three ways in December 2026: the owner chose it 51 times of 62 from the works lists; a researched read found a
        // dated heading right 43 times of 44, a bare one 23 of 34; and a new user met "the highlighted first candidate is usually wrong"
        // on about 30 cards of 50, the candidate the work names never sorted first (a cabinetmaker dead in 1773 led the card of a book
        // of 2013). A bare heading the work names keeps its place and its tag. The order only: no score changes, nothing is decided
        var workNames = card.WorksSay.Where(w => w.MayBe && !w.CatchAll && System.Text.RegularExpressions.Regex.IsMatch(w.AgentLabel ?? "", @"\d{3,4}|\(")).Select(w => w.AgentUri).ToHashSet(StringComparer.Ordinal);
        bool WorkNamed(Wire.CardGroup g) => workNames.Count == 1 && g.Members.Any(m => Live(m) && workNames.Contains(m.Uri));
        // a group that is only placeholders awaiting review carries nothing to choose: it never leads and is never marked out (the same
        // run: an empty placeholder tinted as the leader at "1.00 same name", at "The Stationery Office")
        bool Empty(Wire.CardGroup g) => g.Members.Where(Live).Any() && g.Members.Where(Live).All(m => item.Entities.TryGetValue(m.Uri, out var pf) && pf.IsPlaceholder);
        // what today's rules would take, where they would decide the card, is shown first and marked out: the notice says "it would
        // be accepted", and the reader looks at the first candidate for which
        var wouldTake = item.WouldTake.ToHashSet(StringComparer.Ordinal);
        bool Taken(Wire.CardGroup g) => wouldTake.Count > 0 && g.Members.Any(m => Live(m) && wouldTake.Contains(m.Uri));
        // AMONG LEVEL CANDIDATES, ONE LONG DEAD STANDS BEHIND WHERE ANOTHER WAS ALIVE AT THE RECORDS' DATES (the owner's word, 2026-12-14,
        // after a count: of 5,257 waiting author cards 393 showed first a candidate dead more than 25 years before the first record,
        // and on 231 one alive at the records' dates stood level below; "Smith, Sydney (editor)" of 2013 led by the wit of 1771-1845,
        // the one born in 1980 eleventh). Where none alive is level the dead one keeps its place: the author of a reprint. The order
        // only: no score changes, nothing is decided by it
        // AND THE ONE ALIVE THEN LEADS THE LEVEL ONES, all other things being equal (the owner, 2026-12-14, at the same card: the wit
        // gone back, the one born in 1980 still stood fifth behind a man dead nineteen years, an undated heading and two more)
        var longDead = card.LongDead.ToHashSet(StringComparer.Ordinal); var aliveThen = card.AliveAtRecords.ToHashSet(StringComparer.Ordinal);
        bool AliveThen(Wire.CardGroup g) => g.Members.Any(m => Live(m) && aliveThen.Contains(m.Uri));
        bool Dead(Wire.CardGroup g) => !AliveThen(g) && g.Members.Any(m => Live(m) && longDead.Contains(m.Uri));
        var deadStandBack = ev.Groups.Any(AliveThen);
        var inOrder = ev.Groups.Select((g, i) => (g, i)).OrderByDescending(x => Taken(x.g) ? 1 : 0).ThenByDescending(x => Empty(x.g) ? 0 : 1).ThenByDescending(x => Cited(x.g) ? 1 : 0).ThenByDescending(x => WorkNamed(x.g) ? 1 : 0).ThenByDescending(x => bodiesLead && Body(x.g) ? 1 : 0).ThenByDescending(x => Math.Round(x.g.Score, 2)).ThenByDescending(x => !deadStandBack ? 1 : Dead(x.g) ? 0 : AliveThen(x.g) ? 2 : 1).ThenByDescending(x => House(x.g) ? 1 : 0).ThenByDescending(x => !rulesOrdered && AtHome(x.g) ? 1 : 0).ThenBy(x => x.i).Select(x => x.g).ToList();
        var shownGroups = chosenGroup is null ? inOrder : ev.Groups.Where(g => ReferenceEquals(g, chosenGroup)).Concat(ev.Groups.Where(g => !ReferenceEquals(g, chosenGroup))).ToList();

        // the map (the owner, 2026-11-08): namesake places side by side on one map, since seeing the St Iveses apart is how a person picks
        // the right one; a marker per placed candidate, labelled with the record's label and its placement, the best group's markers emphasised
        var points = new List<Wire.MapPoint>();
        var unplaced = new List<string>();
        var bestGroup = chosenGroup ?? ev.Groups.FirstOrDefault(g => g.Members.Any(Live));
        // each group that reaches the map has a letter, on its markers and at the head of its card, so that a card and its place can be
        // found from each other (the owner, 2026-11-14, at "Donnington": five namesakes, the labels over one another, and nothing to say
        // which card is which pin)
        var pins = new Dictionary<Wire.CardGroup, string>(ReferenceEqualityComparer.Instance);
        string PinOf(Wire.CardGroup g)
        {
            if (!pins.TryGetValue(g, out var pin)) pins[g] = pin = pins.Count < 26 ? ((char)('A' + pins.Count)).ToString() : (pins.Count + 1).ToString();
            return pin;
        }
        string Named(Wire.CardEntity e)
        {
            var f = item.Entities.Values.FirstOrDefault(x => x.Entity.Id == e.Id);
            return (e.Label ?? e.Id) + (f?.Placement is { } p ? $" ({p})" : "");
        }
        foreach (var g in shownGroups)
            foreach (var m in g.Members)
            {
                item.Records.TryGetValue(m.Uri, out var rec);
                item.Entities.TryGetValue(m.Uri, out var ef);
                var isPlace = ef?.Entity.Class == "place" || rec?.Type == "Place";
                var label = ef is not null ? Named(ef.Entity) : (m.Label ?? rec?.Label ?? m.Uri);
                if (ef is null && rec?.ParentString is { } parents)
                    label += " (" + string.Join(", ", parents.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).Take(2)) + ")";
                // not on the map is said of a candidate none of whose records is on it: the project's New York (N.Y.) was named as missing
                // while the gazetteer's record in its own group stood on the map (seen as a user, 2026-11-24)
                if (item.Placed is null || !item.Placed.TryGetValue(m.Uri, out var at)) { if (isPlace && !g.Members.Any(o => item.Placed is not null && item.Placed.ContainsKey(o.Uri))) unplaced.Add(label); continue; }
                if (at.Near is not null) label += $", near {at.Near}";
                if (at.Via is not null) label += $" (the coordinates of {at.Via})";
                // a borrowed marker is drawn only when the group has none of its own: LoC's "Madison (Wis.)" at the coordinates of TGN's
                // Madison lay over that record's own marker and made it look approximate (the owner's card, 2026-11-15)
                if (at.Approximate && g.Members.Any(o => !ReferenceEquals(o, m) && item.Placed is not null && item.Placed.TryGetValue(o.Uri, out var own) && !own.Approximate)) continue;
                points.Add(new Wire.MapPoint(at.Lat, at.Long, label, ReferenceEquals(g, bestGroup) && Live(m), at.Approximate, m.Source, PinOf(g), shownGroups.Count > 0 && AtHome(shownGroups[0]) && AtHome(g)));
            }
        int IndexOf(Wire.CardGroup g) { for (var i = 0; i < ev.Groups.Count; i++) if (ReferenceEquals(ev.Groups[i], g)) return i; return -1; }
        // WHY THE FIRST LEADS, and whether it is marked out. A box round the first of several level on their spelling alone said "this
        // one" of whichever sorted first, and a tired hand pressed it (the same usability run). So the first is marked out only where
        // something beyond the name puts it there, or where no other live candidate is level with it
        var firstLive = shownGroups.FirstOrDefault(g => g.Members.Any(Live));
        var leads = chosenGroup is not null || firstLive is null ? null : Taken(firstLive) ? "rules" : Cited(firstLive) ? "cited" : WorkNamed(firstLive) ? "work" : bodiesLead && Body(firstLive) ? "body" : null;
        var level = firstLive is null ? 0 : ev.Groups.Count(g => g.Members.Any(Live) && Math.Abs(g.Score - firstLive.Score) < 0.005);
        var highlight = chosenGroup is not null || leads is "cited" or "work" or "rules" || (level <= 1 && firstLive is not null && !Empty(firstLive));
        return new Wire.CardLayout([.. shownGroups.Select(IndexOf)], chosenGroup is null ? null : IndexOf(chosenGroup),
            [.. ev.Groups.Select(g => pins.TryGetValue(g, out var letter) ? letter : null)], points, [.. unplaced.Distinct().Take(6)], bodiesLead && chosenGroup is null, leads, highlight);
    }
}
