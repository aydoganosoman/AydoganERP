using System.Globalization;
using System.Text;

namespace BuildingBlocks.Application.Common.Export;

/// <summary>A file a request produces for download.</summary>
public record ExportFile(byte[] Content, string ContentType, string FileName);

/// <summary>One column of a CSV export. <paramref name="IsText"/> columns are guarded against formula injection.</summary>
public record CsvColumn<T>(string Header, Func<T, string?> Value, bool IsText = true);

/// <summary>
/// Writes CSV that Turkish Excel opens as it is: UTF-8 with a BOM (so ç, ğ, ş show right), ';' between fields
/// (',' is the decimal separator there) and CRLF line ends. Numbers and dates use Turkish formats.
/// </summary>
public static class CsvExport
{
    public const char Separator = ';';
    public const string ContentType = "text/csv; charset=utf-8";

    public static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public static byte[] Write<T>(IEnumerable<T> rows, IReadOnlyList<CsvColumn<T>> columns)
    {
        var builder = new StringBuilder();
        AppendLine(builder, columns.Select(c => Escape(c.Header, true)));
        foreach (var row in rows)
        {
            AppendLine(builder, columns.Select(c => Escape(c.Value(row), c.IsText)));
        }

        var preamble = Encoding.UTF8.GetPreamble();
        var body = Encoding.UTF8.GetBytes(builder.ToString());
        var content = new byte[preamble.Length + body.Length];
        preamble.CopyTo(content, 0);
        body.CopyTo(content, preamble.Length);
        return content;
    }

    public static string Amount(decimal value) => value.ToString("0.00", Turkish);

    public static string Date(DateTime? value) => value?.ToString("dd.MM.yyyy", Turkish) ?? "";

    private static void AppendLine(StringBuilder builder, IEnumerable<string> fields)
    {
        builder.Append(string.Join(Separator, fields));
        builder.Append("\r\n");
    }

    private static string Escape(string? value, bool isText)
    {
        if (string.IsNullOrEmpty(value))
        {
            return "";
        }

        // A cell starting with these is run as a formula by spreadsheet programs.
        if (isText && value[0] is '=' or '+' or '-' or '@' or '\t' or '\r')
        {
            value = "'" + value;
        }

        return value.IndexOfAny([Separator, '"', '\r', '\n']) >= 0 ? "\"" + value.Replace("\"", "\"\"") + "\"" : value;
    }
}
