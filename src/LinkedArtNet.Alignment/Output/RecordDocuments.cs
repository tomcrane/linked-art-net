using System.Text.RegularExpressions;
using LinkedArtNet.Alignment.Import;
using LinkedArtNet.Alignment.Store;
using LinkedArtNet.Dates;
using LinkedArtNet.Serialization;
using LinkedArtNet.Vocabulary;

namespace LinkedArtNet.Alignment.Output;

/// <summary>A name the store holds of a record: the field it stood in, as written, and the entity it was decided to be (null: none yet).</summary>
/// <param name="Under">True for a part of a longer value that itself has an entity (a subdivision of a heading that is a concept whole): the whole is what the record is about, and its document points at the parts.</param>
/// <param name="Method">How it was decided ("list": its members carry the entities; "not-a-name": a person said it names nothing); null when nothing has been decided.</param>
public sealed record RecordName(string Field, int Position, string Raw, string? EntityId, EntityClass? Class, string? Label, bool Under, string? Method = null);

/// <summary>
/// The records of an export as Linked Art documents, by the project's OUTPUT PROFILE: the export is read again, a record at a
/// time, and the store is asked which entity each of its names was decided to be. A record is a WORK (what it says) and one
/// COPY for each place it is kept, the copy carrying the work: the first converter's shape, and Yale's. A copy that is ONLINE
/// (an address where the text itself is read) is a digital object that digitally carries the work, with the address as its
/// access point; a SERIES is a text of its own that the work is a part of (linked.art/model/document and /model/digital, read
/// 2026-12-05; the site has no pattern for a work's NUMBER in a series: it is an identifier on the work, named with the series). Nothing is held between
/// records (the owner, 2026-12-05, of the first converter: "It relies on holding a lot in memory, but we have more db
/// functionality now").
/// What a run did NOT place is counted and returned: a field the profile does not know, a row nobody has decided, a code not
/// in a table, a role whose kind is not written yet.
/// </summary>
/// <param name="namesOf">The names the store holds of a record (dataset, system, record): <see cref="IAlignmentStore.RecordNamesAsync"/>.</param>
public sealed class RecordOutput(Func<string, string, string, CancellationToken, Task<IReadOnlyList<RecordName>>> namesOf)
{
    public RecordOutput(IAlignmentStore store) : this(store.RecordNamesAsync) { }

    /// <param name="Links">Values of a field that gives another record's number, written as a link to that record's document.</param>
    /// <param name="NoRecord">Such values that are the number of no record of the project's other sources: kept as a note, with the first of them.</param>
    public sealed record Report(int Read, int Written, int Copies, IReadOnlyDictionary<string, int> LeftOut, IReadOnlyDictionary<string, int> Placed,
        IReadOnlyDictionary<string, (int Count, string Example)> NotPlaced, int Links = 0, int NoRecord = 0, string? NoRecordExample = null);

    /// <summary>The entities the records written by this writer named: for an output that wants only those.</summary>
    public HashSet<string> Named { get; } = new(StringComparer.Ordinal);

    private static readonly Regex TrailingRole = new(@"\(([^()]+)\)\s*$", RegexOptions.Compiled);

    private static readonly LinkedArtNet.Type Publishing = new("http://vocab.getty.edu/aat/300054686", "Publishing");
    private readonly TimeSpanParser _dates = new();

    private static LinkedArtNet.Type T(Concept c) => new(c.Id, c.Label);

    private static string Loose(string v) => v.ToUpperInvariant().Replace("(", "").Replace(")", "");

    /// <summary>The reason a record is not written, by the profile's rules; null when it is.</summary>
    public static string? LeftOut(OutputProfile profile, IReadOnlyList<(string Path, string Text)> record)
    {
        return profile.LeaveOut.Count == 0 ? null
            : LeaveOut.ReasonOf(profile.LeaveOut, field => record.Where(f => string.Equals(f.Path, field, StringComparison.OrdinalIgnoreCase)).Select(f => f.Text));
    }

    /// <summary>
    /// The addresses of a record's copies as the first converter made them (kept, so what was published stays the same thing):
    /// by accession number where each copy has its own, else by location where those differ, else counted; one copy when no
    /// location is given.
    /// </summary>
    public static IReadOnlyList<string> CopyKeys(IReadOnlyList<string> locations, IReadOnlyList<string> accessions)
    {
        if (locations.Count == 0) return ["1"];
        if (locations.Count == accessions.Count && accessions.Distinct(StringComparer.Ordinal).Count() == accessions.Count) return [.. accessions.Select(a => "accno_" + a)];
        if (locations.Distinct(StringComparer.Ordinal).Count() == locations.Count) return [.. locations.Select(l => "accloc_" + l)];
        return [.. Enumerable.Range(1, locations.Count).Select(i => i.ToString())];
    }

    /// <summary>
    /// Whether, of two records of one file with the same number, the first stands and the second is passed over, as the
    /// collect passes it over: so for a source read as a person confirmed. Not set, a file is written as it always was.
    /// </summary>
    public bool FirstStands { get; init; }

    /// <summary>
    /// The records of the project's OTHER sources by their number in capitals (a library's records, an archive's
    /// descriptions): a field the profile makes a link (<see cref="OutputKinds.Link"/>) gives such a number, and the two
    /// documents are linked. Null, or a number none of them has: the value is kept as a note and counted.
    /// </summary>
    public IReadOnlyDictionary<string, LinkTarget>? OtherRecords { get; init; }

    /// <summary>
    /// The mark that divides several in one value, by the field's name, as the person who confirmed the reading said: of a
    /// field that is a link (several numbers), a collection or series, a language, or a web address. A field with none
    /// holds one. (Names are divided when they are gathered, not here.)
    /// </summary>
    public IReadOnlyDictionary<string, string>? LinkMarks { get; init; }

    private string? MarkOf(string field) => LinkMarks?.FirstOrDefault(m => string.Equals(m.Key, field, StringComparison.OrdinalIgnoreCase)).Value;

    private static bool IsAddress(string? @as) => @as is OutputKinds.Manifest or OutputKinds.ImageService or OutputKinds.ImageFile or OutputKinds.WebPage;

    /// <summary>A value as the several it holds, where its field has a mark and its row is one whose values may be several; else the value itself.</summary>
    private IEnumerable<string> Several(string field, string value, string? @as) =>
        (@as is OutputKinds.Series or OutputKinds.Language || IsAddress(@as)) && MarkOf(field) is { } mark
            ? ExportCollector.Divided(value, mark).Select(v => v.Trim()).Where(v => v.Length > 0) : [value];

    /// <summary>
    /// THE THING'S PICTURE OR PAGE, said of an object by an address on the web, each in the shape of this library's example
    /// of it (linked.art/model/digital). A WEB PAGE about it: the object is the <c>subject_of</c> a text that is
    /// <c>digitally_carried_by</c> a digital object classified as a web page, of the format "text/html", with the address
    /// as its <c>access_point</c> (<c>object/spring/9</c>). A IIIF MANIFEST: the same, the digital object one that
    /// <c>conforms_to</c> the IIIF Presentation API (<c>object/spring/10</c>). AN IMAGE FILE: the object has a
    /// <c>representation</c>, a visual item <c>digitally_shown_by</c> a digital image with the address as its
    /// <c>access_point</c> (<c>person/rembrandt/15</c>, <c>object/spring/11</c>). A IIIF IMAGE SERVICE: the digital image
    /// is <c>digitally_available_via</c> a service that <c>conforms_to</c> the IIIF Image API, with the address as the
    /// service's <c>access_point</c> (<c>object/spring/11</c>).
    /// What the examples say and a bare address cannot is left out, not guessed: the version of the IIIF API (their
    /// "format" of a manifest and of a service), the media type of an image file, and the address of the image itself
    /// behind a service. No address is asked for.
    /// </summary>
    public static void Digital(HumanMadeObject thing, string kind, string address)
    {
        List<DigitalObject> at = [new DigitalObject().WithId(address)];
        switch (kind)
        {
            case OutputKinds.WebPage:
                var page = new DigitalObject { Format = "text/html", AccessPoint = at }.WithClassifiedAs(Aat.WebPage);
                (thing.SubjectOf ??= []).Add(new LinguisticObject { DigitallyCarriedBy = [page] });
                break;
            case OutputKinds.Manifest:
                (thing.SubjectOf ??= []).Add(new LinguisticObject { DigitallyCarriedBy = [new DigitalObject { AccessPoint = at, ConformsTo = [new InformationObject("http://iiif.io/api/presentation/")] }] });
                break;
            case OutputKinds.ImageFile:
                (thing.Representation ??= []).Add(new VisualItem { DigitallyShownBy = [new DigitalObject { AccessPoint = at }.WithClassifiedAs(Aat.DigitalImage)] });
                break;
            case OutputKinds.ImageService:
                var service = new DigitalService { AccessPoint = at, ConformsTo = [new InformationObject("http://iiif.io/api/image")] };
                (thing.Representation ??= []).Add(new VisualItem { DigitallyShownBy = [new DigitalObject { DigitallyAvailableVia = [service] }.WithClassifiedAs(Aat.DigitalImage)] });
                break;
        }
    }

    /// <summary>A language by its name or its code ("English", "en"), among those linked.art publishes terms for (this library's vocabulary of them); null for any other.</summary>
    private static Language? PublishedLanguage(string said) =>
        Aat.Terms.FirstOrDefault(t => t.Kind == VocabularyKind.Language && t.AliasOf is null && (string.Equals(t.Label, said, StringComparison.OrdinalIgnoreCase) || string.Equals(t.Notation, said, StringComparison.OrdinalIgnoreCase))) is { } term
            ? new Language { Id = "http://vocab.getty.edu/aat/" + term.Id, Label = term.Label } : null;

    /// <summary>
    /// WHAT A RECORD OF THE FILE IS, as the person who confirmed its reading said (<see cref="SourceReadings.RecordKinds"/>):
    /// "image" or "object" and each record is written as ONE thing (<see cref="WriteThingsAsync"/>); "text" or not said, as a
    /// work and its copies, as records always were.
    /// </summary>
    public string? RecordIs { get; init; }

    /// <summary>Where the visual content of a source's images is written: beside its objects ("photographs/object/" gives "photographs/image/").</summary>
    public static string ImagePath(OutputProfile profile) => Beside(profile, "image/");

    /// <summary>Where what a source's records name of their own is written, beside its objects: the places they are kept ("photographs/place/"), the collections they belong to ("photographs/set/").</summary>
    public static string Beside(OutputProfile profile, string what) =>
        (profile.CopyPath.EndsWith("object/", StringComparison.Ordinal) ? profile.CopyPath[..^"object/".Length] : profile.CopyPath) + what;

    /// <summary>
    /// The records of a file whose records are IMAGES (a photograph, a print, a drawing) or OTHER OBJECTS, each ONE
    /// <c>HumanMadeObject</c> at the profile's path for objects and its number: no text and no copy, for a row of such a file
    /// describes a thing. Its number and title are on it, and its notes; its date is the time span of its production, which
    /// those who made it carried out and which took place where it was made (linked.art/model/object/production: the shape
    /// of this library's example <c>object/nightwatch/5</c>). An image <c>shows</c> a <c>VisualItem</c> of its own, written
    /// beside the objects, which <c>represents</c> who and what is shown and is <c>about</c> what the image is about
    /// (linked.art/model/object/aboutness: the examples <c>object/spring/5</c>, <c>visual/spring/1</c> and
    /// <c>visual/spring/2</c>): what is depicted and what it is about are two things. A kind of thing classifies the object.
    /// Another object has no such work: the model says what an object is about only through a work it shows or carries, so
    /// names said to be shown, or what it is about, are counted as not placed, and nothing is invented for them.
    /// What it is MADE OF is on the object (<c>made_of</c>: the example <c>object/nightwatch/12</c>) and HOW it was made is
    /// the <c>technique</c> of its production (<c>object/bust/1</c>). Where it is KEPT is its <c>current_location</c>, a
    /// place (<c>object/spring/7</c>): the place the profile's table gives for the value, or a place named by the value
    /// itself, written beside the objects. The COLLECTION or series it belongs to is a <c>Set</c> it is a
    /// <c>member_of</c> (<c>object/spring/13</c>, <c>object/nightwatch/16</c>), written beside the objects too. Another
    /// NUMBER is an identifier beside the record's own (<c>object/nightwatch/2</c>). Its picture or page:
    /// <see cref="Digital"/>.
    /// What a row of the profile asks that is said only of a text and its copies (a publisher, a language) is counted as
    /// not placed too.
    /// </summary>
    private async Task<Report> WriteThingsAsync(string dataset, string identifierBase, OutputProfile profile, string exportPath, string folder, string use, int? limit, IProgress<string>? progress, CancellationToken ct)
    {
        var image = RecordIs == SourceReadings.Image;
        var leftOut = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var placed = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var notPlaced = new SortedDictionary<string, (int, string)>(StringComparer.Ordinal);
        void Not(string what, string example) => notPlaced[what] = notPlaced.TryGetValue(what, out var seen) ? (seen.Item1 + 1, seen.Item2) : (1, example.Length > 90 ? example[..90] : example);
        var coded = profile.Coded.ToDictionary(c => c.Field, c => (c.Separator, Regex: new Regex(c.Pattern, RegexOptions.Compiled | RegexOptions.Singleline)), StringComparer.OrdinalIgnoreCase);
        var idField = profile.Rows.FirstOrDefault(r => r.As == OutputKinds.Id)?.Field ?? throw new InvalidOperationException("The profile has no row \"as\": \"id\": nothing says which field names a record.");
        var @base = identifierBase.TrimEnd('/') + "/";
        var imagePath = ImagePath(profile);
        var what = image ? "an image" : "an object";
        int read = 0, written = 0, links = 0, noRecord = 0;
        string? noRecordExample = null;
        var numbersRead = new HashSet<string>(StringComparer.Ordinal);
        var placesUsed = new Dictionary<string, string>(StringComparer.Ordinal);
        var setsUsed = new Dictionary<string, (string Label, Concept? Kind)>(StringComparer.Ordinal);
        foreach (var record in ExportProfiler.RecordFields(exportPath))
        {
            read++;
            if (record.FirstOrDefault(f => string.Equals(f.Path, idField, StringComparison.OrdinalIgnoreCase)).Text?.Trim() is not { Length: > 0 } id) { leftOut["no record number"] = leftOut.GetValueOrDefault("no record number") + 1; continue; }
            if (!numbersRead.Add(id)) { leftOut["a number an earlier record has"] = leftOut.GetValueOrDefault("a number an earlier record has") + 1; continue; }
            if (LeftOut(profile, record) is { } why) { leftOut[why] = leftOut.GetValueOrDefault(why) + 1; continue; }

            var thing = new HumanMadeObject().WithContext().WithId($"{@base}{profile.CopyPath}{id}");
            string? year = null;
            void Apply(OutputRow? row, string field, string? code, string value)
            {
                var named = field + (code is null ? "" : $" ({(code.Length == 0 ? "no code" : code)})");
                if (row is null) { Not($"{named}: not in the profile", value); return; }
                if (row.As is null) { Not($"{named}: undecided", value); return; }
                if (row.As == OutputKinds.Nothing || (row.Administrative && use != "full")) return;
                switch (row.As)
                {
                    case OutputKinds.Id: thing.WithIdentifier(value, i => i.AsSystemAssignedNumber()); break;
                    case OutputKinds.Title: thing.WithLabel(thing.Label ?? value).WithName(value, n => n.AsPrimaryName()); break;
                    case OutputKinds.Name: thing.WithName(value, n => { if (row.Kind is not null) n.WithClassifiedAs(T(row.Kind)); }); break;
                    case OutputKinds.Identifier: thing.WithIdentifier(value, i => { if (row.Kind is not null) i.WithClassifiedAs(T(row.Kind)); if (row.Label is not null) i.WithLabel(row.Label); }); break;
                    case OutputKinds.Statement:
                        if (row.Kind is null) { Not($"{named}: a statement with no kind", value); return; }
                        thing.WithStatement(T(row.Kind), value, s => { if (row.Label is not null) s.WithName(row.Label, n => n.WithClassifiedAs(Aat.DisplayName)); });
                        break;
                    case OutputKinds.Location:
                        // where it is kept: the place the profile's table gives for the value, else a place the value itself names
                        if (thing.CurrentLocation is not null) { Not($"{named}: a second place it is kept, and an object has one current location", value); return; }
                        var (keptPath, keptLabel) = profile.Locations.FirstOrDefault(kv => string.Equals(kv.Key, value, StringComparison.Ordinal)).Value is { } known
                            ? (known.Path, known.Label) : (Beside(profile, "place/") + SeriesKey(value), value);
                        thing.CurrentLocation = new Place().WithId(@base + keptPath).WithLabel(keptLabel);
                        placesUsed.TryAdd(keptPath, keptLabel);
                        break;
                    case OutputKinds.Series:
                        // the collection or series is a set of its own (a document written at the end); the object is a member of it
                        var setPath = Beside(profile, "set/") + SeriesKey(value);
                        setsUsed.TryAdd(setPath, (value, row.Kind));
                        if (thing.MemberOf?.Any(m => m.Id == @base + setPath) != true) (thing.MemberOf ??= []).Add(new Set().WithId(@base + setPath).WithLabel(setsUsed[setPath].Label));
                        break;
                    case OutputKinds.Manifest: case OutputKinds.ImageService: case OutputKinds.ImageFile: case OutputKinds.WebPage:
                        if (SourceReadings.IsWebAddress(value)) { Digital(thing, row.As, value); break; }
                        // not an address on the web: kept in its words, named by its field, and counted
                        thing.WithStatement(Aat.Note, value, s => s.WithName(row.Label ?? field, n => n.WithClassifiedAs(Aat.DisplayName)));
                        placed[$"{named}: not an address on the web, kept as a note"] = placed.GetValueOrDefault($"{named}: not an address on the web, kept as a note") + 1;
                        return;
                    case OutputKinds.Link:
                        foreach (var number in ExportCollector.Divided(value, LinkMarks?.FirstOrDefault(m => string.Equals(m.Key, field, StringComparison.OrdinalIgnoreCase)).Value).Select(v => v.Trim()).Where(v => v.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase))
                        {
                            if (OtherRecords is not null && OtherRecords.TryGetValue(number.ToUpperInvariant(), out var there)) { ArchiveOutput.Relate(thing, there.Reference(), "Related record"); links++; }
                            else
                            {
                                thing.WithStatement(Aat.Note, number, s => s.WithName(row.Label ?? field, n => n.WithClassifiedAs(Aat.DisplayName)));
                                noRecord++; noRecordExample ??= number;
                            }
                        }
                        break;
                    case OutputKinds.Year: year ??= value; break;
                    // the names: written below from what the store decided of them; here only counted as read
                    case OutputKinds.Maker: case OutputKinds.Subject: case OutputKinds.Shown: case OutputKinds.MadeAt: case OutputKinds.Genre: case OutputKinds.Material: case OutputKinds.Technique: case OutputKinds.Names: break;
                    default: Not($"{named}: \"{row.As}\" is said of a text and its copies, and the record is {what}", value); return;
                }
                var key = row.Field + (row.Code is null ? "" : $" ({row.Code})");
                placed[key] = placed.GetValueOrDefault(key) + 1;
            }
            foreach (var (path, text) in record)
            {
                if (text.Trim() is not { Length: > 0 } value) continue;
                if (coded.TryGetValue(path, out var how))
                    foreach (var (code, part) in OutputProfiles.Parts(value, how.Separator, how.Regex)) { if (part.Length > 0) Apply(profile.RowFor(path, code, part), path, code, part); }
                else { var row = profile.RowFor(path, null, value); foreach (var one in Several(path, value, row?.As)) Apply(row, path, null, one); }
            }

            // the names of the record, each the entity it was decided to be
            Production? production = null;
            Production Made() => production ??= new Production();
            var visual = image ? new VisualItem().WithContext().WithId($"{@base}{imagePath}{id}") : null;
            static void Once(List<LinkedArtObject> among, LinkedArtObject what) { if (!among.Any(a => a.Id == what.Id)) among.Add(what); }
            foreach (var name in await namesOf(dataset, profile.System, id, ct))
            {
                var row = profile.Row(name.Field);
                if (row?.As is null) { Not($"{name.Field}: names with no row of the profile saying what they are to the record", name.Raw); continue; }
                if (row.As is OutputKinds.Publisher or OutputKinds.Place) { Not($"{name.Field}: \"{row.As}\" is said of a text and its copies, and the record is {what}", name.Raw); continue; }
                if (row.As is not (OutputKinds.Maker or OutputKinds.Subject or OutputKinds.Shown or OutputKinds.MadeAt or OutputKinds.Genre or OutputKinds.Material or OutputKinds.Technique) || (row.Administrative && use != "full")) continue;
                if (name.Under) continue;
                if (name.EntityId is null || name.Class is not { } cls)
                {
                    if (name.Method == DecisionMethod.List) continue;
                    Not(name.Method == DecisionMethod.NotAName ? $"{name.Field}: said by a person to be no name" : $"{name.Field}: a name with no entity yet", name.Raw);
                    continue;
                }
                var entity = EntityDocument.Reference(name.EntityId, cls, name.Label);
                switch (row.As)
                {
                    case OutputKinds.Shown when visual is not null: Once(visual.Represents ??= [], entity); break;
                    case OutputKinds.Subject when visual is not null: Once(visual.About ??= [], entity); break;
                    case OutputKinds.Shown or OutputKinds.Subject:
                        Not($"{name.Field}: what an object shows or is about is said through an image or a text of it, and the record is an object with neither", name.Raw);
                        continue;
                    case OutputKinds.Genre when entity is LinkedArtNet.Type kind: thing.WithClassifiedAs(kind); break;
                    case OutputKinds.Material when entity is LinkedArtNet.Type of: if (!(thing.MadeOf ??= []).Any(m => m.Id == of.Id)) thing.MadeOf.Add(new Material(of.Id!, of.Label)); break;
                    case OutputKinds.Technique when entity is LinkedArtNet.Type by: if (!(Made().Technique ??= []).Any(t => t.Id == by.Id)) Made().Technique!.Add(by); break;
                    case OutputKinds.MadeAt when entity is Place at: if (!(Made().TookPlaceAt ??= []).Any(p => p.Id == at.Id)) Made().TookPlaceAt!.Add(at); break;
                    case OutputKinds.Maker when entity is Actor maker: if (!(Made().CarriedOutBy ??= []).Any(a => a.Id == maker.Id)) Made().CarriedOutBy!.Add(maker); break;
                    default: Not($"{name.Field}: an entity of class {cls} where the profile says {row.As}", name.Raw); continue;
                }
                Named.Add(name.EntityId);
            }
            if (year is not null)
            {
                var parsed = _dates.Parse(year);
                if (parsed.TimeSpan is { } span) { Made().TimeSpan = span; span.WithName(year, n => n.WithClassifiedAs(Aat.DisplayName)); }
                else Not("year: a date not understood", year);
            }
            if (production is not null) thing.ProducedBy = production;
            if (visual is not null)
            {
                visual.WithLabel(thing.Label);
                thing.Shows = [new VisualItem().WithId(visual.Id).WithLabel(thing.Label)];
                await WriteAsync(folder, $"{imagePath}{id}", visual, ct);
            }
            await WriteAsync(folder, $"{profile.CopyPath}{id}", thing, ct);
            written++;
            if (written % 2000 == 0) progress?.Report($"{written:N0} records written");
            if (limit is { } most && written >= most) break;
        }
        // the places the objects were found to be kept in, and the collections they were found to belong to: a document each, named as first met
        if (placesUsed.Count > 0 && profile.LocationsWithin is { } within)
            await WriteAsync(folder, within.Path, new Place().WithContext().WithId(@base + within.Path).WithLabel(within.Label).WithName(within.Label, n => n.AsPrimaryName()), ct);
        foreach (var (path, label) in placesUsed)
        {
            var place = new Place().WithContext().WithId(@base + path).WithLabel(label).WithName(label, n => n.AsPrimaryName());
            if (profile.LocationsWithin is { } inside) place.PartOf = [new Place().WithId(@base + inside.Path).WithLabel(inside.Label)];
            await WriteAsync(folder, path, place, ct);
        }
        foreach (var (path, (label, kind)) in setsUsed)
        {
            var set = new Set().WithContext().WithId(@base + path).WithLabel(label).WithName(label, n => n.AsPrimaryName());
            if (kind is not null) set.WithClassifiedAs(T(kind));
            await WriteAsync(folder, path, set, ct);
        }
        if (setsUsed.Count > 0) progress?.Report($"{setsUsed.Count:N0} collections written");
        return new(read, written, 0, leftOut, placed, notPlaced, links, noRecord, noRecordExample);
    }

    public async Task<Report> WriteAsync(string dataset, string identifierBase, OutputProfile profile, string exportPath, string folder, string use = "full",
        int? limit = null, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        if (RecordIs is SourceReadings.Image or SourceReadings.Object) return await WriteThingsAsync(dataset, identifierBase, profile, exportPath, folder, use, limit, progress, ct);
        var leftOut = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var placed = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var notPlaced = new SortedDictionary<string, (int, string)>(StringComparer.Ordinal);
        void Not(string what, string example) => notPlaced[what] = notPlaced.TryGetValue(what, out var seen) ? (seen.Item1 + 1, seen.Item2) : (1, example.Length > 90 ? example[..90] : example);
        void Counted(string what) => placed[what] = placed.GetValueOrDefault(what) + 1;
        void Did(OutputRow row) { var key = row.Field + (row.Code is null ? "" : $" ({row.Code})"); placed[key] = placed.GetValueOrDefault(key) + 1; }
        var coded = profile.Coded.ToDictionary(c => c.Field, c => (c.Separator, Regex: new Regex(c.Pattern, RegexOptions.Compiled | RegexOptions.Singleline)), StringComparer.OrdinalIgnoreCase);
        var idField = profile.Rows.FirstOrDefault(r => r.As == OutputKinds.Id)?.Field ?? throw new InvalidOperationException("The profile has no row \"as\": \"id\": nothing says which field names a record.");
        var @base = identifierBase.TrimEnd('/') + "/";
        int read = 0, written = 0, copiesWritten = 0, links = 0, noRecord = 0;
        string? noRecordExample = null;
        var placesUsed = new Dictionary<string, string>(StringComparer.Ordinal);
        var seriesUsed = new Dictionary<string, (string Label, Concept? Kind)>(StringComparer.Ordinal);

        // a record as its fields: of delimited text or an XML export as the description names them; of MARC by tag, with the subfields kept beside
        var marc = ExportProfiler.IsMarc(exportPath);
        IEnumerable<(IReadOnlyList<(string Path, string Text)> Fields, IReadOnlyList<MarcDataField>? Marc)> Records() => marc
            ? ExportProfiler.MarcRecords(exportPath).Select(r => ((IReadOnlyList<(string Path, string Text)>)[.. r.Select(f => (f.Tag, f.Text))], (IReadOnlyList<MarcDataField>?)r))
            : ExportProfiler.RecordFields(exportPath).Select(r => (r, (IReadOnlyList<MarcDataField>?)null));

        // of several files read as one export, a record whose number an earlier one had is passed over, as the collect passed it over
        // and so of a source read as a person confirmed (FirstStands): its numbers are whatever a column holds, and may repeat
        var numbersRead = ExportProfiler.IsSet(exportPath) || FirstStands ? new HashSet<string>(StringComparer.Ordinal) : null;
        foreach (var (record, marcFields) in Records())
        {
            read++;
            if (record.FirstOrDefault(f => string.Equals(f.Path, idField, StringComparison.OrdinalIgnoreCase)).Text?.Trim() is not { Length: > 0 } id) { leftOut["no record number"] = leftOut.GetValueOrDefault("no record number") + 1; continue; }
            if (numbersRead is not null && !numbersRead.Add(id)) { var passed = FirstStands ? "a number an earlier record has" : "a number already read in an earlier file"; leftOut[passed] = leftOut.GetValueOrDefault(passed) + 1; continue; }
            if (LeftOut(profile, record) is { } why) { leftOut[why] = leftOut.GetValueOrDefault(why) + 1; continue; }

            var work = new LinguisticObject().WithContext().WithId($"{@base}{profile.WorkPath}{id}");
            // what is said of the copies, applied when their number is known
            var onCopies = new List<Action<LinkedArtEntity>>();
            var online = new List<(string Address, string? Note)>();
            var digitals = new List<(string Kind, string Address, string Named)>();
            var locations = new List<string>(); var accessions = new List<string>();
            string? year = null; var hasPublishing = false; var accessionWritten = true;
            var accessionNotes = new List<string>(); var locationWritten = true;

            void Apply(OutputRow? row, string field, string? code, string value, string? second = null)
            {
                var named = field + (code is null ? "" : $" ({(code.Length == 0 ? "no code" : code)})");
                if (row is null) { Not($"{named}: not in the profile", value); return; }
                if (row.As is null) { Not($"{named}: undecided", value); return; }
                if (row.As == OutputKinds.Nothing) return;
                // two fields written as one: the second is said on the first's row; alone, it is counted
                string? Other(string? path) => path is null ? null : record.FirstOrDefault(f => string.Equals(f.Path, path, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(f.Text)).Text?.Trim();
                if (row.As == OutputKinds.Joined)
                {
                    if (Other(row.Then) is null) Not($"{named}: written with {row.Then}, and the record has none", value);
                    return;
                }
                second ??= Other(row.Then);
                if (second is not null && row.As is not (OutputKinds.Series or OutputKinds.Access)) value += (row.ThenWith ?? " ") + second;
                if (row.Administrative && use != "full")
                {
                    if (row.As == OutputKinds.Location) { locations.Add(value); locationWritten = false; }
                    if (row.As == OutputKinds.Accession) { accessions.Add(value); accessionWritten = false; }
                    return;
                }
                var copy = row.On == "copy";
                switch (row.As)
                {
                    case OutputKinds.Id: work.WithIdentifier(value, i => i.AsSystemAssignedNumber()); break;
                    case OutputKinds.Title:
                        work.WithLabel(work.Label ?? value).WithName(value, n => n.AsPrimaryName());
                        onCopies.Add(c => c.WithLabel(c.Label ?? value).WithName(value, n => n.AsPrimaryName()));
                        break;
                    case OutputKinds.Name:
                        if (copy) onCopies.Add(c => c.WithName(value, n => { if (row.Kind is not null) n.WithClassifiedAs(T(row.Kind)); }));
                        else work.WithName(value, n => { if (row.Kind is not null) n.WithClassifiedAs(T(row.Kind)); });
                        break;
                    case OutputKinds.Identifier:
                        if (copy) onCopies.Add(c => c.WithIdentifier(value, i => { if (row.Kind is not null) i.WithClassifiedAs(T(row.Kind)); if (row.Label is not null) i.WithLabel(row.Label); }));
                        else work.WithIdentifier(value, i => { if (row.Kind is not null) i.WithClassifiedAs(T(row.Kind)); if (row.Label is not null) i.WithLabel(row.Label); });
                        break;
                    case OutputKinds.Statement:
                        if (row.Kind is null) { Not($"{named}: a statement with no kind", value); return; }
                        void Said(LinguisticObject s) { if (row.Label is not null) s.WithName(row.Label, n => n.WithClassifiedAs(Aat.DisplayName)); }
                        if (copy) onCopies.Add(c => c.WithStatement(T(row.Kind), value, Said)); else work.WithStatement(T(row.Kind), value, Said);
                        break;
                    case OutputKinds.Language:
                        if (profile.LanguageOf(value.Trim()) is { } language) { (work.Language ??= []).Add(new Language { Id = language.Id, Label = language.Label }); break; }
                        // of a source read as a person confirmed, a value the table does not have is looked up among the languages linked.art publishes terms for
                        if (!FirstStands || PublishedLanguage(value.Trim()) is not { } published) { Not($"{named}: a language code not in the table", value); return; }
                        if (!(work.Language ??= []).Any(l => l.Id == published.Id)) work.Language.Add(published);
                        break;
                    case OutputKinds.Medium:
                        if (profile.Media.FirstOrDefault(kv => string.Equals(kv.Key, value.Trim(), StringComparison.Ordinal)).Value is not { } pair) { Not($"{named}: a medium not in the table", value); return; }
                        if (pair.Work is not null) work.WithClassifiedAs(T(pair.Work));
                        if (pair.Copy is not null) onCopies.Add(c => c.WithClassifiedAs(T(pair.Copy)));
                        break;
                    case OutputKinds.Series:
                        // the series is a text of its own (a document written at the end); the work is a part of it
                        var path = profile.SeriesPath + SeriesKey(value);
                        seriesUsed.TryAdd(path, (value, row.Kind));
                        if (work.PartOf?.Any(p => p.Id == @base + path) != true) (work.PartOf ??= []).Add(new LinguisticObject().WithId(@base + path).WithLabel(seriesUsed[path].Label));
                        if (second is not null)
                        {
                            var numberKind = row.Then is null ? null : profile.Row(row.Then)?.Kind;
                            var inWords = value + (row.ThenWith ?? " ") + second;
                            work.WithIdentifier(second, i => { if (numberKind is not null) i.WithClassifiedAs(T(numberKind)); i.WithName(inWords, n => n.WithClassifiedAs(Aat.DisplayName)); });
                        }
                        break;
                    case OutputKinds.Access:
                        // a field that writes the address and then words about it ("http://... [Available on the website]"): the words are its note
                        if (second is null && value.IndexOfAny([' ', '\t', '\n']) is > 0 and var cut)
                        {
                            second = value[cut..].Trim().Trim('|').Trim();
                            if (second is ['[', .., ']']) second = second[1..^1].Trim();
                            if (second.Length == 0) second = null;
                            value = value[..cut];
                        }
                        if (!Uri.TryCreate(value, UriKind.Absolute, out var address) || address.Scheme is not ("http" or "https")) { Not($"{named}: not an address on the web", value); return; }
                        online.Add((value, second));
                        break;
                    case OutputKinds.Link:
                        // the number of another record of the project: a link to its document; one no record has stays, as a note named by its field
                        foreach (var number in ExportCollector.Divided(value, LinkMarks?.FirstOrDefault(m => string.Equals(m.Key, field, StringComparison.OrdinalIgnoreCase)).Value).Select(v => v.Trim()).Where(v => v.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase))
                        {
                            if (OtherRecords is not null && OtherRecords.TryGetValue(number.ToUpperInvariant(), out var there)) { ArchiveOutput.Relate(work, there.Reference(), "Related record"); links++; }
                            else
                            {
                                work.WithStatement(Aat.Note, number, s => s.WithName(row.Label ?? field, n => n.WithClassifiedAs(Aat.DisplayName)));
                                noRecord++; noRecordExample ??= number;
                            }
                        }
                        break;
                    case OutputKinds.Manifest: case OutputKinds.ImageService: case OutputKinds.ImageFile: case OutputKinds.WebPage:
                        // said of the thing on the shelf, as the examples say it of an object: of each copy, when the copies are known
                        if (SourceReadings.IsWebAddress(value)) { digitals.Add((row.As, value, named)); break; }
                        work.WithStatement(Aat.Note, value, s => s.WithName(row.Label ?? field, n => n.WithClassifiedAs(Aat.DisplayName)));
                        Counted($"{named}: not an address on the web, kept as a note");
                        return;
                    case OutputKinds.Year: year ??= value; break;
                    case OutputKinds.Location: locations.Add(value); break;
                    case OutputKinds.Accession: accessions.Add(value); break;
                    case OutputKinds.AccessionNote: accessionNotes.Add(value); break;
                    // the names: written below from what the store decided of them; here only counted as read
                    case OutputKinds.Maker: case OutputKinds.Publisher: case OutputKinds.Place: case OutputKinds.Subject: case OutputKinds.Genre: case OutputKinds.Names: case OutputKinds.Shown: case OutputKinds.MadeAt: case OutputKinds.Material: case OutputKinds.Technique: break;
                    default: Not($"{named}: \"{row.As}\" is not a thing a field can become", value); return;
                }
                Did(row);
            }

            if (marcFields is not null)
                foreach (var f in marcFields)
                {
                    if (f.Subfields.Count == 0) { if (f.Text.Trim() is { Length: > 0 } whole) Apply(profile.RowFor(f.Tag, null, whole), f.Tag, null, whole); continue; }
                    // a row takes the subfields its code names: one letter, each occurrence a value; several, together as one value;
                    // a row with no code takes what no other row does
                    // (rows with an expression are for the fields whose whole text it matches, and are tried first)
                    var rows = profile.Rows.Where(r => r.Field == f.Tag && r.Matches is not null && OutputProfile.Fits(r, f.Text)).Concat(profile.Rows.Where(r => r.Field == f.Tag && r.Matches is null)).ToList();
                    var rest = rows.FirstOrDefault(r => r.Code is null);
                    var together = new List<(OutputRow Row, List<(char Code, string Text)> Parts)>();
                    // a statement is kept as written; anything else loses the punctuation that ends an element in a record
                    string Clean(OutputRow row, string v) => row.As == OutputKinds.Statement ? v.Trim() : MarcKnowledge.Tidy(v);
                    foreach (var (code, text) in f.Subfields)
                    {
                        if (text.Trim().Length == 0) continue;
                        var row = rows.FirstOrDefault(r => r.Code is not null && r.Code.Contains(code)) ?? rest;
                        if (row is null) { Not($"{f.Tag} ${code}: not in the profile", text); continue; }
                        if (row.Code is { Length: 1 }) { Apply(row, f.Tag, row.Code, Clean(row, text)); continue; }
                        if (together.FirstOrDefault(t => ReferenceEquals(t.Row, row)).Parts is { } parts) parts.Add((code, text.Trim())); else together.Add((row, [(code, text.Trim())]));
                    }
                    foreach (var (row, parts) in together)
                    {
                        // a series and an online address are two things in one field: the first subfield of the code, and the rest
                        if (row.As is OutputKinds.Series or OutputKinds.Access)
                        {
                            var first = Clean(row, string.Join(' ', parts.Where(p => p.Code == row.Code![0]).Select(p => p.Text)));
                            var others = Clean(row, string.Join(' ', parts.Where(p => p.Code != row.Code![0]).Select(p => p.Text)));
                            if (first.Length == 0) Not($"{f.Tag} ${row.Code}: no ${row.Code![0]} in the field", others);
                            else Apply(row, f.Tag, row.Code, first, others.Length > 0 ? others : null);
                        }
                        else Apply(row, f.Tag, row.Code, Clean(row, string.Join(' ', parts.Select(p => p.Text))));
                    }
                }
            else foreach (var (path, text) in record)
            {
                if (text.Trim() is not { Length: > 0 } value) continue;
                if (coded.TryGetValue(path, out var how))
                    foreach (var (code, part) in OutputProfiles.Parts(value, how.Separator, how.Regex)) { if (part.Length > 0) Apply(profile.RowFor(path, code, part), path, code, part); }
                else { var row = profile.RowFor(path, null, value); foreach (var one in Several(path, value, row?.As)) Apply(row, path, null, one); }
            }

            // the names of the record, each the entity it was decided to be
            Activity? publishing = null;
            Activity Published() => publishing ??= new Activity { ClassifiedAs = [Publishing] };
            var otherUses = new List<Activity>();
            var names = await namesOf(dataset, profile.System, id, ct);
            // whom the record's own subjects name: the entity of each subject, and of each part of a heading ("Constable, John--Exhibitions")
            var subjects = names.Where(n => n.EntityId is not null && profile.Row(n.Field)?.As == OutputKinds.Subject).Select(n => n.EntityId!).ToHashSet(StringComparer.Ordinal);
            void About(LinkedArtObject what) { if (!(work.About ??= []).Any(a => a.Id == what.Id)) work.About.Add(what); }
            foreach (var name in names)
            {
                var row = profile.Row(name.Field);
                if (row?.As is null) { Not($"{name.Field}: names with no row of the profile saying what they are to the record", name.Raw); continue; }
                if (row.As is OutputKinds.Shown or OutputKinds.MadeAt or OutputKinds.Material or OutputKinds.Technique) { Not($"{name.Field}: \"{row.As}\" is said of a record that is an image{(row.As == OutputKinds.Shown ? "" : " or another object")}, and the record is a text", name.Raw); continue; }
                if (row.As is not (OutputKinds.Maker or OutputKinds.Publisher or OutputKinds.Place or OutputKinds.Subject or OutputKinds.Genre) || (row.Administrative && use != "full")) continue;
                if (name.Under) continue;
                if (name.EntityId is null || name.Class is not { } cls)
                {
                    // a list's members follow, each with its own entity; what a person said is no name is left out by that decision
                    if (name.Method == DecisionMethod.List) continue;
                    Not(name.Method == DecisionMethod.NotAName ? $"{name.Field}: said by a person to be no name" : $"{name.Field}: a name with no entity yet", name.Raw);
                    continue;
                }
                var entity = EntityDocument.Reference(name.EntityId, cls, name.Label);
                Named.Add(name.EntityId);
                switch (row.As)
                {
                    case OutputKinds.Subject: About(entity); break;
                    case OutputKinds.Genre when entity is LinkedArtNet.Type kind: work.WithClassifiedAs(kind); break;
                    case OutputKinds.Place when entity is Place at: (Published().TookPlaceAt ??= []).Add(at); hasPublishing = true; break;
                    case OutputKinds.Publisher when entity is Actor who: (Published().CarriedOutBy ??= []).Add(who); hasPublishing = true; break;
                    case OutputKinds.Maker when entity is Actor maker:
                        var said = TrailingRole.Match(name.Raw) is { Success: true } m ? m.Groups[1].Value.Trim() : null;
                        var role = said is null ? null : profile.RoleOf(said);
                        // (a bracket after a body's name is mostly a qualifier, "Bonhams (Firm)": only a field said to carry roles reports one it does not know)
                        if (said is not null && role is null && row.RoleInBrackets) Not($"{name.Field}: a role not in the table: {said.ToLowerInvariant()}", name.Raw);
                        var activity = role?.Activity;
                        if (role is not null)
                        {
                            (activity, var by) = profile.ActivityOf(role, said!, name.EntityId, subjects.Contains(name.EntityId));
                            if (by == "entity") Counted($"{name.Field}: a role written as a person said of that entity ({said!.ToLowerInvariant()}: {(activity == "Other" ? "what the work is about" : "a maker")})");
                            else if (by == "rule") Counted($"{name.Field}: a role written as what the work is about, the record's subjects naming them too ({said!.ToLowerInvariant()})");
                        }
                        if (role is not null && activity != "Creation")
                        {
                            // a role that is not a part in making the WORK goes where it belongs (the first converter's notes: "binder and
                            // printer are Production on HMO", "former owner, donor ... to Provenance Statement", "addressee becomes a subject")
                            var kind = new LinkedArtNet.Type(role.Id, role.Label);
                            switch (activity)
                            {
                                case "Production":      // made the copy: a part of each copy's production, with the role
                                    onCopies.Add(c => { if (c is HumanMadeObject made) ((made.ProducedBy ??= new Production()).Part ??= []).Add(new Production { CarriedOutBy = [maker], ClassifiedAs = [kind] }); });
                                    break;
                                case "Provenance":      // owned or gave the copy: a provenance statement on each copy, as written
                                    var owned = name.Raw;
                                    onCopies.Add(c => c.WithStatement(Aat.ProvenanceStatement, owned));
                                    break;
                                case "Activity":        // the publisher, said among the makers: the publishing is theirs
                                    (Published().CarriedOutBy ??= []).Add(maker); hasPublishing = true;
                                    break;
                                case "Publication":     // had a hand in its being issued (a bookseller): an activity of its own the work was used for, of the role's kind
                                    // (not a part of the Publishing: the schema allows an activity under used_for no parts; the owner, 2026-12-05: "a second used_for")
                                    otherUses.Add(new Activity { ClassifiedAs = [kind], CarriedOutBy = [maker] });
                                    break;
                                case "Other":           // written to, not written by: what the work is about
                                    About(maker);
                                    break;
                                default: Not($"{name.Field}: a role of the kind {activity} ({said!.ToLowerInvariant()}): not written yet", name.Raw); break;
                            }
                            break;
                        }
                        var part = new Creation { CarriedOutBy = [maker] };
                        if (role is not null) part.ClassifiedAs = [new LinkedArtNet.Type(role.Id, role.Label)];
                        ((work.CreatedBy ??= new Creation()).Part ??= []).Add(part);
                        break;
                    default: Not($"{name.Field}: an entity of class {cls} where the profile says {row.As}", name.Raw); break;
                }
            }
            if (year is not null)
            {
                var parsed = _dates.Parse(year);
                if (parsed.TimeSpan is { } span) { Published().TimeSpan = span; span.WithName(year, n => n.WithClassifiedAs(Aat.DisplayName)); hasPublishing = true; }
                else Not("year: a date not understood", year);
            }
            if (hasPublishing) otherUses.Insert(0, publishing!);
            if (otherUses.Count > 0) work.UsedFor = otherUses;

            // a record with online copies and no place it is kept has no copy on a shelf
            var keys = locations.Count == 0 && online.Count > 0 ? [] : CopyKeys(locations, accessions);
            var copies = new List<HumanMadeObject>();
            for (var i = 0; i < keys.Count; i++)
            {
                var copy = new HumanMadeObject().WithContext().WithId($"{@base}{profile.CopyPath}{id}/{keys[i]}");
                foreach (var say in onCopies) say(copy);
                if (accessionWritten && i < accessions.Count && accessions.Count == locations.Count) copy.WithIdentifier(accessions[i], a => a.AsAccessionNumber());
                copy.Carries = [new LinguisticObject().WithId(work.Id).WithLabel(work.Label)];
                // where the copy is kept: a place of the profile's table (the copies are in step with the locations)
                if (locationWritten && i < locations.Count)
                {
                    if (profile.Locations.FirstOrDefault(kv => string.Equals(kv.Key, locations[i], StringComparison.Ordinal)).Value is { } kept)
                    {
                        copy.CurrentLocation = new Place().WithId(@base + kept.Path).WithLabel(kept.Label);
                        placesUsed.TryAdd(kept.Path, kept.Label);
                    }
                    else if (FirstStands)
                    {
                        // of a source read as a person confirmed, a value the table does not have names the place itself
                        var minted = Beside(profile, "place/") + SeriesKey(locations[i]);
                        copy.CurrentLocation = new Place().WithId(@base + minted).WithLabel(locations[i]);
                        placesUsed.TryAdd(minted, locations[i]);
                    }
                    else Not("a copy's location: not in the profile's table of places", locations[i]);
                }
                copies.Add(copy);
            }
            // the record's picture or page: of each copy
            foreach (var (kind, address, named) in digitals)
            {
                if (copies.Count == 0) { Not($"{named}: \"{kind}\" is said of a copy, and the record has none on a shelf", address); continue; }
                foreach (var copy in copies) Digital(copy, kind, address);
            }
                // accession numbers from a note: the note does not say which copy, so only where it can be told (the first converter's rule)
            if (accessionNotes.Count > 1) Not("accession numbers in more than one note: not shared out among the copies", string.Join(" || ", accessionNotes));
            else if (accessionNotes.Count == 1)
            {
                void Number(HumanMadeObject copy, string number)
                {
                    if (copy.IdentifiedBy?.OfType<Identifier>().Any(i => i.Content == number) != true) copy.WithIdentifier(number, a => a.AsAccessionNumber());
                }
                var numbers = accessionNotes[0].Split([',', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Where(n => !profile.AccessionNoteWords.Contains(n, StringComparer.Ordinal)).ToList();
                if (copies.Count == 1) Number(copies[0], accessionNotes[0]);
                else if (numbers.Count == copies.Count) for (var i = 0; i < numbers.Count; i++) Number(copies[i], numbers[i]);
                else if (numbers.Count == 1) foreach (var copy in copies) Number(copy, numbers[0]);
                else if (numbers.Count > 0) Not($"accession numbers in a note: {(numbers.Count > copies.Count ? "more" : "fewer")} numbers than copies, not shared out", accessionNotes[0]);
            }

            // a record number that is the book's ISBN (the profile says the catalogue did so): said as an ISBN too, where the check digit agrees
            if (profile.RecordNumberMayBeIsbn && (Isbn.HasForm10(id) || (id.Length == 13 && id.All(char.IsAsciiDigit))))
            {
                void Count(string what) => placed[what] = placed.GetValueOrDefault(what) + 1;
                if (!(Isbn.Valid10(id) || Isbn.Valid13(id))) Count("record number: has an ISBN's form and fails its check digit (not written as an ISBN)");
                else
                {
                    var stated = (work.IdentifiedBy ?? []).OfType<Identifier>().Where(i => i.ClassifiedAs?.Any(c => c.Id?.EndsWith("/300417443", StringComparison.Ordinal) == true) == true)
                        .Select(i => Isbn.Plain(i.Content ?? "")).ToHashSet(StringComparer.Ordinal);
                    if (stated.Contains(id) || (id.Length == 10 && stated.Contains(Isbn.To13(id)))) Count("record number: the ISBN the record already states");
                    else
                    {
                        work.WithIdentifier(id, i => i.WithClassifiedAs(Aat.Isbn));
                        Count(stated.Count == 0 ? "record number: written as an ISBN too" : "record number: written as an ISBN too, where the record states another ISBN");
                    }
                }
            }

            await WriteAsync(folder, $"{profile.WorkPath}{id}", work, ct);
            foreach (var (copy, key) in copies.Zip(keys)) await WriteAsync(folder, $"{profile.CopyPath}{id}/{key}", copy, ct);
            // the online copies: each a digital object that carries the work, read at its address
            for (var i = 0; i < online.Count; i++)
            {
                var digital = new DigitalObject().WithContext().WithId($"{@base}{profile.DigitalPath}{id}/{i + 1}");
                foreach (var say in onCopies) say(digital);
                digital.DigitallyCarries = [new LinguisticObject().WithId(work.Id).WithLabel(work.Label)];
                digital.AccessPoint = [new DigitalObject().WithId(online[i].Address)];
                if (online[i].Note is { } note) digital.WithStatement(Aat.Note, note);
                await WriteAsync(folder, $"{profile.DigitalPath}{id}/{i + 1}", digital, ct);
            }
            written++; copiesWritten += copies.Count + online.Count;
            if (written % 2000 == 0) progress?.Report($"{written:N0} records written");
            if (limit is { } most && written >= most) break;
        }
        // the places copies were found to be kept in: a document each, within the one the profile says they all lie in
        if (placesUsed.Count > 0 && profile.LocationsWithin is { } within)
            await WriteAsync(folder, within.Path, new Place().WithContext().WithId(@base + within.Path).WithLabel(within.Label).WithName(within.Label, n => n.AsPrimaryName()), ct);
        foreach (var (path, label) in placesUsed)
        {
            var place = new Place().WithContext().WithId(@base + path).WithLabel(label).WithName(label, n => n.AsPrimaryName());
            if (profile.LocationsWithin is { } inside) place.PartOf = [new Place().WithId(@base + inside.Path).WithLabel(inside.Label)];
            await WriteAsync(folder, path, place, ct);
        }
        // the series the works were found to be parts of: a text each, named as first met
        foreach (var (path, (label, kind)) in seriesUsed)
        {
            var series = new LinguisticObject().WithContext().WithId(@base + path).WithLabel(label).WithName(label, n => n.AsPrimaryName());
            if (kind is not null) series.WithClassifiedAs(T(kind));
            await WriteAsync(folder, path, series, ct);
        }
        if (seriesUsed.Count > 0) progress?.Report($"{seriesUsed.Count:N0} series written");
        return new(read, written, copiesWritten, leftOut, placed, notPlaced, links, noRecord, noRecordExample);
    }

    /// <summary>
    /// The address of a series, from its title: the title in small letters with what is not a letter or digit as one hyphen (so
    /// "Studies in British art." and "Studies in British Art" are one series), cut at sixty, with eight letters of its hash so two
    /// long titles never share one. A series is NOT an aligned entity: two spellings that differ in more than that are two series.
    /// </summary>
    public static string SeriesKey(string title)
    {
        var folded = string.Join('-', Regex.Split(title.Normalize(System.Text.NormalizationForm.FormKC).ToLowerInvariant(), @"[^\p{L}\p{Nd}]+").Where(p => p.Length > 0));
        var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(folded)))[..8].ToLowerInvariant();
        return (folded.Length > 60 ? folded[..60].TrimEnd('-') : folded) + "-" + hash;
    }

    private static async Task WriteAsync(string folder, string relative, LinkedArtObject doc, CancellationToken ct)
    {
        var safe = string.Join('/', relative.Split('/').Select(s => string.Concat(s.Select(c => Array.IndexOf(Path.GetInvalidFileNameChars(), c) >= 0 ? '_' : c))));
        var path = Path.Combine(folder, safe.Replace('/', Path.DirectorySeparatorChar) + ".json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(path, LinkedArtJson.Serialize(doc), ct);
    }
}
