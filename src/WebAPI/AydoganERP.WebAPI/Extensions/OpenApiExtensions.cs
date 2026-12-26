using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using AydoganERP.WebAPI.OpenApi;
using BuildingBlocks.Infrastructure.Idempotency;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Scalar.AspNetCore;

namespace AydoganERP.WebAPI.Extensions;

public static class OpenApiExtensions
{
    public const string BearerSchemeId = "Bearer";

    public static IServiceCollection AddAydoganOpenApi(this IServiceCollection services)
    {
        services.AddSingleton<XmlDocumentationStore>();
        services.AddScoped<OpenApiEnumRegistry>();

        services.AddOpenApi("v1", options =>
        {
            options.CreateSchemaReferenceId = typeInfo =>
            {
                var type = typeInfo.Type;
                if (Nullable.GetUnderlyingType(type)?.IsEnum == true)
                {
                    return null;
                }

                if (type.IsEnum)
                {
                    return type.Name;
                }

                var defaultId = OpenApiOptions.CreateDefaultSchemaReferenceId(typeInfo);
                if (string.IsNullOrWhiteSpace(defaultId))
                {
                    return defaultId;
                }

                return SanitizeSchemaId(defaultId);
            };

            options.AddSchemaTransformer<AydoganEnumSchemaTransformer>();
            options.AddSchemaTransformer<AydoganXmlDocSchemaTransformer>();
            options.AddSchemaTransformer<AydoganApiFieldSchemaTransformer>();
            options.AddOperationTransformer<AydoganTagOperationTransformer>();
            options.AddOperationTransformer<AydoganSecurityOperationTransformer>();
            options.AddOperationTransformer<AydoganIdempotencyOperationTransformer>();
            options.AddOperationTransformer<AydoganStandardResponsesOperationTransformer>();
            options.AddDocumentTransformer<AydoganOpenApiDocumentTransformer>();
        });

        return services;
    }

    public static WebApplication MapAydoganOpenApi(this WebApplication app)
    {
        if (!app.Configuration.GetValue("OpenApi:Enabled", true))
        {
            return app;
        }

        app.MapOpenApi().AllowAnonymous();
        app.MapScalarApiReference("/docs", options =>
        {
            options.WithTitle("AydoganERP API");
            options.WithTheme(ScalarTheme.DeepSpace);
            options.WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient);
            options.WithDocumentDownloadType(DocumentDownloadType.Both);
            options.AddPreferredSecuritySchemes(BearerSchemeId);
        }).AllowAnonymous();

        app.MapGet("/", () => Results.Redirect("/docs/"))
            .AllowAnonymous()
            .ExcludeFromDescription();

        app.MapGet("/guide", () => Results.Content(ApiGuideHtmlProvider.GetHtml(), "text/html; charset=utf-8"))
            .AllowAnonymous()
            .ExcludeFromDescription();

        return app;
    }

    public static void ConfigureDocument(OpenApiDocument document)
    {
        document.Info = new OpenApiInfo
        {
            Title = "AydoganERP API",
            Version = "v1",
            Description =
                "AydoganERP çok kiracılı (multi-tenant) Modüler Monolit ERP API dokümantasyonu ve etkileşimli geliştirici kılavuzu.\n\n" +
                "> Hızlı 2 adımlı giriş & kiracı token değişimi arayüzü için [`/guide`](/guide) sayfasını kullanabilirsiniz.\n\n" +
                "---\n\n" +
                "### Kimlik Doğrulama (JWT Bearer)\n" +
                "Varsayılan güvenlik politikası (FallbackPolicy) gereği anonim olarak işaretlenmeyen tüm uç noktalar `Authorization: Bearer <token>` başlığı gerektirir.\n" +
                "1. `POST /api/identity/login` ile kullanıcı token'ı alınır.\n" +
                "2. `POST /api/identity/token` ile seçilen kiracı ve şirket için erişim token'ı üretilir.\n\n" +
                "### Kiracı ve Şirket Çözümleme (RLS)\n" +
                "`TenantResolutionMiddleware` yalnızca imzalı JWT içindeki `tenant_id` ve `company_id` taleplerini (claims) kullanır; istemci tarafından gönderilen kiracı başlıkları (headers) dikkate alınmaz.\n\n" +
                "### Idempotency-Key (Mükerrer İşlem Koruması)\n" +
                "`POST` ve `PATCH` isteklerinde her kullanıcı aksiyonu için tekil bir UUID (`crypto.randomUUID()`) üretilip `Idempotency-Key` başlığıyla gönderilmelidir. " +
                "Aynı anahtar ve aynı gövdeyle yapılan tekrarlarda işlem ikinci kez çalıştırılmaz, kayıtlı yanıt `Idempotency-Replayed: true` başlığıyla döner. " +
                "Aynı anahtar farklı gövdeyle gönderilirse `422 Unprocessable Entity`, eşzamanlı işlem sürüyorsa `409 Conflict` (`Retry-After: 1`) döner; `5xx` hatalarda kilit kaldırıldığı için aynı anahtarla güvenle yeniden denenebilir.\n\n" +
                "### Standart Hata Sözleşmesi (`ProblemDetails`)\n" +
                "Hata yanıtları RFC 7807 `application/problem+json` formatında döner:\n\n" +
                "| HTTP Kodu | Şema | Açıklama |\n" +
                "| --- | --- | --- |\n" +
                "| `400` | `ValidationProblemDetails` | İstek veya alan doğrulama hatası |\n" +
                "| `401` | `ProblemDetails` | Kimlik doğrulama gerekli veya token geçersiz |\n" +
                "| `403` | `ProblemDetails` | Yetki yetersiz veya kiracı lisansı kısıtlı |\n" +
                "| `404` | `ProblemDetails` | Kayıt bulunamadı |\n" +
                "| `409` | `ProblemDetails` | Tekil kayıt çakışması veya eşzamanlı işlem |\n" +
                "| `422` | `ProblemDetails` | İş kuralı, `Idempotency-Key` gövde uyuşmazlığı veya entegratör reddi |\n" +
                "| `500` | `ProblemDetails` | Beklenmeyen sunucu hatası |\n\n" +
                "### Enum Değerleri\n" +
                "Tüm enum alanları JSON üzerinde sayısal (`integer`: `0, 1, 2, ...`) olarak serileştirilir. " +
                "İsim-değer eşleşmeleri her enum şemasında `x-enumNames`, `x-enum-varnames` ve `description` alanlarında listelenir.\n\n" +
                "### Alan Meta Verileri (`x-*` Uzantıları)\n" +
                "`[ApiField]` ile işaretlenen DTO alanlarında OpenAPI şeması şu uzantıları yayınlar:\n" +
                "- `x-source-module`: Verinin asıl sahibi olan modül (ör. `Finance`).\n" +
                "- `x-freshness`: Veri gecikmeli bir okuma modelinden geliyorsa `eventual` değerini alır.\n" +
                "- `x-sortable`: `true` ise sunucu tarafında sıralama desteklenir (`x-sort-key` varsa kabul edilen anahtar adı belirtilir).\n" +
                "- `x-filterable`: `true` ise sunucu tarafında filtreleme desteklenir."
        };

        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, OpenApiSecurityScheme>();
        document.Components.SecuritySchemes[BearerSchemeId] = new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "JWT Bearer token. Örnek: \"Bearer {accessToken}\""
        };

        var bearerRequirement = CreateBearerRequirement();
        if (!document.SecurityRequirements.Any(req => req.Keys.Any(k => k.Reference?.Id == BearerSchemeId)))
        {
            document.SecurityRequirements.Add(bearerRequirement);
        }

        PopulateTagsAndTagGroups(document);
    }

    internal static void EnsureStandardSchemasAndSort(
        OpenApiDocument document,
        OpenApiEnumRegistry enumRegistry,
        XmlDocumentationStore xmlDocs)
    {
        document.Components ??= new OpenApiComponents();
        document.Components.Schemas ??= new Dictionary<string, OpenApiSchema>();

        ResolveInternalJsonPointerRefs(document);
        var pendingSchemaIds = CollectPendingSchemaIds(document);

        foreach (var (name, enumType) in enumRegistry.GetNullableOnlyEnums())
        {
            if (!pendingSchemaIds.Contains(name) && !document.Components.Schemas.ContainsKey(name))
            {
                document.Components.Schemas[name] = OpenApiEnumRegistry.BuildEnumSchema(enumType, xmlDocs);
            }
        }

        const string problemId = AydoganStandardResponsesOperationTransformer.ProblemDetailsSchemaId;
        if (!pendingSchemaIds.Contains(problemId) && !document.Components.Schemas.ContainsKey(problemId))
        {
            document.Components.Schemas[problemId] = CreateProblemDetailsSchema();
        }

        const string validationProblemId = AydoganStandardResponsesOperationTransformer.ValidationProblemDetailsSchemaId;
        if (!pendingSchemaIds.Contains(validationProblemId) && !document.Components.Schemas.ContainsKey(validationProblemId))
        {
            document.Components.Schemas[validationProblemId] = CreateValidationProblemDetailsSchema();
        }

        var sorted = document.Components.Schemas
            .OrderBy(kvp => kvp.Key, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(kvp => kvp.Key, kvp => kvp.Value, StringComparer.Ordinal);

        document.Components.Schemas = sorted;
    }

    private static void ResolveInternalJsonPointerRefs(OpenApiDocument document)
    {
        foreach (var rootSchema in EnumerateRootSchemas(document))
        {
            var visited = new HashSet<OpenApiSchema>(ReferenceEqualityComparer.Instance);
            ResolveRefsRecursive(rootSchema, rootSchema, visited);
        }
    }

    private static IEnumerable<OpenApiSchema> EnumerateRootSchemas(OpenApiDocument document)
    {
        if (document.Paths is not null)
        {
            foreach (var pathItem in document.Paths.Values)
            {
                foreach (var operation in pathItem.Operations.Values)
                {
                    if (operation.Parameters is not null)
                    {
                        foreach (var param in operation.Parameters)
                        {
                            if (param.Schema is not null)
                            {
                                yield return param.Schema;
                            }
                        }
                    }

                    if (operation.RequestBody?.Content is not null)
                    {
                        foreach (var media in operation.RequestBody.Content.Values)
                        {
                            if (media.Schema is not null)
                            {
                                yield return media.Schema;
                            }
                        }
                    }

                    if (operation.Responses is not null)
                    {
                        foreach (var response in operation.Responses.Values)
                        {
                            if (response.Content is null)
                            {
                                continue;
                            }

                            foreach (var media in response.Content.Values)
                            {
                                if (media.Schema is not null)
                                {
                                    yield return media.Schema;
                                }
                            }
                        }
                    }
                }
            }
        }

        if (document.Components?.Schemas is not null)
        {
            foreach (var schema in document.Components.Schemas.Values)
            {
                yield return schema;
            }
        }
    }

    private static void ResolveRefsRecursive(OpenApiSchema root, OpenApiSchema? schema, HashSet<OpenApiSchema> visited)
    {
        if (schema is null || !visited.Add(schema))
        {
            return;
        }

        if (schema.Reference is { Id: { } refId } && refId.StartsWith("#/", StringComparison.Ordinal))
        {
            var target = ResolveJsonPointer(root, refId);
            if (target is not null)
            {
                if (TryGetSchemaId(target, out var targetSchemaId))
                {
                    schema.Reference = new OpenApiReference { Type = ReferenceType.Schema, Id = targetSchemaId };
                }
                else if (target.Reference is { Id: { } targetRefId } && !targetRefId.StartsWith("#/", StringComparison.Ordinal))
                {
                    schema.Reference = new OpenApiReference { Type = target.Reference.Type, Id = targetRefId };
                }
                else
                {
                    InlineResolvedSchema(schema, target);
                }
            }
        }

        ResolveRefsRecursive(root, schema.Items, visited);
        ResolveRefsRecursive(root, schema.AdditionalProperties, visited);

        if (schema.Properties is not null)
        {
            foreach (var prop in schema.Properties.Values)
            {
                ResolveRefsRecursive(root, prop, visited);
            }
        }

        if (schema.AllOf is not null)
        {
            foreach (var part in schema.AllOf)
            {
                ResolveRefsRecursive(root, part, visited);
            }
        }

        if (schema.OneOf is not null)
        {
            foreach (var part in schema.OneOf)
            {
                ResolveRefsRecursive(root, part, visited);
            }
        }

        if (schema.AnyOf is not null)
        {
            foreach (var part in schema.AnyOf)
            {
                ResolveRefsRecursive(root, part, visited);
            }
        }
    }

    private static OpenApiSchema? ResolveJsonPointer(OpenApiSchema root, string pointer)
    {
        var segments = pointer[2..].Split('/');
        var current = root;
        for (var i = 0; i < segments.Length; i++)
        {
            var segment = segments[i].Replace("~1", "/", StringComparison.Ordinal).Replace("~0", "~", StringComparison.Ordinal);
            switch (segment)
            {
                case "properties" when i + 1 < segments.Length:
                    var propName = segments[++i].Replace("~1", "/", StringComparison.Ordinal).Replace("~0", "~", StringComparison.Ordinal);
                    if (current.Properties is null || !current.Properties.TryGetValue(propName, out current!))
                    {
                        return null;
                    }
                    break;
                case "items":
                    if (current.Items is null)
                    {
                        return null;
                    }
                    current = current.Items;
                    break;
                case "additionalProperties":
                    if (current.AdditionalProperties is null)
                    {
                        return null;
                    }
                    current = current.AdditionalProperties;
                    break;
                case "allOf" when i + 1 < segments.Length && int.TryParse(segments[++i], out var allOfIdx):
                    if (current.AllOf is null || allOfIdx < 0 || allOfIdx >= current.AllOf.Count)
                    {
                        return null;
                    }
                    current = current.AllOf[allOfIdx];
                    break;
                case "oneOf" when i + 1 < segments.Length && int.TryParse(segments[++i], out var oneOfIdx):
                    if (current.OneOf is null || oneOfIdx < 0 || oneOfIdx >= current.OneOf.Count)
                    {
                        return null;
                    }
                    current = current.OneOf[oneOfIdx];
                    break;
                case "anyOf" when i + 1 < segments.Length && int.TryParse(segments[++i], out var anyOfIdx):
                    if (current.AnyOf is null || anyOfIdx < 0 || anyOfIdx >= current.AnyOf.Count)
                    {
                        return null;
                    }
                    current = current.AnyOf[anyOfIdx];
                    break;
                default:
                    return null;
            }
        }

        return current;
    }

    private static void InlineResolvedSchema(OpenApiSchema destination, OpenApiSchema source)
    {
        destination.Reference = null;
        destination.Type = source.Type;
        destination.Format = source.Format;
        destination.Nullable = source.Nullable;
        destination.Description ??= source.Description;
        destination.AdditionalPropertiesAllowed = source.AdditionalPropertiesAllowed;
        destination.Items = source.Items is null ? null : CloneAsRefIfIdentified(source.Items);
        destination.AdditionalProperties = source.AdditionalProperties is null ? null : CloneAsRefIfIdentified(source.AdditionalProperties);

        if (source.Properties is not null && source.Properties.Count > 0)
        {
            destination.Properties = source.Properties.ToDictionary(
                kvp => kvp.Key,
                kvp => CloneAsRefIfIdentified(kvp.Value),
                StringComparer.Ordinal);
        }
    }

    private static OpenApiSchema CloneAsRefIfIdentified(OpenApiSchema source)
    {
        if (TryGetSchemaId(source, out var schemaId))
        {
            return new OpenApiSchema
            {
                Reference = new OpenApiReference { Type = ReferenceType.Schema, Id = schemaId }
            };
        }

        if (source.Reference is { Id: { } refId } && !refId.StartsWith("#/", StringComparison.Ordinal))
        {
            return new OpenApiSchema
            {
                Reference = new OpenApiReference { Type = source.Reference.Type, Id = refId }
            };
        }

        var clone = new OpenApiSchema
        {
            Type = source.Type,
            Format = source.Format,
            Nullable = source.Nullable,
            Description = source.Description,
            AdditionalPropertiesAllowed = source.AdditionalPropertiesAllowed,
            Items = source.Items is null ? null : CloneAsRefIfIdentified(source.Items),
            AdditionalProperties = source.AdditionalProperties is null ? null : CloneAsRefIfIdentified(source.AdditionalProperties)
        };

        if (source.Properties is not null && source.Properties.Count > 0)
        {
            clone.Properties = source.Properties.ToDictionary(
                kvp => kvp.Key,
                kvp => CloneAsRefIfIdentified(kvp.Value),
                StringComparer.Ordinal);
        }

        return clone;
    }

    private static bool TryGetSchemaId(OpenApiSchema schema, out string schemaId)
    {
        if (schema.Annotations is not null
            && schema.Annotations.TryGetValue("x-schema-id", out var annotationId)
            && annotationId is string id
            && !string.IsNullOrWhiteSpace(id))
        {
            schemaId = id;
            return true;
        }

        if (schema.Extensions is not null
            && schema.Extensions.TryGetValue("x-schema-id", out var extId)
            && extId is OpenApiString extStr
            && !string.IsNullOrWhiteSpace(extStr.Value))
        {
            schemaId = extStr.Value;
            return true;
        }

        schemaId = string.Empty;
        return false;
    }

    private static HashSet<string> CollectPendingSchemaIds(OpenApiDocument document)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var visited = new HashSet<OpenApiSchema>(ReferenceEqualityComparer.Instance);

        foreach (var rootSchema in EnumerateRootSchemas(document))
        {
            VisitSchema(rootSchema, ids, visited);
        }

        return ids;
    }

    private static void VisitSchema(OpenApiSchema? schema, HashSet<string> ids, HashSet<OpenApiSchema> visited)
    {
        if (schema is null || !visited.Add(schema))
        {
            return;
        }

        if (TryGetSchemaId(schema, out var id))
        {
            ids.Add(id);
        }

        VisitSchema(schema.Items, ids, visited);
        VisitSchema(schema.AdditionalProperties, ids, visited);

        if (schema.Properties is not null)
        {
            foreach (var prop in schema.Properties.Values)
            {
                VisitSchema(prop, ids, visited);
            }
        }

        if (schema.AllOf is not null)
        {
            foreach (var part in schema.AllOf)
            {
                VisitSchema(part, ids, visited);
            }
        }

        if (schema.OneOf is not null)
        {
            foreach (var part in schema.OneOf)
            {
                VisitSchema(part, ids, visited);
            }
        }

        if (schema.AnyOf is not null)
        {
            foreach (var part in schema.AnyOf)
            {
                VisitSchema(part, ids, visited);
            }
        }
    }

    private static OpenApiSchema CreateProblemDetailsSchema() => new()
    {
        Type = "object",
        Description = "RFC 7807 standart hata yanıtı.",
        Properties = new Dictionary<string, OpenApiSchema>
        {
            ["type"] = new() { Type = "string", Nullable = true, Description = "Hata türünü tanımlayan URI referansı." },
            ["title"] = new() { Type = "string", Nullable = true, Description = "Kısa, kullanıcı dostu hata başlığı." },
            ["status"] = new() { Type = "integer", Format = "int32", Nullable = true, Description = "HTTP durum kodu." },
            ["detail"] = new() { Type = "string", Nullable = true, Description = "Hataya ilişkin ayrıntılı açıklama." },
            ["instance"] = new() { Type = "string", Nullable = true, Description = "Hatanın oluştuğu istek kaynağı." }
        },
        AdditionalPropertiesAllowed = true
    };

    private static OpenApiSchema CreateValidationProblemDetailsSchema()
    {
        var schema = CreateProblemDetailsSchema();
        schema.Description = "RFC 7807 doğrulama hata yanıtı.";
        schema.Properties["errors"] = new OpenApiSchema
        {
            Type = "object",
            Description = "Alan adına göre gruplanmış doğrulama hata mesajları.",
            AdditionalPropertiesAllowed = true,
            AdditionalProperties = new OpenApiSchema
            {
                Type = "array",
                Items = new OpenApiSchema { Type = "string" }
            }
        };
        return schema;
    }

    private static string SanitizeSchemaId(string value)
    {
        var sanitized = value
            .Replace("<", "Of")
            .Replace(">", string.Empty)
            .Replace("`", string.Empty)
            .Replace(",", "And")
            .Replace(" ", string.Empty);

        return sanitized;
    }

    private static void PopulateTagsAndTagGroups(OpenApiDocument document)
    {
        if (document.Paths is null || document.Paths.Count == 0)
        {
            return;
        }

        var distinctTags = document.Paths.Values
            .SelectMany(p => p.Operations.Values)
            .SelectMany(op => op.Tags)
            .Select(t => t.Name)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (distinctTags.Count == 0)
        {
            return;
        }

        var orderedGroups = distinctTags
            .GroupBy(tag =>
            {
                var parts = tag.Split(" - ", 2, StringSplitOptions.None);
                return parts[0].Trim();
            }, StringComparer.OrdinalIgnoreCase)
            .OrderBy(g => g.Key.Equals("System", StringComparison.OrdinalIgnoreCase) ? 1 : 0)
            .ThenBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
            .Select(g => new
            {
                Name = g.Key,
                Tags = g.OrderBy(t => t, StringComparer.OrdinalIgnoreCase).ToList()
            })
            .ToList();

        document.Tags = orderedGroups
            .SelectMany(g => g.Tags)
            .Select(t => new OpenApiTag { Name = t })
            .ToList();

        var tagGroupsArray = new OpenApiArray();
        foreach (var group in orderedGroups)
        {
            var tagsArray = new OpenApiArray();
            foreach (var tag in group.Tags)
            {
                tagsArray.Add(new OpenApiString(tag));
            }

            tagGroupsArray.Add(new OpenApiObject
            {
                ["name"] = new OpenApiString(group.Name),
                ["tags"] = tagsArray
            });
        }

        document.Extensions["x-tagGroups"] = tagGroupsArray;
    }

    internal static OpenApiSecurityRequirement CreateBearerRequirement() => new()
    {
        [new OpenApiSecurityScheme
        {
            Reference = new OpenApiReference
            {
                Type = ReferenceType.SecurityScheme,
                Id = BearerSchemeId
            }
        }] = []
    };
}

internal sealed class AydoganOpenApiDocumentTransformer(
    OpenApiEnumRegistry enumRegistry,
    XmlDocumentationStore xmlDocs) : IOpenApiDocumentTransformer
{
    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        OpenApiExtensions.ConfigureDocument(document);
        OpenApiExtensions.EnsureStandardSchemasAndSort(document, enumRegistry, xmlDocs);
        return Task.CompletedTask;
    }
}

internal sealed class AydoganTagOperationTransformer : IOpenApiOperationTransformer
{
    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        var hasExplicitTags = context.Description.ActionDescriptor.EndpointMetadata
            .OfType<ITagsMetadata>()
            .Any(m => m.Tags.Count > 0);

        if (hasExplicitTags)
        {
            return Task.CompletedTask;
        }

        var derivedTag = DeriveFallbackTag(context);
        operation.Tags = [new OpenApiTag { Name = derivedTag }];
        return Task.CompletedTask;
    }

    private static string DeriveFallbackTag(OpenApiOperationTransformerContext context)
    {
        var methodInfo = context.Description.ActionDescriptor.EndpointMetadata
            .OfType<MethodInfo>()
            .FirstOrDefault();

        var assemblyName = methodInfo?.DeclaringType?.Assembly.GetName().Name;
        if (!string.IsNullOrWhiteSpace(assemblyName)
            && assemblyName.EndsWith(".Endpoints", StringComparison.Ordinal))
        {
            var module = assemblyName[..^".Endpoints".Length];
            var type = methodInfo!.DeclaringType;
            while (type?.DeclaringType is not null)
            {
                type = type.DeclaringType;
            }

            var typeName = type?.Name ?? module;
            if (typeName.EndsWith("Endpoints", StringComparison.Ordinal))
            {
                typeName = typeName[..^"Endpoints".Length];
            }
            else if (typeName.EndsWith("Module", StringComparison.Ordinal))
            {
                typeName = typeName[..^"Module".Length];
            }

            var resource = SplitPascalCase(typeName);
            return string.IsNullOrWhiteSpace(resource) ? module : $"{module} - {resource}";
        }

        var relativePath = context.Description.RelativePath ?? string.Empty;
        var segments = relativePath.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var startIndex = segments.Length > 0 && segments[0].Equals("api", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
        if (startIndex < segments.Length)
        {
            var segment = segments[startIndex].Replace('-', ' ').Replace('_', ' ');
            var title = CultureInfo.InvariantCulture.TextInfo.ToTitleCase(segment.ToLowerInvariant());
            return $"General - {title}";
        }

        return "General";
    }

    private static string SplitPascalCase(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var spaced = Regex.Replace(value, "([a-z0-9])([A-Z])", "$1 $2");
        spaced = Regex.Replace(spaced, "([A-Z]+)([A-Z][a-z])", "$1 $2");
        return spaced.Trim();
    }
}

internal sealed class AydoganSecurityOperationTransformer : IOpenApiOperationTransformer
{
    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        var metadata = context.Description.ActionDescriptor.EndpointMetadata;
        var isAnonymous = metadata.OfType<IAllowAnonymous>().Any();

        if (isAnonymous)
        {
            operation.Security = [];
            operation.Extensions["x-anonymous"] = new OpenApiBoolean(true);
            return Task.CompletedTask;
        }

        operation.Security ??= [];
        if (!operation.Security.Any(req => req.Keys.Any(k => k.Reference?.Id == OpenApiExtensions.BearerSchemeId)))
        {
            operation.Security.Add(OpenApiExtensions.CreateBearerRequirement());
        }

        return Task.CompletedTask;
    }
}

internal sealed class AydoganIdempotencyOperationTransformer : IOpenApiOperationTransformer
{
    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        var method = context.Description.HttpMethod;
        if (!string.Equals(method, HttpMethods.Post, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(method, HttpMethods.Patch, StringComparison.OrdinalIgnoreCase))
        {
            return Task.CompletedTask;
        }

        var metadata = context.Description.ActionDescriptor.EndpointMetadata
            .OfType<IIdempotencyMetadata>()
            .LastOrDefault();

        if (metadata?.Disabled == true)
        {
            return Task.CompletedTask;
        }

        operation.Parameters ??= [];
        if (operation.Parameters.Any(p =>
            p.In == ParameterLocation.Header
            && string.Equals(p.Name, IdempotencyHeaders.Key, StringComparison.OrdinalIgnoreCase)))
        {
            return Task.CompletedTask;
        }

        operation.Parameters.Add(new OpenApiParameter
        {
            Name = IdempotencyHeaders.Key,
            In = ParameterLocation.Header,
            Required = metadata?.Required ?? false,
            Description = "Mükerrer işlem koruması için tekil anahtar (önerilen: UUID v4). Örnek: `550e8400-e29b-41d4-a716-446655440000`",
            Schema = new OpenApiSchema
            {
                Type = "string",
                MaxLength = 128,
                Pattern = "^[A-Za-z0-9\\-_.:]{1,128}$"
            }
        });

        return Task.CompletedTask;
    }
}
