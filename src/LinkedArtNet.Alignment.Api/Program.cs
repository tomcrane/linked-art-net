// The alignment toolkit's BACK END (plan section 0, "THE API SPLIT", 2026-12-08): the one process with the store's connection.
// It does the long work as JOBS, taken in turn by one runner, and answers every client through the API below, under /v1.
// The API is for the workbench and for any other application: described by the OpenAPI document it serves
// (/v1/openapi.json) and by the documentation site in api-docs/.
//
// A request carries the CLIENT'S KEY ("Authorization: Bearer <key>") and, where it is made for a person, their login
// ("X-Acting-For: <login>"); what the person may do in a project is their role in it, checked here.

using System.Text.Json;
using LinkedArtNet.Alignment;
using LinkedArtNet.Alignment.Api;
using LinkedArtNet.Alignment.Jobs;
using LinkedArtNet.Alignment.Output;
using LinkedArtNet.Alignment.Store;
using Wire = LinkedArtNet.Alignment.Client;

// deploy/api/.env, never committed, may hold what the process needs and a person would otherwise set by hand each time (the
// clients' keys, the folders). Looked for from the folder the back end is started in upwards. A variable already set stays.
for (var dir = new DirectoryInfo(Directory.GetCurrentDirectory()); dir is not null; dir = dir.Parent)
{
    var env = Path.Combine(dir.FullName, "deploy", "api", ".env");
    if (File.Exists(env))
    {
        foreach (var line in File.ReadAllLines(env))
        {
            var text = line.Trim();
            var eq = text.IndexOf('=');
            if (text.Length == 0 || text[0] == '#' || eq <= 0) continue;
            var name = text[..eq].Trim();
            if (name.StartsWith("export ", StringComparison.Ordinal)) name = name[7..].Trim();
            var value = text[(eq + 1)..].Trim().Trim('"', '\'');
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(name))) Environment.SetEnvironmentVariable(name, value);
        }
        break;
    }
    if (Directory.Exists(Path.Combine(dir.FullName, ".git"))) break;
}

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton(sp => sp.GetRequiredService<IConfiguration>().GetSection("Api").Get<ApiOptions>() ?? new ApiOptions());
builder.Services.AddSingleton(sp =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();
    var connection = configuration.GetConnectionString("Store") ?? Environment.GetEnvironmentVariable("LINKEDART_PG");
    if (string.IsNullOrWhiteSpace(connection)) throw new InvalidOperationException("Set LINKEDART_PG (or ConnectionStrings:Store) to the alignment store's connection string.");
    return new PostgresAlignmentStore(connection);
});
builder.Services.AddSingleton<IAlignmentStore>(sp => sp.GetRequiredService<PostgresAlignmentStore>());
builder.Services.AddSingleton<IJobStore>(sp => new PostgresJobStore(sp.GetRequiredService<PostgresAlignmentStore>().DataSource));
builder.Services.AddSingleton<Access>();
builder.Services.AddSingleton<OutputIndexes>();
// a project's own services, built from its rules (its desk searches by name as the reconciler matches); the live sources, one HttpClient for the process
builder.Services.AddSingleton<LinkedArtNet.Alignment.Authorities.IWebFetch>(_ => new LinkedArtNet.Alignment.Authorities.HttpWebFetch(new HttpClient()));
builder.Services.AddSingleton<LinkedArtNet.Alignment.Reconciliation.ProjectServices>();
// the AI helper at the families: its key is ANTHROPIC_API_KEY in this program's environment (deploy/api/.env serves); the two
// models may be named in Api:AdvisorModel and Api:AdvisorCheckModel
builder.Services.AddSingleton(sp => new LinkedArtNet.Alignment.Reconciliation.FamilyAdvisor(builder.Configuration["Api:AdvisorModel"], builder.Configuration["Api:AdvisorCheckModel"], sp.GetRequiredService<IAlignmentStore>()));
// the AI helper at the desk: the same key; its model may be named in Api:DeskAdvisorModel
builder.Services.AddSingleton(sp => new LinkedArtNet.Alignment.Reconciliation.DeskAdvisor(builder.Configuration["Api:DeskAdvisorModel"], sp.GetRequiredService<IAlignmentStore>()));
// the kinds of job this back end can do
builder.Services.AddSingleton<IJobOperation, WriteOutputOperation>();
builder.Services.AddSingleton<IJobOperation, LoadAuthorityOperation>();
builder.Services.AddSingleton<IJobOperation, CollectOperation>();
builder.Services.AddSingleton<IJobOperation, ReconcileOperation>();
builder.Services.AddSingleton<IJobOperation, BuildProjectOperation>();
builder.Services.AddSingleton<IJobOperation, AddExportOperation>();
builder.Services.AddSingleton<IJobOperation, MatchNewOperation>();
builder.Services.AddSingleton(sp => new JobRunner(sp.GetRequiredService<IJobStore>(), sp.GetRequiredService<IAlignmentStore>(), sp.GetServices<IJobOperation>(), sp.GetRequiredService<ApiOptions>().Folders)
    { AtOnce = Math.Max(sp.GetRequiredService<ApiOptions>().JobsAtOnce, 1) });
builder.Services.AddHostedService<JobWork>();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi("v1", o => o.AddDocumentTransformer((document, _, _) =>
{
    document.Info.Title = "Linked Art alignment back end";
    document.Info.Version = "v1";
    document.Info.Description = "The alignment toolkit's back end: projects, the long work done as jobs, and (as it is built) the desk's queues and decisions. " +
        "Every request carries the client's key as a bearer token; a request made for a person names them in X-Acting-For. Errors are problem details (RFC 9457).";
    // the address is wherever this back end is run: none is claimed in the description
    document.Servers = [];
    document.Components ??= new();
    document.Components.SecuritySchemes ??= new Dictionary<string, Microsoft.OpenApi.IOpenApiSecurityScheme>();
    document.Components.SecuritySchemes["clientKey"] = new Microsoft.OpenApi.OpenApiSecurityScheme
    {
        Type = Microsoft.OpenApi.SecuritySchemeType.Http, Scheme = "bearer",
        Description = "The key of the calling application (a client), given to it by whoever runs the back end. Not a person's: the person a request is made for is named in X-Acting-For.",
    };
    document.Security = [new Microsoft.OpenApi.OpenApiSecurityRequirement { [new Microsoft.OpenApi.OpenApiSecuritySchemeReference("clientKey", document)] = [] }];
    return Task.CompletedTask;
}));

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapGet("/healthz", () => Results.Ok(new { up = true })).ExcludeFromDescription();
app.MapOpenApi("/v1/openapi.json");

var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);
static IResult Refuse(int status, string title, string detail) => Results.Problem(detail: detail, statusCode: status, title: title);

// ---- who is calling ---------------------------------------------------------------------------------------------------
var v1 = app.MapGroup("/v1").AddEndpointFilter(async (context, next) =>
{
    var http = context.HttpContext;
    var options = http.RequestServices.GetRequiredService<ApiOptions>();
    var header = http.Request.Headers.Authorization.ToString();
    if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) || options.ClientOf(header[7..].Trim()) is not { } client)
        return Refuse(StatusCodes.Status401Unauthorized, "Not a known client", "Give the client's key as a bearer token: \"Authorization: Bearer <key>\".");
    var login = http.Request.Headers[Wire.AlignmentClient.ActingForHeader].ToString().Trim();
    http.Items[typeof(Caller)] = new Caller(client.Name, login.Length == 0 ? null : login);
    return await next(context);
});

static Caller CallerOf(HttpContext http) => (Caller)http.Items[typeof(Caller)]!;
static IResult NoPerson() => Refuse(StatusCodes.Status400BadRequest, "No person named", $"Say which person the request is made for: \"{Wire.AlignmentClient.ActingForHeader}: <login>\".");

Wire.Job View(Job job) => new(job.Id, job.Kind, job.Dataset, JsonDocument.Parse(job.ArgumentsJson).RootElement.Clone(), job.AskedBy, job.Client, job.State, job.AskedAt, job.StartedAt, job.EndedAt,
    job.Step, job.Lines, job.ResultJson is null ? null : JsonDocument.Parse(job.ResultJson).RootElement.Clone(), job.Error, job.StopAsked && !JobState.Ended(job.State));

// a running job with how far it has got and when it is expected to end; one job asked for alone also with its steps' times
async Task<Wire.Job> ViewWithProgressAsync(Job job, JobRunner runner, IJobStore jobs, bool withSteps, CancellationToken ct)
{
    var view = View(job);
    if (withSteps && job.StartedAt is not null) view = view with { StepTimes = [.. (await jobs.StepTimesAsync(job.Id, ct)).Select(s => new Wire.JobStepTime(s.Step, s.StartedAt, s.Seconds))] };
    if (job.State != JobState.Running) return view;
    var steps = runner.Operation(job.Kind)?.Steps ?? [];
    var typical = await jobs.TypicalAsync(job, ct);
    var estimate = JobEstimates.Of(job, steps, typical, DateTimeOffset.UtcNow);
    var number = job.Step is null ? -1 : steps.ToList().IndexOf(job.Step);
    return view with
    {
        Progress = new(job.Step, job.StepStartedAt, number < 0 ? null : number + 1, steps.Count, job.ProgressDone, job.ProgressTotal, job.ProgressUnit, JobEstimates.PerSecond(job) is { } rate ? Math.Round(rate, 2) : null, job.ProgressAt),
        Estimate = estimate is null && typical.BasedOn == 0 ? null : new(estimate?.End, estimate?.StepEnd, estimate?.Basis, typical.BasedOn == 0 ? null : (int)Math.Round(typical.Seconds), typical.BasedOn),
    };
}

// a job is seen by those with a role in its project; a job of no one project by the owners
static async Task<string?> RoleInAsync(Access access, Job job, string login, CancellationToken ct) =>
    job.Dataset is null ? (access.IsOwner(login) ? ProjectRole.Owner : null) : await access.RoleAsync(job.Dataset, login, ct);

// ---- the back end's state -----------------------------------------------------------------------------------------------
v1.MapGet("/state", async (IJobStore jobs, JobRunner runner, CancellationToken ct) =>
{
    var counts = await jobs.CountsByStateAsync(ct);
    var maintenance = counts.GetValueOrDefault(JobState.Running) > 0 ? await Maintaining.NowAsync(jobs, runner, ct) : null;
    return Results.Ok(new Wire.BackendState("v1", PostgresAlignmentStore.SchemaVersion, maintenance, new(counts.GetValueOrDefault(JobState.Waiting), counts.GetValueOrDefault(JobState.Running))));
})
.WithName("GetState").WithTags("State").WithSummary("What the back end is doing now")
.WithDescription("Whether the back end is in maintenance (an authority file loading: it answers, and every job asked for meanwhile waits until the load has ended), and how many jobs wait and run. A client asks this first, and shows a person plainly when the back end is in maintenance or does not answer at all.")
.Produces<Wire.BackendState>().ProducesProblem(StatusCodes.Status401Unauthorized);

// ---- projects -----------------------------------------------------------------------------------------------------------
v1.MapGet("/projects", async (HttpContext http, Access access, CancellationToken ct) =>
{
    if (CallerOf(http).Login is not { } login) return NoPerson();
    var projects = await access.ProjectsAsync(login, ct);
    return Results.Ok(projects.Select(p => new Wire.ProjectSummary(p.Project.Dataset, p.Project.Name, p.Project.Description, p.Project.IdentifierBase, p.Role)).ToList());
})
.WithName("ListProjects").WithTags("Projects").WithSummary("The projects a person may see")
.WithDescription("Every project the person named in X-Acting-For has a role in, with that role. An owner of the back end sees every project.")
.Produces<List<Wire.ProjectSummary>>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized);

ProjectEndpoints.Map(v1);
NewProjectEndpoints.Map(v1);
ReadingEndpoints.Map(v1);
EntityEndpoints.Map(v1);
EntityDetailEndpoints.Map(v1);
ComparisonEndpoints.Map(v1);
FamilyEndpoints.Map(v1);
CheckEndpoints.Map(v1);
ListEndpoints.Map(v1);
DeskEndpoints.Map(v1);
DeskCardEndpoints.Map(v1);
DeskHelpEndpoints.Map(v1);
OutputEndpoints.Map(v1);

// ---- jobs ---------------------------------------------------------------------------------------------------------------
v1.MapGet("/job-kinds", (JobRunner runner) =>
    Results.Ok(runner.Operations.OrderBy(o => o.Kind, StringComparer.Ordinal).Select(o => new Wire.JobKind(o.Kind, o.About, o.Nature.ToString().ToLowerInvariant(), o.RequiredRole, o.NeedsProject,
        [.. o.Arguments.Select(a => new Wire.JobKindArgument(a.Name, a.Type, a.Required, a.About))], o.Steps)).ToList()))
.WithName("ListJobKinds").WithTags("Jobs").WithSummary("The kinds of job this back end can do")
.WithDescription("Each kind with what it does, the arguments it takes, the role a person needs to ask for it, and the steps it goes through. What a client offers a person comes from this list, not from a list of its own.")
.Produces<List<Wire.JobKind>>().ProducesProblem(StatusCodes.Status401Unauthorized);

v1.MapPost("/jobs", async (Wire.JobRequest request, HttpContext http, Access access, JobRunner runner, IJobStore jobs, IAlignmentStore store, CancellationToken ct) =>
{
    var caller = CallerOf(http);
    if (caller.Login is not { } login) return NoPerson();
    if (string.IsNullOrWhiteSpace(request.Kind) || runner.Operation(request.Kind) is not { } operation)
        return Refuse(StatusCodes.Status400BadRequest, "No such kind of job", $"\"{request.Kind}\" is not a kind of job this back end does (it does: {string.Join(", ", runner.Operations.Select(o => o.Kind).Order())}).");
    var arguments = request.Arguments ?? JsonDocument.Parse("{}").RootElement;
    var project = string.IsNullOrWhiteSpace(request.Project) ? null : request.Project;
    if (JobRequests.Refusal(operation, project, arguments) is { } wrong) return Refuse(StatusCodes.Status400BadRequest, "The job cannot be asked for as given", wrong);
    if (project is not null)
    {
        if (await store.GetProjectAsync(project, ct) is not { } known) return Refuse(StatusCodes.Status404NotFound, "No such project", $"There is no project \"{project}\".");
        project = known.Dataset;
        var role = await access.RoleAsync(project, login, ct);
        if (role is null) return Refuse(StatusCodes.Status404NotFound, "No such project", $"There is no project \"{request.Project}\".");
        if (!ProjectRole.Covers(role, operation.RequiredRole)) return Refuse(StatusCodes.Status403Forbidden, "Not allowed", $"A job of the kind \"{operation.Kind}\" needs the role \"{operation.RequiredRole}\" in the project; {login} is \"{role}\".");
    }
    else if (!access.IsOwner(login)) return Refuse(StatusCodes.Status403Forbidden, "Not allowed", "A job of no one project is an owner's to ask for.");
    var job = await jobs.AddAsync(operation.Kind, project, arguments.ValueKind == JsonValueKind.Object ? arguments.GetRawText() : "{}", login, caller.Client, ct);
    return Results.Created($"/v1/jobs/{job.Id}", View(job));
})
.WithName("AskForJob").WithTags("Jobs").WithSummary("Ask for a job")
.WithDescription("The job is recorded as waiting and begun by the back end's runner when it may start (an authority load runs alone; the jobs of one project run one at a time unless they only read); the answer is the job, with the id to follow it by. What is wrong with the request (an unknown kind, a missing argument) is said at once; what goes wrong as it runs is in the job's error and lines.")
.Produces<Wire.Job>(StatusCodes.Status201Created).ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound);

v1.MapGet("/jobs", async (string? project, string? state, string? before, int? limit, HttpContext http, Access access, JobRunner runner, IJobStore jobs, CancellationToken ct) =>
{
    if (CallerOf(http).Login is not { } login) return NoPerson();
    if (state is not null && !JobState.All.Contains(state)) return Refuse(StatusCodes.Status400BadRequest, "No such state", $"A job's state is one of: {string.Join(", ", JobState.All)}.");
    DateTimeOffset? earlier = null;
    if (before is not null)
    {
        if (!DateTimeOffset.TryParse(before, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind, out var parsed))
            return Refuse(StatusCodes.Status400BadRequest, "Not a page", "\"before\" is the \"next\" of the page before, given back as it was.");
        earlier = parsed;
    }
    var most = Math.Clamp(limit ?? 50, 1, 200);
    IReadOnlyCollection<string>? datasets; var withNoProject = access.IsOwner(login);
    if (project is not null)
    {
        if (await access.RoleAsync(project, login, ct) is null) return Refuse(StatusCodes.Status404NotFound, "No such project", $"There is no project \"{project}\".");
        datasets = [project]; withNoProject = false;
    }
    else datasets = withNoProject ? null : [.. (await access.ProjectsAsync(login, ct)).Select(p => p.Project.Dataset)];
    var found = await jobs.ListAsync(datasets, withNoProject, state, earlier, most + 1, ct);
    var page = found.Take(most).ToList();
    var views = new List<Wire.Job>();
    foreach (var job in page) views.Add(await ViewWithProgressAsync(job, runner, jobs, withSteps: false, ct));
    return Results.Ok(new Wire.Page<Wire.Job>(views, found.Count > most ? page[^1].AskedAt.ToUniversalTime().ToString("O") : null));
})
.WithName("ListJobs").WithTags("Jobs").WithSummary("Jobs, the latest asked first")
.WithDescription("The jobs of the projects the person may see (of one project with \"project\"; in one state with \"state\"), a page at a time: give a page's \"next\" as \"before\" for the page after it.")
.Produces<Wire.Page<Wire.Job>>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status404NotFound);

v1.MapGet("/jobs/{id}", async (string id, HttpContext http, Access access, JobRunner runner, IJobStore jobs, CancellationToken ct) =>
{
    if (CallerOf(http).Login is not { } login) return NoPerson();
    if (await jobs.GetAsync(id, ct) is not { } job || await RoleInAsync(access, job, login, ct) is null) return Refuse(StatusCodes.Status404NotFound, "No such job", $"There is no job \"{id}\".");
    return Results.Ok(await ViewWithProgressAsync(job, runner, jobs, withSteps: true, ct));
})
.WithName("GetJob").WithTags("Jobs").WithSummary("A job as it stands")
.WithDescription("Its state, the step it is in, how many lines it has said, how far it has got and when it is expected to end while it runs, how long each of its steps took, and its result or error once it has ended. To follow a job, ask again every second or two until its state is an ended one, and ask for its lines after the last seen.")
.Produces<Wire.Job>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status404NotFound);

v1.MapGet("/jobs/{id}/lines", async (string id, int? after, int? limit, HttpContext http, Access access, IJobStore jobs, CancellationToken ct) =>
{
    if (CallerOf(http).Login is not { } login) return NoPerson();
    if (await jobs.GetAsync(id, ct) is not { } job || await RoleInAsync(access, job, login, ct) is null) return Refuse(StatusCodes.Status404NotFound, "No such job", $"There is no job \"{id}\".");
    var lines = await jobs.LinesAsync(id, Math.Max(after ?? 0, 0), Math.Clamp(limit ?? 500, 1, 2000), ct);
    return Results.Ok(lines.Select(l => new Wire.JobLine(l.Number, l.At, l.Step, l.Text)).ToList());
})
.WithName("GetJobLines").WithTags("Jobs").WithSummary("What a job has said")
.WithDescription("The job's lines in the order said, numbered from 1: those after the number given as \"after\" (none given: from the first), at most \"limit\" (500 unless said; 2,000 at most). The line that begins a step carries the step's name.")
.Produces<List<Wire.JobLine>>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status404NotFound);

v1.MapPost("/jobs/{id}/stop", async (string id, HttpContext http, Access access, JobRunner runner, IJobStore jobs, CancellationToken ct) =>
{
    if (CallerOf(http).Login is not { } login) return NoPerson();
    if (await jobs.GetAsync(id, ct) is not { } job || await RoleInAsync(access, job, login, ct) is not { } role) return Refuse(StatusCodes.Status404NotFound, "No such job", $"There is no job \"{id}\".");
    // whoever asked for it may stop it; so may anyone who could have asked for it
    var needed = runner.Operation(job.Kind)?.RequiredRole ?? ProjectRole.Owner;
    if (!string.Equals(job.AskedBy, login, StringComparison.OrdinalIgnoreCase) && !ProjectRole.Covers(role, needed))
        return Refuse(StatusCodes.Status403Forbidden, "Not allowed", $"Stopping this job needs the role \"{needed}\" in the project, or to be the one who asked for it.");
    if (!await jobs.AskStopAsync(id, ct)) return Refuse(StatusCodes.Status409Conflict, "The job has ended", $"The job \"{id}\" is {job.State}: there is nothing to stop.");
    return Results.Ok(View((await jobs.GetAsync(id, ct))!));
})
.WithName("StopJob").WithTags("Jobs").WithSummary("Ask a job to stop")
.WithDescription("A waiting job is stopped at once. A running job is marked, and stops within a moment at the next point it can; what it had written by then is left as it was. A job that has ended cannot be stopped (409).")
.Produces<Wire.Job>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status409Conflict);

// the schema is applied on start
await app.Services.GetRequiredService<IAlignmentStore>().InitialiseAsync();
// the list of places a project may call home is slow to read and stable: it is kept in a file of this machine (Api:HomePlacesFile,
// else the user's local data folder), one for each store (named by a hash of the connection, never the connection itself)
{
    var connection = app.Configuration.GetConnectionString("Store") ?? Environment.GetEnvironmentVariable("LINKEDART_PG") ?? "";
    var mark = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(connection)))[..10].ToLowerInvariant();
    ProjectEndpoints.HomePlacesFile = app.Configuration["Api:HomePlacesFile"] is { Length: > 0 } said ? said
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "linked-art-net", $"home-places-{mark}.json");
}
_ = ProjectEndpoints.HomePlacesAsync(app.Services.GetRequiredService<IAlignmentStore>());

app.Run();

public partial class Program;
