using System.Reflection;
using System.Text;

namespace AydoganERP.WebAPI.OpenApi;

/// <summary>Loads and caches the embedded Turkish OpenAPI developer guide HTML page.</summary>
public static class ApiGuideHtmlProvider
{
    public const string ResourceName = "AydoganERP.WebAPI.OpenApi.api-guide.html";

    private static readonly Lazy<string> CachedHtml = new(LoadHtml);

    public static string GetHtml() => CachedHtml.Value;

    private static string LoadHtml()
    {
        var assembly = typeof(ApiGuideHtmlProvider).Assembly;
        using var stream = assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Gömülü OpenAPI kılavuz kaynağı bulunamadı: '{ResourceName}'.");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }
}
