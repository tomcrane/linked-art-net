using System.Text.Json;
using System.Text.RegularExpressions;

namespace LinkedArtNet.Alignment.Authorities;

/// <summary>A person or body a source's record of a work names as having made it: the work, and the agent by the address of its name record.</summary>
public sealed record WorkContributor(string WorkUri, string? WorkTitle, string AgentUri, string? AgentLabel);

/// <summary>
/// The Library of Congress's records of WORKS, asked by a title: who it names as the work's contributors (the owner, 2026-12-01, at
/// "Hill, J W (author)" of "The history and treasures of Windsor Castle": "I had no evidence of the B - Barrington part of the name
/// from our local data"; the work's record at id.loc.gov names "Hill, B. J. W. (Barrington Julian Warren)", and nothing a name search
/// could do would have reached him). Asked on demand, not loaded: there are tens of millions of works. The service asks no key; its
/// robots.txt asks three seconds between calls (kept by the owner's 2024 code, and here).
/// CREDIT: id.loc.gov, the Library of Congress Linked Data Service (BIBFRAME works and their contributions).
/// </summary>
public sealed class LocWorks(HttpClient? http = null)
{
    private static readonly HttpClient Shared = Make();
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static DateTime _last = DateTime.MinValue;
    /// <summary>The pause between calls the service asks for.</summary>
    public static TimeSpan Pause { get; set; } = TimeSpan.FromSeconds(3);
    private readonly HttpClient _http = http ?? Shared;

    private static HttpClient Make()
    {
        var c = new HttpClient { Timeout = TimeSpan.FromSeconds(40) };
        c.DefaultRequestHeaders.UserAgent.ParseAdd("linked-art-alignment/0.1"); // a general name: nothing of the project or its owner goes out
        return c;
    }

    /// <summary>A record's title as it is asked: what stands before the subtitle (" : "), the statement of responsibility (" / "), a parallel title (" = ") or a dash, without brackets and quotation marks.</summary>
    public static string MainTitle(string? title)
    {
        var t = Regex.Split(title ?? "", @"\s[:/=]\s|\s-\s")[0].Trim().Trim('[', ']', '.', ' ');
        return Regex.Replace(t, "[\"“”]", "");
    }

    /// <summary>Lower case, everything that is not a letter or a digit a space: two titles are compared so.</summary>
    public static string Plain(string? text) => Regex.Replace((text ?? "").ToLowerInvariant(), @"[^\p{L}\p{Nd}]+", " ").Trim();

    /// <summary>
    /// Whether a work's line ("Hill, B. J. W. The history and treasures of Windsor Castle") is of the record's own title: the main
    /// title, whole and in order, within it. A containment and no more: "&amp;" is not "and", a leading article counts, and a short
    /// title is loose (the first trial took a search's first works unchecked and offered Edward Gordon Craig's letters for a life of
    /// him by another Craig).
    /// </summary>
    public static bool IsOf(string mainTitle, string? workLine) => Plain(mainTitle) is { Length: > 0 } want && Plain(workLine).Contains(want, StringComparison.Ordinal);

    /// <summary>
    /// Whether a work the lookup kept is the record's own book, by what its line says AFTER the main title. The lookup asks for the
    /// title to its colon and keeps a work whose line holds it anywhere, so a short main title brought other books: "Tom Hunter : the
    /// way home" was given "Hunter, Tom. Tom Hunter, working in the coal mines", "Glenn Brown : etchings (portraits)" a history of the
    /// United States Capitol by another Glenn Brown, and "Matthew Darbyshire" a gynaecologist whose heading holds those two names (the
    /// owner at "Views of nature", and the Opus read of 2026-12-12: 12 unrelated works in 150 cards). LoC's lines carry subtitles
    /// (trial calls of 2026-12-12), so: the line may end at the main title, or go on with the record's own subtitle, or with dates
    /// alone; a line that goes on with anything else is another book. Counted over pmc-2026's 9,914 pairs of record and work that day:
    /// 3,433 go on with something else, and 1,107 go on where the record has no subtitle. Applied where the kept works are READ, so
    /// nothing asked of the service is thrown away.
    /// </summary>
    public static bool IsOfRecord(string? recordTitle, string? workLine)
    {
        var main = Plain(MainTitle(recordTitle));
        if (main.Length == 0) return false;
        var line = " " + Plain(workLine) + " ";
        var at = line.LastIndexOf(" " + main + " ", StringComparison.Ordinal);
        if (at < 0) return false;
        var rest = line[(at + main.Length + 1)..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (rest.Length == 0 || rest.All(w => w.All(char.IsDigit))) return true;
        var whole = Regex.Split(recordTitle ?? "", @"\s/\s")[0];
        var parts = Regex.Split(whole, @"\s[:=]\s|\s-\s");
        var sub = parts.Length > 1 ? Plain(string.Join(' ', parts[1..])).Split(' ', StringSplitOptions.RemoveEmptyEntries) : [];
        if (sub.Length == 0) return false;
        var lead = sub.Take(3).ToArray();
        return rest.Take(lead.Length).SequenceEqual(lead);
    }

    /// <summary>
    /// Whether a contributor's heading may be the person a catalogue's string names: the same surname, and the string's first forename
    /// or initial among the heading's ("Hill, J W" and "Hill, B. J. W. (Barrington Julian Warren)"; "Newman, Lindsay" and "Newman, L. M.
    /// (Lindsay Mary)"; not "Shepard, Minette" and "Shepard, Ernest H.", whose war the book is: the second trial's one wrong answer).
    /// </summary>
    public static bool MayBe(string stringName, string? heading)
    {
        static (string Family, List<char> Initials) Parts(string name)
        {
            var comma = name.IndexOf(',');
            if (comma <= 0) return ("", []);
            var family = Regex.Replace(name[..comma].ToLowerInvariant(), @"[^\p{L}]", "");
            var given = Regex.Replace(name[(comma + 1)..], @",\s*(\d|active|approximately|-).*$", ""); // the dates of a heading
            var initials = Regex.Matches(given, @"\p{L}+").Select(m => char.ToLowerInvariant(m.Value[0])).ToList();
            return (family, initials);
        }
        var (f1, i1) = Parts(stringName);
        var (f2, i2) = Parts(heading ?? "");
        return f1.Length > 1 && f1 == f2 && i1.Count > 0 && i2.Contains(i1[0]);
    }

    /// <summary>The contributors of the works whose title is this record's: asked of the service, a pause before each call. Empty for a title too short to ask (one word).</summary>
    public async Task<(int Works, IReadOnlyList<WorkContributor> Contributors)> ContributorsAsync(string? recordTitle, CancellationToken ct = default)
    {
        var title = MainTitle(recordTitle);
        if (Plain(title).Split(' ', StringSplitOptions.RemoveEmptyEntries).Length < 2) return (0, []);
        var search = await GetAsync($"https://id.loc.gov/search/?q={Uri.EscapeDataString("\"" + title + "\"")}&q={Uri.EscapeDataString("cs:http://id.loc.gov/resources/works")}&format=json", ct);
        if (search is null) return (0, []);
        var works = new List<(string Uri, string? Line)>();
        Entries(search.RootElement, works);
        var found = new List<WorkContributor>();
        var own = works.Where(w => IsOf(title, w.Line)).Take(4).ToList();
        foreach (var (uri, line) in own)
        {
            var work = await GetAsync(uri.Replace("http://", "https://", StringComparison.Ordinal) + ".json", ct);
            if (work is null || work.RootElement.ValueKind != JsonValueKind.Array) continue;
            var labels = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var node in work.RootElement.EnumerateArray())
                if (node.TryGetProperty("@id", out var id) && node.TryGetProperty("http://www.w3.org/2000/01/rdf-schema#label", out var l) && l.ValueKind == JsonValueKind.Array && l.GetArrayLength() > 0
                    && l[0].TryGetProperty("@value", out var v)) labels[id.GetString()!] = v.GetString() ?? "";
            foreach (var node in work.RootElement.EnumerateArray())
            {
                if (!node.TryGetProperty("@type", out var types) || !types.EnumerateArray().Any(t => t.GetString()?.EndsWith("/Contribution", StringComparison.Ordinal) == true)) continue;
                if (!node.TryGetProperty("http://id.loc.gov/ontologies/bibframe/agent", out var agents)) continue;
                foreach (var a in agents.EnumerateArray())
                {
                    if (!a.TryGetProperty("@id", out var aid) || aid.GetString() is not { } agent || !agent.Contains("/rwo/agents/", StringComparison.Ordinal)) continue;
                    // the page of the person or body itself is its name authority's record
                    var name = agent.Replace("/rwo/agents/", "/authorities/names/", StringComparison.Ordinal).Replace("https://", "http://", StringComparison.Ordinal);
                    if (found.All(x => x.WorkUri != uri || x.AgentUri != name)) found.Add(new WorkContributor(uri, line, name, labels.GetValueOrDefault(agent)));
                }
            }
        }
        return (own.Count, found);
    }

    /// <summary>
    /// The titles of the works the service lists under a heading (2026-12-19, for a reviewer who asks for more about a candidate):
    /// one search for the heading as written among the works, a work's line being the heading and then its title. Null where the
    /// service did not answer; the titles as they stand after the heading, a dozen at most.
    /// </summary>
    public async Task<IReadOnlyList<string>?> WorksOfAsync(string heading, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(heading)) return [];
        var search = await GetAsync($"https://id.loc.gov/search/?q={Uri.EscapeDataString("\"" + heading.Trim() + "\"")}&q={Uri.EscapeDataString("cs:http://id.loc.gov/resources/works")}&format=json", ct);
        if (search is null) return null;
        var works = new List<(string Uri, string? Line)>();
        Entries(search.RootElement, works);
        return TitlesUnder(heading, works.Select(w => w.Line));
    }

    /// <summary>Of works' lines, those that begin with the heading, as their titles: "Barker, Hannah, 1967- Newspapers, politics and English society" gives the title alone.</summary>
    public static IReadOnlyList<string> TitlesUnder(string heading, IEnumerable<string?> lines)
    {
        var lead = heading.Trim().TrimEnd('.');
        return [.. lines.OfType<string>().Where(l => l.StartsWith(lead, StringComparison.OrdinalIgnoreCase) && l.Length > lead.Length + 2 && l[lead.Length] is '.' or ' '
                // a heading that ends in a name ends its line's lead with a full stop: "Read, Peter G. Gemmology" is another's
                && (l[lead.Length] == '.' || lead[^1] is '-' or ')' || char.IsDigit(lead[^1]))
                // a namesake's line goes on with dates or a qualifier, where this heading's goes on with a title
                && !Regex.IsMatch(l[lead.Length..].TrimStart('.', ' '), @"^(\(|(approximately |active |fl\. ?|b\. ?|d\. ?)?\d{3,4}\??\s*-)", RegexOptions.IgnoreCase))
            .Select(l => l[lead.Length..].TrimStart('.', ',', ' ').Trim()).Where(t => t.Length > 2).Distinct(StringComparer.OrdinalIgnoreCase).Take(12)];
    }

    private static void Entries(JsonElement node, List<(string, string?)> into)
    {
        if (node.ValueKind != JsonValueKind.Array) return;
        var items = node.EnumerateArray().ToList();
        if (items.Count > 0 && items[0].ValueKind == JsonValueKind.String && items[0].GetString() == "atom:entry")
        {
            string? uri = null, line = null;
            foreach (var x in items.Skip(2).Where(x => x.ValueKind == JsonValueKind.Array && x.GetArrayLength() >= 2 && x[0].ValueKind == JsonValueKind.String))
            {
                if (x[0].GetString() == "atom:title" && x.GetArrayLength() > 2 && x[2].ValueKind == JsonValueKind.String) line = x[2].GetString();
                if (x[0].GetString() == "atom:link" && x[1].ValueKind == JsonValueKind.Object && x[1].TryGetProperty("rel", out var rel) && rel.GetString() == "alternate"
                    && !x[1].TryGetProperty("type", out _) && x[1].TryGetProperty("href", out var href)) uri = href.GetString();
            }
            if (uri is not null) into.Add((uri, line));
            return;
        }
        foreach (var x in items) Entries(x, into);
    }

    private async Task<JsonDocument?> GetAsync(string url, CancellationToken ct)
    {
        await Gate.WaitAsync(ct);
        try
        {
            var wait = Pause - (DateTime.UtcNow - _last);
            if (wait > TimeSpan.Zero) await Task.Delay(wait, ct);
            _last = DateTime.UtcNow;
            using var response = await _http.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode) return null;
            return JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        }
        catch (Exception e) when (e is HttpRequestException or JsonException or TaskCanceledException && !ct.IsCancellationRequested) { return null; }
        finally { Gate.Release(); }
    }
}
