using LinkedArtNet.Alignment.Authorities;
using LinkedArtNet.Alignment.Jobs;
using LinkedArtNet.Alignment.Reconciliation;
using LinkedArtNet.Alignment.Store;
using Wire = LinkedArtNet.Alignment.Client;

namespace LinkedArtNet.Alignment.Api;

/// <summary>
/// ENTITIES SIDE BY SIDE (the API split, piece 3, 2026-12-11): several entities with what tells them apart, and the two
/// answers a person gives of them: they are one thing (merged into the one kept) or two (noted, each as not the other).
/// What the workbench's "Compare and merge" page shows and does.
/// </summary>
public static class ComparisonEndpoints
{
    private const int AtMost = 20, SampleOf = 40, SampleShown = 6, IdentifiersShown = 16, PullsAtMost = 6;

    /// <summary>
    /// What an identifier is, for a person deciding whether it should follow a merge (the owner, 2026-11-24: of two entities' VIAF and
    /// LUX identifiers the page said only that the store had no record; one was dead and the other an American place's, learnt by
    /// following them). The store's record; else what a Wikidata item that gives the identifier says it is; else, for a source that
    /// can be asked, what it answers now (a few an answer, and none while a file loads) and kept.
    /// </summary>
    private static async Task<string?> SaysAsync(ProjectContext project, IAlignmentStore store, Equivalent q, Func<bool> mayPull, CancellationToken ct)
    {
        var record = await store.GetAuthorityAsync(q.Uri, ct);
        if (record is not null && (RecordSummary.Says(record) ?? record.Label) is { } known) return known;
        foreach (var item in await store.FindAuthoritiesBySameAsAsync(q.Uri, ct))
            if (item.Source == "wikidata") return $"Wikidata gives this identifier to {RecordSummary.Says(item) ?? item.Label}";
        if (!SourcePull.CanPull(q.Uri)) return null;
        var pulled = SourcePull.Read(record);
        if (pulled is null && mayPull())
        {
            try { pulled = await project.Pull.PullAsync(q.Uri, ct); }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException or InvalidOperationException) { return $"asked just now, and it could not be reached ({e.Message})"; }
        }
        if (pulled is null) return null;
        // a source that answers with something that is no record has usually withdrawn it: said so, in a person's words
        if (pulled.Error is { } error) return error.Contains("not with a record that could be read", StringComparison.Ordinal) ? "asked just now: its source gave no record for it. It has probably been withdrawn, and leads nowhere" : $"asked just now: {error}";
        var what = string.Join(": ", new[] { pulled.Label, pulled.Description }.Where(x => !string.IsNullOrWhiteSpace(x)));
        var facts = string.Join("; ", pulled.Facts.Take(2).Select(f => $"{f.Key} {f.Value}"));
        return (what.Length > 0 ? what : "a record with no name") + (facts.Length > 0 ? " · " + facts : "") + (pulled.SelfEcho ? " · this project's own earlier export, reflected back" : "");
    }

    /// <summary>The project's entities among those named, each once, as they stand now (one merged away is the one that stands for it).</summary>
    private static async Task<List<Entity>> NamedAsync(IAlignmentStore store, string dataset, IEnumerable<string> ids, CancellationToken ct)
    {
        var found = new List<Entity>();
        foreach (var id in ids.Select(x => x.Trim()).Where(x => x.Length > 0).Distinct(StringComparer.Ordinal).Take(AtMost))
            if (await store.ResolveEntityAsync(id, ct) is { } e && e.Dataset == dataset && found.All(f => f.Id != e.Id)) found.Add(e);
        return found;
    }

    public static void Map(RouteGroupBuilder v1)
    {
        v1.MapGet("/projects/{project}/comparison", async (string project, string? ids, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
        {
            var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Reviewer, ct);
            if (refused is not null) return refused;
            var context = (await projects.GetAsync(p!.Dataset, ct))!;
            var loading = await Maintaining.NowAsync(jobs, runner, ct) is not null;
            var pulls = 0;
            var compared = new List<Wire.ComparedEntity>();
            var weigh = new List<(Entity Entity, int Records, int Strings)>();
            foreach (var e in await NamedAsync(store, p.Dataset, (ids ?? "").Split(','), ct))
            {
                var strings = await store.StringsForEntityAsync(e.Id, 1000, ct);
                var counted = new List<Wire.CountedString>();
                foreach (var s in strings.Take(SampleOf))
                    counted.Add(new(s.String.Id, s.String.Raw, s.String.Context, context.Manifest.FieldName(s.String.Context), await store.RecordCountAsync(s.String.Id, ct)));
                var identifiers = new List<Wire.ComparedIdentifier>();
                foreach (var q in e.Equivalents.Take(IdentifiersShown))
                    identifiers.Add(new(q.Source, q.Uri, await SaysAsync(context, store, q, () => !loading && pulls++ < PullsAtMost, ct)));
                var clue = await context.Desk.ClueAsync(e, ct);
                var records = counted.Sum(x => x.Records);
                compared.Add(new(e.Id, e.Label, EntityEndpoints.Word(e.Class), EntityEndpoints.Word(e.Status), [.. e.Labels.Where(l => l != e.Label)], e.Lifespan?.Display, clue.Placement,
                    strings.Count, strings.Count(s => s.Decision.Method == DecisionMethod.Queued), records, (await store.RecordDecisionsForEntityAsync(e.Id, ct)).Count,
                    [.. counted.OrderByDescending(x => x.Records).Take(SampleShown)], identifiers, e.Equivalents.Count));
                weigh.Add((e, records, strings.Count));
            }
            // the one suggested to keep: one a person has confirmed, then the one in most records, then the one with more identifiers, then
            // most strings (the owner, 2026-12-01: the count of strings came first then, and spellings are not weight)
            var suggested = weigh.OrderByDescending(w => w.Entity.Status == EntityStatus.Confirmed).ThenByDescending(w => w.Records)
                .ThenByDescending(w => w.Entity.Equivalents.Count).ThenByDescending(w => w.Strings).FirstOrDefault().Entity?.Id;
            return Results.Ok(new Wire.Comparison(compared, suggested, weigh.Select(w => w.Entity.Class).Distinct().Count() > 1));
        })
        .WithName("CompareEntities").WithTags("Entities").WithSummary("Entities side by side, to tell whether they are one thing")
        .WithDescription("The entities named in \"ids\" (comma-separated, twenty at most), each with what tells it from the others: where a place lies, how much stands on it, the strings in most records, and what each of its identifiers is. An id that is not the project's is left out; one merged away is given as the entity that stands for it. THE BACK END MAY CALL OUT: an identifier it holds no record of is asked of its live source, six at most an answer and none while a file loads, and the answer is kept.")
        .Produces<Wire.Comparison>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status404NotFound);

        v1.MapPost("/projects/{project}/merges", (string project, Wire.MergeMany body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            EntityDetailEndpoints.ActAsync(http, access, store, projects, jobs, runner, project, body.Into, async (p, into, who) =>
            {
                var dataset = p.Project.Dataset;
                var all = await NamedAsync(store, dataset, (body.Entities ?? []).Append(into), ct);
                var keep = all.FirstOrDefault(e => e.Id == into);
                if (keep is null || all.Count < 2) throw new ArgumentException("Choose the one to keep among at least two of the project's entities.");
                EntityClass? cls = null;
                if (!string.IsNullOrWhiteSpace(body.Class) && (!EntityEndpoints.Read(body.Class, out cls) || cls is null)) throw new ArgumentException($"A class is one of: {string.Join(", ", Wire.EntityClasses.All)}.");
                var differ = all.Select(e => e.Class).Distinct().Count() > 1;
                var merged = new List<string>();
                var left = 0;
                try
                {
                    // an identifier left out is taken off whichever holds it first, so that it does not travel to the one kept
                    foreach (var uri in (body.Leave ?? []).Where(u => !string.IsNullOrWhiteSpace(u)).Distinct(StringComparer.Ordinal))
                        foreach (var e in all.Where(e => e.Equivalents.Any(q => q.Uri == uri)))
                        { await p.Curation.RemoveEquivalentAsync(dataset, e.Id, uri, who, ct); left++; }
                    foreach (var e in all.Where(e => e.Id != keep.Id))
                    {
                        await p.Curation.MergeAsync(dataset, e.Id, keep.Id, who, differ ? cls : null, ct);
                        merged.Add(e.Label ?? e.Id);
                    }
                    if (!string.IsNullOrWhiteSpace(body.Label) && body.Label.Trim() != keep.Label) await p.Curation.SetLabelAsync(dataset, keep.Id, body.Label, who, ct);
                }
                catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException or ArgumentException)
                {
                    if (merged.Count > 0) { projects.Invalidate(dataset); CheckLists.Forget(dataset); }
                    throw new InvalidOperationException(e.Message + (merged.Count == 0 ? "" : $" Merged before it: {string.Join(", ", merged)}."));
                }
                projects.Invalidate(dataset);
                CheckLists.Forget(dataset);
                return new(keep.Id, $"Merged {string.Join(", ", merged.Select(m => $"\"{m}\""))} into \"{keep.Label}\"{(left == 0 ? "" : $", {left} identifier{(left == 1 ? "" : "s")} left out")}.");
            }, ct))
        .Described("MergeEntities", "Merge several entities into one", "The entities named are merged into \"into\", which stands for all of them afterwards: strings, names and identifiers follow, and the old identifiers keep resolving to it. There is no way back. An identifier named in \"leave\" is first taken off whichever of them holds it, and does not go to the one kept. \"label\" is the kept entity's label afterwards, where given; \"class\" its class, used where the entities differ. If one merge is refused after others were made, the answer (409) says which were made.");

        v1.MapPost("/projects/{project}/entity/two-things", (string project, Wire.TwoThings body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            EntityDetailEndpoints.ActAsync(http, access, store, projects, jobs, runner, project, body.Id, async (p, id, who) =>
            {
                var dataset = p.Project.Dataset;
                var pair = await NamedAsync(store, dataset, [id, body.Other ?? ""], ct);
                if (pair.Count != 2) throw new ArgumentException("\"Two things\" is said of a pair: two different entities of the project.");
                var (a, b) = (pair[0], pair[1]);
                var because = string.IsNullOrWhiteSpace(body.Why) ? "" : " (" + body.Why.Trim() + ")";
                await p.Curation.NoteAsync(dataset, a.Id, who, $"{CurationService.TwoThings}{b.Id} \"{b.Label}\"{because}");
                await p.Curation.NoteAsync(dataset, b.Id, who, $"{CurationService.TwoThings}{a.Id} \"{a.Label}\"{because}");
                CheckLists.Forget(dataset);
                return new(a.Id, $"\"{a.Label}\" and \"{b.Label}\" noted as two things{(because.Length == 0 ? "" : ", with your reason")}; the pair is off the list.");
            }, ct))
        .Described("NoteTwoThings", "Say two entities are two things", "A note is left on each naming the other, with the reason where one is given, and the pair leaves the list of entities that may be one thing.");
    }
}
