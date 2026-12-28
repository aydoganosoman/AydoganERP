using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Infrastructure.Idempotency;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Finance.Application.Features.Classification.Common;
using Finance.Application.Features.CommercialReceipts.Commands.AddReceiptPayment;
using Finance.Application.Features.CommercialReceipts.Commands.CancelCommercialReceipt;
using Finance.Application.Features.CommercialReceipts.Commands.ConvertReceiptsToInvoice;
using Finance.Application.Features.CommercialReceipts.Commands.CreateCommercialReceipt;
using Finance.Application.Features.CommercialReceipts.Commands.PostCommercialReceipt;
using Finance.Application.Features.CommercialReceipts.Commands.UpdateCommercialReceipt;
using Finance.Application.Features.CommercialReceipts.Common;
using Finance.Application.Features.CommercialReceipts.Queries.GetCommercialReceiptById;
using Finance.Application.Features.CommercialReceipts.Queries.ListCommercialReceipts;
using Finance.Domain.Enums;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Finance.Endpoints.Endpoints;

public sealed class CommercialReceiptsEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/finance/receipts")
            .RequireFeature(FeatureKeys.Finance)
            .WithTags("Finance - Commercial Receipts");

        group.MapGet("/", async ([AsParameters] CommercialReceiptListParameters filter, ISender sender, CancellationToken ct,
                int page = 1, int pageSize = 20) =>
            TypedResults.Ok(await sender.Send(new ListCommercialReceiptsQuery(filter.ToFilter(), page, pageSize), ct)))
            .RequirePermission("finance.receipts.read")
            .WithSummary("Ticari ve perakende fişleri listele")
            .WithDescription("Alış/satış ve perakende satış fişlerini sayfalı olarak listeler. Tür, kanal, durum, ödeme durumu, faturalandırılma, cari, depo, tarih aralığı, para birimi, arama ve sınıflandırma ile filtrelenebilir.");

        group.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetCommercialReceiptByIdQuery(id), ct)))
            .RequirePermission("finance.receipts.read")
            .WithSummary("Fiş detayını getir")
            .WithDescription("Belirtilen ticari veya perakende fişin başlık, kalem ve ödeme detaylarını döndürür.");

        group.MapPost("/", async (CreateCommercialReceiptCommand command, ISender sender, CancellationToken ct) =>
        {
            var receipt = await sender.Send(command, ct);
            return TypedResults.Created($"/api/finance/receipts/{receipt.Id}", receipt);
        }).RequirePermission("finance.receipts.manage")
            .RequireIdempotencyKey()
            .WithSummary("Ticari veya perakende fiş oluştur")
            .WithDescription("Yeni bir alış/satış veya perakende fişi oluşturur. `postImmediately: true` ile tek adımda onaylar, parçalı ödemeleri (nakit/POS/yemek kartı) işler ve stok hareketini tetikler. `Idempotency-Key` zorunludur.");

        group.MapPut("/{id:guid}", async (Guid id, UpdateCommercialReceiptCommand command, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequirePermission("finance.receipts.manage")
            .WithSummary("Taslak fişi güncelle")
            .WithDescription("Yalnızca taslak durumundaki bir fişin başlık, kalem ve sınıflandırma bilgilerini günceller.");

        group.MapPost("/{id:guid}/post", async (Guid id, [FromBody] PostCommercialReceiptRequest? body,
                ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new PostCommercialReceiptCommand(id, body?.Payments, body?.ReceiptNumber), ct)))
            .RequirePermission("finance.receipts.manage")
            .RequireIdempotencyKey()
            .WithSummary("Taslak fişi onayla")
            .WithDescription("Taslak fişe manuel girilmişse o numarayı, boşsa otomatik sayaç numarasını atar; cari/kasa/POS ödemelerini işler ve stok hareketi için outbox olayı üretir. `Idempotency-Key` zorunludur.");

        group.MapPost("/{id:guid}/payments", async (Guid id, AddReceiptPaymentRequest body,
                ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new AddReceiptPaymentCommand(id, body.Payments), ct)))
            .RequirePermission("finance.receipts.manage")
            .RequireIdempotencyKey()
            .WithSummary("Onaylı fişe ödeme ekle")
            .WithDescription("Açık veya kısmi ödenmiş bir fişe nakit, POS, yemek kartı veya banka ödemesi ekler. `Idempotency-Key` zorunludur.");

        group.MapPost("/{id:guid}/cancel", async (Guid id, [FromBody] CancelCommercialReceiptRequest? body,
                ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new CancelCommercialReceiptCommand(id, body?.Reason), ct);
            return TypedResults.NoContent();
        }).RequirePermission("finance.receipts.cancel")
            .RequireIdempotencyKey()
            .WithSummary("Fişi iptal et")
            .WithDescription("Faturalandırılmamış taslak veya onaylı fişi iptal eder; cari hareketleri, bağlı tahsilat/ödemeleri ve stok hareketini ters kayıtla geri alır. `Idempotency-Key` zorunludur.");

        group.MapPost("/convert-to-invoice", async (ConvertReceiptsToInvoiceCommand command,
                ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command, ct)))
            .RequirePermission("finance.receipts.convert")
            .RequireIdempotencyKey()
            .WithSummary("Fişleri resmî faturaya dönüştür")
            .WithDescription("Seçilen 1 veya daha fazla onaylı fişi tek bir taslak resmî faturaya dönüştürür. Fatura kesildiğinde stok ikinci kez hareket etmez ve cari/ödemeler resmî tarafa devredilir. `Idempotency-Key` zorunludur.");
    }
}

public sealed record PostCommercialReceiptRequest(
    IReadOnlyList<CommercialReceiptPaymentInput>? Payments = null,
    string? ReceiptNumber = null);

public sealed record AddReceiptPaymentRequest(IReadOnlyList<CommercialReceiptPaymentInput> Payments);

public sealed record CancelCommercialReceiptRequest(string? Reason = null);

public sealed record CommercialReceiptListParameters(
    CommercialReceiptType? ReceiptType,
    CommercialReceiptChannel? Channel,
    CommercialReceiptStatus? Status,
    InvoicePaymentStatus? PaymentStatus,
    bool? Converted,
    Guid? CustomerId,
    Guid? WarehouseId,
    DateOnly? From,
    DateOnly? To,
    string? Currency,
    string? Q,
    Guid? CategoryId,
    Guid? FolderId,
    string? TagIds)
{
    public CommercialReceiptListFilter ToFilter() =>
        new(ReceiptType, Channel, Status, PaymentStatus, Converted, CustomerId, WarehouseId, From, To, Currency, Q,
            CategoryId, FolderId, Classifications.ParseIds(TagIds, "tagIds"));
}
