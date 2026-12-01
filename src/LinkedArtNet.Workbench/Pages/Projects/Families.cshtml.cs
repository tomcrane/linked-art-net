using LinkedArtNet.Alignment.Reconciliation;
using LinkedArtNet.Workbench.Services;
using Microsoft.AspNetCore.Mvc;

namespace LinkedArtNet.Workbench.Pages.Projects;

/// <summary>
/// The families among the project's names of bodies: names that hold the same core word or phrase, found from the strings alone
/// (the owner, 2026-12-01: house rules "would almost emerge from an initial-stage parse of all the strings"). A stage before the
/// reconcile: a person sees a family's names, their records and where those were published, and says what the family is. This
/// page shows; what a person may say of a family is not yet built.
/// </summary>
public sealed class FamiliesModel(ProjectServices services, ProjectAccess access) : ProjectPageModel(services, access)
{
    public const int PageSize = 50;

    /// <summary>The family to show whole, by any of its seeds.</summary>
    [BindProperty(SupportsGet = true)] public string? Seed { get; set; }
    [BindProperty(SupportsGet = true)] public int Skip { get; set; }

    public IReadOnlyList<string> Fields { get; private set; } = [];
    public IReadOnlyList<Family> All { get; private set; } = [];
    public Family? One { get; private set; }
    public string? PlaceField { get; private set; }
    /// <summary>For the family shown whole: where the records of each name were published, the place of most records first.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<(string Place, int Records)>> Places { get; private set; } = new Dictionary<string, IReadOnlyList<(string, int)>>();

    public async Task OnGetAsync()
    {
        var ct = HttpContext.RequestAborted;
        var (bodies, others) = FamilyFields.Of(Project.Manifest);
        Fields = bodies.Select(Project.Manifest.FieldName).ToList();
        All = Families.Find(await Services.Store.StringsWithRecordsAsync(Dataset, bodies, ct), await Services.Store.StringTextsAsync(Dataset, others, ct));
        if (string.IsNullOrWhiteSpace(Seed)) return;
        var wanted = string.Join(' ', Families.Fold(Seed));
        One = All.FirstOrDefault(f => f.Seeds.Contains(wanted));
        PlaceField = FamilyFields.PlaceField(Project.Manifest);
        if (One is null || PlaceField is null) return;
        var owner = One.Names.SelectMany(n => n.StringIds.Select(id => (id, n.Folded))).ToDictionary(x => x.id, x => x.Folded);
        var rows = await Services.Store.FieldOfRecordsAsync(owner.Keys.ToList(), PlaceField, ct);
        Places = rows.GroupBy(r => owner[r.StringId], StringComparer.Ordinal).ToDictionary(g => g.Key,
            g => (IReadOnlyList<(string, int)>)g.GroupBy(r => r.Value, StringComparer.Ordinal).Select(v => (v.Key, v.Sum(x => x.Records))).OrderByDescending(v => v.Item2).ThenBy(v => v.Key, StringComparer.Ordinal).ToList(), StringComparer.Ordinal);
    }
}
