using System.Collections.Concurrent;
using System.Net;
using System.Text.RegularExpressions;
using BuildingBlocks.Application.Common.Email;

namespace BuildingBlocks.Infrastructure.Email;

/// <summary>
/// Loads embedded HTML email templates from registered module assemblies.
/// Supports raw HTML placeholders (<c>{{{Key}}}</c>) and HTML-encoded placeholders (<c>{{Key}}</c>).
/// </summary>
public sealed partial class EmbeddedEmailTemplateRenderer : IEmailTemplateRenderer
{
    private readonly IReadOnlyList<EmailTemplateSource> _sources;
    private readonly ConcurrentDictionary<string, string> _cache = new(StringComparer.Ordinal);

    public EmbeddedEmailTemplateRenderer(IEnumerable<EmailTemplateSource> sources)
    {
        _sources = sources.ToList();
    }

    public string Render(string templateName, IReadOnlyDictionary<string, string?> variables)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(templateName);
        ArgumentNullException.ThrowIfNull(variables);

        var normalized = templateName.EndsWith(".html", StringComparison.OrdinalIgnoreCase)
            ? templateName
            : $"{templateName}.html";

        var template = _cache.GetOrAdd(normalized, LoadTemplate);

        // Replace triple-brace raw HTML placeholders first, then HTML-encoded double-brace placeholders.
        var rendered = RawPlaceholderPattern().Replace(
            template,
            match => variables.TryGetValue(match.Groups[1].Value, out var value) ? value ?? string.Empty : string.Empty
        );

        rendered = EncodedPlaceholderPattern().Replace(
            rendered,
            match =>
                variables.TryGetValue(match.Groups[1].Value, out var value)
                    ? WebUtility.HtmlEncode(value ?? string.Empty)
                    : string.Empty
        );

        return rendered;
    }

    private string LoadTemplate(string fileName)
    {
        foreach (var source in _sources)
        {
            var resourceName = $"{source.ResourcePrefix}.{fileName}";
            using var stream = source.Assembly.GetManifestResourceStream(resourceName);
            if (stream is null)
            {
                continue;
            }

            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }

        throw new FileNotFoundException($"Embedded email template '{fileName}' was not found in any registered template source.");
    }

    [GeneratedRegex(@"\{\{\{([A-Za-z0-9_]+)\}\}\}")]
    private static partial Regex RawPlaceholderPattern();

    [GeneratedRegex(@"\{\{([A-Za-z0-9_]+)\}\}")]
    private static partial Regex EncodedPlaceholderPattern();
}
