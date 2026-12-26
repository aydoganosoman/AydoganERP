using System.Reflection;
using BuildingBlocks.Application.Enums;
using BuildingBlocks.Application.OpenApi;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;

namespace AydoganERP.WebAPI.OpenApi;

/// <summary>Emits OpenAPI x-* field metadata extensions from <see cref="ApiFieldAttribute"/> annotations.</summary>
public sealed class AydoganApiFieldSchemaTransformer(OpenApiEnumRegistry enumRegistry) : IOpenApiSchemaTransformer
{
    public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        if (context.JsonPropertyInfo is null)
        {
            return Task.CompletedTask;
        }

        var attribute = ResolveAttribute(context.JsonPropertyInfo);
        if (attribute is null)
        {
            return Task.CompletedTask;
        }

        var propertyType = context.JsonPropertyInfo.PropertyType;
        if (propertyType.IsEnum)
        {
            WrapEnumPropertyAsRef(schema, propertyType, nullable: false, enumRegistry);
        }
        else if (Nullable.GetUnderlyingType(propertyType) is { IsEnum: true } underlyingEnum)
        {
            WrapEnumPropertyAsRef(schema, underlyingEnum, nullable: true, enumRegistry);
        }

        if (!string.IsNullOrWhiteSpace(attribute.SourceModule))
        {
            schema.Extensions["x-source-module"] = new OpenApiString(attribute.SourceModule.Trim());
        }

        if (attribute.Freshness == DataFreshness.Eventual)
        {
            schema.Extensions["x-freshness"] = new OpenApiString("eventual");
        }

        if (attribute.Sortable)
        {
            schema.Extensions["x-sortable"] = new OpenApiBoolean(true);
        }

        if (!string.IsNullOrWhiteSpace(attribute.SortKey))
        {
            schema.Extensions["x-sort-key"] = new OpenApiString(attribute.SortKey.Trim());
        }

        if (attribute.Filterable)
        {
            schema.Extensions["x-filterable"] = new OpenApiBoolean(true);
        }

        return Task.CompletedTask;
    }

    private static void WrapEnumPropertyAsRef(
        OpenApiSchema schema,
        Type enumType,
        bool nullable,
        OpenApiEnumRegistry enumRegistry
    )
    {
        // Keep the shared enum component schema untouched by removing its schema-id annotation
        // from this property wrapper and registering the enum for clean component emission.
        schema.Annotations?.Remove("x-schema-id");
        enumRegistry.RegisterNullable(enumType);

        schema.Type = null;
        schema.Format = null;
        schema.Enum?.Clear();
        schema.Properties?.Clear();
        schema.Description = null;
        schema.Extensions.Remove("x-enumNames");
        schema.Extensions.Remove("x-enum-varnames");
        schema.Nullable = nullable;
        schema.AllOf =
        [
            new OpenApiSchema
            {
                Reference = new OpenApiReference { Type = ReferenceType.Schema, Id = enumType.Name }
            }
        ];
    }

    private static ApiFieldAttribute? ResolveAttribute(System.Text.Json.Serialization.Metadata.JsonPropertyInfo jsonPropertyInfo)
    {
        var property =
            jsonPropertyInfo.AttributeProvider as PropertyInfo
            ?? jsonPropertyInfo.DeclaringType.GetProperty(
                jsonPropertyInfo.Name,
                BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase
            );

        var propertyAttribute = property?.GetCustomAttribute<ApiFieldAttribute>();
        if (propertyAttribute is not null)
        {
            return propertyAttribute;
        }

        // Support C# record primary constructor parameters annotated without the "property:" target.
        var targetName = property?.Name ?? jsonPropertyInfo.Name;
        foreach (var ctor in jsonPropertyInfo.DeclaringType.GetConstructors(BindingFlags.Public | BindingFlags.Instance))
        {
            foreach (var parameter in ctor.GetParameters())
            {
                if (!string.Equals(parameter.Name, targetName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var paramAttribute = parameter.GetCustomAttribute<ApiFieldAttribute>();
                if (paramAttribute is not null)
                {
                    return paramAttribute;
                }
            }
        }

        return null;
    }
}
