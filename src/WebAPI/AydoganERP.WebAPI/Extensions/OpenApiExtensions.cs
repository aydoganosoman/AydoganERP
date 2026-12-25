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

namespace AydoganERP.WebAPI.Extensions;

public static class OpenApiExtensions
{
    public const string BearerSchemeId = "Bearer";

    public static IServiceCollection AddAydoganOpenApi(this IServiceCollection services)
    {
        services.AddOpenApi("v1", options =>
        {
            options.AddDocumentTransformer<AydoganOpenApiDocumentTransformer>();
            options.AddOperationTransformer<AydoganTagOperationTransformer>();
            options.AddOperationTransformer<AydoganSecurityOperationTransformer>();
            options.AddOperationTransformer<AydoganIdempotencyOperationTransformer>();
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
        app.MapGet("/", () => Results.Content(ApiGuideHtmlProvider.GetHtml(), "text/html; charset=utf-8"))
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
                "**Kimlik Doğrulama (JWT Bearer):** Varsayılan güvenlik politikası (FallbackPolicy) gereği anonim olarak işaretlenmeyen tüm uç noktalar `Authorization: Bearer <token>` başlığı gerektirir. " +
                "Önce `POST /api/identity/login` ile kullanıcı token'ı alınır; ardından `POST /api/identity/token` ile seçilen kiracı ve şirket için erişim token'ı üretilir.\n\n" +
                "**Kiracı ve Şirket Çözümleme:** `TenantResolutionMiddleware` yalnızca imzalı JWT içindeki `tenant_id` ve `company_id` taleplerini (claims) kullanır; istemci tarafından gönderilen kiracı başlıkları (headers) dikkate alınmaz.\n\n" +
                "**Idempotency-Key (Mükerrer İşlem Koruması):** `POST` ve `PATCH` isteklerinde her kullanıcı aksiyonu için tekil bir UUID (`crypto.randomUUID()`) üretilip `Idempotency-Key` başlığıyla gönderilmelidir. " +
                "Aynı anahtar ve aynı gövdeyle yapılan tekrarlarda işlem ikinci kez çalıştırılmaz, kayıtlı yanıt `Idempotency-Replayed: true` başlığıyla döner. " +
                "Aynı anahtar farklı gövdeyle gönderilirse `422 Unprocessable Entity`, eşzamanlı işlem sürüyorsa `409 Conflict` (`Retry-After: 1`) döner; `5xx` hatalarda kilit kaldırıldığı için aynı anahtarla güvenle yeniden denenebilir."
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

internal sealed class AydoganOpenApiDocumentTransformer : IOpenApiDocumentTransformer
{
    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        OpenApiExtensions.ConfigureDocument(document);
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
