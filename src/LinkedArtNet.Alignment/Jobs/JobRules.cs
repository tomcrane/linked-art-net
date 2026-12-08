namespace LinkedArtNet.Alignment.Jobs;

/// <summary>
/// WHAT MAY RUN BESIDE WHAT (the API split, piece 2, 2026-12-08). The rules a person kept by hand until now, kept by the runner:
/// <list type="bullet">
/// <item>AN AUTHORITY LOAD RUNS ALONE. It starts only when nothing is running, nothing starts while it runs, and nothing asked
/// for after a waiting load starts before it (or a busy back end would never reach the load).</item>
/// <item>THE JOBS OF ONE PROJECT RUN ONE AT A TIME, unless they only read: a job that writes a project runs beside no other job
/// of that project (an output written during a build would be of a project half built), and a job never overtakes an earlier
/// waiting job of its own project.</item>
/// <item>JOBS OF DIFFERENT PROJECTS, and jobs that only read, run beside each other, up to the number the back end allows at once.</item>
/// </list>
/// </summary>
public static class JobRules
{
    /// <summary>The waiting job to start now, or null when none may start.</summary>
    /// <param name="running">The jobs running now.</param>
    /// <param name="waiting">The jobs waiting, the one asked for first first.</param>
    /// <param name="natureOf">A kind's nature; a kind this back end does not know only fails, and is treated as reading.</param>
    /// <param name="atOnce">How many jobs may run at once.</param>
    public static string? Next(IReadOnlyList<Job> running, IReadOnlyList<Job> waiting, Func<string, JobNature> natureOf, int atOnce)
    {
        if (running.Count >= Math.Max(atOnce, 1)) return null;
        if (running.Any(r => natureOf(r.Kind) == JobNature.Loads)) return null;
        var passedOver = new HashSet<string>(StringComparer.Ordinal); // projects with an earlier job still waiting
        var writeOfNoProjectWaits = false;
        foreach (var job in waiting)
        {
            var nature = natureOf(job.Kind);
            if (nature == JobNature.Loads) return running.Count == 0 ? job.Id : null;
            if (job.Dataset is null)
            {
                // a job of no one project that writes is taken to write anywhere: it runs beside nothing that writes
                if (nature == JobNature.Writes && (running.Any(r => natureOf(r.Kind) == JobNature.Writes) || writeOfNoProjectWaits)) { writeOfNoProjectWaits = true; continue; }
                return job.Id;
            }
            if (passedOver.Contains(job.Dataset)) continue;
            var beside = running.Where(r => r.Dataset is null ? natureOf(r.Kind) == JobNature.Writes : string.Equals(r.Dataset, job.Dataset, StringComparison.Ordinal)).ToList();
            var clash = nature == JobNature.Writes ? beside.Count > 0 : beside.Any(r => natureOf(r.Kind) == JobNature.Writes);
            if (clash) { passedOver.Add(job.Dataset); continue; }
            return job.Id;
        }
        return null;
    }
}
