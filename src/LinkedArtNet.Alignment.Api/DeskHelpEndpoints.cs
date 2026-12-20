using System.Diagnostics;
using System.Text.Json;
using LinkedArtNet.Alignment.Jobs;
using LinkedArtNet.Alignment.Reconciliation;
using LinkedArtNet.Alignment.Store;
using Wire = LinkedArtNet.Alignment.Client;

namespace LinkedArtNet.Alignment.Api;

/// <summary>
/// HELP AT THE DESK (step 6, 2026-12-11): an AI helper's reading of one waiting card, by two routes. ON DEMAND, one paid call
/// on the back end's key. BY FILE, for whoever has allowance elsewhere: the questions of a list are given out as text, and
/// the answers taken back. Either way the helper DECIDES NOTHING: its answer is kept and shown on the card, tied by a hash to
/// the question it was given, and a person presses the card's own buttons.
/// </summary>
public static class DeskHelpEndpoints
{
    /// <summary>The string's card as a helper is asked about it: a waiting string as today's rules read it, as the desk shows it.</summary>
    internal static async Task<(ReviewItem? Item, DeskQuestion? Question)> QuestionAsync(ProjectContext p, long id, IAlignmentStore store, CancellationToken ct)
    {
        var item = await p.Desk.GetAsync(id);
        if (item is null || item.String.Dataset != p.Project.Dataset) return (null, null);
        if (item.IsQueued)
            try { item = await p.Desk.LookAgainAsync(p.Project.Dataset, id) ?? item; }
            catch (Exception e) when (e is not OperationCanceledException) { /* the card as it was queued */ }
        return (item, Compose(p, item, await WorksAsync(store, item, ct)));
    }

    /// <summary>What the sources' records of the work say of the string, as its card shows it: kept answers only, nothing asked.</summary>
    internal static async Task<IReadOnlyList<WorkSays>> WorksAsync(IAlignmentStore store, ReviewItem item, CancellationToken ct) =>
        (item.Evidence.Reading?.Text ?? item.String.Raw) is { } readAs && readAs.Contains(',') ? (await new WorkLookup(store).ForAsync(item.String, readAs, ct)).Says : [];

    internal static DeskQuestion Compose(ProjectContext p, ReviewItem item, IReadOnlyList<WorkSays>? works = null) =>
        DeskAdvisor.Compose(item, p.Manifest.FieldName, p.Manifest.FieldAbout, p.Project.Description, p.Manifest.HomePlace, works);

    internal static Wire.DeskQuestion Of(ReviewItem item, DeskQuestion q) =>
        new(q.StringId, item.String.Raw, item.String.Context, q.Hash, q.Message, [.. q.Candidates.Select(c => new Wire.DeskQuestionCandidate(c.Number, c.Label, c.IsEntity))]);

    internal static Wire.DeskAdvice Of(DeskAdvice a, string? hashNow) =>
        new(a.Step, a.Candidate, a.CandidateLabel, a.Uris, a.Recommendation, a.Reasons, a.GeneralKnowledge, a.Confidence, a.ToCheck, a.Model, a.At, a.By, hashNow is not null && a.QuestionHash == hashNow, a.Failed)
        { InputTokens = a.InputTokens, OutputTokens = a.OutputTokens, Seconds = a.Seconds, About = a.About };

    public static void Map(RouteGroupBuilder v1)
    {
        v1.MapGet("/projects/{project}/desk/{id:long}/question", async (string project, long id, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, CancellationToken ct) =>
        {
            var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Reviewer, ct);
            if (refused is not null) return refused;
            var (item, question) = await QuestionAsync((await projects.GetAsync(p!.Dataset, ct))!, id, store, ct);
            if (item is null) return ProjectEndpoints.Refuse(StatusCodes.Status404NotFound, "Not found", $"The project has no string {id}.");
            return Results.Ok(new Wire.DeskQuestions(DeskAdvisor.Instructions, DeskAdvisor.SchemaJson(), [Of(item, question!)], null, 0));
        })
        .WithName("GetDeskQuestion").WithTags("Desk help").WithSummary("The question a helper would be asked about one card")
        .WithDescription("The very text: the instructions, the card as text and the shape of the answer, for an agent or a person to be given in place of the paid call. A waiting string is read as today's rules read it, as the desk shows it. `hash` names this question: send it back with the answer. Reads only; nothing is asked of anyone.")
        .Produces<Wire.DeskQuestions>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound);

        v1.MapGet("/projects/{project}/desk/questions", async (string project, string? method, string? context, long? after, int? limit, bool? all, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, DeskAdvisor advisor, CancellationToken ct) =>
        {
            var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Reviewer, ct);
            if (refused is not null) return refused;
            var list = string.IsNullOrWhiteSpace(method) ? DecisionMethod.Queued : method;
            if (list != DecisionMethod.Queued && !(DeskLists.IsList(list) && DeskLists.MethodOf(list) == DecisionMethod.Queued)) return ProjectEndpoints.Refuse(StatusCodes.Status400BadRequest, "Not a list of waiting strings", "A helper is asked only about strings that wait: \"method\" is \"queued\" or one of the desk's other lists of waiting strings.");
            var pc = (await projects.GetAsync(p!.Dataset, ct))!;
            var most = Math.Clamp(limit ?? 10, 1, 25);
            var field = string.IsNullOrWhiteSpace(context) ? null : context;
            // each card is read under today's rules, which takes seconds: a call gives what it can in a minute and says where to go on
            var clock = Stopwatch.StartNew();
            var questions = new List<Wire.DeskQuestion>();
            long at = after ?? 0, skipped = 0;
            long? next = null;
            while (true)
            {
                var item = await pc.Desk.NextAsync(p.Dataset, list, field, at);
                if (item is null) break;
                at = item.String.Id;
                if (all != true && await advisor.LatestAsync(p.Dataset, at, ct) is not null) { skipped++; continue; }
                var (read, question) = await QuestionAsync(pc, at, store, ct);
                if (read is not null) questions.Add(Of(read, question!));
                if (questions.Count >= most || clock.Elapsed > TimeSpan.FromSeconds(60)) { next = at; break; }
            }
            return Results.Ok(new Wire.DeskQuestions(DeskAdvisor.Instructions, DeskAdvisor.SchemaJson(), questions, next, skipped));
        })
        .WithName("ListDeskQuestions").WithTags("Desk help").WithSummary("The questions of a list of waiting strings, for a helper elsewhere")
        .WithDescription("The second route to help: the questions a helper would be asked about the strings of a list (`method`: `queued` or a list of names the project already has; `context`: one field), up to `limit` (10 unless said, 25 at most) or what a minute allows, in the desk's order from `after`. A string that already has an answer is passed over unless `all`; `skipped` counts them. `next` is the `after` to go on with, null at the end of the list. Answer each as `schema` says and send the answers to `desk/answers` with each question's `hash`. Reads only.")
        .Produces<Wire.DeskQuestions>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound);

        v1.MapPost("/projects/{project}/desk/answers", async (string project, Wire.DeskAnswers body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, DeskAdvisor advisor, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
        {
            var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Operator, ct);
            if (refused is not null) return refused;
            if (await Maintaining.RefusalAsync(jobs, runner, ct) is { } maintenance) return maintenance;
            if (string.IsNullOrWhiteSpace(body.Model)) return ProjectEndpoints.Refuse(StatusCodes.Status400BadRequest, "No model named", "Say in \"model\" what answered, as it is to be said on the cards.");
            if (body.Answers is not { Count: > 0 and <= 200 }) return ProjectEndpoints.Refuse(StatusCodes.Status400BadRequest, "Between 1 and 200 answers", "Send between 1 and 200 answers in one call.");
            var pc = (await projects.GetAsync(p!.Dataset, ct))!;
            var by = ((Caller)http.Items[typeof(Caller)]!).Login!;
            var results = new List<Wire.DeskAnswerTaken>();
            foreach (var a in body.Answers)
            {
                var (item, question) = await QuestionAsync(pc, a.StringId, store, ct);
                if (item is null) { results.Add(new(a.StringId, false, "The project has no such string.")); continue; }
                if (!item.IsQueued) { results.Add(new(a.StringId, false, "The string no longer waits: it has been decided.")); continue; }
                var advice = await advisor.TakeAsync(p.Dataset, question!, a.Hash, a.Answer.GetRawText(), body.Model.Trim(), by);
                results.Add(new(a.StringId, advice.Failed is null, advice.Failed));
            }
            return Results.Ok(new Wire.DeskAnswersTaken(results.Count(r => r.Kept), results));
        })
        .WithName("TakeDeskAnswers").WithTags("Desk help").WithSummary("Take a helper's answers made elsewhere")
        .WithDescription("Each answer is the JSON object the question's `schema` describes, with the string's id and the `hash` of the question it answers. An answer is kept, in place of any before it, when its string still waits, its hash is that of the card as it stands now, its step is one a card offers and the candidate it chooses is one the question gave; otherwise it is refused, with why, and the others are still taken. A kept answer is shown on the card with \"file\" before the model's name. NOTHING IS DECIDED by an answer.")
        .Produces<Wire.DeskAnswersTaken>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        v1.MapPost("/projects/{project}/desk/{id:long}/ask-helper", async (string project, long id, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, DeskAdvisor advisor, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
        {
            var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Operator, ct);
            if (refused is not null) return refused;
            if (await Maintaining.RefusalAsync(jobs, runner, ct) is { } maintenance) return maintenance;
            if (!advisor.HasKey) return ProjectEndpoints.Refuse(StatusCodes.Status409Conflict, "The helper has no key", "The AI helper has no key: put ANTHROPIC_API_KEY=... in the back end's deploy/api/.env (see the .env.example beside it) and start it again. The question can still be had as text and answered elsewhere.");
            var (item, question) = await QuestionAsync((await projects.GetAsync(p!.Dataset, ct))!, id, store, ct);
            if (item is null) return ProjectEndpoints.Refuse(StatusCodes.Status404NotFound, "Not found", $"The project has no string {id}.");
            if (!item.IsQueued) return ProjectEndpoints.Refuse(StatusCodes.Status409Conflict, "Not waiting", "The string has been decided: a helper is asked only about a card that waits.");
            var advice = await advisor.AskAsync(p.Dataset, question!, ((Caller)http.Items[typeof(Caller)]!).Login!, ct);
            return Results.Ok(Of(advice, question!.Hash));
        })
        .WithName("AskHelperAboutCard").WithTags("Desk help").WithSummary("Ask the AI helper about one card")
        .WithDescription("THIS SPENDS MONEY on the back end's own key: the card as text (the string, the records it comes from, its candidates) is sent to a model, which answers within a minute or so; the call waits for it. The answer is kept and comes back, with the tokens it took; `failed` says why when there is none, and an answer that stood before is then left standing. NOTHING IS DECIDED by it.")
        .Produces<Wire.DeskAdvice>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status409Conflict).ProducesProblem(StatusCodes.Status503ServiceUnavailable);
    }
}
