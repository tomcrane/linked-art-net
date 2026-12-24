using System.Text.Json;
using LinkedArtNet.Alignment.Client;

namespace LinkedArtNet.Workbench.Services;

/// <summary>
/// THE PAGE "HOW IS THIS FILE READ?" (the owner, 2026-12-24), as its two addresses share it: a file that is neither MARC nor
/// EAD says nothing of what its fields are, so a person says, field by field, and nothing is read until they have. Two acts:
/// "Show what this reading gives" (a dry run: nothing saved) and, on its result, "Read the file this way", which reads the
/// file by exactly the reading that was shown. The page knows nothing of what a field may be: the back end says.
/// </summary>
public static class ReadingForms
{
    /// <summary>Where a file to start a NEW project from is read: the project's words travel in the address, and nothing is made until the reading is confirmed.</summary>
    public const string NewProjectAddress = "/projects/new/reading";

    /// <summary>Where a file to add to a project is read (with "file", a waiting file), and where a source's saved reading is seen and changed (without).</summary>
    public static string ProjectAddress(string dataset, string system, string? file = null) =>
        $"/p/{Uri.EscapeDataString(dataset)}/reading?system={Uri.EscapeDataString(system)}" + (file is null ? "" : "&file=" + Uri.EscapeDataString(file));

    /// <summary>Whether a file of this make is read as a person confirms.</summary>
    public static bool IsConfirmed(string? format) => format is "delimited" or "xml";

    /// <summary>One row of the form: a field, what it is, and for names how they are written and what divides several.</summary>
    public sealed class FieldForm
    {
        public string? Field { get; set; }
        public string? Is { get; set; }
        public string? Names { get; set; }
        /// <summary>"" (a value is one name), ";", "|", ",", "and", "line" (a line break) or "other" (the mark typed in <see cref="Other"/>).</summary>
        public string? Sep { get; set; }
        public string? Other { get; set; }
        /// <summary>What the field's names are to a record ("maker", "shown", "about", "made-at"); nothing where it is not asked or not yet said.</summary>
        public string? Role { get; set; }
    }

    /// <summary>The marks offered for a value that holds several names, each with the word the form posts for it.</summary>
    public static readonly (string Posted, string Says)[] Marks =
        [("", "one name in each"), (";", "several, divided by ;"), ("|", "several, divided by |"), (",", "several, divided by ,"), ("and", "several, divided by \"and\""), ("line", "several, one to a line"), ("other", "several, divided by:")];

    /// <summary>The form's rows as the reading the back end is asked with: a row with nothing chosen is a field that is not read.</summary>
    /// <param name="recordIs">What a record of the file is, as the form says; nothing where it is not yet said.</param>
    public static ReadingChoices Choices(IEnumerable<FieldForm>? rows, string? recordIs = null) => new(
    [
        .. (rows ?? []).Where(r => !string.IsNullOrWhiteSpace(r.Field) && !string.IsNullOrWhiteSpace(r.Is))
            .Select(r => new FieldChoice(r.Field!, r.Is!.Trim(), string.IsNullOrWhiteSpace(r.Names) ? null : r.Names.Trim(),
                r.Sep switch { null or "" => null, "and" => " and ", "line" => "\n", "other" => string.IsNullOrWhiteSpace(r.Other) ? null : r.Other, var mark => mark },
                string.IsNullOrWhiteSpace(r.Role) ? null : r.Role.Trim())),
    ], string.IsNullOrWhiteSpace(recordIs) ? null : recordIs.Trim());

    /// <summary>What the form's row shows for a choice's mark: the word posted, and the mark typed where it is none of those offered.</summary>
    public static (string Posted, string Other) Shown(string? separator) => separator switch
    {
        null or "" => ("", ""), ";" or "|" or "," => (separator, ""), " and " => ("and", ""), "\n" => ("line", ""), _ => ("other", separator.Trim()),
    };

    /// <summary>A mark in words, for the list of what a reading gave.</summary>
    public static string MarkSays(string? separator) => separator switch { null or "" => "", "\n" => "a line break", " and " => "\"and\"", _ => $"\"{separator.Trim()}\"" };

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    /// <summary>A reading that was tried, carried in the form of the second act: what is read is what was shown.</summary>
    public static string Carried(ReadingChoices reading) => JsonSerializer.Serialize(reading, Json);
    public static ReadingChoices? Carried(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try { return JsonSerializer.Deserialize<ReadingChoices>(json, Json); } catch (JsonException) { return null; }
    }
}

/// <summary>What the page shows: the file described, the choices as they stand, and what a reading tried gave.</summary>
public sealed class FileReadingView
{
    public required FileReading File { get; init; }
    /// <summary>The choices the form shows: those offered, or those last posted.</summary>
    public required IReadOnlyList<FieldChoice> Choices { get; init; }
    /// <summary>What a record of the file is, as the form shows it: as last posted, or as the source's saved reading says; nothing before a person has said.</summary>
    public string? RecordIs { get; init; }
    /// <summary>What the reading last tried would give, and the reading itself; null before any was tried.</summary>
    public ReadingTrial? Trial { get; init; }
    public ReadingChoices? Tried { get; init; }
    /// <summary>Why a reading could not be tried or the file read.</summary>
    public string? Refused { get; init; }
    /// <summary>The source is read by a saved reading already: this is a change of it.</summary>
    public bool Changing { get; init; }
    /// <summary>What the file is being read for, in words: "to start the project …", "as the project's source …".</summary>
    public required string Purpose { get; init; }
    /// <summary>Where "back" goes, and what it is called.</summary>
    public required string BackAddress { get; init; }
    public required string BackSays { get; init; }
    /// <summary>Whether the person may read the file (an operator; whoever may start a project).</summary>
    public bool May { get; init; } = true;
    /// <summary>What both forms carry beside the choices: the file and the source, and for a new project the project's words.</summary>
    public IReadOnlyDictionary<string, string?> Carried { get; init; } = new Dictionary<string, string?>();
}
