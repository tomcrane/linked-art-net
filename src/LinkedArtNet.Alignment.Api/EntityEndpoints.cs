using LinkedArtNet.Alignment.Reconciliation;
using LinkedArtNet.Alignment.Store;
using Wire = LinkedArtNet.Alignment.Client;

namespace LinkedArtNet.Alignment.Api;

/// <summary>
/// A PROJECT'S ENTITIES AND ITS SEARCH (the API split, piece 3, 2026-12-11): the entities listed and counted, and one
/// question asked of the project's strings, entities and records together. What the workbench's Entities and Search pages
/// show; any other application the same way.
/// </summary>
public static class EntityEndpoints
{
    /// <summary>How many strings a search gives at most; when it gives this many there may be more.</summary>
    public const int StringsAtMost = 40;
    /// <summary>For how many of a search's entities the placement and the count of strings are worked out.</summary>
    public const int CluesFor = 12;

    private const int ListCluesFor = 30;

    internal static string Word<T>(T value) where T : struct, Enum => value.ToString().ToLowerInvariant();

    /// <summary>A status or class as the API writes it, read back; false when it is not one.</summary>
    internal static bool Read<T>(string? word, out T? value) where T : struct, Enum
    {
        value = null;
        if (string.IsNullOrWhiteSpace(word)) return true;
        if (!word.All(char.IsLetter) || !Enum.TryParse<T>(word, true, out var read)) return false;
        value = read;
        return true;
    }

    private static Wire.EntitySummary Of(Entity e, bool compound, string? placement = null, int? strings = null) =>
        new(e.Id, e.Label, Word(e.Class), Word(e.Status), [.. e.Labels.Where(l => l != e.Label)], e.Lifespan?.Display,
            [.. e.Equivalents.Select(q => new Wire.EntityIdentifier(q.Source, q.Uri))], compound, e.MergedInto, placement, strings);

    public static void Map(RouteGroupBuilder v1)
    {
        v1.MapGet("/projects/{project}/entities", async (string project, string? q, string? status, string? @class, string? after, int? limit, bool? clues,
            HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, CancellationToken ct) =>
        {
            var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Reviewer, ct);
            if (refused is not null) return refused;
            if (!Read<EntityStatus>(status, out var wantedStatus)) return ProjectEndpoints.Refuse(StatusCodes.Status400BadRequest, "No such status", $"A status is one of: {string.Join(", ", Wire.EntityStatuses.All)}.");
            if (!Read<EntityClass>(@class, out var wantedClass)) return ProjectEndpoints.Refuse(StatusCodes.Status400BadRequest, "No such class", $"A class is one of: {string.Join(", ", Wire.EntityClasses.All)}.");
            IReadOnlyList<Entity> found; string? next = null;
            var desk = (await projects.GetAsync(p!.Dataset, ct))!.Desk;
            if (!string.IsNullOrWhiteSpace(q))
            {
                // by name: the nearest first, then the filters; not paged
                found = [.. (await desk.SearchEntitiesAsync(p.Dataset, q.Trim(), Math.Clamp(limit ?? 100, 1, 200), ct)).Where(e => (wantedStatus is null || e.Status == wantedStatus) && (wantedClass is null || e.Class == wantedClass))];
            }
            else
            {
                var most = Math.Clamp(limit ?? 50, 1, 200);
                found = await store.BrowseEntitiesAsync(p!.Dataset, wantedStatus, wantedClass, string.IsNullOrEmpty(after) ? null : after, most, ct);
                if (found.Count == most) next = found[^1].Id;
            }
            var compounds = await store.CompositeEntityIdsAsync([.. found.Select(e => e.Id)], ct);
            var items = new List<Wire.EntitySummary>();
            foreach (var (e, i) in found.Select((e, i) => (e, i)))
            {
                (string? Placement, int Strings)? clue = clues == true && i < ListCluesFor ? await desk.ClueAsync(e, ct) : null; // thirty, not twelve: a front end may put its own kind first, and the clue must go with it
                items.Add(Of(e, compounds.Contains(e.Id), clue?.Placement, clue?.Strings));
            }
            return Results.Ok(new Wire.Page<Wire.EntitySummary>(items, next));
        })
        .WithName("ListEntities").WithTags("Entities").WithSummary("A project's entities")
        .WithDescription("The project's entities, by identifier, a page at a time: give a page's \"next\" as \"after\" for the page that follows. \"status\" and \"class\" narrow the list. With \"q\", the entities whose names are nearest to it instead, nearest first, narrowed the same way and not paged. \"limit\" is 50 unless said (100 with \"q\"), 200 at most. With \"clues\", the first thirty also say where a place is and how many strings stand on each.")
        .Produces<Wire.Page<Wire.EntitySummary>>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status404NotFound);

        v1.MapGet("/projects/{project}/entity-counts", async (string project, HttpContext http, Access access, IAlignmentStore store, CancellationToken ct) =>
        {
            var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Reviewer, ct);
            if (refused is not null) return refused;
            return Results.Ok((await store.EntityCountsAsync(p!.Dataset, ct)).Select(c => new Wire.EntityCount(Word(c.Status), Word(c.Class), c.Count)).ToList());
        })
        .WithName("CountEntities").WithTags("Entities").WithSummary("How many entities a project has, by status and class")
        .WithDescription("One figure for each pair of status and class the project has entities of. Add them up for a status, a class, or the whole project. Entities merged into another are counted under the status \"merged\".")
        .Produces<List<Wire.EntityCount>>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status404NotFound);

        v1.MapGet("/projects/{project}/search", async (string project, string? q, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, CancellationToken ct) =>
        {
            var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Reviewer, ct);
            if (refused is not null) return refused;
            q = q?.Trim();
            if (string.IsNullOrEmpty(q) || q.Length < 2) return ProjectEndpoints.Refuse(StatusCodes.Status400BadRequest, "Too short", "Give \"q\": two characters or more.");
            var context = (await projects.GetAsync(p!.Dataset, ct))!;
            var strings = await store.SearchStringsAsync(p.Dataset, q, StringsAtMost, ct);
            // a string's own empty placeholder is not a second thing found: the string is listed, and says it waits (the desk,
            // 2026-11-19: "Matador" found its one string and, as an entity, the placeholder that stands for nothing but that string)
            var entities = (await context.Desk.SearchEntitiesAsync(p.Dataset, q, 20, ct))
                .Where(e => e.MergedInto is null && !(e.Status == EntityStatus.Provisional && e.Equivalents.Count == 0 && strings.Any(h => h.EntityId == e.Id))).ToList();
            var records = await store.SearchRecordsAsync(p.Dataset, q, 15, ct);
            var compounds = await store.CompositeEntityIdsAsync([.. entities.Select(e => e.Id)], ct);
            var found = new List<Wire.EntitySummary>();
            foreach (var (e, i) in entities.Select((e, i) => (e, i)))
            {
                (string? Placement, int Strings)? clue = i < CluesFor ? await context.Desk.ClueAsync(e, ct) : null;
                found.Add(Of(e, compounds.Contains(e.Id), clue?.Placement, clue?.Strings));
            }
            return Results.Ok(new Wire.SearchResults(q,
                [.. strings.Select(h => new Wire.StringFound(h.String.Id, h.String.Raw, h.String.Context, context.Manifest.FieldName(h.String.Context), h.Records, h.Method, h.EntityId))],
                strings.Count >= StringsAtMost,
                found,
                [.. records.Select(r => new Wire.RecordFound(r.System, r.RecordId, r.Title, r.Date, context.Manifest.RecordUrl(r.System, r.RecordId),
                    [.. r.Strings.Select(s => new Wire.RecordString(s.Id, s.Context, context.Manifest.FieldName(s.Context), s.Raw))]))]));
        })
        .WithName("SearchProject").WithTags("Entities").WithSummary("Search a project")
        .WithDescription("One question asked of three things at once, each answered apart: the project's strings as its records write them, its entities by name, and its records by title or number. The authority files are not searched here.")
        .Produces<Wire.SearchResults>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status404NotFound);
    }
}
