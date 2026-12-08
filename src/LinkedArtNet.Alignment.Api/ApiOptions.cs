using System.Security.Cryptography;
using System.Text;
using LinkedArtNet.Alignment.Jobs;
using LinkedArtNet.Alignment.Store;

namespace LinkedArtNet.Alignment.Api;

/// <summary>
/// Configuration section "Api". The store's connection string is never here: it comes from ConnectionStrings:Store or the
/// LINKEDART_PG environment variable. A client's key comes from the environment (Api__Clients__0__Name, Api__Clients__0__Key)
/// or deploy/api/.env, never from a file in the repository.
/// </summary>
public sealed class ApiOptions
{
    /// <summary>The applications that may call: each a name and a key of its own. With none, every request is refused.</summary>
    public List<ApiClient> Clients { get; set; } = [];

    /// <summary>Logins that own every project, and may ask for jobs of no one project.</summary>
    public List<string> Owners { get; set; } = [];

    /// <summary>The folders of this machine a job may read and write.</summary>
    public JobFolders Folders { get; set; } = new();

    public bool IsOwner(string? login) => login is not null && Owners.Any(o => string.Equals(o, login, StringComparison.OrdinalIgnoreCase));

    /// <summary>The client whose key this is; compared in constant time, so a wrong key learns nothing from how long the answer took.</summary>
    public ApiClient? ClientOf(string key)
    {
        var given = Encoding.UTF8.GetBytes(key);
        ApiClient? found = null;
        foreach (var client in Clients)
            if (!string.IsNullOrEmpty(client.Key) && CryptographicOperations.FixedTimeEquals(given, Encoding.UTF8.GetBytes(client.Key))) found = client;
        return found;
    }
}

public sealed class ApiClient
{
    public string Name { get; set; } = "";
    public string Key { get; set; } = "";
}

/// <summary>Who is asking: the client that called, and the person it says it acts for.</summary>
public sealed record Caller(string Client, string? Login);

/// <summary>What a person may do in a project: an owner from configuration owns every project; anyone else has the role their membership gives.</summary>
public sealed class Access(IAlignmentStore store, ApiOptions options)
{
    public bool IsOwner(string? login) => options.IsOwner(login);

    public async Task<string?> RoleAsync(string dataset, string login, CancellationToken ct = default)
    {
        if (options.IsOwner(login)) return ProjectRole.Owner;
        return (await store.MembershipsForAsync(login, ct)).FirstOrDefault(m => string.Equals(m.Dataset, dataset, StringComparison.Ordinal))?.Role;
    }

    /// <summary>The projects a person may see, with their role in each.</summary>
    public async Task<IReadOnlyList<(Project Project, string Role)>> ProjectsAsync(string login, CancellationToken ct = default)
    {
        var all = await store.ListProjectsAsync(ct);
        if (options.IsOwner(login)) return [.. all.Select(p => (p, ProjectRole.Owner))];
        var roles = (await store.MembershipsForAsync(login, ct)).ToDictionary(m => m.Dataset, m => m.Role, StringComparer.Ordinal);
        return [.. all.Where(p => roles.ContainsKey(p.Dataset)).Select(p => (p, roles[p.Dataset]))];
    }
}

/// <summary>The runner at work for as long as the back end is up: one job after another, a short wait when none is waiting.</summary>
public sealed class JobWork(JobRunner runner, IJobStore jobs, ILogger<JobWork> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            // a job left "running" by a back end that is gone ran on nothing: say so, for a person to look at
            var interrupted = await jobs.InterruptRunningAsync(stoppingToken);
            if (interrupted > 0) log.LogWarning("{Count} jobs were running when the back end last stopped; marked interrupted", interrupted);
        }
        catch (OperationCanceledException) { return; }
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (!await runner.RunNextAsync(stoppingToken)) await Task.Delay(TimeSpan.FromMilliseconds(500), stoppingToken);
            }
            catch (OperationCanceledException) { }
            catch (Exception fault)
            {
                log.LogError(fault, "the job runner could not take a job; trying again shortly");
                try { await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken); } catch (OperationCanceledException) { }
            }
        }
    }
}
