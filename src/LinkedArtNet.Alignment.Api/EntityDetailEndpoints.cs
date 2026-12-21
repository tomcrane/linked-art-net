using System.Text.Json;
using LinkedArtNet.Alignment.Authorities;
using LinkedArtNet.Alignment.Jobs;
using LinkedArtNet.Alignment.Reconciliation;
using LinkedArtNet.Alignment.Store;
using Wire = LinkedArtNet.Alignment.Client;

namespace LinkedArtNet.Alignment.Api;

/// <summary>Whether the back end is in maintenance: an authority file is loading.</summary>
public static class Maintaining
{
    /// <summary>What is loading, since when, and the job doing it; null when nothing is.</summary>
    public static async Task<Wire.Maintenance?> NowAsync(IJobStore jobs, JobRunner runner, CancellationToken ct)
    {
        // in maintenance while an authority file loads: the load runs alone, and what is asked for meanwhile waits for it
        if ((await jobs.ListAsync(null, true, JobState.Running, null, 50, ct)).FirstOrDefault(j => runner.NatureOf(j.Kind) == JobNature.Loads) is not { } load) return null;
        using var arguments = JsonDocument.Parse(load.ArgumentsJson);
        return new(runner.Operation(load.Kind)!.Doing(arguments.RootElement), load.StartedAt ?? load.AskedAt, load.Id);
    }

    /// <summary>
    /// What to answer a change made by hand while a file loads, or null when there is no load: a match made beside a load reads
    /// half a file, so nothing is changed by hand until it has ended (the owner, 2026-12-08: "while authority loads are happening
    /// the site/api are effectively in a maintenance mode").
    /// </summary>
    public static async Task<IResult?> RefusalAsync(IJobStore jobs, JobRunner runner, CancellationToken ct) =>
        await NowAsync(jobs, runner, ct) is { } m
            ? Results.Problem(detail: $"The back end is in maintenance ({m.What}, since {m.Since:yyyy-MM-dd HH:mm} UTC). Nothing is changed by hand until it has ended; what is here can be read meanwhile.", statusCode: StatusCodes.Status503ServiceUnavailable, title: "In maintenance")
            : null;
}

/// <summary>
/// ONE ENTITY (the API split, piece 3, 2026-12-11): everything known of it in one answer, a search of the authority files for
/// a record to add to it, and what a person may do to it. What the workbench's entity page shows and does.
/// </summary>
public static class EntityDetailEndpoints
{
    private static Wire.EntityRef Ref(Entity e) => new(e.Id, e.Label, EntityEndpoints.Word(e.Class), EntityEndpoints.Word(e.Status));

    private static Wire.PulledRecord Of(Pulled p) => new(p.At, p.Label, p.Description, p.Aliases, [.. p.Facts.Select(f => new Wire.SourceFact(f.Key, f.Value, f.Url))], p.Extract, p.ExtractFrom, p.ExtractUrl,
        p.Picture is { } pic ? new(pic.FileName, pic.FilePage, pic.ThumbUrl, pic.Attribution) : null, p.Lat, p.Long, p.SelfEcho, p.Note, p.HasAnything);

    /// <summary>Something else a waiting string's record says, to tell by: its publisher, place or keywords, whichever is not the string's own field.</summary>
    private static string? Also(Waiting w)
    {
        if (w.Example?.RecordJson is not { } json) return null;
        try
        {
            using var doc = JsonDocument.Parse(json);
            foreach (var field in new[] { "publisher", "place", "keywords" })
                if (field != w.String.Context.Split(':')[0] && doc.RootElement.TryGetProperty(field, out var value))
                    return field + ": " + (value.ValueKind == JsonValueKind.Array ? string.Join(" · ", value.EnumerateArray().Select(x => x.ToString()).Take(2)) : value.ToString());
        }
        catch (JsonException) { }
        return null;
    }

    private static async Task<Wire.EntityDetail?> DetailAsync(ProjectContext project, IAlignmentStore store, string id, CancellationToken ct)
    {
        var dataset = project.Project.Dataset;
        if (await project.Curation.EntityAsync(dataset, id, ct) is not { } view) return null;
        var e = view.Entity;
        var manifest = project.Manifest;
        Wire.StringRef Brief(SourceString s) => new(s.Id, s.Raw, s.Context, manifest.FieldName(s.Context));

        // the identifiers in their sets: those that cite one another together, each saying what its record is
        var sets = new List<Wire.IdentifierSet>();
        foreach (var set in IdentifierSets.Of([.. e.Equivalents.Select(q => q.Uri)], view.Records))
        {
            var members = set.Select(u => e.Equivalents.First(q => q.Uri == u)).ToList();
            var about = members.Select(q => view.Records.GetValueOrDefault(q.Uri)).Where(r => r is not null).OrderByDescending(r => r!.Source == "wikidata").Select(RecordSummary.Says).FirstOrDefault(x => x is not null);
            sets.Add(new(about, [.. members.Select(q =>
            {
                view.Records.TryGetValue(q.Uri, out var record);
                var says = RecordSummary.Says(record);
                var dates = record?.Lifespan?.Display;
                var giver = record is null ? IdentifierSets.CitedBy(q.Uri, view.Records.Values) : null;
                return new Wire.HeldIdentifier(q.Source, q.Uri, q.Method, q.Confidence, record is not null, record?.Label, says, dates is not null && says is not null && says.Contains(dates) ? null : dates,
                    giver is null ? null : new(giver.Source, giver.Uri, RecordSummary.Says(giver)), SourcePull.CanPull(q.Uri));
            })]));
        }

        // the records behind the strings, the most frequent strings first, a record shown once, eight at most
        var inRecords = new List<Wire.StringRecords>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var s in view.Strings.OrderByDescending(x => x.String.Occurrences).Take(12))
        {
            // not a record decided for itself onto another entity: one spelling may be two people, and each one's page showed the
            // other's records (the owner, 2026-12-13, at the two Sarah Browns: the curator's page listed the journal of stained glass)
            var elsewhere = (await store.RecordDecisionsForStringAsync(s.String.Id, ct)).Where(d => d.EntityId != e.Id).Select(d => d.RecordId).ToHashSet(StringComparer.Ordinal);
            var examples = elsewhere.Count == 0 ? await project.Desk.ExamplesForAsync(s.String.Id, ct)
                : [.. (await store.ExamplesForAsync(s.String.Id, 3 + elsewhere.Count, ct)).Where(x => !elsewhere.Contains(x.RecordId)).Take(3)];
            var own = examples.Where(x => seen.Add(x.RecordId)).ToList();
            if (own.Count > 0)
                inRecords.Add(new(s.String.Id, s.String.Raw, s.String.Context, manifest.FieldName(s.String.Context),
                    [.. own.Select(x => new Wire.RecordSeen(x.RecordId, x.Title, x.Date, x.Field, [.. x.NamingFields().Select(f => new Wire.NamedValues(f.Name, f.Values))]))]));
            if (seen.Count >= 8) break;
        }

        // and the records decided one by one onto this entity, under the string they are of
        foreach (var g in (await store.RecordDecisionsForEntityAsync(e.Id, ct)).Where(r => r.StringId is not null).GroupBy(r => r.StringId!.Value).Take(4))
        {
            var ids = g.Select(r => r.RecordId).ToHashSet(StringComparer.Ordinal);
            var theirs = (await store.ExamplesForAsync(g.Key, 40, ct)).Where(x => ids.Contains(x.RecordId) && seen.Add(x.RecordId)).Take(3).ToList();
            if (theirs.Count > 0 && g.First() is { Raw: { } raw })
                inRecords.Add(new(g.Key, raw, theirs[0].Field, manifest.FieldName(theirs[0].Field),
                    [.. theirs.Select(x => new Wire.RecordSeen(x.RecordId, x.Title, x.Date, x.Field, [.. x.NamingFields().Select(f => new Wire.NamedValues(f.Name, f.Values))]))]));
        }

        var waiting = await project.Desk.WaitingForAsync(dataset, e, ct);
        var ownWaiting = view.Strings.Where(s => s.Decision.Method == DecisionMethod.Queued && waiting.All(w => w.String.Id != s.String.Id)).ToList();
        var toDecide = e.MergedInto is null && e.Status != EntityStatus.Provisional ? await project.Desk.WaitingUnderAsync(e, ct) : [];

        IReadOnlyList<ConnectedBody> connected;
        try { connected = await FamilyRelations.ForEntityAsync(store, dataset, manifest, e, view.Strings.Select(s => s.String), ct); }
        catch (Exception x) when (x is not OperationCanceledException) { connected = []; }   // a relation is never what stops an entity's answer

        // where it is, from the first of its records that places it; a gazetteer's own coordinates before another's
        Placed? at = null;
        foreach (var q in e.Equivalents.OrderBy(q => q.Source == "tgn" ? 0 : 1))
            if (await Coordinates.ResolveAsync(store, view.Records.GetValueOrDefault(q.Uri)) is { } placed && (at is null || !placed.Approximate)) { at = placed; if (!placed.Approximate) break; }

        var history = view.Notes.Select(n => new Wire.HistoryEntry(n.CreatedAt, n.Author ?? "", n.Text, null))
            .Concat(view.Strings.Where(s => s.Decision.Reviewer is not null).Select(s => new Wire.HistoryEntry(s.Decision.DecidedAt, s.Decision.Reviewer!, $"\"{s.String.Raw}\" ({s.String.Context}) decided here, {s.Decision.Method}", s.String.Id)))
            .OrderByDescending(h => h.At).ToList();

        // the roles its names end with, where the output writes the role as a maker or as a subject: which, and by which layer
        var died = e.Lifespan?.EndLatest?.Year;
        var rolesWritten = view.Strings.Select(s => (Role: Output.RecordOutput.RoleIn(s.String.Raw), s.String.Occurrences)).Where(x => x.Role is not null)
            .GroupBy(x => x.Role!, StringComparer.OrdinalIgnoreCase)
            .Select(g => (Role: g.Key.ToLowerInvariant(), Records: g.Sum(x => x.Occurrences), Profile: manifest.Output.Values.FirstOrDefault(o => o.RoleOf(g.Key) is { Activity: "Creation" or "Other" })))
            .Where(x => x.Profile is not null)
            .Select(x => { var role = x.Profile!.RoleOf(x.Role)!; return new Wire.RoleWritten(x.Role, x.Records, role.Activity == "Other" ? "subject" : "maker", role is { Activity: "Creation", AboutIfDiedBefore: true }, died,
                x.Profile.SaidOf(e.Id, x.Role) switch { "Other" => "subject", "Creation" => "maker", _ => null }); })
            .OrderByDescending(r => r.Records).ToList();
        return new Wire.EntityDetail(e.Id, e.Label, EntityEndpoints.Word(e.Class), EntityEndpoints.Word(e.Status), [.. e.Labels.Where(l => l != e.Label)], e.SetAsideLabels, e.Lifespan?.Display,
            e.Nationalities, e.Roles, e.CreatedAt, e.RunId, e.MergedInto, view.IsCompound, e.Status == EntityStatus.Provisional && e.Equivalents.Count == 0,
            sets,
            [.. view.Strings.Select(s => new Wire.EntityString(s.String.Id, s.String.Raw, s.String.Context, manifest.FieldName(s.String.Context), manifest.FieldAbout(s.String.Context), s.String.Occurrences, s.Decision.Method, s.Decision.Reviewer, s.Decision.DecidedAt))],
            [.. view.Parts.Select(p => new Wire.HeadingPart(p.Part.Id, p.Part.Raw, p.Part.Context, p.Decision?.Method, p.Entity is null ? null : Ref(p.Entity)))],
            [.. (await store.RecordDecisionsForEntityAsync(e.Id, ct)).Select(r => new Wire.RecordDecided(r.StringId, r.Raw, r.Field, r.RecordId))],
            inRecords,
            [.. waiting.Select(w => Brief(w.String))],
            [.. ownWaiting.Select(w => Brief(w.String))],
            [.. toDecide.Select(w => new Wire.WaitingString(w.String.Id, w.String.Raw, w.String.Context, manifest.FieldName(w.String.Context), w.Records, w.Example?.Title, w.Example?.Date, Also(w), w.Qualifier, w.Rank, w.Candidates, w.First))],
            [.. connected.Select(c => new Wire.Connection(c.Says, c.Other is null ? null : Ref(c.Other), c.OtherLabel, c.Relation.When, c.Relation.Note, c.Relation.Checked, c.Relation.Source, c.Family))],
            [.. (await CheckLists.ForAsync(project, e.Id, ct)).Select(h => new Wire.OnCheck(h.Check, h.Title, h.Says, h.Entities))],
            (await project.Desk.ReportedEntitiesAsync(dataset, ct)).Where(r => r.Entity.Id == e.Id).Select(r => r.Report).FirstOrDefault(),
            at is null ? null : new(at.Lat, at.Long, at.Near, at.Approximate),
            [.. e.Equivalents.Where(q => SourcePull.CanPull(q.Uri)).Select(q => new Wire.SourceRecord(q.Source, q.Uri, SourcePull.Read(view.Records.GetValueOrDefault(q.Uri)) is { } pulled ? Of(pulled) : null))],
            history) { RolesWritten = rolesWritten };
    }

    /// <summary>Does one thing to an entity for a person, and says what was done; what the library refuses is answered in its own words.</summary>
    internal static async Task<IResult> ActAsync(HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, string project, string? id,
        Func<ProjectContext, string, string, Task<Wire.Done>> act, CancellationToken ct)
    {
        var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Reviewer, ct);
        if (refused is not null) return refused;
        if (await Maintaining.RefusalAsync(jobs, runner, ct) is { } maintenance) return maintenance;
        if (string.IsNullOrWhiteSpace(id)) return ProjectEndpoints.Refuse(StatusCodes.Status400BadRequest, "No entity named", "Give \"id\": the entity's identifier.");
        var context = (await projects.GetAsync(p!.Dataset, ct))!;
        var login = ((Caller)http.Items[typeof(Caller)]!).Login!;
        try { return Results.Ok(await act(context, id, login)); }
        catch (IdentifierInUseException held)
        {
            return Results.Problem(detail: held.Message, statusCode: StatusCodes.Status409Conflict, title: "Held by another entity", extensions: new Dictionary<string, object?> { ["holder"] = held.Holder.Id });
        }
        catch (KeyNotFoundException none) { return ProjectEndpoints.Refuse(StatusCodes.Status404NotFound, "Not found", none.Message); }
        catch (Exception wrong) when (wrong is InvalidOperationException or ArgumentException) { return ProjectEndpoints.Refuse(StatusCodes.Status409Conflict, "Not done", wrong.Message); }
    }

    internal static RouteHandlerBuilder Described(this RouteHandlerBuilder route, string name, string summary, string description) =>
        route.WithName(name).WithTags("Entities").WithSummary(summary).WithDescription(description + " Refused with 503 while the back end is in maintenance.")
            .Produces<Wire.Done>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict).ProducesProblem(StatusCodes.Status503ServiceUnavailable);

    public static void Map(RouteGroupBuilder v1)
    {
        v1.MapGet("/projects/{project}/entity", async (string project, string? id, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, CancellationToken ct) =>
        {
            var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Reviewer, ct);
            if (refused is not null) return refused;
            if (string.IsNullOrWhiteSpace(id)) return ProjectEndpoints.Refuse(StatusCodes.Status400BadRequest, "No entity named", "Give \"id\": the entity's identifier.");
            return await DetailAsync((await projects.GetAsync(p!.Dataset, ct))!, store, id, ct) is { } detail
                ? Results.Ok(detail)
                : ProjectEndpoints.Refuse(StatusCodes.Status404NotFound, "No such entity", $"The project has no entity \"{id}\".");
        })
        .WithName("GetEntity").WithTags("Entities").WithSummary("An entity, with everything known of it")
        .WithDescription("The entity named by \"id\": what it stands for (its strings and the records they were seen in), what it is aligned to (its identifiers, in sets), what waits at the desk under its name, the checks it is on, what its sources said when last pulled, and what people have done to it. Nothing is fetched from outside to answer.")
        .Produces<Wire.EntityDetail>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status404NotFound);

        v1.MapGet("/projects/{project}/entity/pulled", async (string project, string? id, HttpContext http, Access access, IAlignmentStore store, CancellationToken ct) =>
        {
            var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Reviewer, ct);
            if (refused is not null) return refused;
            if (string.IsNullOrWhiteSpace(id) || await store.ResolveEntityAsync(id, ct) is not { } e || e.Dataset != p!.Dataset)
                return ProjectEndpoints.Refuse(StatusCodes.Status404NotFound, "No such entity", $"The project has no entity \"{id}\".");
            var pulled = await new EntityPull(store).ForAsync(e, ct);
            static Wire.PulledValue V(PulledValue v) => new(v.Label, v.Uri, v.EntityId, v.EntityLabel);
            return Results.Ok(new Wire.EntityPulled([.. pulled.From.Select(V)], [.. pulled.Facts.Select(f => new Wire.PulledFact(f.Kind, f.Says, [.. f.Values.Select(V)]))],
                pulled.Latitude, pulled.Longitude, pulled.PlaceKind, pulled.Within is { } w ? V(w) : null, pulled.Credit));
        })
        .WithName("GetEntityPulled").WithTags("Entities").WithSummary("What an entity's identifiers link to")
        .WithDescription("More about the entity named by \"id\", from what its identifiers link to at one step: the statements a Wikidata record holds of it (occupation, where born and died, who it worked for, what it is part of, and so on: the kinds whose value is another item), found through any identifier the entity holds; each value given as the project's own entity where the project has one. For a place: its latitude and longitude, kind and broader place, from its gazetteer record. Read from the store alone: nothing is asked of an outside service and nothing is written. A check as much as a view: a wrong identifier shows in what it brings.")
        .Produces<Wire.EntityPulled>().ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status404NotFound);

        v1.MapGet("/projects/{project}/authority-search", async (string project, string? q, int? limit, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, CancellationToken ct) =>
        {
            var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Reviewer, ct);
            if (refused is not null) return refused;
            if (string.IsNullOrWhiteSpace(q)) return ProjectEndpoints.Refuse(StatusCodes.Status400BadRequest, "Nothing to search for", "Give \"q\": a name.");
            var found = await (await projects.GetAsync(p!.Dataset, ct))!.Desk.SearchIndexesAsync(q.Trim(), null, Math.Clamp(limit ?? 12, 1, 50), ct);
            return Results.Ok(found.Select(r => new Wire.AuthorityFound(r.Uri, r.Source, r.Label, r.Type, r.Lifespan?.Display)).ToList());
        })
        .WithName("SearchAuthorities").WithTags("Entities").WithSummary("Search the authority files by name")
        .WithDescription("Records of the authority files loaded in the back end whose names match \"q\", as the matcher itself looks a name up: for finding a record to add to an entity as an identifier. \"limit\" is 12 unless said, 50 at most.")
        .Produces<List<Wire.AuthorityFound>>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status404NotFound);

        // ---- what a person may do to it ---------------------------------------------------------------------------------
        var entity = v1.MapGroup("/projects/{project}/entity");

        entity.MapPost("/label", (string project, Wire.LabelChange body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, body.Id, async (p, id, who) => { await p.Curation.SetLabelAsync(p.Project.Dataset, id, body.Label, who, ct); return new(id, "Label saved."); }, ct))
        .Described("SetEntityLabel", "Give an entity a new label", "The present label is kept as another name.");

        entity.MapPost("/class", (string project, Wire.ClassChange body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, body.Id, async (p, id, who) =>
            {
                if (!EntityEndpoints.Read<EntityClass>(body.Class, out var cls) || cls is null) throw new ArgumentException($"A class is one of: {string.Join(", ", Wire.EntityClasses.All)}.");
                var e = await p.Curation.SetClassAsync(p.Project.Dataset, id, cls.Value, who, ct);
                return new(id, $"Class: {EntityEndpoints.Word(e.Class)}.");
            }, ct))
        .Described("SetEntityClass", "Say what kind of thing an entity is", "The change is noted on the entity. Its identifier keeps its path.");

        entity.MapPost("/role-as", (string project, Wire.RoleAs body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, body.Id, async (p, id, who) =>
            {
                var activity = body.As switch { null or "" => null, "maker" => "Creation", "subject" => "Other", _ => throw new ArgumentException("\"as\" is \"maker\", \"subject\", or nothing to take the word back.") };
                await p.Curation.SetRoleWrittenAsync(p.Project.Dataset, id, body.Role, activity, ct);
                return new(id, activity switch
                {
                    null => $"As {body.Role}: the output profile decides again.",
                    "Creation" => $"As {body.Role}: written as a maker of the works that name it so, whatever the profile's rule says. The next writing of the output shows it.",
                    _ => $"As {body.Role}: written as what those works are about, not as their maker. The next writing of the output shows it.",
                });
            }, ct))
        .Described("SetEntityRoleWritten", "Say how an entity named in a role is written", "For one entity and one role its names carry in the records (\"artist\"): \"as\": \"maker\" (it made the works that name it so), \"subject\" (those works are about it), or nothing, to take the word back. It is over the output profile's table of roles and its rule (one who died before a work was published is its subject), for this entity alone; kept in the project's rules and used at the next writing of the output.");

        entity.MapPost("/name-aside", (string project, Wire.NameAside body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, body.Id, async (p, id, who) =>
            {
                var n = await p.Curation.SetNameAsideAsync(p.Project.Dataset, id, body.Name, body.Aside, who, ct);
                return new(id, body.Aside ? $"\"{body.Name}\" set aside." + (n == 0 ? "" : $" {n} string(s) that a rule had matched here by it are reopened for the next reconcile.") : $"\"{body.Name}\" restored.");
            }, ct))
        .Described("SetEntityNameAside", "Set one of an entity's names aside, or restore it", "A name set aside is kept and shown, no string is matched to the entity on it, and a pull from the source does not bring it back. Strings a rule had matched by it are reopened.");

        entity.MapPost("/identifiers", (string project, Wire.IdentifierToAdd body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, body.Id, async (p, id, who) => { await p.Curation.AddEquivalentAsync(p.Project.Dataset, id, body.Uri, who, ct); return new(id, "Identifier added."); }, ct))
        .Described("AddEntityIdentifier", "Add an identifier to an entity", "The address of a record of an authority file the entity is the same as. Refused with 409 when another entity of the project already holds it: the answer names that entity in \"holder\", to merge into rather than make a twin.");

        entity.MapPost("/identifiers/remove", (string project, Wire.IdentifiersToRemove body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, body.Id, async (p, id, who) =>
            {
                var removed = 0;
                foreach (var uri in (body.Uris ?? []).Distinct(StringComparer.Ordinal)) { await p.Curation.RemoveEquivalentAsync(p.Project.Dataset, id, uri, who, ct); removed++; }
                return new(id, removed == 1 ? "Identifier removed." : $"{removed} identifiers removed.");
            }, ct))
        .Described("RemoveEntityIdentifiers", "Remove identifiers from an entity", "One or several as one act (a wrong record goes with the identifiers it gave). Each removal is noted.");

        entity.MapPost("/confirm", (string project, Wire.Confirmation body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, body.Id, async (p, id, who) => { await p.Curation.ConfirmAsync(p.Project.Dataset, id, who, body.Note, ct); return new(id, "Confirmed."); }, ct))
        .Described("ConfirmEntity", "Confirm an entity", "A person vouches for the entity as it stands: as a local authority if it has no identifiers, or with the identifiers it has.");

        entity.MapPost("/notes", (string project, Wire.NoteToAdd body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, body.Id, async (p, id, who) =>
            {
                if (!string.IsNullOrWhiteSpace(body.Text)) await p.Curation.NoteAsync(p.Project.Dataset, id, who, body.Text.Trim());
                return new(id, "Note added.");
            }, ct))
        .Described("AddEntityNote", "Leave a note on an entity", "Kept in its history with the person's name.");

        entity.MapPost("/reopen", (string project, Wire.StringsOfEntity body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, body.Id, async (p, id, who) =>
            {
                var n = await p.Curation.ReopenAsync(p.Project.Dataset, [.. body.Strings ?? []], who, id, ct, decideAfresh: true);
                return new(id, n == 0 ? "Nothing was ticked." : $"{n} string{(n == 1 ? "" : "s")} taken off this entity and decided again without it: what the rules could not settle is at the desk.");
            }, ct))
        .Described("ReopenEntityStrings", "Take strings off an entity", "The strings named are taken off the entity and decided again by the rules without it; what the rules cannot settle waits for a person.");

        entity.MapPost("/same-as", (string project, Wire.StringsOfEntity body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, body.Id, async (p, id, who) =>
            {
                var done = 0; var failed = new List<string>();
                foreach (var sid in (body.Strings ?? []).Distinct())
                    try { await p.Desk.SameAsAsync(p.Project.Dataset, sid, id, who, "decided from the entity's page, with others of its name", ct); done++; }
                    catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException or ArgumentException) { failed.Add(e.Message); }
                if (done == 0 && failed.Count == 0) return new(id, "Tick the strings that are this entity first.");
                return new(id, $"{done} string{(done == 1 ? "" : "s")} decided as this entity.{(failed.Count > 0 ? " Not decided: " + string.Join("; ", failed) : "")} Each one's card can undo it.");
            }, ct))
        .Described("DecideStringsAsEntity", "Decide waiting strings as an entity", "Each string named is decided to be this entity, as a person's decision. A string that cannot be is left, and the answer says why.");

        entity.MapPost("/merge", (string project, Wire.MergeInto body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, body.Id, async (p, id, who) =>
            {
                EntityClass? cls = null;
                if (!string.IsNullOrWhiteSpace(body.Class) && (!EntityEndpoints.Read(body.Class, out cls) || cls is null)) throw new ArgumentException($"A class is one of: {string.Join(", ", Wire.EntityClasses.All)}.");
                var survivor = await p.Curation.MergeAsync(p.Project.Dataset, id, body.Into, who, cls, ct);
                CheckLists.Forget(p.Project.Dataset);
                return new(survivor.Id, "Merged.");
            }, ct))
        .Described("MergeEntity", "Merge an entity into another", "The entity \"id\" is merged into \"into\", which stands for both afterwards: its strings, names and identifiers follow. There is no way back. The answer's \"id\" is the entity that stands.");

        entity.MapPost("/pull", (string project, Wire.PullFrom body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, body.Id, async (p, id, who) =>
            {
                var e = (await p.Curation.EntityAsync(p.Project.Dataset, id, ct))?.Entity ?? throw new KeyNotFoundException($"No entity {id}.");
                var results = body.Uri is null ? await p.Pull.PullAllAsync(e, ct) : [await p.Pull.PullAsync(body.Uri, ct)];
                if (results.Count == 0) return new(id, "Nothing to pull: none of this entity's identifiers is in Wikidata, ULAN, the Library of Congress or LUX.");
                var ok = results.Where(r => r.Error is null).Select(r => r.Source).ToList();
                var failed = results.Where(r => r.Error is not null).Select(r => r.Error!).Distinct().ToList();
                return new(id, (ok.Count == 0 ? "" : $"Pulled from {string.Join(", ", ok)}.") + (failed.Count == 0 ? "" : " " + string.Join(" ", failed)));
            }, ct))
        .Described("PullEntitySources", "Ask an entity's sources what they say now", "THE BACK END CALLS OUT for this: Wikidata (and through it Wikipedia and Commons), ULAN, the Library of Congress and LUX are asked what they say of the entity's identifiers, or of the one named, and the answers are kept on the records. The answer says which answered and which did not.");

        entity.MapPost("/report-dealt", (string project, Wire.EntityNamed body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, body.Id, async (p, id, who) =>
            {
                await p.Curation.NoteAsync(p.Project.Dataset, id, who, ReviewService.EntityReportDealt + ".");
                return new(id, "The report from the desk is marked as dealt with.");
            }, ct))
        .Described("MarkEntityReportDealt", "Say a report on an entity is dealt with", "What a reviewer reported wrong with the entity is no longer shown on it.");
    }
}
