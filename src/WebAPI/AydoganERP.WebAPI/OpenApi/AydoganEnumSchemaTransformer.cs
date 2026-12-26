using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi.Models;

namespace AydoganERP.WebAPI.OpenApi;

/// <summary>Enriches numeric enum schemas with enum values, names, and XML docs while referencing nullable enums cleanly.</summary>
public sealed class AydoganEnumSchemaTransformer(OpenApiEnumRegistry enumRegistry, XmlDocumentationStore xmlDocs)
    : IOpenApiSchemaTransformer
{
    public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        var type = context.JsonTypeInfo.Type;

        if (type.IsEnum)
        {
            if (schema.Default is not null)
            {
                // Keep the shared enum component schema untouched when a property/parameter specifies a default value.
                var existingDefault = schema.Default;
                var existingDescription = schema.Description;
                schema.Annotations?.Remove("x-schema-id");
                enumRegistry.RegisterNullable(type);

                schema.Type = null;
                schema.Format = null;
                schema.Enum?.Clear();
                schema.Properties?.Clear();
                schema.Extensions.Remove("x-enumNames");
                schema.Extensions.Remove("x-enum-varnames");
                schema.Default = existingDefault;
                schema.Description = existingDescription;
                schema.AllOf =
                [
                    new OpenApiSchema
                    {
                        Reference = new OpenApiReference { Type = ReferenceType.Schema, Id = type.Name }
                    }
                ];
                return Task.CompletedTask;
            }

            enumRegistry.RegisterNonNullable(type);
            var built = OpenApiEnumRegistry.BuildEnumSchema(type, xmlDocs);
            schema.Type = built.Type;
            schema.Format = built.Format;
            schema.Enum = built.Enum;
            schema.Description = built.Description;
            schema.Extensions["x-enumNames"] = built.Extensions["x-enumNames"];
            schema.Extensions["x-enum-varnames"] = built.Extensions["x-enum-varnames"];
            return Task.CompletedTask;
        }

        if (Nullable.GetUnderlyingType(type) is { IsEnum: true } underlyingEnum)
        {
            enumRegistry.RegisterNullable(underlyingEnum);
            var existingDescription = schema.Description;

            schema.Type = null;
            schema.Format = null;
            schema.Enum?.Clear();
            schema.Properties?.Clear();
            schema.Nullable = true;
            schema.AllOf =
            [
                new OpenApiSchema
                {
                    Reference = new OpenApiReference { Type = ReferenceType.Schema, Id = underlyingEnum.Name }
                }
            ];

            if (!string.IsNullOrWhiteSpace(existingDescription))
            {
                schema.Description = existingDescription;
            }
        }

        return Task.CompletedTask;
    }
}
