using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace LinkedArtNet.Alignment.Training;

/// <summary>
/// THE TRAINING ARCHIVE (docs/20, lesson 15): the papers of one garden designer, written by hand as a tree of descriptions
/// (training/archive.json) and made into the file an archive's system would export, EAD 2002, with a key that has a line for
/// every name the file tags. Nothing here is drawn by chance: the same table makes the same file. The people of the
/// institution and its clients are invented; the designers, architects, nurseries and societies are real, under the
/// identifiers the library's sources give them.
/// </summary>
public static class TrainingArchive
{
    /// <summary>The lesson the archive's key lines belong to.</summary>
    public const int Lesson = 15;

    /// <summary>A name as the table writes it.</summary>
    /// <param name="El">The EAD element: persname, corpname, famname, geogname, subject or genreform.</param>
    /// <param name="As">Where the file has it: "names" (the description's index terms), "creator" (its origination) or "text"
    /// (tagged within its prose, where the table's prose must tag it).</param>
    /// <param name="Answer">An authority record by its short number, "tgn:" or "aat:" and a number, or "own:" and a name.</param>
    /// <param name="Cites">An identifier the archivist gave with the name, as "source:number".</param>
    public sealed record Name(string El, string Written, string Answer, string As = "names", string? Cites = null, string? Role = null, bool Alone = true, string? Why = null);

    /// <summary>A description: the collection, a series, a file or an item.</summary>
    /// <param name="N">Its number under its parent: its reference is the parent's, a slash and this.</param>
    /// <param name="Ref">The reference of the top description, which has no parent.</param>
    /// <param name="Normal">The date as a machine reads it (ISO 8601), where the date as written has one.</param>
    /// <param name="Link">Records of the library this description points at, by their numbers.</param>
    public sealed record Node(string Level, string Title, string Date, int? N = null, string? Ref = null, string? Normal = null, string? Extent = null,
        string? Scope = null, string? Bioghist = null, string? Custodhist = null, string? Arrangement = null, string? Access = null, string? Repository = null,
        List<string>? Link = null, List<Name>? Names = null, List<Node>? Children = null);

    public static Node Read(string path) => JsonSerializer.Deserialize<Node>(File.ReadAllText(path), TrainingSet.Json) ?? throw new InvalidDataException($"{path} holds no description.");

    public static string Address(string answer) =>
        answer.StartsWith("tgn:", StringComparison.Ordinal) ? "http://vocab.getty.edu/tgn/" + answer[4..]
        : answer.StartsWith("aat:", StringComparison.Ordinal) ? "http://vocab.getty.edu/aat/" + answer[4..]
        : TrainingSet.Address(answer);

    /// <summary>Every description with its reference, the top first and each parent before its children.</summary>
    public static IEnumerable<(string Ref, Node Node)> Walk(Node top)
    {
        var reference = top.Ref ?? throw new InvalidDataException("The top description has no reference.");
        return Under(reference, top);

        static IEnumerable<(string, Node)> Under(string reference, Node node)
        {
            yield return (reference, node);
            foreach (var child in node.Children ?? [])
            {
                var n = child.N ?? throw new InvalidDataException($"A description under {reference} ('{child.Title}') has no number.");
                foreach (var below in Under(reference + "/" + n.ToString(CultureInfo.InvariantCulture), child)) yield return below;
            }
        }
    }

    private static readonly Regex BareAmpersand = new(@"&(?![a-z]+;|#\d+;)", RegexOptions.Compiled);

    /// <summary>Prose as the table writes it, with any names it tags, as the paragraph of an element.</summary>
    private static XElement Prose(string element, string text) =>
        new(element, XElement.Parse("<p>" + BareAmpersand.Replace(text, "&amp;") + "</p>", LoadOptions.PreserveWhitespace));

    private static XElement Named(Name name)
    {
        var el = new XElement(name.El, name.Written);
        if (name.Role is not null) el.SetAttributeValue("role", name.Role);
        if (name.Cites?.Split(':', 2) is [var source, var number]) { el.SetAttributeValue("source", source); el.SetAttributeValue("authfilenumber", number); }
        return el;
    }

    /// <summary>The archive as EAD 2002. <paramref name="titleOf"/> gives the title of a library record a description points at.</summary>
    public static XDocument Ead(Node top, Func<string, string?> titleOf)
    {
        var all = Walk(top).ToList();
        if (all.GroupBy(x => x.Ref).FirstOrDefault(g => g.Count() > 1) is { } twice) throw new InvalidDataException($"Two descriptions have the reference {twice.Key}.");
        foreach (var (reference, node) in all)
            foreach (var name in (node.Names ?? []).Where(n => n.As == "text"))
                if (!string.Concat(node.Scope, node.Bioghist, node.Custodhist, node.Arrangement).Contains($"<{name.El}>{name.Written}</{name.El}>", StringComparison.Ordinal))
                    throw new InvalidDataException($"{reference}: '{name.Written}' is said to be tagged in the prose and is not.");

        XElement[] Body(string reference, Node node)
        {
            var names = node.Names ?? [];
            var did = new XElement("did", new XElement("unitid", reference), new XElement("unittitle", node.Title));
            var date = new XElement("unitdate", node.Date);
            if (node.Normal is not null) date.SetAttributeValue("normal", node.Normal);
            did.Add(date);
            if (node.Extent is not null) did.Add(new XElement("physdesc", new XElement("extent", node.Extent)));
            if (node.Repository is not null) did.Add(new XElement("repository", node.Repository));
            if (names.Where(n => n.As == "creator").ToList() is { Count: > 0 } creators) did.Add(new XElement("origination", new XAttribute("label", "Creator"), creators.Select(Named)));
            var body = new List<XElement> { did };
            if (node.Bioghist is not null) body.Add(Prose("bioghist", node.Bioghist));
            if (node.Scope is not null) body.Add(Prose("scopecontent", node.Scope));
            if (node.Arrangement is not null) body.Add(Prose("arrangement", node.Arrangement));
            if (node.Custodhist is not null) body.Add(Prose("custodhist", node.Custodhist));
            if (node.Access is not null) body.Add(Prose("accessrestrict", node.Access));
            if (node.Link is { Count: > 0 } links)
            {
                var p = new XElement("p", "In the library, with her annotations: ");
                for (var i = 0; i < links.Count; i++)
                {
                    var title = titleOf(links[i]) ?? throw new InvalidDataException($"{reference} points at {links[i]}, which the library does not have.");
                    if (i > 0) p.Add("; ");
                    p.Add(new XElement("bibref", new XElement("title", title.TrimEnd(' ', '.', '/', ':')), " ", new XElement("num", new XAttribute("type", "library"), links[i])));
                }
                p.Add(".");
                body.Add(new XElement("relatedmaterial", p));
            }
            if (names.Where(n => n.As == "names").ToList() is { Count: > 0 } indexed) body.Add(new XElement("controlaccess", indexed.Select(Named)));
            return [.. body];
        }

        XElement Component(string reference, Node node) => new("c", new XAttribute("level", node.Level), Body(reference, node),
            (node.Children ?? []).Select(child => Component(reference + "/" + child.N!.Value.ToString(CultureInfo.InvariantCulture), child)));

        var root = top.Ref!;
        return new XDocument(new XElement("ead",
            new XElement("eadheader",
                new XElement("eadid", new XAttribute("countrycode", "GB"), root),
                new XElement("filedesc", new XElement("titlestmt", new XElement("titleproper", top.Title)))),
            new XElement("archdesc", new XAttribute("level", top.Level), Body(root, top),
                new XElement("dsc", new XAttribute("type", "combined"),
                    (top.Children ?? []).Select(child => Component(root + "/" + child.N!.Value.ToString(CultureInfo.InvariantCulture), child))))));
    }

    /// <summary>The archive's answer key: a line for every name the file tags, under the reference of the description that has it.</summary>
    public static List<KeyLine> Key(Node top) =>
        [.. Walk(top).SelectMany(x => (x.Node.Names ?? []).Select(n => new KeyLine(x.Ref, Lesson, n.El, n.Written, Address(n.Answer), n.Alone, n.Why)))];

    /// <summary>Makes the archive's files in <paramref name="folder"/> from <c>archive.json</c> beside them: <c>archive.ead.xml</c> and <c>archive-key.json</c>.</summary>
    public static (int Descriptions, int Names) Make(string folder, Func<string, string?> titleOf)
    {
        var top = Read(Path.Combine(folder, "archive.json"));
        Ead(top, titleOf).Save(Path.Combine(folder, "archive.ead.xml"));
        var key = Key(top);
        File.WriteAllText(Path.Combine(folder, "archive-key.json"), JsonSerializer.Serialize(key, TrainingSet.Json));
        return (Walk(top).Count(), key.Count);
    }
}
