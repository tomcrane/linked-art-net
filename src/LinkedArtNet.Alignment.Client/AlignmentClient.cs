using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace LinkedArtNet.Alignment.Client;

/// <summary>What the back end said was wrong: the HTTP status and its words. A status of 0: it could not be reached at all.</summary>
public sealed class AlignmentApiException(HttpStatusCode status, string message, Exception? inner = null) : Exception(message, inner)
{
    public HttpStatusCode Status { get; } = status;
    /// <summary>The back end did not answer: it is off, or the way to it is.</summary>
    public bool Unreachable => (int)Status == 0;
    /// <summary>For an identifier refused because another entity of the project holds it: that entity.</summary>
    public string? Holder { get; init; }
}

/// <summary>The API as a caller uses it. An interface, so a front end's tests can be given a back end in process or a made-up one.</summary>
public interface IAlignmentApi
{
    Task<BackendState> StateAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ProjectSummary>> ProjectsAsync(string actingFor, CancellationToken ct = default);
    Task<Person> MeAsync(string actingFor, CancellationToken ct = default);
    Task<IReadOnlyList<StartingRules>> StartingRulesAsync(CancellationToken ct = default);
    /// <summary>The nations and countries a project may call home, as the gazetteer writes them; empty when no gazetteer is loaded.</summary>
    Task<IReadOnlyList<HomePlace>> HomePlacesAsync(CancellationToken ct = default);
    Task<ProjectSummary> MakeProjectAsync(string actingFor, NewProject project, CancellationToken ct = default);
    Task<ProjectDetail> ProjectAsync(string actingFor, string project, CancellationToken ct = default);
    /// <summary>The project; with <paramref name="figures"/> false, without its figures and queue (all 0 and empty), which are slow to count on a large project.</summary>
    Task<ProjectDetail> ProjectAsync(string actingFor, string project, bool figures, CancellationToken ct = default);
    Task<ProjectRules> RulesAsync(string actingFor, string project, string? compareWith = null, CancellationToken ct = default);
    Task<ProjectRules> SaveRulesAsync(string actingFor, string project, RulesChange change, CancellationToken ct = default);
    Task<IReadOnlyList<Member>> MembersAsync(string actingFor, string project, CancellationToken ct = default);
    Task<Member> SetMemberAsync(string actingFor, string project, string login, string role, CancellationToken ct = default);
    Task RemoveMemberAsync(string actingFor, string project, string login, CancellationToken ct = default);
    Task<IReadOnlyList<Run>> RunsAsync(string actingFor, string project, int? limit = null, CancellationToken ct = default);
    /// <summary>The folders the project's output was written into, the latest first.</summary>
    Task<IReadOnlyList<OutputFolder>> OutputFoldersAsync(string actingFor, string project, CancellationToken ct = default);
    /// <summary>The project's output profile for a system (its only one when none is named): each field of the export with what it becomes.</summary>
    Task<OutputProfileView> OutputProfileAsync(string actingFor, string project, string? system = null, CancellationToken ct = default);
    /// <summary>Rows of the output profile decided; answers the profile as it then stands.</summary>
    Task<OutputProfileView> DecideOutputRowsAsync(string actingFor, string project, OutputProfileChange change, CancellationToken ct = default);
    /// <summary>The project's rules for descriptions of an archive that are not written, with what they leave out now.</summary>
    Task<ArchiveLeaveOutView> ArchiveLeaveOutAsync(string actingFor, string project, CancellationToken ct = default);
    /// <summary>What one rule would leave out: nothing is saved.</summary>
    Task<ArchiveLeaveOutTrial> TryArchiveLeaveOutAsync(string actingFor, string project, ArchiveLeaveOutRule rule, CancellationToken ct = default);
    /// <summary>Adds a rule or removes one.</summary>
    Task<ArchiveLeaveOutView> ChangeArchiveLeaveOutAsync(string actingFor, string project, ArchiveLeaveOutChange change, CancellationToken ct = default);
    /// <summary>One output folder: what it holds, where to begin, and the documents whose label holds <paramref name="q"/>.</summary>
    Task<OutputOverview> OutputAsync(string actingFor, string project, string folder, string? q = null, string? type = null, CancellationToken ct = default);
    /// <summary>One document of an output as it was written, with what it is in and what points at it.</summary>
    Task<OutputDocument> OutputDocumentAsync(string actingFor, string project, string folder, string id, CancellationToken ct = default);
    /// <summary>What a written document links to, one step out, each in a few lines.</summary>
    Task<OutputPulled> OutputPulledAsync(string actingFor, string project, string folder, string id, CancellationToken ct = default);
    /// <summary>A page of the documents of one kind that point at a document by one property.</summary>
    Task<OutputPointing> OutputPointingAsync(string actingFor, string project, string folder, string id, string by, string type, int offset = 0, int? limit = null, CancellationToken ct = default);
    Task<IReadOnlyList<Change>> ChangesAsync(string actingFor, string project, int? limit = null, CancellationToken ct = default);
    Task<Standing> StandingAsync(string actingFor, string project, CancellationToken ct = default);
    Task<Page<EntitySummary>> EntitiesAsync(string actingFor, string project, string? q = null, string? status = null, string? @class = null, string? after = null, int? limit = null, bool clues = false, CancellationToken ct = default);
    Task<EntityDetail> EntityAsync(string actingFor, string project, string id, CancellationToken ct = default);
    /// <summary>What the entity's identifiers link to at one step, from the store alone.</summary>
    Task<EntityPulled> EntityPulledAsync(string actingFor, string project, string id, CancellationToken ct = default);
    /// <summary>The entity's document in the newest written output, if there is one.</summary>
    Task<EntityWritten> EntityWrittenAsync(string actingFor, string project, string id, CancellationToken ct = default);
    Task<Comparison> CompareAsync(string actingFor, string project, IEnumerable<string> ids, CancellationToken ct = default);
    /// <summary>What the desk could not decide as it stood.</summary>
    /// <summary>
    /// A card of the review desk: the next string of a list (<paramref name="method"/>, <paramref name="context"/>, after the string <paramref name="after"/>)
    /// or one by its <paramref name="id"/>. <paramref name="q"/> and <paramref name="kind"/> search for something else; <paramref name="just"/> is an entity
    /// just decided, to offer; <paramref name="look"/> shows it as today's rules read it, <paramref name="stored"/> a waiting card as it was queued;
    /// <paramref name="targets"/> and <paramref name="survivor"/> ask what accepting those together would do; <paramref name="by"/> groups its records by another field.
    /// </summary>
    Task<DeskCard> DeskCardAsync(string actingFor, string project, string? method = null, string? context = null, long after = 0, long? id = null, string? q = null, string? kind = null, string? just = null,
        bool look = false, bool stored = false, IEnumerable<string>? targets = null, string? survivor = null, string? by = null, CancellationToken ct = default, bool allRecords = false);
    /// <summary>An act at the desk on one string: <paramref name="act"/> is "accept", "same-as", "accept-together", "local", "override", "share", "record-undo", "not-a-name", "record-wrong", "join-hyphen", "set-aside", "report-entity", "ask-works", "fetch", "note", "skip", "unskip" or "undo".</summary>
    Task<DeskDone> DeskActAsync(string actingFor, string project, long id, string act, DeskAct? said = null, CancellationToken ct = default);
    /// <summary>The question a helper would be asked about one card, as text. Reads only.</summary>
    Task<DeskQuestions> DeskQuestionAsync(string actingFor, string project, long id, CancellationToken ct = default);
    /// <summary>The questions of a list of waiting strings, for a helper elsewhere: up to <paramref name="limit"/> or what a minute allows.</summary>
    Task<DeskQuestions> DeskQuestionsAsync(string actingFor, string project, string? method = null, string? context = null, long after = 0, int? limit = null, bool all = false, CancellationToken ct = default);
    /// <summary>Takes a helper's answers made elsewhere. Nothing is decided by them.</summary>
    Task<DeskAnswersTaken> TakeDeskAnswersAsync(string actingFor, string project, DeskAnswers answers, CancellationToken ct = default);
    /// <summary>THE PAID CALL: asks the AI helper about one waiting card, and waits for its answer.</summary>
    Task<DeskAdvice> AskDeskHelperAsync(string actingFor, string project, long id, CancellationToken ct = default);
    Task<SetAside> SetAsideAsync(string actingFor, string project, CancellationToken ct = default);
    /// <summary>The strings that contain the most distinctive word of <paramref name="seed"/>, by the entity each stands on.</summary>
    Task<Variants> VariantsAsync(string actingFor, string project, string seed, CancellationToken ct = default);
    /// <summary>Says that several strings are one thing.</summary>
    Task<Done> ClusterAsync(string actingFor, string project, Cluster cluster, CancellationToken ct = default);
    /// <summary>What people decided at the desk, beside what the rules alone would do now.</summary>
    Task<ByHand> ByHandAsync(string actingFor, string project, string? by = null, int skip = 0, bool differing = false, CancellationToken ct = default);
    /// <summary>The cataloguers' list: <paramref name="status"/> is "open" (unless said), "sent", "mended", "declined" or "all".</summary>
    Task<Findings> FindingsAsync(string actingFor, string project, string? status = null, CancellationToken ct = default);
    /// <summary>Marks a finding mended, declined or open again.</summary>
    Task<Done> SetFindingStatusAsync(string actingFor, string project, FindingStatus status, CancellationToken ct = default);
    /// <summary>Takes the open findings and marks each sent.</summary>
    Task<FindingsSent> SendOpenFindingsAsync(string actingFor, string project, CancellationToken ct = default);
    /// <summary>Takes back a name joined at a hyphen.</summary>
    Task<Done> UnjoinNameAsync(string actingFor, string project, string name, CancellationToken ct = default);
    /// <summary>The project's overrides, as the JSON of the file.</summary>
    Task<JsonElement> OverridesAsync(string actingFor, string project, CancellationToken ct = default);
    /// <summary>How much each check holds, as last counted.</summary>
    Task<ChecksSummary> ChecksAsync(string actingFor, string project, CancellationToken ct = default);
    /// <summary>One check's list, made afresh: <paramref name="check"/> is its word ("duplicates", "places", "notnames", "namesakes", "dead", "abroad", "cited", "thin") and <typeparamref name="T"/> its list (<see cref="DuplicateList"/>, <see cref="AwayPlaceList"/>, <see cref="NotNameList"/>, <see cref="NamesakeList"/>, <see cref="CitedList"/>, <see cref="ThinPlaceList"/>).</summary>
    Task<T> CheckListAsync<T>(string actingFor, string project, string check, CancellationToken ct = default);
    /// <summary>What there is to decide of one place of the first check; the two searches are optional.</summary>
    Task<PlaceDecision> PlaceDecisionAsync(string actingFor, string project, string id, string? find = null, string? ifind = null, CancellationToken ct = default);
    /// <summary>Does what a person decided of a check's row: <paramref name="act"/> is the address after "checks/" ("places/decide", "thin/give", ...), <paramref name="body"/> its record.</summary>
    Task<CheckDone> CheckActAsync(string actingFor, string project, string act, object body, CancellationToken ct = default);

    /// <summary>What the rule for the one a work's record names has decided and still stands, the latest first, fifty from <paramref name="skip"/>.</summary>
    /// <summary>The fit questions of the names decided by a work's record: for a helper elsewhere. Reads only.</summary>
    Task<DeskQuestions> FitQuestionsAsync(string actingFor, string project, bool alone = false, int skip = 0, int? limit = null, bool all = false, CancellationToken ct = default);
    /// <summary>Takes a helper's fit answers made elsewhere. Nothing is decided by them.</summary>
    Task<DeskAnswersTaken> TakeFitAnswersAsync(string actingFor, string project, DeskAnswers answers, CancellationToken ct = default);
    Task<WorkDecidedList> DecidedByWorkAsync(string actingFor, string project, int skip = 0, bool alone = false, CancellationToken ct = default);
    /// <summary>More about a card's candidates: what the store holds; with <paramref name="ask"/>, Wikipedia asked once for those it has not been asked about.</summary>
    Task<DeskMore> DeskMoreAsync(string actingFor, string project, long id, IEnumerable<string> uris, bool ask = false, CancellationToken ct = default);
    Task<FamilyList> FamiliesAsync(string actingFor, string project, int skip = 0, int? limit = null, CancellationToken ct = default);
    Task<FamilyDetail> FamilyAsync(string actingFor, string project, string seed, string? also = null, CancellationToken ct = default);
    Task<FamilyKept> SayOfFamilyAsync(string actingFor, string project, FamilySaying saying, CancellationToken ct = default);
    Task<FamilyPlan> FamilyPlanAsync(string actingFor, string project, string seed, CancellationToken ct = default);
    Task<FamiliesHeld> FamiliesHeldAsync(string actingFor, string project, CancellationToken ct = default);
    Task<FamilyCarried> CarryOutFamilyAsync(string actingFor, string project, string seed, CancellationToken ct = default);
    /// <summary>Asks the AI helper about a family. THIS SPENDS MONEY on the back end's key.</summary>
    Task<HelperState> AskHelperAsync(string actingFor, string project, HelperRequest request, CancellationToken ct = default);
    Task<HelperState> HelperAskingAsync(string actingFor, string project, string family, CancellationToken ct = default);
    Task<HelperPrompt> HelperPromptAsync(string actingFor, string project, string seed, bool check = false, bool renamedIsOne = true, CancellationToken ct = default);
    Task<Done> MergeAsync(string actingFor, string project, MergeMany merge, CancellationToken ct = default);
    Task<IReadOnlyList<AuthorityFound>> AuthoritySearchAsync(string actingFor, string project, string q, int? limit = null, CancellationToken ct = default);
    /// <summary>Does something to an entity: <paramref name="act"/> is the last part of the address ("label", "class", "name-aside", "identifiers", "identifiers/remove", "confirm", "notes", "reopen", "same-as", "merge", "pull", "report-dealt"), <paramref name="body"/> its request.</summary>
    Task<Done> EntityActAsync(string actingFor, string project, string act, object body, CancellationToken ct = default);
    Task<IReadOnlyList<EntityCount>> EntityCountsAsync(string actingFor, string project, CancellationToken ct = default);
    Task<SearchResults> SearchAsync(string actingFor, string project, string q, CancellationToken ct = default);
    /// <summary>Whether the person may start a project from an export, and the files in the back end's folder that none is written from.</summary>
    Task<NewProjectOffer> NewProjectOfferAsync(string actingFor, CancellationToken ct = default);
    /// <summary>
    /// Starts a project from an export: <paramref name="file"/> is the export, sent as it is read and never held whole (null where the
    /// request names one already in the back end's folder). With <paramref name="dryRun"/> nothing is sent or made: what can be
    /// refused without the file is, and null is returned where nothing was.
    /// </summary>
    Task<ProjectStarted?> StartProjectAsync(string actingFor, ProjectFromExport request, Stream? file, bool dryRun = false, CancellationToken ct = default, ConfirmedReadings? readings = null);
    /// <summary>A file waiting in the person's own incoming folder that is neither MARC nor EAD, described for them to say how it is read.</summary>
    Task<FileReading> IncomingReadingAsync(string actingFor, string file, string? system, string? project = null, CancellationToken ct = default);
    /// <summary>What a reading of such a waiting file would give; nothing is saved.</summary>
    Task<ReadingTrial> TryIncomingReadingAsync(string actingFor, string file, string? system, string? project, ReadingChoices reading, CancellationToken ct = default);
    /// <summary>A source system of a project that is read as a person confirmed: its file described, with the reading it is read by.</summary>
    Task<FileReading> SourceReadingAsync(string actingFor, string project, string system, CancellationToken ct = default);
    /// <summary>What another reading of that source's file would give; nothing is saved.</summary>
    Task<ReadingTrial> TrySourceReadingAsync(string actingFor, string project, string system, ReadingChoices reading, CancellationToken ct = default);
    /// <summary>The source's reading changed: saved, and the source read again by it.</summary>
    Task<ExportAdded> ChangeSourceReadingAsync(string actingFor, string project, string system, ReadingChoices reading, CancellationToken ct = default);
    /// <summary>Sends a file to the person's own incoming folder on the back end, as it is read: it waits there, to be named when a project is started from several files or one is added to a project.</summary>
    Task<ExportFile> SendIncomingAsync(string actingFor, string fileName, Stream file, string? project = null, bool marcOnly = false, CancellationToken ct = default);
    /// <summary>The exports a project is read from, system by system, and the person's own waiting files where they may add one.</summary>
    Task<ProjectExports> ProjectExportsAsync(string actingFor, string project, CancellationToken ct = default);
    /// <summary>Adds files to a project, all of one source system: more of a system it has, or a system new to it. Null with <paramref name="dryRun"/>, where nothing was refused.</summary>
    Task<ExportAdded?> AddExportAsync(string actingFor, string project, string? system, string? fileName, IReadOnlyList<string>? exports, Stream? file, bool dryRun = false, CancellationToken ct = default, ReadingChoices? reading = null);
    Task<IReadOnlyList<JobKind>> JobKindsAsync(CancellationToken ct = default);
    Task<Job> AskAsync(string actingFor, JobRequest request, CancellationToken ct = default);
    Task<Job> JobAsync(string actingFor, string id, CancellationToken ct = default);
    Task<Page<Job>> JobsAsync(string actingFor, string? project = null, string? state = null, string? before = null, int? limit = null, CancellationToken ct = default);
    Task<IReadOnlyList<JobLine>> LinesAsync(string actingFor, string id, int after = 0, int? limit = null, CancellationToken ct = default);
    Task<Job> StopAsync(string actingFor, string id, CancellationToken ct = default);
}

/// <summary>
/// The API over HTTP. The <see cref="HttpClient"/> has the back end's address as its base and the CLIENT'S KEY as its bearer
/// token (<see cref="Create"/>); each call says which PERSON it is made for, whose role in a project decides what it may do.
/// </summary>
public sealed class AlignmentClient(HttpClient http) : IAlignmentApi
{
    /// <summary>The header that says which person a request is made for (their login).</summary>
    public const string ActingForHeader = "X-Acting-For";

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static AlignmentClient Create(string address, string clientKey, HttpMessageHandler? handler = null)
    {
        var http = handler is null ? new HttpClient() : new HttpClient(handler);
        http.BaseAddress = new Uri(address.TrimEnd('/') + "/");
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", clientKey);
        // a second client for the sending of an export, which has no limit of time but the caller's own
        var sending = handler is null ? new HttpClient() : new HttpClient(handler, disposeHandler: false);
        sending.BaseAddress = http.BaseAddress;
        sending.DefaultRequestHeaders.Authorization = http.DefaultRequestHeaders.Authorization;
        sending.Timeout = Timeout.InfiniteTimeSpan;
        return new AlignmentClient(http) { _sending = sending };
    }

    private HttpClient? _sending;

    private async Task<T> SendAsync<T>(HttpMethod method, string path, string? actingFor, object? body, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, path);
        if (actingFor is not null) request.Headers.Add(ActingForHeader, actingFor);
        if (body is not null) request.Content = JsonContent.Create(body, body.GetType(), options: Json);
        HttpResponseMessage response;
        try { response = await http.SendAsync(request, ct); }
        catch (HttpRequestException unreachable) { throw new AlignmentApiException(0, "The back end did not answer: it is off, or cannot be reached from here.", unreachable); }
        using (response)
        {
            if (response.StatusCode == System.Net.HttpStatusCode.NoContent) return default!;
            if (response.IsSuccessStatusCode) return (await response.Content.ReadFromJsonAsync<T>(Json, ct))!;
            Problem? problem = null;
            try { problem = await response.Content.ReadFromJsonAsync<Problem>(Json, ct); } catch (JsonException) { } catch (NotSupportedException) { }
            throw new AlignmentApiException(response.StatusCode, problem?.Detail ?? problem?.Title ?? $"The back end answered {(int)response.StatusCode}.") { Holder = problem?.Holder };
        }
    }

    public Task<BackendState> StateAsync(CancellationToken ct = default) => SendAsync<BackendState>(HttpMethod.Get, "v1/state", null, null, ct);

    public Task<IReadOnlyList<ProjectSummary>> ProjectsAsync(string actingFor, CancellationToken ct = default) =>
        SendAsync<IReadOnlyList<ProjectSummary>>(HttpMethod.Get, "v1/projects", actingFor, null, ct);

    private static string P(string project) => "v1/projects/" + Uri.EscapeDataString(project);

    public Task<Person> MeAsync(string actingFor, CancellationToken ct = default) => SendAsync<Person>(HttpMethod.Get, "v1/me", actingFor, null, ct);

    public Task<IReadOnlyList<HomePlace>> HomePlacesAsync(CancellationToken ct = default) => SendAsync<IReadOnlyList<HomePlace>>(HttpMethod.Get, "v1/home-places", null, null, ct);

    public Task<IReadOnlyList<StartingRules>> StartingRulesAsync(CancellationToken ct = default) => SendAsync<IReadOnlyList<StartingRules>>(HttpMethod.Get, "v1/starting-rules", null, null, ct);

    public Task<ProjectSummary> MakeProjectAsync(string actingFor, NewProject project, CancellationToken ct = default) => SendAsync<ProjectSummary>(HttpMethod.Post, "v1/projects", actingFor, project, ct);

    public Task<ProjectDetail> ProjectAsync(string actingFor, string project, CancellationToken ct = default) => SendAsync<ProjectDetail>(HttpMethod.Get, P(project), actingFor, null, ct);
    public Task<ProjectDetail> ProjectAsync(string actingFor, string project, bool figures, CancellationToken ct = default) => SendAsync<ProjectDetail>(HttpMethod.Get, P(project) + (figures ? "" : "?figures=false"), actingFor, null, ct);

    public Task<ProjectRules> RulesAsync(string actingFor, string project, string? compareWith = null, CancellationToken ct = default) =>
        SendAsync<ProjectRules>(HttpMethod.Get, P(project) + "/rules" + (compareWith is null ? "" : "?compareWith=" + Uri.EscapeDataString(compareWith)), actingFor, null, ct);

    public Task<ProjectRules> SaveRulesAsync(string actingFor, string project, RulesChange change, CancellationToken ct = default) => SendAsync<ProjectRules>(HttpMethod.Put, P(project) + "/rules", actingFor, change, ct);

    public Task<IReadOnlyList<Member>> MembersAsync(string actingFor, string project, CancellationToken ct = default) => SendAsync<IReadOnlyList<Member>>(HttpMethod.Get, P(project) + "/members", actingFor, null, ct);

    public Task<Member> SetMemberAsync(string actingFor, string project, string login, string role, CancellationToken ct = default) =>
        SendAsync<Member>(HttpMethod.Put, P(project) + "/members/" + Uri.EscapeDataString(login), actingFor, new MemberRole(role), ct);

    public Task RemoveMemberAsync(string actingFor, string project, string login, CancellationToken ct = default) =>
        SendAsync<object?>(HttpMethod.Delete, P(project) + "/members/" + Uri.EscapeDataString(login), actingFor, null, ct);

    public Task<IReadOnlyList<Run>> RunsAsync(string actingFor, string project, int? limit = null, CancellationToken ct = default) =>
        SendAsync<IReadOnlyList<Run>>(HttpMethod.Get, P(project) + "/runs" + (limit is null ? "" : "?limit=" + limit), actingFor, null, ct);

    private static string O(string project, string folder) => P(project) + "/output/" + Uri.EscapeDataString(folder);

    public Task<OutputProfileView> OutputProfileAsync(string actingFor, string project, string? system = null, CancellationToken ct = default) =>
        SendAsync<OutputProfileView>(HttpMethod.Get, P(project) + "/output-profile" + (system is null ? "" : "?system=" + Uri.EscapeDataString(system)), actingFor, null, ct);

    public Task<OutputProfileView> DecideOutputRowsAsync(string actingFor, string project, OutputProfileChange change, CancellationToken ct = default) =>
        SendAsync<OutputProfileView>(HttpMethod.Put, P(project) + "/output-profile", actingFor, change, ct);

    public Task<ArchiveLeaveOutView> ArchiveLeaveOutAsync(string actingFor, string project, CancellationToken ct = default) =>
        SendAsync<ArchiveLeaveOutView>(HttpMethod.Get, P(project) + "/output-leave-out", actingFor, null, ct);

    public Task<ArchiveLeaveOutTrial> TryArchiveLeaveOutAsync(string actingFor, string project, ArchiveLeaveOutRule rule, CancellationToken ct = default) =>
        SendAsync<ArchiveLeaveOutTrial>(HttpMethod.Post, P(project) + "/output-leave-out/try", actingFor, rule, ct);

    public Task<ArchiveLeaveOutView> ChangeArchiveLeaveOutAsync(string actingFor, string project, ArchiveLeaveOutChange change, CancellationToken ct = default) =>
        SendAsync<ArchiveLeaveOutView>(HttpMethod.Put, P(project) + "/output-leave-out", actingFor, change, ct);

    public Task<IReadOnlyList<OutputFolder>> OutputFoldersAsync(string actingFor, string project, CancellationToken ct = default) =>
        SendAsync<IReadOnlyList<OutputFolder>>(HttpMethod.Get, P(project) + "/output", actingFor, null, ct);

    public Task<OutputOverview> OutputAsync(string actingFor, string project, string folder, string? q = null, string? type = null, CancellationToken ct = default) =>
        SendAsync<OutputOverview>(HttpMethod.Get, O(project, folder) + "?q=" + Uri.EscapeDataString(q ?? "") + (type is null ? "" : "&type=" + Uri.EscapeDataString(type)), actingFor, null, ct);

    public Task<OutputPulled> OutputPulledAsync(string actingFor, string project, string folder, string id, CancellationToken ct = default) =>
        SendAsync<OutputPulled>(HttpMethod.Get, O(project, folder) + "/pulled?id=" + Uri.EscapeDataString(id), actingFor, null, ct);

    public Task<OutputDocument> OutputDocumentAsync(string actingFor, string project, string folder, string id, CancellationToken ct = default) =>
        SendAsync<OutputDocument>(HttpMethod.Get, O(project, folder) + "/document?id=" + Uri.EscapeDataString(id), actingFor, null, ct);

    public Task<OutputPointing> OutputPointingAsync(string actingFor, string project, string folder, string id, string by, string type, int offset = 0, int? limit = null, CancellationToken ct = default) =>
        SendAsync<OutputPointing>(HttpMethod.Get, O(project, folder) + "/pointing?id=" + Uri.EscapeDataString(id) + "&by=" + Uri.EscapeDataString(by) + "&type=" + Uri.EscapeDataString(type) + "&offset=" + offset + (limit is null ? "" : "&limit=" + limit), actingFor, null, ct);

    public Task<Standing> StandingAsync(string actingFor, string project, CancellationToken ct = default) =>
        SendAsync<Standing>(HttpMethod.Get, P(project) + "/standing", actingFor, null, ct);

    public Task<IReadOnlyList<Change>> ChangesAsync(string actingFor, string project, int? limit = null, CancellationToken ct = default) =>
        SendAsync<IReadOnlyList<Change>>(HttpMethod.Get, P(project) + "/changes" + (limit is null ? "" : "?limit=" + limit), actingFor, null, ct);

    public Task<EntityPulled> EntityPulledAsync(string actingFor, string project, string id, CancellationToken ct = default) =>
        SendAsync<EntityPulled>(HttpMethod.Get, P(project) + "/entity/pulled?id=" + Uri.EscapeDataString(id), actingFor, null, ct);

    public Task<EntityWritten> EntityWrittenAsync(string actingFor, string project, string id, CancellationToken ct = default) =>
        SendAsync<EntityWritten>(HttpMethod.Get, P(project) + "/entity/written?id=" + Uri.EscapeDataString(id), actingFor, null, ct);

    public Task<EntityDetail> EntityAsync(string actingFor, string project, string id, CancellationToken ct = default) =>
        SendAsync<EntityDetail>(HttpMethod.Get, P(project) + "/entity?id=" + Uri.EscapeDataString(id), actingFor, null, ct);

    public Task<IReadOnlyList<AuthorityFound>> AuthoritySearchAsync(string actingFor, string project, string q, int? limit = null, CancellationToken ct = default) =>
        SendAsync<IReadOnlyList<AuthorityFound>>(HttpMethod.Get, P(project) + "/authority-search?q=" + Uri.EscapeDataString(q) + (limit is null ? "" : "&limit=" + limit), actingFor, null, ct);

    public Task<FamilyList> FamiliesAsync(string actingFor, string project, int skip = 0, int? limit = null, CancellationToken ct = default) =>
        SendAsync<FamilyList>(HttpMethod.Get, P(project) + "/families?skip=" + skip + (limit is null ? "" : "&limit=" + limit), actingFor, null, ct);

    public Task<FamilyDetail> FamilyAsync(string actingFor, string project, string seed, string? also = null, CancellationToken ct = default) =>
        SendAsync<FamilyDetail>(HttpMethod.Get, P(project) + "/family?seed=" + Uri.EscapeDataString(seed) + (string.IsNullOrWhiteSpace(also) ? "" : "&also=" + Uri.EscapeDataString(also)), actingFor, null, ct);

    public Task<FamilyKept> SayOfFamilyAsync(string actingFor, string project, FamilySaying saying, CancellationToken ct = default) =>
        SendAsync<FamilyKept>(HttpMethod.Post, P(project) + "/family/say", actingFor, saying, ct);

    public Task<FamilyPlan> FamilyPlanAsync(string actingFor, string project, string seed, CancellationToken ct = default) =>
        SendAsync<FamilyPlan>(HttpMethod.Get, P(project) + "/family/plan?seed=" + Uri.EscapeDataString(seed), actingFor, null, ct);

    public Task<FamiliesHeld> FamiliesHeldAsync(string actingFor, string project, CancellationToken ct = default) =>
        SendAsync<FamiliesHeld>(HttpMethod.Get, P(project) + "/families/held", actingFor, null, ct);

    public Task<FamilyCarried> CarryOutFamilyAsync(string actingFor, string project, string seed, CancellationToken ct = default) =>
        SendAsync<FamilyCarried>(HttpMethod.Post, P(project) + "/family/carry-out", actingFor, new FamilyCarry(seed), ct);

    public Task<HelperState> AskHelperAsync(string actingFor, string project, HelperRequest request, CancellationToken ct = default) =>
        SendAsync<HelperState>(HttpMethod.Post, P(project) + "/family/ask", actingFor, request, ct);

    public Task<HelperState> HelperAskingAsync(string actingFor, string project, string family, CancellationToken ct = default) =>
        SendAsync<HelperState>(HttpMethod.Get, P(project) + "/family/asking?family=" + Uri.EscapeDataString(family), actingFor, null, ct);

    public Task<HelperPrompt> HelperPromptAsync(string actingFor, string project, string seed, bool check = false, bool renamedIsOne = true, CancellationToken ct = default) =>
        SendAsync<HelperPrompt>(HttpMethod.Get, P(project) + "/family/prompt?seed=" + Uri.EscapeDataString(seed) + "&check=" + (check ? "true" : "false") + "&renamedIsOne=" + (renamedIsOne ? "true" : "false"), actingFor, null, ct);

    public Task<ChecksSummary> ChecksAsync(string actingFor, string project, CancellationToken ct = default) =>
        SendAsync<ChecksSummary>(HttpMethod.Get, P(project) + "/checks", actingFor, null, ct);

    public Task<T> CheckListAsync<T>(string actingFor, string project, string check, CancellationToken ct = default) =>
        SendAsync<T>(HttpMethod.Get, P(project) + "/checks/" + Uri.EscapeDataString(check), actingFor, null, ct);

    public Task<PlaceDecision> PlaceDecisionAsync(string actingFor, string project, string id, string? find = null, string? ifind = null, CancellationToken ct = default) =>
        SendAsync<PlaceDecision>(HttpMethod.Get, P(project) + "/checks/places/decision?id=" + Uri.EscapeDataString(id) + (string.IsNullOrWhiteSpace(find) ? "" : "&find=" + Uri.EscapeDataString(find)) + (string.IsNullOrWhiteSpace(ifind) ? "" : "&ifind=" + Uri.EscapeDataString(ifind)), actingFor, null, ct);

    public Task<DeskMore> DeskMoreAsync(string actingFor, string project, long id, IEnumerable<string> uris, bool ask = false, CancellationToken ct = default) =>
        SendAsync<DeskMore>(ask ? HttpMethod.Post : HttpMethod.Get, P(project) + "/desk/" + id.ToString(System.Globalization.CultureInfo.InvariantCulture) + "/more?" + string.Join("&", uris.Select(u => "uris=" + Uri.EscapeDataString(u))), actingFor, null, ct);

    public Task<DeskQuestions> FitQuestionsAsync(string actingFor, string project, bool alone = false, int skip = 0, int? limit = null, bool all = false, CancellationToken ct = default) =>
        SendAsync<DeskQuestions>(HttpMethod.Get, P(project) + "/checks/work/questions?skip=" + Math.Max(0, skip).ToString(System.Globalization.CultureInfo.InvariantCulture) + (alone ? "&alone=true" : "") + (all ? "&all=true" : "")
            + (limit is { } l ? "&limit=" + l.ToString(System.Globalization.CultureInfo.InvariantCulture) : ""), actingFor, null, ct);

    public Task<DeskAnswersTaken> TakeFitAnswersAsync(string actingFor, string project, DeskAnswers answers, CancellationToken ct = default) =>
        SendAsync<DeskAnswersTaken>(HttpMethod.Post, P(project) + "/checks/work/answers", actingFor, answers, ct);

    public Task<WorkDecidedList> DecidedByWorkAsync(string actingFor, string project, int skip = 0, bool alone = false, CancellationToken ct = default) =>
        SendAsync<WorkDecidedList>(HttpMethod.Get, P(project) + "/checks/work?skip=" + Math.Max(0, skip).ToString(System.Globalization.CultureInfo.InvariantCulture) + (alone ? "&alone=true" : ""), actingFor, null, ct);

    public Task<CheckDone> CheckActAsync(string actingFor, string project, string act, object body, CancellationToken ct = default) =>
        SendAsync<CheckDone>(HttpMethod.Post, P(project) + "/checks/" + act, actingFor, body, ct);

    public Task<DeskCard> DeskCardAsync(string actingFor, string project, string? method = null, string? context = null, long after = 0, long? id = null, string? q = null, string? kind = null, string? just = null,
        bool look = false, bool stored = false, IEnumerable<string>? targets = null, string? survivor = null, string? by = null, CancellationToken ct = default, bool allRecords = false)
    {
        var query = new List<string>();
        if (allRecords) query.Add("allRecords=true");
        void Add(string name, string? value) { if (!string.IsNullOrWhiteSpace(value)) query.Add(name + "=" + Uri.EscapeDataString(value)); }
        Add("method", method); Add("context", context); Add("q", q); Add("kind", kind); Add("just", just); Add("survivor", survivor); Add("by", by);
        if (after > 0) query.Add("after=" + after);
        if (id is { } one) query.Add("id=" + one);
        if (look) query.Add("look=true");
        if (stored) query.Add("stored=true");
        foreach (var t in targets ?? []) Add("targets", t);
        return SendAsync<DeskCard>(HttpMethod.Get, P(project) + "/desk" + (query.Count == 0 ? "" : "?" + string.Join('&', query)), actingFor, null, ct);
    }

    public Task<DeskDone> DeskActAsync(string actingFor, string project, long id, string act, DeskAct? said = null, CancellationToken ct = default) =>
        SendAsync<DeskDone>(HttpMethod.Post, P(project) + "/desk/" + id + "/" + act, actingFor, said ?? new DeskAct(), ct);

    public Task<DeskQuestions> DeskQuestionAsync(string actingFor, string project, long id, CancellationToken ct = default) =>
        SendAsync<DeskQuestions>(HttpMethod.Get, P(project) + "/desk/" + id + "/question", actingFor, null, ct);

    public Task<DeskQuestions> DeskQuestionsAsync(string actingFor, string project, string? method = null, string? context = null, long after = 0, int? limit = null, bool all = false, CancellationToken ct = default)
    {
        var query = new List<string>();
        if (!string.IsNullOrWhiteSpace(method)) query.Add("method=" + Uri.EscapeDataString(method));
        if (!string.IsNullOrWhiteSpace(context)) query.Add("context=" + Uri.EscapeDataString(context));
        if (after > 0) query.Add("after=" + after);
        if (limit is { } most) query.Add("limit=" + most);
        if (all) query.Add("all=true");
        return SendAsync<DeskQuestions>(HttpMethod.Get, P(project) + "/desk/questions" + (query.Count > 0 ? "?" + string.Join("&", query) : ""), actingFor, null, ct);
    }

    public Task<DeskAnswersTaken> TakeDeskAnswersAsync(string actingFor, string project, DeskAnswers answers, CancellationToken ct = default) =>
        SendAsync<DeskAnswersTaken>(HttpMethod.Post, P(project) + "/desk/answers", actingFor, answers, ct);

    public Task<DeskAdvice> AskDeskHelperAsync(string actingFor, string project, long id, CancellationToken ct = default) =>
        SendAsync<DeskAdvice>(HttpMethod.Post, P(project) + "/desk/" + id + "/ask-helper", actingFor, new { }, ct);

    public Task<SetAside> SetAsideAsync(string actingFor, string project, CancellationToken ct = default) =>
        SendAsync<SetAside>(HttpMethod.Get, P(project) + "/set-aside", actingFor, null, ct);

    public Task<Variants> VariantsAsync(string actingFor, string project, string seed, CancellationToken ct = default) =>
        SendAsync<Variants>(HttpMethod.Get, P(project) + "/variants?seed=" + Uri.EscapeDataString(seed), actingFor, null, ct);

    public Task<Done> ClusterAsync(string actingFor, string project, Cluster cluster, CancellationToken ct = default) =>
        SendAsync<Done>(HttpMethod.Post, P(project) + "/variants/cluster", actingFor, cluster, ct);

    public Task<ByHand> ByHandAsync(string actingFor, string project, string? by = null, int skip = 0, bool differing = false, CancellationToken ct = default) =>
        SendAsync<ByHand>(HttpMethod.Get, P(project) + "/by-hand?skip=" + skip + (by is null ? "" : "&by=" + Uri.EscapeDataString(by)) + (differing ? "&differing=true" : ""), actingFor, null, ct);

    public Task<Findings> FindingsAsync(string actingFor, string project, string? status = null, CancellationToken ct = default) =>
        SendAsync<Findings>(HttpMethod.Get, P(project) + "/findings" + (string.IsNullOrWhiteSpace(status) ? "" : "?status=" + Uri.EscapeDataString(status)), actingFor, null, ct);

    public Task<Done> SetFindingStatusAsync(string actingFor, string project, FindingStatus status, CancellationToken ct = default) =>
        SendAsync<Done>(HttpMethod.Post, P(project) + "/findings/status", actingFor, status, ct);

    public Task<FindingsSent> SendOpenFindingsAsync(string actingFor, string project, CancellationToken ct = default) =>
        SendAsync<FindingsSent>(HttpMethod.Post, P(project) + "/findings/send", actingFor, null, ct);

    public Task<Done> UnjoinNameAsync(string actingFor, string project, string name, CancellationToken ct = default) =>
        SendAsync<Done>(HttpMethod.Post, P(project) + "/findings/unjoin", actingFor, new NameToUnjoin(name), ct);

    public Task<JsonElement> OverridesAsync(string actingFor, string project, CancellationToken ct = default) =>
        SendAsync<JsonElement>(HttpMethod.Get, P(project) + "/overrides", actingFor, null, ct);

    public Task<Comparison> CompareAsync(string actingFor, string project, IEnumerable<string> ids, CancellationToken ct = default) =>
        SendAsync<Comparison>(HttpMethod.Get, P(project) + "/comparison?ids=" + Uri.EscapeDataString(string.Join(",", ids)), actingFor, null, ct);

    public Task<Done> MergeAsync(string actingFor, string project, MergeMany merge, CancellationToken ct = default) =>
        SendAsync<Done>(HttpMethod.Post, P(project) + "/merges", actingFor, merge, ct);

    public Task<Done> EntityActAsync(string actingFor, string project, string act, object body, CancellationToken ct = default) =>
        SendAsync<Done>(HttpMethod.Post, P(project) + "/entity/" + act, actingFor, body, ct);

    public Task<Page<EntitySummary>> EntitiesAsync(string actingFor, string project, string? q = null, string? status = null, string? @class = null, string? after = null, int? limit = null, bool clues = false, CancellationToken ct = default)
    {
        var query = new List<string>();
        if (!string.IsNullOrWhiteSpace(q)) query.Add("q=" + Uri.EscapeDataString(q));
        if (status is not null) query.Add("status=" + Uri.EscapeDataString(status));
        if (@class is not null) query.Add("class=" + Uri.EscapeDataString(@class));
        if (after is not null) query.Add("after=" + Uri.EscapeDataString(after));
        if (limit is not null) query.Add("limit=" + limit);
        if (clues) query.Add("clues=true");
        return SendAsync<Page<EntitySummary>>(HttpMethod.Get, P(project) + "/entities" + (query.Count > 0 ? "?" + string.Join("&", query) : ""), actingFor, null, ct);
    }

    public Task<IReadOnlyList<EntityCount>> EntityCountsAsync(string actingFor, string project, CancellationToken ct = default) =>
        SendAsync<IReadOnlyList<EntityCount>>(HttpMethod.Get, P(project) + "/entity-counts", actingFor, null, ct);

    public Task<SearchResults> SearchAsync(string actingFor, string project, string q, CancellationToken ct = default) =>
        SendAsync<SearchResults>(HttpMethod.Get, P(project) + "/search?q=" + Uri.EscapeDataString(q), actingFor, null, ct);

    public Task<NewProjectOffer> NewProjectOfferAsync(string actingFor, CancellationToken ct = default) => SendAsync<NewProjectOffer>(HttpMethod.Get, "v1/new-project", actingFor, null, ct);

    public async Task<ProjectStarted?> StartProjectAsync(string actingFor, ProjectFromExport request, Stream? file, bool dryRun = false, CancellationToken ct = default, ConfirmedReadings? readings = null)
    {
        var query = new List<string> { "project=" + Uri.EscapeDataString(request.Project), "name=" + Uri.EscapeDataString(request.Name) };
        void Add(string name, string? value) { if (!string.IsNullOrWhiteSpace(value)) query.Add(name + "=" + Uri.EscapeDataString(value)); }
        Add("base", request.Base); Add("description", request.Description); Add("home", request.Home); Add("file", request.File); Add("export", request.Export);
        foreach (var export in request.Exports ?? []) Add("export", export);
        foreach (var system in request.Systems ?? []) Add("system", system);
        if (dryRun) query.Add("dryRun=true");
        return await SendFileAsync<ProjectStarted>("v1/projects/from-export?" + string.Join("&", query), actingFor, file, dryRun, ct, readings);
    }

    private static string ReadingQuery(string file, string? system, string? project) =>
        "?file=" + Uri.EscapeDataString(file) + (string.IsNullOrWhiteSpace(system) ? "" : "&system=" + Uri.EscapeDataString(system)) + (string.IsNullOrWhiteSpace(project) ? "" : "&project=" + Uri.EscapeDataString(project));

    public Task<FileReading> IncomingReadingAsync(string actingFor, string file, string? system, string? project = null, CancellationToken ct = default) =>
        SendAsync<FileReading>(HttpMethod.Get, "v1/incoming/reading" + ReadingQuery(file, system, project), actingFor, null, ct);

    public Task<ReadingTrial> TryIncomingReadingAsync(string actingFor, string file, string? system, string? project, ReadingChoices reading, CancellationToken ct = default) =>
        SendAsync<ReadingTrial>(HttpMethod.Post, "v1/incoming/reading/try" + ReadingQuery(file, system, project), actingFor, reading, ct);

    public Task<FileReading> SourceReadingAsync(string actingFor, string project, string system, CancellationToken ct = default) =>
        SendAsync<FileReading>(HttpMethod.Get, P(project) + "/sources/" + Uri.EscapeDataString(system) + "/reading", actingFor, null, ct);

    public Task<ReadingTrial> TrySourceReadingAsync(string actingFor, string project, string system, ReadingChoices reading, CancellationToken ct = default) =>
        SendAsync<ReadingTrial>(HttpMethod.Post, P(project) + "/sources/" + Uri.EscapeDataString(system) + "/reading/try", actingFor, reading, ct);

    public Task<ExportAdded> ChangeSourceReadingAsync(string actingFor, string project, string system, ReadingChoices reading, CancellationToken ct = default) =>
        SendAsync<ExportAdded>(HttpMethod.Put, P(project) + "/sources/" + Uri.EscapeDataString(system) + "/reading", actingFor, reading, ct);

    public async Task<ExportFile> SendIncomingAsync(string actingFor, string fileName, Stream file, string? project = null, bool marcOnly = false, CancellationToken ct = default) =>
        (await SendFileAsync<ExportFile>("v1/incoming?file=" + Uri.EscapeDataString(fileName) + (project is null ? "" : "&project=" + Uri.EscapeDataString(project)) + (marcOnly ? "&marcOnly=true" : ""), actingFor, file, false, ct))!;

    public Task<ProjectExports> ProjectExportsAsync(string actingFor, string project, CancellationToken ct = default) =>
        SendAsync<ProjectExports>(HttpMethod.Get, P(project) + "/exports", actingFor, null, ct);

    public Task<ExportAdded?> AddExportAsync(string actingFor, string project, string? system, string? fileName, IReadOnlyList<string>? exports, Stream? file, bool dryRun = false, CancellationToken ct = default, ReadingChoices? reading = null)
    {
        var query = new List<string>();
        void Add(string name, string? value) { if (!string.IsNullOrWhiteSpace(value)) query.Add(name + "=" + Uri.EscapeDataString(value)); }
        Add("system", system); Add("file", fileName);
        foreach (var export in exports ?? []) Add("export", export);
        if (dryRun) query.Add("dryRun=true");
        return SendFileAsync<ExportAdded>(P(project) + "/exports" + (query.Count > 0 ? "?" + string.Join("&", query) : ""), actingFor, file, dryRun, ct, reading);
    }

    /// <summary>
    /// A POST whose body, where there is one, is a file sent as it is read; or, where no file is sent, the readings confirmed
    /// for files that wait, as JSON. Null where the back end answers that nothing was made (204).
    /// </summary>
    private async Task<T?> SendFileAsync<T>(string address, string actingFor, Stream? file, bool dryRun, CancellationToken ct, object? readings = null) where T : class
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, address);
        message.Headers.Add(ActingForHeader, actingFor);
        if (file is null && readings is not null) message.Content = JsonContent.Create(readings, readings.GetType(), options: Json);
        if (file is not null && !dryRun)
        {
            // the export as a stream: sent as it is read, in pieces, and never held whole. The back end is asked first whether it
            // will take it (Expect: 100-continue), so a refusal comes before the sending and not after it
            message.Content = new StreamContent(file, 1 << 16);
            message.Content.Headers.ContentType = new("application/octet-stream");
            message.Headers.ExpectContinue = true;
        }
        HttpResponseMessage response;
        // the sending of a large export takes as long as it takes: the client's own limit of time is for the other calls
        try { response = await (_sending ?? http).SendAsync(message, HttpCompletionOption.ResponseHeadersRead, ct); }
        catch (HttpRequestException unreachable) { throw new AlignmentApiException(0, "The back end did not answer, or the sending broke off.", unreachable); }
        using (response)
        {
            if (response.StatusCode == System.Net.HttpStatusCode.NoContent) return null;
            if (response.IsSuccessStatusCode) return (await response.Content.ReadFromJsonAsync<T>(Json, ct))!;
            Problem? problem = null;
            try { problem = await response.Content.ReadFromJsonAsync<Problem>(Json, ct); } catch (JsonException) { } catch (NotSupportedException) { }
            throw new AlignmentApiException(response.StatusCode, problem?.Detail ?? problem?.Title ?? $"The back end answered {(int)response.StatusCode}.");
        }
    }

    public Task<IReadOnlyList<JobKind>> JobKindsAsync(CancellationToken ct = default) => SendAsync<IReadOnlyList<JobKind>>(HttpMethod.Get, "v1/job-kinds", null, null, ct);

    public Task<Job> AskAsync(string actingFor, JobRequest request, CancellationToken ct = default) => SendAsync<Job>(HttpMethod.Post, "v1/jobs", actingFor, request, ct);

    public Task<Job> JobAsync(string actingFor, string id, CancellationToken ct = default) => SendAsync<Job>(HttpMethod.Get, $"v1/jobs/{Uri.EscapeDataString(id)}", actingFor, null, ct);

    public Task<Page<Job>> JobsAsync(string actingFor, string? project = null, string? state = null, string? before = null, int? limit = null, CancellationToken ct = default)
    {
        var query = new List<string>();
        if (project is not null) query.Add("project=" + Uri.EscapeDataString(project));
        if (state is not null) query.Add("state=" + Uri.EscapeDataString(state));
        if (before is not null) query.Add("before=" + Uri.EscapeDataString(before));
        if (limit is not null) query.Add("limit=" + limit);
        return SendAsync<Page<Job>>(HttpMethod.Get, "v1/jobs" + (query.Count > 0 ? "?" + string.Join("&", query) : ""), actingFor, null, ct);
    }

    public Task<IReadOnlyList<JobLine>> LinesAsync(string actingFor, string id, int after = 0, int? limit = null, CancellationToken ct = default) =>
        SendAsync<IReadOnlyList<JobLine>>(HttpMethod.Get, $"v1/jobs/{Uri.EscapeDataString(id)}/lines?after={after}{(limit is null ? "" : "&limit=" + limit)}", actingFor, null, ct);

    public Task<Job> StopAsync(string actingFor, string id, CancellationToken ct = default) => SendAsync<Job>(HttpMethod.Post, $"v1/jobs/{Uri.EscapeDataString(id)}/stop", actingFor, null, ct);
}
