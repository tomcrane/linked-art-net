using System.Text.RegularExpressions;

namespace LinkedArtNet.Alignment.Reconciliation;

/// <summary>
/// The country a body's heading names ("Stationery Office (Great Britain)", "Richmond (N.Z.). Borough Council", "Ireland. Stationery
/// Office"), and whether a place, by the chain of places above it, is in that country. For a CAUTION on a card and never a rule (the
/// owner's word, 2026-12-15, after a count: of 144 rule-decided bodies on such a heading two stood on another country's body by their
/// records' places, and a body named as author is often published abroad, rightly). The countries and their other names in the place
/// index are from my own knowledge (Claude), not from a source: a country not listed gives no caution.
/// </summary>
public static partial class HeadingCountry
{
    private static readonly (string Country, string[] Written, string[] InChain, string[] NotInChain)[] Known =
    [
        ("Great Britain", ["Great Britain"], ["England", "Scotland", "Wales"], []),
        ("Northern Ireland", ["Northern Ireland"], ["Northern Ireland"], []),
        ("Ireland", ["Ireland"], ["Ireland", "Éire"], ["Northern Ireland"]),
        ("England", ["England"], ["England"], []),
        ("Scotland", ["Scotland"], ["Scotland"], []),
        ("Wales", ["Wales"], ["Wales"], []),
        ("the United States", ["U.S.", "United States"], ["United States"], []),
        ("New Zealand", ["N.Z.", "New Zealand"], ["New Zealand"], []),
        ("Australia", ["Australia"], ["Australia"], []),
        ("Canada", ["Canada"], ["Canada"], []),
        ("France", ["France"], ["France"], []),
        ("Germany", ["Germany"], ["Germany", "Deutschland"], []),
        ("Italy", ["Italy"], ["Italy", "Italia"], []),
        ("the Netherlands", ["Netherlands"], ["Netherlands", "Nederland"], []),
        ("Spain", ["Spain"], ["Spain", "España"], []),
        ("India", ["India"], ["India"], []),
        ("South Africa", ["South Africa"], ["South Africa"], []),
    ];

    [GeneratedRegex(@"\(([^()]+)\)")] private static partial Regex Parenthetical();

    /// <summary>The country a heading names: in a parenthetical, or as the jurisdiction it opens with ("Ireland. Stationery Office"). Null when it names none known here.</summary>
    public static string? Of(string? heading)
    {
        if (string.IsNullOrWhiteSpace(heading)) return null;
        foreach (Match m in Parenthetical().Matches(heading))
            foreach (var k in Known)
                if (k.Written.Contains(m.Groups[1].Value.Trim(), StringComparer.Ordinal)) return k.Country;
        var opens = heading.Split(". ", 2)[0].Trim();
        return heading.Contains(". ", StringComparison.Ordinal) ? Known.FirstOrDefault(k => k.Written.Contains(opens, StringComparer.Ordinal)).Country : null;
    }

    /// <summary>Whether a place is in the country, by the place's own name and the chain above it ("Dublin, Ireland, Europe, World").</summary>
    public static bool Inside(string country, string chain)
    {
        var k = Known.FirstOrDefault(x => x.Country == country);
        if (k.Country is null) return true;
        var parts = chain.Split(',').Select(x => x.Trim()).ToList();
        return parts.Any(x => k.InChain.Contains(x, StringComparer.OrdinalIgnoreCase)) && !parts.Any(x => k.NotInChain.Contains(x, StringComparer.OrdinalIgnoreCase));
    }

    /// <summary>The caution, or null: the heading names a country and more of the records whose place is known were published outside it than in it.</summary>
    public static string? Caution(string? heading, IReadOnlyList<(string Place, string? Chain, int Records)> places)
    {
        if (Of(heading) is not { } country) return null;
        var known = places.Where(p => p.Chain is not null).ToList();
        var outside = known.Where(p => !Inside(country, p.Chain!)).OrderByDescending(p => p.Records).ToList();
        int total = known.Sum(p => p.Records), n = outside.Sum(p => p.Records);
        if (n == 0 || n * 2 <= total) return null;
        return $"This heading names {country}. {n} of the {total} record{(total == 1 ? "" : "s")} whose place of publication is known {(n == 1 ? "was" : "were")} published elsewhere: {string.Join(", ", outside.Take(3).Select(p => $"{p.Place} ({p.Records})"))}.";
    }
}
