using LinkedArtNet.Alignment.Jobs;
using LinkedArtNet.Alignment.Reconciliation;
using LinkedArtNet.Alignment.Store;
using Wire = LinkedArtNet.Alignment.Client;

namespace LinkedArtNet.Alignment.Api;

/// <summary>
/// THE FAMILIES OF NAMES (the API split, piece 3, 2026-12-11): the families found among a project's names of bodies, one
/// family whole with what was said of it and what the AI helper proposes, what a person says of it, and the asking of the
/// helper. What the workbench's Families page shows and does.
/// </summary>
public static class FamilyEndpoints
{
    // the held list costs the whole families plan, four seconds on pmc-2026 (2026-12-16): held ten minutes, and made again at once
    // when a name it offers is no longer waiting (decided at the desk), or when a family is said of or carried out
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, (DateTimeOffset At, Wire.FamiliesHeld Held)> HeldLists = new(StringComparer.Ordinal);
    private const int PlacesShown = 6;

    private static string? Word(FamilyRule? rule) => rule is null ? null : rule.Left ? "left" : "kept";

    /// <summary>The helper's standing answer for a family: its latest that did not fail.</summary>
    private static async Task<FamilyAdvice?> StandingAsync(FamilyAdvisor advisor, string dataset, Family one, CancellationToken ct) =>
        await advisor.LatestAsync(dataset, one.Key, ct) is { Failed: null } a ? a : null;

    private static Wire.FamilyDetail Detail(ProjectContext project, FamilyView view, FamilyAdvisor advisor, FamilyAdvice? advice)
    {
        var f = view.One!;
        var dataset = project.Project.Dataset;
        var manifest = project.Manifest;
        var said = view.SaidOfOne;
        var suggested = FamilyDesk.Suggested(f, advice);
        string Letter(string folded) => FamilyDesk.LetterOf(view, said, suggested, advice is not null, folded);
        string Raw(string folded) => f.Names.FirstOrDefault(n => n.Folded == folded)?.Raw ?? folded;
        var moved = advice is { Checked: not null } ? advice.SortedOtherwise(whatIsKept: true) : [];

        (string Kind, string Reason)? Advised(string folded)
        {
            if (advice is null) return null;
            if (advice.Things.FirstOrDefault(t => t.Names.Contains(folded)) is { } thing) return ("one of " + thing.Label, "");   // the thing's reason is said once, at its head
            if (advice.NotOfFamily.FirstOrDefault(x => x.Name == folded) is { } not) return ("not of this family", not.Reason);
            if (advice.Apart.FirstOrDefault(x => x.Name == folded) is { } apart) return ("apart", apart.Reason);
            return null;
        }

        var rows = f.Names.Select(n => (Name: n, Letter: Letter(n.Folded))).OrderBy(x => x.Letter.Length > 0 ? x.Letter : "~").ThenByDescending(x => x.Name.Records).ToList();
        var groups = rows.GroupBy(x => x.Letter).Select(group =>
        {
            var helperThing = group.Key.Length == 1 && advice is not null && FamilyDesk.Letters.IndexOf(group.Key[0]) is var at && at >= 0 && at < advice.Things.Count ? advice.Things[at] : null;
            return new Wire.FamilyGroup(group.Key, group.Key.Length == 0 ? null : helperThing?.Label ?? group.First().Name.Raw, helperThing?.Reason, group.Sum(x => x.Name.Records),
                [.. group.Select(x =>
                {
                    var n = x.Name;
                    var places = view.Places.TryGetValue(n.Folded, out var p) ? p : [];
                    var word = x.Letter.Length == 0 ? Advised(n.Folded) : null;
                    return new Wire.FamilyNameRow(n.Folded, n.Raw, n.StringIds[0], [.. n.Fields.Select(manifest.FieldName)], n.Records,
                        [.. places.Take(PlacesShown).Select(pl => new Wire.PlaceCount(pl.Place, pl.Records))], Math.Max(0, places.Count - PlacesShown),
                        n.Folded == f.Key, said is not null && !said.Names.Contains(n.Folded), moved.Contains(n.Folded), word?.Kind, word?.Reason,
                        view.Years.TryGetValue(n.Folded, out var span) ? span.First : null, view.Years.TryGetValue(n.Folded, out var span2) ? span2.Last : null);
                })]);
        }).ToList();

        var used = f.Names.Select(n => Letter(n.Folded)).Where(l => l.Length == 1).Select(l => FamilyDesk.Letters.IndexOf(l[0]) + 1).DefaultIfEmpty(0).Max();
        var offered = FamilyDesk.Letters.Take(Math.Min(FamilyDesk.Letters.Length, used + 2)).Select(c => c.ToString()).ToList();

        var relations = FamilyDesk.RelationsOffered(said, advice).Select(x => new Wire.OfferedRelation(x.Key, x.Relation.FromLabel.Length > 0 ? x.Relation.FromLabel : Raw(x.Relation.From), FamilyRelation.Says(x.Relation.Kind),
            x.Relation.ToLabel.Length > 0 ? x.Relation.ToLabel : x.Relation.To is not null ? Raw(x.Relation.To) : "", x.Relation.To is not null, x.Relation.When, x.Relation.Note, x.Relation.Checked, x.Relation.Source, x.Kept)).ToList();

        Wire.HelperAnswer? answer = null;
        if (advice is not null)
        {
            Wire.HelperVerdict? verdict = null;
            if (advice.Checked is { } first)
            {
                var rounds = advice.Before().Append(advice).ToList();
                // called apart by one and not of the family by the other: in no thing either way
                var relabelled = advice.NotOfFamily.Select(x => x.Name).Where(n => first.Apart.Any(x => x.Name == n))
                    .Concat(advice.Apart.Select(x => x.Name).Where(n => first.NotOfFamily.Any(x => x.Name == n))).ToList();
                verdict = new(moved.Count == 0, rounds.AsEnumerable().Reverse().TakeWhile(r => r.Sorting() == advice.Sorting()).Count(), [.. moved.Select(Raw)], [.. relabelled.Select(Raw)],
                    [.. rounds.Select((r, k) => new Wire.HelperRound(r.Model, k == 0 ? 0 : r.SortedOtherwise(whatIsKept: true).Count))]);
            }
            answer = new(advice.Model, advice.At, advice.Checked?.Model, advisor.Other(advice.Model), advice.Summary, advice.Changes, advice.ByPlace,
                [.. advice.Records.Select(r => new Wire.RecordToCheck(Raw(r.Name), r.Place, r.Probably, r.Reason))], advice.InputTokens, advice.OutputTokens, advice.Seconds, advice.Dollars,
                advice.Checked is { OutputTokens: > 0, Dollars: { } before } ? before : null, advice.RenamedIsOne, advice.AlsoLookFor, verdict);
        }
        var asking = advisor.AskingNow(dataset, f.Key);
        var failed = asking is not null ? null : advisor.FailedLatest(dataset, f.Key) is { } bad ? $"{bad.Model}{(bad.Checked is { } c ? $", checking {c.Model}'s answer" : "")}, at {bad.At:HH:mm} UTC: {bad.Failed}" : null;

        var subjectsHere = view.SubjectFields.Count > 0 && f.Names.Any(n => n.Fields.Any(x => view.SubjectFields.Contains(manifest.FieldName(x))));
        return new Wire.FamilyDetail(f.Key, view.SeedWhole, f.Seeds, f.Names.Count, f.Records, view.All.Count, view.Fields, view.OnAsking, view.Joined, view.Notice, subjectsHere ? view.SubjectFields : [],
            view.PlaceField is not null, manifest.RenamedIsOne,
            said is null ? null : new(said.Left, said.Things.Count, said.By, said.At, f.Names.Count(n => !said.Names.Contains(n.Folded))),
            said is null && advice is null && suggested.Count > 0, offered, groups, relations, [.. FamilyRelation.Kinds.Select(k => new Wire.RelationKind(k.Kind, k.Says))],
            new(advisor.HasKey, advisor.Model, advisor.CheckModel, asking is { } now ? new(now.Since, now.Model, now.Checking) : null, failed, answer));
    }

    /// <summary>The plans for the one family in view, as the command line makes them: a reconciler with no sources, the desk and curation of its own.</summary>
    private static async Task<(FamilyApply Applier, IReadOnlyList<ThingPlan> Plans)> PlansAsync(ProjectContext context, IAlignmentStore store, FamilyView view, CancellationToken ct)
    {
        var reconciler = new Reconciler(store, context.Scheme, [], context.Manifest.ToOptions());
        var applier = new FamilyApply(store, reconciler, new ReviewService(store, context.Scheme, reconciler), new CurationService(store, context.Scheme, reconciler));
        if (view.SaidOfOne is not { Left: false } rule) return (applier, []);
        return (applier, [.. (await applier.PlanAsync(context.Project.Dataset, context.Manifest with { Families = [rule] }, ct)).Where(pl => pl.Family == rule.Key)]);
    }

    private static Wire.FamilyPlan PlanOf(string key, FamilyRule? said, IReadOnlyList<ThingPlan> plans) =>
        new(key, said is { Left: false }, [.. plans.Select(pl => new Wire.FamilyPlanThing(pl.Thing.Name, pl.Thing.Names.Count, pl.Target?.Id, pl.Target?.Label, pl.Target is null ? null : pl.Why, pl.Target is null ? pl.Held : null,
            [.. pl.Merge.Select(m => $"{m.Entity.Label}, which holds only this thing's names ({m.Strings} name{(m.Strings == 1 ? "" : "s")}, {m.Records:N0} record{(m.Records == 1 ? "" : "s")})")],
            [.. pl.Move.GroupBy(x => x.From.Id).Select(g => $"{g.Count()} name{(g.Count() == 1 ? "" : "s")} ({g.Sum(x => x.String.Records):N0} records) off {g.First().From.Label}, which holds other names too: {string.Join("; ", g.Take(4).Select(x => $"\"{x.String.String.Raw}\""))}")],
            pl.Decide.Count, pl.Decide.Sum(x => x.Records), [.. pl.Decide.OrderByDescending(x => x.Records).Take(5).Select(x => $"\"{x.String.Raw}\" ({x.Records:N0})")], pl.Housed.Count, pl.NotMatched.Count))],
            plans.Sum(pl => pl.Merge.Count), plans.Sum(pl => pl.Move.Count), plans.Sum(pl => pl.Decide.Count), plans.Sum(pl => pl.Decide.Sum(x => x.Records)), plans.Count(pl => pl.Target is null), plans.Sum(pl => pl.NotMatched.Count));

    public static void Map(RouteGroupBuilder v1)
    {
        v1.MapGet("/projects/{project}/families", async (string project, int? skip, int? limit, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, CancellationToken ct) =>
        {
            var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Reviewer, ct);
            if (refused is not null) return refused;
            var context = (await projects.GetAsync(p!.Dataset, ct))!;
            var view = await FamilyDesk.ViewAsync(context, store, null, null, ct);
            // those a decision would settle most in first: by all their records a family whose names the rules had matched led the list
            var stands = await store.StandingAsync(p.Dataset, 8, ct); // the front page's own asking, so that the one held answer serves both
            var worth = await FamilyWorth.OfAsync(store, p.Dataset, context.Manifest, view.All, ct, FamilyWorth.Stamp(stands));
            var (line, byShare) = FamilyWorth.Line(stands);
            var ordered = view.All.OrderByDescending(f => worth[f.Key].Records).ThenByDescending(f => f.Records).ToList();
            return Results.Ok(new Wire.FamilyList(view.All.Count, view.Fields, [.. ordered.Skip(Math.Max(0, skip ?? 0)).Take(Math.Clamp(limit ?? 50, 1, 200)).Select(f =>
                new Wire.FamilySummary(f.Key, f.Seeds, f.Names.Count, f.Records, [.. f.Names.Take(4).Select(n => new Wire.NameCount(n.Raw, n.Records))],
                    Word(f.Seeds.Select(x => view.Said.TryGetValue(x, out var s) ? s : null).FirstOrDefault(x => x is not null)), worth[f.Key].Records, worth[f.Key].Names))],
                line, line == 0 ? 0 : ordered.Count(f => worth[f.Key].Records >= line),
                line == 0 ? 0 : ordered.Count(f => worth[f.Key].Records >= line && !f.Seeds.Any(view.Said.ContainsKey)), byShare));
        })
        .WithName("ListFamilies").WithTags("Families").WithSummary("The families found among a project's names of bodies")
        .WithDescription("Names that hold the same word or phrase, found from the strings alone: no authority is asked and no decision read. Those a decision would settle most in come first: \"settles\" is the records of a family's names that still wait or had nothing found, \"line\" what ten desk cards settle by the project's own average (an estimate of where the desk does as well) or, where that is less, one in fifty of the project's records (\"lineByShare\": a small project); \"aboveLine\" the families at or over it. Before any name is matched nothing is known of what a family would settle: \"line\" is 0 and the families are by their records. \"skip\" and \"limit\" (50 unless said, 200 at most) page through them. The names are read once and held ten minutes, so the first asking of a large project takes some seconds.")
        .Produces<Wire.FamilyList>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status404NotFound);

        v1.MapGet("/projects/{project}/family", async (string project, string? seed, string? also, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, FamilyAdvisor advisor, CancellationToken ct) =>
        {
            var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Reviewer, ct);
            if (refused is not null) return refused;
            if (string.IsNullOrWhiteSpace(seed)) return ProjectEndpoints.Refuse(StatusCodes.Status400BadRequest, "No family named", "Give \"seed\": a word or phrase of the family.");
            var context = (await projects.GetAsync(p!.Dataset, ct))!;
            var view = await FamilyDesk.ViewAsync(context, store, seed, also, ct);
            if (view.One is null) return ProjectEndpoints.Refuse(StatusCodes.Status404NotFound, "No such family", view.Notice ?? "No name holds that word.");
            return Results.Ok(Detail(context, view, advisor, await StandingAsync(advisor, p.Dataset, view.One, ct)));
        })
        .WithName("GetFamily").WithTags("Families").WithSummary("One family, whole")
        .WithDescription("The family that holds \"seed\" (a word or phrase; several joined with \" + \"), with the names that hold \"also\" brought in: its names gathered into the things they were said to be, or a first guess where nothing has been said; what was said of it; the relations kept and offered; and the AI helper's standing answer. A family found from the strings is given; failing that, every name that holds the word. 404, with why in words, when no name holds it or too many do.")
        .Produces<Wire.FamilyDetail>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status404NotFound);

        v1.MapPost("/projects/{project}/family/say", async (string project, Wire.FamilySaying body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, FamilyAdvisor advisor, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
        {
            var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Operator, ct);
            if (refused is not null) return refused;
            if (await Maintaining.RefusalAsync(jobs, runner, ct) is { } maintenance) return maintenance;
            var context = (await projects.GetAsync(p!.Dataset, ct))!;
            var view = await FamilyDesk.ViewAsync(context, store, body.Seed, null, ct);
            if (view.One is null) return ProjectEndpoints.Refuse(StatusCodes.Status404NotFound, "No such family", view.Notice ?? "No family holds that word.");
            var login = ((Caller)http.Items[typeof(Caller)]!).Login!;
            var told = body.NewRelation is { } r ? new ToldRelation(r.From, r.Kind, r.To, r.ToLabel, r.When, r.Note) : null;
            var said = await FamilyDesk.SayAsync(context, store, projects, view, await StandingAsync(advisor, p.Dataset, view.One, ct),
                (body.Letters ?? []).Select(l => (l.Name, l.Letter)), body.Left, body.Relations ?? [], told, login, ct);
            HeldLists.TryRemove(p!.Dataset, out _);
            return Results.Ok(new Wire.FamilyKept(view.SeedWhole, said));
        })
        .WithName("SayOfFamily").WithTags("Families").WithSummary("Say which of a family's names are one thing")
        .WithDescription("Kept in the project's rules, in place of what was said of the family before: the names given the same letter are one thing written several ways; a name with no letter stands apart; or, with \"left\", the family is looked at and nothing said of it. The relations named by their keys are kept with it, and one more may be told. An override that said what one of the family's names is, is retired: the family says it now. Needs an operator. Refused with 503 while the back end is in maintenance.")
        .Produces<Wire.FamilyKept>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        // what a kept family would do to the store, and doing it: until 2026-12-15 only a terminal command carried a family out, so that
        // a person who pressed Keep saw no figure move (a usability run, and the owner: "how does the user decide?")
        v1.MapGet("/projects/{project}/family/plan", async (string project, string? seed, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, CancellationToken ct) =>
        {
            var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Reviewer, ct);
            if (refused is not null) return refused;
            if (string.IsNullOrWhiteSpace(seed)) return ProjectEndpoints.Refuse(StatusCodes.Status400BadRequest, "No family named", "Give \"seed\": a word or phrase of the family.");
            var context = (await projects.GetAsync(p!.Dataset, ct))!;
            var view = await FamilyDesk.ViewAsync(context, store, seed, null, ct);
            if (view.One is null) return ProjectEndpoints.Refuse(StatusCodes.Status404NotFound, "No such family", view.Notice ?? "No name holds that word.");
            return Results.Ok(PlanOf(view.One.Key, view.SaidOfOne, (await PlansAsync(context, store, view, ct)).Plans));
        })
        .WithName("GetFamilyPlan").WithTags("Families").WithSummary("What carrying a kept family out would do")
        .WithDescription("For each thing kept of the family: the entity its names would stand on and why; the entities holding only its names, to be merged into that one; the strings to move off entities that hold other names too; the waiting strings to decide; or why it is held (none of its names is decided yet: the desk decides the first). Reads only. \"kept\" is false, with no things, when nothing has been kept of the family.")
        .Produces<Wire.FamilyPlan>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status404NotFound);

        // the kept things that wait for the desk, as a way in (Fable's list for Opus, 2026-12-15: 19 in pmc-2026, found only by a dry
        // run of the terminal command): one desk decision on any of their names lets the family's page carry the rest
        v1.MapGet("/projects/{project}/families/held", async (string project, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, CancellationToken ct) =>
        {
            var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Reviewer, ct);
            if (refused is not null) return refused;
            var context = (await projects.GetAsync(p!.Dataset, ct))!;
            if (!context.Manifest.Families.Any(f => !f.Left)) return Results.Ok(new Wire.FamiliesHeld([]));
            if (HeldLists.TryGetValue(p.Dataset, out var kept) && DateTimeOffset.UtcNow - kept.At < TimeSpan.FromMinutes(10))
            {
                var still = true;
                foreach (var offered in kept.Held.Things.SelectMany(t => t.First))
                    if (await store.DecisionForAsync(offered.Id, ct) is not { Method: DecisionMethod.Queued or DecisionMethod.Minted }) { still = false; break; }
                if (still) return Results.Ok(kept.Held);
            }
            var reconciler = new Reconciler(store, context.Scheme, [], context.Manifest.ToOptions());
            var applier = new FamilyApply(store, reconciler, new ReviewService(store, context.Scheme, reconciler), new CurationService(store, context.Scheme, reconciler));
            var plans = await applier.PlanAsync(p.Dataset, context.Manifest, ct);
            var made = new Wire.FamiliesHeld([.. plans.Where(pl => pl.Target is null && pl.Waiting.Count > 0)
                .Select(pl => new Wire.HeldThing(pl.Family, pl.Thing.Name, pl.Thing.Names.Count, pl.Waiting.Count, pl.Waiting.Sum(w => w.Records),
                    [.. pl.Waiting.Where(w => w.Method is DecisionMethod.Queued or DecisionMethod.Minted).OrderByDescending(w => w.Records).Take(5).Select(w => new Wire.HeldString(w.String.Id, w.String.Raw, w.String.Context, w.Records))]))
                .OrderByDescending(h => h.WaitingRecords)]);
            HeldLists[p.Dataset] = (DateTimeOffset.UtcNow, made);
            return Results.Ok(made);
        })
        .WithName("GetFamiliesHeld").WithTags("Families").WithSummary("The kept things that wait for the desk")
        .WithDescription("The things a person kept of the families none of whose names is decided yet: carrying the family out can do nothing for them until the desk decides one, after which the rest can follow. Each with its waiting strings of most records that are at the desk (queued, or kept as the project's own), to open there. Those of most waiting records first. Reads only.")
        .Produces<Wire.FamiliesHeld>().ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status404NotFound);

        v1.MapPost("/projects/{project}/family/carry-out", async (string project, Wire.FamilyCarry body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
        {
            var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Operator, ct);
            if (refused is not null) return refused;
            if (await Maintaining.RefusalAsync(jobs, runner, ct) is { } maintenance) return maintenance;
            var context = (await projects.GetAsync(p!.Dataset, ct))!;
            var view = await FamilyDesk.ViewAsync(context, store, body.Seed, null, ct);
            if (view.One is null) return ProjectEndpoints.Refuse(StatusCodes.Status404NotFound, "No such family", view.Notice ?? "No family holds that word.");
            var (applier, plans) = await PlansAsync(context, store, view, ct);
            if (plans.Count == 0) return ProjectEndpoints.Refuse(StatusCodes.Status409Conflict, "Nothing is kept of this family", "Say which of its names are one thing, and keep that, before carrying it out.");
            var done = await applier.ApplyAsync(p.Dataset, context.Manifest, plans, ct);
            MostRecords.Forget(p.Dataset); FamilyWorth.Forget(p.Dataset); HeldLists.TryRemove(p.Dataset, out _);
            var said = done.Decided + done.Moved + done.Merged == 0 ? "Nothing needed doing: its names already stand together."
                : $"Carried out: {done.Decided} waiting name{(done.Decided == 1 ? "" : "s")} decided, {done.Moved} moved onto the thing's entity, {done.Merged} entit{(done.Merged == 1 ? "y" : "ies")} merged.";
            return Results.Ok(new Wire.FamilyCarried(view.SeedWhole, done.Decided, done.Moved, done.Merged, said));
        })
        .WithName("CarryOutFamily").WithTags("Families").WithSummary("Carry a kept family out")
        .WithDescription("Does what the family's plan says, for the things kept of it: an entity holding nothing but a thing's names is merged into the thing's entity; from an entity that holds other names too only the thing's strings move; waiting strings follow. A thing none of whose names is decided is left for the desk, and a name a house rule decides record by record is left to the rule. Things kept as different that stand on one entity are NOT parted here. Each change is recorded as the person's who kept the family. 409 when nothing is kept of it.")
        .Produces<Wire.FamilyCarried>().ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status409Conflict).ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        v1.MapPost("/projects/{project}/family/ask", async (string project, Wire.HelperRequest body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, FamilyAdvisor advisor, CancellationToken ct) =>
        {
            var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Operator, ct);
            if (refused is not null) return refused;
            var context = (await projects.GetAsync(p!.Dataset, ct))!;
            var view = await FamilyDesk.ViewAsync(context, store, body.Seed, null, ct);
            if (view.One is null) return ProjectEndpoints.Refuse(StatusCodes.Status404NotFound, "No such family", view.Notice ?? "No family holds that word.");
            if (!advisor.HasKey) return ProjectEndpoints.Refuse(StatusCodes.Status409Conflict, "The helper has no key", "The AI helper has no key: put ANTHROPIC_API_KEY=... in the back end's deploy/api/.env (see the .env.example beside it) and start the back end again.");
            // check: the model that did not give the standing answer is asked to check it, so that one checks the other
            var standing = body.Check ? await StandingAsync(advisor, p.Dataset, view.One, ct) : null;
            var started = advisor.Start(p.Dataset, view.One, view.Places, context.Project.Description, context.Manifest.FieldName, standing is not null ? advisor.Other(standing.Model) : body.With, standing, body.RenamedIsOne);
            return Results.Accepted(value: new Wire.HelperState(true, view.SeedWhole, started));
        })
        .WithName("AskHelperAboutFamily").WithTags("Families").WithSummary("Ask the AI helper about a family")
        .WithDescription("THIS SPENDS MONEY on the back end's own key: the family's names, their fields, record counts and places of publication are sent to a model, which answers from its general knowledge in a minute or two. Answered 202 at once; ask \"family/asking\" until it is no longer asking, then read the family again. With \"check\", the model that did not give the standing answer is given that answer to check. The helper proposes and keeps nothing. A family already being asked about is not asked twice. Needs an operator.")
        .Produces<Wire.HelperState>(StatusCodes.Status202Accepted).ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status409Conflict);

        v1.MapGet("/projects/{project}/family/asking", async (string project, string? family, HttpContext http, Access access, IAlignmentStore store, FamilyAdvisor advisor, CancellationToken ct) =>
        {
            var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Reviewer, ct);
            if (refused is not null) return refused;
            return Results.Ok(new Wire.HelperState(advisor.AskingSince(p!.Dataset, family ?? "") is not null, family ?? "", false));
        })
        .WithName("IsHelperAsking").WithTags("Families").WithSummary("Whether the helper is still being asked about a family")
        .WithDescription("\"family\" is the family's key. Cheap: nothing is read. For a page that waits for the answer.")
        .Produces<Wire.HelperState>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status404NotFound);

        v1.MapGet("/projects/{project}/family/prompt", async (string project, string? seed, bool? check, bool? renamedIsOne, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, FamilyAdvisor advisor, CancellationToken ct) =>
        {
            var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Operator, ct);
            if (refused is not null) return refused;
            var context = (await projects.GetAsync(p!.Dataset, ct))!;
            var view = await FamilyDesk.ViewAsync(context, store, seed, null, ct);
            if (view.One is null) return ProjectEndpoints.Refuse(StatusCodes.Status404NotFound, "No such family", view.Notice ?? "No family holds that word.");
            var standing = check == true ? await StandingAsync(advisor, p.Dataset, view.One, ct) : null;
            return Results.Ok(new Wire.HelperPrompt(view.One.Key, view.One.Names.Count, view.One.Records, FamilyAdvisor.Instructions,
                advisor.Compose(view.One, view.Places, context.Project.Description, context.Manifest.FieldName, standing, renamedIsOne ?? true), FamilyAdvisor.SchemaJson(), standing?.Model));
        })
        .WithName("GetHelperPrompt").WithTags("Families").WithSummary("The message the helper would be sent about a family")
        .WithDescription("The very text, with the instructions and the shape of the answer: for an agent to be given in place of the paid call. With \"check\", the standing answer follows, as the checking model is sent it. Reads only; nothing is sent anywhere. Needs an operator.")
        .Produces<Wire.HelperPrompt>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound);
    }
}
