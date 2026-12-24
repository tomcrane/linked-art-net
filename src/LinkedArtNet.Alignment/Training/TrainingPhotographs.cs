using System.Text;
using System.Text.Json;

namespace LinkedArtNet.Alignment.Training;

/// <summary>
/// THE TRAINING PHOTOGRAPHS (docs/20, lesson 16): a photographer's index cards as volunteers copied them into a spreadsheet,
/// written by hand as a list of rows (training/photographs.json) and made into the file such a spreadsheet is saved as, a CSV
/// with the volunteers' own column names, with a key that has a line for every name a row gives in a column of names. It is
/// the source nothing was written to read: a person says on a page what each column is. Nothing here is drawn by chance. The
/// photographer, his town and the gardens of the archive are invented; the other gardens, their makers and their places are
/// real, and no such photographs exist.
/// </summary>
public static class TrainingPhotographs
{
    /// <summary>The lesson the photographs' key lines belong to.</summary>
    public const int Lesson = 16;

    /// <summary>The columns of the file, in order, as the volunteers named them.</summary>
    public static readonly string[] Columns = ["Number", "Title", "Photographer", "Date", "Place", "People shown", "Description", "Negative", "Archive ref"];

    /// <summary>The answer for a name a row gives.</summary>
    /// <param name="Column">The column the name is in: "Photographer", "Place" or "People shown".</param>
    /// <param name="Written">The name as the cell has it: one of several where the cell divides them by a semicolon.</param>
    /// <param name="Answer">As <see cref="TrainingArchive.Address"/> reads it.</param>
    public sealed record NameAnswer(string Column, string Written, string Answer, bool Alone = true, string? Why = null, string? Or = null);

    /// <summary>A photograph: a row of the spreadsheet.</summary>
    /// <param name="People">The people shown, as the cell has them: several divided by "; ".</param>
    /// <param name="Archive">The reference of the archive's description that holds prints of it.</param>
    public sealed record Row(string Number, string Title, string Photographer, string Date, string Place, string? People = null, string? Description = null,
        string? Negative = null, string? Archive = null, List<NameAnswer>? Answers = null);

    public static List<Row> Read(string path) => JsonSerializer.Deserialize<List<Row>>(File.ReadAllText(path), TrainingSet.Json) ?? [];

    private static string Cell(string? value) =>
        value is null ? "" : value.IndexOfAny([',', '"', '\n', '\r']) < 0 ? value : "\"" + value.Replace("\"", "\"\"") + "\"";

    /// <summary>The rows as a CSV: a header row, a row for each photograph, lines ended as a spreadsheet ends them.</summary>
    public static string Csv(IEnumerable<Row> rows)
    {
        var text = new StringBuilder();
        text.Append(string.Join(',', Columns.Select(Cell))).Append("\r\n");
        foreach (var r in rows)
            text.Append(string.Join(',', new[] { r.Number, r.Title, r.Photographer, r.Date, r.Place, r.People, r.Description, r.Negative, r.Archive }.Select(Cell))).Append("\r\n");
        return text.ToString();
    }

    /// <summary>The photographs' answer key: a line for every name a row gives, under the row's number. A name a row's cell has
    /// and its answers do not, or the reverse, is refused: the file and the key are made from the one table.</summary>
    public static List<KeyLine> Key(IReadOnlyList<Row> rows)
    {
        var key = new List<KeyLine>();
        foreach (var r in rows)
        {
            var answers = r.Answers ?? [];
            var given = new List<(string Column, string Written)> { ("Photographer", r.Photographer), ("Place", r.Place) };
            if (!string.IsNullOrEmpty(r.People))
                given.AddRange(answers.Any(a => a.Column == "People shown" && a.Written == r.People) ? [("People shown", r.People)] : r.People.Split("; ").Select(p => ("People shown", p)));
            if (!given.OrderBy(g => g).SequenceEqual(answers.Select(a => (a.Column, a.Written)).OrderBy(g => g)))
                throw new InvalidDataException($"{r.Number}: the names its cells give and the names it has answers for are not the same.");
            key.AddRange(answers.Select(a => new KeyLine(r.Number, Lesson, a.Column, a.Written, TrainingArchive.Address(a.Answer), a.Alone, a.Why, a.Or is null ? null : TrainingArchive.Address(a.Or))));
        }
        return key;
    }

    /// <summary>Makes the photographs' files in <paramref name="folder"/> from <c>photographs.json</c> beside them: <c>photographs.csv</c> and
    /// <c>photographs-key.json</c>. <paramref name="inArchive"/> says whether the archive has a description of a reference.</summary>
    public static (int Rows, int Names) Make(string folder, Func<string, bool> inArchive)
    {
        var rows = Read(Path.Combine(folder, "photographs.json"));
        if (rows.GroupBy(r => r.Number).FirstOrDefault(g => g.Count() > 1) is { } twice) throw new InvalidDataException($"Two photographs are numbered {twice.Key}.");
        if (rows.FirstOrDefault(r => r.Archive is not null && !inArchive(r.Archive)) is { } lost) throw new InvalidDataException($"{lost.Number} points at {lost.Archive}, which the archive does not have.");
        var key = Key(rows);
        File.WriteAllText(Path.Combine(folder, "photographs.csv"), Csv(rows), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        File.WriteAllText(Path.Combine(folder, "photographs-key.json"), JsonSerializer.Serialize(key, TrainingSet.Json));
        return (rows.Count, key.Count);
    }
}
