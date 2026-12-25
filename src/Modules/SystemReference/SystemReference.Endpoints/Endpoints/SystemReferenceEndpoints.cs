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
            TypedResults.Ok(await sender.Send(new ListCitiesQuery(), ct)));

        group.MapGet("/cities/{cityId:guid}/districts", async (Guid cityId, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListDistrictsByCityQuery(cityId), ct)));

        group.MapGet("/unit-codes", async (ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListUnitCodesQuery(), ct)));

        group.MapGet("/currencies", async (ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListCurrenciesQuery(), ct)));

        group.MapGet("/exchange-rates", async (DateOnly? date, string? currency, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListExchangeRatesQuery(date, currency), ct)));

        group.MapGet("/exchange-rates/{currency}", async Task<Results<Ok<ExchangeRateDto>, NotFound>> (string currency, DateOnly? asOf, ISender sender, CancellationToken ct) =>
        {
            var rate = await sender.Send(new GetExchangeRateQuery(currency, asOf), ct);
            return rate is null ? TypedResults.NotFound() : TypedResults.Ok(rate);
        });

        group.MapPost("/exchange-rates/sync", async (ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new SyncTcmbRatesCommand(), ct)))
            .RequireSuperAdmin();

        group.MapGet("/banks", async (BankKind? kind, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListBanksQuery(kind), ct)));

        group.MapGet("/vat-exemption-codes", async (string? kind, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListVatExemptionCodesQuery(kind), ct)));

        group.MapGet("/withholding-codes", async (ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListWithholdingCodesQuery(), ct)));

        group.MapGet("/tax-offices", async (string? q, string? cityPlateCode, Guid? cityId, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new SearchTaxOfficesQuery(q, cityPlateCode, cityId), ct)));
    }
}
