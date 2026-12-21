using System.Text;
using LinkedArtNet.Agents;
using LinkedArtNet.ExamplesSite.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LinkedArtNet.ExamplesSite.Pages.Agents;

/// <summary>A column of agent strings read at once: one line each, the parts in a table, and the table as tab-separated text to take away.</summary>
[IgnoreAntiforgeryToken]
public class ManyModel(ExampleIndex index) : PageModel
{
    public const int MostLines = 500;

    [BindProperty] public string? Lines { get; set; }
    [BindProperty] public string Profile { get; set; } = "default";

    public IReadOnlyList<ParsedAgent> Results { get; private set; } = [];
    public int Dropped { get; private set; }
    public IReadOnlyList<AgentProfile> Profiles => AgentProfileCatalog.BuiltIn.Profiles.Values.OrderBy(p => p.Name == "default" ? "" : p.Name, StringComparer.Ordinal).ToList();

    public void OnGet(string? sample)
    {
        if (sample is null) return;
        Lines = string.Join("\n", IndexModel.Samples.Where(s => s.Profile is "dscribe" or "marc").Select(s => s.Text));
        Profile = "default";
        Read();
    }

    public void OnPost() => Read();

    private void Read()
    {
        if (!AgentProfileCatalog.BuiltIn.TryGet(Profile, out var profile)) { Profile = "default"; profile = AgentProfile.Default; }
        var lines = (Lines ?? "").Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).Select(l => l.Length > 500 ? l[..500] : l).ToList();
        Dropped = Math.Max(0, lines.Count - MostLines);
        var parser = IndexModel.ParserFor(profile, index.RepoRoot);
        Results = lines.Take(MostLines).Select(parser.Parse).ToList();
    }

    public static string DatesOf(ParsedAgent a) => a.Dates is { } d ? d.Canonical ?? "" : "";
    public static string RolesOf(ParsedAgent a) => string.Join("; ", a.Roles.Select(r => r.Label));

    /// <summary>The table as tab-separated text, for pasting into a spreadsheet.</summary>
    public string Tsv()
    {
        static string Cell(string? s) => (s ?? "").Replace('\t', ' ').Replace('\n', ' ');
        var sb = new StringBuilder("input\tkind\tname\tfamily name\tgiven names\tdisplay\thonorifics\tdate text\tdates\troles\tnationality\tqualifiers\tnot placed\tconfidence\n");
        foreach (var a in Results)
            sb.Append(Cell(a.Input)).Append('\t').Append(a.Kind.ToString().ToLowerInvariant()).Append('\t').Append(Cell(a.Name)).Append('\t').Append(Cell(a.FamilyName)).Append('\t')
              .Append(Cell(a.GivenNames)).Append('\t').Append(Cell(a.DisplayName)).Append('\t').Append(Cell(string.Join("; ", a.Honorifics))).Append('\t').Append(Cell(a.DateText)).Append('\t')
              .Append(Cell(DatesOf(a))).Append('\t').Append(Cell(RolesOf(a))).Append('\t').Append(Cell(string.Join("; ", a.Nationalities.Select(n => n.Label)))).Append('\t')
              .Append(Cell(string.Join("; ", a.Qualifiers))).Append('\t').Append(Cell(a.Unconsumed)).Append('\t').Append(a.Confidence.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)).Append('\n');
        return sb.ToString();
    }
}
