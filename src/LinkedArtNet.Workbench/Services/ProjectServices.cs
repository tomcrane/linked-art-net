using LinkedArtNet.Alignment;
using LinkedArtNet.Alignment.Store;

namespace LinkedArtNet.Workbench.Services;

/// <summary>Who may do what in a project: owners from configuration own everything; everyone else has the role their membership gives.</summary>
public sealed class ProjectAccess(IAlignmentStore store, WorkbenchOptions options)
{
    public async Task<string?> RoleAsync(string dataset, string? login, CancellationToken ct = default)
    {
        if (login is null) return null;
        if (options.IsOwner(login)) return ProjectRole.Owner;
        var memberships = await store.MembershipsForAsync(login, ct);
        return memberships.FirstOrDefault(m => string.Equals(m.Dataset, dataset, StringComparison.Ordinal))?.Role;
    }

    /// <summary>The projects a login may see: all of them for an owner, otherwise those with a membership.</summary>
    public async Task<IReadOnlyList<(Project Project, string Role)>> ProjectsForAsync(string? login, CancellationToken ct = default)
    {
        if (login is null) return [];
        var all = await store.ListProjectsAsync(ct);
        if (options.IsOwner(login)) return all.Select(p => (p, ProjectRole.Owner)).ToList();
        var memberships = (await store.MembershipsForAsync(login, ct)).ToDictionary(m => m.Dataset, m => m.Role, StringComparer.Ordinal);
        return all.Where(p => memberships.ContainsKey(p.Dataset)).Select(p => (p, memberships[p.Dataset])).ToList();
    }
}
