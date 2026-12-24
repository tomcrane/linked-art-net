using System.Text.Json;
using System.Text.RegularExpressions;
using LinkedArtNet.Alignment.Import;
using LinkedArtNet.Alignment.Reconciliation;
using LinkedArtNet.Alignment.Store;
using Wire = LinkedArtNet.Alignment.Client;

namespace LinkedArtNet.Alignment.Api;

/// <summary>
/// PROJECTS (the API split, piece 3, 2026-12-08): a project's figures, rules, members, runs and recent changes, and the making of
/// one. What the workbench's Projects, Overview and Members pages show and do; any other application the same way.
/// </summary>
public static partial class ProjectEndpoints
{
    /// <summary>A dry run of the rules ("shadow") is kept as a run too, and decides nothing: told by its manifest.</summary>
    internal static bool IsDry(Run run) => run.ManifestJson?.Contains("\"shadow\"", StringComparison.Ordinal) == true;

    [GeneratedRegex("^[a-z0-9][a-z0-9-]{0,40}$")] internal static partial Regex ProjectKey();

    /// <summary>The sets of rules a project may start from, by name: what the toolkit knows of a format or a system, and nothing of any one collection unless it says so.</summary>
    public static readonly IReadOnlyList<(string Name, string About, Func<ProjectManifest> Rules)> StartingRules =
    [
        ("none", "No rules: a name from any field may be a person, a body, a place or a subject, no field is read as made of parts, and every authority file loaded is asked.", () => new ProjectManifest()),
        ("marc", "MARC bibliographic records: which fields name people, bodies, meetings, places and subjects, and how each is read. Nothing of any one collection.", MarcKnowledge.Manifest),
        ("pmc-library", "The Paul Mellon Centre library's own export: its fields and its conventions. One library's rules, kept as the worked example they were written for.", () => ProjectManifest.PmcDefault),
    ];

    internal static IResult Refuse(int status, string title, string detail) => Results.Problem(detail: detail, statusCode: status, title: title);
    internal static Caller CallerOf(HttpContext http) => (Caller)http.Items[typeof(Caller)]!;
    internal static IResult NoPerson() => Refuse(StatusCodes.Status400BadRequest, "No person named", $"Say which person the request is made for: \"{Wire.AlignmentClient.ActingForHeader}: <login>\".");
    private static IResult NoProject(string project) => Refuse(StatusCodes.Status404NotFound, "No such project", $"There is no project \"{project}\".");

    /// <summary>The project and the person's role in it, when they have at least the role needed; else what to answer.</summary>
    internal static async Task<(Project? Project, string Role, IResult? Refused)> InAsync(HttpContext http, Access access, IAlignmentStore store, string project, string needed, CancellationToken ct)
    {
        if (CallerOf(http).Login is not { } login) return (null, "", NoPerson());
        if (await store.GetProjectAsync(project, ct) is not { } found || await access.RoleAsync(found.Dataset, login, ct) is not { } role) return (null, "", NoProject(project));
        if (!ProjectRole.Covers(role, needed)) return (null, "", Refuse(StatusCodes.Status403Forbidden, "Not allowed", $"That needs the role \"{needed}\" in the project; {login} is \"{role}\"."));
        return (found, role, null);
    }

    // The gazetteer's nations and countries. Reading them takes some 50 s (the store reads every place) and they change only
    // with a load of the gazetteer, so the list is KEPT IN A FILE on this machine (the owner, 2026-12-23: "it's stable") and read
    // from the store again only when the file is missing, unreadable or older than HomePlacesKeptFor. Delete the file to have it
    // read afresh, as after a new edition of the gazetteer is loaded. The back end begins as it starts, so a page seldom waits.
    internal static string? HomePlacesFile { get; set; }
    private static readonly TimeSpan HomePlacesKeptFor = TimeSpan.FromDays(90);
    private static Task<IReadOnlyList<Wire.HomePlace>>? _homePlaces;
    private static readonly object HomeLock = new();
    private static readonly JsonSerializerOptions HomeJson = new(JsonSerializerDefaults.Web) { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private sealed record HomePlacesKept(DateTimeOffset Read, string Source, List<Wire.HomePlace> Places);

    internal static Task<IReadOnlyList<Wire.HomePlace>> HomePlacesAsync(IAlignmentStore store, CancellationToken ct = default)
    {
        lock (HomeLock)
        {
            if (_homePlaces is { IsFaulted: false, IsCanceled: false } kept && !(kept.IsCompletedSuccessfully && kept.Result.Count == 0)) return kept;
            return _homePlaces = Task.Run(async () =>
            {
                if (HomePlacesFromFile() is { } onFile) return onFile;
                IReadOnlyList<Wire.HomePlace> read = [.. (await store.HomePlacesAsync(null, CancellationToken.None)).Select(h => new Wire.HomePlace(h.Name, h.Kind, h.Within))];
                // an empty list (no gazetteer loaded) is not kept: the next asking looks again
                if (read.Count > 0 && HomePlacesFile is { } file)
                    try
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                        await File.WriteAllTextAsync(file, JsonSerializer.Serialize(new HomePlacesKept(DateTimeOffset.UtcNow, "The Getty Thesaurus of Geographic Names, as loaded in this store: its nations and the countries within them, by the name the chains of its places write.", [.. read]), HomeJson));
                    }
                    catch (Exception e) when (e is IOException or UnauthorizedAccessException) { /* a list that cannot be kept is read again next start */ }
                return read;
            });
        }
    }

    private static IReadOnlyList<Wire.HomePlace>? HomePlacesFromFile()
    {
        try
        {
            if (HomePlacesFile is not { } file || !File.Exists(file)) return null;
            var kept = JsonSerializer.Deserialize<HomePlacesKept>(File.ReadAllText(file), HomeJson);
            return kept is { Places.Count: > 0 } && DateTimeOffset.UtcNow - kept.Read < HomePlacesKeptFor ? kept.Places : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { return null; }
    }

    /// <summary>
    /// A home as the gazetteer writes it: a nation or a country by the list's own name, anything else a home may be by the
    /// gazetteer's name for it; refused where the gazetteer has none of the name. With no gazetteer loaded there is nothing to
    /// hold it against, and it is kept as given.
    /// </summary>
    internal static async Task<(string Home, IResult? Refused)> HomeAsync(IAlignmentStore store, string home, CancellationToken ct)
    {
        if ((await HomePlacesAsync(store, ct)) is not { Count: > 0 } listed) return (home, null);
        IReadOnlyList<string> known = listed.FirstOrDefault(h => string.Equals(h.Name, home.Trim(), StringComparison.OrdinalIgnoreCase)) is { } one ? [one.Name] : [.. (await store.HomePlacesAsync(home, ct)).Select(h => h.Name)];
        if (known.Count == 0) return (home, Refuse(StatusCodes.Status400BadRequest, "Not a place to call home", $"The gazetteer has no nation, country, state, province or region named \"{home}\". Give it as the gazetteer writes it (\"United Kingdom\", \"England\", \"France\"); GET /v1/home-places lists the nations and countries."));
        return (known[0], null);
    }

    private static Wire.ProjectRules RulesOf(Project project, string? compareWith)
    {
        var manifest = ProjectManifest.FromJson(project.ManifestJson);
        IReadOnlyList<string>? differences = null;
        if (compareWith is not null && StartingRules.FirstOrDefault(s => s.Name == compareWith) is { Rules: not null } starting)
            differences = manifest.Differences(starting.Rules(), "the project's rules", $"the starting rules \"{compareWith}\"");
        return new(JsonDocument.Parse(manifest.ToJson()).RootElement.Clone(), project.ManifestJson is not null, project.UpdatedAt, compareWith is null || differences is null ? null : compareWith, differences);
    }

    public static void Map(RouteGroupBuilder v1)
    {
        // ---- the person a request is made for ---------------------------------------------------------------------------
        v1.MapGet("/me", async (HttpContext http, Access access, IAlignmentStore store, CancellationToken ct) =>
        {
            if (CallerOf(http).Login is not { } login) return NoPerson();
            await store.UpsertUserAsync(login, null, ct);
            return Results.Ok(new Wire.Person(login, access.IsOwner(login)));
        })
        .WithName("GetMe").WithTags("People").WithSummary("The person a request is made for")
        .WithDescription("Whether the person named in X-Acting-For owns the back end (and so every project, and may make one). The back end records the person the first time it is asked: a front end asks this when someone signs in.")
        .Produces<Wire.Person>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized);

        // ---- making a project -------------------------------------------------------------------------------------------
        v1.MapGet("/starting-rules", () => Results.Ok(StartingRules.Select(s => new Wire.StartingRules(s.Name, s.About)).ToList()))
        .WithName("ListStartingRules").WithTags("Projects").WithSummary("The sets of rules a project may start from")
        .WithDescription("Each by name, with what it knows. A project is made with one, and its rules may be replaced by one later; what a person has said of the project's families of names, its output and the shape of its addresses is kept.")
        .Produces<List<Wire.StartingRules>>().ProducesProblem(StatusCodes.Status401Unauthorized);

        v1.MapPost("/projects", async (Wire.NewProject request, HttpContext http, Access access, IAlignmentStore store, CancellationToken ct) =>
        {
            if (CallerOf(http).Login is not { } login) return NoPerson();
            if (!access.IsOwner(login)) return Refuse(StatusCodes.Status403Forbidden, "Not allowed", "A project is made by an owner of the back end.");
            var key = (request.Project ?? "").Trim();
            if (!ProjectKey().IsMatch(key)) return Refuse(StatusCodes.Status400BadRequest, "Not a project key", "A project's key is lower-case letters, digits and hyphens, beginning with a letter or digit, 41 characters at most. It never changes.");
            if (string.IsNullOrWhiteSpace(request.Name)) return Refuse(StatusCodes.Status400BadRequest, "No name", "Give the project a name, for people.");
            if (!Uri.TryCreate(request.Base, UriKind.Absolute, out var address) || address.Scheme is not ("http" or "https"))
                return Refuse(StatusCodes.Status400BadRequest, "Not an address", "\"base\" is the address the project's entities are minted under: an absolute http or https address.");
            var startFrom = string.IsNullOrWhiteSpace(request.StartFrom) ? "none" : request.StartFrom;
            if (StartingRules.FirstOrDefault(s => s.Name == startFrom) is not { Rules: not null } starting)
                return Refuse(StatusCodes.Status400BadRequest, "No such starting rules", $"\"{startFrom}\" is not a set of starting rules (there are: {string.Join(", ", StartingRules.Select(s => s.Name))}).");
            if (await store.GetProjectAsync(key, ct) is not null) return Refuse(StatusCodes.Status409Conflict, "The key is taken", $"There is already a project \"{key}\".");
            var now = DateTimeOffset.UtcNow;
            var made = new Project(key, request.Name.Trim(), string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(), address.ToString(), starting.Rules().ToJson(), now, now);
            await store.UpsertProjectAsync(made, ct);
            return Results.Created($"/v1/projects/{key}", new Wire.ProjectSummary(made.Dataset, made.Name, made.Description, made.IdentifierBase, ProjectRole.Owner));
        })
        .WithName("MakeProject").WithTags("Projects").WithSummary("Make a project")
        .WithDescription("An owner of the back end makes a project: its key (which never changes), its name, the address its entities are minted under, and the rules it starts from. It has no members but the owners until some are added.")
        .Produces<Wire.ProjectSummary>(StatusCodes.Status201Created).ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status409Conflict);

        // ---- one project ------------------------------------------------------------------------------------------------
        v1.MapGet("/projects/{project}", async (string project, bool? figures, HttpContext http, Access access, IAlignmentStore store, CancellationToken ct) =>
        {
            var (p, role, refused) = await InAsync(http, access, store, project, ProjectRole.Reviewer, ct);
            if (refused is not null) return refused;
            // the figures are counted over the whole project and cost most of a second on a large one; a page that wants only the project's
            // name and the person's role says so and is spared them (timed 2026-12-12: the workbench asked for them on every page, 0.66 s
            // of each of pmc-2026's, where only the project's front page shows them)
            var counts = figures == false ? new StoreCounts(0, 0, 0, 0, 0, 0, 0) : await store.CountsAsync(p!.Dataset, ct);
            IReadOnlyList<ContextMethodCount> queue = figures == false ? [] : await store.QueueCountsAsync(p!.Dataset, DecisionMethod.Queued, ct);
            return Results.Ok(new Wire.ProjectDetail(p!.Dataset, p.Name, p.Description, p.IdentifierBase, role, p.ManifestJson is not null, p.CreatedAt, p.UpdatedAt,
                new(counts.Entities, counts.SourceStrings, counts.Decided, counts.Unresolved, counts.Overrides, counts.Runs, counts.AuthorityRecords),
                [.. queue.Select(q => new Wire.QueueCount(q.Context, q.Count))]));
        })
        .WithName("GetProject").WithTags("Projects").WithSummary("A project, with its figures and what waits for a person")
        .WithDescription("The project, the person's role in it, how much it holds, and how many names wait at the desk in each context. With \"figures=false\" the counting is skipped: the figures are then all 0 and the queue empty, and the answer is quick.")
        .Produces<Wire.ProjectDetail>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status404NotFound);

        v1.MapGet("/projects/{project}/rules", async (string project, string? compareWith, HttpContext http, Access access, IAlignmentStore store, CancellationToken ct) =>
        {
            var (p, _, refused) = await InAsync(http, access, store, project, ProjectRole.Reviewer, ct);
            if (refused is not null) return refused;
            if (compareWith is not null && StartingRules.All(s => s.Name != compareWith))
                return Refuse(StatusCodes.Status400BadRequest, "No such starting rules", $"\"{compareWith}\" is not a set of starting rules (there are: {string.Join(", ", StartingRules.Select(s => s.Name))}).");
            return Results.Ok(RulesOf(p!, compareWith));
        })
        .WithName("GetProjectRules").WithTags("Projects").WithSummary("A project's rules")
        .WithDescription("How the project's records are read and its names matched: its manifest, whole. With \"compareWith\", also how it differs from a set of starting rules, in words.")
        .Produces<Wire.ProjectRules>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status404NotFound);

        // what is read so far: a page is not kept waiting for the reading that follows a start
        v1.MapGet("/home-places", (IAlignmentStore store) => HomePlacesAsync(store) is { IsCompletedSuccessfully: true } read ? Results.Ok(read.Result) : Results.Ok(Array.Empty<Wire.HomePlace>()))
        .WithName("ListHomePlaces").WithTags("Projects").WithSummary("The places a project may call home")
        .WithDescription("The nations of the gazetteer (the Getty Thesaurus of Geographic Names) and the countries within them, each by the name the gazetteer writes in the chains of its places (\"Germany\"), with its kind and what it is within: what a front end offers when a person says where a project's home is (`homePlace` in its rules). Empty when no gazetteer is loaded, and for a minute after the back end first starts, while the list is read; it is then kept in a file on the back end's machine for 90 days. A project's rules are refused a home the gazetteer does not have as a nation, a country, a continent, a state, a province, an island group or a general region.")
        .Produces<List<Wire.HomePlace>>().ProducesProblem(StatusCodes.Status401Unauthorized);

        v1.MapPut("/projects/{project}/rules", async (string project, Wire.RulesChange change, HttpContext http, Access access, IAlignmentStore store, CancellationToken ct) =>
        {
            var (p, _, refused) = await InAsync(http, access, store, project, ProjectRole.Operator, ct);
            if (refused is not null) return refused;
            var before = ProjectManifest.FromJson(p!.ManifestJson);
            ProjectManifest rules;
            if (change.StartFrom is { Length: > 0 } startFrom)
            {
                if (change.Rules is not null) return Refuse(StatusCodes.Status400BadRequest, "One or the other", "Give \"rules\" or \"startFrom\", not both.");
                if (StartingRules.FirstOrDefault(s => s.Name == startFrom) is not { Rules: not null } starting)
                    return Refuse(StatusCodes.Status400BadRequest, "No such starting rules", $"\"{startFrom}\" is not a set of starting rules (there are: {string.Join(", ", StartingRules.Select(s => s.Name))}).");
                // what a person has said of the project (its families of names, its output, the shape of its addresses) is the project's own and stays
                rules = starting.Rules() with { Families = before.Families, Addresses = before.Addresses };
                if (before.Output.Count > 0) rules = rules with { Output = before.Output };
            }
            else if (change.Rules is { ValueKind: JsonValueKind.Object } given)
            {
                try { rules = ProjectManifest.FromJson(given.GetRawText()); }
                catch (JsonException wrong) { return Refuse(StatusCodes.Status400BadRequest, "Not rules", "The rules cannot be read: " + wrong.Message); }
            }
            else return Refuse(StatusCodes.Status400BadRequest, "Nothing to save", "Give \"rules\" (the rules whole, an object) or \"startFrom\" (the name of a set of starting rules).");
            // where home is, when it is newly said, must be a place the gazetteer has, written as it writes it: the rules and the
            // checks look for the words in a place's chain, and "UK" or "Britain" would match nothing and say nothing of it (the
            // owner, 2026-12-23: "it shouldn't be free-text"). With no gazetteer loaded there is nothing to hold it against.
            if (rules.HomePlace is { Length: > 0 } home && !string.Equals(home, before.HomePlace, StringComparison.Ordinal))
            {
                var (known, notKnown) = await HomeAsync(store, home, ct);
                if (notKnown is not null) return notKnown;
                rules = rules with { HomePlace = known };
            }
            var saved = p with { ManifestJson = rules.ToJson(), UpdatedAt = DateTimeOffset.UtcNow };
            await store.UpsertProjectAsync(saved, ct);
            return Results.Ok(RulesOf(saved, null));
        })
        .WithName("SaveProjectRules").WithTags("Projects").WithSummary("Save a project's rules")
        .WithDescription("Replaces the project's rules: with the rules given whole, or with a set of starting rules by name (what a person has said of its families of names, its output and its addresses is then kept). The rules hold for what is read and matched from then on; nothing already decided is changed.")
        .Produces<Wire.ProjectRules>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound);

        // ---- members ----------------------------------------------------------------------------------------------------
        v1.MapGet("/projects/{project}/members", async (string project, HttpContext http, Access access, IAlignmentStore store, CancellationToken ct) =>
        {
            var (p, _, refused) = await InAsync(http, access, store, project, ProjectRole.Owner, ct);
            if (refused is not null) return refused;
            return Results.Ok((await store.MembershipsAsync(p!.Dataset, ct)).Select(m => new Wire.Member(m.Login, m.Role, m.AddedAt)).ToList());
        })
        .WithName("ListMembers").WithTags("Projects").WithSummary("A project's members")
        .WithDescription("Who has a role in the project, and which. For the project's owners. The owners of the back end own every project and are not listed.")
        .Produces<List<Wire.Member>>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound);

        v1.MapPut("/projects/{project}/members/{login}", async (string project, string login, Wire.MemberRole body, HttpContext http, Access access, IAlignmentStore store, CancellationToken ct) =>
        {
            var (p, _, refused) = await InAsync(http, access, store, project, ProjectRole.Owner, ct);
            if (refused is not null) return refused;
            login = login.Trim();
            if (login.Length is 0 or > 60) return Refuse(StatusCodes.Status400BadRequest, "Not a login", "A login is 1 to 60 characters.");
            if (!ProjectRole.All.Contains(body.Role)) return Refuse(StatusCodes.Status400BadRequest, "No such role", $"A role is one of: {string.Join(", ", ProjectRole.All)}.");
            await store.UpsertUserAsync(login, null, ct);
            await store.SetMembershipAsync(p!.Dataset, login, body.Role, ct);
            var member = (await store.MembershipsAsync(p.Dataset, ct)).First(m => string.Equals(m.Login, login, StringComparison.Ordinal));
            return Results.Ok(new Wire.Member(member.Login, member.Role, member.AddedAt));
        })
        .WithName("SetMember").WithTags("Projects").WithSummary("Give a person a role in a project")
        .WithDescription("Adds the person as a member with the role, or changes the role of one who is. The person need not have signed in yet.")
        .Produces<Wire.Member>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound);

        v1.MapDelete("/projects/{project}/members/{login}", async (string project, string login, HttpContext http, Access access, IAlignmentStore store, CancellationToken ct) =>
        {
            var (p, _, refused) = await InAsync(http, access, store, project, ProjectRole.Owner, ct);
            if (refused is not null) return refused;
            await store.RemoveMembershipAsync(p!.Dataset, login, ct);
            return Results.NoContent();
        })
        .WithName("RemoveMember").WithTags("Projects").WithSummary("Take a person's role in a project away")
        .WithDescription("The person is no longer a member. What they decided stays, with their name on it. Removing someone who is not a member changes nothing and is not an error.")
        .Produces(StatusCodes.Status204NoContent).ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound);

        // ---- what has happened in it ------------------------------------------------------------------------------------
        v1.MapGet("/projects/{project}/runs", async (string project, int? limit, HttpContext http, Access access, IAlignmentStore store, CancellationToken ct) =>
        {
            var (p, _, refused) = await InAsync(http, access, store, project, ProjectRole.Reviewer, ct);
            if (refused is not null) return refused;
            return Results.Ok((await store.RunsAsync(p!.Dataset, Math.Clamp(limit ?? 20, 1, 200), ct)).Select(r => new Wire.Run(r.Id, r.StartedAt, r.FinishedAt, r.Report, IsDry(r))).ToList());
        })
        .WithName("ListRuns").WithTags("Projects").WithSummary("A project's runs, the latest first")
        .WithDescription("Each time the project's names were matched automatically: when, and what it did in a sentence. At most \"limit\" (20 unless said; 200 at most).")
        .Produces<List<Wire.Run>>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status404NotFound);

        v1.MapGet("/projects/{project}/standing", async (string project, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, CancellationToken ct) =>
        {
            var (p, _, refused) = await InAsync(http, access, store, project, ProjectRole.Reviewer, ct);
            if (refused is not null) return refused;
            var context = (await projects.GetAsync(p!.Dataset, ct))!;
            var s = await store.StandingAsync(p.Dataset, 8, ct);
            // what has happened since the names were last matched: the journey is not walked once (the owner, 2026-12-14: "in a real
            // project is that something that only happens once?"). A family's saying saves the rules too, so the rules are named
            // only where they were saved after the last family was spoken of
            // the last time the names were MATCHED: a dry run of the rules ("shadow") is kept as a run too, and decides nothing (found
            // 2026-12-15: the page gave a dry run's day as the last matching, a day late)
            var lastRun = (await store.RunsAsync(p.Dataset, 200, ct)).FirstOrDefault(r => !IsDry(r));
            var last = lastRun?.StartedAt;
            var families = context.Manifest.Families.Where(f => f.At > last).ToList();
            // the rules are "saved since" only where what matching reads has changed: the project is saved too when a field of the
            // output is decided, a file is added or home is said, and none of those is a reason to match again (a usability run,
            // 2026-12-23: "Since then: the rules saved" to a learner who had saved none). A run keeps the options it ran with;
            // where it kept none, or they cannot be read, the day of the saving is all there is to go by.
            var rulesDiffer = true;
            if (lastRun?.ManifestJson is { Length: > 0 } ran)
                try
                {
                    // two parts of the options change at the desk and are no saving of rules: the families (named apart, above) and the
                    // forms a person has said are no name, each of which decided the name it was said of when it was said (found
                    // 2026-12-24: "the rules saved" on a project where a reviewer had said "n.p." is no name)
                    static System.Text.Json.Nodes.JsonNode? Rules(string json)
                    {
                        var node = System.Text.Json.Nodes.JsonNode.Parse(json);
                        if (node is System.Text.Json.Nodes.JsonObject o) { o.Remove("Families"); o.Remove("NotNames"); }
                        return node;
                    }
                    rulesDiffer = !System.Text.Json.Nodes.JsonNode.DeepEquals(Rules(ran), Rules(JsonSerializer.Serialize(context.Reconciler.Options)));
                }
                catch (JsonException) { }
            var since = new Wire.StandingSince(last, families.Count,
                last is not null && rulesDiffer && p.UpdatedAt > last && (families.Count == 0 || p.UpdatedAt > families.Max(f => f.At!.Value).AddMinutes(1)) ? p.UpdatedAt : null,
                last is null ? [] : [.. (await store.AuthoritySourcesAsync(ct)).Where(a => a.LoadedAt > last && context.Manifest.Sources.Contains(a.Source, StringComparer.Ordinal)).Select(a => a.Source)]); // only the sources this project asks: one loaded that it does not ask is no reason to match again
            // of the families not looked at, those that would each settle as much as ten desk cards: what the front page goes by to say
            // how much of the families is worth doing before the desk
            Wire.StandingFamilies? families2 = null;
            if (FamilyDesk.Figures(context, store) is { } f)
            {
                var all = (await FamilyDesk.ViewAsync(context, store, null, null, ct)).All;
                var worth = await FamilyWorth.OfAsync(store, p.Dataset, context.Manifest, all, ct, FamilyWorth.Stamp(s));
                var (line, byShare) = FamilyWorth.Line(s);
                var saidKeys = context.Manifest.Families.Select(x => x.Key).Concat(context.Manifest.Families.SelectMany(x => x.Also ?? [])).ToHashSet(StringComparer.Ordinal);
                var over = all.Where(x => !x.Seeds.Any(saidKeys.Contains) && worth[x.Key].Records >= line).ToList();
                // before any name is matched what a family would settle is not known: no count of those worth sorting is given
                families2 = line == 0 ? new Wire.StandingFamilies(f.Total, f.Spoken, f.Waiting, f.WaitingNames, f.WaitingRecords)
                    : new Wire.StandingFamilies(f.Total, f.Spoken, f.Waiting, f.WaitingNames, f.WaitingRecords, over.Count, over.Sum(x => worth[x.Key].Records), line, byShare);
            }
            return Results.Ok(new Wire.Standing(s.Records, s.RecordsNaming, s.RecordsIdentified, s.ByRules, s.ByPeople, s.Own, s.Waiting,
                [.. s.WaitingByField.Select(f => new Wire.StandingField(f.Context, context.Manifest.FieldName(f.Context), f.Strings, f.Records))],
                families2,
                [.. s.Days.Select(d => new Wire.StandingDay(d.Day, d.Who, d.Decided, d.Records, d.OneByOne))], since, await store.SetAsideCountAsync(context.Project.Dataset, ct)));
        })
        .WithName("GetProjectStanding").WithTags("Projects").WithSummary("Where a project stands")
        .WithDescription("For a project's front page. Every distinct name is in one of four: matched by the rules, decided by a person, kept as the project's own because nothing was found (not looked at), or waiting for a person. A record is identified when every name in it is of the first two. With them: the waiting names by field, the families in figures (null while they are being found behind the answer: ask again), and what each person decided on the last days anyone did.")
        .Produces<Wire.Standing>().ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status404NotFound);

        v1.MapGet("/projects/{project}/changes", async (string project, int? limit, HttpContext http, Access access, IAlignmentStore store, CancellationToken ct) =>
        {
            var (p, _, refused) = await InAsync(http, access, store, project, ProjectRole.Reviewer, ct);
            if (refused is not null) return refused;
            var most = Math.Clamp(limit ?? 30, 1, 200);
            var changes = new List<Wire.Change>();
            // what the audit wrote of an entity or a string (label, class, identifiers, merges, reopens), and the decisions people made at the desk
            foreach (var n in await store.RecentNotesAsync(p!.Dataset, most, ct))
            {
                if (n.Target.StartsWith("string:", StringComparison.Ordinal) && long.TryParse(n.Target[7..], out var id)) changes.Add(new(n.CreatedAt, n.Author, n.Text, "string", id.ToString(), null));
                else changes.Add(new(n.CreatedAt, n.Author, n.Text, "entity", n.Target, (await store.ResolveEntityAsync(n.Target, ct))?.Label));
            }
            foreach (var d in await store.RecentHumanDecisionsAsync(p.Dataset, most, ct))
                changes.Add(new(d.Decision.DecidedAt, d.Decision.Reviewer, $"\"{d.String.Raw}\" ({d.String.Context}) decided: {d.Decision.Method}", "string", d.String.Id.ToString(), d.String.Raw));
            return Results.Ok(changes.OrderByDescending(c => c.At).Take(most).ToList());
        })
        .WithName("ListChanges").WithTags("Projects").WithSummary("What people have lately changed in a project")
        .WithDescription("The latest changes made by hand, newest first: decisions at the desk, and changes to an entity's label, class and identifiers, merges and reopenings. Each says who, when, what, and the string or entity it was about. At most \"limit\" (30 unless said; 200 at most).")
        .Produces<List<Wire.Change>>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status404NotFound);
    }
}
