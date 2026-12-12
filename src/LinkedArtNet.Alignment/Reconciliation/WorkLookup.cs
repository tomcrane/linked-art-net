using LinkedArtNet.Alignment.Authorities;
using LinkedArtNet.Alignment.Store;

namespace LinkedArtNet.Alignment.Reconciliation;

/// <summary>What a source's record of a work names, set beside a string: the agent, the work and the record it was found by, and whether the agent's heading may be the person the string names.</summary>
/// <param name="CatchAll">The agent's heading stands for several people of one name: the work says an author of that name, not which.</param>
public sealed record WorkSays(WorkAgent Agent, bool MayBe, bool CatchAll = false);

/// <summary>
/// The lookup through a source's record of the WORK, built once for the card, for a batch and for an AI helper (the owner,
/// 2026-12-01: "These are also queries the AI helper can be making"): a string's records are asked by their titles, the answers kept,
/// and what is kept is read back beside the string. It decides nothing: what a work names is shown, for a person to accept.
/// </summary>
public sealed class WorkLookup(IAlignmentStore store, LocWorks? works = null)
{
    public const string Source = "loc";
    private readonly LocWorks _works = works ?? new LocWorks();

    /// <summary>Asks the source about the string's records not yet asked (a few), and keeps the answers. Returns how many records were asked now.</summary>
    public async Task<int> AskAsync(SourceString s, int records = 3, CancellationToken ct = default)
    {
        var asked = 0;
        foreach (var (system, recordId, title) in await store.RecordsNotAskedOfWorksAsync(s.Id, Source, records, ct))
        {
            var (worksFound, contributors) = await _works.ContributorsAsync(title, ct);
            await store.PutWorkLookupAsync(s.Dataset, system, recordId, Source, LocWorks.MainTitle(title), worksFound,
                contributors.Select(c => (c.WorkUri, c.WorkTitle, c.AgentUri, c.AgentLabel)).ToList(), ct);
            asked++;
        }
        return asked;
    }

    /// <summary>What is kept for the string, each agent once, those whose heading may be the string's person first; and how many of its records have been asked.</summary>
    public async Task<(IReadOnlyList<WorkSays> Says, int Asked, int Records)> ForAsync(SourceString s, string nameAsRead, CancellationToken ct = default)
    {
        var (agents, asked, records) = await store.WorkAgentsForStringAsync(s.Id, ct);
        var says = agents.GroupBy(a => a.AgentUri, StringComparer.Ordinal).Select(g => new WorkSays(g.First(), LocWorks.MayBe(nameAsRead, g.First().AgentLabel)))
            .OrderByDescending(x => x.MayBe).ThenBy(x => x.Agent.AgentLabel, StringComparer.Ordinal).ToList();
        for (var i = 0; i < says.Count; i++)
            if (says[i].MayBe && (await store.GetAuthorityAsync(says[i].Agent.AgentUri, ct))?.DataJson is { Length: > 0 } json)
                try
                {
                    using var doc = System.Text.Json.JsonDocument.Parse(json);
                    if (doc.RootElement.ValueKind == System.Text.Json.JsonValueKind.Object && doc.RootElement.TryGetProperty(SourcePull.SourcesKey, out var cs) && cs.ValueKind == System.Text.Json.JsonValueKind.Array
                        && TitleCitation.CatchAll(cs.EnumerateArray().Select(e => e.ValueKind == System.Text.Json.JsonValueKind.String ? e.GetString() : null).OfType<string>()))
                        says[i] = says[i] with { CatchAll = true };
                }
                catch (System.Text.Json.JsonException) { }
        return (says, asked, records);
    }
}
