using LinkedArtNet.Alignment.Client;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Net.Http.Headers;

namespace LinkedArtNet.Workbench.Services;

/// <summary>
/// A PROJECT'S EXPORTS, PASSED ON AS THEY ARRIVE (the owner, 2026-12-23: "the user has to upload a very large file"). The
/// form of the "New project" page, and the form that adds a file to a project, are posted here and not to a page: a page
/// would read the whole form first, each file into memory or a temporary file of this machine. Here the form is read a part
/// at a time; the parts before a file are the few words typed, and a file's part is handed to the back end as a stream while
/// the browser is still sending it. This program keeps none of it. The form's antiforgery token is the form's first part, so
/// it is checked before any file is touched.
///
/// SEVERAL FILES (the owner, the same day: "a user might want to upload more than one export file before they even start
/// aligning"). Each file sent goes, as it arrives, to the person's OWN incoming folder on the back end, where it waits; when
/// the form has been read to its end the project is started from (or the files added as) every file named: those just sent
/// and those chosen among the ones that already waited. A sending that ends in a refusal leaves the files that did arrive
/// waiting there, so they need not be sent again. Each file is of a source system, said in the field that stands before it
/// in the form: "sent-system" for the files sent after it, "system-of:&lt;name&gt;" for a waiting file.
///
/// A FILE THAT IS NEITHER MARC NOR EAD (the owner, 2026-12-24) is not read until a person has said how: when the form has
/// been read and its one file is such a file (delimited text with a header row, or other XML), the person is sent on to the
/// page "How is this file read?" (<see cref="ReadingForms"/>), where the reading is tried and confirmed, and the project is
/// started, or the file added, from there. Such a file comes alone: it is a source system of its own.
/// </summary>
public static class NewProjectUpload
{
    public const string Route = "/projects/new/start";
    /// <summary>Where the form that adds files to a project is posted: the project's key in the address.</summary>
    public const string AddRoute = "/p/{dataset}/exports/add";
    public static string AddAddress(string dataset) => $"/p/{Uri.EscapeDataString(dataset)}/exports/add";
    /// <summary>What is read and thrown away of a sending that was refused, so that the browser hears the refusal and not a broken connection; past it the answer is given anyway.</summary>
    private const long ReadPastRefusal = 256L * 1024 * 1024;
    public const string DefaultSystem = "library";

    /// <summary>The form as it was read: the words typed, the waiting files ticked, and the files sent, each now waiting with the back end.</summary>
    private sealed class Form
    {
        public Dictionary<string, string> Fields { get; } = new(StringComparer.OrdinalIgnoreCase);
        /// <summary>The waiting files ticked, by name.</summary>
        public List<string> Chosen { get; } = [];
        /// <summary>The files sent, as they now wait, each with the system said for it.</summary>
        public List<(string Name, string System)> Sent { get; } = [];
        public string Field(string name) => Fields.TryGetValue(name, out var v) ? v.Trim() : "";
        public string SystemOf(string waiting) => Field("system-of:" + waiting) is { Length: > 0 } s ? s.ToLowerInvariant() : DefaultSystem;
        /// <summary>The system said for the files sent next.</summary>
        public string SentSystem => Field("sent-system") is { Length: > 0 } s ? s.ToLowerInvariant() : DefaultSystem;
        /// <summary>Every file, the ticked ones first, with its system: what the back end is asked with.</summary>
        public List<(string Name, string System)> All => [.. Chosen.Select(c => (c, SystemOf(c))), .. Sent];
        /// <summary>What each file reads as, as the back end said: of a file sent, when it arrived; of a waiting one, when the waiting files were listed.</summary>
        public Dictionary<string, string?> Formats { get; } = new(StringComparer.OrdinalIgnoreCase);
        /// <summary>The files that are neither MARC nor EAD: read as a person confirms.</summary>
        public List<string> ToConfirm => [.. All.Select(f => f.Name).Where(n => ReadingForms.IsConfirmed(Formats.GetValueOrDefault(n)))];
        public void Know(IEnumerable<ExportFile> waiting) { foreach (var w in waiting) if (Chosen.Contains(w.Name, StringComparer.OrdinalIgnoreCase)) Formats[w.Name] = w.Format; }
    }

    /// <summary>
    /// Reads the form a part at a time. Before the first file is passed on, the token is checked and <paramref name="before"/>
    /// asked (what can be refused without the file is refused then); each file goes to the person's incoming folder. Returns
    /// the form, or what to answer where something was refused (the rest of the sending is then read past, within reason).
    /// </summary>
    private static async Task<(Form Form, IResult? Refused)> ReadAsync(HttpContext http, IAlignmentApi api, IAntiforgery antiforgery, string login, string? project,
        Func<Form, string?, Task<string?>> before, Func<Form, string, IResult> back)
    {
        var ct = http.RequestAborted;
        var form = new Form();
        if (!MediaTypeHeaderValue.TryParse(http.Request.ContentType, out var type) || !string.Equals(type.MediaType.Value, "multipart/form-data", StringComparison.OrdinalIgnoreCase)
            || HeaderUtilities.RemoveQuotes(type.Boundary).Value is not { Length: > 0 } boundary)
            return (form, Results.BadRequest());
        // this program sets no limit of its own on these addresses: the back end has the limit, and says so
        if (http.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } size) size.MaxRequestBodySize = null;

        var reader = new MultipartReader(boundary, http.Request.Body);
        var asked = false;
        async Task<IResult?> BeforeAsync(string? firstFile)
        {
            if (asked) return null;
            // the token came as a part of the form; given as the header, it is checked without the form being read whole
            http.Request.Headers["RequestVerificationToken"] = form.Field("__RequestVerificationToken");
            try { await antiforgery.ValidateRequestAsync(http); }
            catch (AntiforgeryValidationException) { return Results.BadRequest(); }
            asked = true;
            return await before(form, firstFile) is { } wrong ? back(form, wrong) : null;
        }
        // a refusal while the browser is still sending: what is left is read past, within reason, so that the answer is heard
        async Task PastAsync()
        {
            try
            {
                var past = new byte[1 << 16]; long gone = 0; int n;
                while (gone < ReadPastRefusal && (n = await http.Request.Body.ReadAsync(past, ct)) > 0) gone += n;
            }
            catch (IOException) { }
        }

        MultipartSection? section;
        while ((section = await reader.ReadNextSectionAsync(ct)) is not null)
        {
            if (!ContentDispositionHeaderValue.TryParse(section.ContentDisposition, out var disposition) || !disposition.DispositionType.Equals("form-data")) continue;
            var name = HeaderUtilities.RemoveQuotes(disposition.Name).Value ?? "";
            var fileName = HeaderUtilities.RemoveQuotes(disposition.FileNameStar.HasValue ? disposition.FileNameStar : disposition.FileName).Value;
            if (fileName is null)
            {
                // a few words typed: read, and no more of it than a field may reasonably hold
                using var text = new StreamReader(section.Body, System.Text.Encoding.UTF8);
                var buffer = new char[4096];
                var read = await text.ReadBlockAsync(buffer, ct);
                var value = new string(buffer, 0, read);
                if (name == "export") { if (value.Trim().Length > 0) form.Chosen.Add(value.Trim()); }
                else form.Fields[name] = value;
                continue;
            }
            // a file input left empty sends a part with no name and nothing in it
            if (name != "file" || fileName.Length == 0) continue;
            if (await BeforeAsync(fileName) is { } refused) { await PastAsync(); return (form, refused); }
            try
            {
                // for a new project, a file no project can be started from does not stay to wait
                var waiting = await api.SendIncomingAsync(login, fileName, section.Body, project, marcOnly: project is null, ct);
                form.Sent.Add((waiting.Name, form.SentSystem));
                form.Formats[waiting.Name] = waiting.Format;
            }
            catch (AlignmentApiException said) when (!said.Unreachable && said.Status != System.Net.HttpStatusCode.Unauthorized)
            {
                await PastAsync();
                return (form, back(form, $"{(project is null ? "The project was not started" : "No file was added")}: \"{fileName}\" was not taken. {said.Message}{Kept(form)}"));
            }
        }
        // a form with no file sent at all
        return (form, await BeforeAsync(null));
    }

    private static string NotMore(string name, string system) =>
        $"\"{name}\" is neither MARC nor EAD: it is read as you confirm, as a source of its own, and cannot be more of \"{system}\". Choose \"a source the project does not have yet\" and give it a short name.";

    /// <summary>Said with a refusal: the files that did arrive wait with the back end.</summary>
    private static string Kept(Form form) => form.Sent.Count == 0 ? "" :
        $" What was sent ({string.Join(", ", form.Sent.Select(f => f.Name))}) waits with the back end and is offered below: it need not be sent again.";

    /// <summary>Where the Settings page finds what the adding of a file said: a place of its own, apart from the page's other messages.</summary>
    public const string FilesSaid = "FilesSaid";

    private static IResult Flashed(HttpContext http, ITempDataDictionaryFactory temp, string message, string address, string key = "Flash")
    {
        var data = temp.GetTempData(http);
        data[key] = message;
        data.Save();
        return Results.Redirect(address);
    }

    private static bool Said(AlignmentApiException said) => !said.Unreachable && said.Status != System.Net.HttpStatusCode.Unauthorized;

    public static async Task<IResult> StartAsync(HttpContext http, IAlignmentApi api, IAntiforgery antiforgery, ITempDataDictionaryFactory temp)
    {
        var ct = http.RequestAborted;
        var login = http.User.Identity?.Name ?? "anonymous";
        // back to the form with what was typed and what was wrong, said once
        IResult Back(Form form, string message)
        {
            var kept = new[] { "project", "name", "base", "home", "description" }.Where(n => form.Field(n).Length > 0).Select(n => n + "=" + Uri.EscapeDataString(form.Field(n)));
            return Flashed(http, temp, message, "/projects/new?" + string.Join("&", kept));
        }
        // the file about to be sent is named first, as the back end's own order has it, then those that wait
        ProjectFromExport Asked(Form form, string? file, IReadOnlyList<(string Name, string System)> waiting) => new(form.Field("project").ToLowerInvariant(), form.Field("name"),
            form.Field("base") is { Length: > 0 } b ? b : null, form.Field("description") is { Length: > 0 } d ? d : null, form.Field("home") is { Length: > 0 } h ? h : null, file, null,
            [.. waiting.Select(w => w.Name)], [.. (file is null ? Array.Empty<string>() : [form.SentSystem]), .. waiting.Select(w => w.System)]);

        var (form, refused) = await ReadAsync(http, api, antiforgery, login, null, async (f, firstFile) =>
        {
            if (firstFile is null && f.Chosen.Count == 0) return "Choose the export: a file of your own to send, or one already with the back end.";
            try
            {
                f.Know((await api.NewProjectOfferAsync(login, ct)).Files);
                if (f.ToConfirm.Count > 0 && (firstFile is not null || f.Chosen.Count > 1)) return "The project was not started. " + Alone(f.ToConfirm[0], true);
                // what can be refused without the files sent is asked first, before any of them is passed on
                await api.StartProjectAsync(login, Asked(f, firstFile, [.. f.Chosen.Select(c => (c, f.SystemOf(c)))]), null, dryRun: true, ct);
                return null;
            }
            catch (AlignmentApiException said) when (Said(said)) { return "The project was not started. " + said.Message; }
        }, Back);
        if (refused is not null) return refused;
        if (form.ToConfirm.Count > 0)
        {
            // neither MARC nor EAD: nothing is read until a person has said how, on the page for that
            if (form.All.Count > 1) return Back(form, "The project was not started. " + Alone(form.ToConfirm[0], true) + Kept(form));
            var (name, system) = form.All[0];
            var carried = new[] { "project", "name", "base", "home", "description" }.Where(n => form.Field(n).Length > 0).Select(n => n + "=" + Uri.EscapeDataString(n == "project" ? form.Field(n).ToLowerInvariant() : form.Field(n)));
            return Results.Redirect(ReadingForms.NewProjectAddress + "?file=" + Uri.EscapeDataString(name) + "&system=" + Uri.EscapeDataString(system) + "&" + string.Join("&", carried));
        }
        try
        {
            var started = await api.StartProjectAsync(login, Asked(form, null, form.All), null, dryRun: false, ct);
            return Results.Redirect("/p/" + Uri.EscapeDataString(started!.Project.Project) + "/build");
        }
        catch (AlignmentApiException said) when (Said(said))
        {
            return Back(form, "The project was not started. " + said.Message + Kept(form));
        }
    }

    /// <summary>Said where a file that is neither MARC nor EAD is given with others: it comes alone.</summary>
    private static string Alone(string name, bool starting) =>
        $"\"{name}\" is neither MARC nor EAD: nothing says what its fields are, so it is read as you confirm, on a page of its own, and it comes alone. " +
        (starting ? "Start the project from that file alone; or start it from the other files, and add this one afterwards in the project's settings." : "Add that file alone, as a source the project does not have yet.");

    /// <summary>Files added to a project that exists: all of the one system named in the form's field "system" (or, where that says "+", in "new-system").</summary>
    public static async Task<IResult> AddAsync(string dataset, HttpContext http, IAlignmentApi api, IAntiforgery antiforgery, ITempDataDictionaryFactory temp)
    {
        var ct = http.RequestAborted;
        var login = http.User.Identity?.Name ?? "anonymous";
        IResult Back(Form form, string message) => Flashed(http, temp, message, $"/p/{Uri.EscapeDataString(dataset)}/settings#files", FilesSaid);
        static string Of(Form f) => (f.Field("system") is { Length: > 0 } s && s != "+" ? s : f.Field("new-system")).ToLowerInvariant();

        var (form, refused) = await ReadAsync(http, api, antiforgery, login, dataset, async (f, firstFile) =>
        {
            if (firstFile is null && f.Chosen.Count == 0) return "No file was added: choose a file of your own to send, or one already with the back end.";
            if (Of(f).Length == 0) return "No file was added: say which source system the file is of, or give the new one a name.";
            try
            {
                var exports = await api.ProjectExportsAsync(login, dataset, ct);
                f.Know(exports.Waiting);
                f.Fields["has-system"] = exports.Systems.Any(s => string.Equals(s.System, Of(f), StringComparison.OrdinalIgnoreCase)) ? "yes" : "";
                if (f.ToConfirm.Count > 0 && (firstFile is not null || f.Chosen.Count > 1)) return "No file was added. " + Alone(f.ToConfirm[0], false);
                if (f.ToConfirm.Count > 0 && f.Field("has-system").Length > 0) return "No file was added. " + NotMore(f.ToConfirm[0], Of(f));
                await api.AddExportAsync(login, dataset, Of(f), firstFile, f.Chosen, null, dryRun: true, ct);
                return null;
            }
            catch (AlignmentApiException said) when (Said(said)) { return "No file was added. " + said.Message; }
        }, Back);
        if (refused is not null) return refused;
        if (form.ToConfirm.Count > 0)
        {
            // neither MARC nor EAD: nothing is read until a person has said how, on the page for that
            if (form.All.Count > 1) return Back(form, "No file was added. " + Alone(form.ToConfirm[0], false) + Kept(form));
            if (form.Field("has-system").Length > 0) return Back(form, "No file was added. " + NotMore(form.ToConfirm[0], Of(form)) + Kept(form));
            return Results.Redirect(ReadingForms.ProjectAddress(dataset, Of(form), form.ToConfirm[0]));
        }
        try
        {
            await api.AddExportAsync(login, dataset, Of(form), null, [.. form.Chosen, .. form.Sent.Select(s => s.Name)], null, dryRun: false, ct);
            return Results.Redirect($"/p/{Uri.EscapeDataString(dataset)}/build");
        }
        catch (AlignmentApiException said) when (Said(said))
        {
            return Back(form, "No file was added. " + said.Message + Kept(form));
        }
    }
}
