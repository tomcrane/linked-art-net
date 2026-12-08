using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Alignment.Jobs;
using LinkedArtNet.Alignment.Store;
using Job = LinkedArtNet.Alignment.Jobs.Job;
using JobTypical = LinkedArtNet.Alignment.Jobs.JobTypical;

namespace LinkedArtNet.Alignment.Api.Tests;

/// <summary>Counts read from what a step reports, and the estimates made from them and from earlier jobs (no store needed).</summary>
public class JobEstimatesTests
{
    [Theory]
    [InlineData("1500 of 3984: accepted 700 (exact-single 12), queued 90", 1500L, 3984L, null)]
    [InlineData("1,500 of 3,984", 1500L, 3984L, null)]
    [InlineData("5,000 records read, 41,200 occurrences of 3,100 strings", 5000L, null, "records")]
    [InlineData("FASTTopical.marcxml: 100,000 records read in all", 100000L, null, "records")]
    [InlineData("20,000,000 triples read, 1,200 staged", 20000000L, null, "triples")]
    public void A_count_is_read_from_a_line_of_progress(string line, long done, long? total, string? unit)
    {
        var count = JobEstimates.CountIn(line);
        Assert.NotNull(count);
        Assert.Equal((done, total, unit), count!.Value);
    }

    [Theory]
    [InlineData("building records")]
    [InlineData("reading ulan.nt.gz")]
    [InlineData("second pass over 29 queued strings")]
    public void A_line_with_no_count_gives_none(string line) => Assert.Null(JobEstimates.CountIn(line));

    private static readonly DateTimeOffset Now = new(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);
    private static Job Running(string? step, double stepSecondsAgo, long? done = null, long? total = null, double jobSecondsAgo = 1000) =>
        new("j1", "k", "p", "{}", "olga", "bench", JobState.Running, Now.AddSeconds(-jobSecondsAgo - 5), Now.AddSeconds(-jobSecondsAgo), null, step, null, null, false, 3,
            step is null ? null : Now.AddSeconds(-stepSecondsAgo), done, total, null, done is null ? null : Now);

    [Fact]
    public void A_step_with_a_total_is_estimated_from_its_rate()
    {
        // a quarter done in 100 seconds: 300 more
        var estimate = JobEstimates.Of(Running("only", 100, 250, 1000), ["only"], JobTypical.None, Now);
        Assert.NotNull(estimate);
        Assert.Equal("rate", estimate!.Basis);
        Assert.Equal(Now.AddSeconds(300), estimate.StepEnd);
        Assert.Equal(Now.AddSeconds(300), estimate.End); // the kind's last step: the job ends with it
    }

    [Fact]
    public void The_steps_still_to_come_are_added_from_how_long_they_took_before()
    {
        var typical = new JobTypical(900, new Dictionary<string, double> { ["first"] = 400, ["second"] = 300, ["third"] = 200 }, 2);
        // in the first step, by the rate: 100 seconds left; then 300 and 200
        var byRate = JobEstimates.Of(Running("first", 100, 500, 1000), ["first", "second", "third"], typical, Now);
        Assert.Equal("rate and history", byRate!.Basis);
        Assert.Equal(Now.AddSeconds(100), byRate.StepEnd);
        Assert.Equal(Now.AddSeconds(600), byRate.End);
        // in the second step with no count: it took 300 before and has had 120; then 200
        var byHistory = JobEstimates.Of(Running("second", 120), ["first", "second", "third"], typical, Now);
        Assert.Equal("history", byHistory!.Basis);
        Assert.Equal(Now.AddSeconds(180), byHistory.StepEnd);
        Assert.Equal(Now.AddSeconds(380), byHistory.End);
        // a step that has overrun its time before is expected at any moment, not in the past
        Assert.Equal(Now.AddSeconds(200), JobEstimates.Of(Running("second", 500), ["first", "second", "third"], typical, Now)!.End);
    }

    [Fact]
    public void Where_nothing_supports_an_estimate_none_is_given()
    {
        Assert.Null(JobEstimates.Of(Running("first", 100), ["first", "second"], JobTypical.None, Now));
        // a count with no total says how fast, not how long
        Assert.Null(JobEstimates.Of(Running("first", 100, 5000), ["first", "second"], JobTypical.None, Now));
        // a rate for the step, and nothing known of the steps after it: the step's end only
        var stepOnly = JobEstimates.Of(Running("first", 100, 500, 1000), ["first", "second"], JobTypical.None, Now);
        Assert.Equal(Now.AddSeconds(100), stepOnly!.StepEnd);
        Assert.Null(stepOnly.End);
        // a job that is not running has none
        Assert.Null(JobEstimates.Of(Running("only", 100, 250, 1000) with { State = JobState.Done }, ["only"], JobTypical.None, Now));
    }

    [Fact]
    public void The_rate_is_the_count_over_the_step_so_far()
    {
        Assert.Equal(2.5, JobEstimates.PerSecond(Running("only", 100, 250, 1000)));
        Assert.Null(JobEstimates.PerSecond(Running("only", 100)));
    }
}

/// <summary>The same, as the running back end gives it for a job.</summary>
[Collection("api")]
public class ProgressTests(ApiFixture fixture)
{
    private async Task<string> ProjectAsync()
    {
        var project = "api-" + Guid.NewGuid().ToString("N")[..10];
        var now = DateTimeOffset.UtcNow;
        await fixture.Store.UpsertProjectAsync(new Project(project, "A project for the API's tests", null, $"https://data.example.org/{project}/", LinkedArtNet.Alignment.Reconciliation.ProjectManifest.FromJson(null).ToJson(), now, now));
        await fixture.Store.UpsertUserAsync("olga", null);
        await fixture.Store.SetMembershipAsync(project, "olga", ProjectRole.Operator);
        return project;
    }

    [ApiFact]
    public async Task A_running_job_says_how_far_its_step_has_got_and_when_it_is_expected_to_end()
    {
        var project = await ProjectAsync();
        var client = fixture.Client();
        var asked = await client.AskAsync("olga", new JobRequest("test-count", project, null));
        Assert.Null(asked.Progress);
        Assert.Null(asked.Estimate);

        // the count the step reported in a line of its progress reaches whoever follows within a moment
        var until = DateTime.UtcNow.AddSeconds(30);
        var job = await client.JobAsync("olga", asked.Id);
        while (job.Progress?.Done is null && DateTime.UtcNow < until) { await Task.Delay(200); job = await client.JobAsync("olga", asked.Id); }
        Assert.Equal("running", job.State);
        Assert.Equal("counting", job.Progress!.Step);
        Assert.Equal(1, job.Progress.StepNumber);
        Assert.Equal(1, job.Progress.StepCount);
        Assert.Equal(3, job.Progress.Done);
        Assert.Equal(10, job.Progress.Total);
        Assert.NotNull(job.Progress.StepStartedAt);
        Assert.NotNull(job.Estimate);
        Assert.Equal("rate", job.Estimate!.Basis);
        Assert.True(job.Estimate.End > DateTimeOffset.UtcNow.AddSeconds(-5));
        Assert.Equal(job.Estimate.End, job.Estimate.StepEnd);
        // in a list too, without the steps' times
        var listed = Assert.Single((await client.JobsAsync("olga", project)).Items, j => j.Id == asked.Id);
        Assert.Equal(3, listed.Progress!.Done);
        Assert.Null(listed.StepTimes);

        await client.StopAsync("olga", asked.Id);
        var ended = await fixture.EndedAsync(client, "olga", asked.Id);
        Assert.Null(ended.Progress);
        Assert.Null(ended.Estimate);
        Assert.Equal("counting", Assert.Single(ended.StepTimes!).Step);
        Assert.NotNull(ended.StepTimes![0].Seconds);
    }

    [ApiFact]
    public async Task How_long_a_jobs_steps_took_is_kept_and_estimates_the_next_job_like_it()
    {
        var project = await ProjectAsync();
        var client = fixture.Client();
        var first = await fixture.EndedAsync(client, "olga", (await client.AskAsync("olga", new JobRequest("test-steps", project, null))).Id);
        Assert.Equal("done", first.State);
        Assert.Equal(["first", "second"], first.StepTimes!.Select(s => s.Step));
        Assert.All(first.StepTimes!, s => Assert.True(s.Seconds >= 0.2, $"{s.Step} took {s.Seconds}"));

        // the next job like it: the last one's times are what it is estimated from
        var next = await client.AskAsync("olga", new JobRequest("test-steps", project, null));
        var typical = await fixture.Jobs.TypicalAsync((await fixture.Jobs.GetAsync(next.Id))!);
        Assert.Equal(1, typical.BasedOn);
        Assert.True(typical.Seconds >= 0.4);
        Assert.True(typical.Steps["first"] >= 0.2 && typical.Steps["second"] >= 0.2);
        // a job of another project, or asked with other arguments, is not like it
        var other = await ProjectAsync();
        var elsewhere = await client.AskAsync("olga", new JobRequest("test-steps", other, null));
        Assert.Equal(0, (await fixture.Jobs.TypicalAsync((await fixture.Jobs.GetAsync(elsewhere.Id))!)).BasedOn);
        await fixture.EndedAsync(client, "olga", next.Id);
        await fixture.EndedAsync(client, "olga", elsewhere.Id);
    }
}
