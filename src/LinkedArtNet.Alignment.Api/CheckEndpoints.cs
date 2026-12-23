using LinkedArtNet.Alignment.Authorities;
using LinkedArtNet.Alignment.Jobs;
using LinkedArtNet.Alignment.Reconciliation;
using LinkedArtNet.Alignment.Store;
using Wire = LinkedArtNet.Alignment.Client;

namespace LinkedArtNet.Alignment.Api;

/// <summary>
/// THE CHECKS (the API split, piece 3, 2026-12-11): tests run over a project's own entities, each listing what it finds
/// doubtful for a person to decide. How much each holds, each check's list, the screen that decides one place string by
/// string, and what a person does to a row. What the workbench's Checks page shows and does.
/// </summary>
public static class CheckEndpoints
{
    /// <summary>How many strings of the sixth check are given unless more are asked for.</summary>
    private const int CitedAtOnce = 50;

    private static string Letters(string? x) => new string((x ?? "").Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
    private static bool SaysLittle(string? about) => about is null || about.StartsWith("identifiers:", StringComparison.Ordinal);

    // the pairs of the second check are not of one sort (the owner, 2026-11-20: "some of the 'entities that may be one thing' obviously
    // are, and some obviously aren't"): sorted by what the row itself shows
    private static string PartOf(PossibleDuplicate d)
    {
        if (d.AClass != d.BClass) return "different-kinds";
        var (la, lb) = (Letters(d.ALabel), Letters(d.BLabel));
        var oneInOther = la.Length >= 6 && lb.Length >= 6 && (la.Contains(lb, StringComparison.Ordinal) || lb.Contains(la, StringComparison.Ordinal));
        if (d.Linked && (d.SameLabel || oneInOther)) return "probably-one";
        if (d.SameLabel && d.AClass == "Type") return "probably-one";
        if (!d.Linked && d.SameLabel && d.AClass == "Place" && !SaysLittle(d.AAbout) && !SaysLittle(d.BAbout) && d.AAbout != d.BAbout) return "places-apart";
        return "to-look-at";
    }

    private static string PartOf(AwayFinding a) => a.Outweighed ? (a.SamePlace ? "same-record" : "elsewhere") : a.Likely ? "likely" : a.Row.ItemDescription is null ? "unknown" : "look";

    private static string PartOf(ThinPlace p) => p.Offer is null ? "several" : p.Holder is not null ? "held" : p.Doubt ? "doubt" : "one";

    private static Wire.EntityRef Ref(Entity e) => new(e.Id, e.Label, EntityEndpoints.Word(e.Class), EntityEndpoints.Word(e.Status));

    private static Wire.DuplicatePair Of(PossibleDuplicate d) =>
        new(PartOf(d), new(d.AId, d.ALabel, d.AClass.ToLowerInvariant(), d.ARecords, d.AAbout), new(d.BId, d.BLabel, d.BClass.ToLowerInvariant(), d.BRecords, d.BAbout), d.Linked, d.SameLabel);

    private static Wire.AwayPlace Of(AwayFinding f)
    {
        var r = f.Row;
        return new(PartOf(f), r.EntityId, r.EntityLabel ?? r.Label, r.Label, r.Status, r.Strings, f.Strings, f.Reason, r.Item, r.ItemDescription, r.ItemSitelinks,
            r.HomeUri, r.HomeChain, r.HomeItem is not null, r.HomeSitelinks, f.HomeDoubt);
    }

    private static Wire.NotName Of(NotNameEntity n) =>
        new(n.EntityId, n.Label, n.Class.ToLowerInvariant(), [.. n.Strings.Select((s, k) => new Wire.TextOfString(n.StringIds[k], s))], n.Records, n.Queued, CurationService.SuggestedReason(n.Strings));

    /// <summary>How many places at home a row carries; the rest are counted.</summary>
    private const int HomesShown = 30;

    private static Wire.AbroadPlace Of(AbroadPlace p, ProjectManifest manifest) =>
        new(p.EntityId, p.Label, [.. p.Strings.Select(s => new Wire.AbroadString(s.Id, s.Raw, s.Records, CurationService.IsBare(s.Raw)))], p.MatchedUri, p.MatchedLabel, p.MatchedChain,
            [.. p.Homes.Take(HomesShown).Select(h => new Wire.AbroadHome(h.Uri, h.Label, h.Chain, h.Sitelinks, h.HolderId, h.HolderLabel))], p.Homes.Count,
            // each record as the desk card gives a string's records: the same reading of the store, the same link to the record's own page
            [.. p.Records.Select(r => new Wire.AbroadRecord(CurationService.AbroadKey(r.StringId, r.Record.Source, r.Record.RecordId), r.StringId, r.Raw,
                new Wire.CardSourceRecord(r.Record.Source, manifest.SystemName(r.Record.Source), r.Record.RecordId, manifest.RecordUrl(r.Record.Source, r.Record.RecordId), r.Record.Title, r.Record.Date, r.Record.Field,
                    [.. r.Record.NamingFields().Select(f => new Wire.NamedValues(f.Name, f.Values))], null)))], p.Waiting, p.ByRecord);

    /// <summary>What a decision at the check "places matched outside the home country" did, in words.</summary>
    private static Wire.CheckDone Said(AbroadDone done, string id, string label, bool home)
    {
        var n = $"{done.Records} record{(done.Records == 1 ? "" : "s")}";
        var left = done.Left == 0 ? "No record of it waits now: it is off the list." : $"{done.Left} record{(done.Left == 1 ? " waits" : "s wait")} here still.";
        return (done.Whole, home) switch
        {
            (true, false) => new($"\"{label}\" confirmed as the place it is matched to; it is off the list.", Ref(done.Entity), false),
            (true, true) => new(done.Entity.Id != id ? $"\"{label}\": its identifiers of the place abroad removed, and it is merged into \"{done.Entity.Label}\", which is the place at home."
                : $"\"{label}\": its identifiers of the place abroad removed, and the identifier of the place at home given to it.", Ref(done.Entity), false),
            (false, false) => new($"\"{label}\": {n} decided as the place abroad, for {(done.Records == 1 ? "that record" : "those records")} only. {left}", Ref(done.Entity), done.Left > 0),
            (false, true) => new($"\"{label}\": {n} decided as \"{done.Entity.Label}\", the place at home, for {(done.Records == 1 ? "that record" : "those records")} only. {left}", Ref(done.Entity), done.Left > 0),
        };
    }

    /// <summary>How many namesakes a row of the check "authors who had died before the book" carries; the rest are counted.</summary>
    private const int NamesakesShown = 8;
    /// <summary>Of nine rows of that check read on a large catalogue (2026-12-23: 40 rows read, 4 or 5 the wrong person), how many were right.</summary>
    private const int DeadRightInNine = 8;

    private static Wire.DeadPerson Of(DeadPerson p, ProjectManifest manifest) =>
        new(p.EntityId, p.Label, p.Died, p.DiedBy, p.DiedSource,
            [.. p.Records.Select(r => new Wire.DeadRecord(CurationService.AbroadKey(r.StringId, r.Record.Source, r.Record.RecordId), r.StringId, r.Raw,
                new Wire.CardSourceRecord(r.Record.Source, manifest.SystemName(r.Record.Source), r.Record.RecordId, manifest.RecordUrl(r.Record.Source, r.Record.RecordId), r.Record.Title, r.Record.Date, r.Record.Field,
                    [.. r.Record.NamingFields().Select(f => new Wire.NamedValues(f.Name, f.Values))], null), r.Year, r.AliveThen))], p.Waiting,
            [.. p.Namesakes.Take(NamesakesShown).Select(n => new Wire.DeadNamesake(n.Uri, n.Label, n.Born, n.Died, n.HolderId, n.HolderLabel))], p.Namesakes.Count, p.ByRecord,
            p.Sort switch { 0 => "role", 1 => "unnamed", 2 => "named", _ => "dated" });

    /// <summary>What an answer at the check "authors who had died before the book" did, in words.</summary>
    private static Wire.CheckDone Said(DeadDone done, string label, bool other)
    {
        var n = $"{done.Records} record{(done.Records == 1 ? "" : "s")}";
        var left = done.Left == 0 ? "No record of it waits now: it is off the list." : $"{done.Left} record{(done.Left == 1 ? " waits" : "s wait")} here still.";
        var those = done.Records == 1 ? "that record" : "those records";
        if (done.Whole) return new($"\"{label}\" noted as the person meant; it is off the list, and kept below it where it can be put back.", Ref(done.Entity), false);
        return other ? new($"\"{label}\": {n} decided as \"{done.Entity.Label}\", for {those} only. {left} A record's own decision is taken back on its string's card.", Ref(done.Entity), done.Left > 0)
            : new($"\"{label}\": {n} decided as this person, for {those} only. {left} A record's own decision is taken back on its string's card.", Ref(done.Entity), done.Left > 0);
    }

    private static Wire.Namesake Of(NamesakePerson p)
    {
        var kept = p.Kept.Select(i => i.Uri).ToHashSet(StringComparer.Ordinal);
        return new(p.EntityId, p.Label, p.FirstYear, [.. p.Strings.Select((s, k) => new Wire.TextOfString(p.StringIds[k], s))],
            [.. p.Identifiers.Select(i => new Wire.NamesakeId(i.Uri, i.Source, i.Label, i.Born, p.BornTooLate(i), kept.Contains(i.Uri)))]);
    }

    private static Wire.GazetteerRecord Of(AuthorityRecord r, ThinPlace? p = null)
    {
        var at = Coordinates.Of(r);
        return new(r.Uri, r.Label, ReviewService.ChainOf(r), p is not null && p.Kinds.TryGetValue(r.Uri, out var kind) ? kind : null, p is not null && p.Written.TryGetValue(r.Uri, out var written) ? written : null, at?.Lat, at?.Long);
    }

    private static Wire.ThinPlaceFound Of(ThinPlace p) =>
        new(PartOf(p), p.Row.EntityId, p.Row.Label, p.Name, p.Row.Strings, p.Row.Sources, p.Offer is { } offer ? Of(offer, p) : null, p.Holder is { } holder ? Ref(holder) : null,
            p.Named.Count, p.AtHome, p.Offer is null ? [.. p.Named.Take(4).Select(n => Of(n, p))] : [], p.Search, p.AsSaid, p.JoinedBy?.Uri, p.JoinedBy?.Source, p.JoinedBy?.Item);

    private static List<Wire.CitedString> Cited(IReadOnlyList<CitedElsewhereRow> rows) =>
        [.. rows.GroupBy(c => c.StringId).Select(g =>
        {
            var first = g.First();
            return new Wire.CitedString(first.StringId, first.Raw, first.Title, first.Records, first.EntityId, first.EntityLabel, first.EntityHasSource, first.Linked,
                [.. g.Select(c => new Wire.CitingRecord(c.CitedUri, c.CitedLabel, c.Citation))]);
        })];

    private static Dictionary<string, int> Parts<T>(IEnumerable<T> rows, Func<T, string> part, params string[] every)
    {
        var parts = every.ToDictionary(e => e, _ => 0, StringComparer.Ordinal);
        foreach (var row in rows) parts[part(row)] = parts.GetValueOrDefault(part(row)) + 1;
        return parts;
    }

    private static async Task<(ProjectContext? Context, IResult? Refused)> ReadAsync(HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, string project, CancellationToken ct)
    {
        var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Reviewer, ct);
        return refused is not null ? (null, refused) : ((await projects.GetAsync(p!.Dataset, ct))!, null);
    }

    /// <summary>Does what a person decided of a check's row and says what was done; the lists as kept are dropped, and what the library refuses is answered in its own words.</summary>
    private static async Task<IResult> ActAsync(HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, string project,
        Func<ProjectContext, string, Task<Wire.CheckDone>> act, CancellationToken ct)
    {
        var (context, refused) = await ReadAsync(http, access, store, projects, project, ct);
        if (refused is not null) return refused;
        if (await Maintaining.RefusalAsync(jobs, runner, ct) is { } maintenance) return maintenance;
        var login = ((Caller)http.Items[typeof(Caller)]!).Login!;
        try { return Results.Ok(await act(context!, login)); }
        catch (IdentifierInUseException held)
        {
            return Results.Problem(detail: held.Message, statusCode: StatusCodes.Status409Conflict, title: "Held by another entity", extensions: new Dictionary<string, object?> { ["holder"] = held.Holder.Id });
        }
        catch (KeyNotFoundException none) { return ProjectEndpoints.Refuse(StatusCodes.Status404NotFound, "Not found", none.Message); }
        catch (Exception wrong) when (wrong is InvalidOperationException or ArgumentException) { return ProjectEndpoints.Refuse(StatusCodes.Status409Conflict, "Not done", wrong.Message); }
        finally { CheckLists.Forget(context!.Project.Dataset); }
    }

    private const string WorkTitle = "Names decided by a work's record";

    private static async Task<Wire.CheckCount> WorkCountAsync(IAlignmentStore store, string dataset, ProjectManifest manifest, CancellationToken ct)
    {
        var rows = await store.DecidedByMethodAsync(dataset, WorkRule.Method, null, ct);
        var people = PersonDecided(await store.PersonDecidedOnNamedAsync(dataset, ct), manifest);
        var ruled = WorkDecided(rows, manifest);
        return new("work", WorkTitle, ruled.Count + people.Count, new Dictionary<string, int> { ["whole"] = rows.Count(r => r.RecordDecisionId is null), ["by-person"] = people.Count, ["alone"] = ruled.Concat(people).Count(x => x.Condition != "cited") });
    }

    private static List<Wire.WorkDecidedString> WorkDecided(IReadOnlyList<RuleDecided> rows, ProjectManifest manifest) =>
        [.. rows.GroupBy(r => r.StringId).Select(g =>
        {
            var first = g.First();
            string? Said(string name)
            {
                foreach (var r in g)
                    if (r.EvidenceJson is { Length: > 0 } json)
                        try
                        {
                            using var doc = System.Text.Json.JsonDocument.Parse(json);
                            if (doc.RootElement.TryGetProperty("extra", out var extra) && extra.ValueKind == System.Text.Json.JsonValueKind.Object && extra.TryGetProperty(name, out var v) && v.ValueKind == System.Text.Json.JsonValueKind.String) return v.GetString();
                        }
                        catch (System.Text.Json.JsonException) { }
                return null;
            }
            var titles = new List<string>(); var records = 0;
            foreach (var r in g)
                if (r.EvidenceJson is { Length: > 0 } json)
                    try
                    {
                        using var doc = System.Text.Json.JsonDocument.Parse(json);
                        if (doc.RootElement.TryGetProperty("extra", out var extra) && extra.ValueKind == System.Text.Json.JsonValueKind.Object && extra.TryGetProperty("works", out var works) && works.ValueKind == System.Text.Json.JsonValueKind.Array)
                            foreach (var w in works.EnumerateArray())
                            {
                                records++;
                                if (w.TryGetProperty("recordTitle", out var t) && t.GetString() is { Length: > 0 } title && !titles.Contains(title)) titles.Add(title);
                            }
                    }
                    catch (System.Text.Json.JsonException) { }
            var whole = g.Any(r => r.RecordDecisionId is null);
            return new Wire.WorkDecidedString(first.StringId, first.Raw, manifest.FieldName(first.Context), first.EntityId, first.EntityLabel, Said("heading"), Said("headingLabel"), Said("condition"), whole,
                whole ? Math.Max(records, 1) : g.Count(r => r.RecordDecisionId is not null), [.. titles.Take(3)], g.Max(r => r.At));
        }).OrderByDescending(x => x.At).ThenBy(x => x.String)];

    /// <summary>What people decided as an entity holding the heading a library's record of the name's own book names: a row a name, "cited" where a line the heading was made from cites one of the titles, "alone" where none does.</summary>
    private static List<Wire.WorkDecidedString> PersonDecided(IReadOnlyList<PersonDecidedOnNamed> rows, ProjectManifest manifest) =>
        [.. rows.Where(r => LocWorks.IsOfRecord(r.RecordTitle, r.WorkTitle)).GroupBy(r => r.StringId).Select(g =>
        {
            var first = g.First();
            var titles = g.Select(r => r.RecordTitle).Where(t => !string.IsNullOrWhiteSpace(t)).Select(t => t!).Distinct(StringComparer.Ordinal).ToList();
            var cited = g.Any(r => r.Sources.Any(line => TitleCitation.Cites(line, r.RecordTitle, r.Raw)));
            return new Wire.WorkDecidedString(first.StringId, first.Raw, manifest.FieldName(first.Context), first.EntityId, first.EntityLabel, first.Heading, first.HeadingLabel, cited ? "cited" : "alone", true,
                titles.Count, [.. titles.Take(3)], g.Max(r => r.At), first.Reviewer ?? "someone");
        })];

    private static readonly System.Text.Json.JsonSerializerOptions FitJson = new(System.Text.Json.JsonSerializerDefaults.Web);

    /// <summary>Everything that stands on a library's record of a name's own book: by the rule and by a person, the latest first.</summary>
    private static async Task<List<Wire.WorkDecidedString>> WorkRowsAsync(ProjectContext p, IAlignmentStore store, CancellationToken ct) =>
        [.. WorkDecided(await store.DecidedByMethodAsync(p.Project.Dataset, WorkRule.Method, null, ct), p.Manifest)
            .Concat(PersonDecided(await store.PersonDecidedOnNamedAsync(p.Project.Dataset, ct), p.Manifest)).OrderByDescending(x => x.At).ThenBy(x => x.String)];

    /// <summary>The fit question of each row that names a heading, as the row stands now.</summary>
    private static async Task<Dictionary<long, FitQuestion>> FitQuestionsAsync(ProjectContext p, IAlignmentStore store, IReadOnlyCollection<Wire.WorkDecidedString> rows, CancellationToken ct)
    {
        var named = rows.Where(r => r.Heading is not null).ToList();
        var titles = await store.RecordTitlesOfStringsAsync(p.Project.Dataset, [.. named.Select(r => r.String).Distinct()], ct);
        var data = await store.AuthorityDataAsync([.. named.Select(r => r.Heading!).Distinct(StringComparer.Ordinal)], ct);
        var questions = new Dictionary<long, FitQuestion>();
        foreach (var r in named)
            questions[r.String] = FitAdvisor.Compose(new FitCard(r.String, r.Text, titles.TryGetValue(r.String, out var t) ? t : [.. r.Titles.Select(x => (x, (string?)null))], r.Heading!, r.HeadingLabel, data.GetValueOrDefault(r.Heading!)));
        return questions;
    }

    private static FitAnswer? Kept(IReadOnlyDictionary<long, string> advice, long id)
    {
        if (!advice.TryGetValue(id, out var json)) return null;
        try { return System.Text.Json.JsonSerializer.Deserialize<FitAnswer>(json, FitJson); } catch (System.Text.Json.JsonException) { return null; }
    }

    private static int FitOrder(FitAnswer? a) => a?.Fit switch { FitAdvisor.DoesNotFit => 0, FitAdvisor.CannotTell => 1, _ => 2 };

    private static RouteHandlerBuilder Listed<T>(this RouteHandlerBuilder route, string name, string summary, string description) =>
        route.WithName(name).WithTags("Checks").WithSummary(summary).WithDescription(description)
            .Produces<T>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status404NotFound);

    private static RouteHandlerBuilder Decided(this RouteHandlerBuilder route, string name, string summary, string description) =>
        route.WithName(name).WithTags("Checks").WithSummary(summary).WithDescription(description + " Refused with 503 while the back end is in maintenance.")
            .Produces<Wire.CheckDone>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict).ProducesProblem(StatusCodes.Status503ServiceUnavailable);

    private static string S(int n) => n == 1 ? "" : "s";

    /// <summary>The screen that decides one place: what the entity is aligned to, the places of its name at home, its strings with their records, and where the strings that go may go.</summary>
    private static async Task<IResult> DecisionAsync(ProjectContext p, IAlignmentStore store, string id, string? find, string? ifind, bool mayPull, CancellationToken ct)
    {
        var dataset = p.Project.Dataset;
        var home = p.Manifest.HomePlace;
        MendPlan? plan;
        try { plan = await p.Curation.MendPlanAsync(dataset, id, home, ct); }
        catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException) { return ProjectEndpoints.Refuse(StatusCodes.Status404NotFound, "Not on the list", e.Message); }
        if (plan is null) return ProjectEndpoints.Refuse(StatusCodes.Status404NotFound, "Not on the list", "That entity is not on the list any more.");

        // the item is pulled when the screen is opened and the index does not have it, one item for one decision (the owner,
        // 2026-11-15: "a mend page that needs to pull from wikidata could do so on load ... better than a button to load all
        // wikidata, which while OK here may not be appropriate if there are hundreds of items")
        string? pulled = null;
        if (plan is { Homes: [{ ItemDescription: null, Item: var item }, ..] })
        {
            if (!mayPull) pulled = "The Wikidata item is not in the local index, and nothing is pulled while an authority file loads.";
            else
                try
                {
                    var result = await p.Pull.PullAsync(item, ct);
                    if (result.Error is not null) pulled = "The Wikidata item is not in the local index and could not be pulled just now: " + result.Error;
                    else
                    {
                        plan = await p.Curation.MendPlanAsync(dataset, id, home, ct) ?? plan;
                        pulled = plan.Homes[0].ItemDescription is { } says
                            ? $"The Wikidata item was not in the local index, so it was pulled from Wikidata just now. It says it is: {says}."
                            : "The Wikidata item was not in the local index; it was pulled from Wikidata just now, and has no description.";
                    }
                }
                catch (Exception e) when (e is HttpRequestException or TaskCanceledException or InvalidOperationException)
                {
                    pulled = "The Wikidata item is not in the local index and could not be pulled just now: " + e.Message;
                }
        }

        var pe = plan.Entity;
        var first = plan.Homes[0];
        var strings = new List<Wire.DecisionString>();
        foreach (var s in (await store.StringsForEntityAsync(pe.Id, 60, ct)).OrderBy(s => s.String.Raw, StringComparer.Ordinal))
            strings.Add(new(s.String.Id, s.String.Raw, p.Manifest.FieldName(s.String.Context), await store.RecordCountAsync(s.String.Id, ct),
                [.. (await p.Desk.ExamplesForAsync(s.String.Id, ct)).Select(x => new Wire.RecordSeen(x.RecordId, x.Title, x.Date, x.Field, [.. x.NamingFields().Select(f => new Wire.NamedValues(f.Name, f.Values))]))]));

        string? suggested = null;
        foreach (var q in pe.Equivalents.Where(q => q.Source == "loc"))
            if (await store.GetAuthorityAsync(q.Uri, ct) is { Label: { } heading } && heading.StartsWith(pe.Label + " (", StringComparison.Ordinal) && heading.EndsWith(')')) { suggested = heading; break; }

        IReadOnlyList<Entity> found = [];
        if (!string.IsNullOrWhiteSpace(find))
            found = (await p.Desk.SearchEntitiesAsync(dataset, find.Trim())).Where(e => e.Class == EntityClass.Place && e.MergedInto is null && e.Id != pe.Id && plan.Others.All(o => o.Id != e.Id)).Take(12).ToList();
        IReadOnlyList<AuthorityRecord> records = [];
        if (!string.IsNullOrWhiteSpace(ifind))
            // every index that has places, and in LCSH and Wikidata the houses and museums typed as bodies too (the owner, 2026-11-22, at
            // "Wallington": the Northumberland house is LCSH's "Wallington Hall (England)" and a Wikidata item typed as a body)
            records = (await p.Desk.SearchIndexesAsync(ifind.Trim(), null, 120, ct))
                .Where(r => ((r.Type == "Place" && r.Source is "tgn" or "loc" or "lcsh" or "wikidata") || (r.Type == "Group" && r.Source is "lcsh" or "wikidata")) && pe.Equivalents.All(q => q.Uri != r.Uri))
                .OrderBy(r => r.Type == "Place" ? 0 : 1).Take(16).ToList();

        async Task<Wire.PlaceEntity> PlaceAsync(Entity e)
        {
            var clue = await p.Desk.ClueAsync(e, ct);
            return new(e.Id, e.Label, EntityEndpoints.Word(e.Status), [.. e.Equivalents.Select(q => q.Source)], clue.Placement, clue.Strings);
        }
        var others = new List<Wire.PlaceEntity>();
        foreach (var other in plan.Others) others.Add(await PlaceAsync(other));
        var foundPlaces = new List<Wire.PlaceEntity>();
        foreach (var other in found) foundPlaces.Add(await PlaceAsync(other));

        return Results.Ok(new Wire.PlaceDecision(pe.Id, pe.Label, home, pulled,
            new(first.Item, first.ItemDescription, first.ItemAt?.Lat, first.ItemAt?.Long),
            [.. plan.Homes.Select(h => new Wire.PlaceAtHome(h.HomeUri, h.Label, h.HomeChain, h.HomeKind, h.Holds, pe.Equivalents.Any(q => q.Uri == h.HomeUri),
                plan.Holders.GetValueOrDefault(h.HomeUri) is { } holder ? Ref(holder) : null, h.HomeAt?.Lat, h.HomeAt?.Long,
                first.ItemAt is { } a && h.HomeAt is { } b ? AwayRow.Km(a, b) : null))],
            plan.Agreeing, plan.Meant, plan.Preselect, plan.Odd, plan.Rival is { } rival ? new(rival.Uri, rival.Description, rival.Sitelinks) : null, suggested,
            strings, others, foundPlaces,
            [.. records.Select(r => new Wire.IndexRecord(r.Uri, r.Source, r.Label, r.Type, ReviewService.ChainOf(r), RecordSummary.Says(r)))],
            [.. pe.Equivalents.Select(q => new Wire.IdentifierOnPlace(q.Uri, q.Source, q.Method, q.Method.StartsWith("imported", StringComparison.Ordinal) || q.Method.StartsWith("through", StringComparison.Ordinal)))],
            plan.Swap is { } swap
                ? new(swap.ItemDescription, [.. plan.SwapItems.Select(c => new Wire.SwapItem(c.Record.Uri, c.Record.Label, RecordSummary.Says(c.Record), c.Sitelinks, c.Gazetteer))], [.. plan.SwapGazetteer.Select(g => Of(g))])
                : null));
    }

    /// <summary>
    /// The one act of the deciding screen: each string stays or goes, and the rest says where the going ones go, what the entity is
    /// called for those that stay, and which identifiers leave it when all go.
    /// </summary>
    private static async Task<Wire.CheckDone> DecideAsync(ProjectContext p, IAlignmentStore store, Wire.PlaceDecided body, string who, CancellationToken ct)
    {
        var dataset = p.Project.Dataset;
        var id = body.Id;
        var goes = (body.Go ?? []).ToHashSet();
        static int Rank(string uri) => AuthorityUris.SourceOf(uri) switch { "tgn" => 0, "loc" or "lcsh" => 1, "wikidata" => 3, _ => 2 };
        var picked = goes.Count == 0 ? [] : (body.Records ?? []).Where(r => !string.IsNullOrWhiteSpace(r)).Distinct(StringComparer.Ordinal).OrderBy(Rank).ToList();
        // a record an entity of the project holds already comes first: the strings go to that entity, and it is given the others
        // (the owner at "Charterhouse", 2026-11-22: Wikidata's item was held by the project's London Charterhouse, the strings
        // went to a new entity made for LCSH's heading, and the project had the building twice)
        var heldFirst = new List<string>();
        foreach (var uri in picked)
            if ((await store.FindEntitiesByEquivalentAsync(uri, ct)).Any(e => e.Dataset == dataset && e.MergedInto is null && e.Id != id)) heldFirst.Add(uri);
        picked = heldFirst.Concat(picked.Except(heldFirst)).ToList();
        var target = picked.Count > 0 ? picked[0] : body.Place?.Trim();
        var (result, summary) = await p.Curation.ApplyAsync(dataset, id, goes, target, [.. body.Remove ?? []], (body.Label ?? "").Trim(), string.IsNullOrWhiteSpace(body.Give) ? null : body.Give, who, ct);
        // the place's other identifiers, on whichever entity holds the first now
        if (picked.Count > 1 && (await store.FindEntitiesByEquivalentAsync(picked[0], ct)).FirstOrDefault(e => e.Dataset == dataset && e.MergedInto is null) is { } placed)
        {
            var added = 0; var refused = new List<string>();
            foreach (var uri in picked.Skip(1).Where(u => placed.Equivalents.All(q => q.Uri != u)))
            {
                try { await p.Curation.AddEquivalentAsync(dataset, placed.Id, uri, who, ct); added++; }
                catch (Exception e) when (e is InvalidOperationException or KeyNotFoundException or ArgumentException or IdentifierInUseException) { refused.Add($"{uri} ({e.Message})"); }
            }
            if (added > 0) summary += $" \"{placed.Label}\" also given {added} more identifier{S(added)} of the place.";
            if (refused.Count > 0) summary += " Not added: " + string.Join("; ", refused) + ".";
            if (result.Id == placed.Id) result = (await store.GetEntityAsync(placed.Id, ct)) ?? result;
        }
        var still = result.Id == id && (await p.Curation.PlacesAlignedAwayAsync(dataset, p.Manifest.HomePlace, ct)).Any(f => f.Row.EntityId == id);
        return new(summary, Ref(result), still);
    }

    public static void Map(RouteGroupBuilder v1)
    {
        var checks = v1.MapGroup("/projects/{project}/checks");

        checks.MapGet("", async (string project, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, CancellationToken ct) =>
        {
            var (p, refused) = await ReadAsync(http, access, store, projects, project, ct);
            if (refused is not null) return refused;
            var kept = await CheckLists.ListsAsync(p!, ct);
            // the check of the import's places is left out of a project that took no identifiers from an import: it could never
            // list anything there (the owner, 2026-12-22)
            var imported = kept.Away.Count > 0 || await store.HasImportedIdentifiersAsync(p!.Project.Dataset, ct);
            // likewise the check of identifiers joined by a name alone, where it lists nothing and no one has ever answered a row of
            // it: it finds joins that rules since changed would refuse, and a project matched by the rules as they stand has none,
            // nor can a person or a catalogue's own identifier make one (the owner, 2026-12-23, after a planted trial listed none)
            var joinable = kept.Joined.Count > 0 || (await store.NotedAsync(p!.Project.Dataset, [CurationService.OnePerson], ct)).Count > 0;
            return Results.Ok(new Wire.ChecksSummary(kept.At, p!.Manifest.HomePlace, [.. new Wire.CheckCount?[]
            {
                new("duplicates", "Entities that may be one thing", kept.Duplicates.Count, Parts(kept.Duplicates, PartOf, "probably-one", "to-look-at", "different-kinds", "places-apart")),
                !imported ? null : new("places", "Places the import aligned to a namesake", kept.Away.Count, new Dictionary<string, int> { ["noted"] = kept.Away.Count(f => f.Reason is not null) }),
                new("notnames", "Entities that are not names", kept.NotNames.Count, new Dictionary<string, int> { ["records"] = kept.NotNames.Sum(n => n.Records) }),
                new("namesakes", "People aligned to a namesake", kept.Namesakes.Count, new Dictionary<string, int> { ["none-born-in-time"] = kept.Namesakes.Count(n => n.Kept.Count == 0) }),
                new("dead", CheckLists.DeadTitle, kept.Dead.Count, new Dictionary<string, int> { ["records"] = kept.Dead.Sum(d => d.Waiting), ["first"] = kept.Dead.Count(d => d.Sort == 0) }),
                new("abroad", CheckLists.AbroadTitle, kept.Abroad.Count, new Dictionary<string, int> { ["one-at-home"] = kept.Abroad.Count(a => a.Homes.Count == 1) }),
                new("cited", "Authors whose book another record cites", kept.Cited.Select(c => c.StringId).Distinct().Count(), new Dictionary<string, int>()),
                new("thin", "Places that say too little", kept.Thin.Count, new Dictionary<string, int> { ["one-to-give"] = kept.Thin.Count(t => t.Offer is not null && t.Holder is null) }),
                !joinable ? null : new("joined", CheckLists.JoinedTitle, kept.Joined.Count, new Dictionary<string, int>()),
                await WorkCountAsync(store, p.Project.Dataset, p.Manifest, ct),
            }.OfType<Wire.CheckCount>()]));
        })
        .Listed<Wire.ChecksSummary>("CountChecks", "How much each check holds", "Counted from the lists as kept: made at the first asking (some seconds for a large project), served as they stand afterwards and made again behind the answer once two minutes old; dropped when something is decided or a job of the project ends. A check's own list is made afresh.");

        checks.MapGet("/duplicates", async (string project, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, CancellationToken ct) =>
        {
            var (p, refused) = await ReadAsync(http, access, store, projects, project, ct);
            if (refused is not null) return refused;
            return Results.Ok(new Wire.DuplicateList([.. (await p!.Curation.PossibleDuplicatesAsync(p.Project.Dataset, ct)).Select(Of)]));
        })
        .Listed<Wire.DuplicateList>("ListPossibleDuplicates", "Entities that may be one thing", "Pairs of the project's entities, each with identifiers, whose authority records say they are one, or that bear one label. Each pair is compared (GET comparison), then merged or noted as two things.");

        checks.MapGet("/places", async (string project, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, CancellationToken ct) =>
        {
            var (p, refused) = await ReadAsync(http, access, store, projects, project, ct);
            if (refused is not null) return refused;
            return Results.Ok(new Wire.AwayPlaceList(p!.Manifest.HomePlace, [.. (await p.Curation.PlacesAlignedAwayAsync(p.Project.Dataset, p.Manifest.HomePlace, ct)).Select(Of)]));
        })
        .Listed<Wire.AwayPlaceList>("ListPlacesAlignedAway", "Places an import aligned to a namesake", "A place whose name has no qualifier, whose Wikidata identifier came from an import, where a place of exactly that name stands in the project's home place. Empty where the project's rules name no home place.");

        checks.MapGet("/places/decision", async (string project, string? id, string? find, string? ifind, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
        {
            var (p, refused) = await ReadAsync(http, access, store, projects, project, ct);
            if (refused is not null) return refused;
            if (string.IsNullOrWhiteSpace(id)) return ProjectEndpoints.Refuse(StatusCodes.Status400BadRequest, "No entity named", "Give \"id\": the entity's identifier.");
            return await DecisionAsync(p!, store, id, find, ifind, await Maintaining.NowAsync(jobs, runner, ct) is null, ct);
        })
        .Listed<Wire.PlaceDecision>("GetPlaceDecision", "What there is to decide of one place", "What the entity is aligned to, the places of its name in the home place, its strings with the records each is in, and where the strings that go may go. \"find\" searches the project's places for one known by another name; \"ifind\" searches the authority files. Where the entity's Wikidata item is not in the local index it is fetched from Wikidata and kept (not in maintenance): \"pulled\" says so.");

        checks.MapPost("/places/decide", (string project, Wire.PlaceDecided body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, (p, who) => DecideAsync(p, store, body, who, ct), ct))
        .Decided("DecidePlace", "Decide a place string by string", "Each string stays or goes. Every string stays: the entity is kept and confirmed under the label given. Every string goes: the identifiers named are removed and the entity is merged into the project's entity for the other place, or given that place's identifier. Some of each: those that go are decided onto the other place, and the entity is confirmed for the rest.");

        checks.MapPost("/places/swap-item", (string project, Wire.ItemSwap body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, async (p, who) =>
            {
                if (string.IsNullOrWhiteSpace(body.Item)) throw new ArgumentException("Choose which record is this place first.");
                var (entity, summary) = await p.Curation.ReplaceItemAsync(p.Project.Dataset, body.Id, who, body.Item, [.. body.Gazetteer ?? []], ct);
                return new(summary, Ref(entity), false);
            }, ct))
        .Decided("ReplacePlaceItem", "Replace a place's Wikidata item with another record", "For an entity that is the place its strings mean, with only its Wikidata item another record. The item is taken off and the one chosen put in its place, with the gazetteer's record where the project has that nowhere else.");

        checks.MapPost("/places/note", (string project, Wire.NoteToAdd body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, async (p, who) =>
            {
                if (string.IsNullOrWhiteSpace(body.Text)) throw new ArgumentException("Write the note first: what is wrong, and what you could not do.");
                var entity = await store.GetEntityAsync(body.Id, ct);
                if (entity is null || entity.Dataset != p.Project.Dataset) throw new KeyNotFoundException("No such entity in this project.");
                await p.Curation.NoteAsync(p.Project.Dataset, body.Id, who, "Left undecided at the checks: " + body.Text.Trim());
                return new($"\"{entity.Label}\" left on the list, with your note on it.", Ref(entity), true);
            }, ct))
        .Decided("LeavePlaceUndecided", "Leave a place on the list with a note", "Nothing is decided. The note is kept on the entity for whoever takes it up, and the row says it has one.");

        checks.MapGet("/notnames", async (string project, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, CancellationToken ct) =>
        {
            var (p, refused) = await ReadAsync(http, access, store, projects, project, ct);
            if (refused is not null) return refused;
            return Results.Ok(new Wire.NotNameList([.. (await p!.Curation.NotNameEntitiesAsync(p.Project.Dataset, ct)).Select(Of)]));
        })
        .Listed<Wire.NotNameList>("ListNotNames", "Entities that are not names", "A person, a body or a place with no identifier, every one of whose strings is no name: a cataloguer's \"s.n.\" or \"S.l.\", or a stray letter or number.");

        checks.MapPost("/notnames/decide", (string project, Wire.NotANameDecision body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, async (p, who) =>
            {
                var label = (await store.GetEntityAsync(body.Id, ct))?.Label ?? body.Id;
                var (strings, removed) = await p.Curation.NotANameEntityAsync(p.Project.Dataset, body.Id, who, body.Reason, ct);
                return new($"\"{label}\": {strings} string{S(strings)} decided as not a name ({(body.Reason == CurationService.NothingKnown ? "nothing is known" : "the record wants fixing")}). {(removed ? "The entity is gone." : "The entity is kept: something else still points at it.")} Each string's card can undo it.", null, false);
            }, ct))
        .Decided("DecideNotAName", "Decide an entity's strings as not names", "Every string of the entity is decided as not a name, for the reason given (\"nothing-known\" or \"record-wants-fixing\"), and the entity is removed unless something else points at it.");

        checks.MapGet("/namesakes", async (string project, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, CancellationToken ct) =>
        {
            var (p, refused) = await ReadAsync(http, access, store, projects, project, ct);
            if (refused is not null) return refused;
            return Results.Ok(new Wire.NamesakeList(NamesakePerson.YearsBefore, [.. (await p!.Curation.NamesakePeopleAsync(p.Project.Dataset, ct)).Select(Of)]));
        })
        .Listed<Wire.NamesakeList>("ListNamesakes", "People aligned to a namesake", "A person one of whose identifiers says they were born after the first record that names them, or too few years before it: the identifier is another person's of the same name.");

        checks.MapPost("/namesakes/mend", (string project, Wire.NamesakeMend body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, async (p, who) =>
            {
                var label = (await store.GetEntityAsync(body.Id, ct))?.Label ?? body.Id;
                var (removed, redecided, settled) = await p.Curation.MendNamesakeAsync(p.Project.Dataset, body.Id, [.. body.Keep ?? []], who, ct);
                return new($"\"{label}\": {removed} identifier{S(removed)} of a namesake removed." + (redecided == 0 ? "" : $" Its {redecided} string{S(redecided)} decided again without it: {settled} settled by the rules, {redecided - settled} at the desk."), null, false);
            }, ct))
        .Decided("MendNamesake", "Remove a namesake's identifiers from a person", "The identifiers named in \"keep\" stay and the rest are removed. With none kept, the entity's strings are decided again without it, and what the rules cannot settle goes to the desk.");

        checks.MapPost("/namesakes/string", (string project, Wire.StringOfEntity body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, async (p, who) =>
            {
                var s = await store.GetSourceStringAsync(body.String, ct);
                var n = await p.Curation.ReopenAsync(p.Project.Dataset, [body.String], who, body.Id, ct, decideAfresh: true);
                return new(n == 0 ? "Nothing was changed." : $"\"{s?.Raw}\" taken off this entity and decided again without it: if the rules could not settle it, it is at the desk.", null, false);
            }, ct))
        .Decided("TakeNamesakeString", "Take one string off a person as another of the name", "The entity and its identifiers are right, and one string on it is another person's. The string is taken off and decided again from the authority files alone.");

        checks.MapPost("/namesakes/right", (string project, Wire.RightAsItIs body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, async (p, who) =>
            {
                var entity = await p.Curation.NotANamesakeAsync(p.Project.Dataset, body.Id, who, body.Why, ct);
                return new($"\"{entity.Label}\" noted as rightly aligned; it is off the list.", Ref(entity), false);
            }, ct))
        .Decided("KeepNamesake", "Say a person is rightly aligned", "The source's date is the one that is wrong: the row leaves the list with a note saying so.");

        checks.MapGet("/dead", async (string project, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, CancellationToken ct) =>
        {
            var (p, refused) = await ReadAsync(http, access, store, projects, project, ct);
            if (refused is not null) return refused;
            var said = await store.NotedAsync(p!.Project.Dataset, [CurationService.DeadRight, CurationService.DeadCannotTell, CurationService.DeadLookAgain], ct);
            var left = (await p.Curation.DeadBeforeAsync(p.Project.Dataset, ct, show: 0, left: true))
                .Select(x => new Wire.DeadLeft(x.EntityId, x.Label, x.Died, said.GetValueOrDefault(x.EntityId)?.StartsWith(CurationService.DeadRight, StringComparison.Ordinal) == true ? "right" : "cannot-tell", said.GetValueOrDefault(x.EntityId))).ToList();
            return Results.Ok(new Wire.DeadList([.. (await p.Curation.DeadBeforeAsync(p.Project.Dataset, ct)).Select(x => Of(x, p.Manifest))], left, DeadRightInNine));
        })
        .Listed<Wire.DeadList>("ListDeadBefore", CheckLists.DeadTitle, "A person the rules stood a string on, in a field the project marks as naming who made or issued a record, where one of the person's identifiers states a death (both edges, within about two years) before the first year of a record the string is in, and the Library of Congress has another person of the string's name, not on the entity, with a stated birth that makes them alive and adult at that record (born 15 to 95 years before it, and not stated dead before it). A string a person decided is not listed, nor a record that has a decision of its own. Most rows are right (a reprint, letters, a catalogue of an artist's work): \"rightInNine\" says how many of nine were when the check was read on a large catalogue. Ordered by what a row shows, not by a judgement that it is wrong: first those where a record's title does not name the person and the string gives a role a dead person seldom has; then those where a title does not name the person; then those where every title does; last those whose string itself carries the year of death. Within each, the fewest namesakes first. Empty where the project marks no such field.");

        checks.MapPost("/dead/right", (string project, Wire.AbroadRight body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, async (p, who) =>
            {
                var label = (await store.GetEntityAsync(body.Id, ct))?.Label ?? body.Id;
                return Said(await p.Curation.DecideDeadAsync(p.Desk, p.Project.Dataset, body.Id, null, body.Records, body.Except, who, body.Why, ct), label, other: false);
            }, ct))
        .Decided("KeepDeadBefore", "Say the person who had died is the one meant", "For every record that waits (neither \"records\" nor \"except\" given, or all of them named), where no record of the person was decided alone before: a note on the entity says so, with \"why\" when given; nothing else changes, and the person leaves the list and is kept below it. Otherwise each record named is decided for itself onto the entity it already stands on, which records that a person looked at it; the rest wait. A record's own decision is taken back on its string's card.");

        checks.MapPost("/dead/other", (string project, Wire.DeadIs body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, async (p, who) =>
            {
                var label = (await store.GetEntityAsync(body.Id, ct))?.Label ?? body.Id;
                return Said(await p.Curation.DecideDeadAsync(p.Desk, p.Project.Dataset, body.Id, body.Person ?? "", body.Records, body.Except, who, null, ct), label, other: true);
            }, ct))
        .Decided("DecideDeadBeforeAsAnother", "Say another person of the name is the one meant", "\"person\" is the Library of Congress's record of the other person, one of those the row offers, alive and adult at every record named. Each record named (or all but those excepted, or all that wait) is decided for itself onto the project's entity for that person, made with that identifier where the project has none. The entity the records stood on is not changed, and each of the two entities is noted as not the same as the other. A record's own decision is taken back on its string's card.");

        checks.MapPost("/dead/cannot-tell", (string project, Wire.RightAsItIs body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, async (p, who) =>
            {
                var entity = await p.Curation.CannotTellDeadAsync(p.Project.Dataset, body.Id, who, body.Why, ct);
                return new Wire.CheckDone($"\"{entity.Label}\" left as it is: the records do not say which person is meant. It is off the list, and kept below it where it can be put back.", Ref(entity), false);
            }, ct))
        .Decided("LeaveDeadBefore", "Say the records do not say which person is meant", "The entity stays as it is, a note says so (with \"why\" when given), and the person leaves the list and is kept below it.");

        checks.MapPost("/dead/look-again", (string project, Wire.RightAsItIs body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, async (p, who) =>
            {
                var entity = await p.Curation.LookAgainDeadAsync(p.Project.Dataset, body.Id, who, ct);
                return new Wire.CheckDone($"\"{entity.Label}\" is on the list again.", Ref(entity), true);
            }, ct))
        .Decided("LookAgainAtDeadBefore", "Put back a person answered for the whole row", "A person noted as the one meant, or left as one the records do not settle, is listed again, with a note saying so. Nothing else changes.");

        checks.MapGet("/abroad", async (string project, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, CancellationToken ct) =>
        {
            var (p, refused) = await ReadAsync(http, access, store, projects, project, ct);
            if (refused is not null) return refused;
            // those a person said could not be told are off the list, and given below it with what was said
            var said = await store.NotedAsync(p!.Project.Dataset, [CurationService.AbroadCannotTell], ct);
            var left = (await p.Curation.PlacesMatchedAbroadAsync(p.Project.Dataset, p.Manifest.HomePlace, ct, show: 0, left: true))
                .Select(x => new Wire.AbroadLeft(x.EntityId, x.Label, x.MatchedLabel, x.MatchedChain, said.GetValueOrDefault(x.EntityId))).ToList();
            return Results.Ok(new Wire.AbroadList(p.Manifest.HomePlace, [.. (await p.Curation.PlacesMatchedAbroadAsync(p.Project.Dataset, p.Manifest.HomePlace, ct)).Select(x => Of(x, p.Manifest))], left));
        })
        .Listed<Wire.AbroadList>("ListPlacesAbroad", CheckLists.AbroadTitle, "A place the rules settled, on a name written with no qualifier, onto a gazetteer's record that is not in the project's home place, where the gazetteer has a place of that name at home. Not every row is wrong, and one name may be two places in two records: each row carries the records its unqualified strings stand in, to be decided together or record by record. A place a person has decided or confirmed is not listed, nor one whose every such record has a decision of its own. Empty where the project's rules name no home place.");

        checks.MapPost("/abroad/right", (string project, Wire.AbroadRight body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, async (p, who) =>
            {
                var label = (await store.GetEntityAsync(body.Id, ct))?.Label ?? body.Id;
                return Said(await p.Curation.DecideAbroadAsync(p.Desk, p.Project.Dataset, body.Id, p.Manifest.HomePlace, null, body.Records, body.Except, who, body.Why, ct), body.Id, label, home: false);
            }, ct))
        .Decided("KeepPlaceAbroad", "Say a place outside the home country is the one meant", "For every record of the place (neither \"records\" nor \"except\" given, and no record of it decided alone before): the entity is confirmed as it stands, with a note, and leaves the list. For some of its records (\"records\": the keys of those meant; or \"except\": the keys of those not meant): each is decided for itself onto the entity it already stands on, as the desk decides a record alone, which records that a person looked at it; the others stay, and the place stays listed while any record waits.");

        checks.MapPost("/abroad/home", (string project, Wire.AbroadMend body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, async (p, who) =>
            {
                var label = (await store.GetEntityAsync(body.Id, ct))?.Label ?? body.Id;
                return Said(await p.Curation.DecideAbroadAsync(p.Desk, p.Project.Dataset, body.Id, p.Manifest.HomePlace, body.Home ?? "", body.Records, body.Except, who, null, ct), body.Id, label, home: true);
            }, ct))
        .Decided("MendPlaceAbroad", "Say a place is the one of its name at home", "\"home\" is the gazetteer's record of the place at home, one of those the row offers. For every record of the place (neither \"records\" nor \"except\" given, and no record of it decided alone before): every identifier the entity holds is removed; the entity is merged into the project's entity that already holds that record or, where none does, given the record; its strings stay with it. For some of its records (\"records\": the keys of those meant; or \"except\": the keys of those not meant): each is decided for itself onto the place at home, as the desk decides a record alone; the others stay on the place abroad, and the place stays listed while any record waits.");

        checks.MapPost("/abroad/cannot-tell", (string project, Wire.RightAsItIs body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, async (p, who) =>
            {
                var entity = await p.Curation.CannotTellAbroadAsync(p.Project.Dataset, body.Id, p.Manifest.HomePlace, who, body.Why, ct);
                return new Wire.CheckDone($"\"{entity.Label}\" stays matched to the place outside the home country, and will be written so, with a note that it cannot be told which place is meant. Nothing was changed. It is off the list, and kept below it, where it can be put back.", Ref(entity), false);
            }, ct))
        .Decided("LeavePlaceAbroad", "Say it cannot be told which place is meant", "Nothing in the records says whether the place abroad or one at home is meant. The entity stays as it is matched, a note says so (with \"why\" where given), and the place leaves the list; the list's `left` gives such places, and `abroad/look-again` puts one back.");

        checks.MapPost("/abroad/look-again", (string project, Wire.RightAsItIs body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, async (p, who) =>
            {
                var entity = await p.Curation.LookAgainAbroadAsync(p.Project.Dataset, body.Id, p.Manifest.HomePlace, who, ct);
                return new Wire.CheckDone($"\"{entity.Label}\" is on the list again.", Ref(entity), true);
            }, ct))
        .Decided("LookAgainAtPlaceAbroad", "Put back a place left as one that cannot be told", "The place is listed again, with a note saying so. Nothing else changes.");

        checks.MapGet("/joined", async (string project, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, CancellationToken ct) =>
        {
            var (p, refused) = await ReadAsync(http, access, store, projects, project, ct);
            if (refused is not null) return refused;
            return Results.Ok(new Wire.JoinedList([.. (await p!.Curation.LoneJoinsAsync(p.Project.Dataset, ct)).Select(j =>
                new Wire.JoinedIdentifier(j.Row.EntityId, j.Row.EntityLabel, j.Row.StringId, j.Row.Raw, j.Row.Uri, j.Row.Source, j.Row.Label, j.Says, j.Why, j.Row.DatedUri, j.Row.DatedSource, j.Row.DatedLabel, j.DatedSays))]));
        })
        .Listed<Wire.JoinedList>("ListJoined", CheckLists.JoinedTitle, "A person given a second source's identifier only because that source had one record of the name and another source dated the person, where the rules as they now stand would not make the join: the record's own dates are at odds with the string's, or its source gives it only a span of years it may have lived in and the string names a writer.");

        checks.MapPost("/joined/remove", (string project, Wire.IdentifiersToRemove body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, async (p, who) =>
            {
                var label = (await store.GetEntityAsync(body.Id, ct))?.Label ?? body.Id;
                var removed = 0;
                foreach (var uri in (body.Uris ?? []).Distinct(StringComparer.Ordinal)) { await p.Curation.RemoveEquivalentAsync(p.Project.Dataset, body.Id, uri, who, ct); removed++; }
                return new(removed == 0 ? "Nothing was changed." : $"\"{label}\": {removed} identifier{S(removed)} of another person of the name removed. Its strings stay on it.", null, false);
            }, ct))
        .Decided("RemoveJoined", "Take a wrongly joined identifier off a person", "The identifier is another person's of the same name: it is removed from the entity, whose strings and other identifiers stay.");

        checks.MapPost("/joined/right", (string project, Wire.RightAsItIs body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, async (p, who) =>
            {
                var entity = await p.Curation.OnePersonAsync(p.Project.Dataset, body.Id, who, body.Why, ct);
                return new($"\"{entity.Label}\" noted as one person; it is off the list.", Ref(entity), false);
            }, ct))
        .Decided("KeepJoined", "Say the joined identifiers are one person's", "The two records are the same person: the row leaves the list with a note saying so.");

        checks.MapGet("/cited", async (string project, int? skip, int? limit, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, CancellationToken ct) =>
        {
            var (p, refused) = await ReadAsync(http, access, store, projects, project, ct);
            if (refused is not null) return refused;
            var all = Cited(await p!.Curation.CitedElsewhereAsync(p.Project.Dataset, ct));
            return Results.Ok(new Wire.CitedList(all.Count, [.. all.Skip(Math.Max(0, skip ?? 0)).Take(Math.Clamp(limit ?? CitedAtOnce, 1, 200))]));
        })
        .Listed<Wire.CitedList>("ListCitedElsewhere", "Authors whose book another record cites", "A string decided as one record of a name, where the source of another record of that name cites a book the string is in. A list made by the find-cited command, as it stood when that last ran. \"skip\" and \"limit\" (50 unless said, 200 at most) page through it.");

        checks.MapPost("/cited/move", (string project, Wire.CitedMoves body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, async (p, who) =>
            {
                var moved = new List<string>(); var refused = new List<string>();
                foreach (var move in (body.Moves ?? []).Where(m => !string.IsNullOrWhiteSpace(m.Uri)).Distinct())
                {
                    try
                    {
                        var entity = await p.Desk.AcceptAsync(p.Project.Dataset, move.String, move.Uri, who, "At the checks: the source of this record cites a record of the string.");
                        moved.Add(entity.Label ?? entity.Id);
                    }
                    catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException or ArgumentException) { refused.Add(e.Message); }
                }
                if (moved.Count == 0 && refused.Count == 0) throw new ArgumentException("Tick the strings to move first.");
                return new($"{moved.Count} string{S(moved.Count)} decided as the record that cites {(moved.Count == 1 ? "its" : "their")} book: {string.Join("; ", moved.Take(12))}{(moved.Count > 12 ? $" and {moved.Count - 12} more" : "")}.{(refused.Count > 0 ? " Not moved: " + string.Join("; ", refused.Take(5)) + "." : "")} Each string's card can undo it.", null, false);
            }, ct))
        .Decided("MoveCitedStrings", "Move strings to the record that cites their book", "Each string named is decided as the record given, as accepting it at the desk would decide it. The entity it leaves keeps its identifiers and its other strings. What could not be moved is said, and the rest still is.");

        checks.MapPost("/cited/give", (string project, Wire.IdentifierToAdd body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, async (p, who) =>
            {
                var entity = await p.Curation.AddEquivalentAsync(p.Project.Dataset, body.Id, body.Uri, who, ct);
                return new($"\"{entity.Label}\" given the record that cites its string's book. Its page can remove it.", Ref(entity), false);
            }, ct))
        .Decided("GiveCitingRecord", "Give an entity the record that cites its string's book", "The entity is the person and lacks only the record: the record is added to its identifiers, and the string stays. Refused with 409 and \"holder\" when another entity holds the record.");

        checks.MapPost("/cited/stays", (string project, Wire.StringNamed body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, async (p, who) =>
            {
                await store.DismissCitedElsewhereAsync(p.Project.Dataset, body.String, who, ct);
                return new("Left where it is; the row is off the list.", null, false);
            }, ct))
        .Decided("KeepCitedString", "Say a string is right where it is", "Its rows leave the list and are not brought back.");

        checks.MapGet("/work", async (string project, int? skip, int? limit, bool? alone, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, CancellationToken ct) =>
        {
            var (p, refused) = await ReadAsync(http, access, store, projects, project, ct);
            if (refused is not null) return refused;
            var every = await WorkRowsAsync(p!, store, ct);
            var advice = await store.GetFitAdviceAsync(p!.Project.Dataset, ct);
            // what a helper said does not fit comes first, then what it could not tell; the rest as they were, the latest first
            var all = (alone == true ? every.Where(x => x.Condition != "cited") : every).Select(x => (Row: x, Said: Kept(advice, x.String))).OrderBy(x => FitOrder(x.Said)).ToList();
            var page = all.Skip(Math.Max(0, skip ?? 0)).Take(Math.Clamp(limit ?? CitedAtOnce, 1, 200)).ToList();
            // an answer is shown only where the row is still what was asked about
            var now = await FitQuestionsAsync(p, store, [.. page.Where(x => x.Said is not null).Select(x => x.Row)], ct);
            return Results.Ok(new Wire.WorkDecidedList(all.Count, all.Sum(x => x.Row.Records),
                [.. page.Select(x => x.Said is { } said && now.TryGetValue(x.Row.String, out var q) && q.Hash == said.Hash ? x.Row with { Fit = new Wire.WorkFit(said.Fit, said.Why, said.Confidence, said.Model, said.By, said.At) } : x.Row)],
                every.Count(x => x.Condition != "cited"), every.Count(x => x.By is not null), alone == true, all.Count(x => x.Said is not null), all.Count(x => x.Said?.Fit == FitAdvisor.DoesNotFit)));
        })
        .Listed<Wire.WorkDecidedList>("ListDecidedByWork", WorkTitle, "What stands on a library's record of a name's own book, the latest first: what the rule for the one a work's record names decided (a name whole, or some of its records), and what a person decided at the desk as an entity holding the heading such a record names (`by` says who). A library's record can name the wrong person of a name: this is where a person reads what was done. `condition` is `cited` where the heading's own sources cite a title, otherwise the name rests on the library's word alone (`dated` by the rule, `alone` by a person); `alone=true` lists only those. `skip` and `limit` (50 unless said, 200 at most).");

        checks.MapGet("/work/questions", async (string project, int? skip, int? limit, bool? alone, bool? all, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, CancellationToken ct) =>
        {
            var (p, refused) = await ReadAsync(http, access, store, projects, project, ct);
            if (refused is not null) return refused;
            var rows = (await WorkRowsAsync(p!, store, ct)).Where(x => x.Heading is not null && (alone != true || x.Condition != "cited")).ToList();
            var advice = await store.GetFitAdviceAsync(p!.Project.Dataset, ct);
            var from = Math.Max(0, skip ?? 0);
            var most = Math.Clamp(limit ?? 50, 1, 200);
            var questions = new List<Wire.DeskQuestion>();
            long skipped = 0; long? next = null;
            // in chunks: the question of a row answered already is made only to see whether the row has changed since
            for (var at = from; at < rows.Count && questions.Count < most; at += 100)
            {
                var chunk = rows.Skip(at).Take(100).ToList();
                var made = await FitQuestionsAsync(p, store, chunk, ct);
                for (var i = 0; i < chunk.Count; i++)
                {
                    var row = chunk[i];
                    if (!made.TryGetValue(row.String, out var q)) continue;
                    if (all != true && Kept(advice, row.String) is { } said && said.Hash == q.Hash) { skipped++; continue; }
                    questions.Add(new Wire.DeskQuestion(row.String, row.Text, row.Field, q.Hash, q.Message, []));
                    if (questions.Count >= most) { if (at + i + 1 < rows.Count) next = at + i + 1; break; }
                }
            }
            return Results.Ok(new Wire.DeskQuestions(FitAdvisor.Instructions, FitAdvisor.SchemaJson(), questions, next, skipped));
        })
        .WithName("ListFitQuestions").WithTags("Checks").WithSummary("The fit questions of the names decided by a work's record, for a helper elsewhere")
        .WithDescription("For each name of the list above, one narrow question: does this work fit the heading the name was joined to (by what the heading was made from, the other works listed under it, its dates)? The very text: `system` (the instructions), `schema` (the shape of an answer: `fit` is `fits`, `does not fit` or `cannot tell`, with `why` and `confidence`) and each question's `user` (the card) with its `hash`. `alone=true` asks only of the names that rest on the library's word alone. In the list's own order from `skip`, up to `limit` (50 unless said, 200 at most); a name already answered, whose row has not changed since, is passed over unless `all`, and `skipped` counts them; `next` is the `skip` to go on from. Reads only; nothing is asked of anyone.")
        .Produces<Wire.DeskQuestions>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound);

        checks.MapPost("/work/answers", async (string project, Wire.DeskAnswers body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
        {
            var (pr, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Operator, ct);
            if (refused is not null) return refused;
            if (await Maintaining.RefusalAsync(jobs, runner, ct) is { } maintenance) return maintenance;
            if (string.IsNullOrWhiteSpace(body.Model)) return ProjectEndpoints.Refuse(StatusCodes.Status400BadRequest, "No model named", "Say in \"model\" what answered, as it is to be said on the list.");
            if (body.Answers is not { Count: > 0 and <= 200 }) return ProjectEndpoints.Refuse(StatusCodes.Status400BadRequest, "Between 1 and 200 answers", "Send between 1 and 200 answers in one call.");
            var p = (await projects.GetAsync(pr!.Dataset, ct))!;
            var by = ((Caller)http.Items[typeof(Caller)]!).Login!;
            var rows = (await WorkRowsAsync(p, store, ct)).Where(x => x.Heading is not null).GroupBy(x => x.String).ToDictionary(g => g.Key, g => g.First());
            var asked = await FitQuestionsAsync(p, store, [.. body.Answers.Select(a => a.StringId).Distinct().Where(rows.ContainsKey).Select(id => rows[id])], ct);
            var results = new List<Wire.DeskAnswerTaken>();
            foreach (var a in body.Answers)
            {
                if (!asked.TryGetValue(a.StringId, out var q)) { results.Add(new(a.StringId, false, "The name is not in the list now: it has been taken back or decided otherwise.")); continue; }
                if (!string.Equals(a.Hash, q.Hash, StringComparison.OrdinalIgnoreCase)) { results.Add(new(a.StringId, false, "The row has changed since this question was written out: the answer is to another question.")); continue; }
                if (FitAdvisor.Parse(q, a.Answer.GetRawText(), "file " + body.Model.Trim(), by, out var wrong) is not { } answer) { results.Add(new(a.StringId, false, wrong)); continue; }
                await store.PutFitAdviceAsync(p.Project.Dataset, a.StringId, System.Text.Json.JsonSerializer.Serialize(answer, FitJson), ct);
                results.Add(new(a.StringId, true, null));
            }
            return Results.Ok(new Wire.DeskAnswersTaken(results.Count(r => r.Kept), results));
        })
        .WithName("TakeFitAnswers").WithTags("Checks").WithSummary("Take a helper's fit answers made elsewhere")
        .WithDescription("Each answer is the JSON object the questions' `schema` describes, with the string's id and the `hash` of the question it answers. An answer is kept, in place of any before it, when its name is still in the list, its hash is that of the row as it stands now and its `fit` is one of the three; otherwise it is refused, with why, and the others are still taken. NOTHING IS DECIDED OR CHANGED by an answer: the list shows it on the row and puts what does not fit first, for a person to read and take back. For a project's operator; refused with 503 while the back end is in maintenance.")
        .Produces<Wire.DeskAnswersTaken>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        checks.MapPost("/work/take-back", (string project, Wire.StringNamed body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, async (p, who) =>
            {
                var (strings, records) = await new WorkRule(store, p.Reconciler).TakeBackAsync(p.Project.Dataset, body.String, ct);
                if (strings + records == 0) throw new InvalidOperationException("Nothing of that string stands by this rule now.");
                await store.AddNoteAsync(p.Project.Dataset, ReviewService.StringTarget(body.String), who, "Taken back: what the rule for the one a work's record names had decided of it.", ct);
                return new(strings > 0 ? "Taken back: the name waits at the desk as it did before the rule decided it." : $"Taken back: {records} record{(records == 1 ? "" : "s")} of the name, which wait{(records == 1 ? "s" : "")} with the rest of it at the desk.", null, false);
            }, ct))
        .Decided("TakeBackWorkDecision", "Take back what the rule decided of one name", "The name stands as it did before the rule decided it: waiting, or with nothing found. Where the rule decided only some of its records, those records' own decisions are closed. What a person has decided since is not touched. A note on the string says who took it back. `409` when nothing of the string stands by the rule.");

        checks.MapGet("/thin", async (string project, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, CancellationToken ct) =>
        {
            var (p, refused) = await ReadAsync(http, access, store, projects, project, ct);
            if (refused is not null) return refused;
            return Results.Ok(new Wire.ThinPlaceList(p!.Manifest.HomePlace, [.. (await p.Curation.ThinPlacesAsync(p.Project.Dataset, p.Manifest.HomePlace, ct)).Select(Of)]));
        })
        .Listed<Wire.ThinPlaceList>("ListThinPlaces", "Places that say too little", "A place none of whose identifiers is a gazetteer's or Wikidata's, so nothing the project holds says where it is, and whose name the gazetteer has.");

        checks.MapPost("/thin/give", (string project, Wire.RecordsToGive body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, async (p, who) =>
            {
                var pairs = (body.Give ?? []).Where(g => !string.IsNullOrWhiteSpace(g.Id) && !string.IsNullOrWhiteSpace(g.Uri)).Distinct().ToList();
                if (pairs.Count == 0) throw new ArgumentException("Tick a place, or choose a record on a row of several, first.");
                if (pairs.Count == 1)
                {
                    // one alone is refused as itself, so that a record held by another entity names its holder
                    var entity = await p.Curation.AddEquivalentAsync(p.Project.Dataset, pairs[0].Id, pairs[0].Uri, who, ct);
                    var record = await store.GetAuthorityAsync(pairs[0].Uri, ct);
                    return new($"\"{entity.Label}\" given the gazetteer's {record?.Label ?? pairs[0].Uri}{(record is not null && ReviewService.ChainOf(record) is { } chain ? " (" + chain + ")" : "")}. Its page can remove it.", Ref(entity), false);
                }
                var given = new List<string>(); var refused = new List<string>();
                foreach (var pair in pairs)
                {
                    try { given.Add((await p.Curation.AddEquivalentAsync(p.Project.Dataset, pair.Id, pair.Uri, who, ct)).Label ?? pair.Id); }
                    catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException or ArgumentException or IdentifierInUseException) { refused.Add(e.Message); }
                }
                return new($"{given.Count} place{S(given.Count)} given the gazetteer's record: {string.Join(", ", given)}.{(refused.Count > 0 ? " Not given: " + string.Join("; ", refused) + "." : "")} Each one's page can remove it.", null, false);
            }, ct))
        .Decided("GiveGazetteerRecords", "Give places the gazetteer's record of them", "Each pair is an entity and the record to add to its identifiers. One pair alone is refused as itself (409 with \"holder\" when another entity holds the record); of several, what could not be given is said and the rest still is.");

        checks.MapPost("/thin/none", (string project, Wire.EntityNamed body, HttpContext http, Access access, IAlignmentStore store, ProjectServices projects, IJobStore jobs, JobRunner runner, CancellationToken ct) =>
            ActAsync(http, access, store, projects, jobs, runner, project, async (p, who) =>
            {
                var entity = await store.GetEntityAsync(body.Id, ct);
                if (entity is null || entity.Dataset != p.Project.Dataset) throw new KeyNotFoundException("No such entity in this project.");
                await p.Curation.NoteAsync(p.Project.Dataset, body.Id, who, CurationService.NoGazetteerRecord + ": none of the records of its name is it.");
                return new($"\"{entity.Label}\" noted as in no gazetteer; it is off the list.", Ref(entity), false);
            }, ct))
        .Decided("NoGazetteerRecord", "Say no gazetteer record is this place", "A note is put on the entity and it leaves the list.");
    }
}
