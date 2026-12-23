using LinkedArtNet.Alignment.Client;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Net.Http.Headers;

namespace LinkedArtNet.Workbench.Services;

/// <summary>
/// THE NEW PROJECT'S EXPORT, PASSED ON AS IT ARRIVES (the owner, 2026-12-23: "the user has to upload a very large file"). The
/// form of the "New project" page is posted here and not to a page: a page would read the whole form first, the file into
/// memory or a temporary file of this machine. Here the form is read a part at a time; the parts before the file are the
/// few words typed, and the file's part is handed to the back end as a stream while the browser is still sending it. This
/// program keeps none of it. The form's antiforgery token is the form's first part, so it is checked before the file is touched.
/// </summary>
public static class NewProjectUpload
{
    public const string Route = "/projects/new/start";
    /// <summary>What is read and thrown away of a file that was refused, so that the browser hears the refusal and not a broken connection; past it the answer is given anyway.</summary>
    private const long ReadPastRefusal = 256L * 1024 * 1024;

    public static async Task<IResult> StartAsync(HttpContext http, IAlignmentApi api, IAntiforgery antiforgery, ITempDataDictionaryFactory temp)
    {
        var ct = http.RequestAborted;
        var login = http.User.Identity?.Name ?? "anonymous";
        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string Field(string name) => fields.TryGetValue(name, out var v) ? v.Trim() : "";

        // back to the form with what was typed and what was wrong, said once
        IResult Back(string message)
        {
            var data = temp.GetTempData(http);
            data["Flash"] = message;
            data.Save();
            var kept = new[] { "project", "name", "base", "home", "description" }.Where(n => Field(n).Length > 0).Select(n => n + "=" + Uri.EscapeDataString(Field(n)));
            return Results.Redirect("/projects/new?" + string.Join("&", kept));
        }

        if (!MediaTypeHeaderValue.TryParse(http.Request.ContentType, out var type) || !string.Equals(type.MediaType.Value, "multipart/form-data", StringComparison.OrdinalIgnoreCase)
            || HeaderUtilities.RemoveQuotes(type.Boundary).Value is not { Length: > 0 } boundary)
            return Results.BadRequest();
        // this program sets no limit of its own on this one address: the back end has the limit, and says so
        if (http.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } size) size.MaxRequestBodySize = null;

        var reader = new MultipartReader(boundary, http.Request.Body);
        var checkedToken = false;
        async Task<bool> TokenAsync()
        {
            if (checkedToken) return true;
            // the token came as a part of the form; given as the header, it is checked without the form being read whole
            http.Request.Headers["RequestVerificationToken"] = Field("__RequestVerificationToken");
            try { await antiforgery.ValidateRequestAsync(http); }
            catch (AntiforgeryValidationException) { return false; }
            return checkedToken = true;
        }

        ProjectFromExport Asked(string? file, string? export) => new(Field("project").ToLowerInvariant(), Field("name"),
            Field("base") is { Length: > 0 } b ? b : null, Field("description") is { Length: > 0 } d ? d : null, Field("home") is { Length: > 0 } h ? h : null, file, export);

        async Task<IResult> StartAsync(string? fileName, Stream? file)
        {
            var export = Field("export") is { Length: > 0 } e ? e : null;
            if (fileName is null && export is null) return Back("Choose the export: a file of your own to send, or one already with the back end.");
            if (fileName is not null && export is not null) return Back("Choose one or the other: a file to send, or one already with the back end. Nothing was started.");
            try
            {
                // what can be refused without the file is asked first, before any of it is passed on
                if (file is not null) await api.StartProjectAsync(login, Asked(fileName, null), null, dryRun: true, ct);
                var started = await api.StartProjectAsync(login, Asked(fileName, export), file, dryRun: false, ct);
                return Results.Redirect("/p/" + Uri.EscapeDataString(started!.Project.Project) + "/build");
            }
            catch (AlignmentApiException said) when (!said.Unreachable && said.Status != System.Net.HttpStatusCode.Unauthorized)
            {
                return Back("The project was not started. " + said.Message);
            }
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
                fields[name] = new string(buffer, 0, read);
                continue;
            }
            if (name != "file") continue;
            if (!await TokenAsync()) return Results.BadRequest();
            var result = await StartAsync(fileName.Length > 0 ? fileName : null, fileName.Length > 0 ? section.Body : null);
            // a refusal while the browser is still sending: what is left of the file is read past, within reason, so that the
            // answer is heard
            try
            {
                var past = new byte[1 << 16]; long gone = 0; int n;
                while (gone < ReadPastRefusal && (n = await section.Body.ReadAsync(past, ct)) > 0) gone += n;
            }
            catch (IOException) { }
            return result;
        }
        // a form with no file part at all
        if (!await TokenAsync()) return Results.BadRequest();
        return await StartAsync(null, null);
    }
}
