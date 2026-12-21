using LinkedArtNet.Agents;
using LinkedArtNet.Alignment.Authorities;
using LinkedArtNet.Alignment.Store;

namespace LinkedArtNet.Alignment.Reconciliation;

/// <summary>How strings in one context are read: what they may name, and whether the agent-string parser separates the name from dates, roles and honorifics first.</summary>
/// <param name="Classes">The entity classes a string in this context may name, in order of preference; the first is what a new entity is minted as, and the agent parser's reading of the kind moves that class to the front.</param>
/// <param name="AgentProfile">The agent parser profile to read the string with, or null to take the text as the whole name.</param>
/// <param name="Qualified">Strings here name one thing with where it is or what tells it from namesakes ("Hammersmith, London"): the name is looked up and the qualifier checked against the records (see <see cref="Reconciliation.Qualified"/>).</param>
/// <param name="Parts">Strings here may be made of parts ("Dublin; New York"), each a string of its own (doc 10, section 7.6).</param>
/// <param name="Home">The vocabulary whose exact term decides a string here (keywords: lcsh): another vocabulary's exact term on the same name is carried as that concept's equivalent rather than a rival (doc 10, section 7.6 item 4).</param>
/// <param name="ParseDatedOnly">Use the agent profile only for strings that carry dates ("Tuke, Henry Scott, 1858-1929"), so a topical heading ("Art, Modern") in the same context is not read as a person.</param>
/// <param name="Collections">The vocabulary's own collections the strings here belong to, in order of preference: LCSH holds "Catalogs" as a topic heading (LCSHAuthorizedHeadings), a topical subdivision and a form subdivision (GenreFormSubdivisions, both in Subdivisions), and among a source's exact matches those in the earliest named collection stand while the rest are vetoed.</param>
/// <param name="NamesMakers">The field names who made the record's item (its author, its editor): a person named here was alive at the record's date, which the rules may check a candidate's life against.</param>
/// <param name="NamesAgents">The field names someone who acted on the record's item at its date without being its maker (its publisher, the body it was issued by): a person named here was of an age to act then, as a maker was, but the rules that rest on an author's own works (<see cref="DecisionMethod.Cited"/>, a life that holds the records) are not read for it. A field with neither flag says what a record is about, and its person need only have been born by the record's latest year.</param>
/// <param name="AssertedField">The field of a string's own record in which the source's cataloguers wrote an identifier for it in another authority ("VIAF: 12345"): read as their decision (<see cref="DecisionMethod.Asserted"/>).</param>
public sealed record ContextRule(IReadOnlyList<EntityClass> Classes, string? AgentProfile = null, bool Qualified = false, PartsRule? Parts = null, string? Home = null, bool ParseDatedOnly = false, IReadOnlyList<string>? Collections = null, bool NamesMakers = false, string? AssertedField = null, bool NamesAgents = false)
{
    public static readonly ContextRule Anything = new([EntityClass.Person, EntityClass.Group, EntityClass.Place, EntityClass.Type]);
}

/// <summary>The shapes a string made of parts can take (doc 10, section 7.6). <c>List</c>: several things, each complete, decided as its parts with no entity of its own. <c>Compound</c>: parts coordinating into one concept ("Painting--Canada"), looked up whole first and otherwise decided as its parts under a Type entity of its own.</summary>
public enum PartsShape { List, Compound }

/// <summary>How strings in a context split into parts: the shape, the separator, the context the parts are collected in (the same context when null), and for a compound the context of its first part when that differs (keywords:head against keywords:sub).</summary>
/// <param name="Joining">For a list: phrases that join two bodies named together ("in association with"): each side is a member, as if a separator stood there.</param>
/// <param name="ForBy">For a list: "(Published) for X by Y" names two bodies, Y and X.</param>
/// <param name="Stated">Values a person has said the parts of, as written: these parts stand whatever the rule would do (one part: the value names one thing, and is not split).</param>
public sealed record PartsRule(PartsShape Shape, string Separator, string? Context = null, string? HeadContext = null,
    IReadOnlyList<string>? Joining = null, bool ForBy = false, IReadOnlyDictionary<string, IReadOnlyList<string>>? Stated = null)
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, System.Text.RegularExpressions.Regex> Joiners = new(StringComparer.Ordinal);
    private static readonly System.Text.RegularExpressions.Regex ForByPattern = new(
        @"^(?:(?:published|printed|issued|distributed)\s+)?for\s+(?<x>.+?),?\s+by\s+(?<y>.+)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    /// <summary>
    /// The members of a value under this rule: what a person stated of it; else the value cut at the separator, and each piece at a
    /// joining phrase or as "for X by Y". "and" is never cut here: "Thames and Hudson" is one body, and only a person, or the pass
    /// that proposes it where both sides are known, says that "A and B" is two (<see cref="Stated"/>).
    /// </summary>
    public IReadOnlyList<string> Pieces(string raw)
    {
        if (Stated is not null && Stated.TryGetValue(raw.Trim(), out var said)) return said;
        var pieces = raw.Split(Separator, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (Shape != PartsShape.List) return pieces;
        IEnumerable<string> cut = Joining is { Count: > 0 } || ForBy ? pieces.SelectMany(Joined) : pieces;
        // a member a person has said the parts of is those parts here too ("X in association with A and B", where "A and B" was stated)
        return Stated is null ? [.. cut] : [.. cut.SelectMany(p => Stated.TryGetValue(p, out var within) ? within : [p])];
    }

    private IEnumerable<string> Joined(string piece)
    {
        static string Bare(string half)
        {
            half = half.Trim(' ', ',', ';', ':', '.');
            return half.StartsWith("the ", StringComparison.Ordinal) ? half[4..].TrimStart() : half;   // an article in mid-sentence, not a name's own "The"
        }
        if (ForBy && ForByPattern.Match(piece) is { Success: true } m && Bare(m.Groups["x"].Value).Length > 0 && Bare(m.Groups["y"].Value).Length > 0)
            return Halves(m.Groups["y"].Value, true).Concat(Halves(m.Groups["x"].Value, true));
        return Halves(piece, false);

        IEnumerable<string> Halves(string text, bool side)
        {
            if (Joining is not { Count: > 0 }) return [side ? Bare(text) : text.Trim()];
            var pattern = Joiners.GetOrAdd(string.Join("|", Joining), _ => new System.Text.RegularExpressions.Regex(
                @"\s*[,;]?\s*\b(?:(?:published|issued|produced|distributed)\s+)?(?:" + string.Join("|", Joining.OrderByDescending(j => j.Length).Select(j => System.Text.RegularExpressions.Regex.Escape(j).Replace("\\ ", "\\s+"))) + @")\s+",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant));
            var halves = pattern.Split(text).Select(Bare).Where(h => h.Length > 0).ToList();
            // a phrase with nothing before it ("published in association with X") names one body in a sentence: left as written
            return halves.Count >= 2 ? halves : [side ? Bare(text) : text.Trim()];
        }
    }
}

/// <summary>
/// What the reconciler understood of a source string before looking anywhere: the name part, its lookup keys, the
/// classes it may be, and the lifespan, nationalities and roles the string itself carried. A string made of parts
/// (<see cref="Parts"/>) is not looked up itself: its parts are, each as a string of its own.
/// </summary>
public sealed record StringReading(
    SourceString String,
    string Text,
    IReadOnlyList<string> Keys,
    IReadOnlyList<EntityClass> Classes,
    Lifespan? Lifespan,
    IReadOnlyList<string> Nationalities,
    IReadOnlyList<string> Roles,
    ParsedAgent? Agent,
    string? Qualifier = null,
    bool IsQualified = false,
    IReadOnlyList<string>? Parts = null,
    PartsRule? PartsRule = null,
    string? Home = null,
    IReadOnlyList<string>? Collections = null,
    string? LabelOverride = null,
    string? QualifierAncestors = null,
    string? QualifierFrom = null)
{
    public string Key => Keys.Count > 0 ? Keys[0] : "";
    /// <summary>Where a qualifier the string did not write came from ("its heading's part England", finding 114), for the evidence and the desk.</summary>
    /// <summary>The qualifier as a placement is checked against it: with the ancestors TGN gives its place ("Yorkshire, England, United Kingdom, Europe, World"), so a heading's coarser parenthetical agrees (finding 56).</summary>
    public string? QualifierForPlacement => Qualifier is null ? null : QualifierAncestors is null ? Qualifier : $"{Qualifier}, {QualifierAncestors}";
    /// <summary>The shape of a string made of parts, null for a string that is not.</summary>
    public PartsShape? Shape => Parts is null ? null : PartsRule?.Shape;
    /// <summary>The context a part at this position is collected in: a compound's head may have its own, otherwise the rule's parts context, otherwise the parent's.</summary>
    public string PartContext(int position, string parentContext) =>
        (position == 0 && PartsRule?.Shape == PartsShape.Compound ? PartsRule.HeadContext ?? PartsRule.Context : PartsRule?.Context) ?? parentContext;
    public bool HasLifespan => Lifespan is { IsEmpty: false };
    /// <summary>The label a new entity gets: the name with its qualifier, so a minted "Heaton, Bradford" is not a bare "Heaton" that captures every other Heaton.</summary>
    public string Label => LabelOverride ?? (Qualifier is null ? Text : $"{Text}, {Qualifier}");

    // a part that is only a prefix was split from its word at the hyphen ("Pre--Raphaelitism"); from the assistant's knowledge of
    // English prefixes that LCSH joins with a hyphen, not from a file
    /// <summary>Prefixes that never stand alone as a heading, so a "--" after them is a hyphen (finding 4; widened 2026-11-07 for finding 112 from the one-word heads: "Anglo", "Avant", "Counter", "Franco"; from general knowledge of English word formation).</summary>
    public static readonly HashSet<string> Prefixes = new(StringComparer.OrdinalIgnoreCase)
        { "pre", "post", "anti", "neo", "non", "proto", "pseudo", "semi", "mid", "ex", "anglo", "avant", "counter", "franco", "pro", "co", "re", "sub", "multi", "inter", "trans", "quasi", "ultra" };

    /// <summary>Linking words inside a hyphenated place or church name ("by-the-Tower", "Barton-upon-Humber", "Burley-on-the-Hill"): once joined, the part after them belongs to the name whatever its case (finding 112, 2026-11-07; general knowledge of English place-name formation).</summary>
    public static readonly HashSet<string> LinkingWords = new(StringComparer.OrdinalIgnoreCase)
        { "the", "on", "upon", "under", "by", "in", "of", "de", "la", "le", "les", "du", "des", "en", "sur", "am", "an", "im", "y", "cum", "juxta", "super", "next", "atte" };

    /// <summary>Whether a "--" before this piece is a hyphen: the piece is in lower case (a subdivision begins with a capital, LCSH's own rule), except the catalogue's lower-case chronological subdivision ("to 1500").</summary>
    private static bool IsHyphenTail(string piece) => piece.Length > 0 && char.IsLower(piece[0]) && !(piece.StartsWith("to ", StringComparison.OrdinalIgnoreCase) && piece.Length > 3 && char.IsDigit(piece[3]));

    /// <summary>
    /// The pieces of a heading split at "--" with the hyphens inside words and names rejoined (finding 4: "Stage--setting and scenery";
    /// finding 112: "Wood--carving", "Anglo--Saxons", "All Hallows by--the--Tower"): a lower-case piece, a piece after a bound prefix,
    /// and a piece after a linking word already joined are the tail of a hyphenated word or name, not a subdivision.
    /// </summary>
    public static string[] JoinHyphenated(string[] pieces)
    {
        if (pieces.Length < 2) return pieces;
        var joined = new List<string> { pieces[0] };
        for (var i = 1; i < pieces.Length; i++)
        {
            var piece = pieces[i];
            var last = joined[^1];
            var tail = last[(last.LastIndexOf('-') + 1)..];
            // a piece that opens with a bracket qualifies the piece before it ("Jonah--(Biblical prophet)", "Biennale di Venezia--(50th : 2003)")
            if (piece.StartsWith('(')) joined[^1] = last + " " + piece;
            else if (IsHyphenTail(piece) || Prefixes.Contains(last) || EndsWithBoundPrefix(last) || InsideOpenBracket(last, pieces, i)
                || (last.Contains('-') && !tail.Contains(' ') && LinkingWords.Contains(tail))) joined[^1] = last + "-" + piece;
            else joined.Add(piece);
        }
        return joined.Count == pieces.Length ? pieces : joined.ToArray();
    }

    // the prefixes that are not also words or abbreviations a heading may end with ("Smith & Co", "Art, Pro")
    private static readonly HashSet<string> TrailingPrefixes = new(StringComparer.OrdinalIgnoreCase) { "anglo", "franco", "mid", "pre", "post", "neo", "anti", "non", "counter", "pseudo", "proto", "semi", "quasi" };

    /// <summary>Whether a piece of several words ends in a bound prefix ("Civilization, Anglo", "active mid"): the "--" after it is the prefix's hyphen (the desk run of 2026-11-25, "Saxon" in keywords:sub).</summary>
    private static bool EndsWithBoundPrefix(string last) => last.LastIndexOf(' ') is > 0 and var sp && TrailingPrefixes.Contains(last[(sp + 1)..]);

    /// <summary>Whether the "--" before piece <paramref name="i"/> falls inside a bracket the piece before opened and a later piece closes ("Musée Alpin (Chamonix--Mont--Blanc, France)"): no subdivision begins inside a qualifier. A bracket never closed ("Wye, River (Wales and England--Early works to 1800") is the cataloguer's slip, and the split stands.</summary>
    private static bool InsideOpenBracket(string last, string[] pieces, int i)
    {
        if (last.Count(c => c == '(') <= last.Count(c => c == ')')) return false;
        for (var j = i; j < pieces.Length; j++)
        {
            var close = pieces[j].IndexOf(')');
            var open = pieces[j].IndexOf('(');
            if (close >= 0) return open < 0 || close < open;
            if (open >= 0) return false;
        }
        return false;
    }

    /// <summary>Reads a string under its context's rule, through the agent parser when the rule names a profile.</summary>
    private static readonly System.Text.RegularExpressions.Regex ApproximateMarker = new(@"(?i)(?<![a-z])(c|ca|circa|approx\w*|about)(?![a-z])|\?|~", System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>Which side of a dates text carries an approximate or uncertain marker: "c.1716-1799" the begin, "1859-c.1927" the end, "c 1816- c 1875" both; a text with no range is read as the begin (finding 97).</summary>
    private static readonly System.Text.RegularExpressions.Regex ActiveThenDiedPattern = new(
        @"^\s*(active|flourished|fl\.?|op\.?)\b.*\b(died|d\.)\s", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>Dates that open with when a person was active and end with when they died ("active 1740, died 1779").</summary>
    private static System.Text.RegularExpressions.Regex ActiveThenDied() => ActiveThenDiedPattern;

    public static (bool Begin, bool End) ApproximateSides(string dateText)
    {
        var m = System.Text.RegularExpressions.Regex.Match(dateText, @"^(?<a>.*?\d{3,4}\??)\s*-\s*(?<b>.*\d.*)$");
        if (!m.Success) return (ApproximateMarker.IsMatch(dateText), false);
        return (ApproximateMarker.IsMatch(m.Groups["a"].Value), ApproximateMarker.IsMatch(m.Groups["b"].Value));
    }

    /// <summary>Whether the text itself shows a person: dates of a life or of activity, an honorific of one person ("Mr", "Rev.", not "Messrs"), or the catalogue's inverted name with a role ("Taride, Alphonse (publisher)").</summary>
    private static bool ShowsAPerson(ParsedAgent agent) =>
        agent.Dates is { Kind: not Dates.ResultKind.FormationDissolution }
        || agent.Honorifics.Any(h => !h.StartsWith("Messrs", StringComparison.OrdinalIgnoreCase) && !h.StartsWith("MM", StringComparison.Ordinal)
            // "St" before a name is a church or a parish in a body field ("St Paul's Hammersmith"), seen after the reconcile of 2026-11-27
            && h.Trim('.') is not ("St" or "Saint" or "Ste" or "SS"))
        || (agent.GivenNames is not null && agent.Roles.Count > 0);

    public static StringReading Read(SourceString s, ContextRule rule, AgentStringParser? parser)
    {
        IReadOnlyList<string>? parts = null;
        var whole = s.Raw;
        if (rule.Parts is { } pr)
        {
            var pieces = pr.Shape == PartsShape.List ? [.. pr.Pieces(s.Raw)] : s.Raw.Split(pr.Separator, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (pr.Shape == PartsShape.Compound && pieces.Length >= 2)
            {
                // a subdivision begins with a capital (LCSH's own rule), so a part in lower case is the tail of a hyphenated heading
                // whose hyphen was keyed as the separator: "Stage--setting and scenery" is "Stage-setting and scenery", rejoined and
                // looked up whole (doc 10, section 7.6 finding 4; the prefixes and linking words of finding 112, JoinHyphenated)
                var joined = JoinHyphenated(pieces);
                if (!ReferenceEquals(joined, pieces)) { pieces = joined; whole = string.Join(pr.Separator, pieces); }
            }
            if (pieces.Length >= 2)
            {
                // a list is never looked up whole; a compound heading is, since LCSH holds some precoordinated headings as
                // records, and it decomposes only when nothing holds it. Neither goes through the agent parser whole.
                if (pr.Shape == PartsShape.List) return new StringReading(s, s.Raw.Trim(), NameMatcher.Keys(s.Raw), rule.Classes, null, [], [], null, Parts: pieces, PartsRule: pr, Home: rule.Home, Collections: rule.Collections);
                parts = pieces;
                parser = null;
            }
        }
        ParsedAgent? agent = null;
        var text = whole;
        var classes = rule.Classes;
        Lifespan? lifespan = null;
        IReadOnlyList<string> nationalities = [];
        IReadOnlyList<string> roles = [];
        string? qualifier = null;
        string? labelOverride = null;
        if (rule.Qualified && parser is null && parts is null) (text, qualifier) = Qualified.Split(s.Raw);
        // "Norfolk?", "Cuddington, Buckinghamshire?", "[Warwick]": the cataloguer's doubt and brackets are not part of the name or the
        // qualifier (findings 36 and 59, 2026-10-22); the entity keeps the raw string as a label
        if (text.EndsWith('?') && text.Length > 1) text = text.TrimEnd('?', ' ').TrimEnd(',', ' '); // "Hall, ?" is "Hall" (finding 76)
        if (rule.Qualified && text.Length > 2 && text.StartsWith('[') && text.EndsWith(']')) text = text[1..^1].Trim();
        if (qualifier is not null) { qualifier = qualifier.TrimEnd('?', ' ').Trim('[', ']', ' '); if (qualifier.Length == 0) qualifier = null; }
        if (parser is not null)
        {
            agent = parser.Parse(s.Raw);
            // a context whose name headings carry dates but whose other strings are topics uses the parser only where it found dates
            if (rule.ParseDatedOnly && agent.Dates is null) agent = null;
        }
        if (agent is not null)
        {
            if (agent.HasName) text = agent.Name!;
            // the parser's reading of the kind puts that class first; the rule still says what is allowed at all
            if (agent.Kind == AgentKind.Group && classes.Contains(EntityClass.Group)) classes = [EntityClass.Group, .. classes.Where(c => c != EntityClass.Group)];
            // a person is the parser's reading when it found no word of a body, not a finding: it puts Person first only where the
            // text shows a person (2026-11-27; the desk run of 2026-11-25 counted 241 corporate authors and 1,453 publishers minted
            // as persons: "Lulworth Castle", "Shire Books", "Historic Dockyard Chatham"). Otherwise the field's own order stands.
            else if (agent.Kind == AgentKind.Person && classes.Contains(EntityClass.Person) && ShowsAPerson(agent)) classes = [EntityClass.Person, .. classes.Where(c => c != EntityClass.Person)];
            if (agent.Dates is { Kind: Dates.ResultKind.BirthDeath or Dates.ResultKind.FormationDissolution } d)
            {
                lifespan = Lifespan.From(d.Begin, d.End, agent.DateText);
                // "died before 1527", "1793-after 1847": an authority's bound is the year of the document that shows it, and the event
                // may fall in that year ("Cock; Jan de (active by 1506, died before 1527)" was at odds with ULAN's death in 1527: a
                // user's run, 2026-12-01). The parser's "before" ends as the year begins, so a half open on one side has a year's grace.
                if (lifespan is not null)
                {
                    if (d.Begin is { BeginOfTheBegin: null, EndOfTheEnd: not null }) lifespan = lifespan with { BeginLatest = lifespan.BeginLatest?.AddYears(1) };
                    if (d.Begin is { BeginOfTheBegin: not null, EndOfTheEnd: null }) lifespan = lifespan with { BeginEarliest = lifespan.BeginEarliest?.AddYears(-1) };
                    if (d.End is { BeginOfTheBegin: null, EndOfTheEnd: not null }) lifespan = lifespan with { EndLatest = lifespan.EndLatest?.AddYears(1) };
                    if (d.End is { BeginOfTheBegin: not null, EndOfTheEnd: null }) lifespan = lifespan with { EndEarliest = lifespan.EndEarliest?.AddYears(-1) };
                }
                // "active 1740, died 1779", "active mid 1320s-died 1366" (an archive's authority file): the first year is when the person is
                // first heard of, not a birth, so the birth is no later than it and otherwise unknown, as "active by 1353" already reads
                // (the archive's first reconcile, 2026-11-29: Eccardt, Ferrers, Gaddi and Phelps each at odds with the record their own
                // cataloguers had named, for a birth "in" the year they were first active; 36 strings carry the form)
                if (lifespan is not null && agent.DateText is { } working && ActiveThenDied().IsMatch(working)) lifespan = lifespan with { BeginEarliest = null };
                // "c.1716-1799", "1733?-1810", "c 1816- c 1875": an approximate or uncertain year in a lifespan is widened by four years each
                // way, as the lone year is (finding 82); the parser flags the whole, so the side the marker sits on is read from the text
                // (finding 97, 2026-10-26, run k22erz: LoC's "Cavaceppi, Bartolomeo, 1717-1799" was vetoed against "c.1716-1799", a vote lost)
                if (lifespan is not null && agent.DateText is { } dateText && (agent.Dates.Flags.Contains(Dates.DateFlag.Approximate) || agent.Dates.Flags.Contains(Dates.DateFlag.Uncertain)))
                {
                    var (beginApproximate, endApproximate) = ApproximateSides(dateText);
                    if (beginApproximate) lifespan = lifespan with { BeginEarliest = lifespan.BeginEarliest?.AddYears(-4), BeginLatest = lifespan.BeginLatest?.AddYears(4) };
                    if (endApproximate) lifespan = lifespan with { EndEarliest = lifespan.EndEarliest?.AddYears(-4), EndLatest = lifespan.EndLatest?.AddYears(4) };
                }
            }
            // "fl. 1775-1795", "active 1640-1660", "op 1739" are working dates (finding 26, 2026-10-23)
            else if (agent.Dates is { Kind: Dates.ResultKind.Floruit } f)
                lifespan = Lifespan.Working(f.Begin ?? f.TimeSpan, f.End ?? f.TimeSpan, agent.DateText);
            // a lone year after a name ("Charlton, Alan, 1948"; "Goldsmith, Oliver, 1730?") is the birth year with its dash dropped, as the
            // headings write it, not a year the person was alive (finding 82, 2026-10-23, reading finding 26's lone year again from the
            // samples: both were birth years); an uncertain or approximate one is widened by four years each way and is still tight
            else if (agent.Dates is { Kind: Dates.ResultKind.Single, Status: Dates.ParseStatus.Parsed or Dates.ParseStatus.Partial, TimeSpan: { } single }
                     && Lifespan.From(single, null, agent.DateText) is { IsDated: true } born)
                lifespan = agent.Dates.Flags.Contains(Dates.DateFlag.Uncertain) || agent.Dates.Flags.Contains(Dates.DateFlag.Approximate)
                    ? born with { BeginEarliest = born.BeginEarliest?.AddYears(-4), BeginLatest = born.BeginLatest?.AddYears(4) }
                    : born;
            nationalities = agent.Nationalities.Select(n => n.AatUri ?? n.Label).Distinct(StringComparer.Ordinal).ToArray();
            roles = agent.Roles.Where(r => r.IsOccupation).Select(r => r.Label).Distinct(StringComparer.Ordinal).ToArray();
        }
        // a heading in a context that is not qualified may still carry a cataloguer's parenthetical ("Cornwall (England : County)",
        // "National Gallery of Canada (Ottawa, Canada)"): when the agent parser has not read it (none for the context, or one kept
        // for dated strings only), the parenthetical alone is read as the qualifier, commas left alone ("Art, Modern"), and the
        // entity keeps the whole heading as its label (doc 10, section 7.6 finding 13)
        if (agent is null && !rule.Qualified && parts is null && text.EndsWith(')'))
        {
            var (name, inParentheses) = Qualified.SplitParenthetical(text);
            if (inParentheses is not null) { text = name; qualifier = inParentheses; labelOverride = s.Raw.Trim(); }
        }
        // a body written with its article ("The British Council", "The Montreal Museum of Fine Arts") is looked for without it, as the
        // sources head it; the entity keeps the name as written. Two words or more after the article: "The Gallery" and "The Minories"
        // stay whole (the first build of a project with no import, 2026-11-30: 578 publishers beginning "The" were minted, 254 of them
        // beside a string of the same name without it, and 101 where the import had LoC's heading)
        if (classes.Contains(EntityClass.Group) && !text.Contains(',') && text.StartsWith("The ", StringComparison.OrdinalIgnoreCase)
            && text[4..].TrimStart() is { } bare && bare.Count(char.IsWhiteSpace) >= 1 && char.IsLetterOrDigit(bare[0]))
        { text = bare; labelOverride ??= s.Raw.Trim(); }
        var keys = NameMatcher.Keys(text);
        // a person's name is looked for under the titles a heading may carry after it too: LoC's "Davy, Humphry, Sir, 1778-1829" is
        // indexed as "davy, humphry, sir" and was never met by "Davy, Humphry, 1778-1829" (the same build: 100 strings the import had
        // on such a heading and the search found nothing for)
        if (classes.Contains(EntityClass.Person) && keys.Count > 0 && keys[0].IndexOf(',') is > 0 and var c1 && keys[0].IndexOf(',', c1 + 1) < 0)
            keys = [.. keys, .. NameMatcher.TitlesAfterAName.Select(t => keys[0] + ", " + t)];
        // a reading that may be a body looks for the firm named for the man too: "Mr Dowell" for "Dowell's Ltd" (finding 105, 2026-10-26)
        if (classes.Contains(EntityClass.Group) && NameMatcher.PossessiveKey(text) is { } possessive && !keys.Contains(possessive, StringComparer.Ordinal)) keys = [.. keys, possessive];
        return new StringReading(s, text, keys, classes, lifespan, nationalities, roles, agent, qualifier, rule.Qualified, parts, rule.Parts, rule.Home, rule.Collections, labelOverride);
    }
}

/// <summary>Something a string might refer to, from one source: an authority record, or an entity already in the store.</summary>
/// <param name="Stage">Where it came from: override, store, local, remote.</param>
/// <param name="NameScore">How well the string's name matched this candidate's labels, 0..1.</param>
/// <param name="EntityId">Set when the candidate is an entity in the store rather than an external record.</param>
/// <param name="Provisional">A store entity minted for an earlier string without any authority behind it: a lookalike that must not make a known entity ambiguous or contradict a vote.</param>
/// <param name="ProvisionalQueued">A provisional entity whose own string is awaiting review: it never answers another string silently.</param>
/// <param name="Placement">Where the record's own vocabulary puts it (TGN's parent string, a LoC heading's parenthetical), for a qualified string to check against.</param>
/// <param name="Citations">The record's source citations, as its bulk file gives them ("found in": the works its heading was made from), when they were loaded.</param>
/// <param name="Kind">What a concept's label says in brackets where the gazetteer knows no place of that name ("Plants" of LCSH's "White ladies (Plants)"): a kind of thing, which a string placed in a known place does not name. Set by the reconciler, which has the gazetteer to ask.</param>
/// <param name="PlacementAncestors">The TGN chain above a placement read from a label ("England, United Kingdom, Europe, World" above "Northamptonshire"), consulted only when the placement as written does not agree: ancestors widen agreement, never narrow it (finding 84, 2026-10-24).</param>
/// <param name="Collections">The record's own vocabulary's collections it belongs to, by short name (LCSH's "Subdivisions"), for a context that wants some of them (<see cref="ContextRule.Collections"/>).</param>
/// <param name="Gives">For a project entity, the identifiers its Wikidata items give for the same thing (their sameAs): what the entity is already aligned to, in the candidate sources' own terms (finding 119).</param>
/// <param name="ByPossessive">The record is a firm named for the man the string names ("Dowell's Ltd" for "Mr Dowell"): a lookalike at 0.90, shown and never carried alone (finding 105).</param>
/// <param name="BornAbout">The birth year the record's own description states ("British politician, born ca. 1649") where its date fields give only a window of possibility: read by the join of one source's only record of a name to another's dated one, and nowhere else.</param>
/// <param name="ByVariant">The name matched only a variant label, not the record's heading or the heading without its dates: LoC's "Morgan, John Lester" through its variant "Morgan, John" is LoC's record of John Lester Morgan, not of the name (finding 74).</param>
public sealed record Candidate(
    string Uri,
    string Source,
    string? Label,
    EntityClass? Class,
    Lifespan? Lifespan,
    IReadOnlyList<string> SameAs,
    string Stage,
    double NameScore,
    string? EntityId = null,
    IReadOnlyList<string>? Nationalities = null,
    bool Provisional = false,
    bool ProvisionalQueued = false,
    bool Disambiguated = false,
    string? Placement = null,
    string? PlacementAncestors = null,
    string? Kind = null,
    IReadOnlyList<string>? Citations = null,
    IReadOnlyList<string>? Collections = null,
    string? PlaceType = null,
    bool ByVariant = false,
    bool ByPossessive = false,
    int? Level = null,
    IReadOnlyList<string>? Labels = null,
    IReadOnlyList<string>? Gives = null,
    string? DatesFrom = null,
    int? BornAbout = null);

/// <summary>A candidate with the reconciler's verdict on it.</summary>
/// <param name="DatesAgree">The string's dates and the candidate's were both known on the same side and overlapped; what the single-source rule needs.</param>
/// <param name="QualifierAgrees">The string's qualifier was found in the record's placement (true), looked for and not found (false), or there was nothing to compare (null).</param>
/// <param name="JoinedTo">The URI of a candidate this one is grouped with though no sameAs links them: a placed candidate of another source whose placement contains this one's (LoC's "Princes Risborough (England)" through TGN's in Buckinghamshire, England), or the context's home vocabulary's exact term that this exact term of another vocabulary is carried by (AAT's "children's literature" by LCSH's "Juvenile literature").</param>
/// <param name="SetAside">Not wanted here by a preference rather than a contradiction (a record outside the context's collections, another vocabulary's second exact term): it is not the answer, but unlike a veto it does not poison a group that the authorities' own links put it in.</param>
/// <param name="DatesConflict">The candidate's lifespan and the string's cannot be one person's (finding 93 reads it: a namesake vetoed on its dates alone is the desk's, not a mint).</param>
/// <param name="DatesNear">The dates agree as a near miss (finding 115: a year or two out on one side, the other the same): the record stands over undated namesakes as an agreeing one does, but does not carry a single source alone.</param>
/// <param name="CitesRecord">The title of a record of the string that the candidate's own source cites as what its heading was made from; null when none, or the field does not name makers.</param>
/// <param name="SomeRecordsOnly">A person born too late for the string's earlier records and of age for its later ones: the string may name two people, and no rule accepts it whole.</param>
/// <param name="BorrowedDatesAtOdds">Ruled out by a date that is not its heading's own (<see cref="Candidate.DatesFrom"/>): no rule accepts it, and where nothing else decides the string it is a person's to say, not a mint.</param>
/// <param name="AliveAtRecords">A person whose stated life holds the dates of every record the string is in, in a field that names who made the item: what an undated string has to check a dated heading by.</param>
public sealed record ScoredCandidate(Candidate Candidate, double Score, bool Veto, string Reason, bool DatesAgree = false, bool? QualifierAgrees = null, string? JoinedTo = null, bool SetAside = false, bool DatesConflict = false, bool DatesNear = false, bool AliveAtRecords = false, bool SomeRecordsOnly = false, string? CitesRecord = null, bool BorrowedDatesAtOdds = false);

/// <summary>Candidates that are the same real-world thing across sources, joined through their mutual sameAs links, voting as one.</summary>
/// <param name="Vetoed">Every member is vetoed, or a vetoed member is the same thing as a live one by the authorities' own links: the group cannot be the answer.</param>
public sealed record CandidateGroup(IReadOnlyList<ScoredCandidate> Members, double Score, IReadOnlyList<string> Sources, IReadOnlyList<string> Uris, bool Vetoed = false)
{
    /// <summary>The highest-scoring member that was not vetoed, or the highest-scoring member of a vetoed group.</summary>
    public ScoredCandidate Best => (Members.Where(m => !m.Veto).OrderByDescending(m => m.Score).FirstOrDefault() ?? Members.OrderByDescending(m => m.Score).First());
}

/// <summary>What a source found, and whether it had more than it was allowed to return.</summary>
public sealed record CandidateSet(IReadOnlyList<Candidate> Candidates, bool Truncated)
{
    public static readonly CandidateSet Empty = new([], false);
}

/// <summary>A place to look for what a string names. Local sources read the store's authority records; remote ones call a service through a cache and a budget.</summary>
public interface IAuthoritySource
{
    string Name { get; }
    bool IsRemote { get; }
    Task<CandidateSet> FindAsync(StringReading reading, CancellationToken ct = default);
}

/// <summary>A local index: the authority records of one source (ulan, aat, tgn, loc) already in the store, looked up by the reading's keys and limited to the classes the reading allows. When more records match than the limit, the set says so and the reconciler sends the string to review rather than accept a candidate it may not have seen the rival of.</summary>
public sealed class LocalIndexSource(IAlignmentStore store, string source, int limit = 200) : IAuthoritySource
{
    public string Name => source;
    public bool IsRemote => false;

    public async Task<CandidateSet> FindAsync(StringReading reading, CancellationToken ct = default)
    {
        if (reading.Keys.Count == 0) return CandidateSet.Empty;
        var found = new Dictionary<string, AuthorityRecord>(StringComparer.Ordinal);
        var truncated = false;
        foreach (var cls in reading.Classes)
        {
            var page = await store.FindAuthoritiesByLabelsAsync(reading.Keys, source, cls.ToString(), limit + 1, ct);
            if (page.Count > limit) truncated = true;
            foreach (var r in page.Take(limit)) found[r.Uri] = r;
        }
        var candidates = new List<Candidate>(found.Count);
        foreach (var r in found.Values)
        {
            var c = ToCandidate(r, reading, "local");
            // TGN's placeType is an AAT concept: its label ("inhabited places", "counties", "nations") is read from the local AAT
            // index once per concept and kept, so the level preference compares words, not URIs
            if (c.PlaceType is { } uri && uri.StartsWith("http", StringComparison.Ordinal)) c = c with { PlaceType = await PlaceTypeLabelAsync(uri, ct) ?? uri };
            candidates.Add(c);
        }
        return new CandidateSet(candidates, truncated);
    }

    private readonly Dictionary<string, string?> _placeTypes = new(StringComparer.Ordinal);

    private async Task<string?> PlaceTypeLabelAsync(string uri, CancellationToken ct)
    {
        if (_placeTypes.TryGetValue(uri, out var known)) return known;
        var label = (await store.GetAuthorityAsync(uri, ct))?.Label;
        _placeTypes[uri] = label;
        return label;
    }

    public static Candidate ToCandidate(AuthorityRecord r, StringReading reading, string stage)
    {
        var cls = Enum.TryParse<EntityClass>(r.Type, true, out var c) ? c : (EntityClass?)null;
        IReadOnlyList<string>? nationalities = null;
        var disambiguated = false;
        string? parentString = null;
        string? placeTypeUri = null;
        IReadOnlyList<string>? collections = null;
        string? description = null;
        IReadOnlyList<string>? citations = null;
        string? datesFrom = null;
        if (r.DataJson is not null)
        {
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(r.DataJson);
                if (doc.RootElement.TryGetProperty("parentString", out var ps) && ps.ValueKind == System.Text.Json.JsonValueKind.String) parentString = ps.GetString();
                if (doc.RootElement.TryGetProperty("description", out var ds) && ds.ValueKind == System.Text.Json.JsonValueKind.String) description = ds.GetString();
                // the dates of an undated heading taken from the one Wikidata item that names it: not the heading's own
                if (doc.RootElement.TryGetProperty("datesFrom", out var df) && df.ValueKind == System.Text.Json.JsonValueKind.String) datesFrom = df.GetString();
                if (doc.RootElement.TryGetProperty(Authorities.SourcePull.SourcesKey, out var cs) && cs.ValueKind == System.Text.Json.JsonValueKind.Array)
                    citations = cs.EnumerateArray().Select(e => e.GetString()).OfType<string>().ToArray();
                // a heading that stands for several namesakes cites each one's work: none of it says who the record is
                if (TitleCitation.CatchAll(citations)) citations = null;
                if (doc.RootElement.TryGetProperty("placeType", out var pt) && pt.ValueKind == System.Text.Json.JsonValueKind.String) placeTypeUri = pt.GetString();
                if (doc.RootElement.TryGetProperty("collections", out var col) && col.ValueKind == System.Text.Json.JsonValueKind.Array)
                    collections = col.EnumerateArray().Select(e => e.GetString()).OfType<string>().ToArray();
                if (doc.RootElement.TryGetProperty("nationalities", out var n) && n.ValueKind == System.Text.Json.JsonValueKind.Array)
                    nationalities = n.EnumerateArray().Select(e => e.GetString()).OfType<string>().ToArray();
                // a LoC heading carries dates ("Taylor, Desmond, 1930-") when the cataloguer had namesakes to tell apart: the record is disambiguated
                disambiguated = doc.RootElement.TryGetProperty("headingDates", out var hd) && hd.ValueKind == System.Text.Json.JsonValueKind.String;
            }
            catch (System.Text.Json.JsonException) { }
        }
        var labels = r.Label is null ? r.Labels : r.Labels.Prepend(r.Label);
        // a LoC names id ending -781 is the heading's geographic-subdivision form (from the MARC 781 field), the same place as
        // the id without it: the two were rival groups for "Massachusetts" and "South Africa" in the 2026-10-20 shadow
        var sameAs = r.Source == "loc" && r.Uri.EndsWith("-781", StringComparison.Ordinal) ? r.SameAs.Append(r.Uri[..^4]).ToArray() : r.SameAs;
        // the record's level as a place: TGN's placeType (an AAT URI here, the index source replaces it with the AAT label), a
        // LoC heading's type after " : " ("Cornwall (England : County)"); doc 10 section 7.6, the TGN level preference
        var placeType = cls == EntityClass.Place ? (placeTypeUri ?? Qualified.TypeOf(labels)) : null;
        // a name that matches only through an acronym the record lists as a variant ("SCOTS" for the Shoreline Cleanup Oversight
        // Team, against the string "Scots") is a lookalike, not the name: scored 0.85 unless the string is itself written in
        // capitals (finding 28, 2026-10-21)
        var (nameScore, matched) = NameMatcher.Best(reading.Text, labels);
        if (nameScore >= 0.97 && matched is not null && IsAcronym(matched) && !AllCapitals(reading.String.Raw)) nameScore = 0.85;
        // a place's label whose brackets only say its own name again ("München (Kreisfreie Stadt München)", "Los Angeles (Los Angeles
        // county)") is the bare name: at 0.85, "equal once the brackets go", the city stood below three hamlets called München and was
        // not among the candidates a reader saw (the second usability run, 2026-12-13). Counted 2026-12-14: 784 of 2.99 million TGN
        // records are labelled in brackets with no bare form, and 20 strings of one project are the bare name of one; for most the
        // brackets DO tell apart ("China (historical)", "Egypt (ancient)", "Florence (near)") and those stay at 0.85
        if (nameScore < 0.97 && cls == EntityClass.Place && labels.Select(NameAgainInBrackets).OfType<string>().ToList() is { Count: > 0 } bare
            && NameMatcher.Score(reading.Text, bare) is var asBare && asBare > nameScore) nameScore = asBare;
        // a body's name is exact without its legal suffix or a courtesy prefix ("Rowman and Littlefield" is "Rowman and Littlefield,
        // Inc."; "Messrs E & H Lumley" is "E & H Lumley"), and without LoC's type qualifier ("E. & H. Lumley (Firm)", "Remondini
        // (Firm)"), which tells the firm from a person of the name, not from another firm; a person's record ("Clark, Art") stays
        // short of "Clark Art Ltd" (findings 37 and 39, 2026-10-22)
        if (nameScore < 0.97 && cls == EntityClass.Group && reading.Classes.Contains(EntityClass.Group) && NameMatcher.SameBody(reading.Text, labels.Where(l => !IsAcronym(l)))) nameScore = 0.97;
        // a firm named for the man ("Dowell's Ltd" for "Mr Dowell") is a lookalike: shown on the desk, never carried alone (finding 105, 2026-10-26)
        var byPossessive = nameScore < 0.90 && cls == EntityClass.Group && reading.Classes.Contains(EntityClass.Group) && NameMatcher.PossessiveOf(reading.Text, labels);
        if (byPossessive) nameScore = 0.90;
        // a record exact only through a variant label, its heading being another name ("Morgan, John Lester" with the variant "Morgan,
        // John"; ULAN's "Kirby, John C."), is not its source's record of the name: the lone-record rules, which rest on a source knowing
        // one of the name, do not count it (finding 74, 2026-10-23). A LoC heading without its dates is still the heading
        string[] headingForms = r.Label is null ? [] : r.Source == "loc" ? [r.Label, LocNamesLoader.SplitHeading(r.Label).Name] : [r.Label];
        // a name that is the heading written shorter ("Horlor, George W" of ULAN's "Horlor, George William", through its variant
        // "Horlor, George W.") is the heading, not another name (finding 78, 2026-10-23)
        var byVariant = nameScore >= 0.97 && headingForms.Length > 0 && NameMatcher.Score(reading.Text, headingForms) < 0.97
            && !(cls == EntityClass.Group && NameMatcher.SameBody(reading.Text, headingForms)) && !NameMatcher.Abbreviates(reading.Text, headingForms);
        // a place record always says where it is (TGN's parent string, a LoC heading's parenthetical), so that records of
        // different sources can be told to be the same place whether or not the string carries a qualifier; other records
        // only when there is a qualifier to check them against
        // where the record is: a place record's parent string or heading parenthetical, always; for a person, a body or a concept,
        // checked against the string's qualifier, only a LoC heading's "City, Country" parenthetical ("Tate Gallery (London, England)"):
        // ULAN's parent string is the facet ("Corporate Bodies") and a LoC type qualifier ("(Gallery)", "(Firm)") is not a place, and
        // neither must veto a record as "not placed" (finding 30, 2026-10-22: ULAN's three Fine Art Societies against "London")
        // an LCSH heading's parenthetical is a place whatever the heading's class: "Leeds Castle (England)" is a topic to LCSH and a
        // building in Kent to TGN, and the two meet by placement (finding 47, 2026-10-22)
        // for a body, a LoC parenthetical that is not a type of body places it: "Hunterian Art Gallery (University of Glasgow)" is in
        // Glasgow (finding 58, 2026-10-22); "(Firm)" and "(Gallery)" still place nothing
        var placement = cls == EntityClass.Place ? Qualified.PlacementOf(parentString, labels)
            : r.Source == "lcsh" ? Qualified.PlacementOf(null, labels)
            : reading.Qualifier is not null && r.Source == "loc" ? Qualified.PlacementOf(null, labels.Select(NameMatcher.WithoutBodyType))
            // ULAN's parent string is its facet, but a ULAN label may carry a place of its own ("Hampton Court (Richmond upon Thames,
            // London, England)"), which places the body when the string has a qualifier (finding 70)
            : reading.Qualifier is not null && r.Source == "ulan" ? Qualified.PlacementOf(null, labels, placesOnly: true) : null;
        // the dates as the record's own description gives them, where they say more than its date fields: working dates for an artist the
        // source dates only by an estimated life ("active 1887-1938"), and the other year of a doubt the description states ("1728 or 1732")
        var lifespan = r.Lifespan;
        if (lifespan is null or { IsDated: false, IsWorking: false } && Lifespan.ActiveIn(description) is { } active) lifespan = active;
        else if (lifespan is { IsEmpty: false } own && reading.Lifespan is { IsEmpty: false } written && own.Compare(written) == DateAgreement.Conflict && !written.NearMiss(own)
            && own.AsDescribed(written, description) is { } described && described.Compare(written) != DateAgreement.Conflict) lifespan = described;
        return new Candidate(r.Uri, r.Source, r.Label, cls, lifespan, sameAs, stage, nameScore, null, nationalities, Disambiguated: disambiguated,
            Placement: placement, Collections: collections, PlaceType: placeType, ByVariant: byVariant, ByPossessive: byPossessive, Labels: r.Labels, Citations: citations, DatesFrom: datesFrom,
            BornAbout: lifespan is null or { IsDated: false, IsWorking: false } ? Lifespan.BornIn(description) : null);
    }

    /// <summary>The name before a label's brackets, where the brackets hold that whole name again ("München (Kreisfreie Stadt München)"); null otherwise.</summary>
    internal static string? NameAgainInBrackets(string label)
    {
        var open = label.IndexOf(" (", StringComparison.Ordinal);
        if (open <= 0 || !label.EndsWith(')')) return null;
        var name = label[..open].Trim(); var inside = label[(open + 2)..^1];
        if (name.Length < 3) return null;
        return System.Text.RegularExpressions.Regex.IsMatch(inside, $@"(?<![\p{{L}}\p{{N}}]){System.Text.RegularExpressions.Regex.Escape(name)}(?![\p{{L}}\p{{N}}])", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant) ? name : null;
    }

    /// <summary>Letters only, two to eight, all capitals but for a plural's trailing "s": "SCOTS", "RIBA", and LoC's "SCOTs" (2026-10-22, the owner's query).</summary>
    private static bool IsAcronym(string label)
    {
        if (label.Length is < 2 or > 9 || !label.All(char.IsLetter)) return false;
        var stem = label.Length > 2 && label[^1] == 's' ? label[..^1] : label;
        return stem.Length >= 2 && stem.All(char.IsUpper);
    }
    private static bool AllCapitals(string raw) { var letters = raw.Where(char.IsLetter).ToList(); return letters.Count > 0 && letters.All(char.IsUpper); }
}
