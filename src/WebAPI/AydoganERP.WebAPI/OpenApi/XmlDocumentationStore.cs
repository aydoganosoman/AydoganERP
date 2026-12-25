using System.Collections.Concurrent;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace AydoganERP.WebAPI.OpenApi;

/// <summary>Loads and queries XML documentation summaries generated for AydoganERP assemblies.</summary>
public sealed partial class XmlDocumentationStore
{
    private static readonly string[] AssemblyPrefixes =
    [
        "AydoganERP.",
        "BuildingBlocks.",
        "CompanySettings.",
        "Customers.",
        "EInvoice.",
        "Finance.",
        "Identity.",
        "Inventory.",
        "Shared.",
        "SystemReference.",
        "TenantManagement."
    ];

    private readonly Lazy<Dictionary<string, XElement>> _members = new(LoadMembers);
    private readonly ConcurrentDictionary<string, string?> _summaryCache = new(StringComparer.Ordinal);

    public string? GetTypeSummary(Type type)
    {
        var key = $"T:{GetXmlTypeName(type)}";
        return _summaryCache.GetOrAdd(key, k => ExtractSummary(k));
    }

    public string? GetPropertySummary(PropertyInfo property)
    {
        var declaringType = property.DeclaringType;
        if (declaringType is null)
        {
            return null;
        }

        var key = $"P:{GetXmlTypeName(declaringType)}.{property.Name}";
        return _summaryCache.GetOrAdd(key, k =>
        {
            var direct = ExtractSummary(k);
            if (!string.IsNullOrWhiteSpace(direct))
            {
                return direct;
            }

            return ExtractRecordConstructorParamSummary(declaringType, property.Name);
        });
    }

    public string? GetEnumMemberSummary(Type enumType, string memberName)
    {
        var key = $"F:{GetXmlTypeName(enumType)}.{memberName}";
        return _summaryCache.GetOrAdd(key, k => ExtractSummary(k));
    }

    private string? ExtractSummary(string memberKey)
    {
        if (!_members.Value.TryGetValue(memberKey, out var memberElement))
        {
            return null;
        }

        var summaryElement = memberElement.Element("summary");
        return summaryElement is null ? null : CleanXmlText(summaryElement);
    }

    private string? ExtractRecordConstructorParamSummary(Type declaringType, string propertyName)
    {
        var ctorPrefix = $"M:{GetXmlTypeName(declaringType)}.#ctor(";
        foreach (var (key, memberElement) in _members.Value)
        {
            if (!key.StartsWith(ctorPrefix, StringComparison.Ordinal))
            {
                continue;
            }

            var paramElement = memberElement
                .Elements("param")
                .FirstOrDefault(e => string.Equals(
                    (string?)e.Attribute("name"),
                    propertyName,
                    StringComparison.OrdinalIgnoreCase));

            if (paramElement is not null)
            {
                var text = CleanXmlText(paramElement);
                if (!string.IsNullOrWhiteSpace(text))
                {
                    return text;
                }
            }
        }

        return null;
    }

    private static string GetXmlTypeName(Type type)
    {
        var target = type.IsGenericType && !type.IsGenericTypeDefinition
            ? type.GetGenericTypeDefinition()
            : type;

        var fullName = target.FullName ?? $"{target.Namespace}.{target.Name}";
        return fullName.Replace('+', '.');
    }

    private static Dictionary<string, XElement> LoadMembers()
    {
        var map = new Dictionary<string, XElement>(StringComparer.Ordinal);
        var baseDir = AppContext.BaseDirectory;
        if (!Directory.Exists(baseDir))
        {
            return map;
        }

        foreach (var xmlPath in Directory.EnumerateFiles(baseDir, "*.xml", SearchOption.TopDirectoryOnly))
        {
            var fileName = Path.GetFileName(xmlPath);
            if (!AssemblyPrefixes.Any(prefix => fileName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            try
            {
                var doc = XDocument.Load(xmlPath);
                var memberNodes = doc.Root?.Element("members")?.Elements("member");
                if (memberNodes is null)
                {
                    continue;
                }

                foreach (var member in memberNodes)
                {
                    var name = (string?)member.Attribute("name");
                    if (!string.IsNullOrWhiteSpace(name))
                    {
                        map.TryAdd(name, member);
                    }
                }
            }
            catch
            {
                // Ignore malformed or unreadable XML files so OpenAPI generation never fails on doc metadata.
            }
        }

        return map;
    }

    private static string? CleanXmlText(XElement element)
    {
        var sb = new StringBuilder();
        AppendNodeText(element, sb);
        var normalized = WhitespaceRegex().Replace(sb.ToString(), " ").Trim();
        return string.IsNullOrWhiteSpace(normalized) ? null : normalized;
    }

    private static void AppendNodeText(XContainer container, StringBuilder sb)
    {
        foreach (var node in container.Nodes())
        {
            switch (node)
            {
                case XText text:
                    sb.Append(text.Value);
                    break;
                case XElement child:
                    switch (child.Name.LocalName)
                    {
                        case "see":
                        case "seealso":
                        {
                            var langword = (string?)child.Attribute("langword");
                            if (!string.IsNullOrWhiteSpace(langword))
                            {
                                sb.Append('`').Append(langword).Append('`');
                                break;
                            }

                            var cref = (string?)child.Attribute("cref");
                            if (!string.IsNullOrWhiteSpace(cref))
                            {
                                sb.Append('`').Append(ShortenCref(cref)).Append('`');
                                break;
                            }

                            if (!string.IsNullOrWhiteSpace(child.Value))
                            {
                                sb.Append(child.Value);
                            }
                            break;
                        }
                        case "paramref":
                        case "typeparamref":
                        {
                            var name = (string?)child.Attribute("name");
                            if (!string.IsNullOrWhiteSpace(name))
                            {
                                sb.Append('`').Append(name).Append('`');
                            }
                            break;
                        }
                        case "c":
                        case "code":
                            sb.Append('`').Append(child.Value.Trim()).Append('`');
                            break;
                        case "para":
                            sb.Append(' ');
                            AppendNodeText(child, sb);
                            sb.Append(' ');
                            break;
                        default:
                            AppendNodeText(child, sb);
                            break;
                    }
                    break;
            }
        }
    }

    private static string ShortenCref(string cref)
    {
        var stripped = cref.Length > 2 && cref[1] == ':' ? cref[2..] : cref;
        var parenIndex = stripped.IndexOf('(');
        if (parenIndex >= 0)
        {
            stripped = stripped[..parenIndex];
        }

        var lastDot = stripped.LastIndexOf('.');
        var shortName = lastDot >= 0 && lastDot < stripped.Length - 1 ? stripped[(lastDot + 1)..] : stripped;
        var tickIndex = shortName.IndexOf('`');
        return tickIndex >= 0 ? shortName[..tickIndex] : shortName;
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
