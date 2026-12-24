using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using LinkedArtNet.Alignment.Reconciliation;

namespace LinkedArtNet.Alignment.Import;

/// <summary>
/// What is known of Encoded Archival Description without being told by a project, as <see cref="MarcKnowledge"/> is for MARC:
/// which elements name a person, a family, a body, a place, a subject or a genre, the contexts those names are gathered in,
/// what a source system of an archive's descriptions is called, and how an authority file's number on a name is written as an
/// address.
/// </summary>
/// <remarks>
/// Sources. The element and attribute names are those of the EAD 2002 Tag Library (Society of American Archivists and the Library
/// of Congress, https://www.loc.gov/ead/tglib/) and of the EAD3 Tag Library (Society of American Archivists,
/// https://www.loc.gov/ead/EAD3taglib/), written here from my own knowledge of both and to be checked against them. The codes
/// taken for an authority file ("lcnaf", "naf", "lcsh", "ulan", "tgn", "aat", "viaf", "wikidata") are the ones I know archives
/// to write in the "source" attribute; the list is mine and is not from a published table.
/// </remarks>
public static class EadKnowledge
{
    /// <summary>The fields a name of a description is kept under: who the material came from; the description's index terms; a name tagged in its prose.</summary>
    public const string Creator = "creator", Names = "names", Text = "text";

    public const string Person = "archperson", Family = "archfamily", Body = "archbody", Place = "archplace", Subject = "archsubject", Genre = "archgenre";

    /// <summary>The contexts an archive's names are gathered in. A subject heading is kept whole.</summary>
    public static IReadOnlyDictionary<string, ContextRuleJson> Contexts => new Dictionary<string, ContextRuleJson>(StringComparer.OrdinalIgnoreCase)
    {
        [Person] = new([EntityClass.Person], "marc", AssertedField: "identifiers", Label: "person (archive)", About: "A person an archive's description names: as the creator of the material, as an index term, or tagged in its text (EAD persname)."),
        [Family] = new([EntityClass.Group], "marc", AssertedField: "identifiers", Label: "family (archive)", About: "A family an archive's description names: as the creator of the material, as an index term, or tagged in its text (EAD famname)."),
        [Body] = new([EntityClass.Group], "marc", NamesAgents: true, AssertedField: "identifiers", Label: "body (archive)", About: "An organisation an archive's description names: as the creator of the material, as an index term, or tagged in its text (EAD corpname)."),
        [Place] = new([EntityClass.Place], Qualified: true, AssertedField: "identifiers", Label: "place (archive)", About: "A place an archive's description names, as an index term or tagged in its text (EAD geogname)."),
        [Subject] = new([EntityClass.Type, EntityClass.Person, EntityClass.Group, EntityClass.Place, EntityClass.Event], Home: "lcsh", AssertedField: "identifiers", Label: "subject (archive)", About: "What the described material is about, as an archive's description indexes it (EAD subject)."),
        [Genre] = new([EntityClass.Type], AssertedField: "identifiers", Label: "genre or form (archive)", About: "What kind of material is described: letters, photographs, diaries (EAD genreform)."),
    };

    /// <summary>A source system of an archive's descriptions, as a project's rules describe it.</summary>
    public static SourceSystemJson System => new("Archive catalogue", "reference code (EAD unitid)");

    /// <summary>
    /// The rules with what reading an archive's descriptions needs: the contexts above that the rules lack, and the source
    /// system where the rules do not describe it. Nothing else is changed, and nothing the rules already say is replaced. The
    /// rules themselves are answered when they lacked nothing.
    /// </summary>
    public static ProjectManifest AddTo(ProjectManifest manifest, string system)
    {
        var lacked = Contexts.Where(c => !manifest.Contexts.ContainsKey(c.Key)).ToList();
        var described = manifest.Systems.ContainsKey(system);
        if (lacked.Count == 0 && described) return manifest;
        var contexts = new Dictionary<string, ContextRuleJson>(manifest.Contexts, StringComparer.OrdinalIgnoreCase);
        foreach (var (name, rule) in lacked) contexts[name] = rule;
        var systems = new Dictionary<string, SourceSystemJson>(manifest.Systems, StringComparer.OrdinalIgnoreCase);
        if (!described) systems[system] = System;
        return manifest with { Contexts = contexts, Systems = systems };
    }

    /// <summary>The context a naming element's text is gathered in; null for an element that names nothing gathered. A plain "name", whose kind the description does not say, is read as a person.</summary>
    public static string? ContextOf(string element) => element switch
    {
        "persname" or "name" => Person,
        "famname" => Family,
        "corpname" => Body,
        "geogname" => Place,
        "subject" => Subject,
        "genreform" => Genre,
        _ => null,
    };

    /// <summary>
    /// The address an identifier on a name stands for: a full http or https address as it stands; a number of an authority
    /// file the "source" names, as that file's address for it; null for anything else, which is left out.
    /// </summary>
    public static string? Identifier(string? source, string? number)
    {
        number = number?.Trim();
        if (string.IsNullOrEmpty(number)) return null;
        if (Uri.TryCreate(number, UriKind.Absolute, out var address) && address.Scheme is "http" or "https") return number;
        var plain = new string([.. number.Where(c => !char.IsWhiteSpace(c))]);
        if (plain.Length == 0 || plain.Any(c => !(char.IsAsciiLetterOrDigit(c) || c is '-' or '_'))) return null;
        return source?.Trim().ToLowerInvariant() switch
        {
            "lcnaf" or "naf" => AuthorityUris.LocNames + plain,
            "lcsh" => AuthorityUris.LocSubjects + plain,
            "ulan" => AuthorityUris.Ulan + plain,
            "tgn" => AuthorityUris.Tgn + plain,
            "aat" => AuthorityUris.Aat + plain,
            "viaf" => AuthorityUris.Viaf + plain,
            "wikidata" => AuthorityUris.Wikidata + plain,
            _ => null,
        };
    }
}

/// <summary>
/// Reads an archive's descriptions as EAD (EAD 2002 by its DTD or its schema, and EAD3) without rules from a project, as
/// <see cref="MarcCollector"/> reads MARC: ONE RECORD FOR EACH DESCRIPTION, the top one ("archdesc") and every component
/// below it to any depth, each with the record it is a part of. The names of a record are those its own description TAGS:
/// who the material came from ("origination"), its index terms ("controlaccess"), and the names marked in its title and its
/// prose. Prose that tags nothing is kept as text and is not read for names; and a name is a record's only where it is
/// written: nothing said of a series is repeated on the files and items below it.
/// </summary>
public static class EadReader
{
    private static readonly Regex Component = new("^c(0[1-9]|1[0-2])?$", RegexOptions.Compiled);
    private static readonly Regex YearNormal = new(@"(?<![0-9])(1[0-9]{3}|20[0-9]{2})", RegexOptions.Compiled);
    private static readonly Regex YearWritten = new(@"\b(1[0-9]{3}|20[0-9]{2})\b", RegexOptions.Compiled);
    private static readonly Regex Spaces = new(@"\s+", RegexOptions.Compiled);
    private static readonly Regex SpaceBeforeStop = new(@" (?=[,;:.)\]])", RegexOptions.Compiled);

    /// <summary>The prose of a description that is kept, each under the name a record's fields give it.</summary>
    private static readonly (string Element, string Field)[] Prose =
    [
        ("scopecontent", "scope"), ("bioghist", "bioghist"), ("accessrestrict", "accessrestrict"), ("userestrict", "userestrict"), ("custodhist", "custodhist"),
        ("acqinfo", "acqinfo"), ("arrangement", "arrangement"), ("relatedmaterial", "relatedmaterial"), ("note", "note"), ("odd", "note"),
    ];

    /// <summary>Elements written within a line of text: no space is put where one begins or ends.</summary>
    private static readonly HashSet<string> Inline = new(StringComparer.Ordinal)
    {
        "emph", "title", "persname", "corpname", "famname", "geogname", "name", "subject", "genreform", "function", "occupation", "date", "unitdate", "num", "abbr", "expan",
        "ref", "extref", "archref", "bibref", "foreign", "quote", "part", "span",
    };

    /// <summary>The descriptions of an EAD file, or of each file of a set in its order: the top one, then its components in the order written, each before its own.</summary>
    public static IEnumerable<MarcCollector.Read> Records(string path)
    {
        foreach (var file in ExportProfiler.SetFiles(path))
            foreach (var record in OfFile(file))
                yield return record;
    }

    private static IEnumerable<MarcCollector.Read> OfFile(string file)
    {
        var root = ExportProfiler.LoadXml(file).Root;
        if (root is null || root.Name.LocalName != "ead" || Child(root, "archdesc") is not { } top) yield break;
        // an archive that gives its top description no reference code is named by the file's own identifier, or by the file
        var fileId = Plain(Child(Child(root, "eadheader"), "eadid")) is { Length: > 0 } eadid ? eadid
            : Plain(Child(Child(root, "control"), "recordid")) is { Length: > 0 } recordId ? recordId : Path.GetFileNameWithoutExtension(file);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var record in Below(top, null, 0, fileId, seen)) yield return record;
    }

    private static IEnumerable<MarcCollector.Read> Below(XElement description, string? parent, int position, string fileId, HashSet<string> seen)
    {
        var did = Child(description, "did");
        var written = Children(did, "unitid").Select(Plain).FirstOrDefault(t => t.Length > 0);
        // the reference code as written. Where there is none, or the file has it already: the component's own "id" in the
        // file (which an archive's system keeps from one export to the next), said with the file's identifier so that two files
        // of a set cannot share it; and only where it has neither, its place among the parent's parts, which moves when a
        // part is put in before it (the owner, 2026-12-24)
        var own = ((string?)description.Attribute("id"))?.Trim();
        var id = written is not null && !seen.Contains(written) ? written : parent is null ? fileId
            : own is { Length: > 0 } && !seen.Contains($"{fileId}#{own}") ? $"{fileId}#{own}" : $"{parent}/[{position}]";
        while (!seen.Add(id)) id += "'";
        yield return Read(description, did, id, parent);
        var parts = (description.Name.LocalName == "archdesc" ? Own(description).Where(e => e.Name.LocalName == "dsc").SelectMany(d => d.Elements()) : description.Elements())
            .Where(e => Component.IsMatch(e.Name.LocalName));
        var at = 0;
        foreach (var part in parts)
            foreach (var record in Below(part, id, ++at, fileId, seen))
                yield return record;
    }

    private static MarcCollector.Read Read(XElement description, XElement? did, string id, string? parent)
    {
        var names = new List<MarcCollector.Yielded>();
        var fields = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        void Field(string key, string? value) { if (string.IsNullOrEmpty(value)) return; if (!fields.TryGetValue(key, out var l)) fields[key] = l = []; if (!l.Contains(value)) l.Add(value); }

        var title = Children(did, "unittitle").Select(Plain).FirstOrDefault(t => t.Length > 0);
        var dated = Children(did, "unitdate").Concat(Children(did, "unitdatestructured")).Concat(Children(did, "unittitle").SelectMany(t => t.Descendants().Where(e => e.Name.LocalName == "unitdate")))
            .FirstOrDefault(e => Plain(e).Length > 0 || Normal(e) is not null);
        var date = dated is null ? null : Plain(dated);
        var normal = dated is null ? null : Normal(dated);
        var year = normal is not null && YearNormal.Match(normal) is { Success: true } n ? n.Value : date is not null && YearWritten.Match(date) is { Success: true } w ? w.Value : null;
        Field("title", title);
        Field("date", date);
        Field("datenormal", normal);
        var level = ((string?)description.Attribute("level"))?.Trim();
        Field("level", string.Equals(level, "otherlevel", StringComparison.OrdinalIgnoreCase) ? ((string?)description.Attribute("otherlevel"))?.Trim() ?? level : level);
        Field("parent", parent);
        foreach (var extent in Children(did, "physdesc").Concat(Children(did, "physdescstructured"))) Field("extent", Plain(extent));
        foreach (var summary in Children(did, "abstract")) Field("abstract", Paragraphs(summary));
        foreach (var keeper in Children(did, "repository")) Field("repository", Plain(keeper));
        // where it is kept: "box 1", "folder 12" (the kind from the type, or EAD3's local type, where one is given)
        foreach (var box in Children(did, "container"))
            if (Plain(box) is { Length: > 0 } number)
                Field("container", (((string?)box.Attribute("type") ?? (string?)box.Attribute("localtype"))?.Trim() is { Length: > 0 } kind ? kind + " " : "") + number);
        // the numbers and targets the description itself gives (never those of a description below it): one that is the number
        // of a record of another of the project's sources is what makes a link to that record when the output is written
        foreach (var e in Own(description).Where(o => o.Name.LocalName != "dsc" && !Component.IsMatch(o.Name.LocalName)).SelectMany(o => o.DescendantsAndSelf()))
        {
            if (e.Name.LocalName == "num") Field("related", Plain(e));
            else if (e.Name.LocalName is "ref" or "extref" or "archref" or "bibref" or "ptr" or "extptr")
                foreach (var attribute in e.Attributes().Where(x => x.Name.LocalName is "href" or "target"))
                    Field("related", attribute.Value.Trim());
        }
        var prose = Own(description).Where(e => Prose.Any(p => p.Element == e.Name.LocalName)).ToList();
        foreach (var e in prose) Field(Prose.First(p => p.Element == e.Name.LocalName).Field, Paragraphs(e));

        void Named(IEnumerable<XElement> within, string field)
        {
            foreach (var e in within.SelectMany(x => x.Descendants()))
            {
                if (EadKnowledge.ContextOf(e.Name.LocalName) is not { } context || MarcKnowledge.Tidy(NameOf(e)) is not { Length: > 0 } text) continue;
                var roles = new[] { (string?)e.Attribute("role"), (string?)e.Attribute("relator") }.Select(r => r?.Trim()).Where(r => !string.IsNullOrEmpty(r)).Select(r => r!).Distinct(StringComparer.Ordinal).ToList();
                var source = (string?)e.Attribute("source");
                var identifiers = new[] { (string?)e.Attribute("authfilenumber"), (string?)e.Attribute("identifier") }.Select(i => EadKnowledge.Identifier(source, i)).Where(i => i is not null).Select(i => i!).Distinct(StringComparer.Ordinal).ToList();
                Field(field, text);
                foreach (var role in roles) Field("role", $"{text} ({role})");
                foreach (var identifier in identifiers) Field("identifiers", $"{context}: {text} = {identifier}");
                names.Add(new(context, text, field, null, roles, identifiers));
            }
        }
        Named(Children(did, "origination"), EadKnowledge.Creator);
        Named(Own(description).Where(e => e.Name.LocalName == "controlaccess"), EadKnowledge.Names);
        Named(Children(did, "unittitle").Concat(Children(did, "abstract")).Concat(prose), EadKnowledge.Text);
        return new(id, title, year, JsonSerializer.Serialize(fields), names);
    }

    private static string? Normal(XElement date) =>
        ((string?)date.Attribute("normal") ?? date.DescendantsAndSelf().Select(e => (string?)e.Attribute("standarddate")).FirstOrDefault(s => !string.IsNullOrWhiteSpace(s)))?.Trim() is { Length: > 0 } normal ? normal : null;

    private static XElement? Child(XElement? e, string name) => e?.Elements().FirstOrDefault(c => c.Name.LocalName == name);
    private static IEnumerable<XElement> Children(XElement? e, string name) => e?.Elements().Where(c => c.Name.LocalName == name) ?? [];

    /// <summary>A description's own elements: its children, and those a group of them ("descgrp") holds. Never those of a component below.</summary>
    private static IEnumerable<XElement> Own(XElement description)
    {
        foreach (var e in description.Elements())
        {
            if (e.Name.LocalName != "descgrp") { yield return e; continue; }
            foreach (var inner in Own(e)) yield return inner;
        }
    }

    /// <summary>A name as its element writes it: the parts of an EAD3 name joined ", " in their order; otherwise its text.</summary>
    private static string NameOf(XElement e)
    {
        var parts = e.Elements().Where(p => p.Name.LocalName == "part").Select(Plain).Where(p => p.Length > 0).ToList();
        return parts.Count > 0 ? string.Join(", ", parts) : Plain(e);
    }

    /// <summary>An element's text as a line: what its inline elements hold is kept, a heading is not, and spaces are closed up.</summary>
    private static string Plain(XElement? e)
    {
        if (e is null) return "";
        var sb = new StringBuilder();
        Append(e, sb);
        return SpaceBeforeStop.Replace(Spaces.Replace(sb.ToString(), " ").Trim(), "");
    }

    private static void Append(XElement e, StringBuilder sb)
    {
        foreach (var node in e.Nodes())
        {
            if (node is XText text) { sb.Append(text.Value); continue; }
            if (node is not XElement child || child.Name.LocalName == "head") continue;
            if (child.Elements().Any(p => p.Name.LocalName == "part") && EadKnowledge.ContextOf(child.Name.LocalName) is not null) { sb.Append(NameOf(child)); continue; }
            var inline = Inline.Contains(child.Name.LocalName);
            if (!inline) sb.Append(' ');
            Append(child, sb);
            if (!inline) sb.Append(' ');
        }
    }

    /// <summary>A piece of prose as text: each paragraph, list or other block of it a line of its own, its heading left out.</summary>
    private static string Paragraphs(XElement e)
    {
        var blocks = e.Elements().Where(c => c.Name.LocalName != "head" && !Inline.Contains(c.Name.LocalName) && c.Name.LocalName != "lb").ToList();
        return blocks.Count == 0 ? Plain(e) : string.Join('\n', blocks.Select(Plain).Where(t => t.Length > 0));
    }
}
