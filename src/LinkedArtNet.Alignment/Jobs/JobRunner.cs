using System.Text.Json;
using System.Threading.Channels;
using LinkedArtNet.Alignment.Store;

namespace LinkedArtNet.Alignment.Jobs;

/// <summary>
/// THE ONE RUNNER: takes the waiting jobs in the order asked and does each by its kind's operation, writing what the job says
/// as its lines, and ending it done, failed, stopped (a person asked) or interrupted (the back end is closing). One job at a
/// time for now; what may run beside what (a reading job beside a build; a load alone) comes with the loads.
/// </summary>
public sealed class JobRunner(IJobStore jobs, IAlignmentStore store, IEnumerable<IJobOperation> operations, JobFolders folders)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly Dictionary<string, IJobOperation> _operations = operations.ToDictionary(o => o.Kind, StringComparer.Ordinal);

    public IReadOnlyCollection<IJobOperation> Operations => _operations.Values;
    public IJobOperation? Operation(string kind) => _operations.GetValueOrDefault(kind);

    /// <summary>How often a running job is asked whether someone wants it stopped.</summary>
    public TimeSpan StopCheck { get; init; } = TimeSpan.FromSeconds(1);

    /// <summary>Takes the next waiting job and runs it to its end. False when none was waiting.</summary>
    /// <param name="closing">Cancelled when the back end is closing: the job running then is marked interrupted.</param>
    public async Task<bool> RunNextAsync(CancellationToken closing)
    {
        if (await jobs.ClaimNextAsync(closing) is not { } job) return false;

        // lines are said from the operation's own threads and written one at a time, in the order said
        var said = Channel.CreateUnbounded<(string? Step, string Text)>(new UnboundedChannelOptions { SingleReader = true });
        var writing = Task.Run(async () =>
        {
            await foreach (var (step, text) in said.Reader.ReadAllAsync(CancellationToken.None))
                try { await jobs.AppendLineAsync(job.Id, step, text, CancellationToken.None); } catch (Exception) { /* a line lost must not end the job */ }
        }, CancellationToken.None);
        void Say(string? step, string text) => said.Writer.TryWrite((step, text.Length > 4000 ? text[..4000] : text));

        using var stop = CancellationTokenSource.CreateLinkedTokenSource(closing);
        var stopAsked = false;
        var watching = Task.Run(async () =>
        {
            try
            {
                while (!stop.IsCancellationRequested)
                {
                    await Task.Delay(StopCheck, stop.Token);
                    if (await jobs.GetAsync(job.Id, stop.Token) is { StopAsked: true }) { stopAsked = true; stop.Cancel(); }
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception) { /* the store unreachable for a moment: the job goes on */ }
        }, CancellationToken.None);

        string state; string? result = null, error = null;
        try
        {
            if (Operation(job.Kind) is not { } operation) throw new JobRefusalException($"This back end has no kind of job called \"{job.Kind}\".");
            using var arguments = JsonDocument.Parse(job.ArgumentsJson);
            var done = await operation.RunAsync(new JobRun(job, arguments.RootElement.Clone(), store, folders, Say), stop.Token);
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
        return true;
    }
}
