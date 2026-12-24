using System.Text.Json;

namespace LinkedArtNet.Alignment.Client;

// THE API'S RECORDS: what the back end sends and takes, as JSON with camelCase names. One definition, used by the back end
// to answer and by a client to read, and described for everyone else in the OpenAPI document the back end serves
// (/v1/openapi.json) and the documentation site (api-docs/). What is said of each field here is what that document says.

/// <summary>A list, a page at a time: the same shape for every list of the API that is paged.</summary>
/// <param name="Items">This page's items.</param>
/// <param name="Next">What to give for the page after this one (as <c>before</c> for jobs, as <c>after</c> for entities); null when this is the last.</param>
public sealed record Page<T>(IReadOnlyList<T> Items, string? Next);

/// <summary>What the back end is doing now.</summary>
/// <param name="Version">The API's version ("v1").</param>
/// <param name="Schema">The version of the store's schema.</param>
/// <param name="Maintenance">Set while the back end can answer but must not be given work that matches or builds (an authority file is loading); null otherwise.</param>
/// <param name="Jobs">How many jobs are waiting and running.</param>
public sealed record BackendState(string Version, int Schema, Maintenance? Maintenance, JobCounts Jobs);

/// <summary>Why the back end is in maintenance.</summary>
/// <param name="What">What is being done, in words for a person ("loading the Library of Congress names").</param>
/// <param name="Since">When it began.</param>
/// <param name="Job">The job doing it, to follow.</param>
public sealed record Maintenance(string What, DateTimeOffset Since, string? Job);

/// <summary>How many jobs have not ended.</summary>
/// <param name="Waiting">Asked for and not yet taken.</param>
/// <param name="Running">Being done now.</param>
public sealed record JobCounts(int Waiting, int Running);

/// <summary>A project the person acted for may see, with their role in it.</summary>
/// <param name="Project">The project's key, used in every address and request that names it.</param>
/// <param name="Name">The project's name, for a person.</param>
/// <param name="Description">What the project is, in a sentence, where one has been given.</param>
/// <param name="Base">The address its entities are minted under.</param>
/// <param name="Role">The person's role in it: "reviewer", "operator" or "owner", each including the one before.</param>
public sealed record ProjectSummary(string Project, string Name, string? Description, string Base, string Role);

/// <summary>The person a request is made for.</summary>
/// <param name="Login">Their login.</param>
/// <param name="Owner">Whether they own the back end: every project is theirs, and they may make one.</param>
public sealed record Person(string Login, bool Owner);

/// <summary>A set of rules a project may start from.</summary>
/// <param name="Name">Its name, given when making a project or replacing its rules.</param>
/// <param name="About">What it knows.</param>
public sealed record StartingRules(string Name, string About);

/// <summary>A place a project may call home, as the gazetteer writes it: its name, what kind of place it is ("nations"), and what it is within ("Europe, World").</summary>
public sealed record HomePlace(string Name, string Kind, string Within);

/// <summary>A project to make.</summary>
/// <param name="Project">Its key: lower-case letters, digits and hyphens. It never changes.</param>
/// <param name="Name">Its name, for people.</param>
/// <param name="Base">The address its entities are minted under.</param>
/// <param name="Description">What it is, in a sentence.</param>
/// <param name="StartFrom">The set of starting rules it begins with; "none" when left out.</param>
public sealed record NewProject(string Project, string Name, string Base, string? Description = null, string? StartFrom = null);

/// <summary>A file waiting in a person's own incoming folder on the back end.</summary>
/// <param name="Name">Its name there: what the starting of a project names it by.</param>
/// <param name="Bytes">Its size.</param>
/// <param name="Modified">When it was last written.</param>
/// <param name="Marc">Whether it reads as MARC (binary or MARCXML).</param>
/// <param name="Format">What it reads as: "marc"; "ead" (an archive's descriptions as EAD); "delimited" (text with a header row, its fields divided by commas or tabs) or "xml" (any other XML), each of which is read as a person confirms (see <see cref="FileReading"/>); or null for a file that is none of these.</param>
public sealed record ExportFile(string Name, long Bytes, DateTimeOffset Modified, bool Marc, string? Format = null);

/// <summary>What a person may start a project from.</summary>
/// <param name="May">Whether the person may start a project from an export.</param>
/// <param name="Folder">Whether the back end has a folder of exports: without one it can take no export.</param>
/// <param name="LargestUploadBytes">The largest export the back end takes in a request.</param>
/// <param name="Incoming">The person's own incoming folder, by its name below the back end's folder of exports ("incoming/&lt;login&gt;"): where whoever runs the back end may put a large export for them. Null where the person may start none.</param>
/// <param name="Files">The files waiting in that folder, the latest first. Never another person's.</param>
public sealed record NewProjectOffer(bool May, bool Folder, long LargestUploadBytes, string? Incoming, IReadOnlyList<ExportFile> Files);

/// <summary>A project to start from an export.</summary>
/// <param name="Project">Its key: lower-case letters, digits and hyphens. It never changes.</param>
/// <param name="Name">Its name, for people.</param>
/// <param name="Base">The address its entities are minted under; an address under example.org when left out.</param>
/// <param name="Description">A description, for people; none when left out.</param>
/// <param name="Home">Where home is, as the gazetteer writes it; none when left out.</param>
/// <param name="File">The export's own name, where the export is sent with the request.</param>
/// <param name="Export">The name of a file waiting in the person's own incoming folder, where none is sent: a name alone.</param>
/// <param name="Exports">Further files waiting in the person's own incoming folder, each by its name alone: a project may be started from several.</param>
/// <param name="Systems">The source system each file is of, in the order the files are given (the one sent first, then "export", then these): files of one system are read together as one catalogue, those of different systems apart. Left out, every file is of "library".</param>
public sealed record ProjectFromExport(string Project, string Name, string? Base = null, string? Description = null, string? Home = null, string? File = null, string? Export = null,
    IReadOnlyList<string>? Exports = null, IReadOnlyList<string>? Systems = null);

/// <summary>One source system of a project and the export it is read from.</summary>
/// <param name="System">The system, as the project names it ("library").</param>
/// <param name="Export">Its export, by its name below the back end's folder of exports: one file, or a set of them (a file ending ".exports" that names them). Null where the project does not say (a project built by the command line without it).</param>
/// <param name="Files">The files of the export, in the order they are read; the export itself where it is one file.</param>
/// <param name="Records">The records the project holds of the system.</param>
/// <param name="Ready">Whether every file of the export is where the back end reads exports.</param>
public sealed record SystemExport(string System, string? Export, IReadOnlyList<string> Files, int Records, bool Ready);

/// <summary>The exports a project is read from, and what a person may add to them.</summary>
/// <param name="May">Whether the person may add a file to the project (an operator of it).</param>
/// <param name="Folder">Whether the back end has a folder of exports.</param>
/// <param name="LargestUploadBytes">The largest file the back end takes in a request.</param>
/// <param name="Incoming">The person's own incoming folder, by its name below the folder of exports; null where the person may add none.</param>
/// <param name="Waiting">The files waiting in that folder, the latest first. Never another person's.</param>
/// <param name="Systems">The project's source systems, each with its export.</param>
/// <param name="OwnRules">Whether the project's one older slot of rules says how to read an export that is neither MARC nor EAD (which field names a record, which fields are gathered): such a file is then taken without a reading of its own. Without it, such a file is taken with the reading a person confirmed for it.</param>
/// <param name="Read">The source systems that are read as a person confirmed (a file that is neither MARC nor EAD): the reading of each can be seen, tried and changed.</param>
/// <param name="Busy">Whether a job of the project waits or runs: no file is added until it has ended.</param>
public sealed record ProjectExports(bool May, bool Folder, long LargestUploadBytes, string? Incoming, IReadOnlyList<ExportFile> Waiting, IReadOnlyList<SystemExport> Systems, bool OwnRules, bool Busy, IReadOnlyList<string>? Read = null);

/// <summary>A file, or several, added to a project.</summary>
/// <param name="Project">The project's key.</param>
/// <param name="System">The source system they are of.</param>
/// <param name="NewSystem">Whether the system is new to the project (false: more of one it had, which is read again whole).</param>
/// <param name="Export">The system's export from now on, by its name below the folder of exports.</param>
/// <param name="Files">Every file of the export, in the order they are read: the earlier ones and those added.</param>
/// <param name="Job">The job "add-export" asked for: follow it by this name.</param>
public sealed record ExportAdded(string Project, string System, bool NewSystem, string Export, IReadOnlyList<string> Files, string Job);

/// <summary>A project started from an export.</summary>
/// <param name="Project">The project made, with the person's role in it.</param>
/// <param name="Job">The job "build-project" asked for: follow it by this name.</param>
/// <param name="Export">The export's name below the back end's folder of exports.</param>
/// <param name="Sent">Whether the export came with the request (false: it waited in the person's incoming folder, and was moved from it).</param>
/// <param name="Exports">Every source system the project was started with and its export; one, where it was started from one file.</param>
public sealed record ProjectStarted(ProjectSummary Project, string Job, string Export, bool Sent, IReadOnlyList<SystemExport>? Exports = null);

/// <summary>What a person says ONE field of a file is, when confirming how the file is read. A field with no choice is not read.</summary>
/// <param name="Field">The field as the file's description names it: a column's name, or an XML path below the record.</param>
/// <param name="Is">"number" (the record's number: exactly one field), "title" and "date" (at most one each), "person", "body", "place", "subject", "genre" (a kind of thing), "note", or "reference" (the number of another record in this project: the output links the two records); "other-number" (another number of the record: an accession number, an old number); "material" and "technique" (what an image or another object is made of, and how it was made: names, gathered and matched); "location" (where it is kept), "collection" (the collection or series it belongs to), "language" (of a text); or a web address of the record's digital form: "iiif-manifest", "iiif-image" (a IIIF image service), "image-file", "web-page" (a page about it). <see cref="FileReading.Kinds"/> lists them, with the kinds of record each may be said of.</param>
/// <param name="Names">For a person or a body: how names are written, "plain" (as spoken, forename first) or "surname-first". Plain when left out.</param>
/// <param name="Separator">For a field of names, of other records' numbers, of web addresses, of collections or of languages: the mark that divides several in one value (";", "|", ",", " and "; "\n" for a line break). Left out, a value is one.</param>
/// <param name="Role">For a person, a body, a place or a subject: what they are to the record. "maker" (made it), "shown" (is shown in it: of an image), "about" (is what it is about), "made-at" (a place: is where it was made). Which may be said depends on the kind and on what a record is (<see cref="FileReading.Roles"/>); where more than one may, it must be said: nothing is assumed. Where only one may, it need not be given.</param>
public sealed record FieldChoice(string Field, string Is, string? Names = null, string? Separator = null, string? Role = null);

/// <summary>A reading of a file that is neither MARC nor EAD: what a record of it is, and what each field that is read is.</summary>
/// <param name="Fields">Each field that is read; a field not among them is not read.</param>
/// <param name="RecordIs">What a record of the file is: "text" (a book, a document, a letter), "image" (a photograph, a print, a drawing) or "object" (another object). It must be said: nothing is assumed.</param>
public sealed record ReadingChoices(IReadOnlyList<FieldChoice> Fields, string? RecordIs = null);

/// <summary>One thing a record of a file can be said to be.</summary>
public sealed record RecordKind(string Is, string Says);

/// <summary>One thing names of a kind may be to a record of a kind.</summary>
/// <param name="RecordIs">The kind of record ("text", "image", "object").</param>
/// <param name="Kind">The kind of name ("person", "body", "place", "subject").</param>
/// <param name="Role">The word a choice uses ("maker", "shown", "about", "made-at").</param>
/// <param name="Says">It in words for a person ("made it").</param>
public sealed record ReadingRole(string RecordIs, string Kind, string Role, string Says);

/// <summary>The readings confirmed for the files a project is started from, by the source system each is of.</summary>
public sealed record ConfirmedReadings(IReadOnlyDictionary<string, ReadingChoices> Readings);

/// <summary>One thing a field can be said to be.</summary>
/// <param name="Is">The word a choice uses.</param>
/// <param name="Says">It in words for a person.</param>
/// <param name="Name">Whether such fields hold names that are gathered and matched (they may then hold several in a value).</param>
/// <param name="Manner">Whether the person says how its names are written.</param>
/// <param name="Several">Whether a value of such a field may hold several, divided by a mark the person says: names, the numbers of other records, web addresses, collections, languages.</param>
/// <param name="Group">The heading it is listed under where the kinds are set out to choose from ("The record itself", "Names, gathered and matched", "Kept as written", "On the web").</param>
/// <param name="RecordKinds">The kinds of record it may be said of ("text"; "image", "object"); null where it may be said of any.</param>
public sealed record ReadingKind(string Is, string Says, bool Name, bool Manner, bool Several = false, string? Group = null, IReadOnlyList<string>? RecordKinds = null);

/// <summary>One field of a file, described for the person who says what it is.</summary>
/// <param name="Name">The field: a column's name, or an XML path below the record.</param>
/// <param name="Records">Records with a value of the field.</param>
/// <param name="Distinct">Different values; at least so many when <paramref name="DistinctCapped"/>.</param>
/// <param name="DistinctCapped">Whether the different values were too many to count to the end.</param>
/// <param name="Samples">A few of its values.</param>
/// <param name="Marks">Marks that may divide a list in one value, each with the number of values that contain it.</param>
public sealed record ReadingField(string Name, int Records, int Distinct, bool DistinctCapped, IReadOnlyList<string> Samples, IReadOnlyDictionary<string, int> Marks);

/// <summary>A file that is neither MARC nor EAD, described so that a person can say how it is read.</summary>
/// <param name="File">The file: a waiting file by its name in the person's incoming folder, or a source system's export by its name.</param>
/// <param name="System">The source system it is, or would be, read as.</param>
/// <param name="Format">"delimited" (text with a header row) or "xml".</param>
/// <param name="Records">The records in it: the rows after the header, or the XML's record elements.</param>
/// <param name="Fields">Its fields, in the order met: the columns, or the XML's element paths.</param>
/// <param name="RecordElement">XML: the element taken to be one record.</param>
/// <param name="Notes">What was observed of the file's make: what divides its fields, the encoding it was read in, why an element was taken to be a record.</param>
/// <param name="Preset">Where <paramref name="Choices"/> came from: "saved" (the reading the source is read by now), "dublin-core" (the fields' names were recognised as Dublin Core), "guess" (guessed from the fields' names alone) or "none".</param>
/// <param name="Choices">The choices to start from: a person confirms or changes each.</param>
/// <param name="Saved">Whether the project reads this source by a confirmed reading already.</param>
/// <param name="Kinds">What a field can be said to be.</param>
/// <param name="RecordIs">What a record of the file is, of a source read by a saved reading (one saved before this was asked is "text"); null for a file not yet read: it is not guessed.</param>
/// <param name="RecordKinds">What a record can be said to be.</param>
/// <param name="Roles">What names may be to a record, by the kind of record and the kind of name, in the order offered. A kind of name with one entry for a kind of record is not asked; one with none cannot be read in such a record.</param>
public sealed record FileReading(string File, string System, string Format, int Records, IReadOnlyList<ReadingField> Fields, string? RecordElement, IReadOnlyList<string> Notes,
    string Preset, IReadOnlyList<FieldChoice> Choices, bool Saved, IReadOnlyList<ReadingKind> Kinds, string? RecordIs = null, IReadOnlyList<RecordKind>? RecordKinds = null, IReadOnlyList<ReadingRole>? Roles = null);

/// <summary>The names of one kind a record would yield, and what they are to it (<see cref="FieldChoice.Role"/>).</summary>
public sealed record TrialNames(string Kind, IReadOnlyList<string> Values, string? Role = null);
/// <summary>One record as a reading would read it: its date as written, and the four-figure year read from it, if one was.</summary>
public sealed record TrialRecord(string Number, string? Title, string? Date, string? Year, IReadOnlyList<TrialNames> Names);
/// <summary>The names of one kind a reading would gather: how many different names, and how many times a record names one.</summary>
public sealed record TrialKind(string Kind, int Distinct, int Occurrences, string? Role = null);
/// <summary>The longest values of one field of names, each as read after the field's mark has divided it: a wrong mark shows here.</summary>
public sealed record TrialLongest(string Field, string Kind, IReadOnlyList<string> Values);

/// <summary>
/// One field said to hold the numbers of other records of the project, as a reading would read it. The counts say what the
/// field holds, not that the numbers are records'; where the project's other records were looked in, <paramref name="Found"/> and <paramref name="NotFound"/> say.
/// </summary>
/// <param name="Field">The field.</param>
/// <param name="Records">Records read that have a number in it.</param>
/// <param name="Distinct">Different numbers (a capital and a small letter are one).</param>
/// <param name="Examples">The first few.</param>
/// <param name="Found">Null where no records were looked in (a file for a new project; a project with no other source). Else how many of the different numbers are the number of a record of the project's other sources.</param>
/// <param name="NotFound">Where they were looked in: the first ten that are no record's number.</param>
public sealed record TrialReference(string Field, int Records, int Distinct, IReadOnlyList<string> Examples, int? Found = null, IReadOnlyList<string>? NotFound = null);

/// <summary>
/// One field said to hold a web address of the record's digital form, as a reading would read it. No address is asked
/// for: the values are only looked at.
/// </summary>
/// <param name="Field">The field.</param>
/// <param name="Kind">Which it was said to be: "iiif-manifest", "iiif-image", "image-file" or "web-page".</param>
/// <param name="Records">Records read that have a value in it.</param>
/// <param name="Values">Its values, each counted after the field's mark has divided it.</param>
/// <param name="NotAddresses">Values that are not an address on the web as they stand (absolute, http or https): each is kept as a note when the output is written.</param>
/// <param name="NotAddressExamples">The first ten of those.</param>
public sealed record TrialAddress(string Field, string Kind, int Records, int Values, int NotAddresses, IReadOnlyList<string> NotAddressExamples);

/// <summary>What a reading would give, with nothing saved.</summary>
/// <param name="Rows">Records in the file.</param>
/// <param name="Records">Records that would be read: those with a number no earlier record has.</param>
/// <param name="NoNumber">Records with nothing in the number's field: not read.</param>
/// <param name="NoNumberExamples">Where the first of those are: "row 14" (the header being row 1), or "record 14" of XML.</param>
/// <param name="Repeated">Records whose number an earlier record has: the first stands.</param>
/// <param name="RepeatedExamples">The first such numbers.</param>
/// <param name="NoYear">Where a field is the date: records read whose date holds no four-figure year.</param>
/// <param name="NoYearExamples">The first such dates.</param>
/// <param name="Names">The names that would be gathered, by kind.</param>
/// <param name="First">The first twenty records as read.</param>
/// <param name="Longest">The ten longest values of each field of names.</param>
/// <param name="References">Each field said to hold the numbers of other records of the project.</param>
/// <param name="Addresses">Each field said to hold a web address of the record's digital form.</param>
public sealed record ReadingTrial(int Rows, int Records, int NoNumber, IReadOnlyList<string> NoNumberExamples, int Repeated, IReadOnlyList<string> RepeatedExamples,
    int NoYear, IReadOnlyList<string> NoYearExamples, IReadOnlyList<TrialKind> Names, IReadOnlyList<TrialRecord> First, IReadOnlyList<TrialLongest> Longest, IReadOnlyList<TrialReference>? References = null, IReadOnlyList<TrialAddress>? Addresses = null);

/// <summary>A project, with how much it holds and what waits for a person.</summary>
/// <param name="Project">The project's key.</param>
/// <param name="Name">Its name, for a person.</param>
/// <param name="Description">What it is, in a sentence, where one has been given.</param>
/// <param name="Base">The address its entities are minted under.</param>
/// <param name="Role">The person's role in it.</param>
/// <param name="RulesSaved">Whether rules have been saved for it.</param>
/// <param name="CreatedAt">When it was made.</param>
/// <param name="UpdatedAt">When the project or its rules last changed.</param>
/// <param name="Figures">How much it holds.</param>
/// <param name="Queue">How many names wait at the desk, context by context; empty when none wait.</param>
public sealed record ProjectDetail(string Project, string Name, string? Description, string Base, string Role, bool RulesSaved, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    ProjectFigures Figures, IReadOnlyList<QueueCount> Queue);

/// <summary>How much a project holds.</summary>
/// <param name="Entities">Its entities: the people, bodies, places and subjects its names have been found to mean.</param>
/// <param name="Strings">Its strings: each distinct piece of text in a field that names something.</param>
/// <param name="OnAnEntity">Strings that stand on an entity (a name left for a person stands on one of its own meanwhile).</param>
/// <param name="OnNone">Strings on no entity yet: not yet matched.</param>
/// <param name="Overrides">Strings a rule of the project decides by name.</param>
/// <param name="Runs">How many times its names have been matched automatically.</param>
/// <param name="AuthorityRecords">Authority records loaded in the back end: shared by every project.</param>
public sealed record ProjectFigures(long Entities, long Strings, long OnAnEntity, long OnNone, long Overrides, long Runs, long AuthorityRecords);

/// <summary>How many names of one context wait at the desk.</summary>
/// <param name="Context">The context: the kind of field the names were found in.</param>
/// <param name="Count">How many wait.</param>
public sealed record QueueCount(string Context, long Count);

/// <summary>A project's rules.</summary>
/// <param name="Rules">The rules, whole: how its records are read and its names matched.</param>
/// <param name="Saved">Whether these were saved for the project; false when it has none and these are the empty rules.</param>
/// <param name="UpdatedAt">When the project or its rules last changed.</param>
/// <param name="ComparedWith">The set of starting rules they were compared with, when one was asked for.</param>
/// <param name="Differences">How they differ from it, each in words; empty when they are the same; null when no comparison was asked for.</param>
public sealed record ProjectRules(JsonElement Rules, bool Saved, DateTimeOffset UpdatedAt, string? ComparedWith, IReadOnlyList<string>? Differences);

/// <summary>A change to a project's rules: one of the two.</summary>
/// <param name="Rules">The rules, whole, to save in place of the project's.</param>
/// <param name="StartFrom">Or the name of a set of starting rules to replace them with.</param>
public sealed record RulesChange(JsonElement? Rules = null, string? StartFrom = null);

/// <summary>A member of a project.</summary>
/// <param name="Login">Their login.</param>
/// <param name="Role">Their role: "reviewer", "operator" or "owner".</param>
/// <param name="AddedAt">When they were added.</param>
public sealed record Member(string Login, string Role, DateTimeOffset AddedAt);

/// <summary>The role to give a member.</summary>
/// <param name="Role">"reviewer", "operator" or "owner".</param>
public sealed record MemberRole(string Role);

/// <summary>One time a project's names were matched automatically.</summary>
/// <param name="Id">The run's name.</param>
/// <param name="StartedAt">When it began.</param>
/// <param name="FinishedAt">When it ended; null while it runs, and for a run that was cut short.</param>
/// <param name="Report">What it did, in a sentence.</param>
/// <param name="Dry">A dry run of the rules: it said what matching would decide, and decided nothing.</param>
public sealed record Run(string Id, DateTimeOffset StartedAt, DateTimeOffset? FinishedAt, string? Report, bool Dry = false);

/// <summary>Where a project stands. Every distinct name is in one of <c>ByRules</c>, <c>ByPeople</c>, <c>Own</c> and <c>Waiting</c>.</summary>
/// <param name="Records">The project's records.</param>
/// <param name="RecordsNaming">Those that name anything.</param>
/// <param name="RecordsIdentified">Those in which every name is matched by the rules or decided by a person.</param>
/// <param name="ByRules">Names the rules matched.</param>
/// <param name="ByPeople">Names a person decided.</param>
/// <param name="Own">Names nothing was found for, kept as the project's own and not looked at.</param>
/// <param name="Waiting">Names waiting for a person: those at the desk and those set aside.</param>
/// <param name="SetAside">Of the waiting names, those set aside with a question or as meaning different things in different records: out of the desk's lists until answered.</param>
/// <param name="WaitingByField">The waiting names by field, most first.</param>
/// <param name="Families">The families in figures; null while they are being found (ask again).</param>
/// <param name="Days">The last days of people's work, newest first.</param>
/// <param name="Since">What has happened since the names were last matched automatically.</param>
public sealed record Standing(long Records, long RecordsNaming, long RecordsIdentified, long ByRules, long ByPeople, long Own, long Waiting,
    IReadOnlyList<StandingField> WaitingByField, StandingFamilies? Families, IReadOnlyList<StandingDay> Days, StandingSince? Since = null, long SetAside = 0);

/// <summary>
/// What has happened since the names were last matched automatically, each a reason to match them again: matching is not done once.
/// </summary>
/// <param name="LastRun">When the last automatic matching began; null where there has been none.</param>
/// <param name="FamiliesSaid">Families a person has spoken of since.</param>
/// <param name="RulesSaved">When the project's rules were last saved, where that is since.</param>
/// <param name="AuthoritiesLoaded">The authority files loaded since.</param>
public sealed record StandingSince(DateTimeOffset? LastRun, int FamiliesSaid, DateTimeOffset? RulesSaved, IReadOnlyList<string> AuthoritiesLoaded)
{
    /// <summary>Whether any of them is so.</summary>
    public bool AnyReason => LastRun is not null && (FamiliesSaid > 0 || RulesSaved is not null || AuthoritiesLoaded.Count > 0);
}

/// <summary>A field's waiting names: its key, its name for a person, the names, and the records they are in.</summary>
public sealed record StandingField(string Context, string Field, long Strings, long Records);

/// <summary>The families: how many, how many a person has spoken of, and the names and records of those not yet looked at.</summary>
/// <param name="Total">How many families were found.</param>
/// <param name="Spoken">How many a person has spoken of (kept or left).</param>
/// <param name="Waiting">How many are not looked at.</param>
/// <param name="WaitingNames">The names of those.</param>
/// <param name="WaitingRecords">The records those names are in.</param>
/// <param name="Worth">Of those not looked at: how many would each settle as much as ten desk cards or more (null while not counted).</param>
/// <param name="WorthRecords">The records those would settle between them (a record counted once a family).</param>
/// <param name="Line">The records ten desk cards settle, by the project's own average; or, where that is less, one in fifty of the project's records.</param>
/// <param name="LineByShare">Whether the line is the share of the project's records: so on a small project.</param>
public sealed record StandingFamilies(int Total, int Spoken, int Waiting, int WaitingNames, int WaitingRecords, int? Worth = null, int WorthRecords = 0, int Line = 0, bool LineByShare = false);

/// <summary>What one person decided on one day (UTC): the names, the records their work reached (those the names are in and those decided one by one), and how many of them were decided one by one.</summary>
public sealed record StandingDay(DateOnly Day, string Who, long Decided, long Records, long OneByOne = 0);

/// <summary>Something a person changed in a project.</summary>
/// <param name="At">When.</param>
/// <param name="Who">Who (a login); null where it was not recorded.</param>
/// <param name="What">What was done, in words.</param>
/// <param name="About">"string" or "entity": what it was done to.</param>
/// <param name="Id">That string's number, or that entity's address.</param>
/// <param name="Label">Its text or label, where known.</param>
public sealed record Change(DateTimeOffset At, string? Who, string What, string About, string Id, string? Label);

/// <summary>The statuses an entity may have, as the API writes them.</summary>
public static class EntityStatuses
{
    /// <summary>Made from a string, with nothing outside the project yet found to be the same thing.</summary>
    public const string Provisional = "provisional";
    /// <summary>Found to be the same as at least one record of an authority file.</summary>
    public const string Aligned = "aligned";
    /// <summary>Confirmed by a person.</summary>
    public const string Confirmed = "confirmed";
    /// <summary>Merged into another entity, which now stands for it.</summary>
    public const string Merged = "merged";
    public static readonly IReadOnlyList<string> All = [Provisional, Aligned, Confirmed, Merged];
}

/// <summary>The classes an entity may be of, as the API writes them.</summary>
public static class EntityClasses
{
    public static readonly IReadOnlyList<string> All = ["person", "group", "place", "type", "material", "language", "period", "event"];
}

/// <summary>An entity of a project, as a list shows it.</summary>
/// <param name="Id">The entity's address: its identifier.</param>
/// <param name="Label">Its name; null where it has none yet.</param>
/// <param name="Class">What kind of thing it is: "person", "group", "place", "type", "material", "language", "period" or "event".</param>
/// <param name="Status">"provisional", "aligned", "confirmed" or "merged".</param>
/// <param name="OtherLabels">The other names it is known by.</param>
/// <param name="Dates">When it lived or was active, as a person should read it ("1727-1788"); null where not known.</param>
/// <param name="Identifiers">The records of authority files it has been found to be the same as.</param>
/// <param name="Compound">Whether it is a compound heading's own concept, put together from the heading's parts.</param>
/// <param name="MergedInto">The entity that stands for it now, when it has been merged.</param>
/// <param name="Placement">For a place found by a search, where it is ("England, United Kingdom"), where an authority record says; null elsewhere.</param>
/// <param name="Strings">For an entity found by a search, how many of the project's strings stand on it (200 at most are counted); null elsewhere.</param>
public sealed record EntitySummary(string Id, string? Label, string Class, string Status, IReadOnlyList<string> OtherLabels, string? Dates,
    IReadOnlyList<EntityIdentifier> Identifiers, bool Compound, string? MergedInto, string? Placement = null, int? Strings = null);

/// <summary>A record of an authority file an entity is the same as.</summary>
/// <param name="Source">The file, by its short name ("ulan", "loc", "wikidata").</param>
/// <param name="Uri">The record's address.</param>
public sealed record EntityIdentifier(string Source, string Uri);

/// <summary>How many entities a project has of one status and class.</summary>
/// <param name="Status">The status.</param>
/// <param name="Class">The class.</param>
/// <param name="Count">How many.</param>
public sealed record EntityCount(string Status, string Class, long Count);

/// <summary>What a search of a project found.</summary>
/// <param name="Query">What was searched for, trimmed.</param>
/// <param name="Strings">Strings as the records write them, the shortest first; 40 at most.</param>
/// <param name="MoreStrings">Whether there may be more strings than are given.</param>
/// <param name="Entities">Entities by name, the nearest first; 20 at most. Not those merged into another, nor a waiting string's own empty placeholder when the string itself is among the strings.</param>
/// <param name="Records">Records by title or number; 15 at most.</param>
public sealed record SearchResults(string Query, IReadOnlyList<StringFound> Strings, bool MoreStrings, IReadOnlyList<EntitySummary> Entities, IReadOnlyList<RecordFound> Records);

/// <summary>A string a search found.</summary>
/// <param name="Id">The string's number.</param>
/// <param name="Text">The string, as the records write it.</param>
/// <param name="Context">The kind of field it was found in, by its key.</param>
/// <param name="Field">That field named for a person, where the project's rules name it; else the key.</param>
/// <param name="Records">How many records it stands in.</param>
/// <param name="Method">How it stands: null when not decided; "queued" when it waits for a person; "minted" when nothing was found for it; "human" or "not-a-name" when a person decided; "imported"; anything else is the rule that decided it.</param>
/// <param name="Entity">The entity it stands on, where it stands on one.</param>
public sealed record StringFound(long Id, string Text, string Context, string Field, int Records, string? Method, string? Entity);

/// <summary>A record a search found.</summary>
/// <param name="System">The source system it came from, by its key.</param>
/// <param name="Id">The record's own identifier in that system.</param>
/// <param name="Title">Its title.</param>
/// <param name="Date">Its date, as the record gives it.</param>
/// <param name="Url">Its page in its own system, where the project's rules say how such an address is made.</param>
/// <param name="Strings">Up to twelve of the strings in it.</param>
public sealed record RecordFound(string System, string Id, string? Title, string? Date, string? Url, IReadOnlyList<RecordString> Strings);

/// <summary>A string in a record a search found.</summary>
/// <param name="Id">The string's number.</param>
/// <param name="Context">The kind of field it is in, by its key.</param>
/// <param name="Field">That field named for a person.</param>
/// <param name="Text">The string, as the record writes it.</param>
public sealed record RecordString(long Id, string Context, string Field, string Text);

/// <summary>An entity of a project with everything known of it: what it stands for, what it is aligned to, what waits under its name, and what people have done to it.</summary>
/// <param name="Id">The entity's address: its identifier.</param>
/// <param name="Label">Its name; null where it has none yet.</param>
/// <param name="Class">What kind of thing it is.</param>
/// <param name="Status">"provisional", "aligned", "confirmed" or "merged".</param>
/// <param name="OtherLabels">The other names it is known by, on which strings may be matched to it.</param>
/// <param name="SetAsideLabels">Names a source gives it that a person has set aside: kept, and no string is matched on them.</param>
/// <param name="Dates">When it lived or was active, as a person should read it.</param>
/// <param name="Nationalities">Its nationalities, where a source gives them.</param>
/// <param name="Roles">Its roles or occupations, where a source gives them.</param>
/// <param name="CreatedAt">When it was made.</param>
/// <param name="Run">The run that made it, where a run did.</param>
/// <param name="MergedInto">The entity that stands for it now, when it has been merged.</param>
/// <param name="Compound">Whether it is a compound heading's own concept; its parts are then in <c>parts</c>.</param>
/// <param name="Placeholder">Whether it is only a placeholder: provisional, with no identifier. What is changed on a placeholder by hand is lost when the rules are next run; decide its strings instead.</param>
/// <param name="IdentifierSets">Its identifiers, gathered into sets of those that cite one another. Sets that describe different things are a sign it is aligned to two things.</param>
/// <param name="Strings">The strings that stand on it: what it means.</param>
/// <param name="Parts">For a compound heading, its parts.</param>
/// <param name="ByRecord">Records decided onto it one by one, where one spelling means different things in different records.</param>
/// <param name="InRecords">Some of the records its strings were seen in: eight records at most, the most frequent strings first.</param>
/// <param name="WaitingUnderName">Strings that bear its name and wait for a person, on other entities than this.</param>
/// <param name="OwnWaiting">Its own strings that wait for a person.</param>
/// <param name="WaitingToDecide">Strings that bear its name and wait, each with what tells whether it is this entity; empty for a placeholder and for a merged entity.</param>
/// <param name="Connected">The bodies it is connected to, as kept among the project's families of names.</param>
/// <param name="Checks">The checks whose lists it is on. Empty until the lists have been made, which is begun by the first asking.</param>
/// <param name="Report">What a reviewer reported wrong with it, until someone says it is dealt with.</param>
/// <param name="Position">Where it is, for a map, where one of its records says.</param>
/// <param name="Sources">Its identifiers that have a live record to ask, each with what that record said when last pulled.</param>
/// <param name="History">What people have done to it and to its strings, and their notes, newest first.</param>
public sealed record EntityDetail(string Id, string? Label, string Class, string Status, IReadOnlyList<string> OtherLabels, IReadOnlyList<string> SetAsideLabels, string? Dates,
    IReadOnlyList<string> Nationalities, IReadOnlyList<string> Roles, DateTimeOffset CreatedAt, string? Run, string? MergedInto, bool Compound, bool Placeholder,
    IReadOnlyList<IdentifierSet> IdentifierSets, IReadOnlyList<EntityString> Strings, IReadOnlyList<HeadingPart> Parts, IReadOnlyList<RecordDecided> ByRecord,
    IReadOnlyList<StringRecords> InRecords, IReadOnlyList<StringRef> WaitingUnderName, IReadOnlyList<StringRef> OwnWaiting, IReadOnlyList<WaitingString> WaitingToDecide,
    IReadOnlyList<Connection> Connected, IReadOnlyList<OnCheck> Checks, string? Report, Position? Position, IReadOnlyList<SourceRecord> Sources, IReadOnlyList<HistoryEntry> History);

/// <summary>Identifiers of an entity that cite one another.</summary>
/// <param name="About">What the set describes, in a few words, where one of its records says.</param>
/// <param name="Identifiers">The identifiers.</param>
public sealed record IdentifierSet(string? About, IReadOnlyList<HeldIdentifier> Identifiers);

/// <summary>An identifier an entity holds: a record of an authority file it is the same as.</summary>
/// <param name="Source">The file, by its short name.</param>
/// <param name="Uri">The record's address.</param>
/// <param name="Method">How it came to be held: the rule's name, or "human".</param>
/// <param name="Confidence">How sure the rule was, 0 to 1.</param>
/// <param name="InStore">Whether the back end holds the record itself.</param>
/// <param name="Label">The record's own heading, where the back end holds it.</param>
/// <param name="Says">What the record is, in a few words.</param>
/// <param name="Dates">The record's dates, where they add to <c>says</c>.</param>
/// <param name="GivenBy">Where the back end does not hold the record: the held record that gives this identifier as its own.</param>
/// <param name="CanPull">Whether the live source can be asked what it is.</param>
public sealed record HeldIdentifier(string Source, string Uri, string Method, double Confidence, bool InStore, string? Label, string? Says, string? Dates, GivenBy? GivenBy, bool CanPull);

/// <summary>The held record that gives another identifier as its own.</summary>
/// <param name="Source">The file that record is of.</param>
/// <param name="Uri">That record's address.</param>
/// <param name="Says">What that record is, in a few words.</param>
public sealed record GivenBy(string Source, string Uri, string? Says);

/// <summary>A string that stands on an entity.</summary>
/// <param name="Id">The string's number.</param>
/// <param name="Text">The string, as the records write it.</param>
/// <param name="Context">The kind of field it was found in, by its key.</param>
/// <param name="Field">That field named for a person.</param>
/// <param name="FieldAbout">What the field holds, in a sentence, where the project's rules say.</param>
/// <param name="Occurrences">How many times it was seen.</param>
/// <param name="Method">How it was decided: see <c>StringFound.method</c>.</param>
/// <param name="Reviewer">Who decided, when a person did.</param>
/// <param name="DecidedAt">When.</param>
public sealed record EntityString(long Id, string Text, string Context, string Field, string? FieldAbout, int Occurrences, string Method, string? Reviewer, DateTimeOffset DecidedAt);

/// <summary>A string, briefly.</summary>
/// <param name="Id">The string's number.</param>
/// <param name="Text">The string, as the records write it.</param>
/// <param name="Context">The kind of field it was found in, by its key.</param>
/// <param name="Field">That field named for a person.</param>
public sealed record StringRef(long Id, string Text, string Context, string Field);

/// <summary>An entity, briefly.</summary>
/// <param name="Id">Its identifier.</param>
/// <param name="Label">Its name.</param>
/// <param name="Class">What kind of thing it is.</param>
/// <param name="Status">How it stands.</param>
public sealed record EntityRef(string Id, string? Label, string Class, string Status);

/// <summary>A part of a compound heading: a string of its own, with its own decision.</summary>
/// <param name="Id">The part's own number, as a string.</param>
/// <param name="Text">The part, as written.</param>
/// <param name="Context">The kind of field the part is read as.</param>
/// <param name="Method">How the part was decided; null when it is not.</param>
/// <param name="Entity">The entity the part stands on.</param>
public sealed record HeadingPart(long Id, string Text, string Context, string? Method, EntityRef? Entity);

/// <summary>A record decided onto an entity for itself.</summary>
/// <param name="String">The string it was decided for; null where the string is no longer collected.</param>
/// <param name="Text">That string's text.</param>
/// <param name="Field">The field.</param>
/// <param name="Record">The record's identifier.</param>
public sealed record RecordDecided(long? String, string? Text, string Field, string Record);

/// <summary>Records a string was seen in.</summary>
/// <param name="String">The string's number.</param>
/// <param name="Text">The string, as the records write it.</param>
/// <param name="Context">The kind of field it was found in, by its key.</param>
/// <param name="Field">That field named for a person.</param>
/// <param name="Records">The records.</param>
public sealed record StringRecords(long String, string Text, string Context, string Field, IReadOnlyList<RecordSeen> Records);

/// <summary>A record a string was seen in.</summary>
/// <param name="Id">The record's identifier.</param>
/// <param name="Title">Its title.</param>
/// <param name="Date">Its date.</param>
/// <param name="Element">The element of the record the string came from.</param>
/// <param name="Fields">The record's fields that name things, the string's own first.</param>
public sealed record RecordSeen(string Id, string? Title, string? Date, string Element, IReadOnlyList<NamedValues> Fields);

/// <summary>A field of a record and its values.</summary>
/// <param name="Name">The field.</param>
/// <param name="Values">What the record has in it.</param>
public sealed record NamedValues(string Name, IReadOnlyList<string> Values);

/// <summary>A string that bears an entity's name and waits for a person, with what tells whether it is that entity.</summary>
/// <param name="Id">The string's number.</param>
/// <param name="Text">The string, as the records write it.</param>
/// <param name="Context">The kind of field it was found in, by its key.</param>
/// <param name="Field">That field named for a person.</param>
/// <param name="Records">How many records it stands in.</param>
/// <param name="ExampleTitle">One record it stands in: the title.</param>
/// <param name="ExampleDate">That record's date.</param>
/// <param name="ExampleAlso">Something else that record says ("publisher: ..."), to tell by.</param>
/// <param name="Qualifier">What the string says of itself beyond the name ("Mass.").</param>
/// <param name="Rank">Where the entity stands among the rules' candidates for the string, 1 the first; null when it is not among them.</param>
/// <param name="Candidates">How many candidates the rules have for it.</param>
/// <param name="First">The first candidate's name, when it is not this entity.</param>
public sealed record WaitingString(long Id, string Text, string Context, string Field, int Records, string? ExampleTitle, string? ExampleDate, string? ExampleAlso, string? Qualifier, int? Rank, int Candidates, string? First);

/// <summary>How a body stands to another, as kept among the project's families of names. Nothing is joined or decided by it.</summary>
/// <param name="Says">The relation in words, to follow "This body".</param>
/// <param name="Other">The other body's entity, where the project has one.</param>
/// <param name="OtherLabel">The other body's name.</param>
/// <param name="When">When, as it was kept.</param>
/// <param name="Note">What was noted of it.</param>
/// <param name="Checked">Whether a person has checked it.</param>
/// <param name="Source">Where it came from.</param>
/// <param name="Family">The family it is kept in.</param>
public sealed record Connection(string Says, EntityRef? Other, string OtherLabel, string When, string Note, bool Checked, string Source, string Family);

/// <summary>A check whose list an entity is on.</summary>
/// <param name="Check">The check, by its key: "away", "duplicates", "notnames", "namesakes", "thin" or "cited".</param>
/// <param name="Title">The check's name.</param>
/// <param name="Says">What it says of the entity.</param>
/// <param name="Entities">For "duplicates", the two entities that may be one.</param>
public sealed record OnCheck(string Check, string Title, string Says, IReadOnlyList<string>? Entities);

/// <summary>Where something is.</summary>
/// <param name="Lat">Latitude, in degrees.</param>
/// <param name="Long">Longitude, in degrees.</param>
/// <param name="Near">When the place's own record carries no coordinates: the place these are of.</param>
/// <param name="Approximate">Whether these are another record's coordinates than the entity's own.</param>
public sealed record Position(double Lat, double Long, string? Near, bool Approximate);

/// <summary>An identifier with a live record to ask, and what it said when last asked.</summary>
/// <param name="Source">The source, by its short name.</param>
/// <param name="Uri">The identifier.</param>
/// <param name="Pulled">What it said; null when it has not been asked.</param>
public sealed record SourceRecord(string Source, string Uri, PulledRecord? Pulled);

/// <summary>What a source said of a record when it was pulled. Every fact is the source's own.</summary>
/// <param name="At">When it was pulled.</param>
/// <param name="Label">The source's name for it.</param>
/// <param name="Description">The source's description of it.</param>
/// <param name="Aliases">Other names the source gives it.</param>
/// <param name="Facts">What the source states of it, fact by fact.</param>
/// <param name="Extract">The opening of an article about it.</param>
/// <param name="ExtractFrom">Where that article is, by name ("Wikipedia").</param>
/// <param name="ExtractUrl">The article's address.</param>
/// <param name="Picture">A picture of it.</param>
/// <param name="Lat">Latitude, where the source places it.</param>
/// <param name="Long">Longitude, where the source places it.</param>
/// <param name="SelfEcho">Whether the source only repeats what this project gave it; <c>note</c> then says so.</param>
/// <param name="Note">Something to be said of the answer.</param>
/// <param name="HasAnything">False when the source answered with nothing to show.</param>
public sealed record PulledRecord(DateTimeOffset At, string? Label, string? Description, IReadOnlyList<string> Aliases, IReadOnlyList<SourceFact> Facts, string? Extract, string? ExtractFrom, string? ExtractUrl,
    SourcePicture? Picture, double? Lat, double? Long, bool SelfEcho, string? Note, bool HasAnything);

/// <summary>One fact a source states, with a link when the fact is a page.</summary>
/// <param name="Key">What the fact is of ("born", "occupation").</param>
/// <param name="Value">The fact.</param>
/// <param name="Url">A page for it, where there is one.</param>
public sealed record SourceFact(string Key, string Value, string? Url);

/// <summary>A picture a source gave. Show <c>attribution</c> wherever the picture is shown: its licence requires it.</summary>
/// <param name="FileName">The file's name.</param>
/// <param name="FilePage">The file's own page, to link the picture to.</param>
/// <param name="ThumbUrl">A small version of it, to show.</param>
/// <param name="Attribution">Its author and licence, in a line.</param>
public sealed record SourcePicture(string FileName, string FilePage, string? ThumbUrl, string Attribution);

/// <summary>Something a person did to an entity or one of its strings, or a note they left.</summary>
/// <param name="At">When.</param>
/// <param name="Who">Who (a login).</param>
/// <param name="Text">What was done, or the note, in words.</param>
/// <param name="String">The string it was done to, when it was a string's decision.</param>
public sealed record HistoryEntry(DateTimeOffset At, string Who, string Text, long? String);

/// <summary>A record of an authority file, found by name.</summary>
/// <param name="Uri">The record's address.</param>
/// <param name="Source">The file, by its short name.</param>
/// <param name="Label">The record's heading.</param>
/// <param name="Type">What kind of thing it is, as the file says ("Person", "Group", "Place", "Type").</param>
/// <param name="Dates">Its dates, where it has them.</param>
public sealed record AuthorityFound(string Uri, string Source, string? Label, string? Type, string? Dates);

/// <summary>What was done to an entity.</summary>
/// <param name="Id">The entity as it is now: after a merge, the one that stands for both.</param>
/// <param name="Said">What was done, in a sentence for a person.</param>
public sealed record Done(string Id, string Said);

/// <summary>A new label for an entity. The present label is kept as another name.</summary>
public sealed record LabelChange(string Id, string Label);
/// <summary>A new class for an entity. Its identifier keeps its path.</summary>
public sealed record ClassChange(string Id, string Class);
/// <summary>A name of an entity set aside (no string is matched on it), or restored.</summary>
public sealed record NameAside(string Id, string Name, bool Aside);

/// <summary>An identifier to add to an entity.</summary>
public sealed record IdentifierToAdd(string Id, string Uri);
/// <summary>Identifiers to remove from an entity, as one act.</summary>
public sealed record IdentifiersToRemove(string Id, IReadOnlyList<string> Uris);
/// <summary>A person's confirmation of an entity as it stands.</summary>
public sealed record Confirmation(string Id, string? Note = null);
/// <summary>A note to leave on an entity.</summary>
public sealed record NoteToAdd(string Id, string Text);
/// <summary>Strings of an entity: to take off it, or to decide as it.</summary>
public sealed record StringsOfEntity(string Id, IReadOnlyList<long> Strings);
/// <summary>A merge: the entity <c>id</c> into <c>into</c>, which stands for both afterwards. There is no way back.</summary>
/// <param name="Id">The entity to merge away.</param>
/// <param name="Into">The entity that stands afterwards.</param>
/// <param name="Class">The merged entity's class, where the two differ.</param>
public sealed record MergeInto(string Id, string Into, string? Class = null);
/// <summary>Sources to ask what they say of an entity: the one identifier, or every identifier with a live record.</summary>
public sealed record PullFrom(string Id, string? Uri = null);
/// <summary>An entity, named.</summary>
public sealed record EntityNamed(string Id);

/// <summary>Entities side by side, for a person to say whether they are one thing.</summary>
/// <param name="Entities">The entities, in the order asked for.</param>
/// <param name="Suggested">The one suggested to keep if they are one: one a person has confirmed, then the one in most records, then the one with more identifiers, then most strings.</param>
/// <param name="ClassesDiffer">Whether they are of different classes, so that the merged entity's class has to be chosen.</param>
public sealed record Comparison(IReadOnlyList<ComparedEntity> Entities, string? Suggested, bool ClassesDiffer);

/// <summary>One entity in a comparison, with what tells it from the others.</summary>
/// <param name="Id">Its identifier.</param>
/// <param name="Label">Its name.</param>
/// <param name="Class">What kind of thing it is.</param>
/// <param name="Status">How it stands.</param>
/// <param name="OtherLabels">The other names it is known by.</param>
/// <param name="Dates">When it lived or was active.</param>
/// <param name="Placement">For a place, where it lies, where an authority record says.</param>
/// <param name="Strings">How many strings stand on it; 1,000 at most are counted.</param>
/// <param name="Waiting">How many of those still wait for a person.</param>
/// <param name="Records">How many records its strings are in (the first forty strings are counted).</param>
/// <param name="ByRecord">How many records were decided onto it one by one.</param>
/// <param name="Sample">Its strings in most records, six at most.</param>
/// <param name="Identifiers">Its identifiers, sixteen at most, each with what it is.</param>
/// <param name="IdentifierCount">How many identifiers it holds in all.</param>
public sealed record ComparedEntity(string Id, string? Label, string Class, string Status, IReadOnlyList<string> OtherLabels, string? Dates, string? Placement, int Strings, int Waiting, int Records, int ByRecord,
    IReadOnlyList<CountedString> Sample, IReadOnlyList<ComparedIdentifier> Identifiers, int IdentifierCount);

/// <summary>A string and how many records it is in.</summary>
/// <param name="Id">The string's number.</param>
/// <param name="Text">The string, as the records write it.</param>
/// <param name="Context">The kind of field it was found in, by its key.</param>
/// <param name="Field">That field named for a person.</param>
/// <param name="Records">How many records it is in.</param>
public sealed record CountedString(long Id, string Text, string Context, string Field, int Records);

/// <summary>An identifier in a comparison.</summary>
/// <param name="Source">The file, by its short name.</param>
/// <param name="Uri">The record's address.</param>
/// <param name="Says">What it is, for a person deciding whether it should follow a merge: from the back end's record, from a Wikidata item that gives it, or from its live source asked just now. Null when nothing is known of it.</param>
public sealed record ComparedIdentifier(string Source, string Uri, string? Says);

/// <summary>Several entities merged into one. There is no way back.</summary>
/// <param name="Into">The entity kept: it stands for all of them afterwards.</param>
/// <param name="Entities">The entities to merge into it.</param>
/// <param name="Label">The kept entity's label afterwards; its present one when left out.</param>
/// <param name="Class">The merged entity's class, used where the entities differ.</param>
/// <param name="Leave">Identifiers to leave out: each is taken off whichever of the entities holds it, and does not go to the one kept.</param>
public sealed record MergeMany(string Into, IReadOnlyList<string> Entities, string? Label = null, string? Class = null, IReadOnlyList<string>? Leave = null);

/// <summary>Two entities said to be two things and not one.</summary>
/// <param name="Id">One of them.</param>
/// <param name="Other">The other.</param>
/// <param name="Why">The reason, where it will help the next person.</param>
public sealed record TwoThings(string Id, string Other, string? Why = null);

/// <summary>The families found among a project's names of bodies.</summary>
/// <param name="Total">How many families there are.</param>
/// <param name="Fields">The fields the names were read from, named for a person.</param>
/// <param name="Items">The families asked for: those a decision would settle most in first.</param>
/// <param name="Line">The fewest records a family must settle to be worth a person's time before the desk: what ten desk cards settle, by the project's own average. An estimate.</param>
/// <param name="AboveLine">How many families settle that many or more, those already spoken of with them.</param>
/// <param name="AboveLineNotLooked">Of those, how many nobody has spoken of yet: the figure the front page gives.</param>
/// <param name="LineByShare">Whether the line is one in fifty of the project's records and not what ten desk cards settle: so on a small project.</param>
public sealed record FamilyList(int Total, IReadOnlyList<string> Fields, IReadOnlyList<FamilySummary> Items, int Line = 0, int AboveLine = 0, int AboveLineNotLooked = 0, bool LineByShare = false);

/// <summary>A family, briefly.</summary>
/// <param name="Key">Its key: the first of its words. What to ask for it by.</param>
/// <param name="Seeds">The words or phrases its names share.</param>
/// <param name="Names">How many names it has.</param>
/// <param name="Records">How many records they are in.</param>
/// <param name="TopNames">Its names of most records, four at most.</param>
/// <param name="Said">"kept" when a person has said which of its names are one thing, "left" when it was looked at and nothing said, null when it has not been spoken of.</param>
/// <param name="Settles">The records of its names that still wait or had nothing found: the most a decision here could settle.</param>
/// <param name="SettleNames">How many of its names those are.</param>
public sealed record FamilySummary(string Key, IReadOnlyList<string> Seeds, int Names, int Records, IReadOnlyList<NameCount> TopNames, string? Said, int Settles = 0, int SettleNames = 0);

/// <summary>A name and how many records it is in.</summary>
/// <param name="Name">The name, as written.</param>
/// <param name="Records">The records.</param>
public sealed record NameCount(string Name, int Records);

/// <summary>One family, whole: its names gathered into things, what was said of it, its relations, and the AI helper's word.</summary>
/// <param name="Key">Its key.</param>
/// <param name="Seed">The family as to ask for it again: its key and any words brought in, joined with " + ".</param>
/// <param name="Seeds">The words or phrases its names share.</param>
/// <param name="Names">How many names it has.</param>
/// <param name="Records">How many records they are in.</param>
/// <param name="Families">How many families the project has in all.</param>
/// <param name="Fields">The fields the names were read from, named for a person.</param>
/// <param name="OnAsking">True when no family was found for the word from the strings alone: these are the names that hold it, gathered because it was asked for.</param>
/// <param name="Joined">The other words whose names were brought in.</param>
/// <param name="Notice">Something to tell the person: a word brought in that no name holds.</param>
/// <param name="SubjectFields">Where the family also has names from fields that say what a record is about: those fields. Empty otherwise.</param>
/// <param name="HasPlaces">Whether the project's rules say where a record was published, so that each name carries its places.</param>
/// <param name="RenamedIsOne">The project's default for the helper: a body that changed its name is one thing under both names.</param>
/// <param name="Said">What was said of it; null when it has not been spoken of.</param>
/// <param name="FirstGuess">True when nothing has been said and the helper has not answered: the letters are a first guess from the phrases the names share.</param>
/// <param name="Letters">The letters to offer for each name: those in use and two more.</param>
/// <param name="Groups">The names, thing by thing, those standing apart last.</param>
/// <param name="Relations">The relations to offer: those kept, and those the helper gives.</param>
/// <param name="RelationKinds">The kinds a relation may be, with each in words.</param>
/// <param name="Helper">The AI helper: whether it can be asked, whether it is being asked, and its standing answer.</param>
public sealed record FamilyDetail(string Key, string Seed, IReadOnlyList<string> Seeds, int Names, int Records, int Families, IReadOnlyList<string> Fields, bool OnAsking, IReadOnlyList<string> Joined, string? Notice,
    IReadOnlyList<string> SubjectFields, bool HasPlaces, bool RenamedIsOne, FamilySaid? Said, bool FirstGuess, IReadOnlyList<string> Letters, IReadOnlyList<FamilyGroup> Groups,
    IReadOnlyList<OfferedRelation> Relations, IReadOnlyList<RelationKind> RelationKinds, FamilyHelper Helper);

/// <summary>What was said of a family.</summary>
/// <param name="Left">True when it was looked at and nothing said of it.</param>
/// <param name="Things">How many things of several names were kept.</param>
/// <param name="By">Who said it.</param>
/// <param name="At">When.</param>
/// <param name="NewNames">How many of its names are new since then.</param>
public sealed record FamilySaid(bool Left, int Things, string? By, DateTimeOffset? At, int NewNames);

/// <summary>Names of a family that are one thing written several ways; or, with no letter, the names that stand apart.</summary>
/// <param name="Letter">The thing's letter; empty for the names that stand apart.</param>
/// <param name="Label">What the thing is called: the helper's name for it, else its name of most records.</param>
/// <param name="Reason">The helper's reason for the thing, where it gave one.</param>
/// <param name="Records">How many records its names are in.</param>
/// <param name="Names">Its names, those of most records first.</param>
public sealed record FamilyGroup(string Letter, string? Label, string? Reason, int Records, IReadOnlyList<FamilyNameRow> Names);

/// <summary>A name of a family.</summary>
/// <param name="Name">The name as it is compared: folded. What to say a letter of.</param>
/// <param name="Text">The name as written.</param>
/// <param name="String">One of the strings it was read from, to open at the desk.</param>
/// <param name="Fields">The fields it was found in, named for a person.</param>
/// <param name="Records">How many records it is in.</param>
/// <param name="Places">Where those records were published, the place of most records first, six at most. An empty place is "none given".</param>
/// <param name="MorePlaces">How many more places there are.</param>
/// <param name="Alone">True when it is the family's own word or phrase with nothing added.</param>
/// <param name="New">True when it was not among the names when the family was last spoken of.</param>
/// <param name="Disagreed">True when the two models put it in different things.</param>
/// <param name="HelperKind">For a name standing apart, what the helper called it ("apart", "not of this family").</param>
/// <param name="HelperReason">The helper's reason.</param>
/// <param name="FirstYear">The earliest year of its records, where any is dated (a record's year is the first year its date holds).</param>
/// <param name="LastYear">The latest.</param>
public sealed record FamilyNameRow(string Name, string Text, long String, IReadOnlyList<string> Fields, int Records, IReadOnlyList<PlaceCount> Places, int MorePlaces, bool Alone, bool New, bool Disagreed, string? HelperKind, string? HelperReason,
    int? FirstYear = null, int? LastYear = null);

/// <summary>A place of publication and how many records give it.</summary>
/// <param name="Place">The place, as the records give it; empty where none is given.</param>
/// <param name="Records">The records.</param>
public sealed record PlaceCount(string Place, int Records);

/// <summary>A relation between two bodies, offered to be kept with a family. It joins nothing and decides no string.</summary>
/// <param name="Key">What to name it by when keeping.</param>
/// <param name="From">The body it is told of.</param>
/// <param name="Says">The relation, in words.</param>
/// <param name="To">The other body.</param>
/// <param name="ToAmongNames">Whether the other body is one of the family's names.</param>
/// <param name="When">When, as it was told.</param>
/// <param name="Note">What is known of it.</param>
/// <param name="Checked">Whether a person has checked it.</param>
/// <param name="Source">Who told it: a person, or a model.</param>
/// <param name="Kept">Whether it is kept now; false for one the helper gives that has not been kept.</param>
public sealed record OfferedRelation(string Key, string From, string Says, string To, bool ToAmongNames, string When, string Note, bool Checked, string Source, bool Kept);

/// <summary>A kind a relation may be.</summary>
/// <param name="Kind">Its key.</param>
/// <param name="Says">It in words, to stand between the two bodies.</param>
public sealed record RelationKind(string Kind, string Says);

/// <summary>The AI helper, for a family.</summary>
/// <param name="HasKey">Whether the back end has a key to ask with.</param>
/// <param name="Model">The model asked first.</param>
/// <param name="CheckModel">The second model, which checks the first's answer.</param>
/// <param name="Asking">Set while it is being asked about the family.</param>
/// <param name="Failed">Why its last try came to nothing, where it did.</param>
/// <param name="Answer">Its standing answer; null when it has not answered.</param>
public sealed record FamilyHelper(bool HasKey, string Model, string CheckModel, HelperAsking? Asking, string? Failed, HelperAnswer? Answer);

/// <summary>The helper being asked.</summary>
/// <param name="Since">Since when.</param>
/// <param name="Model">Which model.</param>
/// <param name="Checking">The model whose answer it is checking, where it is.</param>
public sealed record HelperAsking(DateTimeOffset Since, string Model, string? Checking);

/// <summary>The helper's answer for a family: from a model's general knowledge, not checked against any source. Its things are in the family's groups.</summary>
/// <param name="Model">The model that gave it.</param>
/// <param name="At">When.</param>
/// <param name="CheckedModel">The model whose answer it was checking, where it was.</param>
/// <param name="OtherModel">The model that would check this answer.</param>
/// <param name="Summary">The answer in brief.</param>
/// <param name="Changes">What it said against the answer it checked.</param>
/// <param name="ByPlace">Where a name means different things by where a record was published, how; empty otherwise.</param>
/// <param name="Records">Records to check: some of a name's records that probably mean something else.</param>
/// <param name="InputTokens">Tokens sent in the call.</param>
/// <param name="OutputTokens">Tokens returned, the model's thinking included.</param>
/// <param name="Seconds">How long the call ran.</param>
/// <param name="Dollars">About what the call cost at list prices, where the model's price is known.</param>
/// <param name="CheckedDollars">About what the answer it checked cost.</param>
/// <param name="RenamedIsOne">What it was told of a body that changed its name.</param>
/// <param name="AlsoLookFor">Other ways the things may be written that are not among the names.</param>
/// <param name="Verdict">Where it checked another's answer: whether the two agree.</param>
public sealed record HelperAnswer(string Model, DateTimeOffset At, string? CheckedModel, string OtherModel, string Summary, IReadOnlyList<string> Changes, string ByPlace, IReadOnlyList<RecordToCheck> Records,
    long InputTokens, long OutputTokens, double Seconds, double? Dollars, double? CheckedDollars, bool? RenamedIsOne, IReadOnlyList<string> AlsoLookFor, HelperVerdict? Verdict);

/// <summary>Some records of a name that the helper thinks mean something else.</summary>
/// <param name="Name">The name, as written.</param>
/// <param name="Place">The place of publication that marks them.</param>
/// <param name="Probably">What they probably mean.</param>
/// <param name="Reason">Why.</param>
public sealed record RecordToCheck(string Name, string Place, string Probably, string Reason);

/// <summary>Whether two models agree on which names go together.</summary>
/// <param name="Agree">True when no name moved.</param>
/// <param name="Alike">How many of the latest answers sort the names alike.</param>
/// <param name="Moved">The names the checking model moved into or out of a thing.</param>
/// <param name="Relabelled">Names one calls "apart" and the other "not of the family": the same when kept.</param>
/// <param name="Rounds">Each answer in turn, with how many names it moved.</param>
public sealed record HelperVerdict(bool Agree, int Alike, IReadOnlyList<string> Moved, IReadOnlyList<string> Relabelled, IReadOnlyList<HelperRound> Rounds);

/// <summary>One answer in a run of answers each checking the one before.</summary>
/// <param name="Model">The model.</param>
/// <param name="Moved">How many names it moved against the one before; 0 for the first.</param>
public sealed record HelperRound(string Model, int Moved);

/// <summary>What a person says of a family.</summary>
/// <param name="Seed">The family, as its detail's <c>seed</c> names it.</param>
/// <param name="Letters">Each name with the letter of its thing; a name left out, or with any other letter than those offered, stands apart.</param>
/// <param name="Left">True to say only that the family was looked at.</param>
/// <param name="Relations">The keys of the offered relations to keep.</param>
/// <param name="NewRelation">One more relation, told by the person.</param>
public sealed record FamilySaying(string Seed, IReadOnlyList<NameLetter>? Letters = null, bool Left = false, IReadOnlyList<string>? Relations = null, NewRelation? NewRelation = null);

/// <summary>A name and the letter of the thing it is one of.</summary>
/// <param name="Name">The name, folded, as the family gives it.</param>
/// <param name="Letter">The letter.</param>
public sealed record NameLetter(string Name, string Letter);

/// <summary>A relation a person tells of.</summary>
/// <param name="From">The name (folded) it is told of.</param>
/// <param name="Kind">The kind, by its key.</param>
/// <param name="To">The other body, where it is one of the family's names (folded).</param>
/// <param name="ToLabel">Or its usual name, where it is not among them.</param>
/// <param name="When">When.</param>
/// <param name="Note">What is known, and from where.</param>
public sealed record NewRelation(string? From, string? Kind, string? To = null, string? ToLabel = null, string? When = null, string? Note = null);

/// <summary>What carrying a kept family out would do, thing by thing: nothing is changed by reading it.</summary>
/// <param name="Family">The family's key.</param>
/// <param name="Kept">False when nothing has been kept of the family: there is then nothing to carry out.</param>
/// <param name="Things">The things kept of it, each with what would be done.</param>
/// <param name="Merge">Entities that hold only a thing's names, to be merged into the thing's entity.</param>
/// <param name="Move">Strings to be moved off entities that hold other names too.</param>
/// <param name="Decide">Waiting strings to be decided onto a thing's entity.</param>
/// <param name="DecideRecords">The records those waiting strings are in.</param>
/// <param name="Held">Things none of whose names is decided yet: the desk decides the first.</param>
/// <param name="NotMatched">Names no matching has read yet, in all: no part of <paramref name="Decide"/>.</param>
public sealed record FamilyPlan(string Family, bool Kept, IReadOnlyList<FamilyPlanThing> Things, int Merge, int Move, int Decide, int DecideRecords, int Held, int NotMatched = 0)
{
    /// <summary>Whether carrying it out would change anything.</summary>
    public bool AnythingToDo => Merge + Move + Decide > 0;
}

/// <summary>One thing of a kept family, and what would be done for it.</summary>
/// <param name="Name">The thing, by its name of most records.</param>
/// <param name="Names">How many names were kept as this one thing.</param>
/// <param name="TargetId">The entity its names would stand on; null when it is held.</param>
/// <param name="TargetLabel">That entity's label.</param>
/// <param name="DecideStrings">How many waiting strings would be decided.</param>
/// <param name="DecideRecords">The records they are in.</param>
/// <param name="Why">Why that entity.</param>
/// <param name="Held">Why nothing can be done for it yet; null otherwise.</param>
/// <param name="Merge">Entities to merge into the target, each in words.</param>
/// <param name="Move">Strings to move off other entities, each group in words.</param>
/// <param name="Decide">The waiting strings to decide, the first few in words.</param>
/// <param name="HousedStrings">Strings left to a house rule that decides them record by record.</param>
/// <param name="NotMatched">Names of the thing no matching has read yet: nothing is done for them here; the next matching decides them, or the desk.</param>
public sealed record FamilyPlanThing(string Name, int Names, string? TargetId, string? TargetLabel, string? Why, string? Held, IReadOnlyList<string> Merge, IReadOnlyList<string> Move,
    int DecideStrings, int DecideRecords, IReadOnlyList<string> Decide, int HousedStrings, int NotMatched = 0);

/// <summary>The things kept of the families that wait for the desk: none of their names is decided yet, so carrying the family out can do nothing for them until the desk decides one.</summary>
/// <param name="Things">Those things, those of most waiting records first.</param>
public sealed record FamiliesHeld(IReadOnlyList<HeldThing> Things);

/// <summary>A kept thing waiting for its first name to be decided at the desk.</summary>
/// <param name="Family">The family's key, to open its page by.</param>
/// <param name="Thing">What the person called the thing.</param>
/// <param name="Names">How many names were kept as the thing.</param>
/// <param name="WaitingStrings">How many of its strings wait.</param>
/// <param name="WaitingRecords">The records those are in.</param>
/// <param name="First">Its waiting strings of most records, five at most: where to start at the desk.</param>
public sealed record HeldThing(string Family, string Thing, int Names, int WaitingStrings, int WaitingRecords, IReadOnlyList<HeldString> First);

/// <summary>A waiting string of a held thing.</summary>
public sealed record HeldString(long Id, string Raw, string Field, int Records);

/// <summary>A family to carry out.</summary>
public sealed record FamilyCarry(string Seed);

/// <summary>What carrying a family out did.</summary>
public sealed record FamilyCarried(string Seed, int Decided, int Moved, int Merged, string Said);

/// <summary>A family of names a desk card's name is in.</summary>
/// <param name="Key">What to open its page by.</param>
/// <param name="Label">Its words or phrases, as the Families page heads it.</param>
/// <param name="Names">How many names it has.</param>
/// <param name="Records">How many records they are in.</param>
/// <param name="Said">"kept" when a person has said which of its names are one thing, "left" when it was looked at and nothing said, null when not spoken of.</param>
/// <param name="By">Who spoke of it.</param>
/// <param name="Thing">Where it was kept: the thing this card's name was put in, if any.</param>
/// <param name="ThingNames">How many names were kept as that thing.</param>
public sealed record CardFamily(string Key, string Label, int Names, int Records, string? Said, string? By, string? Thing, int ThingNames);

/// <summary>What was kept of a family.</summary>
/// <param name="Seed">The family, to read it again.</param>
/// <param name="Said">What was kept, in a sentence for a person.</param>
public sealed record FamilyKept(string Seed, string Said);

/// <summary>A request that the helper be asked about a family. It spends money on the back end's key.</summary>
/// <param name="Seed">The family.</param>
/// <param name="With">The model to ask: one of the two the family's helper names. The first when left out.</param>
/// <param name="Check">True to have the other model check the standing answer.</param>
/// <param name="RenamedIsOne">What to tell it of a body that changed its name.</param>
public sealed record HelperRequest(string Seed, string? With = null, bool Check = false, bool RenamedIsOne = true);

/// <summary>Whether the helper is being asked about a family.</summary>
/// <param name="Asking">True while it is.</param>
/// <param name="Family">The family.</param>
/// <param name="Started">For a request to ask: true when this request started it, false when it was already being asked.</param>
public sealed record HelperState(bool Asking, string Family, bool Started);

/// <summary>The message the helper would be sent about a family.</summary>
/// <param name="Family">The family's key.</param>
/// <param name="Names">How many names.</param>
/// <param name="Records">In how many records.</param>
/// <param name="System">The instructions.</param>
/// <param name="User">The message.</param>
/// <param name="Schema">The shape the answer is to have, as JSON Schema.</param>
/// <param name="Checking">The model whose answer follows to be checked, where one does.</param>
public sealed record HelperPrompt(string Family, int Names, int Records, string System, string User, string Schema, string? Checking);

/// <summary>A kind of job the back end can do.</summary>
/// <param name="Kind">Its name, given when asking for a job.</param>
/// <param name="About">What it does.</param>
/// <param name="Nature">"reads" (the store is only read), "writes" (a project's part of the store is changed) or "loads" (an authority file: runs alone, the back end in maintenance).</param>
/// <param name="Role">The least role in the project a person needs to ask for it.</param>
/// <param name="NeedsProject">Whether it is a job of one project.</param>
/// <param name="Arguments">The arguments it takes.</param>
/// <param name="Steps">The steps it goes through, in order, as its lines name them.</param>
public sealed record JobKind(string Kind, string About, string Nature, string Role, bool NeedsProject, IReadOnlyList<JobKindArgument> Arguments, IReadOnlyList<string> Steps);

/// <summary>One argument of a kind of job.</summary>
/// <param name="Name">The argument's name in the request's <c>arguments</c>.</param>
/// <param name="Type">"string", "integer" or "boolean".</param>
/// <param name="Required">Whether a request without it is refused.</param>
/// <param name="About">What it is, and what is assumed when it is left out.</param>
public sealed record JobKindArgument(string Name, string Type, bool Required, string About);

/// <summary>A request for a job.</summary>
/// <param name="Kind">One of the back end's kinds (GET /v1/job-kinds).</param>
/// <param name="Project">The project it is of, for a kind that needs one.</param>
/// <param name="Arguments">The kind's arguments, an object of names and values.</param>
public sealed record JobRequest(string Kind, string? Project, JsonElement? Arguments);

/// <summary>A job: asked for, taken in turn, followed by its lines.</summary>
/// <param name="Id">The job's name, to follow it by.</param>
/// <param name="Kind">The kind of job it is.</param>
/// <param name="Project">The project it is of; null for a job of no one project.</param>
/// <param name="Arguments">What was asked, as the kind's arguments.</param>
/// <param name="AskedBy">The person it was asked for.</param>
/// <param name="Client">The client that asked on their behalf.</param>
/// <param name="State">"waiting", "running", "done", "failed", "stopped" (a person asked) or "interrupted" (the back end stopped while it ran).</param>
/// <param name="AskedAt">When it was asked for.</param>
/// <param name="StartedAt">When the runner took it; null while it waits.</param>
/// <param name="EndedAt">When it ended, however it ended; null until then.</param>
/// <param name="Step">The step it is in, or ended in.</param>
/// <param name="Lines">How many lines it has said so far (GET /v1/jobs/{id}/lines).</param>
/// <param name="Result">What it did, in a few figures, when done; its shape is the kind's.</param>
/// <param name="Error">Why it failed, stopped or was interrupted, in words for a person.</param>
/// <param name="StopAsked">A person has asked for it to stop and it has not yet.</param>
/// <param name="Progress">How far the step it is in has got, while it runs; null before it begins, after it ends, and when the step has reported nothing to count.</param>
/// <param name="Estimate">When it is expected to end, while it runs; null when nothing supports an estimate.</param>
/// <param name="StepTimes">Its steps as they went, each with when it began and how long it took. Given when one job is asked for; null in a list of jobs.</param>
public sealed record Job(string Id, string Kind, string? Project, JsonElement Arguments, string AskedBy, string? Client, string State,
    DateTimeOffset AskedAt, DateTimeOffset? StartedAt, DateTimeOffset? EndedAt, string? Step, int Lines, JsonElement? Result, string? Error, bool StopAsked,
    JobProgress? Progress = null, JobEstimate? Estimate = null, IReadOnlyList<JobStepTime>? StepTimes = null)
{
    /// <summary>Whether the job has ended, however it ended.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool Ended => State is "done" or "failed" or "stopped" or "interrupted";
}

/// <summary>How far the step a running job is in has got.</summary>
/// <param name="Step">The step.</param>
/// <param name="StepStartedAt">When the step began.</param>
/// <param name="StepNumber">Which of the kind's steps it is, counted from 1; null when the kind does not list it.</param>
/// <param name="StepCount">How many steps the kind has.</param>
/// <param name="Done">The step's latest count: how many done. Null when the step has reported none.</param>
/// <param name="Total">Of how many, where the step knows; null where it does not (a file read to its end).</param>
/// <param name="Unit">Of what ("records", "triples"), where the step says.</param>
/// <param name="PerSecond">How many a second, over the step so far.</param>
/// <param name="At">When that count was reported.</param>
public sealed record JobProgress(string? Step, DateTimeOffset? StepStartedAt, int? StepNumber, int StepCount, long? Done, long? Total, string? Unit, double? PerSecond, DateTimeOffset? At);

/// <summary>When a running job is expected to end. An estimate, not a promise: it is given only where something supports it.</summary>
/// <param name="End">When the whole job is expected to end; null when nothing says.</param>
/// <param name="StepEnd">When the step it is in is expected to end; null when nothing says.</param>
/// <param name="Basis">What it is based on: "rate" (how fast the step's count is rising towards its total), "history" (how long earlier jobs like it took) or "rate and history".</param>
/// <param name="TypicalSeconds">How long earlier jobs of the same kind, project and arguments took, on average; null when there are none.</param>
/// <param name="BasedOn">How many earlier jobs that is drawn from (the last three at most).</param>
public sealed record JobEstimate(DateTimeOffset? End, DateTimeOffset? StepEnd, string? Basis, int? TypicalSeconds, int BasedOn);

/// <summary>One step of a job as it went.</summary>
/// <param name="Step">The step.</param>
/// <param name="StartedAt">When it began.</param>
/// <param name="Seconds">How long it took; null for the step a running job is still in.</param>
public sealed record JobStepTime(string Step, DateTimeOffset StartedAt, double? Seconds);

/// <summary>One line a job said. Lines are numbered from 1 in the order said.</summary>
/// <param name="Number">The line's number: ask for the lines after the last number seen.</param>
/// <param name="At">When it was said.</param>
/// <param name="Step">The step's name, on the line that begins a step; null on every other line.</param>
/// <param name="Text">What was said.</param>
public sealed record JobLine(int Number, DateTimeOffset At, string? Step, string Text);

/// <summary>The API's one shape for an error (RFC 9457 problem details).</summary>
/// <param name="Type">An address that names the kind of problem, where there is one.</param>
/// <param name="Title">The problem in a few words.</param>
/// <param name="Status">The HTTP status, repeated.</param>
/// <param name="Detail">What is wrong, in words for a person, and what would put it right.</param>
/// <param name="Holder">Only when an identifier was refused because another entity of the project holds it: that entity.</param>
public sealed record Problem(string? Type, string? Title, int? Status, string? Detail, string? Holder = null);

// THE CHECKS: tests run over a project's own entities, each listing what it finds doubtful for a person to decide.

/// <summary>How much each check holds, as last counted (<c>CountedAt</c>), and the project's home place where its rules name one.</summary>
public sealed record ChecksSummary(DateTimeOffset CountedAt, string? HomePlace, IReadOnlyList<CheckCount> Checks);

/// <summary>One check: its word (the last part of its list's address), its title, how many rows wait, and counts of some of its parts by name.</summary>
public sealed record CheckCount(string Check, string Title, int Waiting, IReadOnlyDictionary<string, int> Parts);

/// <summary>The second check's list: entities that may be one thing.</summary>
public sealed record DuplicateList(IReadOnlyList<DuplicatePair> Items);

/// <summary>Two entities that may be one. <c>Part</c> sorts the pair by what the row itself shows: "probably-one", "to-look-at", "different-kinds" or "places-apart". <c>Linked</c>: their authority records say they are one; <c>SameLabel</c>: they bear one label.</summary>
public sealed record DuplicatePair(string Part, DuplicateSide A, DuplicateSide B, bool Linked, bool SameLabel);

/// <summary>One of a pair: the entity, how many records stand on it, and a line that tells it from the other where there is one.</summary>
public sealed record DuplicateSide(string Id, string? Label, string Class, int Records, string? About);

/// <summary>The first check's list: places an import aligned to a namesake.</summary>
public sealed record AwayPlaceList(string? HomePlace, IReadOnlyList<AwayPlace> Items);

/// <summary>
/// A place whose imported Wikidata item may be a namesake of the place meant. <c>Part</c>: "likely" (wrong), "look", "unknown" (the item is
/// not in the local index), "elsewhere" (a bare name on a place labelled as somewhere else) or "same-record" (the same place under another
/// record). <c>Label</c> is the entity's, <c>Name</c> the bare name the row is about; <c>Written</c> the strings on it as the records write
/// them. The item and the place compared with it (<c>HomeUri</c>, <c>HomeChain</c>: the places it is in, narrowest first) each carry how many
/// Wikipedia editions write about them; <c>HomeCounted</c> is false where that is not known for the place.
/// </summary>
public sealed record AwayPlace(string Part, string Id, string Label, string Name, string Status, int Strings, IReadOnlyList<string> Written, string? Reason, string Item, string? ItemSays, int ItemWrittenAbout,
    string HomeUri, string HomeChain, bool HomeCounted, int HomeWrittenAbout, string? HomeDoubt);

/// <summary>What there is to decide of one place of the first check: see the reference page for each part.</summary>
public sealed record PlaceDecision(string Id, string? Label, string? HomePlace, string? Pulled, PlaceItem Item, IReadOnlyList<PlaceAtHome> Homes, string? Agreeing, string? Meant, string? Preselect, string? Odd,
    PlaceRival? Rival, string? SuggestedLabel, IReadOnlyList<DecisionString> Strings, IReadOnlyList<PlaceEntity> Others, IReadOnlyList<PlaceEntity> Found, IReadOnlyList<IndexRecord> Records,
    IReadOnlyList<IdentifierOnPlace> Identifiers, PlaceSwap? Swap);

/// <summary>The import's Wikidata item: what it says it is, and where it is when known.</summary>
public sealed record PlaceItem(string Uri, string? Says, double? Lat, double? Long);

/// <summary>A place of the entity's name in the home place. <c>Holds</c>: the entity is this place by the gazetteer identifier it holds; <c>OnEntity</c>: this very identifier is on the entity; <c>Holder</c>: the project's other entity that has it.</summary>
public sealed record PlaceAtHome(string Uri, string Name, string Chain, string? Kind, bool Holds, bool OnEntity, EntityRef? Holder, double? Lat, double? Long, double? KmFromItem);

/// <summary>A better-known place of the same name elsewhere, which the bare label would be taken for.</summary>
public sealed record PlaceRival(string Uri, string? Says, int WrittenAbout);

/// <summary>A string on the entity being decided, in how many records, with some of them.</summary>
public sealed record DecisionString(long Id, string Text, string Field, int Records, IReadOnlyList<RecordSeen> Shown);

/// <summary>Another place entity of the project the strings might go to: where its identifiers come from, where it is in words, and how many strings stand on it.</summary>
public sealed record PlaceEntity(string Id, string? Label, string Status, IReadOnlyList<string> Sources, string? Placement, int Strings);

/// <summary>A record of an authority file found by name: where it is (<c>Chain</c>) or what it says of itself.</summary>
public sealed record IndexRecord(string Uri, string Source, string? Label, string? Type, string? Chain, string? Says);

/// <summary>An identifier on the entity being decided. <c>Imported</c>: an import or a link through another record gave it, so it probably describes the same wrong place.</summary>
public sealed record IdentifierOnPlace(string Uri, string Source, string Method, bool Imported);

/// <summary>Offered where the entity may be the right place with only its Wikidata item another record: Wikidata's places of the name, the most written-about first, and the gazetteer's.</summary>
public sealed record PlaceSwap(string? ItemSays, IReadOnlyList<SwapItem> Items, IReadOnlyList<GazetteerRecord> Gazetteer);

/// <summary>A Wikidata place of the name, with the gazetteer record it names, if any.</summary>
public sealed record SwapItem(string Uri, string? Label, string? Says, int WrittenAbout, string? Gazetteer);

/// <summary>A gazetteer's record: the places it is in, what kind of place it is and how much is written of it, where known; and where it is (<c>Lat</c>, <c>Long</c>), where the gazetteer gives coordinates.</summary>
public sealed record GazetteerRecord(string Uri, string? Label, string? Chain, string? Kind, int? WrittenAbout, double? Lat = null, double? Long = null);

/// <summary>
/// What a person decided of a place: the strings that go (the rest stay); where they go (<c>Place</c>: an identifier's address, or
/// "entity:" and the id of an entity of the project; or <c>Records</c>, records of the authority files that are all the one place);
/// the identifiers to take off the entity when every string goes (<c>Remove</c>); the entity's label for the strings that stay; and
/// an identifier to give it (<c>Give</c>).
/// </summary>
public sealed record PlaceDecided(string Id, IReadOnlyList<long>? Go = null, string? Place = null, IReadOnlyList<string>? Records = null, IReadOnlyList<string>? Remove = null, string? Label = null, string? Give = null);

/// <summary>What was done at a check, in a sentence for a person; the entity it was done to, where it is still there; and whether the row is still on its list.</summary>
public sealed record CheckDone(string Said, EntityRef? Entity, bool StillListed);

/// <summary>A place's Wikidata item replaced by the record chosen, with any gazetteer records ticked.</summary>
public sealed record ItemSwap(string Id, string Item, IReadOnlyList<string>? Gazetteer = null);

/// <summary>The third check's list: entities that are not names.</summary>
public sealed record NotNameList(IReadOnlyList<NotName> Items);

/// <summary>An entity every one of whose strings is no name. <c>Waiting</c>: how many of its strings wait at the desk. <c>Reason</c>: the one its strings suggest, "nothing-known" or "record-wants-fixing".</summary>
public sealed record NotName(string Id, string? Label, string Class, IReadOnlyList<TextOfString> Strings, int Records, int Waiting, string Reason);

/// <summary>A string, as written.</summary>
public sealed record TextOfString(long Id, string Text);

/// <summary>An entity's strings decided as not names, for the reason given: "nothing-known" or "record-wants-fixing".</summary>
public sealed record NotANameDecision(string Id, string Reason);

/// <summary>One thing a record says an entity is linked to: its name and address there, and the project's own entity for it where the project has one.</summary>
public sealed record PulledValue(string Label, string Uri, string? EntityId, string? EntityLabel);

/// <summary>One kind of statement, in words that read before its values ("born in"), and what is stated.</summary>
public sealed record PulledFact(string Kind, string Says, IReadOnlyList<PulledValue> Values);

/// <summary>What an entity's identifiers link to at one step, read from the store alone: the records read (<c>from</c>), the statements, and for a place its position, kind and the broader place. <c>credit</c> says whose the statements are.</summary>
public sealed record EntityPulled(IReadOnlyList<PulledValue> From, IReadOnlyList<PulledFact> Facts, double? Latitude, double? Longitude, string? PlaceKind, PulledValue? Within, string Credit);

/// <summary>One name a string decided as a list holds: the string's id and the name as written.</summary>
public sealed record CardNamed(long Id, string Raw);

/// <summary>The fifth check's list: people aligned to a namesake. <c>YearsBefore</c>: the fewest years a person is born before the first record that names them.</summary>
public sealed record NamesakeList(int YearsBefore, IReadOnlyList<Namesake> Items);

/// <summary>A person with an identifier born too late for <c>FirstYear</c>, the year of the first record that names them.</summary>
public sealed record Namesake(string Id, string? Label, int FirstYear, IReadOnlyList<TextOfString> Strings, IReadOnlyList<NamesakeId> Identifiers);

/// <summary>An identifier on such a person: the year its source says they were born, whether that is too late, and whether the check would keep it.</summary>
public sealed record NamesakeId(string Uri, string Source, string? Label, int? Born, bool TooLate, bool Kept);

/// <summary>The identifiers to keep on a person; the rest are removed.</summary>
public sealed record NamesakeMend(string Id, IReadOnlyList<string>? Keep = null);

/// <summary>The check "authors who had died before the book": the people that want a look, the likeliest to be wrong first, and those answered for the whole row, which can be put back. <c>rightInNine</c>: of nine rows, how many were right when the check was read on a large catalogue (eight): said on the page, so that no row is taken for an error.</summary>
public sealed record DeadList(IReadOnlyList<DeadPerson> Items, IReadOnlyList<DeadLeft> Left, int RightInNine);

/// <summary>A person answered for the whole row at that check: what was said, and whether it was "right" or "cannot tell".</summary>
public sealed record DeadLeft(string Id, string? Label, int Died, string Answer, string? Said);

/// <summary>
/// A person the rules stood a maker's string on who, a source says, had died before a record the string is in, where the
/// Library of Congress has another person of the name alive and adult at that record.
/// <c>diedBy</c>: The heading that states the death, and <c>diedSource</c> its source.
/// <c>records</c>: The first records that wait, earliest first; <c>waiting</c> counts them all.
/// <c>byRecord</c>: Some record of the person was decided alone before: "right" for every record is then recorded record by record too.
/// <c>order</c>: Why the row stands where it does: "role" (a title does not name the person, and the string gives a role a dead person seldom has), "unnamed" (a title does not name the person), "named" (every title names the person), "dated" (the string itself carries the year of death).
/// </summary>
public sealed record DeadPerson(string Id, string? Label, int Died, string? DiedBy, string? DiedSource, IReadOnlyList<DeadRecord> Records, int Waiting, IReadOnlyList<DeadNamesake> Namesakes, int NamesakesInAll, bool ByRecord, string Order);

/// <summary>A record later than the death: its key for an answer, the string, the record as a card gives it, its year, and which of the row's namesakes were alive and adult then (their URIs).</summary>
public sealed record DeadRecord(string Key, long String, string Text, CardSourceRecord Record, int Year, IReadOnlyList<string> AliveThen);

/// <summary>Another person of the name: the Library of Congress's record, the years it states, and the project's entity that holds it already, when one does.</summary>
public sealed record DeadNamesake(string Uri, string? Label, int Born, int? Died, string? HeldBy, string? HeldByLabel);

/// <summary>The other person of the name is the one meant, for the records named (or all but those excepted, or all that wait).</summary>
public sealed record DeadIs(string Id, string Person, IReadOnlyList<string>? Records = null, IReadOnlyList<string>? Except = null);

/// <summary>The list of places matched outside the home country. <c>HomePlace</c> is null, and the list empty, where the project's rules name no home place.
/// <c>Left</c>: the places a person said could not be told, off the list, each with what was said, until looked at again.</summary>
public sealed record AbroadList(string? HomePlace, IReadOnlyList<AbroadPlace> Items, IReadOnlyList<AbroadLeft>? Left = null);

/// <summary>A place of that check left as one that cannot be told: the entity, the place it is matched to and where that is, and the note that left it.</summary>
public sealed record AbroadLeft(string Id, string? Label, string? MatchedLabel, string MatchedIn, string? Said);

/// <summary>
/// A place the rules settled, on a name written with no qualifier, onto a gazetteer's record outside the home place (<c>Matched</c>,
/// <c>MatchedLabel</c>, and <c>MatchedIn</c>, the record's chain of wider places), with the entity's strings and the places of its
/// name at home, the most written about first. <c>Homes</c> holds three at most; <c>HomesInAll</c> says how many there are.
/// <c>Records</c> are the first twelve records its unqualified strings stand in that still want a look (decided by a rule, with no
/// decision of their own); <c>Waiting</c> says how many there are in all. <c>ByRecord</c>: a record of the place has been decided
/// alone already, so every further decision here is by record too.
/// </summary>
public sealed record AbroadPlace(string Id, string? Label, IReadOnlyList<AbroadString> Strings, string Matched, string? MatchedLabel, string MatchedIn, IReadOnlyList<AbroadHome> Homes, int HomesInAll,
    IReadOnlyList<AbroadRecord> Records, int Waiting, bool ByRecord);

/// <summary>A record a listed place's string stands in. <c>Key</c> names it in a decision; <c>String</c> and <c>Text</c> are the string; <c>Record</c> is the record as the desk card gives it.</summary>
public sealed record AbroadRecord(string Key, long String, string Text, CardSourceRecord Record);

/// <summary>A string of such a place: as written, the records it is in, and whether it is written with no qualifier.</summary>
public sealed record AbroadString(long Id, string Text, int Records, bool Bare);

/// <summary>A place of the name at home: the gazetteer's record, its chain of wider places, how many Wikipedias write about it (0 when unknown), and the project's entity that already holds it, if one does.</summary>
public sealed record AbroadHome(string Uri, string Label, string In, int WrittenAbout, string? HeldBy, string? HeldByLabel);

/// <summary>
/// The place at home that a listed place is: <c>Home</c> is the gazetteer's record, one of those the row offers. For the records
/// named in <c>Records</c> (each a record's <c>Key</c>), or for every record but those in <c>Except</c>; for all of them when neither is given.
/// </summary>
public sealed record AbroadMend(string Id, string Home, IReadOnlyList<string>? Records = null, IReadOnlyList<string>? Except = null);

/// <summary>The place abroad is the one meant, for the records named in <c>Records</c>, or for every record but those in <c>Except</c>; for all of them when neither is given.</summary>
public sealed record AbroadRight(string Id, string? Why = null, IReadOnlyList<string>? Records = null, IReadOnlyList<string>? Except = null);

/// <summary>The seventh check's list: identifiers joined to a person by a name alone, which the rules as they now stand would not join.</summary>
public sealed record JoinedList(IReadOnlyList<JoinedIdentifier> Items);

/// <summary>
/// An identifier on a person (<c>Id</c>, <c>Label</c>) that was joined to another source's dated record because it was its own
/// source's one record of the name: the string it was joined for (<c>String</c>, <c>Text</c>), the identifier (<c>Uri</c>,
/// <c>Source</c>, <c>UriLabel</c>) with what its record says of the person (<c>Says</c>), why the rules would not join it now
/// (<c>Why</c>), and the dated record it was joined to.
/// </summary>
public sealed record JoinedIdentifier(string Id, string? Label, long String, string Text, string Uri, string Source, string? UriLabel, string? Says, string Why,
    string? DatedUri, string? DatedSource, string? DatedLabel, string? DatedSays);

/// <summary>One string of an entity.</summary>
public sealed record StringOfEntity(string Id, long String);

/// <summary>The entity is right as it is, and why.</summary>
public sealed record RightAsItIs(string Id, string? Why = null);

/// <summary>The sixth check's list: strings whose book another record of the name cites. <c>Total</c> is how many strings there are in all.</summary>
public sealed record CitedList(int Total, IReadOnlyList<CitedString> Items);

/// <summary>What the rule for the one a work's record names has decided and still stands: for a person to read, and to take back where it is wrong.</summary>
/// <param name="Total">How many names.</param>
/// <param name="Records">How many records between them.</param>
/// <param name="Items">The names, the latest decided first.</param>
/// <param name="Alone">How many of the names rest on the library's word alone: the heading's own sources cite none of the titles.</param>
/// <param name="ByPerson">How many of the names a person decided, not the rule.</param>
/// <param name="Asked">How many of the names listed a helper has been asked about.</param>
/// <param name="DoesNotFit">Of those, how many it said do not fit: they are listed first.</param>
/// <param name="OnlyAlone">True when the list was asked for with <c>alone</c>: only those names are in it and in <c>Total</c>.</param>
public sealed record WorkDecidedList(int Total, int Records, IReadOnlyList<WorkDecidedString> Items, int Alone = 0, int ByPerson = 0, bool OnlyAlone = false, int Asked = 0, int DoesNotFit = 0);

/// <summary>A name the rule decided, whole or for some of its records.</summary>
/// <param name="String">The string's number.</param>
/// <param name="Text">It, as written.</param>
/// <param name="Field">Its field, as named for a person.</param>
/// <param name="Entity">The entity it was decided onto.</param>
/// <param name="EntityLabel">That entity's label.</param>
/// <param name="Heading">The address of the heading the work's record names.</param>
/// <param name="HeadingLabel">The heading.</param>
/// <param name="Condition">"cited": the heading's own sources cite a title of the name's records; "dated": the heading is dated and the person was of age; "alone" (a person's decision): the heading's sources cite none of the titles.</param>
/// <param name="Whole">The name itself was decided: every record of it; false where only some records were.</param>
/// <param name="Records">How many records the rule decided.</param>
/// <param name="Titles">Their titles, three at most.</param>
/// <param name="At">When.</param>
/// <param name="By">Who decided it at the desk; null where the rule did.</param>
/// <param name="Fit">What a helper said of whether the work fits the heading, where one was asked and the row has not changed since.</param>
public sealed record WorkDecidedString(long String, string Text, string Field, string? Entity, string? EntityLabel, string? Heading, string? HeadingLabel, string? Condition, bool Whole, int Records, IReadOnlyList<string> Titles, DateTimeOffset At, string? By = null, WorkFit? Fit = null);

/// <summary>What a helper said of whether the work fits the heading a name was joined to. A flag for a person to read: it decides and changes nothing.</summary>
/// <param name="Fit">"fits", "does not fit" or "cannot tell".</param>
/// <param name="Why">Its reason, a sentence or two.</param>
/// <param name="Confidence">"high", "medium" or "low", in its own estimation.</param>
/// <param name="Model">What answered, as the file of answers named it.</param>
/// <param name="By">Who sent the answer in.</param>
/// <param name="At">When.</param>
public sealed record WorkFit(string Fit, string Why, string Confidence, string Model, string? By, DateTimeOffset At);

/// <summary>
/// A string decided as one record of a name (<c>Entity</c>), with the records of that name whose source cites a book the string is in.
/// <c>EntityHasSource</c> false: the entity has no record of that source, and may be the person, lacking only the record.
/// <c>Linked</c>: one of its identifiers and the citing record are linked in their sources, so they are the same person.
/// </summary>
public sealed record CitedString(long String, string Text, string Title, int Records, string Entity, string? EntityLabel, bool EntityHasSource, bool Linked, IReadOnlyList<CitingRecord> Cites);

/// <summary>A record whose source cites the string's book, and the citation.</summary>
public sealed record CitingRecord(string Uri, string? Label, string Citation);

/// <summary>Strings to decide as the record that cites their book.</summary>
public sealed record CitedMoves(IReadOnlyList<CitedMove> Moves);

/// <summary>A string and the record it is to be decided as.</summary>
public sealed record CitedMove(long String, string Uri);

/// <summary>A string, by its id.</summary>
public sealed record StringNamed(long String);

/// <summary>
/// More to go on about a card's candidates (2026-12-19): what the store already holds and no card showed, and what was asked of
/// the candidates' own sources and of Wikipedia when a person asked for more. <c>CouldAsk</c>: how many candidates have something outside still to ask; <c>Asked</c>: how
/// many were asked by this call.
/// </summary>
public sealed record DeskMore(IReadOnlyList<DeskMoreCandidate> Candidates, int CouldAsk, int Asked, string? Said = null);

/// <summary>
/// One candidate: the Wikidata item that gives its identifier and what that item says in a line; the opening of an encyclopedia
/// article where one has been asked for and kept; what else in the project already stands on this record; and, once its own source
/// has been asked, what that says of the person (<c>Facts</c>: occupation, place, fuller name) and the works it lists under the
/// heading (<c>Works</c>; <c>WorksAsked</c> and none: it lists none).
/// </summary>
public sealed record DeskMoreCandidate(string Uri, string? Wikidata, string? WikidataSays, string? Extract, string? ExtractFrom, string? ExtractUrl, int OtherRecords, IReadOnlyList<DeskMoreTitle> Titles,
    IReadOnlyList<string>? Facts = null, IReadOnlyList<string>? Works = null, bool WorksAsked = false);

public sealed record DeskMoreTitle(string Title, string? Date);

/// <summary>The fourth check's list: places that say too little.</summary>
public sealed record ThinPlaceList(string? HomePlace, IReadOnlyList<ThinPlaceFound> Items);

/// <summary>
/// A place with no gazetteer's or Wikidata's identifier, whose name the gazetteer has. <c>Part</c>: "one" (one record to give), "doubt" (one,
/// in another place than the entity's label says), "held" (the record is on another entity, <c>Holder</c>) or "several" (<c>Choices</c>:
/// the likeliest four of the <c>Named</c> records of the name, <c>AtHome</c> of them in the home place). <c>Name</c> is the entity's name
/// without its qualifier; <c>Search</c> is what to search the indexes by: the name and, where the entity's label says where the place
/// is, that, an abbreviation written out ("Cambridge Massachusetts" for "Cambridge, Mass"). <c>AsSaid</c>: how many of the records of
/// the name are where the label says, which come first among <c>Choices</c>. <c>JoinedBy</c>: where the record offered was one of several
/// of the name and is the offer because a Wikidata item (<c>JoinedThrough</c>) names both it and an identifier the entity already holds,
/// that identifier, and <c>JoinedBySource</c> its source ("loc"); null otherwise.
/// </summary>
public sealed record ThinPlaceFound(string Part, string Id, string? Label, string Name, int Strings, IReadOnlyList<string> Sources, GazetteerRecord? Offer, EntityRef? Holder, int Named, int AtHome, IReadOnlyList<GazetteerRecord> Choices,
    string? Search = null, int AsSaid = 0, string? JoinedBy = null, string? JoinedBySource = null, string? JoinedThrough = null);

/// <summary>Records to add to entities' identifiers.</summary>
public sealed record RecordsToGive(IReadOnlyList<RecordForEntity> Give);

/// <summary>An entity and a record to give it.</summary>
public sealed record RecordForEntity(string Id, string Uri);

// THE OTHER LISTS: what the desk set aside, variants, what was decided by hand, the findings for the cataloguers.

/// <summary>What the desk could not decide as it stood, by the way out a reviewer took. <c>Skipped</c> is the latest hundred of <c>SkippedTotal</c>.</summary>
public sealed record SetAside(IReadOnlyList<SetAsideString> Mixed, IReadOnlyList<SetAsideString> Questions, IReadOnlyList<SetAsideString> Skipped, int SkippedTotal, IReadOnlyList<ReportedEntity> Reported);

/// <summary>A string set aside: still undecided. <c>Said</c> is what the reviewer said of it, <c>By</c> who, <c>At</c> when it was set aside.</summary>
public sealed record SetAsideString(long Id, string Text, string Context, string Field, int Records, string? Said, string? By, DateTimeOffset At);

/// <summary>An entity a reviewer, at a card, saw to be wrong, and what they said.</summary>
public sealed record ReportedEntity(EntityRef Entity, string Report);

/// <summary>The strings that contain a word (<c>Word</c>, the most distinctive of what was asked), by the entity each stands on now; <c>Limit</c> is the most strings given.</summary>
public sealed record Variants(string Word, int Limit, IReadOnlyList<VariantsOfEntity> Groups);

/// <summary>The strings on one entity, with its identifiers; no entity for the undecided.</summary>
public sealed record VariantsOfEntity(EntityRef? Entity, IReadOnlyList<EntityIdentifier> Identifiers, IReadOnlyList<VariantString> Strings);

/// <summary>A string: how often it was collected, and how it was decided, where it was.</summary>
public sealed record VariantString(long Id, string Text, string Context, string Field, int Occurrences, string? Method);

/// <summary>
/// Strings said to be one thing: decided onto an existing entity (<c>Entity</c>) or a new local authority called <c>NewLabel</c>, with
/// the identifiers named attached. <c>AnyField</c>: the spellings always mean this in any field of the project, not only in the fields
/// these strings came from.
/// </summary>
public sealed record Cluster(IReadOnlyList<long> Strings, string? Entity = null, string? NewLabel = null, IReadOnlyList<string>? Identifiers = null, string? Note = null, bool AnyField = false);

/// <summary>
/// Decisions made at the desk, the earliest first, each beside what the rules alone would do now. <c>By</c> is the reviewer they are of,
/// or null for everyone's; <c>Total</c> how many there are, <c>Skip</c> how many come before these, <c>Read</c> how many were read for
/// this answer and <c>Agreeing</c> how many of those the rules agree with (left out of <c>Items</c> when only the differing were asked for).
/// </summary>
public sealed record ByHand(IReadOnlyList<DeskReviewer> Reviewers, string? By, int Total, int Skip, int Read, int Agreeing, IReadOnlyList<HandDecided> Items);

/// <summary>Someone who has decided strings at the desk: how many, and between when.</summary>
public sealed record DeskReviewer(string Login, int Count, DateTimeOffset First, DateTimeOffset Last);

/// <summary>
/// A decision by hand. <c>Chosen</c>: "entity" (with <c>Entity</c> and its <c>Identifiers</c>), "not-a-name" or "by-record".
/// <c>Agrees</c>: the rules alone choose the same. <c>Mark</c> and <c>Says</c> put what the rules would do in a sign (= ≠ ? · !) and a
/// sentence; <c>RulesUri</c> is the record they would choose, where the sentence names one of an authority file.
/// </summary>
public sealed record HandDecided(StringRef String, int Records, DateTimeOffset At, string? Who, string Chosen, EntityRef? Entity, IReadOnlyList<EntityIdentifier> Identifiers, bool Agrees, string Mark, string Says, string? RulesUri, string? RulesSource);

/// <summary>The cataloguers' list: the rows of the status shown, how many there are of each status, and the names whose hyphen the export lost.</summary>
public sealed record Findings(string Showing, IReadOnlyDictionary<string, int> Counts, IReadOnlyList<FindingRow> Items, IReadOnlyList<JoinedName> JoinedNames);

/// <summary>One thing one source record could say better: the record (with its system's name and its address, where the project's rules give one), the field and its value, what is wrong, who raised it, and its status ("open", "sent", "mended", "declined").</summary>
public sealed record FindingRow(long Id, string System, string SystemName, string Record, string? RecordUrl, string? Title, string? Date, string? Field, string FieldName, string? Value, string Kind, string? Suggestion, string? Why, long? String,
    string? RaisedBy, DateTimeOffset RaisedAt, string Status, string? StatusBy, DateTimeOffset? StatusAt, string? Note);

/// <summary>A name said at the desk to be one name, its hyphen lost in the export.</summary>
public sealed record JoinedName(string Written, string? Reviewer, DateTimeOffset AddedAt);

/// <summary>A finding marked: "mended", "declined" or "open".</summary>
public sealed record FindingStatus(long Id, string Status, string? Note = null);

/// <summary>The findings that were open, now marked sent.</summary>
public sealed record FindingsSent(IReadOnlyList<FindingRow> Items);

/// <summary>A joined name to take back.</summary>
public sealed record NameToUnjoin(string Name);

// THE DESK: what a person does with one string, and what comes of it.

/// <summary>
/// What is said with an act at the desk; each act reads the fields it needs and no others (the reference lists them by act).
/// <c>Target</c>: a record's address or an entity's id. <c>Entity</c>: an entity's id. <c>Targets</c>: records and entities that are
/// one thing. <c>Always</c>: the act is to stand as a rule of the project (an override for every string so written; with
/// "not-a-name", the form joins the project's list of strings that are not names). <c>Records</c>: record selectors as the card gives them ("rec|system|record", "by|field|value"), to decide only those
/// records. <c>Also</c>: other waiting strings that are the same thing written another way. <c>Decision</c>: a record decision's id.
/// </summary>
public sealed record DeskAct(string? Target = null, string? Entity = null, IReadOnlyList<string>? Targets = null, IReadOnlyList<string>? Records = null, IReadOnlyList<long>? Also = null, string? Note = null,
    string? Survivor = null, bool Confirmed = false, bool Always = false, string? Class = null, string? Label = null, string? Url = null, string? Reason = null, string? Kind = null, string? ShouldRead = null,
    string? Name = null, bool Mixed = false, string? Text = null, IReadOnlyList<RecordPick>? Picks = null, string? Local = null, IReadOnlyList<string>? Uris = null, long? Decision = null, string? List = null, string? Context = null);

/// <summary>One record given its own: the record's selector, and what it names (an entity's id, a record's address, or "@local").</summary>
public sealed record RecordPick(string Record, string Target);

/// <summary>
/// What an act at the desk did. <c>Said</c>: in words. <c>Entity</c>: the entity it made or chose. Where the desk goes next:
/// <c>Open</c>, a string's card (this one again, or the next of its name); or <c>After</c>, on down the list after that string; or
/// neither, the list from its front. <c>Just</c>: the entity just decided, when <c>Open</c> is another string of the name, and
/// <c>Near</c> when that string was only a spelling among the candidates. <c>Settled</c>: strings of the name the rules then decided.
/// <c>OfTheName</c>: what of the name still waits. <c>ToConfirm</c>: nothing was done; these targets would merge entities of the
/// project, and are to be sent again confirmed.
/// </summary>
public sealed record DeskDone(string Said, EntityRef? Entity, long? Open, long? After, string? Just = null, bool Near = false, IReadOnlyList<StringRef>? Settled = null, NameLeft? OfTheName = null, IReadOnlyList<string>? ToConfirm = null);

/// <summary>The name just decided, the waiting strings of it (twelve at most) and how many more there are.</summary>
public sealed record NameLeft(string Name, IReadOnlyList<WaitingOfName> Waiting, int More);

/// <summary>A string still waiting: under the name itself (the desk goes there next), or carrying the name within it.</summary>
public sealed record WaitingOfName(long Id, string Text, string Field, bool Under);

// THE DESK'S CARD: one string as the review desk shows it.

/// <summary>Words the desk's acts use.</summary>
public static class DeskWords
{
    /// <summary>Not a name: the cataloguer's way of saying nothing is known.</summary>
    public const string NothingKnown = "nothing-known";
    /// <summary>Not a name: the record wants fixing.</summary>
    public const string RecordWantsFixing = "record-wants-fixing";
    /// <summary>In <see cref="RecordPick"/>: none of the choices, kept as a new local authority.</summary>
    public const string LocalChoice = "@local";
    /// <summary>Not a name: a cataloguer's convention that names nobody ("printed for the author").</summary>
    public const string Convention = "convention";
}

/// <summary>
/// The software's short names for how a string was decided ("minted", "vote", "exact-name"), and for the steps of a build, in
/// plain words. The short name stays on the page beside the words, for whoever supports the project; the words are for whoever
/// reads it (a usability run, 2026-12-23: the names were on five pages and explained on none). The guide's section 2 has the table.
/// </summary>
public static class PlainWords
{
    /// <summary>Where the guide explains the words.</summary>
    public const string GuideAnchor = "/help#2-the-words";

    /// <summary>How a string was decided, in a few plain words; the method itself where it has none.</summary>
    public static string Method(string? method) => method switch
    {
        null or "" => "not decided",
        "queued" => "waiting for a person: something was found, nothing good enough",
        "minted" => "nothing was found: kept as the project's own for now, not looked at",
        "human" => "decided by a person",
        "llm-proposed-then-human" => "decided by a person, from a helper's suggestion",
        "override" => "a rule of the project: this spelling always means this",
        "vote" => "two or more sources agreed",
        "single" => "one source, borne out by the string's own dates or place",
        "exact-single" => "one source's exact name, the only candidate, no dates to check",
        "exact-name" => "the name of an entity already in the project",
        "exact-uri" => "the record's own identifier",
        "cited" => "the one whose source cites a record it stands in",
        "asserted" => "an identifier the source's cataloguers wrote on the record",
        "work" => "the one a library's record of the book names",
        "publisher-place" => "the only body of the name, in the place its records were published",
        "publisher-body" => "the only body of the name, a firm, ahead of people of the name",
        "list" => "it names several things, each decided for itself",
        "composite" => "a compound heading, made from its parts",
        "not-a-name" => "not a name: no entity stands for it",
        "by-record" => "decided record by record: it means different things in them",
        "house" => "a house of several branches: the record's place says which",
        "through-wikidata" => "an identifier reached through its Wikidata item",
        "imported" => "carried over from the earlier system",
        _ => method,
    };

    /// <summary>The method with its words: "vote (two or more sources agreed)".</summary>
    public static string MethodWithWords(string? method) => Method(method) is var words && string.IsNullOrEmpty(method) || words == method ? words : $"{method} ({words})";

    /// <summary>A step of a job, in plain words; the step's own name where it has none.</summary>
    public static string Step(string? step) => step switch
    {
        "collect" => "gathering the names from the records",
        "output-profile" => "drafting how the records will be written out",
        "families" => "reading what has been said of the families of names",
        "reconcile" => "matching the names against the authority files",
        "house-rules" => "applying the project's rules for houses of several branches",
        "families-divide" => "dividing the families kept apart",
        "families-join" or "families-join-again" => "bringing together the families kept as one",
        "families-check" => "checking the families",
        "work-records" => "reading what libraries' records of the books name",
        "collect-again" => "gathering the records again",
        "find-cited" => "finding the names whose sources cite the records",
        "counts" => "counting",
        _ => step ?? "starting",
    };
}

/// <summary>
/// The years of a life as a heading writes them, read ONE way wherever the desk shows a candidate beside a record's date:
/// "1843-1932" is a birth and a death, "1711-" a birth, "-1892" and "d. 1892" a DEATH (it was read as a birth, and a man who
/// died in 1892 was said to be "born 1892; too young": a usability run, 2026-12-23), and years of activity ("active 1613-1638",
/// "fl. 1809", "18th century") are neither. For what a person reads; the rules read dates their own way.
/// </summary>
public static class HeadingYears
{
    private static readonly System.Text.RegularExpressions.Regex Active = new(@"\b(active|fl\.|flourished|century|cent\.)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    private static readonly System.Text.RegularExpressions.Regex Both = new(@"(?<!\d)(1[0-9]{3}|20[0-2][0-9])\??\s*[-\u2013]\s*(?:approximately |ca\.? ?|c\. ?)?(1[0-9]{3}|20[0-2][0-9])(?!\d)");
    private static readonly System.Text.RegularExpressions.Regex DeathOnly = new(@"(?:(?:^|[,(\[\s])\s*[-\u2013]\s*(?:approximately |ca\.? ?|c\. ?)?|\b(?:d\.|died)\s*)(1[0-9]{3}|20[0-2][0-9])(?!\d)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    private static readonly System.Text.RegularExpressions.Regex BirthOnly = new(@"(?:(?<!\d)(1[0-9]{3}|20[0-2][0-9])\??\s*[-\u2013]\s*(?!\d|approximately|ca|c\.)|\b(?:b\.|born)\s*(1[0-9]{3}|20[0-2][0-9])(?!\d))", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    /// <summary>The birth and the death a heading states, each null where it states none; both null for years of activity.</summary>
    public static (int? Born, int? Died) Read(string? heading)
    {
        if (string.IsNullOrWhiteSpace(heading) || Active.IsMatch(heading)) return (null, null);
        static int N(string s) => int.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
        if (Both.Match(heading) is { Success: true } both && N(both.Groups[2].Value) >= N(both.Groups[1].Value)) return (N(both.Groups[1].Value), N(both.Groups[2].Value));
        if (BirthOnly.Match(heading) is { Success: true } born) return (N(born.Groups[1].Success ? born.Groups[1].Value : born.Groups[2].Value), null);
        if (DeathOnly.Match(heading) is { Success: true } died) return (null, N(died.Groups[1].Value));
        return (null, null);
    }

    /// <summary>What the card says where a person's years fit only some of a string's records: the way to decide by record. A page marks a sentence that holds it.</summary>
    public const string ByRecord = "tick only this person's records before pressing, or give each record its own";

    /// <summary>
    /// What a person of these years was to records of the years given, in words, and whether they could have made them: true where
    /// alive and of age (fifteen) for every one, false for none, null where the years do not say or say it of some only. The
    /// sentence gives the person's AGE where the birth is known, not "of age" (a usability run, 2026-12-23, twice: a woman born in
    /// 1836 was "alive and of age" at records of 1852 and 1885 and was accepted for both; she was 16 at the first), and where
    /// she was under eighteen at a record, dead before one, or the records are thirty years or more apart, it says so and points to
    /// deciding by record (<see cref="ByRecord"/>). A warning beside the button; nothing is ruled out by it.
    /// </summary>
    public static (string Says, bool? Could)? At(int? born, int? died, int first, int last, int ofAge = 15)
    {
        if (born is null && died is null) return null;
        var span = first == last ? $"the record of {first}" : $"the records of {first} to {last}";
        var several = first != last;
        var split = several ? $": if the records are not all this person's, {ByRecord}" : "";
        if (died is { } d && d < first) return ($"died {d}, before {span}", false);
        if (born is { } b && b > last - ofAge) return (b > last ? $"born {b}, after {span}" : $"born {b}, a child at {span}", false);
        if (died is { } d2 && d2 < last) return ($"died {d2}: alive for the earlier of {span}, not the later{split}", null);
        if (born is { } b2 && b2 > first - ofAge) return ($"born {b2}: {Math.Max(0, first - b2)} at the record of {first}, of age for the later of {span}, not the earlier{split}", null);
        if (born is { } b3 && died is null && last > b3 + 95) return ($"born {b3}, and no death given: {span} would be late in a long life", null);
        if (born is null) return ($"died {died}, after {span}; no birth given", null);
        var from = first - born.Value;
        var aged = several ? $"aged {from} to {last - born.Value}" : $"aged {from}";
        // young for a book: said, and the person is no longer among "those who could have" for the order
        if (from < 18) return ($"born {born}: {from} at the record of {first}{(several ? $", {last - born.Value} at that of {last}" : "")}. Young for it{(several ? split : ", or another person of the name")}", null);
        if (last - first >= 30) return ($"alive at {span}, {aged}. The records are {last - first} years apart{split}", true);
        return ($"alive at {span}, {aged}", true);
    }
}

/// <summary>
/// A card of the review desk. <c>Item</c> is the string with its evidence, or null when nothing waits in the list asked for; the
/// rest is what the desk knows that bears on deciding it, each named for what it is (the reference says what each is for).
/// </summary>
public sealed record DeskCard
{
    /// <summary>The list the card is of: "queued", "minted" or "human".</summary>
    public string Method { get; init; } = "queued";
    /// <summary>How many strings of the list each field has.</summary>
    public IReadOnlyList<QueueCount> Queue { get; init; } = [];
    /// <summary>Something to say with the card: the list has begun again.</summary>
    public string? Said { get; init; }
    public CardItem? Item { get; init; }
    /// <summary>The source records the string is in, grouped by what another field says.</summary>
    public CardRecords? Records { get; init; }
    /// <summary>The project's fields, by their own names: the plain name of each and what it is.</summary>
    public IReadOnlyDictionary<string, FieldSaid> Fields { get; init; } = new Dictionary<string, FieldSaid>();
    public string? HomePlace { get; init; }
    /// <summary>The score at which a rule may accept.</summary>
    public double AcceptScore { get; init; }
    /// <summary>The address the project's own entities begin with.</summary>
    public string IdentifierBase { get; init; } = "";
    /// <summary>The kinds of fault a record may be logged for.</summary>
    public IReadOnlyList<string> DeskKinds { get; init; } = [];
    /// <summary>What an AI helper said of the string's name when its family was asked about.</summary>
    public IReadOnlyList<CardHelperSaid> HelperSaid { get; init; } = [];
    /// <summary>The checks whose lists the string's entity is on.</summary>
    public IReadOnlyList<OnCheck> OnChecks { get; init; } = [];
    /// <summary>Longer forms of the string, in its field, that the project has already decided.</summary>
    public IReadOnlyList<CardLongerForm> LongerForms { get; init; } = [];
    /// <summary>For a publisher: bodies the indexes hold under a fuller name, not among the candidates. A guess by name.</summary>
    public IReadOnlyList<CardRecord> FullerNames { get; init; } = [];
    /// <summary>Most of the string's records are sale catalogues.</summary>
    public bool SaleCatalogues { get; init; }
    /// <summary>In a field that names who made the record: the candidates whose life ended long before the string's first record, and those alive at its records' dates.</summary>
    public IReadOnlyList<string> LongDead { get; init; } = [];
    public IReadOnlyList<string> AliveAtRecords { get; init; } = [];
    /// <summary>A caution, by candidate (its address): its heading names a country and most of the string's records whose place of publication is known were published in another. Said, not ruled.</summary>
    public IReadOnlyDictionary<string, string> PublishedElsewhere { get; init; } = new Dictionary<string, string>();
    /// <summary>The families of names this string's name is in, from the Families page; null where they were not yet counted when the card was made.</summary>
    public IReadOnlyList<CardFamily>? Families { get; init; }
    /// <summary>ULAN's auction houses of the surname, not among the candidates.</summary>
    public IReadOnlyList<CardRecord> AuctionHouses { get; init; } = [];
    /// <summary>By a record's address: what of the project already stands on it.</summary>
    public IReadOnlyDictionary<string, CardStanding> StandingOn { get; init; } = new Dictionary<string, CardStanding>();
    /// <summary>By a candidate's address: the project entity that candidate is, or that holds its record now.</summary>
    public IReadOnlyDictionary<string, EntityNameRef> CandidateEntity { get; init; } = new Dictionary<string, EntityNameRef>();
    /// <summary>Names the project uses that are one letter from the string's.</summary>
    public IReadOnlyList<CardNear> NearSpellings { get; init; } = [];
    /// <summary>Waiting strings that may be this one written another way.</summary>
    public IReadOnlyList<StringRef> Mates { get; init; } = [];
    /// <summary>For a part of a compound heading: the names it would make were the mark a hyphen.</summary>
    public IReadOnlyList<CardJoin> HyphenJoins { get; init; } = [];
    /// <summary>In a field that can name several: the names this string would be cut into, offered to a person to correct (the string alone when nothing suggests a cut). Null where the act "members" does not apply.</summary>
    public IReadOnlyList<string>? Members { get; init; }
    /// <summary>For a string decided as a list: the names it holds, each a string of its own.</summary>
    public IReadOnlyList<CardNamed> MembersNow { get; init; } = [];
    /// <summary>What has been logged for the cataloguers from this string.</summary>
    public IReadOnlyList<CardLogged> Logged { get; init; } = [];
    /// <summary>The decisions single records of the string have.</summary>
    public IReadOnlyList<CardRecordDecision> RecordDecisions { get; init; } = [];
    /// <summary>The entity asked about with <c>just</c>, when the card may be offered it.</summary>
    public EntityNameRef? Just { get; init; }
    /// <summary>What was searched for: as asked, or the string's name when the card had no candidate (<c>Searched</c>).</summary>
    public string? Q { get; init; }
    public bool Searched { get; init; }
    public string? Kind { get; init; }
    /// <summary>Set when the search was a record's address: the address as the store keeps it, and whether the store has the record.</summary>
    public string? PastedUri { get; init; }
    public bool PastedKnown { get; init; }
    public IReadOnlyList<CardMatch> EntityMatches { get; init; } = [];
    public IReadOnlyList<CardRecord> IndexMatches { get; init; } = [];
    /// <summary>Set when nothing matched all the words and the results are those of the name alone.</summary>
    public string? NearName { get; init; }
    /// <summary>Whether the string's field names who made or issued the record (an author, a publisher), by the project's rules: only there does a candidate's life against the records' dates say anything. A subject may have died centuries before the book about them.</summary>
    public bool FieldNamesMakers { get; init; }
    /// <summary>Where the search read a surname with initials ("Bryce, D."): the surname and the initials, whose people of that surname and a forename so beginning are among what was found.</summary>
    public string? ByInitials { get; init; }
    /// <summary>What accepting the <c>targets</c> asked about together would do; or why it cannot be done (<c>PlanRefused</c>).</summary>
    public CardPlan? Plan { get; init; }
    public string? PlanRefused { get; init; }
    /// <summary>For giving each record its own: what a record may be given to, and the records.</summary>
    public IReadOnlyList<CardShareChoice> ShareChoices { get; init; } = [];
    public IReadOnlyList<CardShareRecord> ShareRecords { get; init; } = [];
    /// <summary>Set when the dates or the sources say the string may name two people.</summary>
    public string? TwoPeople { get; init; }
    /// <summary>By a candidate record's address: the title of a record of this string that the record's own source cites.</summary>
    public IReadOnlyDictionary<string, string> NamesRecord { get; init; } = new Dictionary<string, string>();
    /// <summary>How many candidate records were fetched from their sources on opening the card.</summary>
    public int AutoFetched { get; init; }
    /// <summary>What a source's record of the work says of who made the string's records; and how many of its records have been asked about, of how many.</summary>
    public IReadOnlyList<CardWorkSays> WorksSay { get; init; } = [];
    public int WorksAsked { get; init; }
    public int WorksRecords { get; init; }
    /// <summary>By an identifier's address: what its record says it is, or which record on the card gives it.</summary>
    public IReadOnlyDictionary<string, string> Held { get; init; } = new Dictionary<string, string>();
    /// <summary>The kinds a local authority may be, the field's usual kinds first; and the kind the string's entity is now.</summary>
    public IReadOnlyList<CardKind> LocalKinds { get; init; } = [];
    public string? LocalIsNow { get; init; }
    /// <summary>The reason the string itself suggests for its not being a name, if it looks like none.</summary>
    public string? NotANameLooksLike { get; init; }
    /// <summary>
    /// Other lists of the desk than the three methods, each a value for <c>method</c> and each of strings that wait. Of kind "name":
    /// the string's name is that of exactly one entity of the project with an identifier, in parts by how sure the name is. Of kind
    /// "works": a source's record of one of the string's works names someone who may be its person, in parts by where that one
    /// stands on the card. <c>Count</c> is how many strings the list held when last worked out, null when its kind has not been
    /// worked out yet (opening one does it). <see cref="KnownDiffer"/>: strings left out of the "name" lists because their dates
    /// disagree with the entity's.
    /// </summary>
    public IReadOnlyList<DeskList> Lists { get; init; } = [];
    /// <summary>How the card is laid out: the order of its candidates, the one a decided card was decided as, and the map. Null when there is no string.</summary>
    public CardLayout? Layout { get; init; }
    /// <summary>For a waiting card: whether an AI helper may be asked about it, and what one last said. Null on any other card.</summary>
    public CardHelp? Help { get; init; }
    public int? KnownDiffer { get; init; }
    /// <summary>For an open list: how many strings people have decided from it, and (for a list of what a work's record names) how many of those went to someone the work's record names. Counted since 2026-12-12, when the desk began to keep the list a decision was made from.</summary>
    public ListTally? Tally { get; init; }
    /// <summary>For a waiting string: why the rules left it for a person, in a sentence that follows "Why it waits for a person:". Null for a string that does not wait, or that today's rules would decide.</summary>
    public string? WhyItWaits { get; init; }
    /// <summary>How long each stage of building this card took in the back end, in order, in milliseconds: a measure to read, nothing to act on.</summary>
    public IReadOnlyList<CardTiming>? Timings { get; init; }
    /// <summary>What the rules say of every live candidate alike, said once for the card so that each candidate need not repeat it. Empty when there are fewer than three, or nothing is common.</summary>
    public IReadOnlyList<string> SaidOfAll { get; init; } = [];
}

public sealed record FieldSaid(string Name, string? About);
public sealed record EntityNameRef(string Id, string? Label);

/// <summary>The string, its decision as it stands, the evidence, the entity it stands on, and what the candidates are: the records behind them (by address), the project's own entities among them (by address), where each is on a map.</summary>
public sealed record CardItem(StringRef String, CardDecision Decision, CardEvidence Evidence, CardEntity? Entity, IReadOnlyList<CardNote> Notes, IReadOnlyDictionary<string, CardRecord> Records,
    IReadOnlyDictionary<string, CardEntityFacts> Entities, IReadOnlyList<StringRef> Siblings, string? LookedAgain, DateTimeOffset? SkippedAt, IReadOnlyDictionary<string, CardPlaced> Placed)
{
    /// <summary>When <c>lookedAgain</c> says the rules would now decide the string: the addresses of the records and entities they would take (the candidate holding one is shown first), and the rule.</summary>
    public IReadOnlyList<string> WouldTake { get; init; } = [];
    public string? WouldBy { get; init; }
}

/// <summary>The decision a string stands on. <c>ByRun</c> is true when a run made it: there is then nothing of a person's to undo.</summary>
public sealed record CardDecision(string Method, string? Reviewer, DateTimeOffset DecidedAt, string? NotANameReason, bool ByRun = false);

/// <summary>How the string was read, and the candidates in groups (records that say they are one thing), best first. <c>Hidden</c>: groups level with the first that the card does not carry.</summary>
public sealed record CardEvidence(CardReading? Reading, IReadOnlyList<CardGroup> Groups, int Hidden);
public sealed record CardReading(string? Text, IReadOnlyList<string>? Classes, string? Lifespan, IReadOnlyList<string>? Nationalities, IReadOnlyList<string>? Roles, string? Qualifier);
public sealed record CardGroup(double Score, IReadOnlyList<string> Sources, IReadOnlyList<CardMember> Members);

/// <summary>A candidate: a record of an authority file, or (<c>IsStore</c>) an entity of the project. <c>Veto</c>: ruled out, for the <c>Reason</c> given.</summary>
public sealed record CardMember(string Uri, string Source, string? Label, double Score, bool? Veto, string? Reason, bool? SetAside, bool IsStore);

public sealed record CardEntity(string Id, string? Label, string Class, string Status, IReadOnlyList<EntityIdentifier> Equivalents);
public sealed record CardNote(string? Author, DateTimeOffset CreatedAt, string Text);

/// <summary>A record of an authority file as the card needs it: what it says it is (<c>Says</c>), where (<c>Parents</c>), and what a pull from its source has added.</summary>
/// <remarks><c>AtRecords</c>: for a person found by the card's search, where the string's records are dated, what the heading's years make of them ("alive at the record of 1863, aged 43"; a warning where the person was under eighteen at a record, dead before one, or the records are thirty years apart); said, never decided by.
/// <c>HeldBy</c>: the project's entity that holds this record already, if one does.</remarks>
public sealed record CardRecord(string Uri, string Source, string? Label, IReadOnlyList<string> Labels, string? Type, string? Dates, string? Says, string? Parents, string? Description, string? ParentString, bool AuctionHouse, CardPulled? Pulled, string? PlaceKind = null, string? Told = null, string? AtRecords = null, EntityRef? HeldBy = null);
public sealed record CardPulled(string Source, DateTimeOffset At, string? Description, IReadOnlyList<string> MadeFrom, CardPicture? Picture);
public sealed record CardPicture(string? ThumbUrl, string? FilePage, string? FileName, string? Attribution);

/// <summary>An entity of the project among the candidates: how many strings stand on it, the commonest, their fields, records it was seen in, and where it is.</summary>
public sealed record CardEntityFacts(CardEntity Entity, int Strings, StringRef? First, IReadOnlyList<string> Contexts, IReadOnlyList<string> SeenIn, string? Placement, bool IsPlaceholder, IReadOnlyList<OnCheck>? Checks = null);
public sealed record CardPlaced(double Lat, double Long, string? Near, string? Via, bool Approximate);

public sealed record CardRecords(int Count, string By, IReadOnlyList<string> GroupFields, IReadOnlyList<CardRecordGroup> Groups, StringRef? Via, CardProfile? Profile = null);
/// <summary>All a string's records at once (four or more): how many were read, over what years, what each other field most often says, and the records that stand apart from the rest. Counts only; nothing is decided by it.</summary>
public sealed record CardProfile(int Read, int? From, int? To, int Dated, IReadOnlyList<CardProfileField> Fields, IReadOnlyList<CardProfileApart> Apart, int ApartInAll);
/// <summary>A field across the string's records: its commonest values with the records holding each, how many values it has in all, how many records lack it.</summary>
public sealed record CardProfileField(string Field, int Distinct, int Without, IReadOnlyList<CardProfileValue> Top);
public sealed record CardProfileValue(string Value, int Records);
/// <summary>A record that stands apart: dated far from the rest, or sharing nothing with any other.</summary>
public sealed record CardProfileApart(string System, string Record, string? Title, string? Date, string Why);
public sealed record CardRecordGroup(string? Value, int Records, IReadOnlyList<CardHint> Hints, IReadOnlyList<CardSourceRecord> First);
public sealed record CardHint(string From, string? Place, string Text, string? Uri, string? EntityId);

/// <summary>A source record the string is in. <c>Reprint</c>: why it may be a reprint or a later edition, if anything says so.</summary>
public sealed record CardSourceRecord(string System, string SystemName, string Record, string? Url, string? Title, string? Date, string Field, IReadOnlyList<NamedValues> Naming, string? Reprint);

public sealed record CardHelperSaid(string Family, string Model, DateTimeOffset At, string Kind, string Reason, IReadOnlyList<CardAdvised> Records);
public sealed record CardAdvised(string Place, string Probably, string Reason);
public sealed record CardLongerForm(long StringId, string Raw, int Records, string EntityId, string? EntityLabel);
public sealed record CardStanding(string EntityId, string? EntityLabel, int Strings, int Records);
public sealed record CardNear(string Id, string Label, int Records);
public sealed record CardJoin(string Name, IReadOnlyList<string> Headings);
public sealed record CardLogged(string Kind, string? Suggestion, string? Why, string? RaisedBy, DateTimeOffset RaisedAt, string Status);

/// <summary>One record's own decision: <c>Key</c> is "system|record".</summary>
public sealed record CardRecordDecision(long Id, string Key, string? EntityId, string? EntityLabel, string? Reviewer, DateTimeOffset DecidedAt);
/// <summary>An entity of the project the card's search found. <c>AtRecords</c>: as <see cref="CardRecord"/>'s, what the entity's years make of the string's dated records.</summary>
public sealed record CardMatch(CardEntity Entity, string? Placement, int? Strings, string? Says, string? AtRecords = null);

/// <summary>What accepting together would do: the entities of the project among the targets (<c>Ours</c>) become one, <c>Survivor</c> unless another is chosen; <c>Identifiers</c> are added to it; <c>Merging</c> how many merge.</summary>
public sealed record CardPlan(string Survivor, string SurvivorClass, IReadOnlyList<CardEntity> Ours, IReadOnlyList<EntityIdentifier> Identifiers, int Merging);
public sealed record CardShareChoice(string Target, string Label, int? Born, bool Found);

/// <summary>A record to be given its own: <c>OfAge</c>, the dated choices alive and of age in its year; <c>Citers</c>, the choices whose own source cites it.</summary>
public sealed record CardShareRecord(string Selector, string? Title, string? Date, int? Year, CardRecordDecision? Own, string? Reprint, IReadOnlyList<string> OfAge, IReadOnlyList<string> Citers);
public sealed record CardWorkSays(string AgentUri, string? AgentLabel, string WorkUri, string? WorkTitle, string? RecordTitle, bool MayBe, bool CatchAll = false);
public sealed record CardKind(string Kind, bool Usual);

/// <summary>A list of the desk a person may open: the value to send as <c>method</c>, what to call it, and how many strings it held when last worked out.</summary>
public sealed record DeskList(string Method, string Title, int? Count, string Kind);

/// <summary>
/// Help with a waiting card. <c>HasKey</c>: the back end can make the paid call; <c>MayAsk</c>: the person asking is an operator, who
/// may. <c>QuestionHash</c> names the question as the card stands now. <c>Said</c>: the last answer kept for the string.
/// </summary>
public sealed record CardHelp(bool HasKey, bool MayAsk, string Model, string QuestionHash, DeskAdvice? Said);

/// <summary>
/// What a helper said of a card. IT DECIDES NOTHING. <c>Step</c>: "choose" (with <c>Candidate</c>, its label and what choosing it
/// would accept: record addresses, or one entity's id), "local" (real, and none of the candidates), "not-a-name" or "unsure".
/// <c>GeneralKnowledge</c> is what the model recalled that the card does not show: not checked. <c>Model</c> begins "file " when the
/// answer was made elsewhere and sent in. <c>Current</c>: the card is still the one the answer was given; false when it has changed
/// since. <c>Failed</c>: why there is no answer (the other fields are then empty). <c>About</c>: one plain sentence saying who or
/// what the text names, with no word of the card or the choice; where a person takes the answer it is written into the output
/// as information about the entity, marked as a helper's and not checked. Empty when the helper gave none.
/// </summary>
public sealed record DeskAdvice(string Step, int? Candidate, string? CandidateLabel, IReadOnlyList<string> Uris, string Recommendation, IReadOnlyList<string> Reasons, string GeneralKnowledge,
    string Confidence, IReadOnlyList<string> ToCheck, string Model, DateTimeOffset At, string? By, bool Current, string? Failed)
{
    public string About { get; init; } = "";
    public long InputTokens { get; init; }
    public long OutputTokens { get; init; }
    public double Seconds { get; init; }
}

/// <summary>One card as a helper is asked about it: <c>User</c> is the text, <c>Hash</c> names it, <c>Candidates</c> are the numbers the text gives.</summary>
public sealed record DeskQuestion(long StringId, string Text, string Field, string Hash, string User, IReadOnlyList<DeskQuestionCandidate> Candidates);
public sealed record DeskQuestionCandidate(int Number, string Label, bool IsEntity);
/// <summary>Questions for a helper: <c>System</c> is the instructions (the same for all), <c>Schema</c> the shape of an answer. <c>Next</c>: the <c>after</c> to go on with, null at the end. <c>Skipped</c>: strings passed over because they have an answer.</summary>
public sealed record DeskQuestions(string System, string Schema, IReadOnlyList<DeskQuestion> Questions, long? Next, long Skipped);
/// <summary>Answers made elsewhere: <c>Model</c> is what answered; each answer is the object the schema describes, for the question named by <c>Hash</c>.</summary>
public sealed record DeskAnswers(string Model, IReadOnlyList<DeskAnswer> Answers);
public sealed record DeskAnswer(long StringId, string Hash, System.Text.Json.JsonElement Answer);
public sealed record DeskAnswersTaken(int Kept, IReadOnlyList<DeskAnswerTaken> Answers);
public sealed record DeskAnswerTaken(long StringId, bool Kept, string? Why);

/// <summary>
/// How a card is laid out. <c>Order</c>: the candidates (indexes into <c>item.evidence.groups</c>) in the order to show them: one a
/// source cites for this string's own records first, then by score, an auction house first on sale catalogues, and among level
/// candidates the one in the project's home place; on a decided card the one it was decided as leads, which is <c>Chosen</c>.
/// <c>Pins</c>: by candidate (as <c>groups</c> is ordered), the letter of its markers on the map, null when it has none.
/// <c>Points</c>: the map's markers. <c>Unplaced</c>: places among the candidates that have no coordinates anywhere.
/// </summary>
/// <summary>What people have decided from one list of the desk: how many strings, and how many of them onto someone a work's record names (null where the list is not of works).</summary>
public sealed record ListTally(int Decided, int? OnNamed);

/// <summary>One stage of building a card and the milliseconds it took.</summary>
public sealed record CardTiming(string Stage, int Ms);

public sealed record CardLayout(IReadOnlyList<int> Order, int? Chosen, IReadOnlyList<string?> Pins, IReadOnlyList<MapPoint> Points, IReadOnlyList<string> Unplaced, bool BodiesLead = false, string? Leads = null, bool Highlight = true);

/// <summary>A marker: <c>Chosen</c> when it is of the leading candidate; <c>Approximate</c> when the coordinates are borrowed (a parent's, or a namesake's nearby); <c>Focus</c> when the map should open on it (the home place).</summary>
public sealed record MapPoint(double Lat, double Lng, string Label, bool Chosen, bool Approximate, string? Source, string Pin, bool Focus);

// ---- what was written, to look through ---------------------------------------------------------------------------------

/// <summary>
/// A folder a run wrote a project's output into. <c>Written</c>: when a writer last wrote there; null when none recorded a run.
/// <c>Indexed</c>: the index of the links between its documents is made. <c>Stale</c>: the index is older than the documents (it
/// is made again when the folder is next asked for). <c>Making</c>: the index is being made now.
/// </summary>
public sealed record OutputFolder(string Name, DateTimeOffset? Written, bool Indexed, bool Stale, bool Making);

// ---- the output profile: what each field of the export becomes -------------------------------------------------------------

/// <summary>
/// A project's output profile for one source system, as a page shows it: each field of the export a row, with what it becomes
/// in the Linked Art or that nobody has said yet.
/// </summary>
/// <param name="Saved">The project has a profile for the system; false where none was drafted yet (everything else is then empty).</param>
/// <param name="System">The source system the profile is of ("library").</param>
/// <param name="Systems">The systems the project has a profile for.</param>
/// <param name="Export">The export the output is written from, by its name below the back end's folder of exports; null where no build recorded one.</param>
/// <param name="ExportState">
/// Whether the output can be written from here: "ready" (the export is in the back end's folder), "no-name" (the profile names
/// no export: it was not made by a build), "no-folder" (the back end has not been told where exports are kept), "missing" (the
/// folder holds no file of that name), "none" (no profile).
/// </param>
/// <param name="Records">How many records the export had when the profile was drafted.</param>
/// <param name="Undecided">How many rows nobody has decided: their values are written nowhere, and counted at every writing.</param>
/// <param name="Rows">The rows, in the profile's order.</param>
/// <param name="Kinds">What a row can become, each with what it means, whether a page may choose it, and the kinds of note, number or name to choose among where it needs one.</param>
/// <param name="Credit">Where the profile's first decisions came from.</param>
/// <param name="Archive">The system is an archive's descriptions (EAD): it is written by its levels and has no table of fields, so there are no rows and nothing to decide.</param>
/// <param name="Archives">The project's systems that are an archive's descriptions: written by their levels, after the records.</param>
/// <param name="RecordIs">For a system read as a person confirmed: what a record of it is, "text" (a work and its copies), "image" or "object" (one object each); null for a system read any other way.</param>
/// <param name="Others">The project's OTHER systems read as a person confirmed: a writing of this system's records writes theirs too, each by its own table.</param>
public sealed record OutputProfileView(bool Saved, string? System, IReadOnlyList<string> Systems, string? Export, string ExportState, int Records, int Undecided,
    IReadOnlyList<OutputProfileRow> Rows, IReadOnlyList<OutputProfileKind> Kinds, string? Credit, bool Archive = false, IReadOnlyList<string>? Archives = null,
    string? RecordIs = null, IReadOnlyList<OutputOtherSource>? Others = null);

/// <summary>Another source system of the project that a writing writes too: one read as a person confirmed, with a table of its own.</summary>
/// <param name="System">The source system.</param>
/// <param name="RecordIs">What a record of it is: "text", "image" or "object".</param>
/// <param name="Fields">The rows of its table of what each field becomes.</param>
/// <param name="Undecided">How many of them nobody has decided: their values are written nowhere.</param>
public sealed record OutputOtherSource(string System, string RecordIs, int Fields, int Undecided);

/// <summary>
/// A rule that leaves descriptions of an archive out of the output: a field of the description decides. Everything that sits
/// under a description left out is left out with it.
/// </summary>
/// <param name="Field">The field, by the name the archive's export gives it (for EAD, the reader's: "accessrestrict", "level").</param>
/// <param name="Test">"is" (a value is exactly <paramref name="Value"/>), "starts" (a value starts with it), "blank" (the description has no value of the field), or "is-not" (no value of the field is exactly it: a description without the field is left out too).</param>
/// <param name="Value">What the field is compared with; not given for "blank".</param>
/// <param name="Reason">Why such a description is not written: the report of every writing counts the descriptions left out under it.</param>
public sealed record ArchiveLeaveOutRule(string Field, string Test, string? Value, string Reason);

/// <summary>A rule in force, with what it leaves out now.</summary>
/// <param name="Index">Its place among the project's rules, counted from 0: the first rule that holds for a description is the one it is counted under.</param>
/// <param name="Rule">The rule; null where the rule says more than a rule set here can (a second field, a looser comparison): such a rule is set by a command, and can be removed here.</param>
/// <param name="Field">The rule's field.</param>
/// <param name="Text">The rule in words, without its reason: given back when the rule is removed.</param>
/// <param name="FieldName">The field by the heading a person knows it under, where it has one.</param>
/// <param name="Reason">Why such a description is not written.</param>
/// <param name="Itself">How many descriptions the rule holds for now; null where no archive of the project could be read.</param>
/// <param name="Beneath">How many more go because they sit under one of those.</param>
public sealed record ArchiveLeaveOutRuleNow(int Index, ArchiveLeaveOutRule? Rule, string Field, string Text, string? FieldName, string Reason, int? Itself, int? Beneath);

/// <summary>A field the project's archive descriptions have.</summary>
/// <param name="Field">The field, by the name the export gives it.</param>
/// <param name="Name">The heading a person knows it under, where it has one.</param>
/// <param name="Descriptions">How many descriptions have a value of it.</param>
public sealed record ArchiveLeaveOutField(string Field, string? Name, int Descriptions);

/// <summary>The project's rules for descriptions of an archive that are not written, as they stand, with what they leave out now.</summary>
/// <param name="Sources">The project's source systems that are an archive's descriptions and were read for the counts.</param>
/// <param name="Unread">Archive sources whose export the back end could not read (no name saved for it, no folder of exports, no such file): they are not counted.</param>
/// <param name="Descriptions">How many descriptions the sources read hold.</param>
/// <param name="LeftOut">How many of them the rules leave out now, those beneath among them; null where nothing could be read.</param>
/// <param name="Rules">The rules, in their order.</param>
/// <param name="Fields">The fields the descriptions have, those in the most descriptions first.</param>
public sealed record ArchiveLeaveOutView(IReadOnlyList<string> Sources, IReadOnlyList<string> Unread, int Descriptions, int? LeftOut,
    IReadOnlyList<ArchiveLeaveOutRuleNow> Rules, IReadOnlyList<ArchiveLeaveOutField> Fields);

/// <summary>A description a rule would leave out.</summary>
/// <param name="Source">The source system it is of.</param>
/// <param name="Reference">Its reference.</param>
/// <param name="Level">Its level, as the archive words it.</param>
/// <param name="Title">Its title.</param>
/// <param name="Matched">The value of the rule's field that the rule holds for; null for one that goes because it sits beneath another, and where the rule holds because there is no such value.</param>
/// <param name="Under">For one that sits beneath a description left out: that description's reference.</param>
public sealed record ArchiveLeaveOutRow(string Source, string Reference, string? Level, string? Title, string? Matched, string? Under);

/// <summary>What one rule would leave out, were it the project's only rule. Nothing is saved by asking.</summary>
/// <param name="Rule">The rule tried.</param>
/// <param name="Text">The rule in words.</param>
/// <param name="Sources">The archive sources read.</param>
/// <param name="Descriptions">How many descriptions were read.</param>
/// <param name="Itself">How many the rule holds for.</param>
/// <param name="Beneath">How many more go because they sit under one of those.</param>
/// <param name="AlreadyLeftOut">How many of all those the rules in force leave out already.</param>
/// <param name="Top">The rule holds for a description that has no level above it: a whole archive goes.</param>
/// <param name="MoreThanHalf">More than half of the descriptions read would be left out.</param>
/// <param name="Rows">The descriptions left out, those the rule holds for first: the first 200.</param>
/// <param name="More">How many more there are than <paramref name="Rows"/> lists.</param>
public sealed record ArchiveLeaveOutTrial(ArchiveLeaveOutRule Rule, string Text, IReadOnlyList<string> Sources, int Descriptions, int Itself, int Beneath, int AlreadyLeftOut, bool Top, bool MoreThanHalf,
    IReadOnlyList<ArchiveLeaveOutRow> Rows, int More);

/// <summary>A change to the project's rules: one rule added at the end, or one removed. Exactly one of the two.</summary>
/// <param name="Add">A rule to add.</param>
/// <param name="Remove">The place of a rule to remove, as the rules were read.</param>
/// <param name="Removing">With <paramref name="Remove"/>: that rule's words as read (its <c>text</c>), which must still be the rule at that place.</param>
public sealed record ArchiveLeaveOutChange(ArchiveLeaveOutRule? Add = null, int? Remove = null, string? Removing = null);

/// <summary>One row of an output profile.</summary>
/// <param name="Index">The row's place among the profile's rows, counted from 0: given back with a change to it.</param>
/// <param name="Field">The field as the export writes it (a MARC tag, "245"); or, for names, the field the alignment gathered them under ("publisher").</param>
/// <param name="Code">For a MARC field, the subfields the row takes ("a"; "abnp" written together as one value); for a coded field, the code; null for the field whole.</param>
/// <param name="Name">The field in plain words, where that is known ("statement of responsibility: who it says it is by").</param>
/// <param name="Records">How many records have the field.</param>
/// <param name="Values">How many values it has in all.</param>
/// <param name="Sample">One value, as written; kept for a row nobody has decided.</param>
/// <param name="As">What it becomes, one of the profile's kinds; "nothing" is left out; null is undecided.</param>
/// <param name="Kind">For a statement, an identifier or another name: the concept that says which kind.</param>
/// <param name="Label">For a statement: a display name written beside it.</param>
/// <param name="On">"work" (what the record says) or "copy" (the thing on the shelf).</param>
/// <param name="Administrative">Housekeeping: written for the use "full" and left out of any other.</param>
/// <param name="Reason">Why it is left out, or a note on the decision.</param>
/// <param name="Changeable">Whether a change to the row is taken here; false for a row written by a rule only the profile's file says (a table, a second field, an expression its values must match).</param>
/// <param name="Matches">A regular expression: the row is for the values it matches. Only the profile's file sets it.</param>
/// <param name="Then">A second field written with this one. Only the profile's file sets it.</param>
public sealed record OutputProfileRow(int Index, string Field, string? Code, string? Name, int Records, long Values, string? Sample, string? As, OutputConcept? Kind, string? Label,
    string On, bool Administrative, string? Reason, bool Changeable, string? Matches, string? Then);

/// <summary>A concept by its address and its name.</summary>
public sealed record OutputConcept(string Id, string? Label);

/// <summary>Something a row can become.</summary>
/// <param name="As">Its word in the profile ("statement").</param>
/// <param name="Means">What it means.</param>
/// <param name="Offered">Whether a row may be changed to it here; the rest are set in the profile's file.</param>
/// <param name="Kinds">The kinds to choose among where it needs one (a statement, an identifier, another name); empty otherwise.</param>
public sealed record OutputProfileKind(string As, string Means, bool Offered, IReadOnlyList<OutputConcept> Kinds);

/// <summary>Rows of a project's output profile decided: only the rows given change.</summary>
/// <param name="System">The system whose profile it is; the project's only one when left out.</param>
/// <param name="Rows">The rows decided.</param>
public sealed record OutputProfileChange(string? System, IReadOnlyList<OutputRowChange> Rows);

/// <summary>One row's decision.</summary>
/// <param name="Index">The row, as the profile was read; with <paramref name="Field"/> and <paramref name="Code"/>, which must still be that row's.</param>
/// <param name="Field">The row's field, as read.</param>
/// <param name="Code">The row's code, as read.</param>
/// <param name="As">What it becomes, one of the kinds offered; null to make it undecided again.</param>
/// <param name="Kind">For a statement (needed), an identifier or another name: the address of one of the kinds offered for it.</param>
/// <param name="Label">For a statement: a display name written beside it.</param>
/// <param name="On">"work" or "copy"; as it was when left out.</param>
/// <param name="Administrative">Housekeeping, written only for the use "full"; as it was when left out.</param>
/// <param name="Reason">Why it is left out (needed for "nothing"), or a note on the decision.</param>
public sealed record OutputRowChange(int Index, string Field, string? Code, string? As, string? Kind = null, string? Label = null, string? On = null, bool? Administrative = null, string? Reason = null);

/// <summary>
/// An entity in the newest written output whose index is made. <c>folder</c> and <c>written</c>: that writing (null: none);
/// <c>path</c>: the entity's document below the folder (null: that writing has none of it); <c>pointedAt</c>: how many documents point at it.
/// </summary>
public sealed record EntityWritten(string? Folder, DateTimeOffset? Written, string? Path, int PointedAt);

/// <summary>A document of an output: its address, its file below the folder, its kind and its label.</summary>
public sealed record OutputDocRef(string Address, string Path, string Type, string Label);

public sealed record OutputKind(string Type, int Count);

/// <summary>
/// One output folder. <c>State</c>: "ready", or "making" while its index is being made (everything else then empty).
/// <c>MissingLinks</c>: links to an address of the project's that no document of the folder has. <c>Tops</c>: the sets that
/// have members and are in nothing themselves, as places to begin. <c>Found</c>: the documents whose label holds the words asked for.
/// </summary>
public sealed record OutputOverview(string Folder, string State, string IdentifierBase, DateTimeOffset? Made, int Documents, int Links, int MissingLinks,
    IReadOnlyList<OutputKind> Kinds, IReadOnlyList<OutputDocRef> Tops, IReadOnlyList<OutputDocRef> Found);

/// <summary>The documents of one kind that point at a document by one property: how many, and the first of them in order. <c>By</c>: the properties from the pointing document's top to the link, as "produced_by/carried_out_by".</summary>
public sealed record OutputInbound(string By, string Type, int Count, IReadOnlyList<OutputDocRef> First);

/// <summary>One document as it was written, with what it is in (nearest first), what points at it, and the addresses of the project's it points to that have no document.</summary>
public sealed record OutputDocument(string Folder, string IdentifierBase, OutputDocRef Document, System.Text.Json.JsonElement Json, IReadOnlyList<OutputDocRef> Trail,
    IReadOnlyList<OutputInbound> Inbound, IReadOnlyList<string> Missing);

/// <summary>
/// One address a written document points at, pulled in: the property that first reaches it (<c>by</c>); its label and kind; whether
/// it is a document of this output (<c>own</c>) or a record of an authority file the store holds (<c>source</c>: which); what it
/// says of itself in a few lines; and where it is, if it is a place with a point. <c>known</c> false: only the address is known here.
/// </summary>
public sealed record OutputPulledLink(string By, string Address, string? Label, string? Type, bool Own, string? Source, bool Known, IReadOnlyList<string> Says, double? Latitude, double? Longitude);

/// <summary>What a written document links to, one step out. <c>more</c>: how many further addresses were not pulled (a document that points at very many).</summary>
public sealed record OutputPulled(OutputDocRef Document, IReadOnlyList<OutputPulledLink> Links, int More, string Credit);

/// <summary>A page of the documents of one group that point at a document.</summary>
public sealed record OutputPointing(OutputDocRef Document, string By, string Type, int Count, int Offset, IReadOnlyList<OutputDocRef> Items);
