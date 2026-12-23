using System.Text.Json;
using LinkedArtNet.Alignment.Jobs;
using LinkedArtNet.Alignment.Reconciliation;
using LinkedArtNet.Alignment.Store;
using Wire = LinkedArtNet.Alignment.Client;

namespace LinkedArtNet.Alignment.Api;

/// <summary>
/// THE OTHER LISTS (the API split, piece 3, 2026-12-11): what the desk set aside, the spellings of one thing and the act
/// that gathers them, what people decided by hand beside what the rules alone would do, the findings for the cataloguers,
/// and the project's overrides as a file. What the workbench's Set aside, Variants, By hand and For cataloguers pages show.
/// </summary>
public static class ListEndpoints
{
    private const int SkippedShown = 100, VariantsAtMost = 200, HandAtOnce = 100;

    private static Wire.EntityRef Ref(Entity e) => new(e.Id, e.Label, EntityEndpoints.Word(e.Class), EntityEndpoints.Word(e.Status));

    private static async Task<(ProjectContext? Context, IResult? Refused)> ReadAsync(HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, string project, CancellationToken ct)
    {
        var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Reviewer, ct);
        return refused is not null ? (null, refused) : ((await projects.GetAsync(p!.Dataset, ct))!, null);
    }

    private static async Task<IResult> ActAsync(HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, string project,
        Func<ProjectContext, string, Task<IResult>> act, CancellationToken ct)
    {
        var (context, refused) = await ReadAsync(http, access, store, projects, project, ct);
        if (refused is not null) return refused;
        if (await Maintaining.RefusalAsync(jobs, runner, ct) is { } maintenance) return maintenance;
        try { return await act(context!, ((Caller)http.Items[typeof(Caller)]!).Login!); }
        catch (IdentifierInUseException held)
        {
            return Results.Problem(detail: held.Message, statusCode: StatusCodes.Status409Conflict, title: "Held by another entity", extensions: new Dictionary<string, object?> { ["holder"] = held.Holder.Id });
        }
        catch (KeyNotFoundException none) { return ProjectEndpoints.Refuse(StatusCodes.Status404NotFound, "Not found", none.Message); }
        catch (Exception wrong) when (wrong is InvalidOperationException or ArgumentException) { return ProjectEndpoints.Refuse(StatusCodes.Status409Conflict, "Not done", wrong.Message); }
    }

    private static RouteHandlerBuilder Listed<T>(this RouteHandlerBuilder route, string name, string summary, string description) =>
        route.WithName(name).WithTags("Lists").WithSummary(summary).WithDescription(description)
            .Produces<T>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status404NotFound);

    private static RouteHandlerBuilder Changed<T>(this RouteHandlerBuilder route, string name, string summary, string description) =>
        route.WithName(name).WithTags("Lists").WithSummary(summary).WithDescription(description + " Refused with 503 while the back end is in maintenance.")
            .Produces<T>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict).ProducesProblem(StatusCodes.Status503ServiceUnavailable);

    private static Wire.FindingRow Of(Finding f, ProjectManifest manifest) =>
        new(f.Id, f.System, manifest.SystemName(f.System), f.RecordId, manifest.RecordUrl(f.System, f.RecordId), f.Title, f.Date, f.Field, manifest.FieldName(f.Field ?? ""), f.Value, f.Kind, f.Suggestion, f.Why, f.StringId,
            f.RaisedBy, f.RaisedAt, f.Status, f.StatusBy, f.StatusAt, f.Note);

    /// <summary>What the rules alone would do with a string a person decided, in a mark and a sentence.</summary>
    private static (string Mark, string Says) Says(Verdict? verdict, Outcome? outcome, string? rulesLabel, string? error)
    {
        var what = rulesLabel is null ? "" : $" \"{rulesLabel}\"";
        if (error is not null) return ("!", "The rules could not read it: " + error);
        if (verdict is null) return ("·", outcome switch
        {
            Outcome.Accepted or Outcome.Overridden => $"The rules alone would accept{what}.",
            Outcome.Queued or Outcome.Deferred => $"The rules alone would leave it to the desk{(what.Length > 0 ? ", with" + what + " first" : "")}.",
            Outcome.Decomposed => "The rules alone read it as a list of parts.",
            Outcome.Skipped => "The rules alone do not read it as a name.",
            _ => "The rules alone find nothing for it.",
        });
        return verdict switch
        {
            Verdict.Agree => ("=", "The rules alone choose the same."),
            Verdict.Disagree => ("≠", $"The rules alone would accept{what}: another record of a source this entity has an identifier from."),
            Verdict.Unverifiable => ("?", $"The rules alone would accept{what}, in a source this entity has no identifier from: nothing to compare."),
            Verdict.QueuedWithOld => ("·", "The rules alone would leave it to the desk; what was chosen is among their candidates."),
            Verdict.QueuedConflict => ("≠", $"The rules alone would leave it to the desk, with{what} first: another record of a source this entity has an identifier from."),
            Verdict.QueuedUnlinked => ("?", $"The rules alone would leave it to the desk{(what.Length > 0 ? ", with" + what + " first" : "")}; their candidates and this entity share no source to compare."),
            Verdict.OldOnly => ("·", "The rules alone find nothing for it."),
            Verdict.Decomposed => ("≠", "The rules alone read it as a list of parts, each decided for itself."),
            Verdict.OldLocal => ("·", "What was chosen has no identifier to compare" + (outcome is Outcome.Accepted ? $"; the rules alone would accept{what}." : outcome is Outcome.Queued ? $"; the rules alone would leave it to the desk{(what.Length > 0 ? ", with" + what + " first" : "")}." : "; the rules alone find nothing for it.")),
            _ => ("·", "The rules alone do not read it as a name."),
        };
    }

    public static void Map(RouteGroupBuilder v1)
    {
        // ---- set aside ----------------------------------------------------------------------------------------------------
        v1.MapGet("/projects/{project}/set-aside", async (string project, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, CancellationToken ct) =>
        {
            var (p, refused) = await ReadAsync(http, access, store, projects, project, ct);
            if (refused is not null) return refused;
            var dataset = p!.Project.Dataset;
            var parked = await store.ParkedStringsAsync(dataset, 500, ct);
            var mixed = parked.Where(x => x.Note?.StartsWith(ReviewService.SetAsideMixed, StringComparison.Ordinal) == true).ToList();
            var questions = parked.Where(x => x.Note?.StartsWith(ReviewService.SetAsideQuestion, StringComparison.Ordinal) == true).ToList();
            var skipped = parked.Except(mixed).Except(questions).ToList();
            Wire.SetAsideString Row(ParkedString x, string prefix) =>
                new(x.Id, x.Raw, x.Context, p.Manifest.FieldName(x.Context), x.Records, prefix.Length > 0 && x.Note is not null ? x.Note[prefix.Length..].TrimStart(':', ' ', '.') : x.Note, x.NoteBy, x.ParkedAt);
            return Results.Ok(new Wire.SetAside(
                [.. mixed.Select(x => Row(x, ReviewService.SetAsideMixed))], [.. questions.Select(x => Row(x, ReviewService.SetAsideQuestion))],
                [.. skipped.Take(SkippedShown).Select(x => Row(x, ""))], skipped.Count,
                [.. (await p.Desk.ReportedEntitiesAsync(dataset, ct)).Select(r => new Wire.ReportedEntity(Ref(r.Entity), r.Report))]));
        })
        .Listed<Wire.SetAside>("ListSetAside", "What the desk could not decide as it stood", "Strings whose records mean different things by them, strings set aside with a question, strings skipped with no reason (the latest hundred, with how many there are), and entities reported wrong from a card. A string here is still undecided; the first two kinds are out of the desk's lists and their counts until decided or put back, the skipped still wait at the desk's back. A report is marked dealt with by POST entity/report-dealt.");

        // ---- variants -----------------------------------------------------------------------------------------------------
        v1.MapGet("/projects/{project}/variants", async (string project, string? seed, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, CancellationToken ct) =>
        {
            var (p, refused) = await ReadAsync(http, access, store, projects, project, ct);
            if (refused is not null) return refused;
            if (string.IsNullOrWhiteSpace(seed)) return ProjectEndpoints.Refuse(StatusCodes.Status400BadRequest, "Nothing to look for", "Give \"seed\": a string or a word.");
            var groups = await p!.Curation.VariantsAsync(p.Project.Dataset, seed, VariantsAtMost, ct);
            return Results.Ok(new Wire.Variants(CurationService.SeedWord(seed), VariantsAtMost,
                [.. groups.Select(g => new Wire.VariantsOfEntity(g.Entity is null ? null : Ref(g.Entity), g.Entity is null ? [] : [.. g.Entity.Equivalents.Select(q => new Wire.EntityIdentifier(q.Source, q.Uri))],
                    [.. g.Strings.Select(s => new Wire.VariantString(s.String.Id, s.String.Raw, s.String.Context, p.Manifest.FieldName(s.String.Context), s.String.Occurrences, s.Decision?.Method))]))]));
        })
        .Listed<Wire.Variants>("ListVariants", "Every spelling of one thing", "The strings that contain the most distinctive word of \"seed\", grouped by the entity each stands on now; the group with no entity is the undecided. 200 strings at most, alphabetically: narrow the word to see the rest.");

        v1.MapPost("/projects/{project}/variants/cluster", (string project, Wire.Cluster body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, async (p, who) =>
            {
                var strings = body.Strings ?? [];
                var result = await p.Curation.ClusterAsync(p.Project.Dataset, strings, body.Entity, body.NewLabel, [.. (body.Identifiers ?? []).Where(u => !string.IsNullOrWhiteSpace(u))], who, string.IsNullOrWhiteSpace(body.Note) ? null : body.Note.Trim(), body.AnyField, ct);
                projects.Invalidate(p.Project.Dataset);
                CheckLists.Forget(p.Project.Dataset);
                return Results.Ok(new Wire.Done(result.Id, $"{strings.Count} string(s) clustered into {result.Label}."));
            }, ct))
        .Changed<Wire.Done>("ClusterVariants", "Say that several strings are one thing", "The strings named are decided onto one entity: an existing one (\"entity\"), or a new local authority with the label given. Identifiers named are attached to it. The spellings are kept as a person's decision that no run changes: in the fields the strings came from, or in any field of the project (\"anyField\").");

        // ---- decided by hand ----------------------------------------------------------------------------------------------
        v1.MapGet("/projects/{project}/by-hand", async (string project, string? by, int? skip, int? limit, bool? differing, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, CancellationToken ct) =>
        {
            var (p, refused) = await ReadAsync(http, access, store, projects, project, ct);
            if (refused is not null) return refused;
            var dataset = p!.Project.Dataset;
            var reviewers = await store.HandReviewersAsync(dataset, ct);
            if (by is not null && reviewers.All(r => r.Reviewer != by)) by = null;
            var total = by is null ? reviewers.Sum(r => r.Count) : reviewers.First(r => r.Reviewer == by).Count;
            var from = Math.Clamp(skip ?? 0, 0, Math.Max(0, total - 1));
            var rows = new List<Wire.HandDecided>();
            var read = 0;
            foreach (var item in await store.HandDecisionsAsync(dataset, by, Math.Clamp(limit ?? HandAtOnce, 1, HandAtOnce), from, ct))
            {
                read++;
                var entity = item.Decision.EntityId is null ? null : await store.ResolveEntityAsync(item.Decision.EntityId, ct);
                Verdict? verdict = null; Outcome? outcome = null; string? label = null, uri = null, error = null; var records = 0;
                try
                {
                    var e = await p.Reconciler.EvaluateAsync(dataset, item.String, includeStore: false, ct);
                    var best = (e.Accepted ?? e.Groups.FirstOrDefault(g => !g.Vetoed))?.Best.Candidate;
                    records = (await store.RecordsOfStringAsync(item.String.Id, null, null, ct)).Select(o => (o.System, o.RecordId)).Distinct().Count();
                    (verdict, outcome, label, uri) = (entity is null ? null : ShadowRun.Judge(entity, e), e.Outcome, best?.Label, best?.Uri);
                }
                catch (Exception ex) when (ex is not OperationCanceledException) { error = ex.Message; }
                var (mark, says) = Says(verdict, outcome, label, error);
                // the record the rules would choose is linked where the sentence names it and it is an authority's, not the project's own
                var link = uri is not null && verdict is not (Verdict.Agree or Verdict.QueuedWithOld) && says.Contains('"') && uri.StartsWith("http", StringComparison.Ordinal) && !uri.StartsWith(p.Scheme.Base, StringComparison.Ordinal) ? uri : null;
                rows.Add(new(new(item.String.Id, item.String.Raw, item.String.Context, p.Manifest.FieldName(item.String.Context)), records, item.Decision.DecidedAt, item.Decision.Reviewer,
                    entity is not null ? "entity" : item.Decision.Method == DecisionMethod.NotAName ? "not-a-name" : "by-record",
                    entity is null ? null : Ref(entity), entity is null ? [] : [.. entity.Equivalents.Select(q => new Wire.EntityIdentifier(AuthorityUris.SourceOf(q.Uri) ?? q.Source, q.Uri))],
                    verdict == Verdict.Agree, mark, says, link, link is null ? null : AuthorityUris.SourceOf(link)));
            }
            var agreeing = rows.Count(r => r.Agrees);
            return Results.Ok(new Wire.ByHand([.. reviewers.Select(r => new Wire.DeskReviewer(r.Reviewer, r.Count, r.First, r.Last))], by, total, from, read, agreeing,
                differing == true ? [.. rows.Where(r => !r.Agrees)] : rows));
        })
        .Listed<Wire.ByHand>("ListDecidedByHand", "What people decided, beside what the rules alone would do", "The decisions made at the desk, the earliest first, a hundred at a time (\"skip\"), of one reviewer (\"by\") or of all. Each is set beside what the rules would do with the string now if no one had decided it; the rules are asked without the project's own entities, so that what a decision made does not answer for itself. \"differing=true\" leaves out those the rules agree with. Each asking evaluates every string it lists: it takes some seconds.");

        // ---- for the cataloguers ------------------------------------------------------------------------------------------
        v1.MapGet("/projects/{project}/findings", async (string project, string? status, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, CancellationToken ct) =>
        {
            var (p, refused) = await ReadAsync(http, access, store, projects, project, ct);
            if (refused is not null) return refused;
            var dataset = p!.Project.Dataset;
            var showing = string.IsNullOrWhiteSpace(status) ? Finding.Open : status;
            return Results.Ok(new Wire.Findings(showing, new Dictionary<string, int>(await store.FindingCountsAsync(dataset, ct)),
                [.. (await store.FindingsAsync(dataset, showing == "all" ? null : showing, 500, ct)).Select(f => Of(f, p.Manifest))],
                [.. (await store.HyphenatedNamesAsync(dataset, ct)).Select(n => new Wire.JoinedName(n.Written, n.Reviewer, n.AddedAt))]));
        })
        .Listed<Wire.Findings>("ListFindings", "Things a source record could say better", "The cataloguers' list: a row is one finding on one record, a record's rows together. \"status\" is open (unless said), sent, mended, declined or all; 500 rows at most. With them, the names whose hyphen the export lost, each said at the desk to be one name.");

        v1.MapPost("/projects/{project}/findings/status", (string project, Wire.FindingStatus body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, async (p, who) =>
            {
                if (!await store.SetFindingStatusAsync(p.Project.Dataset, body.Id, body.Status, who, string.IsNullOrWhiteSpace(body.Note) ? null : body.Note.Trim(), ct)) throw new KeyNotFoundException("No such finding in this project.");
                return Results.Ok(new Wire.Done(body.Id.ToString(System.Globalization.CultureInfo.InvariantCulture), body.Status switch { Finding.Mended => "Marked as mended.", Finding.Declined => "Marked as declined.", Finding.Open => "Open again.", _ => "Changed." }));
            }, ct))
        .Changed<Wire.Done>("SetFindingStatus", "Mark a finding", "Mended (the record has been corrected in the catalogue), declined (it is right as it is, or will not be changed), or open again.");

        v1.MapPost("/projects/{project}/findings/send", (string project, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, async (p, who) =>
                Results.Ok(new Wire.FindingsSent([.. (await store.SendOpenFindingsAsync(p.Project.Dataset, who, ct)).Select(f => Of(f, p.Manifest))])), ct))
        .Changed<Wire.FindingsSent>("SendOpenFindings", "Take the open findings to send to a cataloguer", "Answers the open rows and marks each sent, with the date: for a cataloguer who works from a file. Nothing is sent anywhere by the back end.");

        v1.MapPost("/projects/{project}/findings/unjoin", (string project, Wire.NameToUnjoin body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, async (p, who) =>
            {
                if (string.IsNullOrWhiteSpace(body.Name)) throw new ArgumentException("Give \"name\": the name as written.");
                var read = await new HeadingResplit(store).UnjoinNameAsync(p.Project.Dataset, body.Name, p.Reconciler, ct);
                return Results.Ok(new Wire.Done(body.Name, $"\"{body.Name}\" is no longer kept as one name; {read} heading{(read == 1 ? "" : "s")} read again."));
            }, ct))
        .Changed<Wire.Done>("UnjoinName", "Take back a name joined at a hyphen", "The name is no longer kept as one, and its headings are read again, broken at the mark as the rules alone break them.");

        // ---- the overrides, as a file -------------------------------------------------------------------------------------
        v1.MapGet("/projects/{project}/overrides", async (string project, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, CancellationToken ct) =>
        {
            var (p, refused) = await ReadAsync(http, access, store, projects, project, ct);
            if (refused is not null) return refused;
            return Results.Text(await p!.Curation.ExportOverridesJsonAsync(p.Project.Dataset, ct), "application/json", System.Text.Encoding.UTF8);
        })
        .Listed<JsonElement>("GetOverrides", "The project's overrides, as a file", "Every spelling a person said always means one thing, in the shape of the house rules file the overrides first came from: the curated file as an output of review.");
    }
}
