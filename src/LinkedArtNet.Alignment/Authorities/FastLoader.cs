using System.Runtime.CompilerServices;
using System.Text.Json;
using LinkedArtNet.Alignment.Import;
using LinkedArtNet.Alignment.Store;

namespace LinkedArtNet.Alignment.Authorities;

public sealed record FastLoadResult(int Read, int Records, int WithLibraryOfCongressLink, IReadOnlyDictionary<string, int> ByFile, TimeSpan Elapsed);

/// <summary>
/// Loads FAST (Faceted Application of Subject Terminology), OCLC's subject headings made from the Library of Congress's, from its
/// MARCXML authority files: one record a heading, under http://id.worldcat.org/fast/{number}. What it is loaded FOR: a catalogue
/// record gives a subject as a FAST number ("(OCoLC)fst01050830") as often as an LCSH one, and a FAST record says which Library of
/// Congress heading it was made from (its 7XX field), so the number leads to a thing the store already knows. FAST is not a
/// source the reconcile searches by name: its headings are the Library of Congress's again.
/// CREDIT: FAST data, OCLC Online Computer Library Center, Inc., under the Open Data Commons Attribution License (ODC-By):
/// https://www.oclc.org/research/areas/data-science/fast/download.html . The mapping of MARC authority tags to kinds of thing
/// below is the format's (MARC 21 Authority), set down from the assistant's knowledge of it and checked against the files read.
/// The uniform titles file (130: works) is not loaded: the store has no kind for a work.
/// </summary>
public sealed class FastLoader(IAlignmentStore store)
{
    public const string Source = "fast";

    private static readonly Dictionary<string, string> Kinds = new(StringComparer.Ordinal)
    {
        ["100"] = nameof(EntityClass.Person), ["110"] = nameof(EntityClass.Group), ["111"] = nameof(EntityClass.Event),
        ["147"] = nameof(EntityClass.Event), ["148"] = nameof(EntityClass.Period), ["150"] = nameof(EntityClass.Type),
        ["151"] = nameof(EntityClass.Place), ["155"] = nameof(EntityClass.Type),
    };

    /// <summary>One FAST authority record as the store keeps it; null for a record without a number or a heading of a kind kept (a uniform title).</summary>
    public static AuthorityRecord? Read(IReadOnlyList<MarcDataField> record, DateTimeOffset now, string? version)
    {
        var number = record.FirstOrDefault(f => f.Tag == "001")?.Text.Trim();
        var heading = record.FirstOrDefault(f => Kinds.ContainsKey(f.Tag));
        if (string.IsNullOrEmpty(number) || heading is null) return null;
        var uri = AuthorityUris.Canonical("(OCoLC)" + number);
        if (!uri.StartsWith(AuthorityUris.Fast, StringComparison.Ordinal)) return null;
        // a family is entered as a person's field with first indicator 3
        var type = heading.Tag == "100" && heading.Indicators is { Length: > 0 } i && i[0] == '3' ? nameof(EntityClass.Group) : Kinds[heading.Tag];
        var label = Heading(heading.Subfields);
        if (label.Length == 0) return null;
        var labels = new List<string> { label };
        Lifespan? lifespan = null;
        if (type == nameof(EntityClass.Person))
        {
            var split = LocNamesLoader.SplitHeading(label);
            lifespan = split.Lifespan;
            if (split.Name != label) labels.Add(split.Name);
        }
        foreach (var variant in record.Where(f => f.Tag.Length == 3 && f.Tag[0] == '4').Select(f => Heading(f.Subfields)).Where(v => v.Length > 0)) labels.Add(variant);
        // THE SAME THING is said only of the ONE Library of Congress heading a FAST heading was made from. A FAST record's other
        // links are looser (several Wikidata items for "Exhibitions"; two LCSH headings for a heading made of two), and taken as
        // "the same" they joined different things in the first trial with FAST loaded (2026-12-03: 256 subjects found their
        // identifier on two entities, and the heading "Art, Modern" on an entity of Islamic art). They are kept as the record's
        // data, "links", for a person or a later rule to read.
        var links = record.Where(f => f.Tag.Length == 3 && f.Tag[0] == '7').SelectMany(f => f.Subfields.Where(s => s.Code is '0' or '1')).Select(s => Link(s.Text)).OfType<string>().Distinct(StringComparer.Ordinal).ToList();
        var ofCongress = links.Where(u => u.StartsWith("http://id.loc.gov/", StringComparison.Ordinal)).ToList();
        IReadOnlyList<string> sameAs = ofCongress.Count == 1 ? ofCongress : [];
        var data = new Dictionary<string, object> { ["fast"] = number, ["tag"] = heading.Tag };
        if (links.Count > sameAs.Count) data["links"] = links.Except(sameAs, StringComparer.Ordinal).ToList();
        return new AuthorityRecord(uri, Source, label, labels.Distinct(StringComparer.Ordinal).ToList(), type, lifespan, sameAs, JsonSerializer.Serialize(data), now, version);
    }

    /// <summary>A heading as a catalogue record writes it: the name's subfields in order with a space, the subdivisions ($v $x $y $z) each after "--".</summary>
    public static string Heading(IReadOnlyList<(char Code, string Text)> subfields)
    {
        var name = MarcKnowledge.Tidy(string.Join(' ', subfields.Where(s => char.IsLetter(s.Code) && s.Code is not ('v' or 'x' or 'y' or 'z' or 'w')).Select(s => s.Text)));
        foreach (var part in subfields.Where(s => s.Code is 'v' or 'x' or 'y' or 'z').Select(s => MarcKnowledge.Tidy(s.Text)).Where(t => t.Length > 0)) name += "--" + part;
        return name;
    }

    /// <summary>The thing a linking field's control number names (whether it is the same thing is <see cref="Read"/>'s to say), where it is one the store keys: "(DLC)sh 85096653" and "(DLC)n  79004067" are the Library of Congress's; an address is taken as given.</summary>
    public static string? Link(string written)
    {
        written = written.Trim();
        if (written.StartsWith("(DLC)", StringComparison.OrdinalIgnoreCase))
            return written[5..].Replace(" ", "") is { Length: > 2 } id && char.IsLetter(id[0]) ? AuthorityUris.Loc(id) : null;
        if (written.StartsWith("(uri)", StringComparison.OrdinalIgnoreCase)) written = written[5..].Trim();
        return written.StartsWith("http", StringComparison.OrdinalIgnoreCase) && AuthorityUris.SourceOf(AuthorityUris.Canonical(written)) != "other" ? AuthorityUris.Canonical(written) : null;
    }

    /// <summary>Loads every .marcxml file of a folder (or one file), then retires the FAST records the load did not write.</summary>
    public async Task<FastLoadResult> LoadAsync(string path, string? version, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        var started = DateTimeOffset.UtcNow;
        var files = Directory.Exists(path) ? Directory.GetFiles(path, "*.marcxml").OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToArray() : [path];
        var byFile = new Dictionary<string, int>(StringComparer.Ordinal);
        int read = 0, linked = 0;
        async IAsyncEnumerable<AuthorityRecord> Records([EnumeratorCancellation] CancellationToken token = default)
        {
            foreach (var file in files)
            {
                var name = Path.GetFileName(file);
                var kept = 0;
                foreach (var record in ExportProfiler.MarcRecords(file))
                {
                    token.ThrowIfCancellationRequested();
                    read++;
                    if (Read(record, started.AddSeconds(1), version) is not { } r) continue;
                    kept++;
                    if (r.SameAs.Count == 1) linked++;
                    if (read % 100_000 == 0) progress?.Report($"{name}: {read:N0} records read in all");
                    yield return r;
                }
                byFile[name] = kept;
                progress?.Report($"{name}: {kept:N0} records kept");
                await Task.Yield();
            }
        }
        var written = await store.PutAuthoritiesAsync(Records(ct), ct);
        if (written > 0) await store.RetireAuthoritiesAsync(Source, started, ct);
        return new FastLoadResult(read, written, linked, byFile, DateTimeOffset.UtcNow - started);
    }
}
