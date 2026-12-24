using System.Text;

namespace LinkedArtNet.Alignment.Import;

/// <summary>
/// DELIMITED TEXT WITH A HEADER ROW (a spreadsheet saved as CSV, a tab-separated list): each row after the first is a record,
/// each column a field named by its header. Fields are divided by commas or by tabs, whichever the header row has more of;
/// a field in double quotes may hold the delimiter, a line break, and a quote written twice. The text is UTF-8, with or
/// without a byte order mark; a file whose bytes are not valid UTF-8 is read as Windows-1252, the encoding a spreadsheet
/// program of a Western European or American machine writes. A header that is blank, or the same as an earlier one, is given
/// a made name by its place ("column 4"); so is a cell that stands past the last header. A row shorter than the header has
/// no value of the columns it lacks.
/// </summary>
/// <remarks>
/// The reading of quotes is that of RFC 4180 (https://www.rfc-editor.org/rfc/rfc4180), written from my own knowledge of it
/// (Claude, 2026-12-24) and not copied from an implementation; it is more forgiving than the RFC where files are (text after
/// a closing quote is kept; a quote inside an unquoted field is a character).
/// </remarks>
public static class DelimitedText
{
    static DelimitedText() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    /// <summary>What a file's head says of it: what divides its fields, the encoding it is read in, and its columns by name, in order.</summary>
    public sealed record Make(char Delimiter, Encoding Encoding, bool Fallback, IReadOnlyList<string> Columns);

    private const int HeadBytes = 1 << 16;

    /// <summary>
    /// Whether the file reads as delimited text with a header row: text (no byte that text does not have), not beginning as
    /// XML or JSON does, and a first row of at least two fields. Only the file's head is read.
    /// </summary>
    public static bool Is(string path)
    {
        var head = new byte[HeadBytes];
        int read;
        using (var f = File.OpenRead(path)) read = f.ReadAtLeast(head, head.Length, throwOnEndOfStream: false);
        return HeaderOf(head, read) is not null;
    }

    private static (char Delimiter, IReadOnlyList<string> Header)? HeaderOf(byte[] head, int read)
    {
        if (read == 0 || head.AsSpan(0, read).Contains((byte)0)) return null;
        var text = Encoding.UTF8.GetString(head, 0, read).TrimStart('\uFEFF');
        var begins = text.TrimStart();
        if (begins.Length == 0 || begins[0] is '<' or '{' or '[') return null;
        IReadOnlyList<string>? First(char delimiter) { using var reader = new StringReader(text); return Rows(reader, delimiter).FirstOrDefault(); }
        var byComma = First(',');
        var byTab = First('\t');
        var (delimiter, header) = (byTab?.Count ?? 0) > (byComma?.Count ?? 0) ? ('\t', byTab!) : (',', byComma ?? []);
        // a header is a row of short names: a first row with one field, or with a field no name would be as long as, is prose
        return header.Count >= 2 && header.All(h => h.Length <= 200) && header.Any(h => h.Trim().Length > 0) ? (delimiter, header) : null;
    }

    /// <summary>The file's make, read from its head (and, for the encoding, from every byte of it).</summary>
    public static Make Of(string path)
    {
        var head = new byte[HeadBytes];
        int read;
        using (var f = File.OpenRead(path)) read = f.ReadAtLeast(head, head.Length, throwOnEndOfStream: false);
        if (HeaderOf(head, read) is not { } found) throw new NotSupportedException("Not delimited text with a header row: its first row has fewer than two fields divided by commas or by tabs.");
        var utf8 = ValidUtf8(path);
        var encoding = utf8 ? new UTF8Encoding(false, false) : Encoding.GetEncoding(1252);
        // the header again in the encoding the file is really in: a name with an accent is then the name the rows are read under
        using var reader = new StreamReader(path, encoding, detectEncodingFromByteOrderMarks: true);
        var header = Rows(reader, found.Delimiter).FirstOrDefault() ?? found.Header;
        return new(found.Delimiter, encoding, !utf8, Columns(header));
    }

    private static bool ValidUtf8(string path)
    {
        var decoder = new UTF8Encoding(false, true).GetDecoder();
        var bytes = new byte[1 << 16]; var chars = new char[(1 << 16) + 8];
        using var f = File.OpenRead(path);
        try
        {
            int n;
            while ((n = f.Read(bytes, 0, bytes.Length)) > 0) decoder.GetChars(bytes, 0, n, chars, 0, flush: false);
            decoder.GetChars(bytes, 0, 0, chars, 0, flush: true);
            return true;
        }
        catch (DecoderFallbackException) { return false; }
    }

    /// <summary>
    /// The columns' names from the header row: each header with the space round it taken off; one that is blank, or the same
    /// as an earlier one (case apart), is named by its place, counted from 1 ("column 4").
    /// </summary>
    public static IReadOnlyList<string> Columns(IReadOnlyList<string> header)
    {
        var names = new List<string>();
        var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        // the names people gave stand first: a made name never takes one of them
        var given = header.Select(h => h.Trim()).Where(h => h.Length > 0).ToHashSet(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < header.Count; i++)
        {
            var name = header[i].Trim();
            if (name.Length == 0 || !taken.Add(name)) { name = Made(i, n => given.Contains(n) || taken.Contains(n)); taken.Add(name); }
            names.Add(name);
        }
        return names;
    }

    private static string Made(int index, Func<string, bool> isTaken)
    {
        var name = $"column {index + 1}";
        for (var again = 2; isTaken(name); again++) name = $"column {index + 1} ({again})";
        return name;
    }

    /// <summary>
    /// The rows of delimited text, each as its fields in order. A line with nothing on it is no row. A field that begins with
    /// a double quote runs to the quote that closes it: a quote written twice within is one quote, and a line break within
    /// is kept (as one line feed).
    /// </summary>
    public static IEnumerable<IReadOnlyList<string>> Rows(TextReader reader, char delimiter)
    {
        var row = new List<string>();
        var field = new StringBuilder();
        bool quoted = false, wasQuoted = false, atStart = true, first = true;
        int c;
        while ((c = reader.Read()) >= 0)
        {
            var ch = (char)c;
            if (first) { first = false; if (ch == '\uFEFF') continue; }
            if (quoted)
            {
                if (ch == '"')
                {
                    if (reader.Peek() == '"') { reader.Read(); field.Append('"'); }
                    else quoted = false;
                }
                else if (ch == '\r') { if (reader.Peek() == '\n') reader.Read(); field.Append('\n'); }
                else field.Append(ch);
                continue;
            }
            if (ch == '"' && atStart) { quoted = true; wasQuoted = true; atStart = false; continue; }
            if (ch == delimiter) { row.Add(field.ToString()); field.Clear(); atStart = true; wasQuoted = false; continue; }
            if (ch is '\r' or '\n')
            {
                if (ch == '\r' && reader.Peek() == '\n') reader.Read();
                // a line with nothing on it is no row; one of delimiters alone is a row of empty fields
                if (row.Count > 0 || field.Length > 0 || wasQuoted) { row.Add(field.ToString()); yield return row; row = []; }
                field.Clear(); atStart = true; wasQuoted = false;
                continue;
            }
            field.Append(ch);
            atStart = false;
        }
        if (row.Count > 0 || field.Length > 0 || wasQuoted) { row.Add(field.ToString()); yield return row; }
    }

    /// <summary>
    /// The file's records, each as its fields in the order written, named by their columns: every cell of the row, an empty
    /// one too (it is counted as empty by whoever describes the file, and is a value to nobody else).
    /// </summary>
    public static IEnumerable<IReadOnlyList<(string Path, string Text)>> Records(string path)
    {
        var make = Of(path);
        using var reader = new StreamReader(path, make.Encoding, detectEncodingFromByteOrderMarks: true);
        var header = true;
        foreach (var row in Rows(reader, make.Delimiter))
        {
            if (header) { header = false; continue; }
            var fields = new (string, string)[row.Count];
            for (var i = 0; i < row.Count; i++)
                fields[i] = (i < make.Columns.Count ? make.Columns[i] : Made(i, n => make.Columns.Contains(n, StringComparer.OrdinalIgnoreCase)), row[i]);
            yield return fields;
        }
    }
}
