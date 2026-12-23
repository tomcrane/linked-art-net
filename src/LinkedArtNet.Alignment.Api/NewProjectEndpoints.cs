using System.Text.Json;
using LinkedArtNet.Alignment.Import;
using LinkedArtNet.Alignment.Jobs;
using LinkedArtNet.Alignment.Reconciliation;
using LinkedArtNet.Alignment.Store;
using Microsoft.AspNetCore.Http.Features;
using Wire = LinkedArtNet.Alignment.Client;

namespace LinkedArtNet.Alignment.Api;

/// <summary>
/// A PROJECT STARTED FROM AN EXPORT, in one act (the owner, 2026-12-23: a learner begins by importing a file, with no
/// terminal): the export is sent in the request, or named where it already lies in the person's OWN incoming folder; the
/// project is made with the rules of the export's format; the person who asked becomes its first member; and the job
/// "build-project" is asked for. The file is written as it arrives, under a name of its own until it is whole, and is never
/// held in memory: an export may be very large.
///
/// WHOSE FILE IS WHOSE (the owner, 2026-12-23: "have to be careful of cross-user access there"). The folder of exports is
/// shared by every project and is never listed to anyone. Each person has an incoming folder of their own below it,
/// "incoming/&lt;their login&gt;": what they send arrives there, what is put there for them by other means (sftp, a mapped
/// share: whoever runs the back end arranges it) is offered to them alone, and a project may be started only from a file
/// in the asker's own. When a project takes a file it is MOVED out, to the project's own name in the folder of exports:
/// from then on it is reached through the project, by its members.
/// </summary>
public static class NewProjectEndpoints
{
    /// <summary>The ending of a file still arriving: never listed, never read, removed when the sending fails.</summary>
    public const string Arriving = ".part";

    private static IResult Refuse(int status, string title, string detail) => ProjectEndpoints.Refuse(status, title, detail);

    /// <summary>
    /// A login as the name of a folder, so that no two people share one and none climbs out: lower-case letters, digits,
    /// "-", "_" and "." stand as they are (a login is taken without regard to case, as the owners' are); every other
    /// character, and a leading ".", is written as "~" and its number.
    /// </summary>
    internal static string FolderOf(string login)
    {
        var text = new System.Text.StringBuilder();
        foreach (var c in login.Trim().ToLowerInvariant())
            if ((c is >= 'a' and <= 'z') || (c is >= '0' and <= '9') || c is '-' or '_' || (c == '.' && text.Length > 0)) text.Append(c);
            else text.Append('~').Append(((int)c).ToString("x4"));
        return text.Length == 0 ? "~" : text.ToString();
    }

    /// <summary>The person's own incoming folder, below the folder of exports: by its name there, and its full path.</summary>
    internal static (string Name, string Path) Incoming(string exports, string login)
    {
        var name = "incoming/" + FolderOf(login);
        return (name, Path.Combine(exports, "incoming", FolderOf(login)));
    }

    /// <summary>The names, below the folder of exports, that a project is written from or a build has been asked for with.</summary>
    private static async Task<HashSet<string>> InUseAsync(IAlignmentStore store, IJobStore jobs, CancellationToken ct)
    {
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var project in await store.ListProjectsAsync(ct))
        {
            if (project.ManifestJson is null) continue;
            try { foreach (var profile in ProjectManifest.FromJson(project.ManifestJson).Output.Values) if (profile.ExportName is { Length: > 0 } name) used.Add(name); }
            catch (JsonException) { /* rules that cannot be read name no export */ }
        }
        // a build not yet at its profile has the export too: the jobs lately asked for say which
        foreach (var job in await jobs.ListAsync(null, false, null, null, 200, ct))
        {
            if (job.Kind is not ("build-project" or "collect") || job.State is JobState.Failed or JobState.Stopped) continue;
            try { if (JsonDocument.Parse(job.ArgumentsJson).RootElement.TryGetProperty("export", out var e) && e.GetString() is { Length: > 0 } name) used.Add(name); }
            catch (JsonException) { }
        }
        return used;
    }

    /// <summary>Whether the file reads as MARC, and holds a record that can be read.</summary>
    private static string? NotAnExport(string path)
    {
        try
        {
            if (!ExportProfiler.IsMarc(path)) return "The file is not MARC (binary MARC, or MARCXML): a project is started here by MARC's rules. An export of another make needs rules of its own first, which the command line writes (rules-from-advice).";
            if (!ExportProfiler.MarcRecords(path).Take(1).Any()) return "No record could be read from the file.";
            return null;
        }
        catch (Exception e) when (e is System.Xml.XmlException or InvalidDataException or FormatException or IOException) { return "The file could not be read as MARC: " + e.Message; }
    }

    /// <summary>A file's own name, fit to stand below the folder: no folder of the sender's machine, no character a file system refuses.</summary>
    internal static string Plain(string name)
    {
        name = name.Replace('\\', '/');
        name = name[(name.LastIndexOf('/') + 1)..].Trim();
        var bad = Path.GetInvalidFileNameChars();
        return new string([.. name.Select(c => bad.Contains(c) || c is ':' or '*' or '?' or '"' or '<' or '>' or '|' || char.IsControl(c) ? '_' : c)]).TrimStart('.');
    }

    public static void Map(RouteGroupBuilder v1)
    {
        v1.MapGet("/new-project", async (HttpContext http, ApiOptions options, IAlignmentStore store, IJobStore jobs, CancellationToken ct) =>
        {
            if (ProjectEndpoints.CallerOf(http).Login is not { } login) return ProjectEndpoints.NoPerson();
            var may = options.MayStartProject(login);
            var folder = options.Folders.Exports;
            var has = !string.IsNullOrWhiteSpace(folder);
            var files = new List<Wire.ExportFile>();
            string? incoming = null;
            if (may && has)
            {
                // the person's own folder and no other: the login is the authenticated request's, never a parameter
                var (name, path) = Incoming(folder!, login);
                incoming = name;
                if (Directory.Exists(path))
                    foreach (var file in new DirectoryInfo(path).EnumerateFiles().OrderByDescending(f => f.LastWriteTimeUtc))
                    {
                        if (file.Name.EndsWith(Arriving, StringComparison.OrdinalIgnoreCase)) continue;
                        bool marc;
                        try { marc = ExportProfiler.IsMarc(file.FullName); } catch (IOException) { continue; } catch (UnauthorizedAccessException) { continue; }
                        files.Add(new(file.Name, file.Length, file.LastWriteTimeUtc, marc));
                        if (files.Count == 200) break;
                    }
            }
            return Results.Ok(new Wire.NewProjectOffer(may, has, (long)Math.Max(options.LargestUploadMb, 1) * 1024 * 1024, incoming, files));
        })
        .WithName("GetNewProjectOffer").WithTags("Projects").WithSummary("What a person may start a project from")
        .WithDescription("Whether the person may start a project from an export (an owner of the back end; anyone, where the back end is set so with Api:NewProjectsBy), whether the back end has a folder of exports, the largest export it takes in a request, and the files waiting in the person's OWN incoming folder (\"incoming/<login>\" below the folder of exports; the latest first, 200 at most), each with whether it reads as MARC. Only that person's folder is ever listed, and the person is the one the request is made for: nobody is shown another's files, nor the folder of exports itself. Whoever runs the back end may put a very large export in a person's incoming folder by other means (sftp, a mapped share); it is then offered here. Empty for a person who may not.")
        .Produces<Wire.NewProjectOffer>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized);

        v1.MapPost("/projects/from-export", async (string? project, string? name, string? @base, string? description, string? home, string? file, string? export, bool? dryRun,
            HttpContext http, ApiOptions options, IAlignmentStore store, IJobStore jobs, CancellationToken ct) =>
        {
            var caller = ProjectEndpoints.CallerOf(http);
            if (caller.Login is not { } login) return ProjectEndpoints.NoPerson();
            if (!options.MayStartProject(login)) return Refuse(StatusCodes.Status403Forbidden, "Not allowed", "A project is started by an owner of the back end (or by anyone, where the back end is set so: Api:NewProjectsBy).");
            var key = (project ?? "").Trim();
            if (!ProjectEndpoints.ProjectKey().IsMatch(key)) return Refuse(StatusCodes.Status400BadRequest, "Not a project key", "A project's key is lower-case letters, digits and hyphens, beginning with a letter or digit, 41 characters at most. It never changes.");
            if (string.IsNullOrWhiteSpace(name)) return Refuse(StatusCodes.Status400BadRequest, "No name", "Give the project a name, for people.");
            // an address not given is one under example.org: fit for trying the tool, and plainly not a place to publish
            var given = string.IsNullOrWhiteSpace(@base) ? $"https://example.org/{key}/" : @base.Trim();
            if (!Uri.TryCreate(given, UriKind.Absolute, out var address) || address.Scheme is not ("http" or "https"))
                return Refuse(StatusCodes.Status400BadRequest, "Not an address", "\"base\" is the address the project's entities are minted under: an absolute http or https address.");
            if (string.IsNullOrWhiteSpace(options.Folders.Exports)) return Refuse(StatusCodes.Status400BadRequest, "No folder of exports", "The back end has not been told where exports are kept (Api:Folders:Exports): it has nowhere to put the file, and nowhere to read one from.");
            if (await store.GetProjectAsync(key, ct) is not null) return Refuse(StatusCodes.Status409Conflict, "The key is taken", $"There is already a project \"{key}\".");
            string? homePlace = null;
            if (!string.IsNullOrWhiteSpace(home))
            {
                var (known, notKnown) = await ProjectEndpoints.HomeAsync(store, home.Trim(), ct);
                if (notKnown is not null) return notKnown;
                homePlace = known;
            }
            var sent = string.IsNullOrWhiteSpace(export);
            if (sent == string.IsNullOrWhiteSpace(file)) return Refuse(StatusCodes.Status400BadRequest, "One or the other", "Give \"file\" (the name of the export sent as the request's body) or \"export\" (the name of a file waiting in the person's own incoming folder), not both and not neither.");
            var (_, incoming) = Incoming(options.Folders.Exports, login);
            var limit = (long)Math.Max(options.LargestUploadMb, 1) * 1024 * 1024;
            // the file's own name and nothing more: no folder is taken from the request, so none but the asker's own is reached
            var given2 = (sent ? file! : export!).Trim();
            var plain = Plain(given2);
            if (plain.Length is 0 or > 150 || plain.EndsWith(Arriving, StringComparison.OrdinalIgnoreCase)) return Refuse(StatusCodes.Status400BadRequest, "Not a file name", "The export is named by its own name, 150 characters at most.");
            if (!sent && !string.Equals(plain, given2, StringComparison.Ordinal)) return Refuse(StatusCodes.Status400BadRequest, "Not a file name", "\"export\" is the name of a file in the person's own incoming folder: a name alone, with no folder.");
            string exportName = $"{key}-{plain}", path, waiting;
            try
            {
                path = JobFolders.Below(options.Folders.Exports, "exports", exportName);
                waiting = JobFolders.Below(incoming, "incoming exports", plain);
            }
            catch (JobRefusalException said) { return Refuse(StatusCodes.Status400BadRequest, "Not a file name", said.Message); }
            if ((await InUseAsync(store, jobs, ct)).Contains(exportName))
                return Refuse(StatusCodes.Status409Conflict, "The export is another project's", $"A project is already written from \"{exportName}\", or a build has been asked for with it. Give the file another name, or the project another key.");
            if (!sent)
            {
                if (!File.Exists(waiting)) return Refuse(StatusCodes.Status400BadRequest, "No such export", $"No file \"{plain}\" waits in the person's incoming folder.");
                if (NotAnExport(waiting) is { } wrong) return Refuse(StatusCodes.Status400BadRequest, "Not an export that can be read", wrong);
            }
            else if (http.Request.ContentLength > limit)
                return Refuse(StatusCodes.Status413PayloadTooLarge, "The export is too large to send", $"The back end takes an export of {options.LargestUploadMb:N0} MB at most in a request. Put a larger one in its folder of exports by other means, and start the project from it by name.");
            // what can be refused without the file has been: a front end asks so before it sends a large one
            if (dryRun == true) return Results.NoContent();

            if (sent)
            {
                // the file as it arrives, straight to the folder under a name of its own; whole, it takes its name. Never in memory.
                if (http.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } size) size.MaxRequestBodySize = limit + 1;
                // it arrives in the person's own incoming folder, and leaves it for the project's name only when whole
                Directory.CreateDirectory(incoming);
                var arriving = waiting + "." + Guid.NewGuid().ToString("N")[..8] + Arriving;
                string? refusal = null; var status = StatusCodes.Status400BadRequest;
                try
                {
                    long written = 0;
                    await using (var into = new FileStream(arriving, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1 << 16, FileOptions.Asynchronous))
                    {
                        var buffer = new byte[1 << 16];
                        int read;
                        while ((read = await http.Request.Body.ReadAsync(buffer, ct)) > 0)
                        {
                            written += read;
                            if (written > limit) { refusal = $"The back end takes an export of {options.LargestUploadMb:N0} MB at most in a request. Put a larger one in its folder of exports by other means, and start the project from it by name."; status = StatusCodes.Status413PayloadTooLarge; break; }
                            await into.WriteAsync(buffer.AsMemory(0, read), ct);
                        }
                    }
                    if (refusal is null && written == 0) refusal = "No file was sent: the request's body is the export.";
                    refusal ??= NotAnExport(arriving);
                    if (refusal is null) File.Move(arriving, path, overwrite: true);
                }
                catch (BadHttpRequestException tooLarge) when (tooLarge.StatusCode == StatusCodes.Status413PayloadTooLarge)
                {
                    refusal = $"The back end takes an export of {options.LargestUploadMb:N0} MB at most in a request."; status = StatusCodes.Status413PayloadTooLarge;
                }
                finally
                {
                    // a sending that failed or was refused leaves nothing behind
                    try { if (File.Exists(arriving)) File.Delete(arriving); } catch (IOException) { }
                }
                if (refusal is not null) return Refuse(status, status == StatusCodes.Status413PayloadTooLarge ? "The export is too large to send" : "Not an export that can be read", refusal);
            }
            // a file that waited is taken out of the person's folder: the project's from here on (a move, so a large file is not copied)
            else File.Move(waiting, path, overwrite: true);

            try
            {
                var rules = MarcKnowledge.Manifest();
                if (homePlace is not null) rules = rules with { HomePlace = homePlace };
                var now = DateTimeOffset.UtcNow;
                var made = new Project(key, name.Trim(), string.IsNullOrWhiteSpace(description) ? null : description.Trim(), address.ToString(), rules.ToJson(), now, now);
                await store.UpsertProjectAsync(made, ct);
                // the person who starts a project is its first member; an owner of the back end owns every project already
                var role = ProjectRole.Owner;
                await store.UpsertUserAsync(login, null, ct);
                if (!options.IsOwner(login)) { role = ProjectRole.Operator; await store.SetMembershipAsync(key, login, role, ct); }
                var job = await jobs.AddAsync("build-project", key, JsonSerializer.Serialize(new { export = exportName }), login, caller.Client, ct);
                return Results.Created($"/v1/projects/{key}", new Wire.ProjectStarted(new(made.Dataset, made.Name, made.Description, made.IdentifierBase, role), job.Id, exportName, sent));
            }
            catch
            {
                // the project was not made: the file sent for it does not stay, and one that waited goes back where it waited
                try { if (sent) File.Delete(path); else File.Move(path, waiting, overwrite: false); } catch (IOException) { }
                throw;
            }
        })
        .WithName("StartProjectFromExport").WithTags("Projects").WithSummary("Start a project from an export")
        .WithDescription("In one act: the export is taken, the project is made with MARC's rules (and its home, where given), the person who asked becomes its first member (an operator; an owner of the back end owns it already), and the job \"build-project\" is asked for with the export. The export is EITHER the request's body, sent as it is (application/octet-stream, any size up to the back end's Api:LargestUploadMb, 2,048 MB unless said), with \"file\" its own name: it is written as it arrives, and is whole or absent; OR a file waiting in the person's own incoming folder (\"incoming/<login>\" below the folder of exports), named by \"export\": a name alone, and no other person's folder can be named. Either way the file becomes \"<project>-<file>\" in the folder of exports, the project's own: a file that waited is moved there, not copied. \"base\" left out is an address under example.org, fit for trying and not for publishing. With \"dryRun=true\" everything that can be refused without the file is, and nothing is made or moved (204). Refused: a key that is taken (409), an export over the limit (413), a file that is not MARC or holds no record that can be read, a name that is not a file in the person's own incoming folder (400).")
        .Accepts<byte[]>(true, "application/octet-stream")
        .Produces<Wire.ProjectStarted>(StatusCodes.Status201Created).Produces(StatusCodes.Status204NoContent).ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status409Conflict).ProducesProblem(StatusCodes.Status413PayloadTooLarge);
    }
}
