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

    /// <summary>The field that says where a record was published: the first that names places and nothing else, and is a field of records.</summary>
    public static string? PlaceField(ProjectManifest manifest) =>
        manifest.ToOptions().Contexts.Where(c => c.Value.Classes.Count == 1 && c.Value.Classes[0] == EntityClass.Place && !c.Key.Contains(':')).Select(c => c.Key).OrderBy(k => k, StringComparer.Ordinal).FirstOrDefault();
}
