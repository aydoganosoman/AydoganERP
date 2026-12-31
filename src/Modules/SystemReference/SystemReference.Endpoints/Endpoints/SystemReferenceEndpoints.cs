using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using SystemReference.Application.Features.Banks.Queries.ListBanks;
using SystemReference.Application.Features.Countries.Queries.ListCountries;
using SystemReference.Application.Features.Countries.Queries.ResolveGs1Country;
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
using SystemReference.Application.Features.TaxOffices.Commands.CreateTaxOffice;
using SystemReference.Application.Features.TaxOffices.Commands.SyncTaxOffices;
using SystemReference.Application.Features.TaxOffices.Commands.UpdateTaxOffice;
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
            .AddEndpointFilter(CacheFor(1800))
            .WithSummary("İlleri listele")
            .WithDescription("Adres ve vergi dairesi seçimlerinde kullanılan Türkiye il referans listesini döndürür.");

        group.MapGet("/cities/{cityId:guid}/districts", async (Guid cityId, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListDistrictsByCityQuery(cityId), ct)))
            .AddEndpointFilter(CacheFor(1800))
            .WithSummary("İle göre ilçeleri listele")
            .WithDescription("Belirtilen il kimliğine (`cityId`) bağlı ilçe referans kayıtlarını döndürür.");

        group.MapGet("/unit-codes", async (ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListUnitCodesQuery(), ct)))
            .AddEndpointFilter(CacheFor(1800))
            .WithSummary("GİB ölçü birim kodlarını listele")
            .WithDescription("Ürün, fatura ve e-belge satırlarında kullanılan standart UN/ECE (GİB) ölçü birim kodlarını döndürür.");

        group.MapGet("/currencies", async (ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListCurrenciesQuery(), ct)))
            .AddEndpointFilter(CacheFor(1800))
            .WithSummary("Para birimlerini listele")
            .WithDescription("Belgelerde ve finansal hesaplarda desteklenen ISO para birimi tanımlarını döndürür.");

        group.MapGet("/countries", async (string? q, bool? isActive, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListCountriesQuery(q, isActive), ct)))
            .AddEndpointFilter(CacheFor(1800))
            .WithSummary("Ülkeleri listele")
            .WithDescription("ISO 3166-1 ülke referans listesini döndürür. İsteğe bağlı olarak kod/ad araması (`q`) ve aktiflik (`isActive`) ile filtrelenebilir.");

        group.MapGet("/gs1/resolve", async (string? barcode, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ResolveGs1CountryQuery(barcode), ct)))
            .WithSummary("Barkoddan GS1 ülke bilgisi çöz")
            .WithDescription("EAN-8, UPC-A, EAN-13 veya GTIN-14 barkodunun 3 haneli GS1 önekini ülke referans tablosuyla eşleştirerek menşe ülke bilgisini döndürür.");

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
            .AddEndpointFilter(CacheFor(1800))
            .WithSummary("Banka referans listesini getir")
            .WithDescription("Banka hesabı ve çek/senet tanımlarında kullanılan banka referans listesini döndürür. İsteğe bağlı olarak banka türüne (`kind`) göre filtrelenebilir.");

        group.MapGet("/vat-exemption-codes", async (string? kind, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListVatExemptionCodesQuery(kind), ct)))
            .AddEndpointFilter(CacheFor(1800))
            .WithSummary("KDV istisna kodlarını listele")
            .WithDescription("E-Fatura ve e-Arşiv satırlarında kullanılan GİB KDV istisna/muafiyet kodlarını döndürür. İsteğe bağlı olarak türe (`kind`) göre filtrelenebilir.");

        group.MapGet("/withholding-codes", async (ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListWithholdingCodesQuery(), ct)))
            .AddEndpointFilter(CacheFor(1800))
            .WithSummary("Tevkifat kodlarını listele")
            .WithDescription("Tevkifatlı faturalarda kullanılan GİB KDV tevkifat kodlarını ve oranlarını döndürür.");

        group.MapGet("/tax-offices", async (string? q, string? cityPlateCode, Guid? cityId, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new SearchTaxOfficesQuery(q, cityPlateCode, cityId), ct)))
            .AddEndpointFilter(CacheFor(300))
            .WithSummary("Vergi dairelerinde ara")
            .WithDescription("Türkiye vergi daireleri referans listesinde arama yapar. Ada/koda göre (`q`), plaka koduna (`cityPlateCode`) veya il kimliğine (`cityId`) göre filtrelenebilir.");

        group.MapPost("/tax-offices", async (CreateTaxOfficeCommand command, ISender sender, CancellationToken ct) =>
        {
            var office = await sender.Send(command, ct);
            return TypedResults.Created($"/api/system-reference/tax-offices/{office.Code}", office);
        })
            .RequireSuperAdmin()
            .WithSummary("Yeni vergi dairesi ekle")
            .WithDescription("Sistem referans vergi daireleri kataloğuna 6 haneli GİB koduyla yeni bir vergi dairesi ekler. Yalnızca SuperAdmin erişebilir.");

        group.MapPut("/tax-offices/{code}", async (string code, UpdateTaxOfficeRequest body, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new UpdateTaxOfficeCommand(code, body.Name, body.CityPlateCode, body.CityName), ct)))
            .RequireSuperAdmin()
            .WithSummary("Vergi dairesi bilgisini güncelle")
            .WithDescription("Belirtilen 6 haneli koda sahip vergi dairesinin ad, il plaka kodu ve il adı bilgilerini günceller. Yalnızca SuperAdmin erişebilir.");

        group.MapPost("/tax-offices/sync", async (SyncTaxOfficesCommand command, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command, ct)))
            .RequireSuperAdmin()
            .WithSummary("Vergi daireleri listesini toplu senkronize et")
            .WithDescription("Güncel GİB vergi daireleri listesini (1–1500 kayıt) tek seferde ekleyip güncelleyerek referans tablosunu senkronize eder. Yalnızca SuperAdmin erişebilir.");
    }

    private static Func<EndpointFilterInvocationContext, EndpointFilterDelegate, ValueTask<object?>> CacheFor(int seconds) =>
        async (context, next) =>
        {
            var result = await next(context);
            if (context.HttpContext.Response.StatusCode < 400)
            {
                context.HttpContext.Response.Headers.CacheControl = $"private, max-age={seconds}";
            }

            return result;
        };
}

public sealed record UpdateTaxOfficeRequest(string Name, string CityPlateCode, string? CityName = null);
