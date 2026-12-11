using System.Collections.Concurrent;
using LinkedArtNet.Alignment.Store;

namespace LinkedArtNet.Alignment.Reconciliation;

// Moved here from the workbench (the API split, piece 3, 2026-12-11): the back end builds a project's services as the
// workbench did, and the workbench is to hold none of them when its last page is behind the API.

/// <summary>A project with the services built from its manifest: the identifier scheme, the reconciler and the review desk.</summary>
public sealed record ProjectContext(Project Project, IdentifierScheme Scheme, ProjectManifest Manifest, Reconciler Reconciler, ReviewService Desk, CurationService Curation, LinkedArtNet.Alignment.Authorities.SourcePull Pull);

/// <summary>
/// Builds and caches the per-project services, rebuilt when the project row has moved on: a manifest saved from the command line while
/// the workbench runs (the owner, 2026-11-06, <c>manifest --use-default</c> adding the trades, the workbench showing and deciding with
/// the manifest it had built at its first request until its own page saved) reaches the desk at the next request, at the cost of one
/// row read. <see cref="Invalidate"/> after this process's own saves.
/// </summary>
public sealed class ProjectServices(IAlignmentStore store, LinkedArtNet.Alignment.Authorities.IWebFetch web)
{
    private readonly ConcurrentDictionary<string, ProjectContext> _cache = new(StringComparer.Ordinal);

    public IAlignmentStore Store => store;

    public async Task<ProjectContext?> GetAsync(string dataset, CancellationToken ct = default)
    {
        var project = await store.GetProjectAsync(dataset, ct);
        if (project is null) { Invalidate(dataset); return null; }
        if (_cache.TryGetValue(dataset, out var cached) && cached.Project.UpdatedAt == project.UpdatedAt && cached.Project.ManifestJson == project.ManifestJson) return cached;
        var manifest = ProjectManifest.FromJson(project.ManifestJson);
        var scheme = manifest.Scheme(project.IdentifierBase);
        var sources = manifest.Sources.Select(s => (IAuthoritySource)new LocalIndexSource(store, s)).ToList();
        var reconciler = new Reconciler(store, scheme, sources, manifest.ToOptions());
        var context = new ProjectContext(project, scheme, manifest, reconciler, new ReviewService(store, scheme, reconciler), new CurationService(store, scheme, reconciler),
            new LinkedArtNet.Alignment.Authorities.SourcePull(store, web, scheme));
        _cache[dataset] = context;
        return context;
    }

    public void Invalidate(string dataset) => _cache.TryRemove(dataset, out _);
}
