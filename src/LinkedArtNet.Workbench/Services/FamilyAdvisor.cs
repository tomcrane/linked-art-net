using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using Anthropic;
using Anthropic.Models.Messages;
using LinkedArtNet.Alignment.Reconciliation;

namespace LinkedArtNet.Workbench.Services;

/// <summary>What the helper proposes for one family: nothing is kept by it; a person keeps or changes the letters.</summary>
/// <param name="Things">Names that are one thing written several ways, each set with the helper's reason.</param>
/// <param name="Apart">Names that are things of their own, where the helper had something to say of one.</param>
/// <param name="NotOfFamily">Names that hold the family's word and are nothing to do with it.</param>
/// <param name="AlsoLookFor">Other ways the things may be written that are not among the names (an abbreviation, an earlier name).</param>
/// <param name="ByPlace">Where a name means different things by where a record was published, how; empty otherwise.</param>
public sealed record FamilyAdvice(string Key, IReadOnlyList<AdvisedThing> Things, IReadOnlyList<AdvisedName> Apart, IReadOnlyList<AdvisedName> NotOfFamily,
    IReadOnlyList<string> AlsoLookFor, string ByPlace, string Summary, string Model, DateTimeOffset At, string? Failed = null);

public sealed record AdvisedThing(string Label, IReadOnlyList<string> Names, string Reason);
public sealed record AdvisedName(string Name, string Reason);

/// <summary>
/// "Ask AI" at the families (the owner, 2026-12-01: "a crucial decision point"; "asking an agent to chase down all the Christie
/// variants (and spot false positives) would be a great help"; "this particular step needs a model with a good general knowledge").
/// One call: the family's names with their fields, records and places of publication go to the model, which answers from what it
/// knows of the bodies named. It has no tools yet and saves nothing. The key is ANTHROPIC_API_KEY (deploy/workbench/.env serves).
/// </summary>
public sealed class FamilyAdvisor(IConfiguration configuration)
{
    private readonly ConcurrentDictionary<string, FamilyAdvice> _latest = new(StringComparer.Ordinal);
    private readonly Lazy<AnthropicClient> _client = new(() => new AnthropicClient());

    public string Model => configuration["Workbench:AdvisorModel"] is { Length: > 0 } m ? m : "claude-opus-5-5";
    public bool HasKey => !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY"));
    public FamilyAdvice? Latest(string dataset, string key) => _latest.TryGetValue(dataset + "|" + key, out var a) ? a : null;

    private readonly ConcurrentDictionary<string, DateTimeOffset> _asking = new(StringComparer.Ordinal);
    /// <summary>When the helper was asked about a family it has not yet answered for; null when it is not being asked.</summary>
    public DateTimeOffset? AskingSince(string dataset, string key) => _asking.TryGetValue(dataset + "|" + key, out var since) ? since : null;

    /// <summary>
    /// The helper is asked behind the page, which comes back at once and looks again until the answer is there (the owner,
    /// 2026-12-01: "the long wait may cause a timeout in some environments, maybe the call is more than a POST"). A family
    /// already being asked about is not asked twice. False when it was already being asked.
    /// </summary>
    public bool Start(string dataset, Family family, IReadOnlyDictionary<string, IReadOnlyList<(string Place, int Records)>> places, string? about, Func<string, string> fieldName)
    {
        var id = dataset + "|" + family.Key;
        if (!_asking.TryAdd(id, DateTimeOffset.UtcNow)) return false;
        _latest.TryRemove(id, out _);
        _ = Task.Run(async () =>
        {
            try { await AskAsync(dataset, family, places, about, fieldName, CancellationToken.None); }
            catch (Exception e) { _latest[id] = new FamilyAdvice(family.Key, [], [], [], [], "", "", Model, DateTimeOffset.UtcNow, "The helper failed: " + e.Message); }
            finally { _asking.TryRemove(id, out _); }
        });
        return true;
    }

    public const string Instructions =
        "You are helping a cataloguer who is aligning the names in a library's records (corporate authors and publishers) with authority records. " +
        "Before any matching is done, the names have been gathered into \"families\": names that share a word or phrase. A family mixes several things: " +
        "one body written several ways, distinct bodies with similar names, successive firms, branches, and names that merely happen to contain the word.\n\n" +
        "The cataloguer must say, for one family, which names are the same thing written several ways and which are different things. This matters because " +
        "whatever is put together will be published as one entity, and whatever is kept apart will never be merged merely for looking alike. Putting two " +
        "different bodies together is the worse mistake: when you are not sure two names are one body, keep them apart and say what would settle it.\n\n" +
        "Use what you know of the bodies named: their histories, branches, successors and the usual forms of their names in library catalogues. Use the " +
        "places of publication and the record counts as evidence. A name with no qualifier usually means what readers of this library would take it to mean; " +
        "a name with a place or a qualifier is to be taken at its word. A branch, a subsidiary, a publishing arm, a \"Friends of\" society or a successor " +
        "under another name is a different thing from its parent unless you know them to be the same body. Say plainly where you are relying on general " +
        "knowledge you cannot check here.\n\n" +
        "Answer for every name by its number. Each name goes in exactly one of: a thing of two or more names, apart (its own thing), or not of the family.";

    public async Task<FamilyAdvice> AskAsync(string dataset, Family family, IReadOnlyDictionary<string, IReadOnlyList<(string Place, int Records)>> places, string? about, Func<string, string> fieldName, CancellationToken ct)
    {
        var names = family.Names;
        var sb = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(about)) sb.AppendLine("The library: " + about.Trim()).AppendLine();
        sb.AppendLine($"The family was found by: {string.Join(", ", family.Seeds.Take(8).Select(s => "\"" + s + "\""))}.").AppendLine();
        sb.AppendLine("Its names (number. name | fields | records | places of publication of those records, with counts):");
        for (var k = 0; k < names.Count; k++)
        {
            var n = names[k];
            var where = places.TryGetValue(n.Folded, out var p) ? string.Join("; ", p.Take(5).Select(x => $"{(x.Place.Length == 0 ? "(none given)" : x.Place)} {x.Records}")) : "";
            sb.AppendLine($"{k + 1}. {n.Raw} | {string.Join(", ", n.Fields.Select(fieldName))} | {n.Records} | {where}");
        }
        FamilyAdvice Fail(string why) => new(family.Key, [], [], [], [], "", "", Model, DateTimeOffset.UtcNow, why);
        FamilyAdvice advice;
        try
        {
            var parameters = new MessageCreateParams
            {
                Model = Model,
                MaxTokens = 16000,
                System = new List<TextBlockParam> { new() { Text = Instructions } },
                Messages = [new() { Role = Role.User, Content = sb.ToString() }],
                OutputConfig = new OutputConfig { Effort = Effort.High, Format = new JsonOutputFormat { Schema = Schema() } },
            };
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromMinutes(8));
            var message = await _client.Value.Messages.Create(parameters, cancellationToken: timeout.Token);
            var stop = message.StopReason?.ToString();
            var text = message.Content.Select(b => b.Value).OfType<TextBlock>().Select(t => t.Text).FirstOrDefault(t => !string.IsNullOrWhiteSpace(t));
            advice = stop == "refusal" ? Fail("The model declined to answer.")
                : stop == "max_tokens" ? Fail("The answer was cut short: the family is too long for one call.")
                : text is null ? Fail("The model gave no answer.")
                : Parse(family, text);
        }
        catch (Exception e) when (e is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            advice = Fail("The helper could not be reached: " + e.GetType().Name + ": " + e.Message);
        }
        _latest[dataset + "|" + family.Key] = advice;
        return advice;
    }

    /// <summary>The model's JSON as advice: a name answered twice keeps its first answer, a thing of one name is that name apart.</summary>
    public FamilyAdvice Parse(Family family, string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            string? Name(JsonElement number) => number.ValueKind == JsonValueKind.Number && number.TryGetInt32(out var k) && k >= 1 && k <= family.Names.Count ? family.Names[k - 1].Folded : null;
            static string Text(JsonElement e, string property) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(property, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
            IEnumerable<JsonElement> Items(string property) => root.TryGetProperty(property, out var v) && v.ValueKind == JsonValueKind.Array ? v.EnumerateArray().ToList() : [];
            var taken = new HashSet<string>(StringComparer.Ordinal);
            var things = new List<AdvisedThing>();
            foreach (var t in Items("things"))
            {
                var members = (t.TryGetProperty("names", out var ns) && ns.ValueKind == JsonValueKind.Array ? ns.EnumerateArray().Select(Name).ToList() : []).OfType<string>().Where(taken.Add).ToList();
                if (members.Count >= 2) things.Add(new AdvisedThing(Text(t, "label"), members, Text(t, "reason")));
                else foreach (var m in members) taken.Remove(m);
            }
            List<AdvisedName> Singles(string property) => Items(property).Select(x => (Name: x.TryGetProperty("name", out var n) ? Name(n) : null, Reason: Text(x, "reason")))
                .Where(x => x.Name is not null && taken.Add(x.Name)).Select(x => new AdvisedName(x.Name!, x.Reason)).ToList();
            var not = Singles("not_of_family");
            var apart = Singles("apart");
            return new FamilyAdvice(family.Key, things, apart, not, Items("also_look_for").Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()!).ToList(),
                Text(root, "by_place"), Text(root, "summary"), Model, DateTimeOffset.UtcNow);
        }
        catch (JsonException e)
        {
            return new FamilyAdvice(family.Key, [], [], [], [], "", "", Model, DateTimeOffset.UtcNow, "The answer could not be read: " + e.Message);
        }
    }

    private static Dictionary<string, JsonElement> Schema()
    {
        static object Single(string reason) => new
        {
            type = "object", additionalProperties = false, required = new[] { "name", "reason" },
            properties = new { name = new { type = "integer" }, reason = new { type = "string", description = reason } },
        };
        var schema = new
        {
            type = "object", additionalProperties = false,
            required = new[] { "summary", "things", "apart", "not_of_family", "also_look_for", "by_place" },
            properties = new
            {
                summary = new { type = "string", description = "Two or three sentences: what this family is and the main distinctions in it." },
                things = new
                {
                    type = "array", description = "Each a body written two or more ways among the names.",
                    items = new
                    {
                        type = "object", additionalProperties = false, required = new[] { "label", "names", "reason" },
                        properties = new { label = new { type = "string", description = "The body's usual name." }, names = new { type = "array", items = new { type = "integer" } }, reason = new { type = "string" } },
                    },
                },
                apart = new { type = "array", description = "Names of the family that are a thing of their own.", items = Single("What it is, briefly, and what it must not be taken for.") },
                not_of_family = new { type = "array", description = "Names that only happen to hold the word.", items = Single("Why it does not belong.") },
                also_look_for = new { type = "array", description = "Other forms these bodies are written in that are not among the names: abbreviations, earlier or later names.", items = new { type = "string" } },
                by_place = new { type = "string", description = "If one name means different bodies according to where a record was published (an auction house's branches), say which name and which places mean which body; otherwise an empty string." },
            },
        };
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(schema));
        return doc.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.Clone());
    }
}
