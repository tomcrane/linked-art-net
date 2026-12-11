// The alignment workbench (design doc 12): the human side of the toolkit. Projects with members, a review desk for
// the reconciler's queued strings with the evidence beside each question, and the actions that write a person's
// judgement back to the store. Runs against the PostgreSQL store; the connection string comes from
// ConnectionStrings:Store or LINKEDART_PG (the environment, or the git-ignored deploy/workbench/.env), never from a file the repository keeps.

using System.Security.Claims;
using System.Text.Json;
using LinkedArtNet.Alignment.Store;
using LinkedArtNet.Workbench.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

// deploy/workbench/.env, beside its .env.example and never committed (as deploy/linkedart/.env is for the dates site), may
// hold what the process needs and a person would otherwise set by hand each time (the owner, 2026-12-01: the key the "ask AI"
// helper calls with). Looked for from the folder the workbench is started in upwards. A variable already set is left as it is.
for (var dir = new DirectoryInfo(Directory.GetCurrentDirectory()); dir is not null; dir = dir.Parent)
{
    var env = Path.Combine(dir.FullName, "deploy", "workbench", ".env");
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
var options = builder.Configuration.GetSection("Workbench").Get<WorkbenchOptions>() ?? new WorkbenchOptions();

// options and the store read the configuration when first resolved, so a test host's settings are seen
builder.Services.AddSingleton(sp => sp.GetRequiredService<IConfiguration>().GetSection("Workbench").Get<WorkbenchOptions>() ?? new WorkbenchOptions());
builder.Services.AddSingleton<IAlignmentStore>(sp =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();
    var connection = configuration.GetConnectionString("Store") ?? Environment.GetEnvironmentVariable("LINKEDART_PG");
    if (string.IsNullOrWhiteSpace(connection)) throw new InvalidOperationException("Set LINKEDART_PG (or ConnectionStrings:Store) to the alignment store's connection string.");
    return new PostgresAlignmentStore(connection);
});
// the live sources (plan section 7, "From the sources, on demand"): one HttpClient for the process, as the runtime recommends
builder.Services.AddSingleton<LinkedArtNet.Alignment.Authorities.IWebFetch>(_ => new LinkedArtNet.Alignment.Authorities.HttpWebFetch(new HttpClient()));
// THE BACK END (the API split, piece 3): the pages moved behind it ask through this client. Its address and this workbench's
// key come from Workbench:Api (Workbench__Api__Address, Workbench__Api__Key in the environment or deploy/workbench/.env); the
// key is one of the back end's Api:Clients keys and is never in the repository. Without a key the back end answers 401 and
// every page says so.
builder.Services.AddSingleton<LinkedArtNet.Alignment.Client.IAlignmentApi>(sp =>
{
    var backend = sp.GetRequiredService<IConfiguration>().GetSection("Workbench:Api").Get<BackendOptions>() ?? new BackendOptions();
    return LinkedArtNet.Alignment.Client.AlignmentClient.Create(string.IsNullOrWhiteSpace(backend.Address) ? "http://localhost:5300" : backend.Address, backend.Key ?? "");
});
builder.Services.AddSingleton<BackendStatus>();
builder.Services.AddSingleton<ProjectServices>();
builder.Services.AddSingleton<ProjectAccess>();
// only to read what the helper said, for the desk's cards: the asking is the back end's, with the back end's key
builder.Services.AddSingleton(sp => new FamilyAdvisor(store: sp.GetRequiredService<LinkedArtNet.Alignment.Store.IAlignmentStore>()));
builder.Services.AddRazorPages(o =>
{
    o.Conventions.AuthorizeFolder("/Projects");
    o.Conventions.AuthorizePage("/Index");
});

// ---- sign-in: GitHub OAuth when configured, a typed name for development -----------------------------------------
var auth = builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.Cookie.Name = "linkedartnet.workbench";
        o.LoginPath = "/signin";
        o.AccessDeniedPath = "/signin";
        o.ExpireTimeSpan = TimeSpan.FromDays(14);
        o.SlidingExpiration = true;
    });
if (options.GitHubLoginConfigured)
{
    auth.AddOAuth("GitHub", o =>
    {
        o.ClientId = options.GitHub.ClientId!;
        o.ClientSecret = options.GitHub.ClientSecret!;
        o.CallbackPath = "/signin-github";
        o.AuthorizationEndpoint = "https://github.com/login/oauth/authorize";
        o.TokenEndpoint = "https://github.com/login/oauth/access_token";
        o.UserInformationEndpoint = "https://api.github.com/user";
        o.ClaimActions.MapJsonKey(ClaimTypes.NameIdentifier, "id");
        o.ClaimActions.MapJsonKey(ClaimTypes.Name, "login");
        o.ClaimActions.MapJsonKey("urn:github:name", "name");
        o.Events.OnCreatingTicket = async context =>
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, context.Options.UserInformationEndpoint);
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", context.AccessToken);
            request.Headers.Accept.ParseAdd("application/json");
            request.Headers.UserAgent.ParseAdd("linked-art-net-workbench");
            using var response = await context.Backchannel.SendAsync(request, context.HttpContext.RequestAborted);
            response.EnsureSuccessStatusCode();
            using var user = JsonDocument.Parse(await response.Content.ReadAsStringAsync(context.HttpContext.RequestAborted));
            context.RunClaimActions(user.RootElement);
        };
    });
}
builder.Services.AddAuthorization();

var app = builder.Build();
if (!app.Environment.IsDevelopment()) app.UseExceptionHandler("/error");
app.UseStaticFiles();
// a page behind the API when the back end is off, or refuses this workbench's key: said plainly, not as a fault of the page
app.Use(async (context, next) =>
{
    try { await next(); }
    catch (LinkedArtNet.Alignment.Client.AlignmentApiException said) when (!context.Response.HasStarted && (said.Unreachable || said.Status == System.Net.HttpStatusCode.Unauthorized))
    {
        context.Response.Clear();
        context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        context.Response.ContentType = "text/plain; charset=utf-8";
        await context.Response.WriteAsync(said.Unreachable
            ? "The workbench's back end does not answer: it is off, or cannot be reached from here. Start it (src/LinkedArtNet.Alignment.Api) and load this page again."
            : "The back end refused this workbench's key. Set Workbench__Api__Key to one of the back end's client keys (deploy/workbench/.env.example) and start the workbench again.");
    }
});
app.UseAuthentication();
app.UseAuthorization();
app.MapRazorPages();
// the scenarios' pictures, embedded with the document they illustrate (Help.cshtml.cs); open as the help is
app.MapGet("/help/img/scenarios/{name}", (string name) => LinkedArtNet.Workbench.Pages.HelpModel.Picture(name) is { } picture ? Results.Stream(picture, "image/png") : Results.NotFound()).AllowAnonymous();
app.MapGet("/healthz", async (IAlignmentStore store) => Results.Ok(new { projects = (await store.ListProjectsAsync()).Count }));

// the schema is applied on start, and the configured owners exist as users
using (var scope = app.Services.CreateScope())
{
    var store = scope.ServiceProvider.GetRequiredService<IAlignmentStore>();
    await store.InitialiseAsync();
    foreach (var owner in scope.ServiceProvider.GetRequiredService<WorkbenchOptions>().Owners) await store.UpsertUserAsync(owner, null);
}

app.Run();

public partial class Program;
