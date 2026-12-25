using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi.Models;

namespace AydoganERP.WebAPI.OpenApi;

/// <summary>Documents standard RFC 7807 ProblemDetails error responses across OpenAPI operations.</summary>
public sealed class AydoganStandardResponsesOperationTransformer : IOpenApiOperationTransformer
{
    public const string ProblemDetailsSchemaId = "ProblemDetails";
    public const string ValidationProblemDetailsSchemaId = "ValidationProblemDetails";

    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        operation.Responses ??= new OpenApiResponses();

        var httpMethod = context.Description.HttpMethod ?? string.Empty;
        var relativePath = context.Description.RelativePath ?? string.Empty;
        var isAnonymous = context.Description.ActionDescriptor.EndpointMetadata.OfType<IAllowAnonymous>().Any();

        var hasNonHeaderParams = operation.Parameters?.Any(p => p.In != ParameterLocation.Header) == true;
        if (operation.RequestBody is not null || hasNonHeaderParams)
        {
            TryAddProblemResponse(operation.Responses, "400", "Doğrulama veya istek hatası", ValidationProblemDetailsSchemaId);
        }

        if (!isAnonymous)
        {
            TryAddProblemResponse(operation.Responses, "401", "Kimlik doğrulama gerekli", ProblemDetailsSchemaId);
            TryAddProblemResponse(operation.Responses, "403", "Erişim yetkisi yok veya lisans kısıtı", ProblemDetailsSchemaId);
        }

        if (relativePath.Contains('{', StringComparison.Ordinal))
        {
            TryAddProblemResponse(operation.Responses, "404", "Kayıt bulunamadı", ProblemDetailsSchemaId);
        }

        if (httpMethod.Equals(HttpMethods.Post, StringComparison.OrdinalIgnoreCase)
            || httpMethod.Equals(HttpMethods.Put, StringComparison.OrdinalIgnoreCase)
            || httpMethod.Equals(HttpMethods.Patch, StringComparison.OrdinalIgnoreCase))
        {
            TryAddProblemResponse(operation.Responses, "409", "Çakışma veya eşzamanlı işlem hatası", ProblemDetailsSchemaId);
            TryAddProblemResponse(operation.Responses, "422", "İş kuralı, Idempotency-Key veya entegratör reddi", ProblemDetailsSchemaId);
        }

        TryAddProblemResponse(operation.Responses, "500", "Beklenmeyen sunucu hatası", ProblemDetailsSchemaId);

        return Task.CompletedTask;
    }

    private static void TryAddProblemResponse(
        OpenApiResponses responses,
        string statusCode,
        string description,
        string schemaId)
    {
        if (responses.ContainsKey(statusCode))
        {
            return;
        }

        responses[statusCode] = new OpenApiResponse
        {
            Description = description,
            Content = new Dictionary<string, OpenApiMediaType>
            {
                ["application/problem+json"] = new()
                {
                    Schema = new OpenApiSchema
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.Schema,
                            Id = schemaId
                        }
                    }
                }
            }
        };
    }
}
