using System.Reflection;
using System.Text.Json.Serialization.Metadata;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi.Models;

namespace AydoganERP.WebAPI.OpenApi;

/// <summary>Applies XML documentation summaries to DTO types and properties in generated OpenAPI schemas.</summary>
public sealed class AydoganXmlDocSchemaTransformer(XmlDocumentationStore xmlDocs) : IOpenApiSchemaTransformer
{
    public Task TransformAsync(
        OpenApiSchema schema,
        OpenApiSchemaTransformerContext context,
        CancellationToken cancellationToken)
    {
        var type = context.JsonTypeInfo.Type;
        if (type.IsEnum || Nullable.GetUnderlyingType(type)?.IsEnum == true)
        {
            return Task.CompletedTask;
        }

        if (!string.IsNullOrWhiteSpace(schema.Description))
        {
            return Task.CompletedTask;
        }

        if (context.JsonPropertyInfo is not null)
        {
            var property = context.JsonPropertyInfo.AttributeProvider as PropertyInfo
                ?? context.JsonPropertyInfo.DeclaringType.GetProperty(
                    context.JsonPropertyInfo.Name,
                    BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);

            if (property is not null)
            {
                schema.Description = xmlDocs.GetPropertySummary(property);
            }

            return Task.CompletedTask;
        }

        if (context.JsonTypeInfo.Kind == JsonTypeInfoKind.Object)
        {
            schema.Description = xmlDocs.GetTypeSummary(type);
        }

        return Task.CompletedTask;
    }
}
