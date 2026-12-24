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
///
/// SEVERAL FILES (the owner, 2026-12-23: "a user might want to upload more than one export file before they even start
/// aligning"). A project is started from any number of files, each said to be of a source system ("library" unless said).
/// The files of ONE system are parts of one catalogue and are read together: the back end writes a SET for them
/// ("&lt;project&gt;-&lt;system&gt;.exports", a list of their names) and the set is the system's export from then on. Files of
/// different systems are read apart, in the same build. A file is added to a built project the same way: more of a
/// system it has (the set grows, and the system is read again whole) or a system new to it.
///
/// WHERE A PROJECT'S FILES ARE KEPT. In the folder of exports itself, each as "&lt;project&gt;-&lt;its own name&gt;", with the
/// set beside them where a system has several. They are KEPT for as long as the project is: the output is written from
/// them, and more of a system is read with them. What says which they are is the system's output profile (its export's
/// name) and, of a set, the set.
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
    private static async Task<HashSet<string>> InUseAsync(IAlignmentStore store, IJobStore jobs, string exports, CancellationToken ct)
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
            if (job.Kind is not ("build-project" or "collect" or "add-export") || job.State is JobState.Failed or JobState.Stopped) continue;
            try
            {
                var asked = JsonDocument.Parse(job.ArgumentsJson).RootElement;
                if (asked.TryGetProperty("export", out var e) && e.GetString() is { Length: > 0 } name) used.Add(name);
                if (asked.TryGetProperty("more", out var m) && m.ValueKind == JsonValueKind.String) foreach (var (_, export) in ProjectRuns.More(m.GetString())) used.Add(export);
            }
            catch (Exception notRead) when (notRead is JsonException or JobRefusalException) { }
        }
        // a set's files are in use as the set is
        foreach (var name in used.Where(ExportProfiler.IsSet).ToList())
            try { var set = JobFolders.Below(exports, "exports", name); if (File.Exists(set)) foreach (var member in ExportProfiler.SetNames(set)) used.Add(member); }
            catch (Exception notRead) when (notRead is JobRefusalException or IOException or InvalidDataException) { }
        return used;
    }

    /// <summary>What a file is, of the two makes read without rules of a project's own: "marc" (binary MARC, or MARCXML), "ead" (an archive's descriptions), or null.</summary>
    internal static string? FormatOf(string path) => ExportProfiler.IsMarc(path) ? "marc" : ExportProfiler.IsEad(path) ? "ead" : null;

    private static string Make(string? format) => format switch { "marc" => "MARC", "ead" => "an archive's descriptions (EAD)", _ => "of another make" };

    /// <summary>
    /// What a file that is neither MARC nor EAD reads as: "xml" (it begins as XML does), "delimited" (text with a header row,
    /// its fields divided by commas or tabs), or null. Such a file is read as a person confirms (<see cref="SourceReadings"/>).
    /// </summary>
    internal static string? OtherMake(string path) => ExportProfiler.BeginsAsXml(path) ? "xml" : DelimitedText.Is(path) ? "delimited" : null;

    /// <summary>What a waiting file is, for whoever lists it: "marc", "ead", "delimited", "xml", or null.</summary>
    internal static string? KindOf(string path) => FormatOf(path) ?? OtherMake(path);

    internal const string NoneOfTheMakes = "The file is none of the makes read here: MARC (binary MARC, or MARCXML), an archive's descriptions as EAD, delimited text with a header row (CSV, or tab-separated), or other XML.";

    /// <summary>Said where a file that is neither MARC nor EAD comes with no reading: where the reading is made.</summary>
    internal const string ReadingFirst = "The file is neither MARC nor EAD, so nothing says what its fields are: a person confirms how it is read first. In the workbench that is the page \"How is this file read?\", reached by adding the file. By this API: send the file to the incoming folder (POST /v1/incoming), ask what it holds (GET /v1/incoming/reading), try a reading (POST /v1/incoming/reading/try), and give the confirmed reading as this request's JSON body, the file named by \"export\".";

    /// <summary>
    /// A reading given with a request, held against the file it is for: the choices as they are kept, or what is wrong with
    /// them in words. The file is described to know its fields.
    /// </summary>
    internal static (List<FieldChoice>? Choices, string? Wrong) Held(Wire.ReadingChoices? reading, string path)
    {
        // what a record is, and what each field's names are to it, are part of the reading: nothing is assumed of either
        var recordIs = SourceReadings.TidyRecord(reading?.RecordIs);
        var choices = SourceReadings.Tidy((reading?.Fields ?? []).Select(f => new FieldChoice(f.Field, f.Is, f.Names, f.Separator, f.Role)), recordIs);
        try
        {
            var described = ExportProfiler.Profile(path);
            if (described.Records == 0) return (null, "No record could be read from the file.");
            return SourceReadings.Wrong(choices, described.Fields.Select(f => f.Path), recordIs) is { } wrong ? (null, wrong) : (choices, null);
        }
        catch (Exception e) when (e is System.Xml.XmlException or InvalidDataException or FormatException or IOException or NotSupportedException) { return (null, "The file could not be read: " + e.Message); }
    }

    /// <summary>The request's body as JSON, where it has one and is said to be JSON; null where it has none. Refused in words where it is not what was expected.</summary>
    internal static async Task<(T? Body, string? Wrong)> JsonBodyAsync<T>(HttpContext http, CancellationToken ct) where T : class
    {
        if (http.Request.ContentType is not { } type || !type.StartsWith("application/json", StringComparison.OrdinalIgnoreCase) || http.Request.ContentLength == 0) return (null, null);
        if (http.Request.ContentLength > 1 << 20) return (null, "The reading given is larger than a reading can be.");
        try { return (await http.Request.ReadFromJsonAsync<T>(ct), null); }
        catch (JsonException e) { return (null, "The reading given as the request's JSON body could not be read: " + e.Message); }
    }

    /// <summary>Whether the file is of a make read here (MARC, EAD, delimited text, other XML) and holds a record that can be read; what is wrong, where not.</summary>
    private static string? NotAnExport(string path)
    {
        try
        {
            if (ExportProfiler.IsEad(path)) return EadReader.Records(path).Take(1).Any() ? null : "No description could be read from the file.";
            if (!ExportProfiler.IsMarc(path))
            {
                if (OtherMake(path) is null) return NoneOfTheMakes;
                return ExportProfiler.RecordFields(path).Take(1).Any() ? null : "No record could be read from the file.";
            }
            if (!ExportProfiler.MarcRecords(path).Take(1).Any()) return "No record could be read from the file.";
            return null;
        }
        catch (Exception e) when (e is System.Xml.XmlException or InvalidDataException or FormatException or IOException or NotSupportedException) { return "The file could not be read: " + e.Message; }
    }

    /// <summary>A file's own name, fit to stand below the folder: no folder of the sender's machine, no character a file system refuses.</summary>
    internal static string Plain(string name)
    {
        name = name.Replace('\\', '/');
        name = name[(name.LastIndexOf('/') + 1)..].Trim();
        var bad = Path.GetInvalidFileNameChars();
        return new string([.. name.Select(c => bad.Contains(c) || c is ':' or '*' or '?' or '"' or '<' or '>' or '|' || char.IsControl(c) ? '_' : c)]).TrimStart('.');
    }

    private static long Limit(ApiOptions options) => (long)Math.Max(options.LargestUploadMb, 1) * 1024 * 1024;
    private static string TooLarge(ApiOptions options) => $"The back end takes a file of {options.LargestUploadMb:N0} MB at most in a request. A larger one is put in the person's incoming folder there by other means, and is then named.";

    /// <summary>The files waiting in a person's own incoming folder, the latest first.</summary>
    private static List<Wire.ExportFile> Waiting(string incoming)
    {
        var files = new List<Wire.ExportFile>();
        if (!Directory.Exists(incoming)) return files;
        foreach (var file in new DirectoryInfo(incoming).EnumerateFiles().OrderByDescending(f => f.LastWriteTimeUtc))
        {
            if (file.Name.EndsWith(Arriving, StringComparison.OrdinalIgnoreCase)) continue;
            string? format;
            try { format = KindOf(file.FullName); } catch (IOException) { continue; } catch (UnauthorizedAccessException) { continue; }
            files.Add(new(file.Name, file.Length, file.LastWriteTimeUtc, format == "marc", format));
            if (files.Count == 200) break;
        }
        return files;
    }

    /// <summary>
    /// The request's body written as it arrives, under a name of its own in the person's incoming folder; whole, it is at the
    /// path returned, still under that name, for the caller to check and to move. Never in memory. What was wrong, where
    /// something was: nothing is then left behind.
    /// </summary>
    private static async Task<(string? Arrived, string? Refusal, int Status)> TakeBodyAsync(HttpContext http, ApiOptions options, string incoming, string plain, CancellationToken ct)
    {
        var limit = Limit(options);
        if (http.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } size) size.MaxRequestBodySize = limit + 1;
        Directory.CreateDirectory(incoming);
        var arriving = Path.Combine(incoming, plain + "." + Guid.NewGuid().ToString("N")[..8] + Arriving);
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
                    if (written > limit) { refusal = TooLarge(options); status = StatusCodes.Status413PayloadTooLarge; break; }
                    await into.WriteAsync(buffer.AsMemory(0, read), ct);
                }
            }
            if (refusal is null && written == 0) refusal = "No file was sent: the request's body is the file.";
        }
        catch (BadHttpRequestException tooLarge) when (tooLarge.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            refusal = TooLarge(options); status = StatusCodes.Status413PayloadTooLarge;
        }
        catch
        {
            Forget(arriving);
            throw;
        }
        if (refusal is null) return (arriving, null, 0);
        Forget(arriving);
        return (null, refusal, status);
    }

    private static void Forget(string? path) { try { if (path is not null && File.Exists(path)) File.Delete(path); } catch (IOException) { } }

    private static IResult Unreadable(string refusal, int status) =>
        Refuse(status, status == StatusCodes.Status413PayloadTooLarge ? "The file is too large to send" : "Not an export that can be read", refusal);

    /// <summary>One file asked for: its own name, and whether it is the request's body (else it waits in the person's incoming folder).</summary>
    private sealed record Asked(string Plain, bool Sent, string System);

    /// <summary>
    /// The files a request names, each with its system: the one sent as the body first, then those waiting, in the order given.
    /// The names alone are taken: no folder is taken from the request, so none but the asker's own is reached.
    /// </summary>
    private static (List<Asked> Files, IResult? Refused) AskedFor(string? file, string[]? export, string[]? system, string? onlySystem)
    {
        var names = new List<(string Given, bool Sent)>();
        if (!string.IsNullOrWhiteSpace(file)) names.Add((file.Trim(), true));
        foreach (var e in export ?? []) if (!string.IsNullOrWhiteSpace(e)) names.Add((e.Trim(), false));
        if (names.Count == 0) return ([], Refuse(StatusCodes.Status400BadRequest, "No file", "Give \"file\" (the name of the file sent as the request's body), or \"export\" (the name of a file waiting in the person's own incoming folder; it may be given several times), or both."));
        var systems = (system ?? []).Select(s => (s ?? "").Trim().ToLowerInvariant()).ToList();
        if (onlySystem is not null) systems = [.. names.Select(_ => onlySystem)];
        else if (systems.Count == 0) systems = [.. names.Select(_ => "library")];
        else if (systems.Count != names.Count) return ([], Refuse(StatusCodes.Status400BadRequest, "A system for each file", $"\"system\" is given once for each file, in the files' order (the file sent first, then each \"export\"), or not at all, when every file is of \"library\": {names.Count} files and {systems.Count} systems were given."));
        var files = new List<Asked>();
        for (var i = 0; i < names.Count; i++)
        {
            var (given, sent) = names[i];
            var plain = Plain(given);
            if (plain.Length is 0 or > 150 || plain.EndsWith(Arriving, StringComparison.OrdinalIgnoreCase) || ExportProfiler.IsSet(plain)) return ([], Refuse(StatusCodes.Status400BadRequest, "Not a file name", $"A file is named by its own name, 150 characters at most, and not one ending \"{Arriving}\" or \"{ExportProfiler.SetEnding}\"."));
            if (!sent && !string.Equals(plain, given, StringComparison.Ordinal)) return ([], Refuse(StatusCodes.Status400BadRequest, "Not a file name", "\"export\" is the name of a file in the person's own incoming folder: a name alone, with no folder."));
            if (!ProjectRuns.SystemName.IsMatch(systems[i])) return ([], Refuse(StatusCodes.Status400BadRequest, "Not a system's name", "A source system is named in lower-case letters, digits and hyphens, beginning with a letter or digit, 31 characters at most (\"library\", \"archive\")."));
            if (files.Any(f => string.Equals(f.Plain, plain, StringComparison.OrdinalIgnoreCase))) return ([], Refuse(StatusCodes.Status400BadRequest, "A file named twice", $"\"{plain}\" is given twice: each file is given once."));
            files.Add(new(plain, sent, systems[i]));
        }
        return (files, null);
    }

    /// <summary>The systems of the files asked for, in the order first met, each with its files in theirs.</summary>
    private static List<(string System, List<Asked> Files)> BySystem(List<Asked> files)
    {
        var systems = new List<(string, List<Asked>)>();
        foreach (var f in files)
        {
            if (systems.FirstOrDefault(s => s.Item1 == f.System).Item2 is { } had) had.Add(f);
            else systems.Add((f.System, [f]));
        }
        return systems;
    }

    private static string SetName(string key, string system) => $"{key}-{system}{ExportProfiler.SetEnding}";

    public static void Map(RouteGroupBuilder v1)
    {
        v1.MapGet("/new-project", (HttpContext http, ApiOptions options) =>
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
                files = Waiting(path);
            }
            return Results.Ok(new Wire.NewProjectOffer(may, has, Limit(options), incoming, files));
        })
        .WithName("GetNewProjectOffer").WithTags("Projects").WithSummary("What a person may start a project from")
        .WithDescription("Whether the person may start a project from an export (an owner of the back end; anyone, where the back end is set so with Api:NewProjectsBy), whether the back end has a folder of exports, the largest export it takes in a request, and the files waiting in the person's OWN incoming folder (\"incoming/<login>\" below the folder of exports; the latest first, 200 at most), each with what it reads as (\"marc\"; \"ead\", an archive's descriptions; \"delimited\", text with a header row, or \"xml\", any other XML, each of which is read as a person confirms: GET /v1/incoming/reading; or nothing). Only that person's folder is ever listed, and the person is the one the request is made for: nobody is shown another's files, nor the folder of exports itself. Whoever runs the back end may put a very large export in a person's incoming folder by other means (sftp, a mapped share); it is then offered here. Empty for a person who may not.")
        .Produces<Wire.NewProjectOffer>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized);

        v1.MapPost("/incoming", async (string? file, string? project, bool? marcOnly, HttpContext http, ApiOptions options, Access access, IAlignmentStore store, CancellationToken ct) =>
        {
            if (ProjectEndpoints.CallerOf(http).Login is not { } login) return ProjectEndpoints.NoPerson();
            // who may start a project may send a file for one; so may an operator of a project, for a file to add to it
            if (!options.MayStartProject(login))
            {
                if (string.IsNullOrWhiteSpace(project)) return Refuse(StatusCodes.Status403Forbidden, "Not allowed", "A file is sent by someone who may start a project, or by an operator of the project it is for (\"project\").");
                var (_, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Operator, ct);
                if (refused is not null) return refused;
            }
            if (string.IsNullOrWhiteSpace(options.Folders.Exports)) return Refuse(StatusCodes.Status400BadRequest, "No folder of exports", "The back end has not been told where exports are kept (Api:Folders:Exports): it has nowhere to put the file.");
            var plain = Plain(file ?? "");
            if (plain.Length is 0 or > 150 || plain.EndsWith(Arriving, StringComparison.OrdinalIgnoreCase) || ExportProfiler.IsSet(plain)) return Refuse(StatusCodes.Status400BadRequest, "Not a file name", $"\"file\" is the file's own name, 150 characters at most, and not one ending \"{Arriving}\" or \"{ExportProfiler.SetEnding}\".");
            if (http.Request.ContentLength > Limit(options)) return Unreadable(TooLarge(options), StatusCodes.Status413PayloadTooLarge);
            var (_, incoming) = Incoming(options.Folders.Exports, login);
            var (arrived, refusal, status) = await TakeBodyAsync(http, options, incoming, plain, ct);
            if (arrived is null) return Unreadable(refusal!, status);
            // for a new project only a file a project can be started from will do: any other is refused here, and does not stay to wait
            if (marcOnly == true && NotAnExport(arrived) is { } unread) { Forget(arrived); return Unreadable(unread, StatusCodes.Status400BadRequest); }
            var waiting = Path.Combine(incoming, plain);
            // the person's own folder: a file of the name already waiting there is theirs, and this takes its place
            File.Move(arrived, waiting, overwrite: true);
            var info = new FileInfo(waiting);
            string? format; try { format = KindOf(waiting); } catch (IOException) { format = null; }
            return Results.Ok(new Wire.ExportFile(info.Name, info.Length, info.LastWriteTimeUtc, format == "marc", format));
        })
        .WithName("SendIncomingFile").WithTags("Projects").WithSummary("Send a file to the person's own incoming folder")
        .WithDescription("The request's body, sent as it is (application/octet-stream, up to the back end's Api:LargestUploadMb), is written as it arrives to the person's OWN incoming folder (\"incoming/<login>\" below the folder of exports) under \"file\", its own name: whole or absent, and in place of a file of that name already waiting there. It then waits, and is named when a project is started from several files (\"export\", given several times) or when a file is added to a project. The person is the one the request is made for; no folder is taken from the request. Allowed to whoever may start a project, and to an operator of the project named by \"project\". With \"marcOnly=true\" (the name is older than what it now admits) a file a project cannot be started from is refused and does not stay: one that is none of MARC, an archive's descriptions as EAD, delimited text with a header row, or other XML, or that holds no record that can be read; without it the file is not read here beyond what it reads as, and what a project will take is said when it is asked to take it.")
        .Accepts<byte[]>(true, "application/octet-stream")
        .Produces<Wire.ExportFile>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status413PayloadTooLarge);

        v1.MapPost("/projects/from-export", async (string? project, string? name, string? @base, string? description, string? home, string? file, [Microsoft.AspNetCore.Mvc.FromQuery] string[]? export, [Microsoft.AspNetCore.Mvc.FromQuery] string[]? system, bool? dryRun,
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
            var (asked, wrong) = AskedFor(file, export, system, null);
            if (wrong is not null) return wrong;
            // the readings confirmed for files that are neither MARC nor EAD, by system: the request's JSON body, where no file is sent as the body
            Wire.ConfirmedReadings? confirmed = null;
            if (string.IsNullOrWhiteSpace(file))
            {
                (confirmed, var unreadBody) = await JsonBodyAsync<Wire.ConfirmedReadings>(http, ct);
                if (unreadBody is not null) return Refuse(StatusCodes.Status400BadRequest, "Not a reading", unreadBody);
            }
            var readings = new Dictionary<string, List<FieldChoice>>(StringComparer.Ordinal);
            var recordKinds = new Dictionary<string, string?>(StringComparer.Ordinal);
            var (_, incoming) = Incoming(options.Folders.Exports, login);
            // where each file will lie as the project's own, and where it waits now
            var placed = new List<(Asked File, string ExportName, string Path, string Waiting)>();
            try
            {
                foreach (var f in asked)
                    placed.Add((f, $"{key}-{f.Plain}", JobFolders.Below(options.Folders.Exports, "exports", $"{key}-{f.Plain}"), JobFolders.Below(incoming, "incoming exports", f.Plain)));
            }
            catch (JobRefusalException said) { return Refuse(StatusCodes.Status400BadRequest, "Not a file name", said.Message); }
            var systems = BySystem(asked);
            var used = await InUseAsync(store, jobs, options.Folders.Exports, ct);
            foreach (var name2 in placed.Select(x => x.ExportName).Concat(systems.Where(s => s.Files.Count > 1).Select(s => SetName(key, s.System))))
                if (used.Contains(name2))
                    return Refuse(StatusCodes.Status409Conflict, "The export is another project's", $"A project is already written from \"{name2}\", or a build has been asked for with it. Give the file another name, or the project another key.");
            foreach (var x in placed.Where(x => !x.File.Sent))
            {
                if (!File.Exists(x.Waiting)) return Refuse(StatusCodes.Status400BadRequest, "No such export", $"No file \"{x.File.Plain}\" waits in the person's incoming folder.");
                if (NotAnExport(x.Waiting) is { } unread) return Refuse(StatusCodes.Status400BadRequest, "Not an export that can be read", $"\"{x.File.Plain}\": {unread}");
                if (FormatOf(x.Waiting) is not null) continue;
                // neither MARC nor EAD: a system of its own, one file, read as a person confirmed
                if (systems.First(s => s.System == x.File.System).Files.Count > 1)
                    return Refuse(StatusCodes.Status400BadRequest, "Not an export that can be read", $"\"{x.File.Plain}\" is neither MARC nor EAD: such a file is a source system of its own, of one file. Several files are read together as one system only where each is MARC, or each is EAD.");
                // what can be refused without the readings has been: a front end asks so before the reading is made
                if (dryRun == true) continue;
                var itsReading = confirmed?.Readings?.FirstOrDefault(r => string.Equals(r.Key, x.File.System, StringComparison.OrdinalIgnoreCase)).Value;
                if (itsReading is null) return Refuse(StatusCodes.Status400BadRequest, "No reading for the file", $"\"{x.File.Plain}\": {ReadingFirst}");
                var (choices, wrongReading) = Held(itsReading, x.Waiting);
                if (choices is null) return Refuse(StatusCodes.Status400BadRequest, "Not a reading that can stand", $"\"{x.File.Plain}\": {wrongReading}");
                readings[x.File.System] = choices;
                recordKinds[x.File.System] = SourceReadings.TidyRecord(itsReading.RecordIs);
            }
            var body = placed.FirstOrDefault(x => x.File.Sent);
            if (body.File is not null && http.Request.ContentLength > Limit(options)) return Unreadable(TooLarge(options), StatusCodes.Status413PayloadTooLarge);
            // the files of one system are read together as one catalogue: all MARC, or all an archive's descriptions
            string? arrived = null;
            var formats = new Dictionary<string, string>(StringComparer.Ordinal);
            string? Mixed()
            {
                foreach (var x in placed)
                {
                    if (x.File.Sent && arrived is null) continue;
                    var format = FormatOf(x.File.Sent ? arrived! : x.Waiting) ?? "";
                    if (formats.TryAdd(x.File.System, format) || formats[x.File.System] == format) continue;
                    return $"The files of one source system are of one make, and those given for \"{x.File.System}\" are not: \"{x.File.Plain}\" is {Make(format)}, another is {Make(formats[x.File.System])}. Give the archive's descriptions a system of their own (\"archive\").";
                }
                return null;
            }
            if (Mixed() is { } mixed) return Refuse(StatusCodes.Status400BadRequest, "Not an export that can be read", mixed);
            // what can be refused without the file has been: a front end asks so before it sends a large one
            if (dryRun == true) return Results.NoContent();

            if (body.File is not null)
            {
                // the file as it arrives, straight to the folder under a name of its own; whole, it takes its name. Never in memory.
                (arrived, var refusal, var status) = await TakeBodyAsync(http, options, incoming, body.File.Plain, ct);
                // a file that is neither MARC nor EAD cannot come as the body: its reading would have nowhere to be given
                if (arrived is not null && (NotAnExport(arrived) ?? (FormatOf(arrived) is null ? ReadingFirst : null) ?? Mixed()) is { } unread) { Forget(arrived); arrived = null; refusal = unread; status = StatusCodes.Status400BadRequest; }
                if (arrived is null) return Unreadable(refusal!, status);
            }
            // the rules a project starts with: MARC's where a system is MARC, what an archive's descriptions need where one is EAD,
            // and for a file that is neither, its source's own rules as the person confirmed them
            var rules = formats.Values.Contains("marc") ? MarcKnowledge.Manifest() : new ProjectManifest();
            foreach (var (archive, _) in formats.Where(f => f.Value == "ead")) { rules.Systems.Remove(archive); rules = EadKnowledge.AddTo(rules, archive); }
            foreach (var (source, choices) in readings)
            {
                rules.Systems.Remove(source);
                var (added, clash) = SourceReadings.AddTo(rules, source, choices, OtherMake(placed.First(x => x.File.System == source).Waiting) == "delimited", recordKinds[source]);
                if (added is null) { Forget(arrived); return Refuse(StatusCodes.Status400BadRequest, "Not a system's name", clash!); }
                rules = added;
            }
            if (homePlace is not null) rules = rules with { HomePlace = homePlace };
            // each file leaves the person's folder for the project's name (a move, so a large file is not copied): the project's from here on
            var moved = new List<(string From, string To, bool Sent)>();
            var sets = new List<string>();
            try
            {
                foreach (var x in placed)
                {
                    var from = x.File.Sent ? arrived! : x.Waiting;
                    File.Move(from, x.Path, overwrite: true);
                    moved.Add((x.Waiting, x.Path, x.File.Sent));
                }
                // the files of one system are one export: a set of them, where they are several
                var exports = new List<Wire.SystemExport>();
                foreach (var (sys, files) in systems)
                {
                    var names = placed.Where(x => x.File.System == sys).Select(x => x.ExportName).ToList();
                    var exportName = names[0];
                    if (names.Count > 1)
                    {
                        exportName = SetName(key, sys);
                        var set = JobFolders.Below(options.Folders.Exports, "exports", exportName);
                        ExportProfiler.WriteSet(set, names);
                        sets.Add(set);
                    }
                    exports.Add(new(sys, exportName, names, 0, true));
                }

                var now = DateTimeOffset.UtcNow;
                var made = new Project(key, name.Trim(), string.IsNullOrWhiteSpace(description) ? null : description.Trim(), address.ToString(), rules.ToJson(), now, now);
                await store.UpsertProjectAsync(made, ct);
                // the person who starts a project is its first member; an owner of the back end owns every project already
                var role = ProjectRole.Owner;
                await store.UpsertUserAsync(login, null, ct);
                if (!options.IsOwner(login)) { role = ProjectRole.Operator; await store.SetMembershipAsync(key, login, role, ct); }
                // one build of every system: the first as "export", the rest as "more"
                var arguments = new Dictionary<string, string> { ["export"] = exports[0].Export!, ["system"] = exports[0].System };
                if (ProjectRuns.More(exports.Skip(1).Select(e => (e.System, e.Export!))) is { } more) arguments["more"] = more;
                var job = await jobs.AddAsync("build-project", key, JsonSerializer.Serialize(arguments), login, caller.Client, ct);
                return Results.Created($"/v1/projects/{key}", new Wire.ProjectStarted(new(made.Dataset, made.Name, made.Description, made.IdentifierBase, role), job.Id, exports[0].Export!, body.File is not null, exports));
            }
            catch
            {
                // the project was not made: a file sent for it does not stay, and one that waited goes back where it waited
                foreach (var set in sets) Forget(set);
                foreach (var (from, to, sent) in moved)
                    try { if (sent) File.Delete(to); else File.Move(to, from, overwrite: false); } catch (IOException) { }
                Forget(arrived);
                throw;
            }
        })
        .WithName("StartProjectFromExport").WithTags("Projects").WithSummary("Start a project from an export, or from several")
        .WithDescription("In one act: the files are taken, the project is made with the rules its files need and no others (MARC's for a system of MARC; the contexts of an archive's names for a system of EAD; and its home, where given), the person who asked becomes its first member (an operator; an owner of the back end owns it already), and ONE job \"build-project\" is asked for with every file. A file is EITHER the request's body, sent as it is (application/octet-stream, any size up to the back end's Api:LargestUploadMb, 2,048 MB unless said), with \"file\" its own name: it is written as it arrives, and is whole or absent; OR a file waiting in the person's own incoming folder (\"incoming/<login>\" below the folder of exports), named by \"export\": a name alone, and no other person's folder can be named. \"export\" may be given SEVERAL times, and beside a file sent (several files are sent one at a time to POST /v1/incoming first, and then named here). \"system\" says which source system each file is of, once for each file in the files' order (the one sent, then each \"export\"); left out, every file is of \"library\". The files of ONE system are parts of one catalogue, all of one make (all MARC, or all EAD), and are read together: a record whose number an earlier file of the system had is passed over and counted (the first stands). Files of different systems are read apart, in the same build, which stops once for the families of names after every file is read. Each file becomes \"<project>-<file>\" in the folder of exports, the project's own (a file that waited is moved there, not copied), and a system of several files has a set beside them, \"<project>-<system>.exports\", which names them and is the system's export from then on. \"base\" left out is an address under example.org, fit for trying and not for publishing. With \"dryRun=true\" everything that can be refused without the file sent is, and nothing is made or moved (204). WHAT IS TAKEN: MARC (binary or MARCXML), and an archive's descriptions as EAD (EAD 2002 or EAD3: each description, at every level, becomes a record, and the names it tags its names); a project may be of either alone or of both, each a system of its own. A FILE THAT IS NEITHER (delimited text with a header row, as a spreadsheet saves CSV or tab-separated text; or XML of any make) is read as a PERSON confirms: it is a source system of its own, of one file, it waits in the incoming folder (it is not sent as this request's body), and its reading is given as this request's JSON body (application/json): {\"readings\": {\"<system>\": {\"fields\": [...]}}}, one for each such system, each as POST /v1/incoming/reading/try takes it. The project is then made with that source's own rules (\"sourceRules\" in its rules: the field that names a record, its title and date, the fields gathered as names) and contexts of its own for its names, named from the source's name and the kind (\"photographsperson\"). With \"dryRun=true\" the reading is not asked for yet. Refused: a key that is taken (409), a file over the limit (413), a file of none of these makes or holding no record that can be read, a file that is neither MARC nor EAD given without its reading (the refusal says where a reading is made) or with a reading that cannot stand, files of one system that are not of one make, a name that is not a file in the person's own incoming folder, a file named twice, systems that are not one for each file (400).")
        .Accepts<byte[]>(true, "application/octet-stream", "application/json")
        .Produces<Wire.ProjectStarted>(StatusCodes.Status201Created).Produces(StatusCodes.Status204NoContent).ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status409Conflict).ProducesProblem(StatusCodes.Status413PayloadTooLarge);

        v1.MapGet("/projects/{project}/exports", async (string project, HttpContext http, ApiOptions options, Access access, IAlignmentStore store, IJobStore jobs, CancellationToken ct) =>
        {
            var (p, role, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Reviewer, ct);
            if (refused is not null) return refused;
            var login = ProjectEndpoints.CallerOf(http).Login!;
            var folder = options.Folders.Exports;
            var has = !string.IsNullOrWhiteSpace(folder);
            var may = ProjectRole.Covers(role, ProjectRole.Operator);
            var rules = p!.ManifestJson is null ? null : ProjectManifest.FromJson(p.ManifestJson);
            string? incoming = null; var waiting = new List<Wire.ExportFile>();
            if (may && has) { (incoming, var path) = Incoming(folder!, login); waiting = Waiting(path); }
            return Results.Ok(new Wire.ProjectExports(may, has, Limit(options), incoming, waiting, await SystemsAsync(store, p.Dataset, rules, folder, ct),
                rules is { Record: not null, Readings.Count: > 0 }, await BusyAsync(jobs, p.Dataset, ct), [.. (rules?.SourceRules?.Keys ?? Enumerable.Empty<string>()).OrderBy(k => k, StringComparer.OrdinalIgnoreCase)]));
        })
        .WithName("GetProjectExports").WithTags("Projects").WithSummary("The exports a project is read from")
        .WithDescription("The project's source systems, each with the export it is read from (one file, or a set of several read together as one catalogue), the files of that export in the order they are read, the records the project holds of the system, and whether every file is where the back end reads exports. For an operator of the project also: the files waiting in the person's OWN incoming folder, which may be added to the project (never another person's), and the largest file the back end takes in a request. \"read\" names the source systems that are read as a person confirmed (a file that is neither MARC nor EAD): the reading of each is at GET /v1/projects/{project}/sources/{system}/reading. \"ownRules\" says whether the project's one older slot of rules describes an export that is neither MARC nor EAD: such a file is then taken without a reading of its own. \"busy\" says a job of the project waits or runs, and no file is added until it has ended.")
        .Produces<Wire.ProjectExports>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound);

        v1.MapPost("/projects/{project}/exports", async (string project, string? system, string? file, [Microsoft.AspNetCore.Mvc.FromQuery] string[]? export, bool? dryRun,
            HttpContext http, ApiOptions options, Access access, IAlignmentStore store, IJobStore jobs, CancellationToken ct) =>
        {
            var (p, _, refused) = await ProjectEndpoints.InAsync(http, access, store, project, ProjectRole.Operator, ct);
            if (refused is not null) return refused;
            var caller = ProjectEndpoints.CallerOf(http);
            var login = caller.Login!;
            var key = p!.Dataset;
            if (string.IsNullOrWhiteSpace(options.Folders.Exports)) return Refuse(StatusCodes.Status400BadRequest, "No folder of exports", "The back end has not been told where exports are kept (Api:Folders:Exports): it has nowhere to put the file, and nowhere to read one from.");
            if (p.ManifestJson is null) return Refuse(StatusCodes.Status400BadRequest, "No saved rules", "The project has no saved rules: nothing says how its exports are read.");
            var rules = ProjectManifest.FromJson(p.ManifestJson);
            var sys = string.IsNullOrWhiteSpace(system) ? "library" : system.Trim().ToLowerInvariant();
            var (asked, wrong) = AskedFor(file, export, null, sys);
            if (wrong is not null) return wrong;
            // the reading confirmed for a file that is neither MARC nor EAD: the request's JSON body, where no file is sent as the body
            Wire.ReadingChoices? confirmed = null;
            if (string.IsNullOrWhiteSpace(file))
            {
                (confirmed, var unreadBody) = await JsonBodyAsync<Wire.ReadingChoices>(http, ct);
                if (unreadBody is not null) return Refuse(StatusCodes.Status400BadRequest, "Not a reading", unreadBody);
            }
            List<FieldChoice>? reading = null; var columns = false;
            var (_, incoming) = Incoming(options.Folders.Exports, login);
            var placed = new List<(Asked File, string ExportName, string Path, string Waiting)>();
            try
            {
                foreach (var f in asked)
                    placed.Add((f, $"{key}-{f.Plain}", JobFolders.Below(options.Folders.Exports, "exports", $"{key}-{f.Plain}"), JobFolders.Below(incoming, "incoming exports", f.Plain)));
            }
            catch (JobRefusalException said) { return Refuse(StatusCodes.Status400BadRequest, "Not a file name", said.Message); }

            // more of a system the project has, or a system new to it
            var had = (await SystemsAsync(store, key, rules, options.Folders.Exports, ct)).FirstOrDefault(s => string.Equals(s.System, sys, StringComparison.OrdinalIgnoreCase));
            var earlier = new List<string>();
            var setName = SetName(key, sys);
            string setPath;
            try { setPath = JobFolders.Below(options.Folders.Exports, "exports", setName); }
            catch (JobRefusalException said) { return Refuse(StatusCodes.Status400BadRequest, "Not a system's name", said.Message); }
            if (had is not null)
            {
                sys = had.System;
                if (had.Export is null) return Refuse(StatusCodes.Status409Conflict, "The system's export is not known", $"The project does not say which export its system \"{sys}\" was read from (it was built by the command line without the export's name), so the system cannot be read again whole with a file beside it. Add the file as a system of another name, or build the project again from every file.");
                if (!had.Ready) return Refuse(StatusCodes.Status409Conflict, "The system's export is not there", $"The export the system \"{sys}\" is read from (\"{had.Export}\") is not whole in the back end's folder of exports: the system cannot be read again with a file beside it until it is.");
                earlier.AddRange(had.Files);
                // a set written for a file added before, whose reading did not reach its end, still names that file
                if (File.Exists(setPath)) foreach (var member in ExportProfiler.SetNames(setPath)) if (!earlier.Contains(member, StringComparer.OrdinalIgnoreCase)) earlier.Add(member);
            }
            foreach (var x in placed)
                if (earlier.Contains(x.ExportName, StringComparer.OrdinalIgnoreCase))
                    return Refuse(StatusCodes.Status409Conflict, "The project has a file of that name", $"The system \"{sys}\" is already read from a file \"{x.File.Plain}\". A file is added here; putting a newer export in an older one's place is another act, which this does not do. Give the file another name if it is more of the catalogue.");
            var used = await InUseAsync(store, jobs, options.Folders.Exports, ct);
            foreach (var x in placed)
                if (used.Contains(x.ExportName)) return Refuse(StatusCodes.Status409Conflict, "The project has a file of that name", $"A file \"{x.File.Plain}\" is already one of the project's. Give the file another name.");
            var several = earlier.Count + placed.Count > 1;
            // what the system is read from already: a file that joins it is of the same make
            string? wanted = null;
            if (several && had is { Export: { } hadExport })
            {
                wanted = FormatOf(JobFolders.Below(options.Folders.Exports, "exports", hadExport));
                if (wanted is null)
                    return Refuse(StatusCodes.Status400BadRequest, "Not an export that can be read", $"The system \"{sys}\" is read from an export that is neither MARC nor EAD, by rules that name its fields: several files are read together as one system only where each is MARC, or each is EAD. Add the file as a system of another name.");
            }
            // what the project can read: MARC and EAD always; a file that is neither as a system of its own, one file, by the
            // reading a person confirmed for it (given with the request), or by the project's one older slot of rules
            string? Unread(string path, bool sent)
            {
                try
                {
                    var format = FormatOf(path);
                    if (format is null)
                    {
                        if (several) return "Several files are read together as one system only where each is MARC (binary MARC, or MARCXML), or each is an archive's descriptions as EAD, and this one is neither. A file of another make is added as a system of its own.";
                        if (OtherMake(path) is not { } make) return NoneOfTheMakes;
                        if (confirmed is not null && !sent)
                        {
                            (reading, var wrongReading) = Held(confirmed, path);
                            columns = make == "delimited";
                            return wrongReading;
                        }
                        if (ProjectRuns.CannotRead(rules, path, sys) is null) return ExportProfiler.RecordFields(path).Take(1).Any() ? null : "No record could be read from the file.";
                        // what can be refused without the reading has been: a front end asks so before the reading is made
                        if (dryRun == true && !sent) return ExportProfiler.RecordFields(path).Take(1).Any() ? null : "No record could be read from the file.";
                        return ReadingFirst;
                    }
                    if (wanted is not null && format != wanted)
                        return $"The system \"{sys}\" is read from {Make(wanted)}, and this file is {Make(format)}: the files of one system are of one make. Add the file as a system of another name{(format == "ead" ? " (\"archive\")" : "")}.";
                    if (several) wanted = format;
                    return format == "ead"
                        ? EadReader.Records(path).Take(1).Any() ? null : "No description could be read from the file."
                        : ExportProfiler.MarcRecords(path).Take(1).Any() ? null : "No record could be read from the file.";
                }
                catch (Exception e) when (e is System.Xml.XmlException or InvalidDataException or FormatException or IOException or NotSupportedException) { return "The file could not be read: " + e.Message; }
            }
            foreach (var x in placed.Where(x => !x.File.Sent))
            {
                if (!File.Exists(x.Waiting)) return Refuse(StatusCodes.Status400BadRequest, "No such export", $"No file \"{x.File.Plain}\" waits in the person's incoming folder.");
                if (Unread(x.Waiting, false) is { } unread) return Refuse(StatusCodes.Status400BadRequest, "Not an export that can be read", $"\"{x.File.Plain}\": {unread}");
            }
            // the source's own rules, as the reading confirmed makes them: saved when the reading of the file is asked for
            ProjectManifest? withReading = null;
            if (reading is not null)
            {
                (withReading, var clash) = SourceReadings.AddTo(rules, sys, reading, columns, SourceReadings.TidyRecord(confirmed?.RecordIs));
                if (withReading is null) return Refuse(StatusCodes.Status400BadRequest, "Not a system's name", clash!);
            }
            if (await BusyAsync(jobs, key, ct)) return Refuse(StatusCodes.Status409Conflict, "A job of the project is under way", "A job of the project waits or runs (a build, a matching, a file being read). A file is added when it has ended.");
            var body = placed.FirstOrDefault(x => x.File.Sent);
            if (body.File is not null && http.Request.ContentLength > Limit(options)) return Unreadable(TooLarge(options), StatusCodes.Status413PayloadTooLarge);
            if (dryRun == true) return Results.NoContent();

            string? arrived = null;
            if (body.File is not null)
            {
                (arrived, var refusal, var status) = await TakeBodyAsync(http, options, incoming, body.File.Plain, ct);
                if (arrived is not null && Unread(arrived, true) is { } unread) { Forget(arrived); arrived = null; refusal = unread; status = StatusCodes.Status400BadRequest; }
                if (arrived is null) return Unreadable(refusal!, status);
            }
            var moved = new List<(string From, string To, bool Sent)>();
            var rulesSaved = false;
            try
            {
                foreach (var x in placed)
                {
                    File.Move(x.File.Sent ? arrived! : x.Waiting, x.Path, overwrite: false);
                    moved.Add((x.Waiting, x.Path, x.File.Sent));
                }
                var files = earlier.Concat(placed.Select(x => x.ExportName)).ToList();
                var exportName = files[0];
                if (files.Count > 1) { exportName = setName; ExportProfiler.WriteSet(setPath, files); }
                if (withReading is not null) { await store.UpsertProjectAsync(p with { ManifestJson = withReading.ToJson(), UpdatedAt = DateTimeOffset.UtcNow }, ct); rulesSaved = true; }
                var job = await jobs.AddAsync("add-export", key, JsonSerializer.Serialize(new { export = exportName, system = sys }), login, caller.Client, ct);
                return Results.Created($"/v1/projects/{key}/exports", new Wire.ExportAdded(key, sys, had is null, exportName, files, job.Id));
            }
            catch
            {
                // nothing was asked for: a file sent does not stay, one that waited goes back, and the set names what it named
                foreach (var (from, to, sent) in moved)
                    try { if (sent) File.Delete(to); else File.Move(to, from, overwrite: false); } catch (IOException) { }
                Forget(arrived);
                // the rules as they were: no reading of the source was asked for
                if (rulesSaved) try { await store.UpsertProjectAsync(p, CancellationToken.None); } catch (Exception) { }
                try { if (earlier.Count > 1) ExportProfiler.WriteSet(setPath, earlier); else if (had is null || !ExportProfiler.IsSet(had.Export ?? "")) Forget(setPath); } catch (IOException) { }
                throw;
            }
        })
        .WithName("AddExportToProject").WithTags("Projects").WithSummary("Add a file to a project")
        .WithDescription("A file, or several, added to a project that exists, as files are given when one is started: the request's body with \"file\" its name, and \"export\" (given any number of times) for files waiting in the person's own incoming folder. \"system\" is the ONE source system they are all of (\"library\" unless said). MORE OF A SYSTEM the project has: the files join the system's export, which becomes a set (\"<project>-<system>.exports\") of its earlier files and these, and the job \"add-export\" reads the system again WHOLE from the set (a collect clears a system's records before it reads; the earlier files are kept in the folder of exports for this). A record whose number an earlier file had is passed over and counted: the first stands. A SYSTEM NEW to the project is read from the files given. Either way the names the project did not have are made, UNDECIDED; no name is matched and no decision already made is touched. The job \"match-new\" then decides the new names. With \"dryRun=true\" what can be refused without the file sent is, and nothing is moved or asked for (204). WHAT IS TAKEN: MARC (binary or MARCXML) and an archive's descriptions as EAD (EAD 2002 or EAD3) always, a file joining a system only where it is of the make the system is read from (MARC to MARC, EAD to EAD); A FILE THAT IS NEITHER (delimited text with a header row, as a spreadsheet saves CSV or tab-separated text; or XML of any make) is read as a PERSON confirms: it is a source system of its own, of one file, it waits in the incoming folder (it is not sent as this request's body), and its reading is given as this request's JSON body (application/json): {\"fields\": [...]}, as POST /v1/incoming/reading/try takes it. The reading becomes the source's own rules in the project's saved rules (\"sourceRules\"), with contexts of its own for its names, and its table of what each field becomes is drafted with the number, title, date, notes and names already decided. Without a reading such a file is taken only where the project's one older slot of rules says how to read it; else it is refused, and the refusal says where a reading is made (with \"dryRun=true\" the reading is not asked for yet). A system of EAD new to the project brings the contexts its names are gathered in to the project's saved rules, and its entry among the source systems; nothing else of the rules changes. PUTTING A NEWER EXPORT IN AN OLDER ONE'S PLACE is not done here: a file of a name the system already has is refused. Refused: a job of the project under way, a system whose export the project does not name or that is not whole in the folder (409), a file the rules cannot read, a name that is not a file in the person's own incoming folder (400), a file over the limit (413). For an operator of the project.")
        .Accepts<byte[]>(true, "application/octet-stream", "application/json")
        .Produces<Wire.ExportAdded>(StatusCodes.Status201Created).Produces(StatusCodes.Status204NoContent).ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status409Conflict).ProducesProblem(StatusCodes.Status413PayloadTooLarge);
    }

    /// <summary>Whether a job of the project waits or runs.</summary>
    internal static async Task<bool> BusyAsync(IJobStore jobs, string dataset, CancellationToken ct) =>
        (await jobs.ListAsync([dataset], false, null, null, 50, ct)).Any(j => !JobState.Ended(j.State));

    /// <summary>A project's source systems: those its output profiles name and those it holds records of, each with its export and that export's files.</summary>
    internal static async Task<IReadOnlyList<Wire.SystemExport>> SystemsAsync(IAlignmentStore store, string dataset, ProjectManifest? rules, string? exports, CancellationToken ct)
    {
        var records = (await store.RecordSystemsAsync(dataset, ct)).ToDictionary(r => r.System, r => r.Records - r.Gone, StringComparer.OrdinalIgnoreCase);
        var names = (rules?.Output.Keys ?? Enumerable.Empty<string>()).Concat(records.Keys).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n => n, StringComparer.OrdinalIgnoreCase);
        var systems = new List<Wire.SystemExport>();
        foreach (var name in names)
        {
            var export = rules?.Output.FirstOrDefault(kv => string.Equals(kv.Key, name, StringComparison.OrdinalIgnoreCase)).Value?.ExportName;
            if (string.IsNullOrWhiteSpace(export)) export = null;
            IReadOnlyList<string> files = export is null ? [] : [export];
            var ready = false;
            if (export is not null && !string.IsNullOrWhiteSpace(exports))
                try
                {
                    var path = JobFolders.Below(exports, "exports", export);
                    if (File.Exists(path))
                    {
                        if (ExportProfiler.IsSet(path)) files = ExportProfiler.SetNames(path);
                        ready = files.Count > 0 && files.All(f => File.Exists(JobFolders.Below(exports, "exports", f)));
                    }
                }
                catch (Exception notRead) when (notRead is JobRefusalException or IOException or InvalidDataException) { ready = false; }
            systems.Add(new(name, export, files, records.GetValueOrDefault(name), ready));
        }
        return systems;
    }
}
