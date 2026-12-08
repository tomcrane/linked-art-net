using System.Text.Json;
using LinkedArtNet.Alignment.Store;

namespace LinkedArtNet.Alignment.Jobs;

/// <summary>The states a job passes through. A job ends in one of <see cref="Done"/>, <see cref="Failed"/>, <see cref="Stopped"/> or <see cref="Interrupted"/>.</summary>
public static class JobState
{
    public const string Waiting = "waiting";
    public const string Running = "running";
    public const string Done = "done";
    public const string Failed = "failed";
    /// <summary>A person asked for it to stop, and it did (or it had not begun).</summary>
    public const string Stopped = "stopped";
    /// <summary>It was running when the back end stopped: nobody ended it, and what it left is for a person to look at.</summary>
    public const string Interrupted = "interrupted";
    public static readonly string[] All = [Waiting, Running, Done, Failed, Stopped, Interrupted];
    public static bool Ended(string state) => state is Done or Failed or Stopped or Interrupted;
}

/// <summary>
/// A JOB: anything that takes longer than a page should wait (the API split, plan section 0, 2026-12-08): asked for by a person
/// through a client, taken in turn by the one runner, followed by its lines, and kept in the store so that it outlives a restart.
/// </summary>
/// <param name="Dataset">The project it is of; null for a job of no one project (an authority load).</param>
/// <param name="ArgumentsJson">What was asked, as the kind's arguments (a JSON object).</param>
/// <param name="AskedBy">The person it was asked for (a login).</param>
/// <param name="Client">The client that asked on their behalf (the workbench, the terminal, another application).</param>
/// <param name="Step">The step it is in, or ended in.</param>
/// <param name="ResultJson">What it did, in a few figures (a JSON object), when done.</param>
/// <param name="Lines">How many lines it has said so far.</param>
/// <param name="StepStartedAt">When the step it is in began.</param>
/// <param name="ProgressDone">The latest count the step it is in reported: how many done.</param>
/// <param name="ProgressTotal">Of how many, where the step knows.</param>
/// <param name="ProgressUnit">Of what ("records", "triples"), where the step says.</param>
/// <param name="ProgressAt">When that count was reported.</param>
public sealed record Job(string Id, string Kind, string? Dataset, string ArgumentsJson, string AskedBy, string? Client, string State,
    DateTimeOffset AskedAt, DateTimeOffset? StartedAt, DateTimeOffset? EndedAt, string? Step, string? ResultJson, string? Error, bool StopAsked, int Lines,
    DateTimeOffset? StepStartedAt = null, long? ProgressDone = null, long? ProgressTotal = null, string? ProgressUnit = null, DateTimeOffset? ProgressAt = null);

/// <summary>One line a job said: numbered from 1 in the order said, so a follower asks for those after the last it saw.</summary>
public sealed record JobLine(int Number, DateTimeOffset At, string? Step, string Text);

/// <summary>Where jobs are kept.</summary>
public interface IJobStore
{
    Task<Job> AddAsync(string kind, string? dataset, string argumentsJson, string askedBy, string? client, CancellationToken ct = default);
    Task<Job?> GetAsync(string id, CancellationToken ct = default);
    /// <summary>Jobs, the latest asked first. <paramref name="datasets"/>: only those of these projects (null: of any, and of none).</summary>
    Task<IReadOnlyList<Job>> ListAsync(IReadOnlyCollection<string>? datasets, bool withNoProject, string? state, DateTimeOffset? before, int limit, CancellationToken ct = default);
    /// <summary>
    /// One waiting job becomes running and is returned: the one <paramref name="choose"/> names, given the jobs running and the jobs
    /// waiting (the one asked for first first); null when it names none. Two runners never choose at once.
    /// </summary>
    Task<Job?> ClaimNextAsync(Func<IReadOnlyList<Job>, IReadOnlyList<Job>, string?> choose, CancellationToken ct = default);
    /// <summary>Adds a line and returns its number; with <paramref name="step"/>, the job is in that step from now.</summary>
    Task<int> AppendLineAsync(string id, string? step, string text, CancellationToken ct = default);
    Task<IReadOnlyList<JobLine>> LinesAsync(string id, int after, int limit, CancellationToken ct = default);
    /// <summary>The latest count of the step the job is in: how many done, of how many (where known), of what (where said).</summary>
    Task ProgressAsync(string id, long done, long? total, string? unit, CancellationToken ct = default);
    /// <summary>The job's steps as they went: when each began and how long it took (null for the step a running job is in).</summary>
    Task<IReadOnlyList<JobStepTime>> StepTimesAsync(string id, CancellationToken ct = default);
    /// <summary>How long jobs like this one have taken: the last few of the same kind, project and arguments that ran to their end.</summary>
    Task<JobTypical> TypicalAsync(Job like, CancellationToken ct = default);
    Task FinishAsync(string id, string state, string? resultJson, string? error, CancellationToken ct = default);
    /// <summary>A waiting job is stopped at once; a running one is marked, and its runner stops it. False when the job has ended or is unknown.</summary>
    Task<bool> AskStopAsync(string id, CancellationToken ct = default);
    /// <summary>Jobs left "running" by a back end that is gone are marked interrupted. Called once when a back end starts.</summary>
    Task<int> InterruptRunningAsync(CancellationToken ct = default);
    Task<IReadOnlyDictionary<string, int>> CountsByStateAsync(CancellationToken ct = default);
}

/// <summary>What a kind of job does to the store, which decides what may run beside it.</summary>
public enum JobNature
{
    /// <summary>Reads the store and writes files only.</summary>
    Reads,
    /// <summary>Writes a project's part of the store (a collect, a reconcile, a build).</summary>
    Writes,
    /// <summary>Writes an authority file's records: runs alone, the back end in maintenance while it does.</summary>
    Loads,
}

/// <summary>One argument of a kind of job, described for the people and programs that ask for it.</summary>
/// <param name="Type">"string", "integer" or "boolean".</param>
public sealed record JobArgument(string Name, string Type, bool Required, string About);

/// <summary>What a job says is wrong with what was asked, in words for the person who asked. Not a fault of the program.</summary>
public sealed class JobRefusalException(string message) : Exception(message);

/// <summary>
/// The folders of the machine the back end runs on that a job may read and write. A caller never names a path of the machine:
/// it names a file BELOW one of these, and a name that would climb out is refused.
/// </summary>
public sealed class JobFolders
{
    /// <summary>Where the exports a job may read are kept.</summary>
    public string? Exports { get; set; }
    /// <summary>Where a job writes a project's output: a folder for each project below it.</summary>
    public string? Output { get; set; }
    /// <summary>Where kept versions of an output are written.</summary>
    public string? Versions { get; set; }
    /// <summary>Where the downloads of the authority files a load may read are kept.</summary>
    public string? Authorities { get; set; }

    /// <summary>The full path of <paramref name="name"/> below <paramref name="root"/>; refuses a root not set, and a name that is not below it.</summary>
    public static string Below(string? root, string what, string name)
    {
        if (string.IsNullOrWhiteSpace(root)) throw new JobRefusalException($"The back end has not been told where {what} are kept.");
        if (string.IsNullOrWhiteSpace(name)) throw new JobRefusalException($"No name given among the {what}.");
        var full = Path.GetFullPath(Path.Combine(root, name));
        var rootFull = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (Path.IsPathRooted(name) || !full.StartsWith(rootFull, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
            throw new JobRefusalException($"\"{name}\" is not a name below the folder of {what}.");
        return full;
    }
}

/// <summary>A job as it runs: what was asked, the store, the folders, and how it says what it is doing.</summary>
public sealed class JobRun(Job job, JsonElement arguments, IAlignmentStore store, JobFolders folders, Action<string?, string> say, Action<long, long?, string?>? count = null)
{
    /// <summary>The step's count so far: how many done, of how many where that is known, of what. Shown to whoever follows the job, and what its end is estimated from.</summary>
    public void Count(long done, long? total = null, string? unit = null) => count?.Invoke(done, total, unit);

    public Job Job => job;
    public JsonElement Arguments => arguments;
    public IAlignmentStore Store => store;
    public JobFolders Folders => folders;

    /// <summary>The job is in this step from now.</summary>
    public void Step(string name) => say(name, name);
    public void Say(string text) => say(null, text);
    /// <summary>For the library's writers and readers, which report as they go: each report is a line of the job, in the order made.</summary>
    public IProgress<string> Progress => new Lines(say, count);

    public string? Text(string name) => arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String && v.GetString() is { Length: > 0 } s ? s : null;
    public int? Number(string name) => arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var n) ? n : null;
    public bool Flag(string name) => arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.True;

    // not Progress<T>, which posts its reports and may deliver them out of order
    // a count the report carries ("1,500 of 3,984", "5,000 records read") is the step's progress too
    private sealed class Lines(Action<string?, string> say, Action<long, long?, string?>? count) : IProgress<string>
    {
        public void Report(string value)
        {
            say(null, value);
            if (count is not null && JobEstimates.CountIn(value) is { } c) count(c.Done, c.Total, c.Unit);
        }
    }
}

/// <summary>A KIND of job: what it is called, what it needs, and how it is done. The library's long operations, each written once and run from the terminal or by the back end's runner.</summary>
public interface IJobOperation
{
    /// <summary>The kind's name, as asked for ("write-output").</summary>
    string Kind { get; }
    /// <summary>What it does, in a sentence or two, for the documentation and for whoever lists the kinds.</summary>
    string About { get; }
    JobNature Nature { get; }
    /// <summary>The least role in the project a person needs to ask for it.</summary>
    string RequiredRole { get; }
    bool NeedsProject { get; }
    IReadOnlyList<JobArgument> Arguments { get; }
    /// <summary>The steps it goes through, in order, as they will be named in its lines.</summary>
    IReadOnlyList<string> Steps { get; }
    /// <summary>What a job of this kind is doing, in words for a person: shown as the reason while the back end is in maintenance for it.</summary>
    string Doing(JsonElement arguments) => Kind;
    /// <summary>Does the job and returns its result, a small object of figures; a <see cref="JobRefusalException"/> says what was wrong with what was asked.</summary>
    Task<object?> RunAsync(JobRun run, CancellationToken ct);
}

/// <summary>What is wrong with a request for a job before it is taken: a missing or mistyped argument, or one the kind does not have. Null when nothing is.</summary>
public static class JobRequests
{
    public static string? Refusal(IJobOperation operation, string? dataset, JsonElement arguments)
    {
        if (operation.NeedsProject && string.IsNullOrWhiteSpace(dataset)) return $"A job of the kind \"{operation.Kind}\" is of a project: say which.";
        if (arguments.ValueKind is not (JsonValueKind.Object or JsonValueKind.Undefined or JsonValueKind.Null)) return "The arguments are an object of names and values.";
        var given = arguments.ValueKind == JsonValueKind.Object ? arguments.EnumerateObject().ToDictionary(p => p.Name, p => p.Value, StringComparer.Ordinal) : [];
        foreach (var name in given.Keys)
            if (operation.Arguments.All(a => a.Name != name)) return $"\"{name}\" is not an argument of \"{operation.Kind}\" (it has: {string.Join(", ", operation.Arguments.Select(a => a.Name))}).";
        foreach (var argument in operation.Arguments)
        {
            if (!given.TryGetValue(argument.Name, out var value) || value.ValueKind == JsonValueKind.Null)
            {
                if (argument.Required) return $"\"{operation.Kind}\" needs \"{argument.Name}\": {argument.About}";
                continue;
            }
            var fits = argument.Type switch
            {
                "integer" => value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out _),
                "boolean" => value.ValueKind is JsonValueKind.True or JsonValueKind.False,
                _ => value.ValueKind == JsonValueKind.String,
            };
            if (!fits) return $"\"{argument.Name}\" is {(argument.Type == "integer" ? "a whole number" : argument.Type == "boolean" ? "true or false" : "text")}.";
        }
        return null;
    }
}
