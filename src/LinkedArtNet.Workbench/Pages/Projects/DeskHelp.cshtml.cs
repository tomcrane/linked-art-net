using System.Net;
using System.Text.Encodings.Web;
using System.Text.Json;
using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Workbench.Services;
using Microsoft.AspNetCore.Mvc;

namespace LinkedArtNet.Workbench.Pages.Projects;

/// <summary>
/// HELP FOR A WHOLE LIST OF THE DESK, BY FILE (step 6, 2026-12-11; the second route to help, the owner, 2026-12-05): the questions an
/// AI helper would be asked about a list's waiting strings, taken away as one file to be answered wherever someone has allowance,
/// and the answers brought back. Nothing here spends money and nothing decides: an answer is shown on its card.
/// </summary>
public sealed class DeskHelpModel(IAlignmentApi api) : BackendProjectPageModel(api)
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web) { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    [BindProperty(SupportsGet = true)] public string? Method { get; set; }
    [BindProperty(SupportsGet = true)] public string? Context { get; set; }
    public string? Message { get; private set; }
    public IReadOnlyList<string> Refused { get; private set; } = [];

    public void OnGet()
    {
        Message = TakeFlash();
        if (TempData["HelpRefused"] is string refused) Refused = refused.Split('\n', StringSplitOptions.RemoveEmptyEntries);
    }

    /// <summary>The questions as one file. Each card is read under today's rules, some seconds each, so a long file takes minutes.</summary>
    public async Task<IActionResult> OnGetQuestionsAsync(int count = 25, bool all = false, long after = 0)
    {
        count = Math.Clamp(count, 1, 200);
        var questions = new List<DeskQuestion>();
        DeskQuestions? part = null;
        long? next = after;
        long skipped = 0;
        try
        {
            while (questions.Count < count && next is not null)
            {
                part = await Api.DeskQuestionsAsync(Reviewer, Dataset, Method, Context, next.Value, Math.Min(25, count - questions.Count), all, HttpContext.RequestAborted);
                questions.AddRange(part.Questions);
                skipped += part.Skipped;
                next = part.Next;
            }
        }
        catch (AlignmentApiException refused) when (refused.Status is HttpStatusCode.BadRequest or HttpStatusCode.NotFound) { return Flash(refused.Message, new { dataset = Dataset, method = Method, context = Context }); }
        if (part is null || questions.Count == 0)
            return Flash(skipped > 0 ? $"No questions: all {skipped:N0} waiting strings of this list already have an answer. Tick \"those already answered\" to have them again." : "No questions: nothing waits in this list.", new { dataset = Dataset, method = Method, context = Context });
        var file = new
        {
            project = Dataset, list = string.IsNullOrWhiteSpace(Method) ? "queued" : Method, field = Context, made = DateTimeOffset.UtcNow,
            how = "Answer each question with one JSON object of the shape in \"schema\", following \"system\". Send back a file of the shape in \"answersFile\": \"model\" is what answered; each answer carries its question's stringId and hash.",
            answersFile = new { model = "the model's name", answers = new[] { new { stringId = questions[0].StringId, hash = questions[0].Hash, answer = new { step = "unsure", candidate = 0, recommendation = "", reasons = Array.Empty<string>(), from_general_knowledge = "", confidence = "low", to_check = Array.Empty<string>() } } } },
            system = part.System, schema = JsonSerializer.Deserialize<JsonElement>(part.Schema), skippedAsAnswered = skipped, goOnAfter = next, questions,
        };
        return File(JsonSerializer.SerializeToUtf8Bytes(file, Web), "application/json", $"{Dataset}-desk-questions-{DateTime.UtcNow:yyyyMMdd-HHmm}.json");
    }

    public async Task<IActionResult> OnPostAnswersAsync(IFormFile? file)
    {
        object back = new { dataset = Dataset, method = Method, context = Context };
        if (file is null || file.Length == 0) return Flash("Choose the file of answers first.", back);
        if (file.Length > 8_000_000) return Flash("That file is too large to be a file of answers.", back);
        DeskAnswers? answers;
        try { await using var stream = file.OpenReadStream(); answers = await JsonSerializer.DeserializeAsync<DeskAnswers>(stream, Web, HttpContext.RequestAborted); }
        catch (JsonException wrong) { return Flash("The file is not a file of answers: " + wrong.Message, back); }
        if (answers?.Answers is not { Count: > 0 } || string.IsNullOrWhiteSpace(answers.Model)) return Flash("The file is not a file of answers: it needs \"model\" and \"answers\".", back);
        int kept = 0;
        var refused = new List<string>();
        try
        {
            foreach (var chunk in answers.Answers.Chunk(100))
            {
                var taken = await Api.TakeDeskAnswersAsync(Reviewer, Dataset, new DeskAnswers(answers.Model, chunk), HttpContext.RequestAborted);
                kept += taken.Kept;
                refused.AddRange(taken.Answers.Where(a => !a.Kept).Select(a => $"{a.StringId}\t{(a.Why ?? "").Replace('\n', ' ').Replace('\t', ' ')}"));
            }
        }
        catch (AlignmentApiException said) when (said.Status is HttpStatusCode.BadRequest or HttpStatusCode.Forbidden or HttpStatusCode.NotFound or HttpStatusCode.ServiceUnavailable)
        {
            return Flash((kept > 0 ? $"{kept:N0} answers were kept, then: " : "") + said.Message, back);
        }
        if (refused.Count > 0) TempData["HelpRefused"] = string.Join('\n', refused.Take(50));
        return Flash($"{kept:N0} answer{(kept == 1 ? "" : "s")} kept, each shown on its card" + (refused.Count > 0 ? $"; {refused.Count:N0} refused{(refused.Count > 50 ? " (the first 50 are below)" : "")}." : "."), back);
    }
}
