using LinkedArtNet.ExamplesSite.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LinkedArtNet.ExamplesSite.Pages.Dates;

/// <summary>What an assistant of the visitor's own answered for the same text, read from the JSON pasted back and realised here.</summary>
public sealed record OwnDateReading(string? Canonical, double? Confidence, string? Rationale, string? Intent, string? Error,
    string? TimeSpanJson, string? BeginJson, string? EndJson, bool? Agrees);

public class IndexModel(DateClient client, Trainer trainer) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? S { get; set; }
    [BindProperty(SupportsGet = true)] public string Intent { get; set; } = "auto";
    [BindProperty(SupportsGet = true)] public string Profile { get; set; } = "default";

    /// <summary>The JSON an assistant of the visitor's own gave for the prompt, pasted back.</summary>
    [BindProperty(SupportsGet = true)] public string? Answer { get; set; }

    public PlaygroundResult? Result { get; private set; }
    public OwnDateReading? Own { get; private set; }
    public string? Prompt { get; private set; }
    public IReadOnlyList<(string Name, string? Description)> Profiles => client.Profiles;
    public bool UsesService => client.UsesService;
    /// <summary>Where the raw API response for this request can be seen.</summary>
    public string? ApiUrl { get; private set; }
    public long AxisStart { get; private set; }
    public long AxisEnd { get; private set; }

    public static readonly IReadOnlyList<string> Samples =
        ["late 1950s", "c. 1850", "1606-1669", "fl. 1480-1510", "2nd quarter of the 14th century", "saec. XIX", "Edo period", "um 1500", "4.5 Ga ago", "n.d."];

    public async Task OnGetAsync(CancellationToken ct)
    {
        if (!Profiles.Any(p => p.Name.Equals(Profile, StringComparison.OrdinalIgnoreCase))) Profile = "default";
        if (Intent is not ("auto" or "single" or "pair")) Intent = "auto";
        if (string.IsNullOrWhiteSpace(S)) return;
        if (S.Length > 500) S = S[..500];
        Result = await client.ParseAsync(S, Intent, Profile, ct);
        ApiUrl = client.ApiUrl(S, Intent, Profile);
        Prompt = OwnAi.DatePrompt(S, Profile, Intent);
        if (Answer is { Length: > 4000 }) Answer = Answer[..4000];
        Own = ReadOwn();
        if (Result is { Bars.Count: > 0 })
        {
            var start = Result.Bars.Min(b => b.StartYear);
            var end = Result.Bars.Max(b => b.EndYear);
            var pad = Math.Max(1, (end - start) / 10);
            AxisStart = start - pad;
            AxisEnd = end + pad;
        }
    }

    /// <summary>The reading in a sentence, for someone who does not read the JSON: the outer bounds in words, and what a flag does and does not do.</summary>
    public string? Plain()
    {
        if (Result is not { } r || r.Bars.Count == 0) return null;
        static string Range(TimelineBar b) => b.OpenStart ? $"up to {YearLabel(b.EndYear)}" : b.OpenEnd ? $"from {YearLabel(b.StartYear)} on" : b.StartYear == b.EndYear ? $"in {YearLabel(b.StartYear)}" : $"between {YearLabel(b.StartYear)} and {YearLabel(b.EndYear)}";
        var begin = r.Bars.FirstOrDefault(b => b.Label == "begin"); var end = r.Bars.FirstOrDefault(b => b.Label == "end"); var span = r.Bars.FirstOrDefault(b => b.Label == "span");
        var said = begin is not null && end is not null && r.Kind == "floruit" ? $"Active from some time {Range(begin)} until some time {Range(end)}: when someone worked, not when they lived."
            : begin is not null && end is not null ? $"Two dates: a beginning some time {Range(begin)}, and an end some time {Range(end)}."
            : begin is not null ? $"A beginning some time {Range(begin)}; no end is given."
            : end is not null ? $"An end some time {Range(end)}; no beginning is given."
            : $"Some time {Range(span!)}.";
        if (r.Flags.Contains("Approximate")) said += " The record says it is approximate: that is kept as a mark on the date, and the range is not widened for it.";
        else if (r.Flags.Contains("Uncertain")) said += " The record marks it uncertain: that is kept as a mark on the date, and the range is not changed for it.";
        return said;
    }

    /// <summary>
    /// The pasted answer as a reading: its canonical expression is realised under the same profile, never its own idea of the
    /// bounds, and it agrees with the parser when the bounds come out the same (two expressions may say one thing).
    /// </summary>
    private OwnDateReading? ReadOwn()
    {
        var (json, error) = OwnAi.Read(Answer);
        if (error is not null) return new OwnDateReading(null, null, null, null, error, null, null, null, null);
        if (json is not { } j) return null;
        var canonical = OwnAi.Text(j, "canonical");
        var intent = OwnAi.Text(j, "intent") is "single" or "pair" or "auto" ? OwnAi.Text(j, "intent") : null;
        var confidence = OwnAi.Number(j, "confidence"); var rationale = OwnAi.Text(j, "rationale");
        if (rationale is { Length: > 600 }) rationale = rationale[..600];
        if (canonical is null)
            return new OwnDateReading(null, confidence, rationale, intent, null, null, null, null, Result is { Status: "unparsed" });
        if (canonical.Length > 200) return new OwnDateReading(null, confidence, rationale, intent, "The canonical expression is too long to be one.", null, null, null, null);
        if (canonical == "undated")
            return new OwnDateReading(canonical, confidence, rationale, intent, null, null, null, null, Result is { Status: "undated" });
        var (realised, why) = trainer.Realise(canonical, Profile, intent ?? Intent);
        if (realised is null) return new OwnDateReading(canonical, confidence, rationale, intent, "That is not an expression the grammar allows: " + why, null, null, null, null);
        static string? Json(LinkedArtNet.LinkedArtObject? span) => span is null ? null : LinkedArtNet.Serialization.LinkedArtJson.Serialize(span);
        static string Bounds(dynamic? span) => span is null ? "" : $"{span.BeginOfTheBegin}|{span.EndOfTheBegin}|{span.BeginOfTheEnd}|{span.EndOfTheEnd}";
        var agrees = Result is { } r && Bounds(r.Span) == Bounds(realised.TimeSpan) && Bounds(r.BeginSpan) == Bounds(realised.Begin) && Bounds(r.EndSpan) == Bounds(realised.End);
        return new OwnDateReading(realised.Canonical ?? canonical, confidence, rationale, intent, null, Json(realised.TimeSpan), Json(realised.Begin), Json(realised.End), agrees);
    }

    /// <summary>Left offset and width in percent; deep time is drawn on a log scale of distance from the present.</summary>
    public (double Left, double Width) Place(long start, long end)
    {
        var a = X(start); var b = X(end); var lo = X(AxisStart); var hi = X(AxisEnd);
        var range = hi - lo;
        if (range <= 0) return (0, 100);
        var left = Math.Clamp((a - lo) / range * 100, 0, 99.5);
        var width = Math.Max(0.5, (b - a) / range * 100);
        return (left, Math.Min(width, 100 - left));
    }

    private double X(long year)
    {
        if (AxisEnd - AxisStart <= 100_000) return year;
        var distance = 2100 - year; // years before a fixed "present"
        return distance <= 0 ? 0 : -Math.Log10(1 + distance);
    }

    public static string YearLabel(long year) => year switch
    {
        <= -1_000_000 => $"{-year / 1_000_000.0:0.#} Ma ago",
        <= -10_000 => $"{-year / 1000.0:0.#} ka ago",
        <= 0 => $"{1 - year} BCE",
        _ => year.ToString(),
    };
}
