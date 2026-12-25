using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Inventory.Barcodes;
using ZXing;
using ZXing.Common;
using Inventory.Barcodes.Enums;

namespace AydoganERP.Tests.Barcodes;

/// <summary>
/// The linear encoders are written by hand, so every symbology's SVG is painted to pixels and read back with ZXing's
/// decoders, which share no code with them. This says the symbols are well formed, not that a printer and scanner manage them.
/// </summary>
public partial class BarcodeScanTests
{
    [Theory]
    [InlineData(BarcodeType.Ean13, "4006381333931", BarcodeFormat.EAN_13)]
    [InlineData(BarcodeType.Ean13, "8690000000005", BarcodeFormat.EAN_13)]
    [InlineData(BarcodeType.Ean13, "2000000000015", BarcodeFormat.EAN_13)]
    [InlineData(BarcodeType.Ean8, "96385074", BarcodeFormat.EAN_8)]
    [InlineData(BarcodeType.UpcA, "036000291452", BarcodeFormat.UPC_A)]
    [InlineData(BarcodeType.Itf14, "15400141288763", BarcodeFormat.ITF)]
    [InlineData(BarcodeType.Code128, "STK-001 abc", BarcodeFormat.CODE_128)]
    [InlineData(BarcodeType.Code128, "12345", BarcodeFormat.CODE_128)]
    [InlineData(BarcodeType.QrCode, "https://example.test/ürün?k=1", BarcodeFormat.QR_CODE)]
    [InlineData(BarcodeType.DataMatrix, "STK-001/LOT42", BarcodeFormat.DATA_MATRIX)]
    // All 43 characters of Code 39, a few at a time so the symbols stay a readable length.
    [InlineData(BarcodeType.Code39, "0123456789", BarcodeFormat.CODE_39)]
    [InlineData(BarcodeType.Code39, "ABCDEFGHIJ", BarcodeFormat.CODE_39)]
    [InlineData(BarcodeType.Code39, "KLMNOPQRST", BarcodeFormat.CODE_39)]
    [InlineData(BarcodeType.Code39, "UVWXYZ-. $/+%", BarcodeFormat.CODE_39)]
    public void Rendered_symbol_reads_back(BarcodeType type, string value, BarcodeFormat format)
    {
        var (pixels, width, height) = Paint(BarcodeRenderer.RenderSvg(type, value, new BarcodeRenderOptions(ShowText: false)));

        var reader = new BarcodeReaderGeneric { Options = new DecodingOptions { PossibleFormats = [format], TryHarder = true, CharacterSet = "UTF-8" } };
        var result = reader.Decode(new RGBLuminanceSource(pixels, width, height, RGBLuminanceSource.BitmapFormat.Gray8));

        Assert.NotNull(result);
        Assert.Equal(value, result.Text);
    }

    [Fact]
    public void Code39_cases_cover_the_whole_character_set()
    {
        const string covered = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ-. $/+%*";
        Assert.Equal(Code39Encoder.CharacterPatterns.Keys.Order(), covered.Order());
    }

    /// <summary>Paints the black rectangles of the SVG (rects, and the closed boxes of the bar path) on white.</summary>
    private static (byte[] Pixels, int Width, int Height) Paint(string svg)
    {
        var root = XDocument.Parse(svg[svg.IndexOf("<svg", StringComparison.Ordinal)..]).Root!;
        static int Number(string? value) => (int)double.Parse(value!, CultureInfo.InvariantCulture);
        var viewBox = root.Attribute("viewBox")?.Value.Split(' ');
        var width = Number(viewBox?[2] ?? root.Attribute("width")?.Value);
        var height = Number(viewBox?[3] ?? root.Attribute("height")?.Value);
        var pixels = Enumerable.Repeat((byte)255, width * height).ToArray();

        void Fill(int x, int y, int w, int h)
        {
            for (var row = y; row < y + h; row++)
                Array.Fill(pixels, (byte)0, row * width + x, w);
        }

        foreach (var element in root.Descendants())
        {
            var paint = (string?)element.Attribute("fill") ?? (string?)element.Attribute("style") ?? "";
            var white = paint.Contains("#fff", StringComparison.OrdinalIgnoreCase) || paint.Contains("FFFFFF", StringComparison.OrdinalIgnoreCase)
                || paint.Contains("white", StringComparison.OrdinalIgnoreCase);
            if (element.Name.LocalName == "rect" && !white)
                Fill(Number((string?)element.Attribute("x") ?? "0"), Number((string?)element.Attribute("y") ?? "0"),
                    Number(element.Attribute("width")!.Value), Number(element.Attribute("height")!.Value));
            else if (element.Name.LocalName == "path")
                foreach (Match box in Box().Matches(element.Attribute("d")!.Value))
                    Fill(Number(box.Groups[1].Value), Number(box.Groups[2].Value), Number(box.Groups[3].Value), Number(box.Groups[4].Value));
        }

        return (pixels, width, height);
    }

    [GeneratedRegex(@"M(\d+) (\d+)h(\d+)v(\d+)h-\d+z")]
    private static partial Regex Box();
}
