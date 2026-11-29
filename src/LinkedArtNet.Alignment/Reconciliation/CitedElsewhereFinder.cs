using LinkedArtNet.Alignment.Authorities;
using LinkedArtNet.Alignment.Store;

namespace LinkedArtNet.Alignment.Reconciliation;

/// <summary>
/// The sixth check's finder: strings decided onto an entity none of whose own records cites the string's books, where another record
/// of the same name does. Measured 2026-11-28 over the personal authors: 460 of the 2024 import's decisions, and every one of forty
/// read was the import's error, a namesake or the bare heading taken for the dated or qualified one that the Library of Congress made
/// from the very book ("Vollmer, Hans" on the man of 1871-1941, the Lexikon's being 1878-1969). The search is of every record of the
/// string's name in the index, not only those a card kept, and takes minutes, so its result is kept (<c>cited_elsewhere</c>) and made
/// again by the Align command <c>find-cited</c>.
/// </summary>
public sealed class CitedElsewhereFinder(IAlignmentStore store, Reconciler reconciler)
{
    public async Task<IReadOnlyList<CitedElsewhereRow>> FindAsync(string dataset, IReadOnlyList<string> contexts, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        var rows = new List<CitedElsewhereRow>();
        var records = new Dictionary<string, AuthorityRecord?>(StringComparer.Ordinal);
        foreach (var context in contexts)
        {
            long after = 0, seen = 0;
            while (await store.DecidedStringsAsync(dataset, null, context, after, 500, ct: ct) is { Count: > 0 } page)
            {
                foreach (var item in page)
                {
                    after = item.String.Id; seen++;
                    // a string still waiting, or standing on its own placeholder, is not aligned to anything: the rule "cited" is for those
                    if (item.Decision.EntityId is not { } entityId || item.Decision.Method is DecisionMethod.Queued or DecisionMethod.Minted) continue;
                    if (await store.ResolveEntityAsync(entityId, ct) is not { } entity) continue;
                    var own = entity.Equivalents.Select(q => q.Uri).ToHashSet(StringComparer.Ordinal);
                    var named = await store.FindAuthoritiesByLabelsAsync(reconciler.Read(item.String).Keys, "loc", null, 30, ct);
                    if (named.Count == 0) continue;
                    var titles = (await store.ExamplesForAsync(item.String.Id, Reconciler.CitedTitles + 1, ct)).Where(x => x.StringId == item.String.Id).Select(x => x.Title).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                    if (titles.Count == 0) continue;
                    var classes = reconciler.Read(item.String).Classes.Select(c => c.ToString()).ToHashSet(StringComparer.Ordinal);
                    (string Title, string Citation)? Cited(AuthorityRecord? rec)
                    {
                        if (SourcePull.Read(rec) is not { } pulled) return null;
                        // a heading for several namesakes ("[Author of ...]") cites each one's work, and a firm named for a person
                        // ("Peter Nahum (Firm)", "Lowell Libson Ltd") cites the books that person wrote: neither is the author (the
                        // second desk round, 2026-11-29: five rows of each kind among 517)
                        if (TitleCitation.CatchAll(pulled.Facts.Where(f => f.Key == "Found in").Select(f => f.Value))) return null;
                        if (rec!.Type is { } type && !classes.Contains(type)) return null;
                        foreach (var f in pulled.Facts.Where(f => f.Key == "Found in"))
                            if (titles.FirstOrDefault(t => TitleCitation.Cites(f.Value, t, item.String.Raw)) is { } title) return (title, f.Value);
                        return null;
                    }
                    // one of the entity's own records cites a book of the string: it is the author, whoever else cites one
                    var mine = false;
                    foreach (var uri in own.Where(u => AuthorityUris.SourceOf(u) == "loc"))
                    {
                        if (!records.TryGetValue(uri, out var rec)) records[uri] = rec = await store.GetAuthorityAsync(uri, ct);
                        if (Cited(rec) is not null) { mine = true; break; }
                    }
                    if (mine) continue;
                    foreach (var rec in named.Where(r => !own.Contains(r.Uri)))
                        if (Cited(rec) is { } hit)
                            rows.Add(new CitedElsewhereRow(item.String.Id, item.String.Raw, context, entity.Id, entity.Label, rec.Uri, rec.Label, hit.Title.Split(" / ")[0].Trim(), hit.Citation.Length > 400 ? hit.Citation[..400] : hit.Citation, titles.Count));
                }
                if (records.Count > 200_000) records.Clear();
                progress?.Report($"{context}: {seen:N0} strings read, {rows.Count:N0} rows");
            }
        }
        return rows;
    }
}
