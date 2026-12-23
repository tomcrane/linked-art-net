namespace LinkedArtNet.Alignment.Store;

/// <summary>
/// Everything repeatable about a transformation (design doc 10, section 4): the entities we minted, the strings we
/// saw, what we decided each string refers to and on what evidence, the authority records we fetched, and the runs.
/// One implementation, PostgreSQL; this interface is what pipeline stages and tests program against.
/// </summary>
public interface IAlignmentStore
{
    /// <summary>Creates or upgrades the schema. Safe to call every start.</summary>
    Task InitialiseAsync(CancellationToken ct = default);

    // ---- entities

    /// <summary>Stores a new entity. With <see cref="NewEntity.Id"/> null a URI is minted under the scheme and checked unused; with an id, that id is kept (an import of published identifiers).</summary>
    Task<Entity> AddEntityAsync(string dataset, NewEntity entity, IdentifierScheme scheme, CancellationToken ct = default);

    /// <summary>The entity by URI, or null. A merged entity is returned as stored; <see cref="ResolveEntityAsync"/> follows merges.</summary>
    Task<Entity?> GetEntityAsync(string id, CancellationToken ct = default);

    /// <summary>The entity by URI following <see cref="Entity.MergedInto"/> to the survivor, or null.</summary>
    Task<Entity?> ResolveEntityAsync(string id, CancellationToken ct = default);

    /// <summary>Entities whose label or alternate labels normalise to the key, optionally within a dataset and class. Merged entities are left out.</summary>
    Task<IReadOnlyList<Entity>> FindEntitiesByLabelAsync(string normalisedLabel, string? dataset = null, EntityClass? cls = null, CancellationToken ct = default);

    /// <summary>
    /// The dataset's entities of any of the classes whose labels normalise to any of the keys, in ONE question to the database, and
    /// in the order that asking <see cref="FindEntitiesByLabelAsync"/> for each class and, within it, each key would give them (each
    /// entity once, where it is first met). A reconcile asked class by key, some tens of questions for one string, and that was most
    /// of its time (measured 2026-12-05: 1,699 of a build's 2,300 seconds).
    /// </summary>
    Task<IReadOnlyList<Entity>> FindEntitiesByLabelsAsync(IReadOnlyList<string> normalisedLabels, string dataset, IReadOnlyList<EntityClass> classes, CancellationToken ct = default);

    /// <summary>A page of the dataset's entities by id, optionally only those with an equivalent from one source ("ulan"), starting after an id; merged entities are left out.</summary>
    Task<IReadOnlyList<Entity>> ListEntitiesAsync(string dataset, string? equivalentSource = null, string? afterId = null, int limit = 500, CancellationToken ct = default);

    /// <summary>Entities of the dataset with a label containing the normalised text; merged entities are left out.</summary>
    Task<IReadOnlyList<Entity>> FindEntitiesByLabelContainingAsync(string dataset, string containing, int limit = 20, CancellationToken ct = default);

    /// <summary>Entities with this authority URI among their equivalents.</summary>
    Task<IReadOnlyList<Entity>> FindEntitiesByEquivalentAsync(string uri, CancellationToken ct = default);

    /// <summary>Replaces the entity's current best values (label, labels, lifespan, nationalities, roles, status). Equivalents are managed separately.</summary>
    Task UpdateEntityAsync(Entity entity, CancellationToken ct = default);

    /// <summary>
    /// Sets a name of the entity aside (out of its labels and lookup keys, kept in <see cref="Entity.SetAsideLabels"/> so that nothing
    /// puts it back), or restores it. The entity's own label cannot be set aside. False when there was nothing to change.
    /// </summary>
    Task<bool> SetLabelAsideAsync(string entityId, string name, bool aside, CancellationToken ct = default);

    /// <summary>Adds or replaces an equivalent; an entity with any equivalent that is still provisional becomes aligned.</summary>
    Task AddEquivalentAsync(string entityId, Equivalent equivalent, CancellationToken ct = default);

    /// <summary>Removes one equivalent. True when it was there.</summary>
    Task<bool> RemoveEquivalentAsync(string entityId, string uri, CancellationToken ct = default);

    /// <summary>A page of the dataset's entities for browsing: optionally of one status and class, by id after a cursor. Merged entities are left out.</summary>
    Task<IReadOnlyList<Entity>> BrowseEntitiesAsync(string dataset, EntityStatus? status = null, EntityClass? cls = null, string? afterId = null, int limit = 50, CancellationToken ct = default);

    /// <summary>Strings whose valid decision points at the entity, with those decisions.</summary>
    Task<IReadOnlyList<DecidedString>> StringsForEntityAsync(string entityId, int limit = 200, CancellationToken ct = default);
    /// <summary>Of the entities given, those that are a compound heading's own concept (a valid decision of method composite points at them), for a list to tag.</summary>
    Task<IReadOnlySet<string>> CompositeEntityIdsAsync(IReadOnlyCollection<string> entityIds, CancellationToken ct = default);

    /// <summary>
    /// The entities of the parts of a subdivided heading's concept, in the heading's order: the parts of the first string decided
    /// onto the entity as a composite, each part's own valid decision followed to its entity (merged ones to their survivor). A
    /// part not decided onto an entity is left out. For the heading's Linked Art document.
    /// </summary>
    Task<IReadOnlyList<Entity>> CompositePartEntitiesAsync(string entityId, CancellationToken ct = default);

    /// <summary>
    /// The names the store holds of one record, in the record's order, each with the entity its valid decision gives (a merged
    /// entity's survivor); for the record's Linked Art document.
    /// </summary>
    /// <summary>
    /// The dataset's entities that stand on a name still WAITING for a person (a valid decision "queued"), each with how many
    /// candidate records the matching found for it (the most, over its names); for the output, so that no identifier is not read
    /// as nothing known.
    /// </summary>
    Task<IReadOnlyDictionary<string, int>> WaitingEntitiesAsync(string dataset, CancellationToken ct = default);

    /// <summary>The records of one system that name each entity: the entity (what it was merged into, if it was), the record's number and its fields as JSON. For an authority file of the project's own, whose records are each about one entity.</summary>
    /// <summary>
    /// What a desk helper said in plain words of what a text names (its answer's "About"), for each text a PERSON then decided:
    /// the entity decided on (what it was merged into, if it was), the answer as JSON, and the identifiers the entity has.
    /// </summary>
    Task<IReadOnlyList<(string EntityId, string AdviceJson, IReadOnlyList<string> Equivalents)>> DeskAboutAsync(string dataset, CancellationToken ct = default);

    /// <summary>The records of one system that are still in its export: each one's number and title.</summary>
    Task<IReadOnlyList<(string RecordId, string? Title)>> RecordTitlesAsync(string dataset, string system, CancellationToken ct = default);

    Task<IReadOnlyList<(string EntityId, string RecordId, string FieldsJson)>> RecordsNamingEntitiesAsync(string dataset, string system, CancellationToken ct = default);

    Task<IReadOnlyList<Output.RecordName>> RecordNamesAsync(string dataset, string system, string recordId, CancellationToken ct = default);

    /// <summary>Strings of the dataset whose normalised text contains the word.</summary>
    Task<IReadOnlyList<SourceString>> FindStringsAsync(string dataset, string containing, int limit = 200, CancellationToken ct = default);

    /// <summary>Invalidates a string's valid decision with no replacement, so it is undecided again. True when there was one.</summary>
    Task<bool> ReopenStringAsync(long stringId, CancellationToken ct = default);

    /// <summary>Removes provisional entities of the dataset that no valid decision points at, nothing merged into and that have no equivalents: the leavings of re-pointed strings. Returns how many went.</summary>
    Task<int> RemoveOrphanProvisionalsAsync(string dataset, CancellationToken ct = default);

    /// <summary>
    /// The project's own entities that nothing stands on any more: provisional, with no identifier, nothing merged into them and no
    /// string decided onto them now (a one-off body whose value is read today as the bodies it names; a placeholder whose string
    /// went elsewhere). They are kept, since an undo may bring a string back, but they are not information: the output leaves them out.
    /// </summary>
    Task<IReadOnlySet<string>> UnstoodEntityIdsAsync(string dataset, CancellationToken ct = default);

    /// <summary>
    /// The entities of the dataset made at or after <paramref name="since"/> that NOTHING refers to: no valid decision of a string or
    /// of a record, nothing merged into them or they into anything, nothing published, no note, no rule, no check's row. An accept
    /// makes an entity for the record chosen; when the accept is taken back the entity stood on, with its identifiers and no name,
    /// and was offered as "Same as ..." on the card it came from (found by the first comparison run, 2026-12-18). With
    /// <paramref name="entityId"/> only that one is looked at. Removed when <paramref name="remove"/>; listed either way.
    /// </summary>
    Task<IReadOnlyList<(string Id, string? Label)>> UnreferencedEntitiesAsync(string dataset, DateTimeOffset since, string? entityId, bool remove, CancellationToken ct = default);

    /// <summary>The dataset's live entities whose class and label (case folded) another live entity shares, with their equivalents, ordered by class, label and age: the duplicate pass's input (<see cref="Reconciliation.DuplicateMerger"/>).</summary>
    Task<IReadOnlyList<Entity>> EntitiesSharingLabelAsync(string dataset, CancellationToken ct = default);

    /// <summary>
    /// Takes back the folding of a string's placeholder into the entity a reviewer chose for it (the desk's Accept and Same as fold it, so
    /// that nothing is left behind): the placeholder is provisional and its own again, the queued and minted strings that went across
    /// with it come back to it, and the spellings it brought leave the other entity's names. For the desk's Undo, which gave the string
    /// back its decision and left its placeholder inside the wrong entity (2026-11-25, "Pearson", "Derry"). The entity it had been folded
    /// into, or null when the placeholder was not merged.
    /// </summary>
    Task<string?> UnfoldPlaceholderAsync(string placeholderId, CancellationToken ct = default);

    /// <summary>Merges the loser into the survivor: equivalents move, valid decisions re-point, the loser is marked merged and keeps resolving.</summary>
    Task MergeAsync(string loserId, string survivorId, string? reviewer, CancellationToken ct = default);

    // ---- source strings

    /// <summary>Records a string occurrence: inserts it or bumps last_seen and occurrences. The parsed JSON, when given, replaces what was stored.</summary>
    /// <param name="count">Whether this is an occurrence of the string in the data (the default); a part derived from another string is not counted again on every run.</param>
    Task<SourceString> CollectAsync(string dataset, string context, string raw, string? parsedJson = null, CancellationToken ct = default, bool count = true);
    /// <summary>Records that a string is made of parts: <paramref name="partId"/> is the part at <paramref name="position"/> of <paramref name="parentId"/> (doc 10, section 7.6).</summary>
    Task LinkPartAsync(long parentId, int position, long partId, string? role = null, CancellationToken ct = default);
    /// <summary>Removes every part row of a heading, before it is split again (finding 112's repair); the part strings themselves stay.</summary>
    Task ClearPartsAsync(long parentId, CancellationToken ct = default);
    /// <summary>
    /// Removes the head and sub rows of every heading whose standing decision is not composite: a heading since read whole ("Pre--Raphaelitism",
    /// found in an index as one name) keeps the rows of the split it once had, and through them its fragments ("Pre") stay at the desk and
    /// gather the records (2026-11-27, from the desk run of 2026-11-25: "Pre" on 193 records). Returns the rows removed.
    /// </summary>
    Task<int> ClearStalePartsAsync(string dataset, CancellationToken ct = default);
    /// <summary>Strings of the part contexts given that no heading decided as a compound carries any more (a heading with no standing decision counts as carrying, a heading decided whole does not): fragments of a split since repaired, never a string of the catalogue's own.</summary>
    Task<IReadOnlyList<SourceString>> OrphanPartStringsAsync(string dataset, IReadOnlyCollection<string> partContexts, CancellationToken ct = default);
    /// <summary>The names a reviewer has joined at a hyphen, for the splitter.</summary>
    Task<IReadOnlyList<HyphenatedName>> HyphenatedNamesAsync(string dataset, CancellationToken ct = default);
    /// <summary>Records a joined name (again is no change).</summary>
    Task PutHyphenatedNameAsync(string dataset, string written, string? reviewer, CancellationToken ct = default);
    /// <summary>Takes a joined name back. True when there was one.</summary>
    Task<bool> RemoveHyphenatedNameAsync(string dataset, string written, CancellationToken ct = default);
    /// <summary>The strings of the contexts given whose text carries the name with its hyphens written as the separator or as hyphens ("Drury--Lowe family" for "Drury-Lowe").</summary>
    Task<IReadOnlyList<SourceString>> StringsCarryingNameAsync(string dataset, IReadOnlyCollection<string> contexts, string written, string separator, CancellationToken ct = default);
    /// <summary>Deletes strings outright, with their decisions, examples and part rows (the cascade); for fragments only, never for a string the catalogue wrote.</summary>
    Task<int> DeleteStringsAsync(IReadOnlyCollection<long> stringIds, CancellationToken ct = default);
    /// <summary>The parts of a string, in order; empty when it has none.</summary>
    Task<IReadOnlyList<SourceString>> PartsAsync(long parentId, CancellationToken ct = default);
    /// <summary>The strings a string is a part of.</summary>
    Task<IReadOnlyList<SourceString>> ParentsAsync(long partId, CancellationToken ct = default);

    Task<SourceString?> GetSourceStringAsync(long id, CancellationToken ct = default);

    // ---- the records behind the strings (design doc 12 section 5; 2026-10-26) ----
    /// <summary>Every string of the dataset by (context, normalised text), for a collector that reads an export once.</summary>
    Task<IReadOnlyDictionary<(string Context, string Normalised), long>> StringKeysAsync(string dataset, CancellationToken ct = default);
    /// <summary>
    /// Writes occurrences (a string in a field of a record; the example's source is the source system's key), replacing any for the
    /// same string and record, and makes the record's row when a collect has not written it. Since schema version 11 these are
    /// the <c>occurrences</c> and <c>records</c> tables (design doc 12 section 14.2), every occurrence and not a sample.
    /// </summary>
    Task PutExamplesAsync(IReadOnlyList<StringExample> examples, CancellationToken ct = default);
    /// <summary>Removes the occurrences of a source system for the dataset, before it is collected again; how many. The records stay.</summary>
    Task<int> ClearExamplesAsync(string dataset, string source, CancellationToken ct = default);
    /// <summary>
    /// Sets each string's count (<see cref="SourceString.Occurrences"/>) to the number of records it stands in, from the occurrences
    /// kept; how many strings changed. A collect ends with it. Until 2026-12-23 no collector kept the count, and it stood at 1 or
    /// near it for every string, so that "in the most records first" was no order at all.
    /// </summary>
    Task<int> CountStringRecordsAsync(string dataset, CancellationToken ct = default);
    /// <summary>The records behind a string, at most the limit, by record identifier.</summary>
    Task<IReadOnlyList<StringExample>> ExamplesForAsync(long stringId, int limit = 3, CancellationToken ct = default);
    /// <summary>Writes the records a collect read from a source system: new ones are first seen at this collect, known ones are seen again and no longer gone.</summary>
    Task PutRecordsAsync(string dataset, string collect, IReadOnlyList<SourceRecord> records, CancellationToken ct = default);
    /// <summary>Marks as gone the records of a source system that the named collect did not read; how many. The rows are kept.</summary>
    Task<int> MarkRecordsGoneAsync(string dataset, string system, string collect, CancellationToken ct = default);
    /// <summary>How many records a string occurs in.</summary>
    Task<int> RecordCountAsync(long stringId, CancellationToken ct = default);
    /// <summary>
    /// What else in a project already stands on an authority record (2026-12-19): the records of OTHER strings decided onto an entity
    /// that holds the record, the named string's own records left out (the same book under another role tells nothing): how many
    /// records, and a few of their titles with their dates.
    /// </summary>
    Task<(int Records, IReadOnlyList<(string Title, string? Date)> Titles)> TitlesUnderAuthorityAsync(string dataset, string uri, long exceptStringId, int limit = 3, CancellationToken ct = default);
    /// <summary>The records a string occurs in, each with its date and all its fields, for the profile of them (<see cref="Reconciliation.RecordProfile"/>); the first <paramref name="limit"/> by record.</summary>
    Task<IReadOnlyList<Reconciliation.ProfiledRecord>> RecordsToProfileAsync(long stringId, int limit = 2000, CancellationToken ct = default);
    /// <summary>
    /// By "system|record", for the records a string stands in: the year of the earliest other record of the dataset with the same title,
    /// where that is two years or more before the record's own. A sign of a reprint or a later edition, and no more: the catalogue's
    /// own copies are all it knows. Titles of fifteen letters or more.
    /// </summary>
    Task<IReadOnlyDictionary<string, int>> EarlierCopiesAsync(long stringId, CancellationToken ct = default);
    /// <summary>
    /// The years of the earliest and the latest record a string stands in, each record by the first year its date gives, and the latest
    /// year any of the dates names ("1920-1990", a file's span, gives 1920 as the record's year and 1990 as the latest); null when it
    /// stands in none or none is dated.
    /// </summary>
    Task<(int First, int Last, int Latest)?> RecordYearsAsync(long stringId, CancellationToken ct = default);
    /// <summary>What a field says across the records a string stands in, each value once: the identifier a source's cataloguers wrote on an authority record, say.</summary>
    Task<IReadOnlyList<string>> RecordFieldValuesAsync(long stringId, string field, CancellationToken ct = default);
    /// <summary>
    /// The records a string occurs in, grouped by what one of their naming fields says (the field's values joined), the largest
    /// groups first, each with its count and its first few records (design doc 12 section 14.6).
    /// </summary>
    /// <summary>
    /// Place entities of the dataset, not confirmed by a person, with a label that has no qualifier and a Wikidata item given by an
    /// import, beside each TGN place of exactly that name whose chain is in the home place: one row a pair, for the check that reads them.
    /// </summary>
    /// <summary>
    /// Places whose label carries a qualifier, standing for a string that carries none, where the most written-about Wikidata place of
    /// that string's name is another than the entity's own item and more than one and a half times as written about. The row's
    /// "home" fields carry that better-known place: the TGN record its item names, or the item itself when it names none.
    /// </summary>
    Task<IReadOnlyList<AwayRow>> QualifiedPlacesOutweighedAsync(string dataset, CancellationToken ct = default);

    Task<IReadOnlyList<AwayRow>> ImportedPlacesWithHomeNamesakesAsync(string dataset, string homePlace, CancellationToken ct = default);

    /// <summary>The most written-about Wikidata place of exactly this name in the local index, other than the item given: its URI, what it says it is, and its sitelinks; null when the index has no other place of the name.</summary>
    Task<(string Uri, string? Description, int Sitelinks)?> BestKnownNamesakeAsync(string label, string? exceptUri, CancellationToken ct = default);

    /// <summary>The dataset's strings whose text contains the text given, whatever their field: one written exactly so first, then the shorter. For the project's search box.</summary>
    Task<IReadOnlyList<StringHit>> SearchStringsAsync(string dataset, string text, int limit = 30, CancellationToken ct = default);

    /// <summary>The strings of the same field that begin or end with this string as whole words and are decided onto an entity (not queued, not a placeholder), the most used first.</summary>
    Task<IReadOnlyList<LongerForm>> LongerFormsAsync(long stringId, int limit = 8, CancellationToken ct = default);

    /// <summary>By authority URI, the project entity that holds it and how many decided strings and records already stand on that entity (queued strings and placeholders not counted). URIs nothing stands on are absent.</summary>
    Task<IReadOnlyDictionary<string, Standing>> StandingOnAsync(string dataset, IReadOnlyCollection<string> uris, CancellationToken ct = default);

    /// <summary>
    /// Pairs of the dataset's live entities that carry identifiers and may be one thing (see <see cref="PossibleDuplicate"/>), the
    /// most used first. A pair a person has noted as two things (a note on either beginning with <paramref name="twoThingsPrefix"/>
    /// and naming the other's id) is left out.
    /// </summary>
    Task<IReadOnlyList<PossibleDuplicate>> PossibleDuplicatesAsync(string dataset, string twoThingsPrefix, CancellationToken ct = default);

    // ---- decisions for one record (design doc 12 section 14.3)
    /// <summary>The records a string occurs in, with the field it is in; only those whose field <paramref name="byField"/> says <paramref name="value"/> (its values joined with " · ", as the desk groups them) when given.</summary>
    Task<IReadOnlyList<(string System, string RecordId, string Field)>> RecordsOfStringAsync(long stringId, string? byField = null, string? value = null, CancellationToken ct = default);
    /// <summary>The records a string occurs in, each with the field it is in there and what the record's own <paramref name="field"/> says (none where it has none).</summary>
    Task<IReadOnlyList<(string System, string RecordId, string Field, IReadOnlyList<string> Values)>> RecordsOfStringWithAsync(long stringId, string field, CancellationToken ct = default);
    /// <summary>Records what a string means in one record, superseding the record's earlier decision for it.</summary>
    Task PutRecordDecisionAsync(string dataset, string system, string recordId, string field, string normalised, string? entityId, string method, string? evidenceJson, string? reviewer, CancellationToken ct = default);
    /// <summary>The valid decisions for single records among the records a string occurs in.</summary>
    /// <summary>The records decided each for itself onto the entity, by the string's text and the record.</summary>
    Task<IReadOnlyList<EntityRecord>> RecordDecisionsForEntityAsync(string entityId, CancellationToken ct = default);

    Task<IReadOnlyList<RecordDecision>> RecordDecisionsForStringAsync(long stringId, CancellationToken ct = default);

    /// <summary>
    /// Gives a project's entities the addresses another project published the same things under, and says what it found. Two entities
    /// are the same thing when strings of the same field and text stand on both and they share an identifier of a source, or one of
    /// them has no such identifier at all (a local authority, a placeholder). Each address goes to one entity, the one that shares most
    /// strings with it, and each entity takes one address; earlier matches of the project are replaced. Where the two share strings
    /// and are aligned to different things, nothing is carried and the pair is counted.
    /// </summary>
    Task<PublishedMatch> MatchPublishedAsync(string dataset, string fromDataset, CancellationToken ct = default);

    /// <summary>The address an entity is published under where it is not its own, or null.</summary>
    Task<PublishedAs?> PublishedAsAsync(string entityId, CancellationToken ct = default);

    /// <summary>The strings of a project some record of which is decided for itself.</summary>
    Task<IReadOnlyList<long>> StringsWithRecordDecisionsAsync(string dataset, CancellationToken ct = default);
    /// <summary>Takes back a record's decision: the string's own stands for that record again. False when the dataset has no such valid decision.</summary>
    Task<bool> RevertRecordDecisionAsync(string dataset, long id, CancellationToken ct = default);

    /// <summary>What stands by one rule's method in a project: the strings decided so, and the records decided so for themselves, newest first.</summary>
    /// <summary>What people decided, and still stands, as an entity holding the heading that a library's record of one of the name's works names (the after-list, 2026-12-20).</summary>
    Task<IReadOnlyList<Reconciliation.PersonDecidedOnNamed>> PersonDecidedOnNamedAsync(string dataset, CancellationToken ct = default);

    Task<IReadOnlyList<Reconciliation.RuleDecided>> DecidedByMethodAsync(string dataset, string method, long? stringId = null, CancellationToken ct = default);
    /// <summary>Entities of the dataset, aligned or confirmed and of the classes given, whose label begins as the text does and is as long to within a letter: candidates for a near spelling, with how many records stand on each.</summary>
    Task<IReadOnlyList<(string Id, string Label, int Records)>> LabelsNearAsync(string dataset, string text, IReadOnlyCollection<EntityClass> classes, CancellationToken ct = default);

    // ---- findings: the cataloguers' list (design doc 12 section 14.4)
    /// <summary>Raises a finding of the kind given on every record the string occurs in that has no open or sent one of that kind for it already; how many were raised.</summary>
    Task<int> RaiseFindingsForStringAsync(long stringId, string kind, string? value, string? suggestion, string? why, string? raisedBy, CancellationToken ct = default);
    /// <summary>Withdraws the findings of a kind raised for a string that nobody has acted on (still open): the decision that raised them was undone. How many went.</summary>
    Task<int> RemoveOpenFindingsForStringAsync(long stringId, string kind, CancellationToken ct = default);
    /// <summary>The dataset's findings, one record's together, the newest record first; of one status when given.</summary>
    Task<IReadOnlyList<Finding>> FindingsAsync(string dataset, string? status = null, int limit = 500, CancellationToken ct = default);
    /// <summary>What has been logged for the cataloguers from one string, still open or sent: one row a kind and suggestion, however many records it was raised on.</summary>
    Task<IReadOnlyList<Finding>> FindingsForStringAsync(long stringId, CancellationToken ct = default);
    /// <summary>How many findings the dataset has, by status.</summary>
    Task<IReadOnlyDictionary<string, int>> FindingCountsAsync(string dataset, CancellationToken ct = default);
    /// <summary>Sets a finding's status, by whom and when, with a note when given. False when the dataset has no such finding.</summary>
    Task<bool> SetFindingStatusAsync(string dataset, long id, string status, string? by, string? note = null, CancellationToken ct = default);
    /// <summary>Marks the dataset's open findings sent, and returns them: what an export hands to the cataloguers.</summary>
    Task<IReadOnlyList<Finding>> SendOpenFindingsAsync(string dataset, string? by, CancellationToken ct = default);

    /// <summary>The dataset's provisional people, bodies and places with no identifier, every one of whose strings matches the pattern given (a POSIX regular expression, case ignored): the most recorded first.</summary>
    /// <summary>The dataset's live places, aligned or confirmed, none of whose identifiers is a gazetteer's (TGN) or Wikidata's, leaving out those with a note that begins with the prefix (a person has said no gazetteer has it). Most strings first.</summary>
    /// <summary>For each record named, the most sitelinks of a Wikidata item that names it as the same thing; a record no item names is left out. One query for all of them.</summary>
    Task<IReadOnlyDictionary<string, int>> SitelinksOfAsync(IReadOnlyCollection<string> uris, CancellationToken ct = default);

    Task<IReadOnlyList<ThinPlaceRow>> ThinPlacesAsync(string dataset, string dismissedPrefix, CancellationToken ct = default);

    /// <summary>The fifth check: persons with an identifier whose source says they were born after, or fewer than <see cref="NamesakePerson.YearsBefore"/> years before, the earliest record their strings stand in. An entity with a note beginning <paramref name="rightPrefix"/> has been said to be right and is left out.</summary>
    /// <param name="only">One entity asked of alone, for the mend of its row: the whole list takes seconds.</param>
    /// <param name="actorContexts">The fields that name who made or issued a record (author, publisher): a string there is read by the first year its record's date gives. A string in any other field says what a record is about, and is read by the latest year its date reaches (an archive's "Personal papers ([1900s-2015])" is about a man born in 1931). Null reads every field by the first year.</param>
    Task<IReadOnlyList<NamesakePerson>> NamesakePeopleAsync(string dataset, string rightPrefix, CancellationToken ct = default, string? only = null, IReadOnlyCollection<string>? actorContexts = null);

    /// <summary>The seventh check's rows: identifiers still on an entity that a valid decision's evidence joined as "its source's one record of the name, which another dates", where the string is written with a role or the two records' dates were not comparable (the only rows the rule could now refuse). An entity with a note beginning <paramref name="rightPrefix"/> is left out.</summary>
    Task<IReadOnlyList<LoneJoinRow>> LoneJoinsAsync(string dataset, string rightPrefix, CancellationToken ct = default, string? only = null);
    /// <summary>The sixth check's list is made again: the rows not dismissed are replaced by these; a dismissed row stays as it is.</summary>
    Task<int> ReplaceCitedElsewhereAsync(string dataset, IReadOnlyList<CitedElsewhereRow> rows, CancellationToken ct = default);
    /// <summary>The sixth check's rows that still hold: not dismissed, the string still decided on that entity, and the entity still without the record that cites.</summary>
    Task<IReadOnlyList<CitedElsewhereRow>> CitedElsewhereAsync(string dataset, CancellationToken ct = default);
    /// <summary>A reviewer says the string is right where it is: its rows leave the list and are not brought back.</summary>
    Task<int> DismissCitedElsewhereAsync(string dataset, long stringId, string reviewer, CancellationToken ct = default);
    Task<IReadOnlyList<NotNameEntity>> NotNameEntitiesAsync(string dataset, string pattern, CancellationToken ct = default);

    /// <summary>The dataset's records whose title contains the text given, or whose identifier is it, with the strings in each.</summary>
    Task<IReadOnlyList<RecordHit>> SearchRecordsAsync(string dataset, string text, int limit = 15, CancellationToken ct = default);

    /// <summary>What one field says in the records where another field has a value ("place" where "publisher" is "Cambridge University Press"), each value with its count of records, the commonest first.</summary>
    Task<IReadOnlyList<(string Value, int Records)>> FieldValuesWhereAsync(string dataset, string whereField, string whereValue, string field, int limit = 40, CancellationToken ct = default);

    Task<IReadOnlyList<RecordGroup>> RecordGroupsAsync(long stringId, string byField, int groups = 8, int perGroup = 3, CancellationToken ct = default);
    /// <summary>The dataset's records by source system: how many, and how many of them are gone.</summary>
    Task<IReadOnlyList<(string System, int Records, int Gone, string? LastCollect)>> RecordSystemsAsync(string dataset, CancellationToken ct = default);

    Task<SourceString?> FindSourceStringAsync(string dataset, string context, string raw, CancellationToken ct = default);

    /// <summary>Strings in the dataset with no valid decision at all, oldest first: the reconciler's work. A decision that left a string unresolved counts as looked at until it is invalidated.</summary>
    Task<IReadOnlyList<SourceString>> UndecidedAsync(string dataset, int limit = 1000, CancellationToken ct = default);

    // ---- decisions

    /// <summary>Records what a string refers to, invalidating any earlier decision for it. A null entity records "looked at, unresolved".</summary>
    Task<Decision> DecideAsync(long sourceStringId, string? entityId, string method, string? evidenceJson = null, string? reviewer = null, string? datasetVersion = null, string? runId = null, CancellationToken ct = default);

    /// <summary>Whether any valid decision of the method points at the entity ("queued": the entity is a lookalike awaiting review).</summary>
    Task<bool> HasValidDecisionAsync(string entityId, string method, CancellationToken ct = default);

    /// <summary>The valid decision for a string, or null.</summary>
    Task<Decision?> DecisionForAsync(long sourceStringId, CancellationToken ct = default);

    /// <summary>
    /// The evidence of the nearest decision behind this one (through what each superseded) that holds candidates, or null. A person's
    /// decision keeps what they did and not the card they did it on: the card is the decision it replaced.
    /// </summary>
    Task<string?> CandidatesBehindAsync(long decisionId, CancellationToken ct = default);
    /// <summary>Writes on the decision a person has just made for a string which list of the desk it was made from, and whether the entity chosen is one a work's record of the string's records names. Only that person's decision of the last minute is touched.</summary>
    Task MarkDecidedFromAsync(long stringId, string reviewer, string list, CancellationToken ct = default);
    /// <summary>How many standing decisions were made from a list of the desk, and how many of them onto someone a work's record names.</summary>
    Task<(int Decided, int OnNamed)> DecidedFromAsync(string dataset, string list, CancellationToken ct = default);

    /// <summary>The entity a string in a dataset and context currently resolves to, following merges; null when unknown or undecided.</summary>
    Task<Entity?> ResolveAsync(string dataset, string context, string raw, CancellationToken ct = default);

    /// <summary>Strings of the dataset with a valid decision to an entity, by string id after <paramref name="afterStringId"/>, optionally of one method and context; <paramref name="sample"/> returns a random page instead.</summary>
    /// <summary>
    /// A TRIAL (2026-12-01): an index of the WORDS of a source's labels (Postgres full-text search, the "simple" configuration: words
    /// as written, lower case, no stemming), beside the index of whole names. Made for one source at a time; returns how long it took
    /// and its size. The whole-name index answers "is there a record named exactly so"; this answers "which records' names have
    /// these words", so a forename without the surname, a fuller forename, a middle initial.
    /// </summary>
    Task<(TimeSpan Took, string Size)> EnsureWordIndexAsync(string source, CancellationToken ct = default);

    /// <summary>The records of a source one of whose labels has every one of these words; empty where the source has no word index. The last word may be a beginning ("barr" for Barrington) when <paramref name="lastIsPrefix"/>.</summary>
    Task<IReadOnlyList<AuthorityRecord>> FindAuthoritiesByWordsAsync(IReadOnlyCollection<string> words, string source, string? type = null, int limit = 50, bool lastIsPrefix = false, CancellationToken ct = default);

    /// <summary>The records of a string that a source's works have not been asked about yet (system, record, title), the first few.</summary>
    Task<IReadOnlyList<(string System, string RecordId, string? Title)>> RecordsNotAskedOfWorksAsync(long stringId, string source, int limit = 3, CancellationToken ct = default);

    /// <summary>Keeps what a source's works said of a record: that it was asked, how many works were its own, and the agents they name (none is an answer too).</summary>
    Task PutWorkLookupAsync(string dataset, string system, string recordId, string source, string titleAsked, int worksFound, IReadOnlyList<(string WorkUri, string? WorkTitle, string AgentUri, string? AgentLabel)> agents, CancellationToken ct = default);

    /// <summary>What the sources' works say of who made a string's records, as kept; and how many of the string's records have been asked.</summary>
    Task<(IReadOnlyList<WorkAgent> Agents, int Asked, int Records)> WorkAgentsForStringAsync(long stringId, CancellationToken ct = default);

    /// <summary>Who has decided this project's strings by hand (a card accepted, a string said not to be a name, a string decided by record), counting the decisions that stand.</summary>
    Task<IReadOnlyList<HandReviewer>> HandReviewersAsync(string dataset, CancellationToken ct = default);

    /// <summary>The project's standing decisions made by hand, the earliest first, of one reviewer or of all: to read again what a person decided.</summary>
    Task<IReadOnlyList<DecidedString>> HandDecisionsAsync(string dataset, string? reviewer = null, int limit = 100, int offset = 0, CancellationToken ct = default);

    Task<IReadOnlyList<DecidedString>> DecidedStringsAsync(string dataset, string? method = null, string? context = null, long afterStringId = 0, int limit = 500, bool sample = false, CancellationToken ct = default, bool withoutEntity = false);
    /// <summary>The desk's next string: the unskipped in id order, then the skipped in the order they were skipped; <paramref name="afterStringId"/> is the string the desk is leaving, so the next is the one after it in that order.</summary>
    Task<DecidedString?> NextForDeskAsync(string dataset, string method, string? context = null, long afterStringId = 0, CancellationToken ct = default);

    /// <summary>The desk's next string among the given strings that still wait (a list of the desk that is not one method: <see cref="Reconciliation.KnownNames"/>), in the desk's order.</summary>
    Task<DecidedString?> NextForDeskAmongAsync(string dataset, IReadOnlyCollection<long> stringIds, string? context = null, long afterStringId = 0, CancellationToken ct = default, bool inGivenOrder = false, string method = DecisionMethod.Queued);

    /// <summary>The strings waiting at the desk that are in at least so many records, those of most records first.</summary>
    Task<long[]> WaitingByRecordsAsync(string dataset, int atLeast, CancellationToken ct = default, string method = DecisionMethod.Queued);

    /// <summary>How many of the given strings still wait, by field.</summary>
    Task<IReadOnlyList<ContextMethodCount>> QueueCountsAmongAsync(string dataset, IReadOnlyCollection<long> stringIds, CancellationToken ct = default, string method = DecisionMethod.Queued);

    /// <summary>
    /// The waiting strings whose placeholder shares a normalised name with exactly one of the dataset's live entities of its class
    /// that carries an identifier, each with its part (<see cref="Reconciliation.KnownNames"/>): by the dates of the two, and by how
    /// many other live candidates (not that entity's own records) the string's card had when it was queued.
    /// </summary>
    Task<IReadOnlyList<Reconciliation.KnownNameString>> KnownNameStringsAsync(string dataset, CancellationToken ct = default);

    /// <summary>The dataset's waiting strings whose records' works name anyone, each with its card as the last run left it and those named (<see cref="Reconciliation.WorksNames"/>).</summary>
    Task<IReadOnlyList<Reconciliation.WaitingWithWorks>> WaitingWithWorkAgentsAsync(string dataset, CancellationToken ct = default);
    /// <summary>A reviewer skipped the string: it goes to the back of the desk's order (schema version 9).</summary>
    Task SkipAsync(long stringId, CancellationToken ct = default);
    /// <summary>The skip taken back: the string is in its place by id again.</summary>
    Task UnskipAsync(long stringId, CancellationToken ct = default);
    /// <summary>When the string was skipped, or null.</summary>
    Task<DateTimeOffset?> SkippedAtAsync(long stringId, CancellationToken ct = default);
    /// <summary>The dataset's strings set aside at the desk and still undecided there, the latest first, each with the latest note on it.</summary>
    Task<IReadOnlyList<ParkedString>> ParkedStringsAsync(string dataset, int limit = 500, CancellationToken ct = default);
    /// <summary>The queued strings of a dataset whose normalised text is one of the keys, in id order: a string's siblings under its name, for the desk to finish a name before it leaves it (2026-11-06).</summary>
    Task<IReadOnlyList<DecidedString>> QueuedByKeysAsync(string dataset, IReadOnlyList<string> keys, int limit = 20, CancellationToken ct = default);

    /// <summary>The valid decisions a run made, oldest first, optionally of one method ("queued", "minted"), with their strings.</summary>
    Task<IReadOnlyList<DecidedString>> DecisionsForRunAsync(string runId, string? method = null, int limit = 50, string? context = null, CancellationToken ct = default);

    /// <summary>Takes a run back: its decisions are invalidated so the strings are undecided again, and provisional entities it minted that nothing else points at are removed (they were never published). Aligned and confirmed entities stay.</summary>
    Task<UndoResult> UndoRunAsync(string runId, CancellationToken ct = default);

    /// <summary>A run's valid decisions counted by the string's context and the method.</summary>
    Task<IReadOnlyList<ContextMethodCount>> RunBreakdownAsync(string runId, CancellationToken ct = default);

    /// <summary>Marks every valid decision pointing at the entity invalid, so the reconciler reconsiders those strings.</summary>
    Task<int> InvalidateDecisionsForEntityAsync(string entityId, CancellationToken ct = default);

    /// <summary>Removes a provisional entity that nothing points at any more (no valid decision, no equivalents, nothing merged into it): the placeholder of a queued string the second pass settled. True when it went.</summary>
    /// <param name="withMerged">Also when placeholders have been merged into it, each of them without identifiers: they go with it (the owner, 2026-11-22, merged the spellings of "Place of publication not identified" before deciding them not a name, and the entity would have stayed).</param>
    Task<bool> RemoveProvisionalIfUnreferencedAsync(string entityId, CancellationToken ct = default, bool withMerged = false);

    // ---- overrides

    Task PutOverrideAsync(Override item, CancellationToken ct = default);

    /// <summary>Every override of the dataset.</summary>
    Task<IReadOnlyList<Override>> OverridesAsync(string dataset, CancellationToken ct = default);

    /// <summary>Removes one override (context null means the any-context one). True when something was removed.</summary>
    Task<bool> RemoveOverrideAsync(string dataset, string? context, string normalised, CancellationToken ct = default);

    /// <summary>The override for a string: the one for its context first, then the one for any context.</summary>
    Task<Override?> OverrideForAsync(string dataset, string context, string normalised, CancellationToken ct = default);

    // ---- authority records

    Task<AuthorityRecord?> GetAuthorityAsync(string uri, CancellationToken ct = default);

    Task PutAuthorityAsync(AuthorityRecord record, CancellationToken ct = default);
    /// <summary>
    /// Caches what a live source said about a record under <c>pulled</c> in its <c>data</c> (Authorities.SourcePull), making the row when the
    /// cache has none (a LUX record, a Wikidata item outside the dump); an existing row keeps its labels and dates. A dump reload replaces
    /// <c>data</c> whole and so drops the pull, which the next "Pull in" restores.
    /// </summary>
    Task PutPulledAsync(string uri, string source, string? label, string pulledJson, CancellationToken ct = default);

    /// <summary>Cached authority records whose labels normalise to the key, optionally from one source ("ulan"). Not for the hot path: without a source literal the partial label indexes cannot be used and the table is scanned; the reconciler uses <see cref="FindAuthoritiesByLabelsAsync"/>.</summary>
    Task<IReadOnlyList<AuthorityRecord>> FindAuthoritiesByLabelAsync(string normalisedLabel, string? source = null, CancellationToken ct = default);

    /// <summary>Authority records matching any of the keys (normalised or diacritic-folded labels), optionally within one source and one type ("Person"), at most <paramref name="limit"/>.</summary>
    Task<IReadOnlyList<AuthorityRecord>> FindAuthoritiesByLabelsAsync(IReadOnlyCollection<string> keys, string? source = null, string? type = null, int limit = 50, CancellationToken ct = default);

    /// <summary>Authority records that declare the URI as the same thing (skos:exactMatch and the like).</summary>
    Task<IReadOnlyList<AuthorityRecord>> FindAuthoritiesBySameAsAsync(string uri, CancellationToken ct = default);

    /// <summary>Removes a source's records not refreshed since the instant given (a load's start): ids the new dump no longer has. Returns how many went.</summary>
    Task<int> RetireAuthoritiesAsync(string source, DateTimeOffset notFetchedSince, CancellationToken ct = default);

    /// <summary>Recomputes every entity's and authority record's lookup keys from its labels, for after the key rules change.</summary>
    /// <summary>Recomputes lookup keys with the current rules. <paramref name="source"/> limits the authority records to one source (entities are always done); rows whose keys are already current are not written.</summary>
    Task<(int Entities, int AuthorityRecords)> ReindexLabelsAsync(string? source = null, IProgress<string>? progress = null, CancellationToken ct = default);

    /// <summary>A lock on a key held until disposed, so two writers that would create the same thing take turns.</summary>
    Task<IAsyncDisposable> LockAsync(string key, CancellationToken ct = default);

    /// <summary>Stores many authority records at once (a vocabulary load), replacing by URI. Returns how many were written.</summary>
    Task<int> PutAuthoritiesAsync(IAsyncEnumerable<AuthorityRecord> records, CancellationToken ct = default);

    // ---- runs

    Task<Run> StartRunAsync(string dataset, string? manifestJson = null, string? dumpsJson = null, string? gitSha = null, CancellationToken ct = default);

    Task FinishRunAsync(string runId, string? countsJson, string? report, CancellationToken ct = default);

    Task<Run?> GetRunAsync(string runId, CancellationToken ct = default);

    Task<IReadOnlyList<Run>> RunsAsync(string dataset, int limit = 20, CancellationToken ct = default);

    // ---- projects, users, memberships, notes (the workbench)

    Task UpsertProjectAsync(Project project, CancellationToken ct = default);

    /// <summary>
    /// Everything a project holds, table by table, and with <paramref name="remove"/> all of it removed in one transaction: its
    /// strings and their decisions, records, entities, runs, notes, members and the project itself (the owner, 2026-12-01: trial
    /// projects pile up). The sources' own records belong to no project and are not touched. Refused, with nothing removed, when
    /// another project's decisions or entities point at this one's entities.
    /// </summary>
    /// <summary>Whether the project took identifiers from an earlier alignment (the 2024 import): the check of places the import aligned to a namesake has nothing to read without them.</summary>
    Task<bool> HasImportedIdentifiersAsync(string dataset, CancellationToken ct = default);

    /// <summary>
    /// The places a project may call home, as the gazetteer (TGN) writes them. With no name: its nations and the countries within
    /// them (England, Scotland), each by the name the chains of its places write ("Germany", where the record's own first label is
    /// "Deutschland"), for a list to choose from; slow (it reads every place once), so the caller keeps it. With a name: the
    /// places of exactly that name that are a continent, a state, a province, an island group or a general region, the other
    /// things a home may be; none when the name is not one ("UK", a town).
    /// </summary>
    Task<IReadOnlyList<(string Name, string Kind, string Within)>> HomePlacesAsync(string? named = null, CancellationToken ct = default);

    /// <summary>
    /// For the check "places matched outside the home country": place entities, aligned and not confirmed, holding a TGN record
    /// whose chain does not bear <paramref name="homePlace"/>, standing on at least one string with no qualifier that a rule and
    /// not a person decided, each with the TGN places of its label whose chain does bear it. <paramref name="only"/> asks of one entity.
    /// </summary>
    Task<IReadOnlyList<AbroadRow>> PlacesMatchedAbroadAsync(string dataset, string homePlace, CancellationToken ct = default, string? only = null);

    /// <summary>
    /// For the check "authors who had died before the book": each record, with no decision of its own, that a string of one of
    /// <paramref name="contexts"/> stands in, where a rule and not a person decided the string onto a person one of whose
    /// identifiers states a death (both edges, within about two years) before the record's first year, and the Library of
    /// Congress has another person of the string's name with a stated birth. Whether that person was alive and adult at the
    /// record is the caller's to say (<see cref="DeadNamesake.AliveAt"/>). <paramref name="only"/> asks of one entity.
    /// </summary>
    Task<IReadOnlyList<DeadBeforeRow>> DeadBeforeAsync(string dataset, IReadOnlyCollection<string> contexts, CancellationToken ct = default, string? only = null);

    /// <summary>
    /// Which of <paramref name="offered"/> a Wikidata item joins to one of <paramref name="held"/>: the item names both among the
    /// records it says are the same thing. Each row is the offered record, the held identifier and the item. For a check's offer
    /// (which gazetteer place an entity's library heading is), not for matching.
    /// </summary>
    Task<IReadOnlyList<(string Offered, string Held, string Item)>> JoinedThroughWikidataAsync(IReadOnlyCollection<string> held, IReadOnlyCollection<string> offered, CancellationToken ct = default);

    Task<ProjectRemoval> RemoveProjectAsync(string dataset, bool remove, CancellationToken ct = default);

    /// <summary>The latest answer a helper gave about one string's card at the desk (<see cref="Reconciliation.DeskAdvice"/> as JSON), or null.</summary>
    /// <summary>What a helper said of whether a work fits the heading a name was joined to (FitAdvisor), by string: the kept JSON of each.</summary>
    Task<IReadOnlyDictionary<long, string>> GetFitAdviceAsync(string dataset, CancellationToken ct = default);
    Task PutFitAdviceAsync(string dataset, long stringId, string adviceJson, CancellationToken ct = default);
    /// <summary>The titles and dates of the records each string is in.</summary>
    Task<IReadOnlyDictionary<long, IReadOnlyList<(string Title, string? Date)>>> RecordTitlesOfStringsAsync(string dataset, IReadOnlyCollection<long> stringIds, CancellationToken ct = default);
    /// <summary>The kept record of each authority, as JSON text, by its address.</summary>
    Task<IReadOnlyDictionary<string, string>> AuthorityDataAsync(IReadOnlyCollection<string> uris, CancellationToken ct = default);

    Task<string?> GetDeskAdviceAsync(string dataset, long stringId, CancellationToken ct = default);
    /// <summary>Keeps a helper's answer about one string's card, in place of any before it.</summary>
    Task PutDeskAdviceAsync(string dataset, long stringId, string adviceJson, CancellationToken ct = default);

    /// <summary>What a helper last answered about a family of a project's names, as the workbench wrote it (JSON); null when it was never asked.</summary>
    Task<string?> GetFamilyAdviceAsync(string dataset, string family, CancellationToken ct = default);
    /// <summary>The helpers' answers of a project whose text holds the given words (a name, folded): family and answer.</summary>
    Task<IReadOnlyList<(string Family, string AdviceJson)>> FamilyAdviceHoldingAsync(string dataset, string text, CancellationToken ct = default);
    /// <summary>Keeps a helper's answer about a family, in place of the one before.</summary>
    Task PutFamilyAdviceAsync(string dataset, string family, string adviceJson, CancellationToken ct = default);

    /// <summary>A project's strings in the given fields, each with how many records it is in: what the families are found from.</summary>
    Task<IReadOnlyList<(long Id, string Field, string Raw, int Records)>> StringsWithRecordsAsync(string dataset, IReadOnlyList<string> contexts, CancellationToken ct = default);
    /// <summary>The text of a project's strings in the given fields.</summary>
    Task<IReadOnlyList<string>> StringTextsAsync(string dataset, IReadOnlyList<string> contexts, CancellationToken ct = default);
    /// <summary>What the records of the given strings say in their own <paramref name="field"/> (a place of publication), by string: value and records.</summary>
    /// <summary>Where a string's records were published: each place string of the given field in its records, the chain of places above the place it was matched to (TGN's, the place's own name first; null where the place is not matched), and the records.</summary>
    /// <summary>The strings of the given fields that wait at the desk or had nothing found, each with the records it is in.</summary>
    Task<IReadOnlyDictionary<long, int>> UnsettledWithRecordsAsync(string dataset, IReadOnlyList<string> fields, CancellationToken ct = default);

    Task<IReadOnlyList<(string Place, string? Chain, int Records)>> PlacesOfRecordsAsync(long stringId, string placeField, CancellationToken ct = default);

    Task<IReadOnlyList<(long StringId, string Value, int Records)>> FieldOfRecordsAsync(IReadOnlyList<long> stringIds, string field, CancellationToken ct = default);

    /// <summary>
    /// For each string that is in a dated record: the earliest and the latest year of its records, each record's year being the first
    /// year its date holds ("c1986" is 1986, "1907-2003" 1907, "[195-?]" none). A string none of whose records is dated is not given.
    /// </summary>
    Task<IReadOnlyDictionary<long, (int First, int Last)>> YearsOfRecordsAsync(IReadOnlyList<long> stringIds, CancellationToken ct = default);
    Task<Project?> GetProjectAsync(string dataset, CancellationToken ct = default);
    Task<IReadOnlyList<Project>> ListProjectsAsync(CancellationToken ct = default);
    Task UpsertUserAsync(string login, string? displayName, CancellationToken ct = default);
    Task<User?> GetUserAsync(string login, CancellationToken ct = default);
    Task SetMembershipAsync(string dataset, string login, string role, CancellationToken ct = default);
    Task RemoveMembershipAsync(string dataset, string login, CancellationToken ct = default);
    Task<IReadOnlyList<Membership>> MembershipsAsync(string dataset, CancellationToken ct = default);
    Task<IReadOnlyList<Membership>> MembershipsForAsync(string login, CancellationToken ct = default);
    Task<Note> AddNoteAsync(string dataset, string target, string? author, string text, CancellationToken ct = default);
    Task<IReadOnlyList<Note>> NotesAsync(string dataset, string target, CancellationToken ct = default);

    /// <summary>The targets of the dataset's notes whose text begins with one of the prefixes, each with the latest such note: how something left undecided with a note is found again.</summary>
    Task<IReadOnlyDictionary<string, string>> NotedAsync(string dataset, IReadOnlyList<string> prefixes, CancellationToken ct = default);
    /// <summary>The project's latest notes across every target, newest first: the audit log's recent changes (doc 12 section 13, item 1).</summary>
    Task<IReadOnlyList<Note>> RecentNotesAsync(string dataset, int limit = 50, CancellationToken ct = default);
    /// <summary>The project's latest decisions made by a person (a reviewer named), newest first, each with its string.</summary>
    Task<IReadOnlyList<DecidedString>> RecentHumanDecisionsAsync(string dataset, int limit = 50, CancellationToken ct = default);

    /// <summary>One string with its valid decision, or null when it has none.</summary>
    Task<DecidedString?> DecidedStringAsync(long stringId, CancellationToken ct = default);

    /// <summary>Where the project stands: its names by how they were settled, its records by whether every name in them is, what waits by field, and the last days of people's work.</summary>
    /// <summary>
    /// The people of one source with a name of this surname whose forename begins with the initial, written "Surname, I…" or
    /// "I… Surname": those whose own heading is so written first, then those with dates, then the shortest. For the desk's search
    /// by a surname and initials; nothing where the source's labels are not indexed by word.
    /// </summary>
    Task<IReadOnlyList<AuthorityRecord>> FindPeopleBySurnameAndInitialAsync(string surname, char initial, string source, int limit = 50, CancellationToken ct = default);

    Task<ProjectStanding> StandingAsync(string dataset, int days = 8, CancellationToken ct = default);

    /// <summary>How many waiting strings are set aside (with a question, or as meaning different things in different records): they are out of the desk's lists and counts, and on the page of what is set aside.</summary>
    Task<long> SetAsideCountAsync(string dataset, CancellationToken ct = default);

    /// <summary>Strings with a valid decision of one method, counted by context: the review queue's size.</summary>
    Task<IReadOnlyList<ContextMethodCount>> QueueCountsAsync(string dataset, string method, CancellationToken ct = default);

    /// <summary>Takes back the latest valid decision for a string and makes the one it superseded valid again, so an undo restores exactly what stood before. Returns the decision now valid. When nothing stands behind the latest decision (it is the string's first) nothing is changed and null is returned: a string is never left with no decision.</summary>
    Task<Decision?> RevertDecisionAsync(long stringId, CancellationToken ct = default);

    // ---- overview

    Task<StoreCounts> CountsAsync(string? dataset = null, CancellationToken ct = default);

    /// <summary>The project's live entities counted by status and class.</summary>
    Task<IReadOnlyList<EntityCount>> EntityCountsAsync(string dataset, CancellationToken ct = default);

    /// <summary>The authority sources loaded, with record counts.</summary>
    Task<IReadOnlyList<AuthoritySource>> AuthoritySourcesAsync(CancellationToken ct = default);
}
