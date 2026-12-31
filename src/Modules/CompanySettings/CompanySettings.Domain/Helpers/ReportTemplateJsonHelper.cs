using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using BuildingBlocks.Domain.Common;

namespace CompanySettings.Domain.Helpers;

public sealed record ReportTemplateJsonMetadata(
    string PaperSize,
    decimal WidthMm,
    decimal HeightMm,
    string Orientation);

public static class ReportTemplateJsonHelper
{
    public const int MaxTemplateJsonBytes = 1_048_576;
    public const string DefaultPaperSize = "A4";
    public const decimal DefaultWidthMm = 210m;
    public const decimal DefaultHeightMm = 297m;
    public const string DefaultOrientation = "portrait";

    public static ReportTemplateJsonMetadata ValidateAndExtract(string templateJson)
    {
        Guard.Against(string.IsNullOrWhiteSpace(templateJson), "Şablon JSON içeriği boş olamaz.");

        var byteCount = Encoding.UTF8.GetByteCount(templateJson);
        Guard.Against(byteCount > MaxTemplateJsonBytes, "Şablon JSON boyutu 1 MB sınırını aşamaz.");

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(templateJson);
        }
        catch (JsonException)
        {
            throw new DomainException("Şablon JSON içeriği geçerli bir JSON formatında olmalıdır.");
        }

        using (document)
        {
            var root = document.RootElement;
            Guard.Against(root.ValueKind != JsonValueKind.Object, "Şablon JSON kökü bir nesne olmalıdır.");

            Guard.Against(
                !root.TryGetProperty("pageSettings", out var pageSettings) || pageSettings.ValueKind != JsonValueKind.Object,
                "Şablon JSON içinde 'pageSettings' nesnesi zorunludur.");

            Guard.Against(
                !root.TryGetProperty("bands", out var bands) || bands.ValueKind != JsonValueKind.Array,
                "Şablon JSON içinde 'bands' dizisi zorunludur.");

            var paperSize = ExtractPaperSize(pageSettings);
            var widthMm = ExtractDimension(pageSettings, "widthMm", DefaultWidthMm);
            var heightMm = ExtractDimension(pageSettings, "heightMm", DefaultHeightMm);
            var orientation = ExtractOrientation(pageSettings);

            return new ReportTemplateJsonMetadata(paperSize, widthMm, heightMm, orientation);
        }
    }

    public static string RewriteIdentity(string templateJson, Guid newId, string newName)
    {
        JsonNode? parsed;
        try
        {
            parsed = JsonNode.Parse(templateJson);
        }
        catch (JsonException)
        {
            throw new DomainException("Şablon JSON içeriği geçerli bir JSON formatında olmalıdır.");
        }

        if (parsed is not JsonObject root)
        {
            throw new DomainException("Şablon JSON kökü bir nesne olmalıdır.");
        }

        root["id"] = newId.ToString();
        root["name"] = newName;
        return root.ToJsonString();
    }

    private static string ExtractPaperSize(JsonElement pageSettings)
    {
        if (!pageSettings.TryGetProperty("size", out var sizeProp) || sizeProp.ValueKind != JsonValueKind.String)
        {
            return DefaultPaperSize;
        }

        var value = sizeProp.GetString()?.Trim();
        if (string.IsNullOrWhiteSpace(value))
        {
            return DefaultPaperSize;
        }

        Guard.Against(value.Length > 32, "Kağıt boyutu en fazla 32 karakter olabilir.");
        return value;
    }

    private static decimal ExtractDimension(JsonElement pageSettings, string propertyName, decimal fallback)
    {
        if (!pageSettings.TryGetProperty(propertyName, out var prop) || prop.ValueKind != JsonValueKind.Number)
        {
            return fallback;
        }

        if (!prop.TryGetDecimal(out var value))
        {
            throw new DomainException($"'pageSettings.{propertyName}' geçerli bir sayı olmalıdır.");
        }

        Guard.Against(value <= 0m || value > 5000m, $"'pageSettings.{propertyName}' 0 ile 5000 mm arasında olmalıdır.");
        return Math.Round(value, 2, MidpointRounding.AwayFromZero);
    }

    private static string ExtractOrientation(JsonElement pageSettings)
    {
        if (!pageSettings.TryGetProperty("orientation", out var prop) || prop.ValueKind != JsonValueKind.String)
        {
            return DefaultOrientation;
        }

        var normalized = prop.GetString()?.Trim().ToLowerInvariant();
        return normalized == "landscape" ? "landscape" : DefaultOrientation;
    }
}
