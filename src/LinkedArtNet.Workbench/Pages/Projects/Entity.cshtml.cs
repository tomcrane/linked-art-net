using System.Net;
using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Workbench.Services;
using Microsoft.AspNetCore.Mvc;

namespace LinkedArtNet.Workbench.Pages.Projects;

/// <summary>
/// One entity: what it stands for, what it is aligned to, and what a person may do to it. Behind the API (piece 3 of the
/// split): the back end answers with everything the page shows, and each button is one call to it.
/// </summary>
public sealed class EntityModel(IAlignmentApi api) : BackendProjectPageModel(api)
{
    [BindProperty(SupportsGet = true)] public string Id { get; set; } = "";
    [BindProperty(SupportsGet = true)] public string? Merge { get; set; }
    /// <summary>The entity that already holds an identifier just refused here (doc 12 section 13, item 3): listed alone under Merge, so the merge is one click.</summary>
    [BindProperty(SupportsGet = true)] public string? Held { get; set; }
    /// <summary>A search of the local indexes for a record to add as an identifier (the desk, 2026-10-26: a Wikidata record seen under the desk's "Something else" could not be found again here).</summary>
    [BindProperty(SupportsGet = true)] public string? Find { get; set; }

    public EntityDetail View { get; private set; } = null!;
    /// <summary>What the entity's identifiers link to at one step, from the store alone; null when it has no identifier or the back end could not say.</summary>
    public EntityPulled? Linked { get; private set; }
    public IReadOnlyList<EntitySummary> MergeCandidates { get; private set; } = [];
    public IReadOnlyList<AuthorityFound> Found { get; private set; } = [];
    /// <summary>The entity's identifiers, out of their sets.</summary>
    public IEnumerable<HeldIdentifier> Identifiers => View.IdentifierSets.SelectMany(s => s.Identifiers);
    /// <summary>The first cached picture among the sources, for the top of the page.</summary>
    public SourcePicture? Picture => View.Sources.Select(s => s.Pulled?.Picture).FirstOrDefault(p => p?.ThumbUrl is not null);
    public IReadOnlyList<string> Classes => EntityClasses.All;
    public string? Message { get; private set; }

    /// <summary>Where on the workbench a check's word on this entity is decided, and what the link says.</summary>
    public (string Href, string Action) Where(OnCheck hit) => hit.Check switch
    {
        "away" => ($"/p/{Dataset}/checks?mend={Uri.EscapeDataString(View.Id)}", "Decide…"),
        "duplicates" when hit.Entities is { Count: 2 } pair => ($"/p/{Dataset}/merge?from=duplicates&ids={Uri.EscapeDataString(pair[0] + "," + pair[1])}", "Compare…"),
        _ => ($"/p/{Dataset}/checks?check={Uri.EscapeDataString(hit.Check)}", "Open the check"),
    };

    public async Task<IActionResult> OnGetAsync(string? message = null)
    {
        var ct = HttpContext.RequestAborted;
        Message = message ?? TakeFlash();
        try { View = await Api.EntityAsync(Reviewer, Dataset, Id, ct); }
        catch (AlignmentApiException said) when (said.Status is HttpStatusCode.NotFound or HttpStatusCode.BadRequest) { return NotFound(); }
        if (Identifiers.Any() && !View.Compound)
            try { Linked = await Api.EntityPulledAsync(Reviewer, Dataset, View.Id, ct); } catch (AlignmentApiException) { }
        if (!string.IsNullOrWhiteSpace(Held) && await HolderAsync(Held, ct) is { } holder && holder.Id != View.Id)
            MergeCandidates = [holder];
        else if (!string.IsNullOrWhiteSpace(Merge))
            MergeCandidates = [.. (await Api.EntitiesAsync(Reviewer, Dataset, q: Merge, limit: 20, clues: true, ct: ct)).Items.Where(e => e.Id != View.Id).OrderByDescending(e => e.Class == View.Class ? 1 : 0)]; // its own kind first
        if (!string.IsNullOrWhiteSpace(Find))
            Found = [.. (await Api.AuthoritySearchAsync(Reviewer, Dataset, Find, 12, ct)).Where(r => Identifiers.All(q => q.Uri != r.Uri))];
        return Page();
    }

    /// <summary>The entity that holds an identifier, as a candidate to merge into.</summary>
    private async Task<EntitySummary?> HolderAsync(string id, CancellationToken ct)
    {
        try
        {
            var h = await Api.EntityAsync(Reviewer, Dataset, id, ct);
            return new(h.Id, h.Label, h.Class, h.Status, h.OtherLabels, h.Dates, [.. h.IdentifierSets.SelectMany(s => s.Identifiers).Select(q => new EntityIdentifier(q.Source, q.Uri))], h.Compound, h.MergedInto, null, h.Strings.Count);
        }
        catch (AlignmentApiException said) when (said.Status == HttpStatusCode.NotFound) { return null; }
    }

    public Task<IActionResult> OnPostLabelAsync(string id, string label) => Act(id, "label", new LabelChange(id, label ?? ""));
    public Task<IActionResult> OnPostNameAsideAsync(string id, string name, bool aside) => Act(id, "name-aside", new NameAside(id, name ?? "", aside));
    /// <summary>How this entity named in a role is written in the output: "maker", "subject", or empty to leave it to the profile.</summary>
    public Task<IActionResult> OnPostRoleAsAsync(string id, string role, string? written) => Act(id, "role-as", new RoleAs(id, role ?? "", string.IsNullOrEmpty(written) ? null : written));
    public Task<IActionResult> OnPostClassAsync(string id, string cls) => Act(id, "class", new ClassChange(id, cls ?? ""));
    /// <summary>The queued strings ticked on the page are this entity: each decided as the same, as its own card's "Same as" does.</summary>
    public Task<IActionResult> OnPostTheseTooAsync(string id, long[]? strings) => Act(id, "same-as", new StringsOfEntity(id, strings ?? []));
    public Task<IActionResult> OnPostAddEquivalentAsync(string id, string uri) => Act(id, "identifiers", new IdentifierToAdd(id, uri ?? ""));
    /// <summary>A set of identifiers removed as one (the owner, 2026-11-13: a wrong Wikidata item goes with the VIAF number it gave), each removal noted as any other.</summary>
    public Task<IActionResult> OnPostRemoveEquivalentsAsync(string id, string[]? uris) => Act(id, "identifiers/remove", new IdentifiersToRemove(id, uris ?? []));
    public Task<IActionResult> OnPostRemoveEquivalentAsync(string id, string uri) => Act(id, "identifiers/remove", new IdentifiersToRemove(id, [uri]));
    public Task<IActionResult> OnPostConfirmAsync(string id, string? note) => Act(id, "confirm", new Confirmation(id, note));
    public Task<IActionResult> OnPostNoteAsync(string id, string text) => Act(id, "notes", new NoteToAdd(id, text ?? ""));
    public Task<IActionResult> OnPostReopenAsync(string id, long[]? strings) => Act(id, "reopen", new StringsOfEntity(id, strings ?? []));
    public Task<IActionResult> OnPostMergeAsync(string id, string survivor, string? cls) => Act(id, "merge", new MergeInto(id, survivor, cls));
    /// <summary>"Pull in": every identifier with a fetcher, or the one given; the message says which answered and which did not.</summary>
    public Task<IActionResult> OnPostPullAsync(string id, string? uri) => Act(id, "pull", new PullFrom(id, uri));
    public Task<IActionResult> OnPostReportDealtAsync(string id) => Act(id, "report-dealt", new EntityNamed(id));

    /// <summary>One act asked of the back end; what it says was done, or why it was not, is the next page's message, on the entity that now stands.</summary>
    private async Task<IActionResult> Act(string id, string act, object body)
    {
        try
        {
            var done = await Api.EntityActAsync(Reviewer, Dataset, act, body, HttpContext.RequestAborted);
            return Flash(done.Said, new { dataset = Dataset, id = done.Id });
        }
        catch (AlignmentApiException said) when (said.Holder is not null) { return Flash(said.Message, new { dataset = Dataset, id, held = said.Holder }); }
        catch (AlignmentApiException said) when (said.Status is HttpStatusCode.NotFound or HttpStatusCode.Conflict or HttpStatusCode.BadRequest or HttpStatusCode.ServiceUnavailable) { return Flash(said.Message, new { dataset = Dataset, id }); }
    }
}
