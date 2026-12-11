using System.Diagnostics;
using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Alignment.Jobs;
using LinkedArtNet.Alignment.Store;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace LinkedArtNet.Alignment.Api.Tests;

/// <summary>
/// The back end against a disposable PostgreSQL: LINKEDART_TEST_PG when set, else a container through Testcontainers. The app
/// applies the schema on start; tests use their own project keys so a shared scratch database stays usable. It has two clients
/// ("bench", "other"), one owner ("owner"), folders of its own under the temporary folder, and three more kinds of job than a
/// real back end, each of which runs until it is stopped: "test-wait" (it only reads), "test-write" (it writes its project)
/// and "test-load" (a load, of no one project).
/// </summary>
public sealed class ApiFixture : IAsyncLifetime
{
    private PostgreSqlContainer? _container;
    public WebApplicationFactory<Program> Factory { get; private set; } = null!;
    public string Root { get; } = Path.Combine(Path.GetTempPath(), "la-api-" + Guid.NewGuid().ToString("N"));
    public string BenchKey { get; } = "bench-" + Guid.NewGuid().ToString("N");
    public string OtherKey { get; } = "other-" + Guid.NewGuid().ToString("N");

    public static string? ExternalConnectionString => Environment.GetEnvironmentVariable("LINKEDART_TEST_PG");

    public static readonly Lazy<bool> DockerAvailable = new(() =>
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo("docker", "info --format {{.ServerVersion}}") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false });
            if (p is null) return false;
            if (!p.WaitForExit(15_000)) { try { p.Kill(); } catch { } return false; }
            return p.ExitCode == 0;
        }
        catch { return false; }
    });

    public static bool Available => !string.IsNullOrWhiteSpace(ExternalConnectionString) || DockerAvailable.Value;

    public IAlignmentStore Store => Factory.Services.GetRequiredService<IAlignmentStore>();
    public IJobStore Jobs => Factory.Services.GetRequiredService<IJobStore>();
    public string Exports => Path.Combine(Root, "exports");
    public string Output => Path.Combine(Root, "output");
    public string Versions => Path.Combine(Root, "versions");
    public string Authorities => Path.Combine(Root, "authorities");

    public async Task InitializeAsync()
    {
        string connection;
        if (!string.IsNullOrWhiteSpace(ExternalConnectionString))
        {
            // the tests of this repository drop and recreate tables: only a database whose name says it is for tests may be pointed at
            var database = new Npgsql.NpgsqlConnectionStringBuilder(ExternalConnectionString).Database ?? "";
            if (!database.Contains("test", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException($"LINKEDART_TEST_PG points at database '{database}'; the tests drop tables, so the name must contain 'test'.");
            connection = ExternalConnectionString;
        }
        else
        {
            _container = new PostgreSqlBuilder("postgres:15-alpine").Build();
            await _container.StartAsync();
            connection = _container.GetConnectionString();
        }
        Directory.CreateDirectory(Exports);
        Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Testing");
            b.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Store"] = connection,
                ["Api:Clients:0:Name"] = "bench", ["Api:Clients:0:Key"] = BenchKey,
                ["Api:Clients:1:Name"] = "other", ["Api:Clients:1:Key"] = OtherKey,
                ["Api:Owners:0"] = "owner",
                ["Api:Folders:Exports"] = Exports, ["Api:Folders:Output"] = Output, ["Api:Folders:Versions"] = Versions, ["Api:Folders:Authorities"] = Authorities,
            }));
            b.ConfigureServices(services =>
            {
                services.AddSingleton<IJobOperation>(new WaitOperation("test-wait", JobNature.Reads));
                services.AddSingleton<IJobOperation>(new WaitOperation("test-write", JobNature.Writes));
                services.AddSingleton<IJobOperation>(new WaitOperation("test-load", JobNature.Loads));
                services.AddSingleton<IJobOperation, CountOperation>();
                services.AddSingleton<IJobOperation, StepsOperation>();
            });
            // the tests call no one (a card of the desk would otherwise ask Getty or the Library of Congress what a heading was made from)
            b.ConfigureTestServices(services => services.AddSingleton<LinkedArtNet.Alignment.Authorities.IWebFetch>(new NoWeb()));
        });
        _ = Factory.Server; // start the host, which applies the schema and starts the runner
    }

    public async Task DisposeAsync()
    {
        await Factory.DisposeAsync();
        if (_container is not null) await _container.DisposeAsync();
        try { Directory.Delete(Root, true); } catch (IOException) { }
    }

    /// <summary>The typed client, as the workbench ("bench") unless another key is given.</summary>
    public AlignmentClient Client(string? key = null)
    {
        var http = Factory.CreateClient();
        http.DefaultRequestHeaders.Authorization = new("Bearer", key ?? BenchKey);
        return new AlignmentClient(http);
    }

    /// <summary>Asks for the job again until it has ended, as a follower does.</summary>
    public async Task<LinkedArtNet.Alignment.Client.Job> EndedAsync(AlignmentClient client, string actingFor, string id, int seconds = 60)
    {
        var until = DateTime.UtcNow.AddSeconds(seconds);
        while (true)
        {
            var job = await client.JobAsync(actingFor, id);
            if (job.Ended) return job;
            if (DateTime.UtcNow > until) throw new TimeoutException($"The job {id} is still {job.State} after {seconds} seconds.");
            await Task.Delay(100);
        }
    }
}

/// <summary>A kind of job for the tests alone: it says a line and then waits until it is stopped.</summary>
public sealed class WaitOperation(string kind, JobNature nature) : IJobOperation
{
    public string Kind => kind;
    public string About => "Waits until it is stopped (for the tests).";
    public JobNature Nature => nature;
    public string RequiredRole => ProjectRole.Operator;
    public bool NeedsProject => nature != JobNature.Loads;
    public string Doing(System.Text.Json.JsonElement arguments) => "Loading a file for the tests";
    public IReadOnlyList<JobArgument> Arguments { get; } = [];
    public IReadOnlyList<string> Steps { get; } = ["waiting"];
    public async Task<object?> RunAsync(JobRun run, CancellationToken ct)
    {
        run.Step("waiting");
        run.Say("waiting to be stopped");
        await Task.Delay(Timeout.Infinite, ct);
        return null;
    }
}

/// <summary>A kind of job for the tests alone: its one step reports a count with a total, as the library's operations do, and waits to be stopped.</summary>
public sealed class CountOperation : IJobOperation
{
    public string Kind => "test-count";
    public string About => "Reports 3 of 10 and waits until it is stopped (for the tests).";
    public JobNature Nature => JobNature.Reads;
    public string RequiredRole => ProjectRole.Operator;
    public bool NeedsProject => true;
    public IReadOnlyList<JobArgument> Arguments { get; } = [];
    public IReadOnlyList<string> Steps { get; } = ["counting"];
    public async Task<object?> RunAsync(JobRun run, CancellationToken ct)
    {
        run.Step("counting");
        await Task.Delay(700, ct);
        run.Progress.Report("3 of 10: things looked at");
        await Task.Delay(Timeout.Infinite, ct);
        return null;
    }
}

/// <summary>A kind of job for the tests alone: two short steps, and done.</summary>
public sealed class StepsOperation : IJobOperation
{
    public string Kind => "test-steps";
    public string About => "Goes through two short steps (for the tests).";
    public JobNature Nature => JobNature.Reads;
    public string RequiredRole => ProjectRole.Operator;
    public bool NeedsProject => true;
    public IReadOnlyList<JobArgument> Arguments { get; } = [];
    public IReadOnlyList<string> Steps { get; } = ["first", "second"];
    public async Task<object?> RunAsync(JobRun run, CancellationToken ct)
    {
        run.Step("first");
        await Task.Delay(300, ct);
        run.Step("second");
        run.Count(5, null, "things");
        await Task.Delay(300, ct);
        return new { steps = 2 };
    }
}

public sealed class ApiFactAttribute : FactAttribute
{
    public ApiFactAttribute()
    {
        if (!ApiFixture.Available) Skip = "No PostgreSQL available: set LINKEDART_TEST_PG or run Docker for a test container.";
    }
}

[CollectionDefinition("api")]
public sealed class ApiCollection : ICollectionFixture<ApiFixture>;

/// <summary>The tests call no one: every fetch from a source is refused as a network would refuse it.</summary>
public sealed class NoWeb : LinkedArtNet.Alignment.Authorities.IWebFetch
{
    public Task<LinkedArtNet.Alignment.Authorities.WebAnswer> GetAsync(string url, string accept, CancellationToken ct = default) => throw new HttpRequestException("The tests call no one: " + url);
}
