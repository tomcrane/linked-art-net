using System.Text.Json;
using LinkedArtNet.Agents;
using LinkedArtNet.Dates;
using LinkedArtNet.Dates.Realisation;
using LinkedArtNet.ExamplesSite.Services;
using LinkedArtNet.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LinkedArtNet.ExamplesSite.Pages.Agents;

/// <summary>One part of the reading, as the parser has it and as the visitor's own assistant has it.</summary>
public sealed record OwnAgentRow(string Part, string Parser, string Ai)
{
    public bool Same => string.Equals(Parser, Ai, StringComparison.OrdinalIgnoreCase);
}

/// <summary>What an assistant of the visitor's own answered for the same string, beside the parser's reading.</summary>
public sealed record OwnAgentReading(string? Error, IReadOnlyList<OwnAgentRow> Rows, double? Confidence, string? Rationale, string? AgentJson)
{
    public int Differences => Rows.Count(r => !r.Same);
}

/// <summary>The agent-string playground: one string in, the parts and the Linked Art Person or Group out. Parses in-process.</summary>
public class IndexModel(ExampleIndex index) : PageModel
{
    private static readonly Dictionary<string, AgentStringParser> Parsers = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, TimeSpanParser> DateParsers = new(StringComparer.OrdinalIgnoreCase);

    [BindProperty(SupportsGet = true)] public string? S { get; set; }
    [BindProperty(SupportsGet = true)] public string Profile { get; set; } = "default";
    /// <summary>The JSON an assistant of the visitor's own gave for the prompt, pasted back.</summary>
    [BindProperty(SupportsGet = true)] public string? Answer { get; set; }

    public ParsedAgent? Result { get; private set; }
    public string? AgentJson { get; private set; }
    public IReadOnlyList<AnatomyPart> Anatomy { get; private set; } = [];
    public IReadOnlyList<TimelineBar> Bars { get; private set; } = [];
    public string? Prompt { get; private set; }
    public OwnAgentReading? Own { get; private set; }
    public IReadOnlyList<AgentProfile> Profiles => AgentProfileCatalog.BuiltIn.Profiles.Values.OrderBy(p => p.Name == "default" ? "" : p.Name, StringComparer.Ordinal).ToList();

    public static readonly IReadOnlyList<(string Text, string Profile)> Samples =
    [
        ("Grierson, Herbert John Clifford [Sir, 1866-1960] (preface by)", "dscribe"),
        ("Ashworth, Mary [1958-] (editor)", "dscribe"),
        ("Royal Academy of Arts [1768-] (publisher)", "dscribe"),
        ("Leconte de Lisle, Charles Marie, 1818-1894", "marc"),
        ("Smith, John, active 1640-1660, ill.", "marc"),
        ("Dutch painter, 1606-1669", "ulan"),
        ("French illuminator, active mid-15th century", "ulan"),
        ("Smith; John (1900-1980); artist", "ead"),
        ("attributed to Rembrandt", "default"),
        ("Rembrandt and others", "default"),
    ];

    public void OnGet()
    {
        if (!AgentProfileCatalog.BuiltIn.TryGet(Profile, out var profile)) { Profile = "default"; profile = AgentProfile.Default; }
        if (string.IsNullOrWhiteSpace(S)) return;
        if (S.Length > 500) S = S[..500];
        Result = ParserFor(profile, index.RepoRoot).Parse(S);
        if (Result.HasName || Result.HasDates || Result.Nationalities.Count > 0) AgentJson = LinkedArtJson.Serialize(Result.ToActor());
        Anatomy = AgentAnatomy.Of(Result);
        Bars = BarsOf(Result.Dates);
        Prompt = OwnAi.AgentPrompt(S, profile);
        if (Answer is { Length: > 4000 }) Answer = Answer[..4000];
        Own = ReadOwn(Result, profile);
    }

    internal static AgentStringParser ParserFor(AgentProfile profile, string repoRoot)
    {
        lock (Parsers)
        {
            if (!Parsers.TryGetValue(profile.Name, out var parser))
            {
                var profilesDir = Path.Combine(repoRoot, "profiles");
                Parsers[profile.Name] = parser = new AgentStringParser(profile, Directory.Exists(profilesDir) ? ProfileCatalog.Load(profilesDir) : null);
            }
            return parser;
        }
    }

    private TimeSpanParser DatesFor(AgentProfile profile)
    {
        lock (DateParsers)
        {
            if (!DateParsers.TryGetValue(profile.DatesProfile, out var parser))
            {
                var profilesDir = Path.Combine(index.RepoRoot, "profiles");
                var dates = profile.DatesProfile is not ("default" or "") && Directory.Exists(profilesDir) && ProfileCatalog.Load(profilesDir).TryGet(profile.DatesProfile, out var found) ? found : ParseProfile.Default;
                DateParsers[profile.DatesProfile] = parser = new TimeSpanParser(dates, periods: LinkedArtNet.Dates.Periods.PeriodOSource.ForRepository(null));
            }
            return parser;
        }
    }

    private static IReadOnlyList<TimelineBar> BarsOf(TimeSpanParseResult? d)
    {
        var bars = new List<TimelineBar>();
        if (d is null) return bars;
        void Bar(string label, dynamic? ts)
        {
            if (ts is null) return;
            long? begin = ts.BeginOfTheBegin?.Year, end = ts.EndOfTheEnd?.Year;
            if (begin is null && end is null) return;
            bars.Add(TimelineBar.From(label, begin, (long?)ts.EndOfTheBegin?.Year, (long?)ts.BeginOfTheEnd?.Year, end));
        }
        Bar("span", d.TimeSpan); Bar("begin", d.Begin); Bar("end", d.End);
        return bars;
    }

    /// <summary>What the bars say in words: a life from birth to death, a body from its forming, or the years of activity.</summary>
    public string? LifeWords()
    {
        if (Result?.Dates is not { } d || Bars.Count == 0) return null;
        var begin = Bars.FirstOrDefault(b => b.Label == "begin"); var end = Bars.FirstOrDefault(b => b.Label == "end");
        var group = Result.Kind == AgentKind.Group;
        string Years(TimelineBar b) => b.StartYear == b.EndYear ? b.StartYear.ToString() : $"between {b.StartYear} and {b.EndYear}";
        if (begin is not null && end is not null)
        {
            var age = begin.StartYear == begin.EndYear && end.StartYear == end.EndYear && !group ? $", aged about {end.StartYear - begin.StartYear}" : "";
            return $"{(group ? "Formed" : "Born")} {Years(begin)}, {(group ? "dissolved" : "died")} {Years(end)}{age}.";
        }
        if (begin is not null) return $"{(group ? "Formed" : "Born")} {Years(begin)}; no {(group ? "end" : "death")} is given.";
        if (end is not null) return $"{(group ? "Dissolved" : "Died")} {Years(end)}; no {(group ? "beginning" : "birth")} is given.";
        var span = Bars[0];
        return d.Kind == ResultKind.Floruit ? $"Active {Years(span)}: when they worked, not when they lived." : $"Dated {Years(span)}, with nothing to say whether that is a life or a working period.";
    }

    public (long Start, long End) Axis()
    {
        var start = Bars.Min(b => b.StartYear); var end = Bars.Max(b => b.EndYear);
        var pad = Math.Max(2, (end - start) / 8);
        return (start - pad, end + pad);
    }

    public (double Left, double Width) Place(long start, long end)
    {
        var (lo, hi) = Axis();
        double range = hi - lo;
        var left = Math.Clamp((start - lo) / range * 100, 0, 99.5);
        var width = Math.Max(0.5, (end - start) / range * 100);
        return (left, Math.Min(width, 100 - left));
    }

    /// <summary>
    /// Where to look for who this is. The parser knows no one: it reads what the string says. Putting an identity to the name is a
    /// search of the authority files, linked here with the name filled in.
    /// </summary>
    public IReadOnlyList<(string Where, string Url)> Lookups()
    {
        if (Result is not { HasName: true } r) return [];
        var name = Uri.EscapeDataString(r.SortName ?? r.Name!);
        var natural = Uri.EscapeDataString(r.DisplayName ?? r.Name!);
        var list = new List<(string, string)>
        {
            ("Library of Congress names", $"https://id.loc.gov/search/?q={name}&q=cs%3Ahttp%3A%2F%2Fid.loc.gov%2Fauthorities%2Fnames"),
            ("Wikidata", $"https://www.wikidata.org/w/index.php?search={natural}&ns0=1"),
        };
        if (r.Kind != AgentKind.Group || r.Roles.Count > 0) list.Add(("Getty ULAN", $"https://www.getty.edu/vow/ULANServlet?english=Y&find={natural}&role=&page=1&nation="));
        return list;
    }

    /// <summary>
    /// The pasted answer beside the parser's reading, part by part. Its date words are read by the dates parser, as the parser's own
    /// are, and its roles looked up in the same table, so a difference is a difference of reading and not of wording.
    /// </summary>
    private OwnAgentReading? ReadOwn(ParsedAgent parsed, AgentProfile profile)
    {
        var (json, error) = OwnAi.Read(Answer);
        if (error is not null) return new OwnAgentReading(error, [], null, null, null);
        if (json is not { } j) return null;
        var tables = AgentTables.Default;
        var kind = OwnAi.Text(j, "kind")?.ToLowerInvariant() switch { "person" => AgentKind.Person, "group" => AgentKind.Group, _ => AgentKind.Unknown };
        string? Cut(string? s) => s is { Length: > 300 } ? s[..300] : s;
        var name = Cut(OwnAi.Text(j, "name")); var family = Cut(OwnAi.Text(j, "familyName")); var given = Cut(OwnAi.Text(j, "givenNames"));
        var display = Cut(OwnAi.Text(j, "displayName")) ?? (family is not null && given is not null ? $"{given} {family}" : name);
        var honorifics = OwnAi.Texts(j, "honorifics");
        var dateText = Cut(OwnAi.Text(j, "dates"));
        var dates = dateText is null ? null : DatesFor(profile).Parse(dateText, Intent.Pair);
        var roles = new List<AgentRole>();
        if (j.TryGetProperty("roles", out var rs) && rs.ValueKind == JsonValueKind.Array)
            foreach (var item in rs.EnumerateArray().Take(12))
            {
                var text = item.ValueKind == JsonValueKind.String ? item.GetString() : item.ValueKind == JsonValueKind.Object ? OwnAi.Text(item, "text") : null;
                if (string.IsNullOrWhiteSpace(text)) continue;
                var said = item.ValueKind == JsonValueKind.Object && item.TryGetProperty("occupation", out var o) && o.ValueKind is JsonValueKind.True or JsonValueKind.False ? o.GetBoolean() : (bool?)null;
                roles.Add(tables.TryRole(text, out var entry) ? new AgentRole(text.Trim(), entry.Label, entry.AatUri, said ?? entry.IsOccupation) : new AgentRole(text.Trim(), text.Trim(), null, said ?? false));
            }
        var nationalities = OwnAi.Texts(j, "nationalities").Select(n => tables.TryNationality(n, out var e) ? new AgentNationality(n, e.Label, e.AatUri) : new AgentNationality(n, n, null)).ToList();
        var qualifiers = OwnAi.Texts(j, "qualifiers").Select(q => Enum.TryParse<AgentQualifier>(q, true, out var v) ? v : (AgentQualifier?)null).Where(q => q is not null).Select(q => q!.Value).ToHashSet();
        var unplaced = Cut(OwnAi.Text(j, "unplaced"));
        var rationale = OwnAi.Text(j, "rationale") is { Length: > 600 } long_ ? long_[..600] : OwnAi.Text(j, "rationale");

        var ai = new ParsedAgent(parsed.Input, parsed.Profile, kind, name, family, given, family is not null && given is not null ? $"{family}, {given}" : name, display,
            honorifics, dateText, dates, roles, nationalities, qualifiers, unplaced, OwnAi.Number(j, "confidence") ?? 0, []);

        static string List(IEnumerable<string> items) => string.Join(", ", items.Select(i => i.Trim()).OrderBy(i => i, StringComparer.OrdinalIgnoreCase));
        static string Roles(ParsedAgent a) => List(a.Roles.Select(r => r.Label + (r.IsOccupation ? "" : " (for this record)")));
        static string Dates(ParsedAgent a) => a.Dates is { } d ? d.Canonical ?? d.Status.ToString().ToLowerInvariant() : "";
        var rows = new List<OwnAgentRow>
        {
            new("Kind", parsed.Kind.ToString().ToLowerInvariant(), ai.Kind.ToString().ToLowerInvariant()),
            new("Name", parsed.Name ?? "", ai.Name ?? ""),
            new("Family name", parsed.FamilyName ?? "", ai.FamilyName ?? ""),
            new("Given names", parsed.GivenNames ?? "", ai.GivenNames ?? ""),
            new("Honorifics", List(parsed.Honorifics), List(ai.Honorifics)),
            new("Dates, as read by the dates parser", Dates(parsed), Dates(ai)),
            new("Roles", Roles(parsed), Roles(ai)),
            new("Nationality", List(parsed.Nationalities.Select(n => n.Label)), List(ai.Nationalities.Select(n => n.Label))),
            new("Qualifiers", List(parsed.Qualifiers.Select(q => q.ToString())), List(ai.Qualifiers.Select(q => q.ToString()))),
            new("Not placed", parsed.Unconsumed ?? "", ai.Unconsumed ?? ""),
        };
        rows.RemoveAll(r => r.Parser.Length == 0 && r.Ai.Length == 0);
        var differs = rows.Any(r => !r.Same);
        return new OwnAgentReading(null, rows, OwnAi.Number(j, "confidence"), rationale, differs && (ai.HasName || ai.HasDates) ? LinkedArtJson.Serialize(ai.ToActor()) : null);
    }

    /// <summary>A name the code uses, as words: "WorkshopOf" is "workshop of", "BirthDeath" is "birth and death".</summary>
    public static string Words(string name) => name switch
    {
        "BirthDeath" => "birth and death", "FormationDissolution" => "formed and dissolved", "Floruit" => "active", "Single" => "one date",
        _ => System.Text.RegularExpressions.Regex.Replace(name, "(?<=[a-z])(?=[A-Z])", " ").ToLowerInvariant(),
    };

    public string CSharp()
    {
        var profile = Profile == "default" ? "" : $"AgentProfileCatalog.BuiltIn.Get(\"{Profile}\")";
        return $"var parsed = new AgentStringParser({profile}).Parse({Quote(S ?? "")});\n" +
               (Result is { Kind: AgentKind.Group } ? "var group = parsed.ToGroup(\"https://example.org/group/1\");" : "var person = parsed.ToPerson(\"https://example.org/person/1\");");
    }

    private static string Quote(string s) => "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
}
