namespace LinkedArtNet.Alignment;

/// <summary>The classes the store mints identifiers for. Type, Material and Language share the concept path.</summary>
public enum EntityClass { Person, Group, Place, Type, Material, Language, Period, Event }

/// <summary>
/// Provisional: minted from a string, no external match. Aligned: at least one accepted equivalent. Confirmed: a
/// person signed it off. Merged: superseded by <see cref="Entity.MergedInto"/>, kept so the old URI still resolves.
/// </summary>
public enum EntityStatus { Provisional, Aligned, Confirmed, Merged }

/// <summary>How a decision or an equivalent came about; free text in the store, these are the names the toolkit uses.</summary>
public static class DecisionMethod
{
    public const string Override = "override";
    public const string ExactUri = "exact-uri";
    public const string ExactName = "exact-name";
    public const string Vote = "vote";
    /// <summary>One source alone, an exact name, no rival candidate at any score, and no dates on the string to check: accepted by policy (ReconcilerOptions.AcceptUniqueExactSingleSource), kept apart so these can be reviewed or reversed as a set.</summary>
    public const string ExactSingle = "exact-single";
    /// <summary>One source alone, carried by what the string says about itself: dates that agree with the record's, or a qualifier the record's placement bears out ("Hammersmith, London" on TGN's Hammersmith under London). Kept apart from vote so carried singles can be reviewed as a set.</summary>
    public const string Single = "single";
    /// <summary>
    /// The one candidate whose own source cites a record the string stands in, in a field that names who made the item: the Library of
    /// Congress made the heading from that very book ("found in"). Measured 2026-11-28 over the personal authors with every namesake a
    /// candidate: where a rule or a person had decided afresh the citing record was the one chosen, 182 of 182, and the 460 of the
    /// 2024 import's where it was not were the import's errors (forty read).
    /// </summary>
    public const string Cited = "cited";
    /// <summary>
    /// The record an identifier names that the source's own cataloguers wrote on the string's record (the archive's authorities carry a
    /// VIAF or ULAN number in a text field): their decision, taken as it stands where the dates do not conflict (the owner,
    /// 2026-11-28: "defers to PMC archivists"). A number that conflicts, or reaches nothing the store has, waits at the desk.
    /// </summary>
    public const string Asserted = "asserted";
    /// <summary>The string names several things ("Dublin; New York"): decided as its parts, which are strings of their own (source_string_parts); no entity of its own.</summary>
    public const string List = "list";
    /// <summary>
    /// The string is not a name: a cataloguer's statement that nothing is known ("s.n.", "S.l.", "[publisher not identified]") or what is
    /// left of a slip ("S", "21"). No entity; the evidence says which (<see cref="Reconciliation.CurationService.NothingKnown"/> or
    /// <see cref="Reconciliation.CurationService.RecordWantsFixing"/>). The owner, 2026-11-22.
    /// </summary>
    public const string NotAName = "not-a-name";
    /// <summary>The string means different things in different records, and every record it is in has a decision of its own (record_decisions): no entity for the string itself.</summary>
    public const string ByRecord = "by-record";
    /// <summary>A record's own decision made by a project's house rule: the string names a house of several branches, and the record's place says which (<see cref="Reconciliation.HouseRule"/>).</summary>
    public const string House = "house";
    /// <summary>A compound heading ("Painting--Canada") decided as a concept coordinated from its parts, which are strings of their own (source_string_parts); the entity is the heading's own Type (doc 10, section 7.5).</summary>
    public const string Composite = "composite";
    /// <summary>An equivalent a legacy alignment gained through its Wikidata item: the item's sameAs names the local record (the pass ThroughWikidata, 2026-11-06), reversible by undo-run.</summary>
    public const string ThroughWikidata = "through-wikidata";
    /// <summary>A person decided it in the workbench; the evidence says what they chose and why.</summary>
    public const string Human = "human";
    public const string LlmProposedThenHuman = "llm-proposed-then-human";
    /// <summary>Carried over from an earlier system's tables, identifiers preserved.</summary>
    public const string Imported = "imported";
    /// <summary>No match anywhere: a provisional entity was minted for the string.</summary>
    public const string Minted = "minted";
    /// <summary>Candidates were found but none accepted: the string is in the review queue, with a provisional entity meanwhile and the candidates in the evidence.</summary>
    public const string Queued = "queued";
    /// <summary>A LUX record that already represents one of our entities (design doc 10, 7.4).</summary>
    public const string LuxSelf = "lux-self";
}

/// <summary>An authority URI an entity is the same as, with how and how surely that was decided.</summary>
public sealed record Equivalent(string Uri, string Source, string Method, double Confidence, DateTimeOffset DecidedAt, string? DatasetVersion = null, string? RunId = null);

/// <summary>
/// When something began and ended, each as a range of possible instants: a person's birth lies between
/// <see cref="BeginEarliest"/> and <see cref="BeginLatest"/>, their death between <see cref="EndEarliest"/> and
/// <see cref="EndLatest"/>. <see cref="Text"/> is the dates as written. Any bound may be unknown.
/// </summary>
public enum DateAgreement { Agree, Conflict, Incomparable }

public sealed record Lifespan(DateTimeOffset? BeginEarliest, DateTimeOffset? BeginLatest, DateTimeOffset? EndEarliest, DateTimeOffset? EndLatest, string? Text = null)
{
    public bool IsEmpty => BeginEarliest is null && BeginLatest is null && EndEarliest is null && EndLatest is null;

    /// <summary>Whether two lifespans could belong to the same thing: anything but a <see cref="DateAgreement.Conflict"/>.</summary>
    public bool Compatible(Lifespan other, int? maxLifetimeYears = null) => Compare(other, maxLifetimeYears) != DateAgreement.Conflict;

    /// <summary>
    /// How two lifespans relate. <b>Agree</b>: a side both know (begin or end) overlaps and nothing contradicts.
    /// <b>Conflict</b>: a side both know is disjoint; or one's begin is after the other's end; or, given a longest
    /// lifetime, one's begin is more than that many years before the other's end. <b>Incomparable</b>: the two know
    /// different sides and neither check bites, so nothing can be said either way.
    /// </summary>
    /// <summary>A bound is tight when both its edges are given and lie within about a decade: a year, or a short range. ULAN's windows of possibility (1850-2080) have one edge each and are loose.</summary>
    public static bool Tight(DateTimeOffset? earliest, DateTimeOffset? latest) => earliest is not null && latest is not null && (latest.Value - earliest.Value).TotalDays <= 366 * 10;

    /// <summary>Whether this lifespan dates its subject: a tight begin or a tight end. Loose outer bounds can rule a match out but never confirm one.</summary>
    public bool IsDated => Tight(BeginEarliest, BeginLatest) || Tight(EndEarliest, EndLatest);

    /// <summary>
    /// Working dates ("fl. 1775-1795", "active 1640-1660", "op 1739", a lone "1730?"): born no later than the start, died no earlier than
    /// the end, and nothing more. The shape is a latest begin and an earliest end with no outer edges (finding 26, 2026-10-23).
    /// </summary>
    public bool IsWorking => BeginEarliest is null && EndLatest is null && BeginLatest is not null && EndEarliest is not null;

    /// <summary>
    /// The lifespan as a person should see it: the source's own text when both sides are dated or the dates are working dates; a dated side
    /// alone when the other is a window of possibility ("1952-", "-1748"); nothing for a window alone, since ULAN's "1200~-~2080" says only
    /// that the dates are unknown (the desk, 2026-10-26: every undated ULAN owner wore it as if it were a life).
    /// </summary>
    public string? Display
    {
        get
        {
            if (IsWorking) return Text;
            bool begin = Tight(BeginEarliest, BeginLatest), end = Tight(EndEarliest, EndLatest);
            if (begin && end) return Text;
            if (begin) return Year(BeginEarliest!.Value, BeginLatest!.Value) + "-";
            if (end) return "-" + Year(EndEarliest!.Value, EndLatest!.Value);
            return null;
        }
    }

    private static string Year(DateTimeOffset earliest, DateTimeOffset latest) =>
        earliest.Year == latest.Year ? earliest.Year.ToString(System.Globalization.CultureInfo.InvariantCulture) : "c. " + ((earliest.Year + latest.Year) / 2).ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>
    /// The longest working life allowed between two sets of working dates of the same person: "fl. 1775-1795" and "active 1840-1876" are
    /// two people, though a lifetime of 120 years could hold both. Eighty years is the assistant's judgement (a working life from the
    /// teens to the nineties), not a sourced figure.
    /// </summary>
    public const int MaxWorkingYears = 80;

    /// <summary>
    /// A near miss: both lifespans dated on both sides, one side the same year and the other a year or two out ("1815-1882" against
    /// "1813-1882"). Painters' birth years wobble between references, and a catalogue's year a little out from the authorities' names the
    /// same person (finding 115, 2026-11-08, "Hall, Harry, 1815-1882" against ULAN's and LoC's painter of 1813-1882). Not agreement, which
    /// would carry a single source; not a conflict, which would veto; the candidate stands at its name score.
    /// </summary>
    public bool NearMiss(Lifespan other, int years = 2)
    {
        if (IsWorking || other.IsWorking) return false;
        if (!Tight(BeginEarliest, BeginLatest) || !Tight(other.BeginEarliest, other.BeginLatest) || !Tight(EndEarliest, EndLatest) || !Tight(other.EndEarliest, other.EndLatest)) return false;
        var begin = Math.Abs(BeginEarliest!.Value.Year - other.BeginEarliest!.Value.Year);
        var end = Math.Abs(EndEarliest!.Value.Year - other.EndEarliest!.Value.Year);
        return (begin is >= 1 && begin <= years && end == 0) || (end is >= 1 && end <= years && begin == 0);
    }

    private const int WorkingSlackYears = 4;

    public DateAgreement Compare(Lifespan other, int? maxLifetimeYears = null)
    {
        static bool Known(DateTimeOffset? a, DateTimeOffset? b) => a is not null || b is not null;
        static bool Overlap(DateTimeOffset? a1, DateTimeOffset? a2, DateTimeOffset? b1, DateTimeOffset? b2)
        {
            var aFrom = a1 ?? DateTimeOffset.MinValue; var aTo = a2 ?? DateTimeOffset.MaxValue;
            var bFrom = b1 ?? DateTimeOffset.MinValue; var bTo = b2 ?? DateTimeOffset.MaxValue;
            return aFrom <= bTo && bFrom <= aTo;
        }
        var beginsKnown = Known(BeginEarliest, BeginLatest) && Known(other.BeginEarliest, other.BeginLatest);
        var endsKnown = Known(EndEarliest, EndLatest) && Known(other.EndEarliest, other.EndLatest);
        if (beginsKnown && !Overlap(BeginEarliest, BeginLatest, other.BeginEarliest, other.BeginLatest)) return DateAgreement.Conflict;
        if (endsKnown && !Overlap(EndEarliest, EndLatest, other.EndEarliest, other.EndLatest)) return DateAgreement.Conflict;
        if (CrossConflict(BeginEarliest, BeginLatest, other.EndEarliest, other.EndLatest, maxLifetimeYears)) return DateAgreement.Conflict;
        if (CrossConflict(other.BeginEarliest, other.BeginLatest, EndEarliest, EndLatest, maxLifetimeYears)) return DateAgreement.Conflict;
        if (IsWorking && other.IsWorking)
        {
            // two sets of working dates: too far apart for one working life is a conflict; starts and ends each within a decade agree,
            // as two birth years within a decade do (finding 26, 2026-10-23)
            var hull = Math.Max(EndEarliest!.Value.Year, other.EndEarliest!.Value.Year) - Math.Min(BeginLatest!.Value.Year, other.BeginLatest!.Value.Year);
            if (hull > MaxWorkingYears) return DateAgreement.Conflict;
            if (Tight(Earlier(BeginLatest, other.BeginLatest), Later(BeginLatest, other.BeginLatest)) && Tight(Earlier(EndEarliest, other.EndEarliest), Later(EndEarliest, other.EndEarliest))) return DateAgreement.Agree;
            // one working period within the other, a few years' slack at each end: "active 1488-ca.1500" is within a record's
            // "active 1475-ca. 1500" (a user's run, 2026-12-01: the two were "not comparable"). A lone year within a long period
            // says little, so the shorter period is at least five years
            static bool Within(Lifespan a, Lifespan b) =>
                a.EndEarliest!.Value.Year - a.BeginLatest!.Value.Year >= 5
                && a.BeginLatest.Value.Year >= b.BeginLatest!.Value.Year - WorkingSlackYears && a.EndEarliest.Value.Year <= b.EndEarliest!.Value.Year + WorkingSlackYears;
            if (Within(this, other) || Within(other, this)) return DateAgreement.Agree;
            return DateAgreement.Incomparable;
        }
        // agreement needs a tight bound on both sides: a window of possibility (ULAN's 1850-2080) overlaps anything and proves nothing
        var beginsDated = Tight(BeginEarliest, BeginLatest) && Tight(other.BeginEarliest, other.BeginLatest);
        var endsDated = Tight(EndEarliest, EndLatest) && Tight(other.EndEarliest, other.EndLatest);
        return beginsDated || endsDated ? DateAgreement.Agree : DateAgreement.Incomparable;
    }

    /// <summary>
    /// A begin after the other's latest possible end, or a lifetime longer than the longest allowed even between the latest possible
    /// begin and the earliest possible end, cannot be the same person. An outer bound alone ("died no later than ~2090", ULAN's window
    /// for a living artist) never makes a lifetime: "Gilbert, 1943-" against ULAN's 1943-~2090 is the same Gilbert (finding 52, 2026-10-22).
    /// </summary>
    private static bool CrossConflict(DateTimeOffset? beginEarliest, DateTimeOffset? beginLatest, DateTimeOffset? endEarliest, DateTimeOffset? endLatest, int? maxLifetimeYears)
    {
        // a begin known only by its latest edge ("born by 1797", the begin of working dates) is after nothing: "op 1797" against a
        // record "active 1797" met itself here, the last day of the year against the first, once descriptions' working dates were read
        // (2026-11-27, the dry run over the queue: seven such strings would have been minted)
        var begin = beginEarliest;
        if (begin is not null && endLatest is not null && begin > endLatest) return true;
        if (begin is not null && endLatest is null && endEarliest is not null && begin > endEarliest) return true;
        var latestBegin = beginLatest ?? beginEarliest;
        return maxLifetimeYears is { } max && latestBegin is not null && endEarliest is not null && endEarliest.Value.Year - latestBegin.Value.Year > max;
    }

    private static DateTimeOffset? Earlier(DateTimeOffset? a, DateTimeOffset? b) => a is null ? b : b is null ? a : a < b ? a : b;
    private static DateTimeOffset? Later(DateTimeOffset? a, DateTimeOffset? b) => a is null ? b : b is null ? a : a > b ? a : b;

    private static DateTimeOffset? At(LinkedArtDate? d) => d is { } date && date.TryToDateTimeOffset(out var r) ? r : null;

    /// <summary>A lifespan from two Linked Art TimeSpans, as the dates parser yields for a pair.</summary>
    public static Lifespan? From(LinkedArtTimeSpan? begin, LinkedArtTimeSpan? end, string? text = null)
    {
        if (begin is null && end is null) return null;
        var l = new Lifespan(At(begin?.BeginOfTheBegin), At(begin?.EndOfTheEnd), At(end?.BeginOfTheBegin), At(end?.EndOfTheEnd), text);
        return l.IsEmpty && text is null ? null : l;
    }

    /// <summary>
    /// Working dates from the spans the dates parser yields for a floruit ("fl. 1775-1795": the first and last years; "op 1739": the
    /// one span twice): alive through the whole of it, so born no later than the last day of the start and died no earlier than the
    /// first day of the end (<see cref="IsWorking"/>).
    /// </summary>
    public static Lifespan? Working(LinkedArtTimeSpan? start, LinkedArtTimeSpan? end, string? text = null)
    {
        start ??= end; end ??= start;
        if (start is null) return null;
        var l = new Lifespan(null, At(start.EndOfTheEnd), At(end!.BeginOfTheBegin), null, text);
        return l.IsWorking ? l : null;
    }

    private static readonly System.Text.RegularExpressions.Regex ActiveYears = new(
        @"\b(?:active|flourished|fl\.)\s+(?:(?:ca\.|circa|about)\s*)?(\d{4})(?![\ds])(?:\s*-\s*(?:(?:ca\.|circa|about)\s*)?(\d{4}|\d{2})(?![\ds]))?",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>
    /// The working dates a record's description states ("Scottish painter, active 1887-1938", "British artist, active ca. 1906"), as
    /// working dates (<see cref="IsWorking"/>); null when it states none. ULAN gives such an artist an estimated life span beside the
    /// description (1857 to 1968 for that painter), which a catalogue's own working dates ("op 1887-1938") were never comparable with,
    /// and which could conflict with a true birth year (active 2003 was read as born before 1973, against "Gillick, James, 1972-"): the
    /// desk run of 2026-11-25 met both, and counted 65 queued headings whose candidate states the very years. A decade ("active 1780s")
    /// or a century is not read.
    /// </summary>
    public static Lifespan? ActiveIn(string? description)
    {
        if (description is null || ActiveYears.Match(description) is not { Success: true } m) return null;
        var from = int.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
        var to = !m.Groups[2].Success ? from : m.Groups[2].Length == 2 ? from / 100 * 100 + int.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture)
            : int.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture);
        if (from < 2 || to < from || to > 9999) return null;
        return new Lifespan(null, new DateTimeOffset(from, 12, 31, 23, 59, 59, TimeSpan.Zero), new DateTimeOffset(to, 1, 1, 0, 0, 0, TimeSpan.Zero), null, m.Value.Trim());
    }

    private static readonly System.Text.RegularExpressions.Regex BornYear = new(@"\bborn\s+(?:(?:ca\.|circa|about)\s*)?(\d{4})(?![\ds])",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>The birth year a record's description states ("British politician, born ca. 1649"), or null.</summary>
    public static int? BornIn(string? description) =>
        description is not null && BornYear.Match(description) is { Success: true } m ? int.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) : null;

    /// <summary>
    /// This lifespan with the years another states, where the record's own description states them too: ULAN's "Dutch painter, 1629 or
    /// 1630-1700" for a record dated 1629, "ca. 1736-1798" for one whose estimate is 1730 to 1789. The description is the source's own
    /// account of its doubt, and a catalogue that took the other year agrees with it (the desk run of 2026-11-25: Rooker, Barret; nine
    /// queued headings counted 2026-11-27). Only a side the other dates to a year and this one contradicts is taken; null when nothing is.
    /// </summary>
    public Lifespan? AsDescribed(Lifespan other, string? description)
    {
        if (description is null || IsWorking || other.IsWorking) return null;
        bool Stated(int year) => System.Text.RegularExpressions.Regex.IsMatch(description, $@"(?<!\d){year}(?!\d)");
        static bool Apart(DateTimeOffset? a1, DateTimeOffset? a2, DateTimeOffset? b1, DateTimeOffset? b2) =>
            (a1 ?? DateTimeOffset.MinValue) > (b2 ?? DateTimeOffset.MaxValue) || (b1 ?? DateTimeOffset.MinValue) > (a2 ?? DateTimeOffset.MaxValue);
        // a year, or the few a "circa" spans, one of which the description states
        bool StatedIn(DateTimeOffset from, DateTimeOffset to) => Enumerable.Range(from.Year, to.Year - from.Year + 1).Any(Stated);
        var begin = Tight(other.BeginEarliest, other.BeginLatest) && (BeginEarliest is not null || BeginLatest is not null)
            && Apart(BeginEarliest, BeginLatest, other.BeginEarliest, other.BeginLatest) && StatedIn(other.BeginEarliest!.Value, other.BeginLatest!.Value);
        var end = Tight(other.EndEarliest, other.EndLatest) && (EndEarliest is not null || EndLatest is not null)
            && Apart(EndEarliest, EndLatest, other.EndEarliest, other.EndLatest) && StatedIn(other.EndEarliest!.Value, other.EndLatest!.Value);
        if (!begin && !end) return null;
        return new Lifespan(begin ? other.BeginEarliest : BeginEarliest, begin ? other.BeginLatest : BeginLatest, end ? other.EndEarliest : EndEarliest, end ? other.EndLatest : EndLatest,
            $"{Text}, or as its description has it");
    }
}

/// <summary>Something the toolkit has minted an identifier for. The id is a URI under the dataset's identifier scheme, minted once and never reused.</summary>
public sealed record Entity(
    string Id,
    string Dataset,
    EntityClass Class,
    string? Label,
    IReadOnlyList<string> Labels,
    Lifespan? Lifespan,
    IReadOnlyList<string> Nationalities,
    IReadOnlyList<string> Roles,
    EntityStatus Status,
    string? MergedInto,
    IReadOnlyList<Equivalent> Equivalents,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string? RunId)
{
    /// <summary>Names a source gives the entity that a person has set aside: no string is matched on them, and no update, pull or merge puts them back among <see cref="Labels"/>.</summary>
    public IReadOnlyList<string> SetAsideLabels { get; init; } = [];
}

/// <summary>What is known about an entity before it has an identifier. <see cref="Id"/> keeps an identifier already published (an import); null mints one.</summary>
public sealed record NewEntity(
    EntityClass Class,
    string? Label,
    IReadOnlyList<string>? Labels = null,
    Lifespan? Lifespan = null,
    IReadOnlyList<string>? Nationalities = null,
    IReadOnlyList<string>? Roles = null,
    EntityStatus Status = EntityStatus.Provisional,
    string? Id = null,
    string? RunId = null);

/// <summary>A string as it occurred in a dataset. The key is (dataset, context, normalised); the same name in another context may be another person.</summary>
public sealed record SourceString(long Id, string Dataset, string Context, string Raw, string Normalised, string? ParsedJson, DateTimeOffset FirstSeen, DateTimeOffset LastSeen, int Occurrences);

/// <summary>A record behind a string, for the desk: where the string was seen, with the record's title and date, the element it came from, and the record's naming fields as JSON (field to values).</summary>
public sealed record StringExample(long StringId, string RecordId, string Source, string? Title, string? Date, string Field, string? RecordJson, long? ParentStringId = null, int Position = 0)
{
    /// <summary>The record's naming fields in the order the export gives them, the string's own field first.</summary>
    public IEnumerable<(string Name, IReadOnlyList<string> Values)> NamingFields()
    {
        if (RecordJson is null) yield break;
        using var doc = System.Text.Json.JsonDocument.Parse(RecordJson);
        var all = doc.RootElement.EnumerateObject().Select(p => (p.Name, (IReadOnlyList<string>)p.Value.EnumerateArray().Select(v => v.GetString() ?? "").ToList())).ToList();
        foreach (var f in all.Where(f => f.Name == Field)) yield return f;
        foreach (var f in all.Where(f => f.Name != Field && f.Name is not ("title" or "year"))) yield return f;
    }
}

/// <summary>What a source string refers to. A null entity means it was looked at and left unresolved; <see cref="Valid"/> false means a later event (merge, authority update) reopened it.</summary>
/// <param name="Supersedes">The decision this one replaced when it was made, so an undo restores exactly that one.</param>
public sealed record Decision(long Id, long SourceStringId, string? EntityId, string Method, string? EvidenceJson, string? Reviewer, DateTimeOffset DecidedAt, string? DatasetVersion, string? RunId, bool Valid, long? Supersedes = null);

/// <summary>A row of the sixth check: a string on an entity none of whose records cites its books, and a record of the name that does (<see cref="Reconciliation.CitedElsewhereFinder"/>).</summary>
/// <param name="EntityHasSource">Whether the entity has a record of the citing record's own source: if it has, it is on another person of the name; if not, it may be this person, lacking only this record.</param>
/// <param name="Linked">One of the entity's identifiers and the citing record link to each other in their sources: the same person, and the record is the entity's to have.</param>
public sealed record CitedElsewhereRow(long StringId, string Raw, string Context, string EntityId, string? EntityLabel, string CitedUri, string? CitedLabel, string Title, string Citation, int Records, bool EntityHasSource = true, bool Linked = false);

/// <summary>A cached copy of an external authority's record, so reconciliation reads locally and fetches once.</summary>
public sealed record AuthorityRecord(string Uri, string Source, string? Label, IReadOnlyList<string> Labels, string? Type, Lifespan? Lifespan, IReadOnlyList<string> SameAs, string? DataJson, DateTimeOffset FetchedAt, string? SourceVersion);

/// <summary>One execution of a pipeline: what dataset and dumps, when, which code, with what counts and report.</summary>
public sealed record Run(string Id, string Dataset, string? ManifestJson, string? DumpsJson, DateTimeOffset StartedAt, DateTimeOffset? FinishedAt, string? GitSha, string? CountsJson, string? Report);

/// <summary>A curated answer for a string: this normalised text in this dataset (and context, or any context when null) is this entity or authority URI. Always wins.</summary>
/// <summary>A name written with a hyphen that a compound heading's split broke, joined at the desk: read joined wherever a heading of the dataset carries it.</summary>
/// <summary>
/// What matching a project's entities to another's published addresses found (<see cref="Store.IAlignmentStore.MatchPublishedAsync"/>).
/// <see cref="Differs"/> are pairs that share their strings and are aligned to different things in the sources: the two projects
/// disagree about who or what the strings name, and no address is carried.
/// </summary>
public sealed record PublishedMatch(int ByIdentifier, int ByStrings, int Differs, int EntitiesWithout, int AddressesUnclaimed);

/// <summary>The address an entity is published under, and the project it was first published in.</summary>
public sealed record PublishedAs(string Uri, string FromDataset, string How, int SharedStrings);

public sealed record HyphenatedName(string Dataset, string Written, string? Reviewer, DateTimeOffset AddedAt)
{
    /// <summary>How a name is compared: lower case, no surrounding space.</summary>
    public static string Key(string written) => written.Trim().ToLowerInvariant();
}

public sealed record Override(string Dataset, string? Context, string Normalised, string Target, string Source, string? Note = null);

/// <summary>A string with the decision a run made about it.</summary>
/// <summary>A queued string that bears an entity's name, with what tells whether it is that entity: its records, one of them, its own qualifier if it has one, and where the entity stands among the candidates the rules found for the string (<paramref name="Rank"/>: 1 for first; null when it is not among them), of how many, and what the first candidate is called.</summary>
public sealed record Waiting(SourceString String, int Records, StringExample? Example, string? Qualifier, int? Rank, int Candidates, string? First);

public sealed record DecidedString(SourceString String, Decision Decision);

/// <summary>What a source's record of a work says of who made it, for one of a string's records: the record, the work, and the agent by its name record's address.</summary>
public sealed record WorkAgent(string System, string RecordId, string? RecordTitle, string Source, string WorkUri, string? WorkTitle, string AgentUri, string? AgentLabel);

/// <summary>One who has decided strings of a project by hand, with how many of those decisions stand and when the first and the last were made.</summary>
public sealed record HandReviewer(string Reviewer, int Count, DateTimeOffset First, DateTimeOffset Last);

/// <summary>What undoing a run removed.</summary>
public sealed record UndoResult(int DecisionsInvalidated, int ProvisionalEntitiesRemoved);

/// <summary>How many strings of one context a run decided by one method.</summary>
public sealed record ContextMethodCount(string Context, string Method, long Count);

/// <summary>How many of a project's live entities (not merged) are in each status and class.</summary>
public sealed record EntityCount(EntityStatus Status, EntityClass Class, long Count);

/// <summary>An authority source loaded into the store: its name, how many records it has, and when it was last loaded.</summary>
public sealed record AuthoritySource(string Source, long Records, DateTimeOffset LoadedAt);

/// <summary>A project: a dataset with its name, identifier base, manifest (context rules, thresholds, sources) and members (design doc 12, section 4).</summary>
public sealed record Project(string Dataset, string Name, string? Description, string IdentifierBase, string? ManifestJson, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

/// <summary>A signed-in person; the login is the reviewer name on decisions.</summary>
public sealed record User(string Login, string? DisplayName, DateTimeOffset CreatedAt, DateTimeOffset? LastSeen);

public static class ProjectRole
{
    public const string Reviewer = "reviewer";
    public const string Operator = "operator";
    public const string Owner = "owner";
    public static readonly string[] All = [Reviewer, Operator, Owner];
    /// <summary>Whether a role includes another's rights: owner includes operator includes reviewer.</summary>
    public static bool Covers(string role, string required) => Array.IndexOf(All, role) >= Array.IndexOf(All, required) && Array.IndexOf(All, role) >= 0;
}

public sealed record Membership(string Dataset, string Login, string Role, DateTimeOffset AddedAt);

/// <summary>Free text a reviewer attached to something: a string ("string:123"), an entity (its URI) or a run.</summary>
public sealed record Note(long Id, string Dataset, string Target, string? Author, string Text, DateTimeOffset CreatedAt);

/// <summary>
/// WHERE A PROJECT STANDS, for its front page (the owner, 2026-12-14: "Decided" had counted the names waiting at the desk and those
/// nothing was found for). Every distinct name is in one of four: matched by the rules, decided by a person, kept as the project's
/// own because nothing was found, or waiting for a person. A record is identified when every name in it is of the first two.
/// </summary>
public sealed record ProjectStanding(long Records, long RecordsNaming, long RecordsIdentified, long ByRules, long ByPeople, long Own, long Waiting,
    IReadOnlyList<WaitingField> WaitingByField, IReadOnlyList<DayOfWork> Days);
public sealed record WaitingField(string Context, long Strings, long Records);
/// <summary>What one person decided on one day: the names, and the records those names are in.</summary>
public sealed record DayOfWork(DateOnly Day, string Who, long Decided, long Records, long OneByOne = 0);

public sealed record StoreCounts(long Entities, long SourceStrings, long Decided, long Unresolved, long Overrides, long AuthorityRecords, long Runs);

/// <summary>The authority namespaces the toolkit recognises, with the URI each identifier lives under.</summary>
public static class AuthorityUris
{
    public const string Ulan = "http://vocab.getty.edu/ulan/";
    public const string Aat = "http://vocab.getty.edu/aat/";
    public const string Tgn = "http://vocab.getty.edu/tgn/";
    public const string Viaf = "http://viaf.org/viaf/";
    public const string Wikidata = "http://www.wikidata.org/entity/";
    public const string Gnd = "https://d-nb.info/gnd/";
    public const string LocNames = "http://id.loc.gov/authorities/names/";
    public const string LocSubjects = "http://id.loc.gov/authorities/subjects/";
    /// <summary>The Library of Congress Genre/Form Terms ("gf2014026098"): a vocabulary of its own, beside names and subjects.</summary>
    public const string LocGenreForms = "http://id.loc.gov/authorities/genreForms/";
    public const string Lux = "https://lux.collections.yale.edu/data/";
    public const string PeriodO = "http://n2t.net/ark:/99152/";
    /// <summary>FAST, OCLC's subject headings: the number without its leading zeros, as OCLC's own records give the address.</summary>
    public const string Fast = "http://id.worldcat.org/fast/";
    /// <summary>MeSH, the National Library of Medicine's subject headings: the address without an edition's year ("…/mesh/D005823"), which is the one that lasts.</summary>
    public const string Mesh = "http://id.nlm.nih.gov/mesh/";

    private static readonly (System.Text.RegularExpressions.Regex Form, string To)[] PageForms =
    [
        (new(@"^https?://(?:www\.|m\.)?wikidata\.org/(?:wiki|entity)/(Q\d+)(?:[/?#].*)?$", System.Text.RegularExpressions.RegexOptions.IgnoreCase), Wikidata + "$1"),
        (new(@"^https?://(?:www\.)?viaf\.org/(?:viaf/|en/viaf/)(\d+)(?:[/?#].*)?$", System.Text.RegularExpressions.RegexOptions.IgnoreCase), Viaf + "$1"),
        (new(@"^https?://vocab\.getty\.edu/(?:page/)?(ulan|aat|tgn)/(\d+)(?:[/?#.].*)?$", System.Text.RegularExpressions.RegexOptions.IgnoreCase), "http://vocab.getty.edu/$1/$2"),
        // Getty's addresses since it remade the vocabularies (2026-12-07): the record as data, and the page a person sees
        (new(@"^https?://data\.getty\.edu/vocab/(ulan|aat|tgn)/(\d+)(?:[/?#.].*)?$", System.Text.RegularExpressions.RegexOptions.IgnoreCase), "http://vocab.getty.edu/$1/$2"),
        (new(@"^https?://(?:www\.)?getty\.edu/research/vocabularies/(ulan|aat|tgn)/(\d+)(?:[/?#.].*)?$", System.Text.RegularExpressions.RegexOptions.IgnoreCase), "http://vocab.getty.edu/$1/$2"),
        (new(@"^https?://id\.loc\.gov/authorities/(names|subjects|genreForms)/([a-z]+\d+(?:-781)?)(?:\.html)?(?:[?#].*)?$", System.Text.RegularExpressions.RegexOptions.IgnoreCase), "http://id.loc.gov/authorities/$1/$2"),
        (new(@"^(?:\(OCoLC\))?fst0*(\d+)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase), Fast + "$1"),
        (new(@"^https?://id\.worldcat\.org/fast/0*(\d+)/?(?:[?#].*)?$", System.Text.RegularExpressions.RegexOptions.IgnoreCase), Fast + "$1"),
        // MeSH: a yearly edition's address ("…/mesh/2027/D005823"), the page a person sees, and https, are the one record
        (new(@"^https?://(?:id\.nlm\.nih\.gov/mesh|meshb\.nlm\.nih\.gov/record/ui\?ui=)/?(?:\d{4}/)?([A-Z]\d{4,})(?:\.html)?(?:[?#&].*)?$", System.Text.RegularExpressions.RegexOptions.IgnoreCase), Mesh + "$1"),
        (new(@"^https?://d-nb\.info/gnd/([0-9X-]+)(?:[/?#].*)?$", System.Text.RegularExpressions.RegexOptions.IgnoreCase), Gnd + "$1"),
        (new(@"^https?://lux\.collections\.yale\.edu/(?:view|data)/([a-z]+/[0-9a-f-]{36})(?:[/?#].*)?$", System.Text.RegularExpressions.RegexOptions.IgnoreCase), Lux + "$1"),
    ];

    /// <summary>
    /// The identifier a pasted address stands for: a person copies what the browser shows, a source's page for the thing
    /// ("https://www.wikidata.org/wiki/Q2216536"), and the identifier is the URI the source gives it ("http://www.wikidata.org/entity/Q2216536").
    /// The owner, 2026-11-14, keeping "Brockley (London, England)" with Wikidata's page as "known elsewhere" and refused: "not in a
    /// recognised namespace". Wikidata, VIAF, Getty, LoC, GND and LUX pages are read so; anything else is returned as given, trimmed.
    /// </summary>
    public static string Canonical(string uri)
    {
        uri = uri.Trim();
        foreach (var (form, to) in PageForms)
            if (form.IsMatch(uri)) return form.Replace(uri, to);
        return uri;
    }

    /// <summary>A Library of Congress identifier's URI: subject headings begin "sh", everything else is a name.</summary>
    public static string Loc(string id) => (id.StartsWith("sh", StringComparison.OrdinalIgnoreCase) ? LocSubjects : id.StartsWith("gf", StringComparison.OrdinalIgnoreCase) ? LocGenreForms : LocNames) + id;

    /// <summary>
    /// An ArchivesSpace agent on any instance: the public URL carries the record's own identity, the agents path with its kind and
    /// number ("https://manuscripts.nls.uk/agents/corporate_entities/1476", the National Library of Scotland's record of the
    /// Edinburgh auctioneers Dowell's; 2026-10-26, the desk). The instance is the host; a host change is the identifier's risk, and an
    /// institutional or SNAC id on the record, when it carries one, is the better identifier beside it.
    /// </summary>
    private static readonly System.Text.RegularExpressions.Regex ArchivesSpaceAgent = new(@"^https?://[^/]+(?:/[^/?#]+)*?/agents/(?:people|corporate_entities|families|software)/\d+/?$", System.Text.RegularExpressions.RegexOptions.Compiled);

    public static bool IsArchivesSpaceAgent(string uri) => ArchivesSpaceAgent.IsMatch(uri);

    /// <summary>The source name for an authority URI ("ulan", "viaf", ...), or "other".</summary>
    public static string SourceOf(string uri)
    {
        if (uri.StartsWith(Ulan, StringComparison.Ordinal)) return "ulan";
        if (uri.StartsWith(Aat, StringComparison.Ordinal)) return "aat";
        if (uri.StartsWith(Tgn, StringComparison.Ordinal)) return "tgn";
        if (uri.StartsWith(Viaf, StringComparison.Ordinal)) return "viaf";
        if (uri.StartsWith(Wikidata, StringComparison.Ordinal)) return "wikidata";
        if (uri.StartsWith(Gnd, StringComparison.Ordinal)) return "gnd";
        if (uri.StartsWith("http://id.loc.gov/", StringComparison.Ordinal)) return "loc";
        if (uri.StartsWith("https://lux.collections.yale.edu/", StringComparison.Ordinal)) return "lux";
        if (uri.StartsWith(PeriodO, StringComparison.Ordinal)) return "periodo";
        if (uri.StartsWith(Fast, StringComparison.Ordinal)) return "fast";
        if (uri.StartsWith(Mesh, StringComparison.Ordinal)) return "mesh";
        if (IsArchivesSpaceAgent(uri)) return "archivesspace";
        return "other";
    }
}

/// <summary>
/// A record of a source system as one collect read it (design doc 12 section 14.1): the system's key, the record's identifier there,
/// its title and date, its naming fields as JSON (field to values), and a fingerprint of what it says apart from its identifier.
/// </summary>
public sealed record SourceRecord(string System, string RecordId, string? Title, string? Date, string? FieldsJson, string? Fingerprint);

/// <summary>The records a string occurs in that share one value of a field, for the desk: the value (null when the records have none), how many records, and the first few.</summary>
/// <summary>
/// A row of the check "places matched outside the home country" as the store gives it (2026-12-23): a place the rules settled, a
/// gazetteer's record it holds that is not in the home place, the entity's strings, and one place of its name that is at home.
/// One row for each such pair of a record held and a place at home.
/// </summary>
public sealed record AbroadRow(string EntityId, string? Label, string MatchedUri, string? MatchedLabel, string MatchedChain,
    IReadOnlyList<long> StringIds, IReadOnlyList<string> Strings, IReadOnlyList<int> Records,
    string HomeUri, string HomeLabel, string HomeChain, int HomeSitelinks, string? HolderId, string? HolderLabel, int HomeNames = 0);

/// <summary>A place of the entity's name in the home place: the gazetteer's record, where it is, how written about, and the project's entity that already holds it, if one does.</summary>
public sealed record AbroadHome(string Uri, string Label, string Chain, int Sitelinks, string? HolderId, string? HolderLabel);

/// <summary>
/// A place the rules matched outside the project's home country on a name written with no qualifier, where the gazetteer has a place
/// of that name at home (the owner, 2026-12-23: "essential for British archives. That doesn't mean overseas matches are always
/// wrong, but they definitely need checking"). Counted before it was built: 38 on a library of some 56,000 records, among them
/// Devon in Pennsylvania and Belfast in Maine, and New York and Denver, which are right. <see cref="Homes"/> has the most written
/// about first, and among those written about alike the one the gazetteer has most names for: a borough or a town has several,
/// a hamlet one or two (read 2026-12-23 on the places called Kingston, Richmond and Newcastle; a rough order, not a judgement).
/// </summary>
/// <param name="Records">
/// The first records its unqualified strings stand in, of those the rules decided and that have no decision of their own (the owner,
/// 2026-12-23: "I'd want to see the records. It may be Boston MA in one record and Boston, Lincs in another").
/// </param>
/// <param name="Waiting">How many such records there are in all.</param>
/// <param name="ByRecord">Some record of those strings has a decision of its own already: what is left is decided record by record too, never by changing the whole entity.</param>
public sealed record AbroadPlace(string EntityId, string? Label, string MatchedUri, string? MatchedLabel, string MatchedChain,
    IReadOnlyList<(long Id, string Raw, int Records)> Strings, IReadOnlyList<AbroadHome> Homes,
    IReadOnlyList<AbroadRecord> Records, int Waiting, bool ByRecord);

/// <summary>
/// A row of the store's reading for the check "authors who had died before the book": one record that a string stands in, where a
/// rule decided the string onto a person whose source states a death before the record's first year. <see cref="Namesakes"/> are
/// the Library of Congress's other people of the string's name with a stated birth, for any of the string's late records.
/// </summary>
/// <param name="DiedBy">The label of the identifier that states the death, and its source.</param>
/// <param name="DecidedAlone">Some record of the entity's rule-decided strings has a decision of its own already.</param>
public sealed record DeadBeforeRow(string EntityId, string? Label, int Died, string? DiedBy, string? DiedSource, string Raw, StringExample Record, int Year, bool DecidedAlone, IReadOnlyList<DeadNamesake> Namesakes);

/// <summary>Another person of the name, as the Library of Congress states them: born, and died when it says; the project's entity that holds the record, when one does.</summary>
public sealed record DeadNamesake(string Uri, string? Label, int Born, int? Died, string? HolderId, string? HolderLabel)
{
    /// <summary>The oldest a person named as the maker of a record is taken to be.</summary>
    public const int OldestAt = 95;
    /// <summary>Alive and adult in <paramref name="year"/>: born at least <see cref="NamesakePerson.YearsBefore"/> and at most <see cref="OldestAt"/> years before it, and not stated dead before it.</summary>
    public bool AliveAt(int year) => Born <= year - NamesakePerson.YearsBefore && Born >= year - OldestAt && (Died is not { } d || d >= year);
}

/// <summary>A record of a listed person that is later than their death: the string, the record as the desk reads it, its year, and the namesakes alive and adult then (their URIs).</summary>
public sealed record DeadRecord(long StringId, string Raw, StringExample Record, int Year, IReadOnlyList<string> AliveThen);

/// <summary>
/// A person the check "authors who had died before the book" lists (2026-12-23): the rules stood a maker's or an agent's string on
/// them, a source of theirs states a death before the first year of a record the string is in, and the Library of Congress has
/// another person of the name who was alive and adult at that record. Most such rows are right (a reprint, a volume of letters,
/// a catalogue of the artist's work): each wants a look.
/// </summary>
/// <param name="Records">The first of the records that wait, earliest first; <see cref="Waiting"/> counts them all.</param>
/// <param name="ByRecord">Some record of the person's strings has a decision of its own already: an answer for every record that is left is then recorded record by record too.</param>
/// <param name="Sort">Where the row stands in the list (<see cref="Reconciliation.CurationService.DeadSort"/>): 0 the likeliest to be wrong.</param>
public sealed record DeadPerson(string EntityId, string? Label, int Died, string? DiedBy, string? DiedSource, IReadOnlyList<DeadRecord> Records, int Waiting, IReadOnlyList<DeadNamesake> Namesakes, bool ByRecord, int Sort);

/// <summary>What an answer at that check did: the entity the records now stand on, whether the whole row was answered with a note, how many records were decided for themselves, and how many still wait.</summary>
public sealed record DeadDone(Entity Entity, bool Whole, int Records, int Left);

/// <summary>A record a listed place's string stands in: the string, and the record as the desk reads it.</summary>
public sealed record AbroadRecord(long StringId, string Raw, StringExample Record);

/// <summary>What a decision at the check did: the entity the records now stand on, how many records it was for (0 when the whole entity was decided), and how many still wait.</summary>
public sealed record AbroadDone(Entity Entity, bool Whole, int Records, int Left);

/// <summary>
/// A place entity whose imported Wikidata item may be a namesake of the place meant (a check on the store's entities; the owner,
/// 2026-11-15): the item and what it says of itself, and the most written-about place of the same name in the project's home place.
/// </summary>
public sealed record AwayRow(string EntityId, string Label, string Status, int Strings, string Item, string? ItemDescription, int ItemSitelinks, string HomeUri, string HomeChain, int HomeSitelinks, string? HomeItem, bool Holds = false, string? HomeKind = null)
{
    /// <summary>The entity's own label, when <see cref="Label"/> is the name the row is about and not the entity's label ("Milano (Tex.)" for the name "Milan"): the second kind of row, a bare name on a place labelled as another.</summary>
    public string? EntityLabel { get; init; }

    /// <summary>The nearest place the home place is in: the first of its chain that is not its own name ("Aberdeenshire" of "Bridgend, Aberdeenshire, Scotland, United Kingdom"); null when the chain has none.</summary>
    public string? Within => HomeChain.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
        .FirstOrDefault(x => x is not ("Europe" or "World") && !string.Equals(x, Label, StringComparison.OrdinalIgnoreCase));

    /// <summary>Where the import's item is, when its record or a pull says: for a distance in words, and a map when the two are far apart.</summary>
    public (double Lat, double Long)? ItemAt { get; init; }
    /// <summary>Where the place at home is, by TGN's record.</summary>
    public (double Lat, double Long)? HomeAt { get; init; }

    /// <summary>The distance between two points on the earth, in kilometres (the haversine formula; a sphere of 6,371 km).</summary>
    public static double Km((double Lat, double Long) a, (double Lat, double Long) b)
    {
        static double Rad(double d) => d * Math.PI / 180;
        var h = Math.Pow(Math.Sin(Rad(b.Lat - a.Lat) / 2), 2) + Math.Cos(Rad(a.Lat)) * Math.Cos(Rad(b.Lat)) * Math.Pow(Math.Sin(Rad(b.Long - a.Long) / 2), 2);
        return 2 * 6371 * Math.Asin(Math.Min(1, Math.Sqrt(h)));
    }
}

/// <summary>A string found by the project's search: the string, how it stands (its valid decision's method and entity, null when undecided) and how many records it is in.</summary>
/// <summary>What a project holds (or held, when removed), by table in the order it is removed; and what of other projects points into it.</summary>
public sealed record ProjectRemoval(string Dataset, IReadOnlyList<(string Table, long Rows)> Holds, long PointedAtByOthers, bool Removed);

public sealed record StringHit(SourceString String, string? Method, string? EntityId, int Records);

/// <summary>A record found by the project's search, with up to twelve of the strings in it (id, field, as written), each of which has a card.</summary>
public sealed record RecordHit(string System, string RecordId, string? Title, string? Date, IReadOnlyList<(long Id, string Context, string Raw)> Strings);

/// <summary>A longer form of a string's name, in the same field, that is already decided onto an entity ("Arno Press" for "Arno"): evidence for the reviewer, not a decision.</summary>
public sealed record LongerForm(long StringId, string Raw, int Records, string EntityId, string? EntityLabel);

/// <summary>What of the project already stands on an authority record: the entity that holds it, and how many decided strings and records that entity carries.</summary>
public sealed record Standing(string EntityId, string? EntityLabel, int Strings, int Records);

/// <summary>
/// Something a source record could say better, on the cataloguers' list (design doc 12 section 14.4): the record by its system and
/// identifier, the field and what it said when the finding was raised, the kind, and what became of it. <see cref="Title"/> and
/// <see cref="Date"/> are the record's, for the list.
/// </summary>
public sealed record Finding(long Id, string Dataset, string System, string RecordId, string? Field, string? Value, string Kind, string? Suggestion, string? Why, long? StringId,
    string? RaisedBy, DateTimeOffset RaisedAt, string Status, string? StatusBy, DateTimeOffset? StatusAt, string? Note, string? Title = null, string? Date = null)
{
    public const string Open = "open", Sent = "sent", Mended = "mended", Declined = "declined";
    public static readonly IReadOnlyList<string> Statuses = [Open, Sent, Mended, Declined];
    /// <summary>The kind of a finding raised when a string is decided as no name and its record wants fixing.</summary>
    public const string NotAName = "not a name";
    /// <summary>The kinds a person may give a finding raised at the desk ("the record is wrong"): a short list, from design doc 12 section 14.4.</summary>
    public static readonly IReadOnlyList<string> DeskKinds = ["spelling", "two values in one field", "truncated", "wrong field", "other"];
}

/// <summary>A decision for one record: what a string means in that record, where it differs from what the string means elsewhere (design doc 12 section 14.3).</summary>
/// <summary>A record decided for itself onto an entity: the record, the field, and the string (with its card) whose text it is.</summary>
public sealed record EntityRecord(long Id, string System, string RecordId, string Field, long? StringId, string? Raw, string? Reviewer, DateTimeOffset DecidedAt);

public sealed record RecordDecision(long Id, string System, string RecordId, string Field, string? EntityId, string? EntityLabel, string? Reviewer, DateTimeOffset DecidedAt);

/// <summary>A string a reviewer set aside at the desk, with the latest note on it: why, when one was given.</summary>
public sealed record ParkedString(long Id, string Context, string Raw, string Method, DateTimeOffset ParkedAt, int Records, string? Note, string? NoteBy);

/// <summary>
/// An entity of a project every one of whose strings looks like no name at all ("S.l.", "Publisher not identified", "S"): a placeholder
/// or a minted entity that stands for nothing. <see cref="Queued"/> is how many of its strings wait at the desk.
/// </summary>
/// <summary>A live place of the project with no gazetteer's and no Wikidata identifier: what the store knows of it before the indexes are asked.</summary>
public sealed record ThinPlaceRow(string EntityId, string? Label, IReadOnlyList<string> Keys, IReadOnlyList<string> Sources, int Strings);

/// <summary>
/// A place that says too little (the fourth check, 2026-11-24): it holds a library's heading or the import's identifiers and no
/// gazetteer record, so nothing says where it is; the gazetteer has records of its name.
/// </summary>
/// <param name="Named">The gazetteer's records bearing one of the entity's names, those in the home place first.</param>
/// <param name="AtHome">How many of them are in the project's home place.</param>
/// <param name="Offer">The record to offer in one press: the only one of the name, or the only one at home. Null when there are several to choose among.</param>
/// <param name="Holder">The entity of the project that already holds the offered record, when one does: the two may be one place.</param>
public sealed record ThinPlace(ThinPlaceRow Row, IReadOnlyList<AuthorityRecord> Named, int AtHome, AuthorityRecord? Offer, Entity? Holder)
{
    /// <summary>The entity's name without its qualifier, for searching the indexes for it.</summary>
    public string Name { get; init; } = "";
    /// <summary>What to search the indexes by: the name and, where the entity's own label says where it is, that, an abbreviation written out ("Cambridge Massachusetts" for "Cambridge, Mass").</summary>
    public string Search { get; init; } = "";
    /// <summary>How many of <see cref="Named"/>, the first of them, are where the entity's own label says it is.</summary>
    public int AsSaid { get; init; }
    /// <summary>The record offered is in the home place, and not where the entity's own label says the entity is: offered apart, to be read before it is given.</summary>
    public bool Doubt { get; init; }
    /// <summary>What kind of place each of <see cref="ThinPlace.Named"/> is, by its URI, as the gazetteer says ("inhabited places", "counties"), where it says.</summary>
    public IReadOnlyDictionary<string, string> Kinds { get; init; } = new Dictionary<string, string>();
    /// <summary>
    /// The identifier the entity already holds that a Wikidata item joins to <see cref="Offer"/>, and to no other of <see cref="Named"/>,
    /// with its source and the item: why that record is the offer, and first, where there were several to choose among.
    /// </summary>
    public (string Uri, string Source, string Item)? JoinedBy { get; init; }
    /// <summary>How much is written of each of <see cref="ThinPlace.Named"/>, by its URI: the sitelinks of the Wikidata item that names it, where one does. Counted only where there are several to choose among.</summary>
    public IReadOnlyDictionary<string, int> Written { get; init; } = new Dictionary<string, int>();
}

/// <summary>An identifier on a person the namesake check lists: the record's own name and the year its source says the person was born, when it says.</summary>
public sealed record NamesakeIdentifier(string Uri, string Source, string? Label, int? Born);

/// <summary>
/// One identifier on a person that was joined to another source's dated record only because it was its source's one record of the name
/// (the seventh check, 2026-12-14; the second usability run found an entity holding a library's writer on art with a list of artists'
/// "American designer"): the string it was joined for, and the dated record it was joined to.
/// </summary>
public sealed record LoneJoinRow(long StringId, string Raw, string EntityId, string? EntityLabel, string Uri, string Source, string? Label, string? DatedUri, string? DatedSource, string? DatedLabel);

/// <summary>A <see cref="LoneJoinRow"/> the rules as they now stand would not join, with why, and what each record says of its person.</summary>
public sealed record LoneJoin(LoneJoinRow Row, string Why, string? Says, string? DatedSays);

/// <summary>
/// A person an identifier of whose says was born after, or too few years before, the earliest of the records the entity's strings stand in:
/// aligned to a namesake (the fifth check, 2026-11-27; the desk run of 2026-11-25 found James Thomson, on a record of 1824, aligned to an
/// actress born in 1989). <see cref="FirstYear"/> is that earliest record's year.
/// </summary>
public sealed record NamesakePerson(string EntityId, string? Label, int FirstYear, IReadOnlyList<long> StringIds, IReadOnlyList<string> Strings, IReadOnlyList<NamesakeIdentifier> Identifiers)
{
    /// <summary>The fewest years a person is before the first record that names them as its author or its subject: a birth later than this before it is another person's.</summary>
    public const int YearsBefore = 15;
    public bool BornTooLate(NamesakeIdentifier i) => i.Born is { } b && b > FirstYear - YearsBefore;

    /// <summary>
    /// The birth year a heading itself carries ("Housman, Laurence, 1865-1959"): where a source's own date field disagrees with its heading
    /// the heading is believed (the Library of Congress gives that record a birth of 1965 in its date field, and Ethel Walker's one of 181).
    /// </summary>
    public static int? BirthInHeading(string? label) =>
        label is not null && System.Text.RegularExpressions.Regex.Match(label, @",\s*(?:b\.\s*|born\s+)?(1[0-9]{3}|20[0-2][0-9])\??\s*-") is { Success: true } m ? int.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) : null;
    /// <summary>The identifiers the check would keep: where one at least was born in time, all but those born too late; where none was, none (the cluster is another person's).</summary>
    public IReadOnlyList<NamesakeIdentifier> Kept => Identifiers.Any(i => i.Born is not null && !BornTooLate(i)) ? Identifiers.Where(i => !BornTooLate(i)).ToList() : [];
}

public sealed record NotNameEntity(string EntityId, string? Label, string Class, IReadOnlyList<long> StringIds, IReadOnlyList<string> Strings, int Records, int Queued);

/// <summary>
/// Two of a project's entities that may be one thing: their authority records say so (<see cref="Linked"/>: a record one holds
/// names a record the other holds as the same), or they bear one label (<see cref="SameLabel"/>). With how many records stand on each.
/// </summary>
public sealed record PossibleDuplicate(string AId, string? ALabel, string AClass, int ARecords, string BId, string? BLabel, string BClass, int BRecords, bool Linked, bool SameLabel, string? AAbout = null, string? BAbout = null);

public sealed record RecordGroup(string? Value, int Records, IReadOnlyList<StringExample> First);
