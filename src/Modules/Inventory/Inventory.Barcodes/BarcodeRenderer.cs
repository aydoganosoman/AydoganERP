using System.Globalization;
using System.Security;
using System.Text;
using ZXing;
using ZXing.Common;
using ZXing.QrCode;
using ZXing.Rendering;
using Inventory.Barcodes.Enums;

namespace Inventory.Barcodes;

/// <param name="ModuleWidth">Width in pixels of the narrowest bar (linear codes).</param>
/// <param name="Height">Bar height in pixels (linear codes).</param>
/// <param name="ShowText">Print the human-readable value under linear codes.</param>
/// <param name="FontSize">Human-readable text size in pixels.</param>
/// <param name="Size">Width and height in pixels of QR and Data Matrix symbols.</param>
public sealed record BarcodeRenderOptions(int ModuleWidth = 2, int Height = 80, bool ShowText = true, int FontSize = 12, int Size = 200);

/// <summary>Renders barcodes to SVG. Linear symbologies are drawn from bar patterns; QR and Data Matrix use ZXing.Net.</summary>
public static class BarcodeRenderer
{
    public static string RenderSvg(BarcodeType type, string value, BarcodeRenderOptions? options = null)
    {
        options ??= new BarcodeRenderOptions();
        if (options.ModuleWidth < 1 || options.Height < 1 || options.FontSize < 1 || options.Size < 1)
            throw new ArgumentException("Render options must be positive.", nameof(options));

        var validation = BarcodeRules.Validate(type, value);
        if (!validation.IsValid)
            throw new ArgumentException(validation.Message, nameof(value));

        return type switch
        {
            BarcodeType.QrCode or BarcodeType.DataMatrix => RenderMatrix(type, value, options),
            _ => RenderLinear(type, value, options),
        };
    }

    private static string RenderMatrix(BarcodeType type, string value, BarcodeRenderOptions options)
    {
        var writer = new BarcodeWriterSvg
        {
            Format = type == BarcodeType.QrCode ? BarcodeFormat.QR_CODE : BarcodeFormat.DATA_MATRIX,
            Options = type == BarcodeType.QrCode
                ? new QrCodeEncodingOptions
                {
                    Width = options.Size,
                    Height = options.Size,
                    Margin = 2,
                    CharacterSet = "UTF-8",
                }
                : new EncodingOptions
                {
                    Width = options.Size,
                    Height = options.Size,
                    Margin = 2,
                },
        };
        return writer.Write(value).Content;
    }

    private static string RenderLinear(BarcodeType type, string value, BarcodeRenderOptions options)
    {
        var modules = type switch
        {
            BarcodeType.Ean13 => EanEncoder.EncodeEan13(value),
            BarcodeType.Ean8 => EanEncoder.EncodeEan8(value),
            BarcodeType.UpcA => EanEncoder.EncodeUpcA(value),
            BarcodeType.Itf14 => ItfEncoder.Encode(value),
            BarcodeType.Code39 => Code39Encoder.Encode(value),
            BarcodeType.Code128 => Code128Encoder.EncodeModules(value),
            _ => throw new ArgumentOutOfRangeException(nameof(type)),
        };

        var mw = options.ModuleWidth;
        var isEanFamily = type is BarcodeType.Ean13 or BarcodeType.Ean8 or BarcodeType.UpcA;
        var quiet = isEanFamily ? 11 : 10; // in modules
        var fontSize = options.FontSize;
        var textBand = options.ShowText ? fontSize + 3 : 0;

        // EAN/UPC guard bars reach down beside the digits.
        var guardExtra = isEanFamily && options.ShowText ? fontSize / 2 + 2 : 0;
        var bearer = type == BarcodeType.Itf14 ? 4 * mw : 0;
        var barTop = bearer;
        var barHeight = options.Height;
        var width = (modules.Length + 2 * quiet) * mw;
        var height = barTop + barHeight + guardExtra + textBand + bearer;
        var inv = CultureInfo.InvariantCulture;

        var path = new StringBuilder();
        var i = 0;
        while (i < modules.Length)
        {
            if (modules[i] != '1')
            {
                i++;
                continue;
            }
            var start = i;
            while (i < modules.Length && modules[i] == '1')
                i++;
            var extra = isEanFamily && IsGuardRun(type, start, i - start, modules.Length) ? guardExtra : 0;
            path.Append(inv, $"M{(quiet + start) * mw} {barTop}h{(i - start) * mw}v{barHeight + extra}h-{(i - start) * mw}z");
        }

        var sb = new StringBuilder();
        sb.Append(inv, $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{width}\" height=\"{height}\" viewBox=\"0 0 {width} {height}\">");
        sb.Append(inv, $"<rect width=\"{width}\" height=\"{height}\" fill=\"#fff\"/>");
        sb.Append("<path fill=\"#000\" shape-rendering=\"crispEdges\" d=\"").Append(path).Append("\"/>");

        if (bearer > 0)
        {
            sb.Append(inv, $"<rect x=\"{quiet * mw}\" y=\"0\" width=\"{modules.Length * mw}\" height=\"{bearer}\" fill=\"#000\"/>");
            sb.Append(inv, $"<rect x=\"{quiet * mw}\" y=\"{height - bearer}\" width=\"{modules.Length * mw}\" height=\"{bearer}\" fill=\"#000\"/>");
        }

        if (options.ShowText)
        {
            var baseline = barTop + barHeight + guardExtra + fontSize;
            foreach (var (text, centre) in TextRuns(type, value, modules.Length, quiet))
                AppendText(sb, text, centre * mw, baseline, fontSize);
        }

        return sb.Append("</svg>").ToString();
    }

    /// <summary>The start, centre and end guards (and for UPC-A the first and last digit) hang below the other bars.</summary>
    private static bool IsGuardRun(BarcodeType type, int start, int length, int total)
    {
        var centre = total == 67 ? 31 : 45;
        var isEnd = start == 0 || start + length == total;
        var isCentre = start >= centre && start + length <= centre + 5;
        if (isEnd || isCentre)
            return true;
        return type == BarcodeType.UpcA && (start < 10 || start + length > total - 10);
    }

    /// <summary>Human-readable text with its centre position in modules from the left edge of the image.</summary>
    private static IEnumerable<(string Text, double Centre)> TextRuns(BarcodeType type, string value, int modules, int quiet)
    {
        switch (type)
        {
            case BarcodeType.Ean13:
                yield return (value[..1], quiet - 5.5);
                yield return (value[1..7], quiet + 3 + 21);
                yield return (value[7..], quiet + 50 + 21);
                break;
            case BarcodeType.Ean8:
                yield return (value[..4], quiet + 3 + 14);
                yield return (value[4..], quiet + 36 + 14);
                break;
            case BarcodeType.UpcA:
                yield return (value[..1], quiet - 5.5);
                yield return (value[1..6], quiet + 10 + 17.5);
                yield return (value[6..11], quiet + 50 + 17.5);
                yield return (value[11..], quiet + modules + 5.5);
                break;
            default:
                yield return (value, quiet + modules / 2.0);
                break;
        }
    }

    private static void AppendText(StringBuilder sb, string text, double x, int baseline, int fontSize)
    {
        var inv = CultureInfo.InvariantCulture;
        sb.Append(
            inv,
            $"<text x=\"{x:0.##}\" y=\"{baseline}\" font-family=\"monospace\" font-size=\"{fontSize}\" text-anchor=\"middle\" fill=\"#000\">"
        );
        sb.Append(SecurityElement.Escape(text)).Append("</text>");
    }
}
