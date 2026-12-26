using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using SystemReference.Application.Features.Banks.Queries.ListBanks;
using SystemReference.Application.Features.Currencies.Queries.ListCurrencies;
using SystemReference.Application.Features.ExchangeRates.Commands.SyncTcmbRates;
using SystemReference.Application.Features.ExchangeRates.Dtos;
using SystemReference.Application.Features.ExchangeRates.Queries.GetExchangeRate;
using SystemReference.Application.Features.ExchangeRates.Queries.ListExchangeRates;
using SystemReference.Domain.Entities;
using SystemReference.Application.Features.GibCodes.Queries.ListUnitCodes;
using SystemReference.Application.Features.GibCodes.Queries.ListVatExemptionCodes;
using SystemReference.Application.Features.GibCodes.Queries.ListWithholdingCodes;
using SystemReference.Application.Features.Places.Queries.ListCities;
using SystemReference.Application.Features.Places.Queries.ListDistrictsByCity;
using SystemReference.Application.Features.TaxOffices.Queries.SearchTaxOffices;
using SystemReference.Domain.Enums;

namespace SystemReference.Endpoints.Endpoints;

public class SystemReferenceEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/system-reference").WithTags("SystemReference - Reference Data");

        group.MapGet("/cities", async (ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListCitiesQuery(), ct)))
            .WithSummary("İlleri listele")
            .WithDescription("Adres ve vergi dairesi seçimlerinde kullanılan Türkiye il referans listesini döndürür.");

        group.MapGet("/cities/{cityId:guid}/districts", async (Guid cityId, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListDistrictsByCityQuery(cityId), ct)))
            .WithSummary("İle göre ilçeleri listele")
            .WithDescription("Belirtilen il kimliğine (`cityId`) bağlı ilçe referans kayıtlarını döndürür.");

        group.MapGet("/unit-codes", async (ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListUnitCodesQuery(), ct)))
            .WithSummary("GİB ölçü birim kodlarını listele")
            .WithDescription("Ürün, fatura ve e-belge satırlarında kullanılan standart UN/ECE (GİB) ölçü birim kodlarını döndürür.");

        group.MapGet("/currencies", async (ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListCurrenciesQuery(), ct)))
            .WithSummary("Para birimlerini listele")
            .WithDescription("Belgelerde ve finansal hesaplarda desteklenen ISO para birimi tanımlarını döndürür.");

        group.MapGet("/exchange-rates", async (DateOnly? date, string? currency, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListExchangeRatesQuery(date, currency), ct)))
            .WithSummary("Döviz kurlarını listele")
            .WithDescription("Sistemde kayıtlı TCMB döviz kurlarını döndürür. İsteğe bağlı olarak tarih (`date`) ve para birimi kodu (`currency`) ile filtrelenebilir.");

        group.MapGet("/exchange-rates/{currency}", async Task<Results<Ok<ExchangeRateDto>, NotFound>> (string currency, DateOnly? asOf, ISender sender, CancellationToken ct) =>
        {
            var rate = await sender.Send(new GetExchangeRateQuery(currency, asOf), ct);
            return rate is null ? TypedResults.NotFound() : TypedResults.Ok(rate);
        })
        .WithSummary("Belirli döviz kurunu getir")
        .WithDescription("Verilen para biriminin (`currency`) belirtilen tarihteki (`asOf`, yoksa en güncel) TCMB kurunu döndürür. Kayıt yoksa `404 Not Found` döner.");

        group.MapPost("/exchange-rates/sync", async (ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new SyncTcmbRatesCommand(), ct)))
            .RequireSuperAdmin()
            .WithSummary("TCMB döviz kurlarını senkronize et")
            .WithDescription("TCMB XML servisinden güncel döviz kurlarını hemen çekerek veritabanına kaydeder. Arka plan görevini beklemeden manuel güncelleme sağlar; yalnızca SuperAdmin erişebilir.");

        group.MapGet("/banks", async (BankKind? kind, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListBanksQuery(kind), ct)))
            .WithSummary("Banka referans listesini getir")
            .WithDescription("Banka hesabı ve çek/senet tanımlarında kullanılan banka referans listesini döndürür. İsteğe bağlı olarak banka türüne (`kind`) göre filtrelenebilir.");

        group.MapGet("/vat-exemption-codes", async (string? kind, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListVatExemptionCodesQuery(kind), ct)))
            .WithSummary("KDV istisna kodlarını listele")
            .WithDescription("E-Fatura ve e-Arşiv satırlarında kullanılan GİB KDV istisna/muafiyet kodlarını döndürür. İsteğe bağlı olarak türe (`kind`) göre filtrelenebilir.");

        group.MapGet("/withholding-codes", async (ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListWithholdingCodesQuery(), ct)))
            .WithSummary("Tevkifat kodlarını listele")
            .WithDescription("Tevkifatlı faturalarda kullanılan GİB KDV tevkifat kodlarını ve oranlarını döndürür.");

        group.MapGet("/tax-offices", async (string? q, string? cityPlateCode, Guid? cityId, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new SearchTaxOfficesQuery(q, cityPlateCode, cityId), ct)))
            .WithSummary("Vergi dairelerinde ara")
            .WithDescription("Türkiye vergi daireleri referans listesinde arama yapar. Ada/koda göre (`q`), plaka koduna (`cityPlateCode`) veya il kimliğine (`cityId`) göre filtrelenebilir.");
    }
}
