using System.Text.Json;
using System.Threading.Channels;
using LinkedArtNet.Alignment.Store;

namespace LinkedArtNet.Alignment.Jobs;

/// <summary>
/// THE RUNNER: takes the waiting jobs in the order asked, as <see cref="JobRules"/> allow (a load alone; the jobs of one
/// project one at a time unless they only read; no more than <see cref="AtOnce"/> together), and does each by its kind's
/// operation, writing what the job says as its lines, and ending it done, failed, stopped (a person asked) or interrupted
/// (the back end is closing).
/// </summary>
public sealed class JobRunner(IJobStore jobs, IAlignmentStore store, IEnumerable<IJobOperation> operations, JobFolders folders)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly Dictionary<string, IJobOperation> _operations = operations.ToDictionary(o => o.Kind, StringComparer.Ordinal);

    public IReadOnlyCollection<IJobOperation> Operations => _operations.Values;
    public IJobOperation? Operation(string kind) => _operations.GetValueOrDefault(kind);
    public JobNature NatureOf(string kind) => Operation(kind)?.Nature ?? JobNature.Reads;

    /// <summary>How often a running job is asked whether someone wants it stopped.</summary>
    public TimeSpan StopCheck { get; init; } = TimeSpan.FromSeconds(1);

    /// <summary>How many jobs may run at once.</summary>
    public int AtOnce { get; init; } = 2;

    /// <summary>Takes the next waiting job that may start and runs it to its end. False when none could be taken.</summary>
    /// <param name="closing">Cancelled when the back end is closing: the job running then is marked interrupted.</param>
    public async Task<bool> RunNextAsync(CancellationToken closing)
    {
        if (await StartNextAsync(closing) is not { } running) return false;
        await running;
        return true;
    }

    /// <summary>Takes the next waiting job that may start and begins it: the task returned ends when the job does. Null when none could be taken.</summary>
    public async Task<Task?> StartNextAsync(CancellationToken closing)
    {
        if (await jobs.ClaimNextAsync((running, waiting) => JobRules.Next(running, waiting, NatureOf, AtOnce), closing) is not { } job) return null;
        return Task.Run(() => RunAsync(job, closing), CancellationToken.None);
    }

    private async Task RunAsync(Job job, CancellationToken closing)
    {
        (long Done, long? Total, string? Unit)? counted = null, written = null;
        // lines are said from the operation's own threads and written one at a time, in the order said
        var said = Channel.CreateUnbounded<(string? Step, string Text)>(new UnboundedChannelOptions { SingleReader = true });
        var writing = Task.Run(async () =>
        {
            await foreach (var (step, text) in said.Reader.ReadAllAsync(CancellationToken.None))
                try { await jobs.AppendLineAsync(job.Id, step, text, CancellationToken.None); } catch (Exception) { /* a line lost must not end the job */ }
        }, CancellationToken.None);
        void Say(string? step, string text)
        {
            if (step is not null) counted = written = null; // a new step begins its own count
            said.Writer.TryWrite((step, text.Length > 4000 ? text[..4000] : text));
        }

        // the step's latest count, written no more often than the job is looked at for a stop: an operation may report thousands a second
        void Count(long done, long? total, string? unit) => counted = (done, total, unit);
        async Task WriteCountAsync()
        {
            if (counted is not { } now || now == written) return;
            written = now;
            try { await jobs.ProgressAsync(job.Id, now.Done, now.Total, now.Unit, CancellationToken.None); } catch (Exception) { /* a count lost must not end the job */ }
        }

        using var stop = CancellationTokenSource.CreateLinkedTokenSource(closing);
        var stopAsked = false;
        var watching = Task.Run(async () =>
        {
            while (!stop.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(StopCheck, stop.Token);
                    await WriteCountAsync();
                    if (await jobs.GetAsync(job.Id, stop.Token) is { StopAsked: true }) { stopAsked = true; stop.Cancel(); }
                }
                catch (OperationCanceledException) { return; }
                catch (Exception) { /* the store unreachable for a moment: the job goes on, and is asked again */ }
            }
        }, CancellationToken.None);

        string state; string? result = null, error = null;
        try
        {
            if (Operation(job.Kind) is not { } operation) throw new JobRefusalException($"This back end has no kind of job called \"{job.Kind}\".");
            using var arguments = JsonDocument.Parse(job.ArgumentsJson);
            var done = await operation.RunAsync(new JobRun(job, arguments.RootElement.Clone(), store, folders, Say, Count), stop.Token);
            result = done is null ? null : JsonSerializer.Serialize(done, Json);
            state = JobState.Done;
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            state = stopAsked ? JobState.Stopped : JobState.Interrupted;
            error = stopAsked ? "Stopped as asked; what it had written by then is left as it was." : "The back end closed while this job was running.";
        }
        catch (JobRefusalException refused) { state = JobState.Failed; error = refused.Message; }
        catch (Exception fault)
        {
            state = JobState.Failed;
            error = $"{fault.GetType().Name}: {fault.Message}";
            Say(null, fault.ToString());
        }
        stop.Cancel();
        said.Writer.Complete();
        await Task.WhenAll(writing, watching);
        await jobs.FinishAsync(job.Id, state, result, error, CancellationToken.None);
        // what the checks listed before or while the job ran is not what the project now holds: counted during a build, before any
        // name was matched, they said "nothing doubtful found" straight after it (a usability run, 2026-12-23). The next asking counts.
        if (job.Dataset is { } dataset) LinkedArtNet.Alignment.Reconciliation.CheckLists.Forget(dataset);
    }
}
