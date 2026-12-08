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
}

/// <summary>The API as a caller uses it. An interface, so a front end's tests can be given a back end in process or a made-up one.</summary>
public interface IAlignmentApi
{
    Task<BackendState> StateAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ProjectSummary>> ProjectsAsync(string actingFor, CancellationToken ct = default);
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
        return new AlignmentClient(http);
    }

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
            if (response.IsSuccessStatusCode) return (await response.Content.ReadFromJsonAsync<T>(Json, ct))!;
            Problem? problem = null;
            try { problem = await response.Content.ReadFromJsonAsync<Problem>(Json, ct); } catch (JsonException) { } catch (NotSupportedException) { }
            throw new AlignmentApiException(response.StatusCode, problem?.Detail ?? problem?.Title ?? $"The back end answered {(int)response.StatusCode}.");
        }
    }

    public Task<BackendState> StateAsync(CancellationToken ct = default) => SendAsync<BackendState>(HttpMethod.Get, "v1/state", null, null, ct);

    public Task<IReadOnlyList<ProjectSummary>> ProjectsAsync(string actingFor, CancellationToken ct = default) =>
        SendAsync<IReadOnlyList<ProjectSummary>>(HttpMethod.Get, "v1/projects", actingFor, null, ct);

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
