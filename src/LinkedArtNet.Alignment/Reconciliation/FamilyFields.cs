namespace LinkedArtNet.Alignment.Reconciliation;

/// <summary>Which of a project's fields name bodies, from its manifest: those that may name a group and are not subject headings.</summary>
public static class FamilyFields
{
    public static (IReadOnlyList<string> Bodies, IReadOnlyList<string> Others) Of(ProjectManifest manifest)
    {
        var rules = manifest.ToOptions().Contexts;
        var bodies = rules.Where(c => c.Value.Classes.Contains(EntityClass.Group) && !c.Value.Classes.Contains(EntityClass.Type)).Select(c => c.Key).OrderBy(k => k, StringComparer.Ordinal).ToList();
        var others = rules.Where(c => !c.Value.Classes.Contains(EntityClass.Group)).Select(c => c.Key).OrderBy(k => k, StringComparer.Ordinal).ToList();
        return (bodies, others);
    }

    /// <summary>
    /// The names in a project's strings of the fields that name bodies, for the families: a string that is a list by its field's
    /// rule ("Metropolitan Museum of Art; National Gallery of Art; Yale University Press") is each of its parts, and a name of two
    /// bodies joined by a phrase of the manifest is each of the two. Each name keeps the string it came from and its records.
    /// </summary>
    public static IEnumerable<(long Id, string Field, string Raw, int Records)> Names(ProjectManifest manifest, IEnumerable<(long Id, string Field, string Raw, int Records)> strings)
    {
        var rules = manifest.ToOptions().Contexts;
        var joiners = manifest.Joiners.Where(j => !string.IsNullOrWhiteSpace(j)).OrderByDescending(j => j.Length).ToList();
        foreach (var (id, field, raw, records) in strings)
        {
            IEnumerable<string> parts = [raw];
            if (rules.TryGetValue(field, out var rule) && rule.Parts is { Shape: PartsShape.List, Separator.Length: > 0 } list) parts = raw.Split(list.Separator);
            foreach (var joiner in joiners)
                parts = parts.SelectMany(p => System.Text.RegularExpressions.Regex.Split(p, @"\s+" + System.Text.RegularExpressions.Regex.Escape(joiner) + @"\s+", System.Text.RegularExpressions.RegexOptions.IgnoreCase)).ToList();
            foreach (var part in parts.Select(p => p.Trim(' ', ',', ';', ':', '.')).Where(p => p.Length > 0).Distinct(StringComparer.Ordinal))
                yield return (id, field, part, records);
        }
    }

    /// <summary>The fields that may name a body among other things: subject headings, where a body is named as what a record is about.</summary>
    public static IReadOnlyList<string> Subjects(ProjectManifest manifest) =>
        manifest.ToOptions().Contexts.Where(c => c.Value.Classes.Contains(EntityClass.Group) && c.Value.Classes.Contains(EntityClass.Type)).Select(c => c.Key).OrderBy(k => k, StringComparer.Ordinal).ToList();

    /// <summary>
    /// The subject strings that name a body of a family: the text is a name of the family, or is one with a final bracket added
    /// ("Rijksmuseum (Amsterdam, Netherlands)"). Base is the family's name it was known by; Folded the string's own whole text,
    /// which is what it would be called as a name of its own: the bracket may make it another body ("National Gallery
    /// (Washington, D.C.)" is not the National Gallery), so nothing here says the two are one.
    /// </summary>
    public static IEnumerable<(long Id, string Field, string Raw, int Records, string Folded, string Base)> SubjectNames(IEnumerable<string> familyNames, IEnumerable<(long Id, string Field, string Raw, int Records)> subjectStrings)
    {
        var names = familyNames.ToHashSet(StringComparer.Ordinal);
        foreach (var (id, field, raw, records) in subjectStrings)
        {
            var folded = string.Join(' ', Families.Fold(raw));
            if (folded.Length == 0) continue;
            var open = raw.TrimEnd().EndsWith(')') ? raw.LastIndexOf('(') : -1;
            var bare = open > 0 ? string.Join(' ', Families.Fold(raw[..open])) : folded;
            if (names.Contains(folded)) yield return (id, field, raw, records, folded, folded);
            else if (bare.Length > 0 && names.Contains(bare)) yield return (id, field, raw, records, folded, bare);
        }
    }

    /// <summary>The field that says where a record was published: the first that names places and nothing else, and is a field of records.</summary>
    public static string? PlaceField(ProjectManifest manifest) =>
        manifest.ToOptions().Contexts.Where(c => c.Value.Classes.Count == 1 && c.Value.Classes[0] == EntityClass.Place && !c.Key.Contains(':')).Select(c => c.Key).OrderBy(k => k, StringComparer.Ordinal).FirstOrDefault();
}
