using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Infrastructure.Idempotency;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Finance.Application.Features.CustomerLedger.Commands.CreateOpeningBalance;
using Finance.Application.Features.CustomerLedger.Common;
using Finance.Application.Features.CustomerLedger.Queries.ExportCustomerStatement;
using Finance.Application.Features.CustomerLedger.Queries.GetCustomerBalances;
using Finance.Application.Features.CustomerLedger.Queries.GetCustomerStatement;
using Finance.Application.Features.Reports.Queries.GetCustomerProductReport;
using Finance.Application.Features.Reports.Queries.GetCustomerProfitabilityReport;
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

        group.MapGet("/balances", async (Guid customerId, ISender sender, CancellationToken ct,
                LedgerDocumentScope scope = LedgerDocumentScope.All) =>
            TypedResults.Ok(await sender.Send(new GetCustomerBalancesQuery(customerId, scope), ct)))
            .RequirePermission("finance.ledger.read")
            .WithSummary("Cari bakiyelerini getir")
            .WithDescription("Belirtilen carinin para birimi bazında güncel borç/alacak ve net bakiye özetini döndürür. `scope` parametresi ile `All`, `OfficialOnly` veya `ReceiptsOnly` filtrelenebilir.");

        group.MapGet("/statement", async (Guid customerId, ISender sender, CancellationToken ct,
                string currency = CurrencyCodes.Default, DateOnly? from = null, DateOnly? to = null,
                LedgerDocumentScope scope = LedgerDocumentScope.All) =>
            TypedResults.Ok(await sender.Send(new GetCustomerStatementQuery(customerId, currency, from, to, scope), ct)))
            .RequirePermission("finance.ledger.read")
            .WithSummary("Cari hesap ekstresini getir")
            .WithDescription("Seçilen carinin belirli para birimi, tarih aralığı (`from`/`to`) ve kapsam (`All`, `OfficialOnly`, `ReceiptsOnly`) için hareketlerini ve yürüyen bakiyesini döndürür.");

        group.MapGet("/statement/export", async (Guid customerId, ISender sender, CancellationToken ct,
                string currency = CurrencyCodes.Default, DateOnly? from = null, DateOnly? to = null,
                LedgerDocumentScope scope = LedgerDocumentScope.All) =>
        {
            var file = await sender.Send(new ExportCustomerStatementQuery(customerId, currency, from, to, scope), ct);
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequirePermission("finance.ledger.read")
            .Produces<byte[]>(StatusCodes.Status200OK, contentType: "text/csv")
            .WithSummary("Cari ekstresini CSV olarak dışa aktar")
            .WithDescription("Seçilen carinin belirtilen para birimi, tarih aralığı ve kapsamındaki hesap ekstresini CSV dosyası olarak indirir.");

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
                body.Description,
                body.BranchId), ct)))
            .RequirePermission("finance.ledger.write")
            .RequireIdempotencyKey()
            .WithSummary("Cari açılış bakiyesi fişi oluştur")
            .WithDescription("Cari hesap için devir/açılış borç veya alacak hareketi kaydeder. Tüm şubeler görünümünde `branchId` verilmezse varsayılan (Merkez) şubeye işlenir. Mükerrer açılış kaydını önlemek için `Idempotency-Key` zorunludur.");

        group.MapGet("/reports/products", async (
                Guid customerId,
                ISender sender,
                CancellationToken ct,
                CustomerProductReportType reportType = CustomerProductReportType.Sold,
                DateOnly? from = null,
                DateOnly? to = null,
                string? currency = null,
                Guid? warehouseId = null,
                string? sortBy = null,
                bool sortDesc = true,
                int page = 1,
                int pageSize = 20) =>
            TypedResults.Ok(await sender.Send(
                new GetCustomerProductReportQuery(customerId, reportType, from, to, currency, warehouseId, sortBy, sortDesc, page, pageSize),
                ct)))
            .RequirePermission("finance.reports.read")
            .WithSummary("Cari ürün kırılım raporunu getir")
            .WithDescription("Seçilen carinin satılan, alınan, alıştan iade veya satıştan iade edilen ürünlerini fatura ve faturalandırılmamış fiş satırlarını birleştirerek sayfalı raporlar.");

        group.MapGet("/reports/profitability", async (
                Guid customerId,
                ISender sender,
                CancellationToken ct,
                DateOnly? from = null,
                DateOnly? to = null,
                string? currency = null,
                Guid? warehouseId = null,
                string? groupBy = null,
                string? sortBy = null,
                bool sortDesc = true) =>
            TypedResults.Ok(await sender.Send(
                new GetCustomerProfitabilityReportQuery(customerId, from, to, currency, warehouseId, groupBy, sortBy, sortDesc),
                ct)))
            .RequirePermission("finance.reports.read")
            .WithSummary("Cari satış kârlılık raporunu getir")
            .WithDescription("Seçilen cariye yapılan satış ve satış iadeleri üzerinden stok hareket birim maliyeti (yoksa ürün alış fiyatı fallback) ile COGS, brüt kâr ve marj raporunu döviz veya ürün bazında döndürür.");
    }
}

public sealed record CreateOpeningBalanceRequest(
    DateTime EntryDate,
    LedgerDirection Direction,
    decimal Amount,
    string? Currency = CurrencyCodes.Default,
    decimal? ExchangeRate = 1m,
    string? DocumentNumber = null,
    string? Description = null,
    Guid? BranchId = null);
