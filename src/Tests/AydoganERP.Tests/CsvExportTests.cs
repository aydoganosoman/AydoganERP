using System.Text;
using BuildingBlocks.Application.Common.Export;

namespace AydoganERP.Tests;

public class CsvExportTests
{
    private sealed record Row(string Name, decimal Amount);

    private static readonly IReadOnlyList<CsvColumn<Row>> Columns =
    [
        new("Unvan", r => r.Name),
        new("Tutar", r => CsvExport.Amount(r.Amount), false)
    ];

    [Fact]
    public void StartsWithTheUtf8Bom_AndUsesSemicolonsAndCrLf()
    {
        var bytes = CsvExport.Write([new Row("Çağrı Şahin", 1234.5m)], Columns);

        Assert.Equal([0xEF, 0xBB, 0xBF], bytes[..3]);
        Assert.Equal("Unvan;Tutar\r\nÇağrı Şahin;1234,50\r\n", Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3));
    }

    [Fact]
    public void QuotesFieldsWithSeparatorsQuotesOrLineBreaks()
    {
        var text = Body(CsvExport.Write([new Row("A;B", 1m), new Row("\"Tırnak\"", 1m), new Row("İki\nsatır", 1m)], Columns));

        Assert.Contains("\"A;B\";1,00", text);
        Assert.Contains("\"\"\"Tırnak\"\"\";1,00", text);
        Assert.Contains("\"İki\nsatır\";1,00", text);
    }

    [Fact]
    public void TextThatLooksLikeAFormula_IsNotRunAsOne_ButNegativeAmountsStayNumbers()
    {
        var text = Body(CsvExport.Write([new Row("=HYPERLINK(\"x\")", -5m)], Columns));

        Assert.Contains("\"'=HYPERLINK(\"\"x\"\")\";-5,00", text);
    }

    private static string Body(byte[] bytes) => Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
}
