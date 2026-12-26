using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Infrastructure.Idempotency;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Finance.Application.Features.CustomerLedger.Commands.CreateOpeningBalance;
using Finance.Application.Features.CustomerLedger.Queries.ExportCustomerStatement;
using Finance.Application.Features.CustomerLedger.Queries.GetCustomerBalances;
using Finance.Application.Features.CustomerLedger.Queries.GetCustomerStatement;
using Finance.Domain.Entities;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Finance.Domain.Enums;

namespace Finance.Endpoints.Endpoints;

public sealed class CustomerLedgerEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/finance/customers/{customerId:guid}")
            .RequireFeature(FeatureKeys.Finance)
            .WithTags("Finance - Customer Ledger");

        group.MapGet("/balances", async (Guid customerId, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetCustomerBalancesQuery(customerId), ct)))
            .RequirePermission("finance.ledger.read")
            .WithSummary("Cari bakiyelerini getir")
            .WithDescription("Belirtilen carinin para birimi bazında güncel borç/alacak ve net bakiye özetini döndürür.");

        group.MapGet("/statement", async (Guid customerId, ISender sender, CancellationToken ct,
                string currency = CurrencyCodes.Default, DateOnly? from = null, DateOnly? to = null) =>
            TypedResults.Ok(await sender.Send(new GetCustomerStatementQuery(customerId, currency, from, to), ct)))
            .RequirePermission("finance.ledger.read")
            .WithSummary("Cari hesap ekstresini getir")
            .WithDescription("Seçilen carinin belirli para birimi ve tarih aralığındaki (`from`/`to`) tüm hareketlerini ve yürüyen bakiyesini döndürür.");

        group.MapGet("/statement/export", async (Guid customerId, ISender sender, CancellationToken ct,
                string currency = CurrencyCodes.Default, DateOnly? from = null, DateOnly? to = null) =>
        {
            var file = await sender.Send(new ExportCustomerStatementQuery(customerId, currency, from, to), ct);
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequirePermission("finance.ledger.read")
            .Produces<byte[]>(StatusCodes.Status200OK, contentType: "text/csv")
            .WithSummary("Cari ekstresini CSV olarak dışa aktar")
            .WithDescription("Seçilen carinin belirtilen para birimi ve tarih aralığındaki hesap ekstresini CSV dosyası olarak indirir.");

        group.MapPost("/opening-balance", async (Guid customerId, CreateOpeningBalanceRequest body,
                ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new CreateOpeningBalanceCommand(
                customerId,
                body.EntryDate,
                body.Direction,
                body.Amount,
                body.Currency ?? CurrencyCodes.Default,
                body.ExchangeRate ?? 1m,
                body.DocumentNumber,
                body.Description), ct)))
            .RequirePermission("finance.ledger.write")
            .RequireIdempotencyKey()
            .WithSummary("Cari açılış bakiyesi fişi oluştur")
            .WithDescription("Cari hesap için devir/açılış borç veya alacak hareketi kaydeder. Mükerrer açılış kaydını önlemek için `Idempotency-Key` zorunludur.");
    }
}

public sealed record CreateOpeningBalanceRequest(
    DateTime EntryDate,
    LedgerDirection Direction,
    decimal Amount,
    string? Currency = CurrencyCodes.Default,
    decimal? ExchangeRate = 1m,
    string? DocumentNumber = null,
    string? Description = null);
