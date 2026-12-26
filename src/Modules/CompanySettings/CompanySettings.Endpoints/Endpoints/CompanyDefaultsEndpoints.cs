using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using CompanySettings.Application.Features.Defaults.Commands.SaveCompanyDefaults;
using CompanySettings.Application.Features.Defaults.Queries.GetCompanyDefaults;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace CompanySettings.Endpoints.Endpoints;

/// <summary>The defaults of the company in the caller's token.</summary>
public class CompanyDefaultsEndpoints : ICarterModule
{
    private static readonly string[] Readers =
    [
        "company.read",
        "finance.read",
        "finance.create",
        "finance.update",
        "product.create",
        "product.update",
    ];

    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var defaults = app.MapGroup("/api/company-settings/defaults").WithTags("CompanySettings - Defaults");

        defaults
            .MapGet("/", async (ISender sender, CancellationToken ct) =>
                TypedResults.Ok(await sender.Send(new GetCompanyDefaultsQuery(), ct)))
            .RequireAnyPermission(Readers)
            .WithSummary("Şirket varsayılan ayarlarını getir")
            .WithDescription("JWT içindeki aktif şirketin varsayılan para birimi, KDV ve belge tercihlerini döndürür. Fatura ve ürün oluşturma ekranlarında ön değerleri doldurmak için kullanılır.");

        defaults
            .MapPut("/", async (SaveCompanyDefaultsCommand command, ISender sender, CancellationToken ct) =>
                TypedResults.Ok(await sender.Send(command, ct)))
            .RequirePermission("company.update")
            .WithSummary("Şirket varsayılan ayarlarını kaydet")
            .WithDescription("Aktif şirketin varsayılan para birimi, KDV, belge ve işlem tercihlerini oluşturur veya günceller.");
    }
}
