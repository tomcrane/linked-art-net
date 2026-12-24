// The alignment workbench (design doc 12): the human side of the toolkit. Projects with members, a review desk for
// the reconciler's queued strings with the evidence beside each question, and the actions that record a person's
// judgement. A FRONT END ONLY (the API split, piece 4, 2026-12-11): it holds no database and none of the alignment
// library. Everything it shows and does it asks of the back end (src/LinkedArtNet.Alignment.Api) through
// LinkedArtNet.Alignment.Client, as any other application would. What it keeps for itself is who is signed in.

using System.Security.Claims;
using System.Text.Json;
using LinkedArtNet.Workbench.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

// deploy/workbench/.env, beside its .env.example and never committed, may hold what the process needs and a person would
// otherwise set by hand each time: where the back end is and the key to call it with, and GitHub's sign-in if used.
// Looked for from the folder the workbench is started in upwards. A variable already set is left as it is.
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

// the options read the configuration when first resolved, so a test host's settings are seen
builder.Services.AddSingleton(sp => sp.GetRequiredService<IConfiguration>().GetSection("Workbench").Get<WorkbenchOptions>() ?? new WorkbenchOptions());
// THE BACK END: every page asks through this client. Its address and this workbench's key come from Workbench:Api
// (Workbench__Api__Address, Workbench__Api__Key in the environment or deploy/workbench/.env); the key is one of the back
// end's Api:Clients keys and is never in the repository. Without a key the back end answers 401 and every page says so.
builder.Services.AddSingleton<LinkedArtNet.Alignment.Client.IAlignmentApi>(sp =>
{
    var backend = sp.GetRequiredService<IConfiguration>().GetSection("Workbench:Api").Get<BackendOptions>() ?? new BackendOptions();
    return LinkedArtNet.Alignment.Client.AlignmentClient.Create(string.IsNullOrWhiteSpace(backend.Address) ? "http://localhost:5300" : backend.Address, backend.Key ?? "");
});
builder.Services.AddSingleton<BackendStatus>();
builder.Services.AddRazorPages(o =>
{
    o.Conventions.AuthorizeFolder("/Projects");
    o.Conventions.AuthorizePage("/Index");
    o.Conventions.AuthorizePage("/NewProject");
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
// the "New project" form: read a part at a time, its file passed on to the back end as it arrives (Services/NewProjectUpload.cs)
app.MapPost(NewProjectUpload.Route, NewProjectUpload.StartAsync).RequireAuthorization().DisableAntiforgery();
// files added to a project that exists (Settings, "The files the project is read from"): the same reading, a part at a time
app.MapPost(NewProjectUpload.AddRoute, NewProjectUpload.AddAsync).RequireAuthorization().DisableAntiforgery();
// the scenarios' pictures, embedded with the document they illustrate (Help.cshtml.cs); open as the help is
app.MapGet("/help/img/scenarios/{name}", (string name) => LinkedArtNet.Workbench.Pages.HelpModel.Picture(name) is { } picture ? Results.Stream(picture, "image/png") : Results.NotFound()).AllowAnonymous();
// the training catalogue, its answers and the guide's pictures, beside the guide at /help/training: the catalogue comes as a file
// to keep, since a learner begins by bringing a file to "New project"
app.MapGet("/help/training/{folder}/{name}", (string folder, string name) => LinkedArtNet.Workbench.Pages.HelpModel.TrainingFile(folder, name) is { } file
    ? (folder == "img" ? Results.Stream(file.Stream, file.Type) : Results.Stream(file.Stream, file.Type, name)) : Results.NotFound()).AllowAnonymous();
// that this program is up; whether the back end answers is said on every page, and by the back end's own /healthz
app.MapGet("/healthz", () => Results.Ok(new { up = true })).AllowAnonymous();

app.Run();

public partial class Program;
