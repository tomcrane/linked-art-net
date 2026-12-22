using System.Text;
using Anthropic;
using Anthropic.Models.Messages;
using LinkedArtNet.Alignment.Import;

namespace Align;

/// <summary>
/// Asks a model to read an export's profile (<see cref="ExportAdvice"/>): one paid call, made only when a person runs the command.
/// The call is made as the workbench's family helper makes its own: the same key (ANTHROPIC_API_KEY, which deploy/workbench/.env
/// may hold; the file is read by this process and never shown), a streamed answer, a JSON schema for its shape.
/// </summary>
public static class ExportAdviser
{
    public const string DefaultModel = "claude-opus-5-6";
    /// <summary>The second model, which checks the first's answer: the pair the workbench's family helper uses.</summary>
    public const string CheckModel = "claude-fable-5-2";
    public static string Other(string model) => model == DefaultModel ? CheckModel : DefaultModel;

    /// <summary>What a call cost by the prices of 2026-12 (dollars a million tokens in and out: claude-opus-5-5 4 and 20, claude-fable-5-2 8 and 40); null for another model.</summary>
    public static double? Dollars(ExportAdvice a) => a.Model switch
    {
        "claude-opus-5-5" or "claude-opus-5-6" => (a.InputTokens * 4 + a.OutputTokens * 20) / 1_000_000.0,   // 5.6 at 5.5's price: the owner's understanding, 2026-12-22
        "claude-fable-5-2" => (a.InputTokens * 8 + a.OutputTokens * 40) / 1_000_000.0,
        _ => null,
    };

    /// <summary>Sets what deploy/workbench/.env holds and the environment does not, looking upwards from the folder the tool is run in, as the workbench does.</summary>
    public static void LoadEnv()
    {
        for (var dir = new DirectoryInfo(Directory.GetCurrentDirectory()); dir is not null; dir = dir.Parent)
        {
            var env = Path.Combine(dir.FullName, "deploy", "workbench", ".env");
            if (File.Exists(env))
            {
                foreach (var line in File.ReadAllLines(env))
                {
                    var text = line.Trim();
                    var eq = text.IndexOf('=');
                    if (text.Length == 0 || text[0] == '#' || eq <= 0) continue;
                    var name = text[..eq].Trim();
                    if (name.StartsWith("export ", StringComparison.Ordinal)) name = name[7..].Trim();
                    var value = text[(eq + 1)..].Trim().Trim('"', '\'');
                    if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(name))) Environment.SetEnvironmentVariable(name, value);
                }
                break;
            }
            if (Directory.Exists(Path.Combine(dir.FullName, ".git"))) break;
        }
    }

    public static async Task<(ExportAdvice? Advice, string? Failed, string Raw)> AskAsync(ExportProfile profile, string model, string? otherAnswerJson = null, CancellationToken ct = default)
    {
        var parameters = new MessageCreateParams
        {
            Model = model,
            MaxTokens = 32000,
            System = new List<TextBlockParam> { new() { Text = ExportAdvice.Instructions } },
            Messages = [new() { Role = Role.User, Content = ExportAdvice.Compose(profile, otherAnswerJson) }],
            OutputConfig = new OutputConfig { Effort = Effort.High, Format = new JsonOutputFormat { Schema = ExportAdvice.Schema() } },
        };
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromMinutes(15));
        var began = DateTimeOffset.UtcNow;
        var written = new StringBuilder();
        string? stop = null;
        long sent = 0, returned = 0;
        await foreach (var streamEvent in new AnthropicClient().Messages.CreateStreaming(parameters, cancellationToken: timeout.Token))
        {
            if (streamEvent.TryPickStart(out var started)) sent = started.Message.Usage.InputTokens;
            else if (streamEvent.TryPickContentBlockDelta(out var delta) && delta.Delta.TryPickText(out var piece)) written.Append(piece.Text);
            else if (streamEvent.TryPickDelta(out var ending)) { stop = ending.Delta.StopReason?.ToString() ?? stop; returned = ending.Usage.OutputTokens; }
        }
        var text = written.ToString();
        if (stop is not null && stop.Equals("refusal", StringComparison.OrdinalIgnoreCase)) return (null, "The model declined to answer.", text);
        if (stop is not null && stop.Replace("_", "").Equals("maxtokens", StringComparison.OrdinalIgnoreCase)) return (null, "The answer was cut short.", text);
        if (string.IsNullOrWhiteSpace(text)) return (null, "The model gave no answer.", text);
        return (ExportAdvice.Parse(text, model) with { InputTokens = sent, OutputTokens = returned, Seconds = Math.Round((DateTimeOffset.UtcNow - began).TotalSeconds, 1) }, null, text);
    }
}
