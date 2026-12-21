using System.Text;
using LinkedArtNet.ExamplesSite.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LinkedArtNet.ExamplesSite.Pages.Dates;

/// <summary>A column of dates read at once: one line each, the outer years in a table, and the table as tab-separated text to take away.</summary>
[IgnoreAntiforgeryToken]
public class ManyModel(DateClient client) : PageModel
{
    public const int MostLines = 300;

    [BindProperty] public string? Lines { get; set; }
    [BindProperty] public string Profile { get; set; } = "default";

    public IReadOnlyList<PlaygroundResult> Results { get; private set; } = [];
    public int Dropped { get; private set; }
    public IReadOnlyList<(string Name, string? Description)> Profiles => client.Profiles;

    public async Task OnGetAsync(string? sample, CancellationToken ct)
    {
        if (sample is null) return;
        Lines = string.Join("\n", IndexModel.Samples.Concat(["1606-1669", "12/03/1887", "banana"]));
        await ReadAsync(ct);
    }

    public Task OnPostAsync(CancellationToken ct) => ReadAsync(ct);

    private async Task ReadAsync(CancellationToken ct)
    {
        if (!Profiles.Any(p => p.Name.Equals(Profile, StringComparison.OrdinalIgnoreCase))) Profile = "default";
        var lines = (Lines ?? "").Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).Select(l => l.Length > 500 ? l[..500] : l).ToList();
        Dropped = Math.Max(0, lines.Count - MostLines);
        var results = new List<PlaygroundResult>();
        foreach (var line in lines.Take(MostLines))
            if (await client.ParseAsync(line, "auto", Profile, ct) is { } r) results.Add(r);
        Results = results;
    }

    /// <summary>A row to look at: not read, read in part, read with little confidence, or with words left over.</summary>
    public static bool Doubtful(PlaygroundResult r) => r.Status is not ("parsed" or "undated") || r.Confidence < 0.7 || r.Unconsumed is not null;

    public static string From(PlaygroundResult r) => r.Bars.Where(b => !b.OpenStart).Select(b => (long?)b.StartYear).Min()?.ToString() ?? "";
    public static string To(PlaygroundResult r) => r.Bars.Where(b => !b.OpenEnd).Select(b => (long?)b.EndYear).Max()?.ToString() ?? "";

    public string Tsv()
    {
        static string Cell(string? s) => (s ?? "").Replace('\t', ' ').Replace('\n', ' ');
        var sb = new StringBuilder("input\tstatus\tearliest year\tlatest year\tcanonical\tEDTF\tkind\tflags\tnot understood\tconfidence\tlook at\n");
        foreach (var r in Results)
            sb.Append(Cell(r.Input)).Append('\t').Append(r.Status).Append('\t').Append(From(r)).Append('\t').Append(To(r)).Append('\t').Append(Cell(r.Canonical)).Append('\t').Append(Cell(r.Edtf)).Append('\t')
              .Append(r.Kind).Append('\t').Append(Cell(string.Join("; ", r.Flags))).Append('\t').Append(Cell(r.Unconsumed)).Append('\t')
              .Append(r.Confidence.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)).Append('\t').Append(Doubtful(r) ? "yes" : "").Append('\n');
        return sb.ToString();
    }
}
