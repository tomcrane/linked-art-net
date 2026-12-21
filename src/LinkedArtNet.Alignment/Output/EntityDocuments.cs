using System.Globalization;
using System.Text.Json;
using LinkedArtNet.Alignment.Reconciliation;
using LinkedArtNet.Alignment.Store;
using LinkedArtNet.Serialization;
using LinkedArtNet.Vocabulary;

namespace LinkedArtNet.Alignment.Output;

/// <summary>What the authorities say of a place that its document carries: where it is, what kind of place, and the place it is within.</summary>
/// <param name="From">The authority record these came from (a TGN address): shown, so the added facts have a source.</param>
/// <param name="Within">The broader place: the project's own entity for it where it has one, else the authority's own address and name.</param>
public sealed record PlaceFacts(string From, double? Latitude, double? Longitude, string? PlaceType, string? PlaceTypeLabel, (string Id, string? Label)? Within);

/// <summary>
/// Something said of an entity in plain words, fit to be printed as it stands on a public page about it ("Art historian and
/// museum director"), with where it came from kept beside it and not inside it. The owner, 2026-12-20: what the tool learned
/// is written "not framed in terms of alignment activity but as general information".
/// </summary>
/// Only for what can be had nowhere else: the project's own sources and what was worked out in it. What an authority the
/// entity is identified with says of it (a line of biography in ULAN or Wikidata, a picture) is NOT copied: the document links
/// to that record (<c>equivalent</c>) and a page fetches it when it draws ("That's linked data!", the owner, same day).
/// <param name="Source">Where it came from, as a reader would be told ("The archive's authority file").</param>
/// <param name="SourceUri">The record it came from, where there is one.</param>
/// <param name="Unchecked">True when nobody checked it against a published source (a helper's recall): said with the source.</param>
public sealed record EntityNote(string Text, string Source, string? SourceUri = null, bool Unchecked = false);

/// <summary>
/// A project's entity as a Linked Art document: step 4 of the agreed order, its first kind of document. The owner's rule for the
/// output (2026-12-05): lose nothing, and ADD what the tool learned. So the document carries the name the project uses and every
/// other name it was found under; the dates; every identifier a decision gave it (<c>equivalent</c>); for a place, the
/// coordinates, kind and broader place its authority record has; and for a subdivided subject heading, the entities of its
/// parts in order (linked.art's pattern for a concept that is the coordination of others: its Creation <c>influenced_by</c>
/// them, model/concept "Creation and Influences"). What is NOT yet written is listed by <see cref="NotYetPlaced"/>, so a gap is
/// said and not silent.
/// </summary>
public static class EntityDocument
{
    /// <summary>What the store knows of an entity that no document carries yet.</summary>
    public static readonly string[] NotYetPlaced =
    [
        "roles (the parts an entity played in the records it is named in: they belong on the records' documents)",
        "the decision behind each equivalent (who or which rule, and when): the project's own record of its work, not information about the entity; it belongs in a change log",

    ];

    private static LinkedArtObject Empty(EntityClass cls) => cls switch
    {
        EntityClass.Person => new Person(),
        EntityClass.Group => new Group(),
        EntityClass.Place => new Place(),
        EntityClass.Material => new Material(),
        EntityClass.Language => new Language(),
        EntityClass.Period => new Period(),
        EntityClass.Event => new Event(),
        _ => new LinkedArtNet.Type(),
    };

    // who recorded something, as a reader would be told: a model's identifier means an AI helper said it
    private static string By(string source) => source.StartsWith("claude", StringComparison.OrdinalIgnoreCase) || source.Contains("-model", StringComparison.OrdinalIgnoreCase)
        ? $"Suggested by an AI helper ({source})" : $"Recorded by {source}";

    // where a statement came from: a note on the statement, named "Source", so a page can print the statement and credit it
    private static void Sourced(LinguisticObject statement, string source) =>
        statement.WithStatement(Aat.Note, source, s => s.WithName("Source", n => n.WithClassifiedAs(Aat.DisplayName)));

    /// <summary>A reference to an entity: its address, class and name, no more.</summary>
    public static LinkedArtObject Reference(string id, EntityClass cls, string? label) => Empty(cls).WithId(id).WithLabel(label);

    private static LinkedArtTimeSpan? Span(DateTimeOffset? from, DateTimeOffset? to) =>
        from is null && to is null ? null : new LinkedArtTimeSpan
        {
            BeginOfTheBegin = from is { } f ? new LinkedArtDate(f) : null,
            EndOfTheEnd = to is { } t ? new LinkedArtDate(t) : null,
        };

    /// <summary>
    /// The document. <paramref name="place"/> and <paramref name="parts"/> are what was looked up for it; null where there is nothing.
    /// <paramref name="relations"/>: what a person kept of how this body is connected to others of its family. Linked Art says
    /// three of the kinds between two Groups (Rob Sanderson's answers of 2026-12-02, docs/upstream-issues.md section 7): a branch
    /// is <c>member_of</c> the larger body; a body that followed another has a Formation <c>caused_by</c> the other's
    /// Dissolution (each then has an address of its own to be pointed at); a joint venture's Formation is
    /// <c>influenced_by</c> its partners. EVERY kept relation is also said in words, in one statement for each source, with when
    /// it was and who said it: the kinds Linked Art has no shape for, the dates, and a helper's unchecked word are lost otherwise.
    /// <paramref name="waiting"/>: the candidates found for an entity that waits for a person, said in a statement.
    /// </summary>
    public static LinkedArtObject Of(Entity e, PlaceFacts? place = null, IReadOnlyList<Entity>? parts = null, IReadOnlyList<ConnectedBody>? relations = null, int? waiting = null,
        IReadOnlyList<EntityNote>? notes = null)
    {
        var name = e.Label ?? e.Labels.FirstOrDefault() ?? e.Id;
        var doc = Empty(e.Class).WithContext().WithId(e.Id).WithLabel(name);
        doc.WithName(name, n => n.AsPrimaryName());
        // a name an authority gives this body that is the usual name of ANOTHER body a person has connected it to is that body's
        // name here, and is said by the link to it (the owner at "Tate Gallery", 2026-12-21: "Tate Britain" was both another name of
        // it and a part of it)
        var others = relations?.Where(c => c.Other is { } o && o.Id != e.Id).Select(c => StringKey.Normalise(c.Other!.Label ?? c.OtherLabel)).ToHashSet(StringComparer.Ordinal) ?? [];
        foreach (var other in e.Labels.Where(l => l != name && !e.SetAsideLabels.Contains(l) && !others.Contains(StringKey.Normalise(l))).Distinct(StringComparer.Ordinal))
            doc.WithName(other, n => n.WithClassifiedAs(Aat.AlternateName));

        if (e.Lifespan is { IsEmpty: false } life)
        {
            var begin = Span(life.BeginEarliest, life.BeginLatest);
            var end = Span(life.EndEarliest, life.EndLatest);
            if (life.IsWorking && doc is Actor working)
            {
                // the years a person or body is known to have worked, not a life: an activity of its own, as the first converter had it
                var active = new Activity().WithClassifiedAs(Aat.ProfessionalActivity);
                active.TimeSpan = Span(life.BeginLatest, life.EndEarliest);
                if (life.Text is { Length: > 0 } said) active.TimeSpan?.WithName(said, n => n.WithClassifiedAs(Aat.DisplayName));
                working.CarriedOut = [active];
            }
            else if (doc is Person person)
            {
                if (begin is not null) person.Born = new Birth { TimeSpan = begin };
                if (end is not null) person.Died = new Death { TimeSpan = end };
            }
            else if (doc is Group group)
            {
                if (begin is not null) group.FormedBy = new Formation { TimeSpan = begin };
                if (end is not null) group.DissolvedBy = new Dissolution { TimeSpan = end };
            }
            else if (doc is Period period)
                period.TimeSpan = Span(life.BeginEarliest, life.EndLatest);
        }

        foreach (var nationality in e.Nationalities.Where(n => n.StartsWith("http", StringComparison.Ordinal)))
            doc.WithClassifiedAs(new LinkedArtNet.Type(nationality, null), Aat.Nationality);

        if (doc is Place here && place is not null)
        {
            if (place is { Latitude: { } lat, Longitude: { } lng })
                here.DefinedBy = string.Create(CultureInfo.InvariantCulture, $"POINT({lng} {lat})");
            if (place.PlaceType is { } kind) here.WithClassifiedAs(new LinkedArtNet.Type(kind, place.PlaceTypeLabel));
            if (place.Within is { } within) here.PartOf = [(Place)Reference(within.Id, EntityClass.Place, within.Label)];
        }

        if (doc is LinkedArtNet.Type concept && parts is { Count: > 0 })
            concept.CreatedBy = new Creation { InfluencedBy = [.. parts.Select(p => Reference(p.Id, p.Class, p.Label ?? p.Labels.FirstOrDefault()))] };

        if (relations is { Count: > 0 })
        {
            foreach (var c in relations)
            {
                if (doc is not Group body || c.Other is not { Class: EntityClass.Group } other) continue;
                var there = (Group)Reference(other.Id, EntityClass.Group, other.Label ?? c.OtherLabel);
                switch (c.Relation.Kind, c.Outgoing)
                {
                    case ("part_of", true): (body.MemberOf ??= []).Add(there); break;
                    // a merger is written as a succession (Rob Sanderson's answer covers both: the Formation of the body that
                    // came of it is caused by the Dissolution of the one that went into it; the owner, 2026-12-05: "Follow Rob")
                    case ("succeeded_by" or "merged_into", true): (body.DissolvedBy ??= new Dissolution()).Id = e.Id + "/dissolution"; break;
                    case ("succeeded_by" or "merged_into", false):
                        body.FormedBy ??= new Formation();
                        body.FormedBy.Id = e.Id + "/formation";
                        (body.FormedBy.CausedBy ??= []).Add(new Dissolution { Id = other.Id + "/dissolution", Label = "The end of " + (other.Label ?? c.OtherLabel) });
                        break;
                    case ("joint_venture_of", true): ((body.FormedBy ??= new Formation()).InfluencedBy ??= []).Add(there); break;
                }
            }
            if (doc is LinkedArtEntity told)
                // "published together with" and "connected to" with no sentence given are the desk's own working notes (a
                // name that is two publishers' names run together, tied to each of them): they tell a reader nothing, and are
                // not printed. The first seen read "Published for X by Y published together with Y."
                foreach (var said in relations.Where(c => c.Relation.InWords.Length > 0 || c.Relation.Kind is not ("published_with" or "other")).GroupBy(c => (c.Relation.Source, c.Relation.Checked)))
                    // each relation a sentence that names both bodies, by the names their entities go by where they have them
                    told.WithStatement(Aat.Note, string.Join(" ", said.Select(c => c.Outgoing
                            ? c.Relation.Sentence(name, c.Other?.Label ?? c.OtherLabel)
                            : c.Relation.Sentence(c.Other?.Label ?? c.OtherLabel, name)).Distinct(StringComparer.Ordinal)), s => Sourced(s, $"{By(said.Key.Source)}; {(said.Key.Checked ? "checked" : "not checked")} against a published source."));
        }

        if (waiting is { } candidates && doc is LinkedArtEntity held)
            held.WithStatement(Aat.Note, candidates > 0
                ? $"Not yet identified in an authority file: {candidates} possible match{(candidates == 1 ? " is" : "es are")} under review."
                : "Not yet identified in an authority file.");

        // what is said of it in plain words: the text as it would be printed, where it came from beside it
        if (notes is { Count: > 0 } && doc is LinkedArtEntity described)
            foreach (var note in notes.DistinctBy(n => (n.Text, n.Source)))
                described.WithStatement(doc is Actor ? Aat.BiographyStatement : Aat.Description, note.Text,
                    s => Sourced(s, $"{note.Source}{(note.SourceUri is null ? "" : $" ({note.SourceUri})")}{(note.Unchecked ? "; not checked against a published source" : "")}."));

        var equivalents = e.Equivalents.Select(q => q.Uri).Distinct(StringComparer.Ordinal).Select(uri => Empty(e.Class).WithId(uri)).ToList();
        if (equivalents.Count > 0)
        {
            if (doc is LinkedArtEntity entity) entity.Equivalent = equivalents;
            else if (doc is Period p) p.Equivalent = equivalents;
        }
        return doc;
    }
}

/// <summary>Writes a project's entities as Linked Art documents, one file each, under a folder: the store read a page at a time, nothing held.</summary>
public sealed class EntityOutput(IAlignmentStore store)
{
    /// <param name="Written">Documents written.</param>
    /// <param name="WithEquivalents">Of them, those with at least one identifier.</param>
    /// <param name="Places">Places given coordinates or a broader place from their authority record.</param>
    /// <param name="Compounds">Subdivided headings written with their parts.</param>
    /// <param name="Related">Documents that say a kept relation of a family.</param>
    /// <param name="Waiting">Documents that say the entity waits for a person's decision.</param>
    public sealed record Report(int Written, int WithEquivalents, int Places, int Compounds, IReadOnlyDictionary<string, int> ByClass, int Related = 0, int Waiting = 0, int Described = 0)
    {
        /// <summary>Entities of the project's own that nothing stands on any more, and that no document points at: not written.</summary>
        public int Unstood { get; init; }
    }

    private readonly Dictionary<string, (string Id, string? Label)?> _within = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string?> _labels = new(StringComparer.Ordinal);

    /// <summary>The file an entity's document goes in: its address below the project's, as a path ("person/abc12345.json").</summary>
    public static string PathOf(string entityId, string identifierBase) =>
        (entityId.StartsWith(identifierBase, StringComparison.Ordinal) ? entityId[identifierBase.Length..] : Uri.EscapeDataString(entityId)).Trim('/') + ".json";

    public async Task<PlaceFacts?> PlaceFactsAsync(Entity e, string dataset, CancellationToken ct = default)
    {
        if (e.Class != EntityClass.Place || e.Equivalents.FirstOrDefault(q => q.Source == "tgn") is not { } tgn) return null;
        if (await store.GetAuthorityAsync(tgn.Uri, ct) is not { DataJson: { } json }) return null;
        using var data = JsonDocument.Parse(json);
        double? Number(string key) => data.RootElement.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : null;
        string? Text(string key) => data.RootElement.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
        (string, string?)? within = null;
        if (Text("broader") is { } broader)
        {
            if (!_within.TryGetValue(broader, out within))
            {
                // the project's own entity of the broader place where it has one; else the authority's address and name
                var own = (await store.FindEntitiesByEquivalentAsync(broader, ct)).FirstOrDefault(x => x.Dataset == dataset && x.Class == EntityClass.Place && x.MergedInto is null);
                within = own is not null ? (own.Id, own.Label) : (broader, (await store.GetAuthorityAsync(broader, ct))?.Label);
                _within[broader] = within;
            }
        }
        string? kindLabel = null;
        if (Text("placeType") is { } kind && !_labels.TryGetValue(kind, out kindLabel))
            _labels[kind] = kindLabel = (await store.GetAuthorityAsync(kind, ct))?.Label;
        var facts = new PlaceFacts(tgn.Uri, Number("lat"), Number("long"), Text("placeType"), kindLabel, within);
        return facts is { Latitude: null, Longitude: null, PlaceType: null, Within: null } ? null : facts;
    }

    /// <param name="only">Write these entities and those their documents point at, and no others (a use that wants only what its records name); null: every entity of the project.</param>
    /// <param name="relations">The kept relations of the project's families by entity (<see cref="FamilyRelations.ForProjectAsync"/>); null: none said.</param>
    /// <param name="waiting">The entities waiting at the desk and their candidates (<see cref="IAlignmentStore.WaitingEntitiesAsync"/>); null: not said in the documents.</param>
    public async Task<Report> WriteAsync(string dataset, string identifierBase, string folder, int? limit = null, IProgress<string>? progress = null, CancellationToken ct = default,
        IReadOnlyCollection<string>? only = null, IReadOnlyDictionary<string, List<ConnectedBody>>? relations = null, IReadOnlyDictionary<string, int>? waiting = null,
        IReadOnlyDictionary<string, List<EntityNote>>? said = null)
    {
        int written = 0, withEquivalents = 0, places = 0, compounds = 0, related = 0, saidWaiting = 0, described = 0;
        var byClass = new SortedDictionary<string, int>(StringComparer.Ordinal);
        Report Done() => new(written, withEquivalents, places, compounds, byClass, related, saidWaiting, described);

        // writes one; says which of the project's entities its document points at
        async Task<List<string>> WriteOneAsync(Entity e, bool composite)
        {
            var place = await PlaceFactsAsync(e, dataset, ct);
            var parts = composite ? await store.CompositePartEntitiesAsync(e.Id, ct) : null;
            var its = relations?.GetValueOrDefault(e.Id);
            int? waits = e.Equivalents.Count == 0 && waiting is not null && waiting.TryGetValue(e.Id, out var candidates) ? candidates : null;
            var path = Path.Combine(folder, PathOf(e.Id, identifierBase).Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var notes = new List<EntityNote>(said?.GetValueOrDefault(e.Id) ?? []);
            if (notes.Count > 0) described++;
            await File.WriteAllTextAsync(path, LinkedArtJson.Serialize(EntityDocument.Of(e, place, parts, its, waits, notes)), ct);
            written++;
            if (e.Equivalents.Count > 0) withEquivalents++;
            if (place is not null) places++;
            if (parts is { Count: > 0 }) compounds++;
            if (its is { Count: > 0 }) related++;
            if (waits is not null) saidWaiting++;
            byClass[e.Class.ToString()] = byClass.GetValueOrDefault(e.Class.ToString()) + 1;
            var points = new List<string>();
            if (place?.Within is { } within && within.Id.StartsWith(identifierBase, StringComparison.Ordinal)) points.Add(within.Id);
            if (parts is not null) points.AddRange(parts.Select(x => x.Id));
            if (its is not null) points.AddRange(its.Where(c => c.Other is not null).Select(c => c.Other!.Id));
            return points;
        }

        if (only is not null)
        {
            var queue = new Queue<string>(only.Order(StringComparer.Ordinal));
            var seen = new HashSet<string>(only, StringComparer.Ordinal);
            var done = new HashSet<string>(StringComparer.Ordinal);
            while (queue.TryDequeue(out var id))
            {
                if (await store.ResolveEntityAsync(id, ct) is not { } e || !done.Add(e.Id)) continue;
                var composite = e.Class == EntityClass.Type && (await store.CompositeEntityIdsAsync([e.Id], ct)).Contains(e.Id);
                foreach (var pointed in await WriteOneAsync(e, composite)) if (seen.Add(pointed)) queue.Enqueue(pointed);
                if (written % 5000 == 0) progress?.Report($"{written:N0} entities written");
                if (limit is { } few && written >= few) break;
            }
            return Done();
        }

        // an entity nothing stands on any more is not written, unless a written document points at it (a kept relation's other end)
        var unstood = await store.UnstoodEntityIdsAsync(dataset, ct);
        var held = new Dictionary<string, Entity>(StringComparer.Ordinal);
        var pointedAt = new HashSet<string>(StringComparer.Ordinal);
        string? after = null;
        while (true)
        {
            var page = await store.ListEntitiesAsync(dataset, null, after, 500, ct);
            if (page.Count == 0) break;
            after = page[^1].Id;
            var composite = await store.CompositeEntityIdsAsync([.. page.Where(e => e.Class == EntityClass.Type).Select(e => e.Id)], ct);
            foreach (var e in page)
            {
                if (unstood.Contains(e.Id)) { held[e.Id] = e; continue; }
                pointedAt.UnionWith(await WriteOneAsync(e, composite.Contains(e.Id)));
                if (limit is { } most && written >= most) return Done();
            }
            progress?.Report($"{written:N0} entities written");
        }
        var wanted = new Queue<string>(pointedAt.Where(held.ContainsKey));
        while (wanted.TryDequeue(out var id))
            if (held.Remove(id, out var e)) foreach (var next in await WriteOneAsync(e, false)) if (held.ContainsKey(next)) wanted.Enqueue(next);
        return Done() with { Unstood = held.Count };
    }
}
