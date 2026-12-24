using AydoganERP.WebAPI.OpenApi;
using Microsoft.AspNetCore.Authorization;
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
            options.AddOperationTransformer<AydoganSecurityOperationTransformer>();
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
                "**Kiracı ve Şirket Çözümleme:** `TenantResolutionMiddleware` yalnızca imzalı JWT içindeki `tenant_id` ve `company_id` taleplerini (claims) kullanır; istemci tarafından gönderilen kiracı başlıkları (headers) dikkate alınmaz."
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
