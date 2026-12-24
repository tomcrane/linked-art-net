using System.Text.Json;
using System.Text.Json.Serialization;

namespace LinkedArtNet.Alignment.Reconciliation;

/// <summary>
/// What a project tells the reconciler (design doc 12, section 4; doc 10, section 5): the context rules, the
/// thresholds, the single-source rule. Stored as the project's manifest JSON; the pipeline runner (doc 10, step 4)
/// adds the sources and adapters to it.
/// </summary>
public sealed record ProjectManifest
{
    public Dictionary<string, ContextRuleJson> Contexts { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// What this project reads from its records BEYOND what the format's own rules read: a field whose meaning is this catalogue's
    /// to state (MARC's 653, an uncontrolled index term, is keywords in most catalogues and the former owners in an auction
    /// library's: the owner, 2026-12-04, "yes I agree": not gathered by MARC's rules, said by the project). Each names a context
    /// of <see cref="Contexts"/>.
    /// </summary>
    public List<LinkedArtNet.Alignment.Import.FieldReading> Readings { get; init; } = [];

    /// <summary>For an export that is not MARC: the fields that name a record and give its title and year. Null for MARC, whose own fields these are.</summary>
    public LinkedArtNet.Alignment.Import.RecordReading? Record { get; init; }

    /// <summary>
    /// HOW EACH SOURCE SYSTEM'S FILE IS READ, where the file is neither MARC nor EAD and a person confirmed its reading
    /// (<see cref="LinkedArtNet.Alignment.Import.SourceReadings"/>): by the system's name, the field that names a record, its
    /// title and date, and the fields gathered as names. A source with rules here is read by them; one with none is read by
    /// the project's one older slot (<see cref="Record"/> and <see cref="Readings"/>), which keeps its meaning. Null where
    /// no source has rules of its own.
    /// </summary>
    public Dictionary<string, LinkedArtNet.Alignment.Import.SourceRulesJson>? SourceRules { get; init; }

    /// <summary>The rules a source system has of its own; null where it has none.</summary>
    public LinkedArtNet.Alignment.Import.SourceRulesJson? RulesOf(string system) =>
        SourceRules?.FirstOrDefault(kv => string.Equals(kv.Key, system, StringComparison.OrdinalIgnoreCase)).Value;

    /// <summary>
    /// How a file of a source system that is neither MARC nor EAD is read: by the system's own rules where it has them, else by
    /// the project's one older slot where that says which field names a record; null where neither says.
    /// </summary>
    public (LinkedArtNet.Alignment.Import.RecordReading Record, IReadOnlyList<LinkedArtNet.Alignment.Import.FieldReading> Readings, bool OfSource)? ReadingOf(string system) =>
        RulesOf(system) is { } own ? (own.Record, own.Readings, true) : Record is { } record ? (record, Readings, false) : null;
    public double AcceptScore { get; init; } = 0.9;
    public double ReviewScore { get; init; } = 0.6;
    public int MinIndependentSources { get; init; } = 2;
    public bool AcceptSingleSourceWithDates { get; init; } = true;
    /// <summary>Accept an undated string's single exact match in one source when it is the only candidate at any score (policy; see ReconcilerOptions).</summary>
    public bool AcceptUniqueExactSingleSource { get; init; } = true;
    public bool MintWhenNothingFound { get; init; } = true;
    /// <summary>Where the dataset's places mostly are, for a qualifier TGN knows in several countries (finding 71).</summary>
    public string? HomePlace { get; init; }
    /// <summary>
    /// The trades of the catalogue, as a record's biography names them ("auctioneer", "dealer"): a name with an honorific ("Mr Farebrother")
    /// that one tied record bears whole is carried when the record is a body, or a person of one of these trades (finding 109); a person of
    /// no listed trade is shown and left to the desk. Project knowledge, not the toolkit's: a sale-catalogue library's list is not a museum's.
    /// Empty, persons are never carried by it.
    /// </summary>
    public List<string> Trades { get; init; } = [];
    /// <summary>
    /// Words that say a name is a body's ("Gallery", "Foundation", "Press"), as this catalogue writes them: in a field of bodies a
    /// string with one of them (not as its first word, where it is a surname) does not take a record its source types as a person
    /// without a person's say. A legal suffix ("Ltd"), an ampersand and "Messrs" say so in any project; these are the project's own.
    /// </summary>
    public List<string> BodyWords { get; init; } = [];
    /// <summary>
    /// What a cataloguer writes when the item does not say: "s.n." (sine nomine, no publisher named), "S.l." (sine loco, no place),
    /// RDA's "publisher not identified". A string that is one of these, whatever its case, spacing and brackets, is decided as not a
    /// name (<see cref="DecisionMethod.NotAName"/>) and no entity is made of it (the owner, 2026-11-22). The forms are a catalogue's
    /// conventions, so they are the project's to list. Empty, nothing is so decided.
    /// </summary>
    public List<string> NotNames { get; init; } = [];
    /// <summary>
    /// The records a collect makes no strings of: a class of material the project does not align yet, records that are not on the
    /// shelf. The record itself is kept, and a string known from another record still has its occurrence there; lifting a rule and
    /// collecting again is how such a class is added later (the owner, 2026-11-29, of a photographic archive held in a library's
    /// catalogue: "a good use case for adding an additional source later"). Empty, every record yields its strings.
    /// </summary>
    public List<LeaveOutRule> LeaveOut { get; init; } = [];
    /// <summary>Roles of a personal name ("former owner", "donor") whose strings are not made: the name is the item's history, not its making.</summary>
    public List<string> RolesNotMade { get; init; } = [];
    /// <summary>What a publisher value begins with when it is a statement and no name ("Printed for", "Printed by"): no string is made of it.</summary>
    public List<string> PublisherStatements { get; init; } = [];

    private static string Plain(string s) => s.Replace("(", "").Replace(")", "").Trim().ToUpperInvariant();

    /// <summary>Why a record is left out, in the rule's own words, or null when it is not. <paramref name="field"/> gives the record's values of a field ("id" for its identifier).</summary>
    public string? LeftOut(Func<string, IReadOnlyList<string>> field)
    {
        foreach (var rule in LeaveOut)
        {
            bool Meets(string name, string? equal, string? starts) => field(name).Select(Plain).Any(v =>
                (equal is null || v == Plain(equal)) && (starts is null || v.StartsWith(Plain(starts), StringComparison.Ordinal)));
            if ((rule.Is is null && rule.StartsWith is null) || !Meets(rule.Field, rule.Is, rule.StartsWith)) continue;
            if (rule.AndField is not null && !Meets(rule.AndField, null, rule.AndStartsWith)) continue;
            return rule.Why ?? $"{rule.Field} {rule.Is ?? rule.StartsWith + "..."}";
        }
        return null;
    }

    /// <summary>Whether a value of a field is made a string of: not a publisher that is a statement, nor a personal name in a role the project does not make.</summary>
    public bool Makes(string context, string value)
    {
        if (context == "publisher" && PublisherStatements.Any(p => value.TrimStart('[', ' ').StartsWith(p, StringComparison.OrdinalIgnoreCase))) return false;
        var v = value.TrimEnd();
        if (context == "persauthorfull" && RolesNotMade.Count > 0 && v.EndsWith(')') && v.LastIndexOf('(') is >= 0 and var open
            && RolesNotMade.Contains(v[(open + 1)..^1].Trim(), StringComparer.OrdinalIgnoreCase)) return false;
        return true;
    }

    /// <summary>
    /// The project's houses of several branches: a name the catalogue writes one way for bodies it keeps apart, told apart by where
    /// the record says the item was issued (the owner, 2026-12-01, of the auction houses: "it would be several entities, several
    /// branches, as the distinctions are probably more important here"). A project's own knowledge: empty, no string is so decided.
    /// </summary>
    public List<HouseRule> Houses { get; init; } = [];

    /// <summary>
    /// What a person has said of the families among the project's names of bodies (the owner, 2026-12-01: the stage before the
    /// reconcile; "National Gallery (Great Britain)" and "National Gallery" are the same, "National Gallery (Washington, D.C.)" is
    /// different). The project's own knowledge, made on the workbench's Families page.
    /// </summary>
    public List<FamilyRule> Families { get; init; } = [];

    /// <summary>
    /// The phrases that join two bodies in one name ("Irish Academic Press in association with the National Gallery of Ireland":
    /// the owner, 2026-12-01, "that's kind of two publishers"). The families are found from each side by itself. General English
    /// of imprints; a project of another language writes its own. The reconcile does not yet split a name at them.
    /// </summary>
    /// <summary>
    /// Whether a body that changed its name is ONE thing under both names ("National Gallery of Scotland", "Scottish National
    /// Gallery") unless a person says otherwise for a family: the project's default for the tick on the Families page, which is
    /// sent to the helper (the owner, 2026-12-01: "family-specific, with a project default").
    /// </summary>
    public bool RenamedIsOne { get; init; } = true;

    /// <summary>
    /// The fields in which a waiting name may be decided as the one a library's record of its book names (<see cref="WorkRule"/>,
    /// which says what it asks before it decides). None unless the project says: the rule goes by another library's cataloguing,
    /// which is sometimes wrong about which person of a name wrote a book, and a project chooses to trust it (the owner,
    /// 2026-12-18: less work at the desk against a misplaced confidence in a namesake's record).
    /// </summary>
    public List<string> ByWorkRecord { get; init; } = [];

    public List<string> Joiners { get; init; } = ["in association with", "in conjunction with", "in collaboration with", "in partnership with", "in co-operation with", "in cooperation with"];

    /// <summary>The local indexes to consult, in order.</summary>
    public List<string> Sources { get; init; } = ["ulan", "aat", "tgn", "loc", "lcsh"];
    /// <summary>
    /// The source systems the project's records come from, by the key a collect is given (design doc 12 section 14.1): a library
    /// catalogue, an archive catalogue, a museum's. A record is named by its system and its identifier there together.
    /// </summary>
    public Dictionary<string, SourceSystemJson> Systems { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// What each source system's export becomes in the Linked Art output, by the system's key: the project's OUTPUT PROFILES
    /// (the owner, 2026-12-05: in the store, with the project's other knowledge). Nothing of the matching reads them.
    /// </summary>
    /// <summary>
    /// THE SHAPE OF THE PROJECT'S ADDRESSES (the owner, 2026-12-05: "this should be configurable per project, because PMC
    /// revealed a problem where an entity changes its class, leaving it with a misleading URI"): the path segment an entity of a
    /// class is minted under, by the class's name ("Person": "agent"), with "*" for every class not named ("*": "entity": no
    /// class in any address). Null: the usual ones (person, group, place, concept, period, event). It is read when an entity is
    /// MINTED: entities a project already has keep their addresses, so it is a choice for a project's start.
    /// </summary>
    public Dictionary<string, string>? Addresses { get; init; }

    /// <summary>The project's identifier scheme under its base: the usual segments, or its own (<see cref="Addresses"/>).</summary>
    public IdentifierScheme Scheme(string identifierBase)
    {
        if (Addresses is not { Count: > 0 }) return new IdentifierScheme(identifierBase);
        var segments = new Dictionary<EntityClass, string>();
        foreach (var cls in Enum.GetValues<EntityClass>())
            if (Addresses.FirstOrDefault(a => string.Equals(a.Key, cls.ToString(), StringComparison.OrdinalIgnoreCase)).Value is { Length: > 0 } own) segments[cls] = own;
            else if (Addresses.GetValueOrDefault("*") is { Length: > 0 } every) segments[cls] = every;
            else if (IdentifierScheme.DefaultSegments.TryGetValue(cls, out var usual)) segments[cls] = usual;
        return new IdentifierScheme(identifierBase, segments);
    }

    public Dictionary<string, LinkedArtNet.Alignment.Output.OutputProfile> Output { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The archive descriptions that are not written in the output: a field of the description decides (a draft, one not open, a
    /// class of records the project does not publish). A person's decision, counted at every run; the descriptions stay in the
    /// export and in the store. Empty, every description is written.
    /// </summary>
    public List<LinkedArtNet.Alignment.Output.LeaveOut> ArchiveLeaveOut { get; init; } = [];

    /// <summary>A source system named to a person: the manifest's name for it, or its key.</summary>
    public string SystemName(string system) => Systems.TryGetValue(system, out var s) && !string.IsNullOrWhiteSpace(s.Name) ? s.Name : system;

    /// <summary>The page of a record in its own system, when the manifest has a template for the system (<c>{id}</c> is the record's identifier); null otherwise.</summary>
    public string? RecordUrl(string system, string recordId) =>
        Systems.TryGetValue(system, out var s) && !string.IsNullOrWhiteSpace(s.RecordUrl) ? s.RecordUrl.Replace("{id}", Uri.EscapeDataString(recordId), StringComparison.Ordinal) : null;

    /// <summary>The field a string's records are grouped by at the desk unless the reviewer chooses another: the context's own setting, else the publisher for a place and the place for anything else.</summary>
    public string GroupBy(string context) =>
        Contexts.TryGetValue(context, out var c) && !string.IsNullOrWhiteSpace(c.GroupBy) ? c.GroupBy : context.StartsWith("place", StringComparison.OrdinalIgnoreCase) ? "publisher" : "place";

    public static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull, Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) } };

    public string ToJson() => JsonSerializer.Serialize(this, JsonOptions);

    /// <summary>A context named to a reviewer: the manifest's label for it ("place of publication"), or the context's own name.</summary>
    public string FieldName(string? context) => context is not null && Contexts.TryGetValue(context, out var c) && !string.IsNullOrWhiteSpace(c.Label) ? c.Label : context ?? "";

    /// <summary>What the field holds, in a sentence, when the manifest says.</summary>
    public string? FieldAbout(string? context) => context is not null && Contexts.TryGetValue(context, out var c) && !string.IsNullOrWhiteSpace(c.About) ? c.About : null;

    public static ProjectManifest FromJson(string? json) => string.IsNullOrWhiteSpace(json) ? new ProjectManifest() : JsonSerializer.Deserialize<ProjectManifest>(json, JsonOptions) ?? new ProjectManifest();

    public ReconcilerOptions ToOptions() => new()
    {
        AcceptScore = AcceptScore,
        ReviewScore = ReviewScore,
        MinIndependentSources = MinIndependentSources,
        AcceptSingleSourceWithDates = AcceptSingleSourceWithDates,
        AcceptUniqueExactSingleSource = AcceptUniqueExactSingleSource,
        MintWhenNothingFound = MintWhenNothingFound,
        HomePlace = HomePlace,
        Trades = Trades,
        BodyWords = BodyWords,
        Families = Families,
        NotNames = NotNames,
        Contexts = Contexts.ToDictionary(kv => kv.Key, kv => kv.Value.ToRule(Joiners), StringComparer.OrdinalIgnoreCase),
    };

    /// <summary>How the PMC library's fields are read: the old source_string_map sources. Sale catalogues name auctioneers and dealers in corpauthor and publisher, some of them people.</summary>
    public static ProjectManifest PmcDefault => new()
    {
        HomePlace = "United Kingdom", // a British art library's places (finding 71)
        // the Heritage library catalogue; its record identifier is the standard number (an ISBN where the book has one, else a lettered
        // number by kind of material: profiled 2026-11-15). No template: the assistant does not know of a page per record to link to
        Systems = new Dictionary<string, SourceSystemJson>(StringComparer.OrdinalIgnoreCase)
        {
            ["library"] = new("Library catalogue", "standard number"),
            // the archive, catalogued in DScribe (collected 2026-11-28): its authority file and its descriptions
            [Import.DScribeArchiveCollector.AuthoritySystem] = new("Archive authority file", "authority code"),
            [Import.DScribeArchiveCollector.DescriptionSystem] = new("Archive catalogue", "reference number"),
        },
        // AACR2's forms and RDA's, as the PMC records write them (counted 2026-11-22: some 1,280 records); the list was put to the owner first
        NotNames = ["s.n.", "s.l.", "publisher not identified", "place of publication not identified"],
        // what the 2024 process left out (branch pmc-2, PmcTransformer/Library/Helpers.cs ShouldSkipRecord and Processor.cs), each
        // counted on the first build of a project with no import, 2026-11-30: 6,579 records of the photographic archive (3,423
        // strings only they have), journals 523 (492), missing 298 (198), ordered 90 (96), unavailable 4, in quarantine 1; nearly
        // none of those strings is in the working project. Its rule for a title starting "*" is NOT taken: 44 of the 45 strings
        // of such records are in the working project
        LeaveOut =
        [
            new("class", Is: "PHOTOGRAPHIC ARCHIVE", AndField: "corpauthor", AndStartsWith: "Paul Mellon Centre", Why: "the photographic archive, to be added as a source of its own"),
            new("medium", Is: "Journal", Why: "a journal"),
            new("class", StartsWith: "JOURNALS", Why: "a journal"),
            new("class", Is: "MISSING", Why: "missing from the shelf"),
            new("class", Is: "ORDERED", Why: "ordered, not yet held"),
            new("class", Is: "UNAVAILABLE", Why: "unavailable"),
            new("class", Is: "IN QUARANTINE", Why: "in quarantine"),
            new("id", Is: "Q$", Why: "a record made by the catalogue's verification program"),
        ],
        // Christie's, the worked example (2026-12-01). The plain name is in some 2,400 records: London 1,650, South Kensington 280, New
        // York 175, none 160, King Street 47, Edinburgh 12, Paris 11, Glasgow 10. The owner: a record with no place is London's, and
        // King Street is London. Each address below is the Library of Congress's heading for that branch, read from the index
        // (id.loc.gov, 2026-12-01); a place not listed is left to the desk. Sotheby's and Phillips are to follow the same way.
        Houses =
        [
            // the house's older names follow the same rule (the owner, 2026-12-01: the five overrides of 2024 that sent them to the
            // general entity "should now follow the new rules, whatever they would have done with them")
            new("Christie's", ["christie's", "christies", "christie's (firm)", "christie & manson", "christie & manson [christie's]", "christie and manson [christie's]", "christie, manson & woods", "mr christie"], ["corpauthor", "publisher"],
            [
                new("South Kensington", "http://id.loc.gov/authorities/names/n89608778"),   // Christie's South Kensington, Ltd.
                new("King Street", "http://id.loc.gov/authorities/names/n50076801"),         // Christie, Manson & Woods
                new("New York", "http://id.loc.gov/authorities/names/n78030892"),            // Christie, Manson & Woods International Inc.
                new("Edinburgh", "http://id.loc.gov/authorities/names/nr2001020847"),        // Christie's Scotland
                new("Glasgow", "http://id.loc.gov/authorities/names/nr2001020847"),
                new("Amsterdam", "http://id.loc.gov/authorities/names/n86059677"),           // Christie's Amsterdam B.V.
                new("Paris", "http://id.loc.gov/authorities/names/no2002004013"),            // Christie's Paris
                new("Monaco", "http://id.loc.gov/authorities/names/n95123004"),              // Christie's Monaco S.A.M.
                new("Monte Carlo", "http://id.loc.gov/authorities/names/n95123004"),
                new("Hong Kong", "http://id.loc.gov/authorities/names/no97018215"),          // Christie's Hong Kong
                new("London", "http://id.loc.gov/authorities/names/n50076801"),
            ], NoPlace: "http://id.loc.gov/authorities/names/n50076801",
            // a sale held at a country house (Wrotham Park, Woburn) is the London firm's: the owner, 2026-12-01; so is any place not listed
            Otherwise: "http://id.loc.gov/authorities/names/n50076801"),
        ],
        RolesNotMade = ["former owner", "donor"],       // 153 and 48 strings, none in the working project
        PublisherStatements = ["Printed for", "Printed by"], // 792 strings, 21 in the working project
        // the assistant's list, from this catalogue's corporate authors and publishers (2026-12-01)
        BodyWords = ["gallery", "galleries", "museum", "museums", "society", "foundation", "trust", "press", "institute", "institution", "council", "university",
            "association", "company", "club", "library", "centre", "center", "academy", "college", "school", "publications", "publishers", "books", "editions"],
        Trades = ["auction", "dealer", "bookseller", "book seller", "printseller", "print seller", "publisher", "stationer"], // the sale catalogues' own trades (finding 109)
        Contexts = new Dictionary<string, ContextRuleJson>(StringComparer.OrdinalIgnoreCase)
        {
            // the labels and sentences are the assistant's reading of the PMC library export's field names and of the records seen in
            // them (2026-11-13), not the library's own documentation: the cataloguers' to correct
            ["persauthorfull"] = new([EntityClass.Person], "default", NamesMakers: true, Label: "personal author", About: "A person named on the record as author, editor or other contributor, with the role when given."),
            // the archive's authority file: a name as ISAAR writes it ("Abbott; Lemuel Francis (ca.1760-1803)"), with the identifier a
            // cataloguer gave it in the record's own field; a family is a body
            [Import.DScribeArchiveCollector.NameContext] = new([EntityClass.Person], "ead", AssertedField: Import.DScribeArchiveCollector.IdentifierField, GroupBy: "level", Label: "archive name", About: "A person the archive has an authority record for: someone whose papers it holds, or who is named in them."),
            [Import.DScribeArchiveCollector.FamilyContext] = new([EntityClass.Group], "ead", AssertedField: Import.DScribeArchiveCollector.IdentifierField, GroupBy: "level", Label: "archive family", About: "A family the archive has an authority record for."),
            ["corpauthor"] = new([EntityClass.Group, EntityClass.Person], "default", Parts: new(PartsShape.List, ";"), NamesAgents: true, Label: "corporate author", About: "A body named as the record's author: a gallery, a society, and on a sale catalogue the auction house or dealer."),
            ["publisher"] = new([EntityClass.Group, EntityClass.Person], "default", Parts: new(PartsShape.List, ";"), NamesAgents: true, Label: "publisher", About: "Who published the item, as the record gives it; on a sale catalogue often the auctioneer."),
            ["place"] = new([EntityClass.Place], Qualified: true, Parts: new(PartsShape.List, ";"), Label: "place of publication", About: "Where the item was published, as the record gives it; several places are separated by semicolons."),
            // a precoordinated LCSH heading: looked up whole, else decided as its parts; the head may be a dated name heading
            // a heading without "--" is decided whole, and a dated name heading ("Atken, J, fl 1783", "Reuss, Albert, 1889-1975") reads
            // through the MARC profile as its head would (finding 46, 2026-10-22); the manifest needs refreshing for this
            ["keywords"] = new([EntityClass.Type, EntityClass.Person, EntityClass.Group, EntityClass.Place], "marc", Home: "lcsh", ParseDatedOnly: true, Parts: new(PartsShape.Compound, "--", Context: "keywords:sub", HeadContext: "keywords:head"), Collections: ["LCSHAuthorizedHeadings"], Label: "subject heading", About: "What the item is about: a subject heading as the cataloguer wrote it, whole."),
            ["keywords:head"] = new([EntityClass.Type, EntityClass.Person, EntityClass.Group, EntityClass.Place], "marc", Home: "lcsh", ParseDatedOnly: true, Collections: ["LCSHAuthorizedHeadings"], Label: "subject, main heading", About: "The first part of a subject heading that has subdivisions: the person, body, place or topic the item is about."),
            // a library's subdivisions are more often forms ("--Catalogs", "--Exhibitions") than topics where LCSH has both
            ["keywords:sub"] = new([EntityClass.Type, EntityClass.Place, EntityClass.Period], Home: "lcsh", Collections: ["GenreFormSubdivisions", "Subdivisions"], Label: "subject subdivision", About: "A later part of a subject heading: a form (\"Exhibitions\"), a place, a period or a narrower topic."),
        },
    };

    /// <summary>
    /// What differs from another manifest, in words for a page or a console (contexts present on one side only or read
    /// differently, the sources, the thresholds and policies), naming the two sides as the caller says.
    /// </summary>
    public IReadOnlyList<string> Differences(ProjectManifest other, string thisName = "this manifest", string otherName = "the other")
    {
        var d = new List<string>();
        var cmp = StringComparer.OrdinalIgnoreCase;
        foreach (var k in Contexts.Keys.Except(other.Contexts.Keys, cmp).OrderBy(x => x, cmp)) d.Add($"context {k} is in {thisName} only");
        foreach (var k in other.Contexts.Keys.Except(Contexts.Keys, cmp).OrderBy(x => x, cmp)) d.Add($"context {k} is in {otherName} only");
        foreach (var k in Contexts.Keys.Intersect(other.Contexts.Keys, cmp).OrderBy(x => x, cmp))
        {
            // a label or its sentence is how a field is named to a reviewer, not how it is read
            if (JsonSerializer.Serialize(Contexts[k] with { Label = null, About = null }, JsonOptions) != JsonSerializer.Serialize(other.Contexts[k] with { Label = null, About = null }, JsonOptions)) d.Add($"context {k} is read differently");
            else if (Contexts[k].Label != other.Contexts[k].Label || Contexts[k].About != other.Contexts[k].About) d.Add($"context {k} is named or described differently");
        }
        if (!Sources.SequenceEqual(other.Sources, cmp)) d.Add($"the sources ({string.Join(", ", Sources)} against {string.Join(", ", other.Sources)})");
        if (AcceptScore != other.AcceptScore || ReviewScore != other.ReviewScore || MinIndependentSources != other.MinIndependentSources
            || AcceptSingleSourceWithDates != other.AcceptSingleSourceWithDates || AcceptUniqueExactSingleSource != other.AcceptUniqueExactSingleSource || MintWhenNothingFound != other.MintWhenNothingFound)
            d.Add("the thresholds or policies");
        if (!string.Equals(HomePlace, other.HomePlace, StringComparison.Ordinal)) d.Add($"the home place ({HomePlace ?? "none"} against {other.HomePlace ?? "none"})");
        if (!Trades.SequenceEqual(other.Trades, cmp)) d.Add($"the trades ({(Trades.Count == 0 ? "none" : string.Join(", ", Trades))} against {(other.Trades.Count == 0 ? "none" : string.Join(", ", other.Trades))})");
        if (JsonSerializer.Serialize(Houses, JsonOptions) != JsonSerializer.Serialize(other.Houses, JsonOptions)) d.Add($"the house rules ({Houses.Count} against {other.Houses.Count})");
        // what a person said of the families is the project's own knowledge and no part of a set of rules: it is not compared
        if (!NotNames.SequenceEqual(other.NotNames, cmp)) d.Add($"the strings that are not names ({(NotNames.Count == 0 ? "none" : string.Join(", ", NotNames))} against {(other.NotNames.Count == 0 ? "none" : string.Join(", ", other.NotNames))})");
        return d;
    }
}

/// <summary>A <see cref="ContextRule"/> as the manifest writes it.</summary>
/// <param name="Label">The field's name in plain words, for a reviewer ("place of publication" for <c>place</c>); the context's own name stands when there is none (the owner, 2026-11-13).</param>
/// <param name="About">A sentence on what the field holds in this catalogue, for the desk's and the entity page's help.</param>
/// <param name="NamesMakers">The field names who made the item (author, editor), so a person named in it was alive at the record's date (see <see cref="ContextRule"/>).</param>
/// <param name="GroupBy">The record field a string's records are grouped by at the desk (design doc 12 section 14.6): the field that most often tells two things of one name apart.</param>
public sealed record ContextRuleJson(List<EntityClass> Classes, string? AgentProfile = null, bool? Qualified = null, PartsRuleJson? Parts = null, string? Home = null, bool? ParseDatedOnly = null, List<string>? Collections = null, string? Label = null, string? About = null, string? GroupBy = null, bool? NamesMakers = null, string? AssertedField = null, bool? NamesAgents = null)
{
    public ContextRule ToRule(IReadOnlyList<string>? joiners = null) => new(Classes, AgentProfile, Qualified ?? false, Parts?.ToRule(joiners), Home, ParseDatedOnly ?? false, Collections, NamesMakers ?? false, AssertedField, NamesAgents ?? false);
}

/// <summary>A source system as the manifest describes it (design doc 12 section 14.1).</summary>
/// <param name="Name">What people call it ("Library catalogue").</param>
/// <param name="Identifier">What its record identifier is, in the cataloguer's words ("standard number", "reference code").</param>
/// <param name="RecordUrl">A template for a record's own page in the system, <c>{id}</c> standing for the identifier; none when the system has no pages to link to.</param>
public sealed record SourceSystemJson(string? Name = null, string? Identifier = null, string? RecordUrl = null);

/// <summary>A <see cref="PartsRule"/> as the manifest writes it: <c>{ "shape": "list", "separator": ";" }</c> or <c>{ "shape": "compound", "separator": "--", "context": "keywords:sub", "headContext": "keywords:head" }</c>.</summary>
/// <param name="Joined">For a list: the project's joining phrases (<see cref="ProjectManifest.Joiners"/>) separate members too ("X in association with Y" names X and Y).</param>
/// <param name="ForBy">For a list: "(Published) for X by Y" names Y and X.</param>
/// <param name="Stated">Values whose parts a person has said, as written: <c>{ "A and B": ["A", "B"] }</c>; one part keeps a value whole.</param>
public sealed record PartsRuleJson(PartsShape Shape, string Separator, string? Context = null, string? HeadContext = null,
    bool? Joined = null, bool? ForBy = null, Dictionary<string, List<string>>? Stated = null)
{
    public PartsRule ToRule(IReadOnlyList<string>? joiners = null) => new(Shape, Separator, Context, HeadContext,
        Joined == true ? joiners : null, ForBy ?? false,
        Stated is { Count: > 0 } ? Stated.ToDictionary(kv => kv.Key.Trim(), kv => (IReadOnlyList<string>)kv.Value, StringComparer.Ordinal) : null);
}

/// <summary>
/// One kind of record a collect makes no strings of: a field ("class", "medium", "id" for the record's identifier) whose value is, or
/// starts with, the text given, case and round brackets apart; with <paramref name="AndField"/>, only where that field too has a
/// value starting with <paramref name="AndStartsWith"/>. <paramref name="Why"/> is said in the collect's report.
/// </summary>
public sealed record LeaveOutRule(string Field, string? Is = null, string? StartsWith = null, string? AndField = null, string? AndStartsWith = null, string? Why = null);

/// <summary>
/// One house of several branches: the strings that name it (as the store keys them: lower case), in which fields, and which entity a
/// record's place makes it. The places are tried in order and the first that the record's place contains decides, so a district
/// stands before its city ("South Kensington" before "London"). <paramref name="NoPlace"/> is for a record that gives no place;
/// a record whose place is none of those listed is left to the desk.
/// </summary>
/// <param name="Otherwise">What a record of a place not listed is; null leaves such a record to the desk. For a house whose head office conducted the sales held elsewhere (a sale at a country house).</param>
public sealed record HouseRule(string Name, List<string> Strings, List<string> Fields, List<HousePlace> Places, string? NoPlace = null, string? Otherwise = null)
{
    /// <summary>The record or entity a record of these places is decided as; null where the rule does not say.</summary>
    public string? For(IReadOnlyList<string> places)
    {
        // "[S.l.]" (sine loco) is the cataloguer saying the record gives no place
        var given = places.Select(p => p.Trim().Trim('[', ']', '?', ' ')).Where(p => p.Length > 0 && !System.Text.RegularExpressions.Regex.IsMatch(p, @"^s\.?\s?l\.?$", System.Text.RegularExpressions.RegexOptions.IgnoreCase)).ToList();
        if (given.Count == 0) return NoPlace;
        foreach (var rule in Places)
            if (given.Any(p => p.Contains(rule.Place, StringComparison.OrdinalIgnoreCase))) return rule.Is;
        return Otherwise;
    }
}

/// <summary>A place a record may give ("New York"; a part of what it says is enough) and the address of the record, or of the project's entity, the house is there.</summary>
public sealed record HousePlace(string Place, string Is);

/// <summary>
/// What a person said of one family of names. Each THING is names that are one thing written several ways; a name of the family
/// in no thing is a thing by itself, kept apart from the others; a family LEFT was looked at and nothing said.
/// </summary>
/// <param name="Key">The family's first word or phrase, as it was found.</param>
/// <param name="Names">Every name of the family as it stood when this was said (folded), so that a name met later is known to be new.</param>
/// <param name="Relations">How the bodies of the family are connected, as a person kept it: null where none was ever kept.</param>
public sealed record FamilyRule(string Key, List<FamilyThing> Things, List<string> Names, bool Left = false, string? By = null, DateTimeOffset? At = null, List<FamilyRelation>? Relations = null)
{
    /// <summary>
    /// Other words or phrases whose names a person brought into this family (folded): an abbreviation, a name that shares no word
    /// with the family's own. The family is its key's names and theirs. Null where none.
    /// </summary>
    public List<string>? Also { get; init; }

    /// <summary>The thing a name was put in, if any.</summary>
    public FamilyThing? ThingOf(string folded) => Things.FirstOrDefault(t => t.Names.Contains(folded, StringComparer.Ordinal));
}

/// <summary>
/// One connection between two bodies of a family, distinct bodies or one body under two names (the owner, 2026-12-02: "the history
/// chain of organisations, the relationship between predecessor and successor organisations ... a future SPARQL query against this
/// linked data that makes use of these chains"). Kept as the project's own knowledge; said as Linked Art only when the output is made.
/// </summary>
/// <param name="From">The name (folded) the relation starts from; it stands for the thing that name is in.</param>
/// <param name="Kind">One of <see cref="FamilyRelation.Kinds"/>.</param>
/// <param name="To">The other name (folded), where the other body is among the family's names.</param>
/// <param name="ToLabel">The other body's usual name: always given, and the only handle where it is not among the names.</param>
/// <param name="When">When it happened or held, as it was told ("1882", "about 1902", "1964 to 1972"); empty where unknown.</param>
/// <param name="Source">Who said it: a model's name, or a person's.</param>
/// <param name="Checked">Whether a person has checked it against a source; a helper's word from general knowledge is not.</param>
public sealed record FamilyRelation(string From, string Kind, string? To, string ToLabel, string When, string Note, string Source, bool Checked = false)
{
    /// <summary>
    /// The kinds, a short fixed list the output can say: the same body under a later name; a different body that took its place;
    /// two or more bodies made one; a body that took another over; a branch, subsidiary, department or publishing arm of a larger
    /// body; a venture of two bodies together; two bodies named together on what they published; anything else worth keeping.
    /// ("absorbed" and "joint_venture_of" were added 2026-12-02: Christie's answer said "other" for Edmiston's of Glasgow, taken
    /// over, and for Phaidon-Christie's, the imprint of two firms.)
    /// </summary>
    public static readonly IReadOnlyList<(string Kind, string Says, string SaysBack)> Kinds =
    [
        ("renamed_to", "is the same body, later called", "is the same body, earlier called"),
        ("succeeded_by", "was followed, as a different body, by", "followed, as a different body,"),
        ("merged_into", "was merged into", "took in, by merger,"),
        ("absorbed", "took over", "was taken over by"),
        ("part_of", "is a branch, subsidiary, department or publishing arm of", "has as a branch, subsidiary, department or publishing arm"),
        ("joint_venture_of", "is a joint venture of", "is a partner in the joint venture"),
        ("published_with", "published together with", "published together with"),
        ("other", "is connected to", "is connected to"),
    ];
    /// <summary>
    /// The relation as a plain sentence about the two bodies, fit to print on a public page about either: {0} the body it starts
    /// from, {1} the other. The words of <see cref="Kinds"/> are a desk's (they tell kinds apart for whoever is choosing one).
    /// </summary>
    private static readonly Dictionary<string, string> Sentences = new(StringComparer.Ordinal)
    {
        ["renamed_to"] = "{0} was later called {1}", ["succeeded_by"] = "{0} was succeeded by {1}", ["merged_into"] = "{0} merged into {1}",
        ["absorbed"] = "{0} took over {1}", ["part_of"] = "{0} is or was a part of {1}", ["joint_venture_of"] = "{0} is or was a joint venture of {1}",
        ["published_with"] = "{0} published together with {1}",
    };

    /// <summary>
    /// The relation in words for a reader: the sentence a helper or a person gave for it where there is one, else one made from
    /// its kind, with when it was. The same sentence serves at both ends: it names both bodies.
    /// </summary>
    public string Sentence(string? fromLabel = null, string? toLabel = null)
    {
        if (InWords.Trim() is { Length: > 0 } given) return given.TrimEnd('.') + ".";
        var said = string.Format(System.Globalization.CultureInfo.InvariantCulture, Sentences.GetValueOrDefault(Kind, "{0} is connected with {1}"),
            fromLabel ?? (FromLabel.Length > 0 ? FromLabel : From), toLabel ?? ToLabel);
        return said + (When.Trim().Length > 0 ? $" ({When.Trim()})" : "") + ".";
    }

    /// <summary>The relation as one plain sentence naming both bodies, where whoever told it gave one. Empty: made from the kind.</summary>
    public string InWords { get; init; } = "";

    public static string Says(string kind) => Kinds.FirstOrDefault(k => k.Kind == kind).Says ?? "is connected to";
    /// <summary>The relation read from its other end ("has as a branch ..." for "is a branch of").</summary>
    public static string SaysBack(string kind) => Kinds.FirstOrDefault(k => k.Kind == kind).SaysBack ?? "is connected to";
    /// <summary>The name the relation starts from, as it was written (the folded name is not for reading).</summary>
    public string FromLabel { get; init; } = "";
    public string Same => From + "|" + Kind + "|" + (To ?? ToLabel.ToLowerInvariant());
}

/// <param name="Name">What the person called the thing, or its name of most records.</param>
/// <param name="Names">Its names, folded as the families are found (<see cref="Families.Fold"/>).</param>
public sealed record FamilyThing(string Name, List<string> Names);
