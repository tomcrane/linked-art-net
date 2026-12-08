using System.Globalization;
using System.Text.RegularExpressions;

namespace LinkedArtNet.Alignment.Jobs;

/// <summary>How long jobs like this one have taken: the last few that ran to their end, of the same kind, project and arguments.</summary>
/// <param name="Seconds">How long they took from start to end, on average.</param>
/// <param name="Steps">How long each step took, on average.</param>
/// <param name="BasedOn">How many earlier jobs this is drawn from; 0 when there are none.</param>
public sealed record JobTypical(double Seconds, IReadOnlyDictionary<string, double> Steps, int BasedOn)
{
    public static readonly JobTypical None = new(0, new Dictionary<string, double>(), 0);
}

/// <summary>One step of a job as it went: when it began and how long it took (null while it is the step the job is in).</summary>
public sealed record JobStepTime(string Step, DateTimeOffset StartedAt, double? Seconds);

/// <summary>When a running job is expected to end, and on what that is based.</summary>
/// <param name="End">When the whole job is expected to end; null when nothing says.</param>
/// <param name="StepEnd">When the step it is in is expected to end; null when nothing says.</param>
/// <param name="Basis">"rate" (how fast the step's count is rising towards its total), "history" (how long earlier jobs like it took), "rate and history", or null.</param>
public sealed record JobEstimate(DateTimeOffset? End, DateTimeOffset? StepEnd, string? Basis);

/// <summary>
/// PROGRESS AND ESTIMATES FOR EVERY JOB (the owner, 2026-12-08: "for all jobs, it would be good to see progress and estimated
/// completion time - general instrumentation where possible"). Nothing here is special to a kind of job:
/// <list type="bullet">
/// <item>a COUNT is read from what the operation already reports as it goes ("1,500 of 3,984", "5,000 records read"), or given outright;</item>
/// <item>the step's end is estimated from the RATE where the count has a total, else from how long the step took before;</item>
/// <item>the job's end adds the steps still to come, from HISTORY: how long each took in the last jobs like this one.</item>
/// </list>
/// An estimate is given only where something supports it; "nothing says" is an answer.
/// </summary>
public static partial class JobEstimates
{
    [GeneratedRegex(@"(?<![\d,.])(\d{1,3}(?:,\d{3})+|\d+) of (\d{1,3}(?:,\d{3})+|\d+)(?![\d,])")]
    private static partial Regex OfTotal();

    [GeneratedRegex(@"^(?:[^:]{1,60}: )?(\d{1,3}(?:,\d{3})+|\d+) ([a-z]+)\b")]
    private static partial Regex Counted();

    private static long Number(string text) => long.Parse(text.Replace(",", ""), CultureInfo.InvariantCulture);

    /// <summary>The count a line of progress carries, if it carries one: "1,500 of 3,984: ..." is 1,500 of 3,984; "5,000 records read" is 5,000 records.</summary>
    public static (long Done, long? Total, string? Unit)? CountIn(string line)
    {
        if (OfTotal().Match(line) is { Success: true } of && Number(of.Groups[2].Value) is var total && total > 0 && Number(of.Groups[1].Value) is var done && done <= total)
            return (done, total, null);
        if (Counted().Match(line) is { Success: true } counted) return (Number(counted.Groups[1].Value), null, counted.Groups[2].Value);
        return null;
    }

    /// <summary>How many a second the step's count has risen, over the step so far; null when there is no count or no time has passed.</summary>
    public static double? PerSecond(Job job)
    {
        if (job.ProgressDone is not { } done || done <= 0 || job.StepStartedAt is not { } began || job.ProgressAt is not { } at) return null;
        var seconds = (at - began).TotalSeconds;
        return seconds > 0.5 ? done / seconds : null;
    }

    /// <summary>When a running job is expected to end. Null for a job that is not running, and when nothing supports an estimate.</summary>
    /// <param name="steps">The kind's steps, in order.</param>
    public static JobEstimate? Of(Job job, IReadOnlyList<string> steps, JobTypical typical, DateTimeOffset now)
    {
        if (job.State != JobState.Running) return null;
        var stepBegan = job.StepStartedAt ?? job.StartedAt ?? now;
        var elapsed = Math.Max((now - stepBegan).TotalSeconds, 0);

        // the step it is in: by the rate where its count has a total, else by how long the step took before
        double? stepLeft = null; var byRate = false; var byHistory = false;
        if (job.ProgressDone is { } done && job.ProgressTotal is { } total && done > 0 && total >= done && job.ProgressAt is { } at && (at - stepBegan).TotalSeconds is > 0.5 and var counted)
        {
            stepLeft = Math.Max(counted * (total - done) / done - (now - at).TotalSeconds, 0);
            byRate = true;
        }
        else if (job.Step is not null && typical.Steps.TryGetValue(job.Step, out var before))
        {
            stepLeft = Math.Max(before - elapsed, 0);
            byHistory = true;
        }
        // the steps still to come, where earlier jobs went through them
        var index = job.Step is null ? -1 : steps.ToList().IndexOf(job.Step);
        var later = index < 0 ? [] : steps.Skip(index + 1).ToList();
        double? whole = null;
        if (job.Step is null)
        {
            // it has not said which step it is in: only the whole job's time before says anything
            if (typical.BasedOn > 0 && job.StartedAt is { } started) { whole = Math.Max(typical.Seconds - (now - started).TotalSeconds, 0); byHistory = true; }
        }
        else if (stepLeft is not null)
        {
            if (later.Count == 0) whole = stepLeft;
            else if (typical.BasedOn > 0) { whole = stepLeft + later.Sum(s => typical.Steps.GetValueOrDefault(s)); byHistory = true; }
        }
        if (stepLeft is null && whole is null) return null;
        return new(whole is null ? null : now.AddSeconds(whole.Value), stepLeft is null ? null : now.AddSeconds(stepLeft.Value),
            byRate && byHistory ? "rate and history" : byRate ? "rate" : byHistory ? "history" : null);
    }
}
