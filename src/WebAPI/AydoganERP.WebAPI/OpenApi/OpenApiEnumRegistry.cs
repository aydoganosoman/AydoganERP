using System.Collections.Concurrent;
using System.Text;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;

namespace AydoganERP.WebAPI.OpenApi;

/// <summary>Tracks enum types encountered during OpenAPI schema generation and builds rich numeric enum schemas.</summary>
public sealed class OpenApiEnumRegistry
{
    private readonly ConcurrentDictionary<string, Type> _allEnums = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, byte> _nonNullableEnums = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, Type> _referencedEnums = new(StringComparer.Ordinal);

    public void RegisterNonNullable(Type enumType)
    {
        if (!enumType.IsEnum)
        {
            return;
        }

        _allEnums.TryAdd(enumType.Name, enumType);
        _nonNullableEnums.TryAdd(enumType.Name, 0);
    }

    public void RegisterNullable(Type enumType)
    {
        if (!enumType.IsEnum)
        {
            return;
        }

        _allEnums.TryAdd(enumType.Name, enumType);
        _referencedEnums.TryAdd(enumType.Name, enumType);
    }

    public IReadOnlyDictionary<string, Type> GetReferencedEnums() => _referencedEnums;

    public IReadOnlyDictionary<string, Type> GetNullableOnlyEnums() =>
        _allEnums
            .Where(kvp => !_nonNullableEnums.ContainsKey(kvp.Key))
            .ToDictionary(kvp => kvp.Key, kvp => kvp.Value, StringComparer.Ordinal);

    public static OpenApiSchema BuildEnumSchema(Type enumType, XmlDocumentationStore xmlDocs)
    {
        var underlyingType = Enum.GetUnderlyingType(enumType);
        var isInt64 = underlyingType == typeof(long) || underlyingType == typeof(ulong);

        var entries = Enum.GetNames(enumType)
            .Select(name =>
            {
                var raw = Enum.Parse(enumType, name);
                var numericValue = underlyingType == typeof(ulong)
                    ? unchecked((long)Convert.ToUInt64(raw))
                    : Convert.ToInt64(raw);
                return (Name: name, Value: numericValue);
            })
            .OrderBy(e => e.Value)
            .ThenBy(e => e.Name, StringComparer.Ordinal)
            .ToList();

        var enumValues = new List<IOpenApiAny>(entries.Count);
        var enumNames = new OpenApiArray();
        var enumVarNames = new OpenApiArray();
        var description = new StringBuilder();

        var typeSummary = xmlDocs.GetTypeSummary(enumType);
        if (!string.IsNullOrWhiteSpace(typeSummary))
        {
            description.AppendLine(typeSummary);
            description.AppendLine();
        }

        foreach (var (name, value) in entries)
        {
            enumValues.Add(isInt64 ? new OpenApiLong(value) : new OpenApiInteger((int)value));
            enumNames.Add(new OpenApiString(name));
            enumVarNames.Add(new OpenApiString(name));

            var memberSummary = xmlDocs.GetEnumMemberSummary(enumType, name);
            if (!string.IsNullOrWhiteSpace(memberSummary))
            {
                description.Append("- `").Append(value).Append("` = `").Append(name).Append("` — ").AppendLine(memberSummary);
            }
            else
            {
                description.Append("- `").Append(value).Append("` = `").Append(name).AppendLine("`");
            }
        }

        var schema = new OpenApiSchema
        {
            Type = "integer",
            Format = isInt64 ? "int64" : "int32",
            Enum = enumValues,
            Description = description.ToString().TrimEnd()
        };

        schema.Extensions["x-enumNames"] = enumNames;
        schema.Extensions["x-enum-varnames"] = enumVarNames;

        return schema;
    }
}
