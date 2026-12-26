using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Infrastructure.Idempotency;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using EInvoice.Application.Features.DespatchInbox.Commands.ReceiveDespatchIntoStock;
using EInvoice.Application.Features.DespatchInbox.Commands.SendReceiptAdvice;
using Inventory.Contracts;
using EInvoice.Application.Features.DespatchInbox.Dtos;
using EInvoice.Application.Features.DespatchInbox.Queries.GetIncomingDespatch;
using EInvoice.Application.Features.DespatchInbox.Queries.GetIncomingDespatchLines;
using EInvoice.Application.Features.DespatchInbox.Queries.GetIncomingDespatchPdf;
using EInvoice.Application.Features.DespatchInbox.Queries.GetIncomingDespatchUbl;
using EInvoice.Application.Features.DespatchInbox.Queries.ListIncomingDespatches;
using EInvoice.Domain;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using EInvoice.Domain.Enums;

namespace EInvoice.Endpoints;

public class DespatchInboxEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        // Received e-despatches; the inbox sync reads them with the invoices.
        var despatchInbox = app.MapGroup("/api/einvoice/despatch-inbox")
            .RequireFeature(FeatureKeys.EInvoice)
            .WithTags("EInvoice - Despatch Inbox");

        despatchInbox.MapGet("/", async (ISender sender, CancellationToken ct, IncomingDespatchStatus? status = null,
                string? search = null, int page = 1, int pageSize = 20, DateOnly? from = null, DateOnly? to = null) =>
            TypedResults.Ok(await sender.Send(new ListIncomingDespatchesQuery(status, search, page, pageSize,
                TurkeyDateRange.StartUtc(from), TurkeyDateRange.EndUtcExclusive(to)), ct)))
            .RequirePermission("einvoice.read")
            .WithSummary("Gelen e-irsaliyeleri listele")
            .WithDescription("Entegratörden alınan gelen e-irsaliyeleri sayfalı olarak listeler. Durum, arama metni ve Türkiye takvimine göre `from`/`to` gün aralığı ile filtrelenebilir.");

        despatchInbox.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetIncomingDespatchQuery(id), ct)))
            .RequirePermission("einvoice.read")
            .WithSummary("Gelen e-irsaliye detayını getir")
            .WithDescription("Kimliği (`id`) verilen gelen e-irsaliyenin gönderen, sevk ve yanıt durumu bilgilerini döndürür.");

        despatchInbox.MapGet("/{id:guid}/lines", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetIncomingDespatchLinesQuery(id), ct)))
            .RequirePermission("einvoice.read")
            .WithSummary("Gelen e-irsaliye satırlarını getir")
            .WithDescription("Gelen e-irsaliyedeki mal/hizmet kalemlerini ve miktar bilgilerini döndürür; yanıt veya mal kabul öncesinde kullanılır.");

        despatchInbox.MapGet("/{id:guid}/pdf", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            var file = await sender.Send(new GetIncomingDespatchPdfQuery(id), ct);
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequirePermission("einvoice.read")
            .Produces<byte[]>(StatusCodes.Status200OK, contentType: "application/pdf")
            .WithSummary("Gelen e-irsaliye PDF'ini indir")
            .WithDescription("Gelen e-irsaliyenin görsel PDF çıktısını (`application/pdf`) döndürür.");

        despatchInbox.MapGet("/{id:guid}/xml", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            var file = await sender.Send(new GetIncomingDespatchUblQuery(id), ct);
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequirePermission("einvoice.read")
            .Produces<byte[]>(StatusCodes.Status200OK, contentType: "application/xml")
            .WithSummary("Gelen e-irsaliye UBL XML'ini indir")
            .WithDescription("Gelen e-irsaliyenin ham UBL-TR XML belgesini (`application/xml`) döndürür.");

        despatchInbox.MapPost("/{id:guid}/receipt", async (Guid id, ReceiptAdviceRequest body, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new SendReceiptAdviceCommand(id, body.DeliveredAt, body.Note, body.Lines), ct)))
            .RequirePermission("einvoice.answer")
            .WithSummary("Gelen e-irsaliyeye yanıt (receipt advice) gönder")
            .WithDescription("Teslim alınan, kısmen kabul edilen veya reddedilen gelen e-irsaliye için entegratör üzerinden irsaliye yanıtı iletir.");

        despatchInbox.MapPost("/{id:guid}/receive-stock", async (
            Guid id, ReceiveDespatchIntoStockRequest body, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(
                new ReceiveDespatchIntoStockCommand(id, body.WarehouseId, body.ReceiptDate, body.Lines, body.AutoPost, body.Notes), ct)))
            .RequirePermission("einvoice.read")
            .RequireAnyPermission("product.update", "inventory.movements.create")
            .RequireIdempotencyKey()
            .WithSummary("Gelen e-irsaliyeyi stoğa kabul et")
            .WithDescription("Gelen e-irsaliye satırlarını belirtilen depoya giriş fişi/stok hareketi olarak kaydeder (`autoPost` true ise otomatik onaylar). Mükerrer stok girişini önlemek için `Idempotency-Key` zorunludur.");
    }
}

public record ReceiptAdviceRequest(DateTime DeliveredAt, string? Note, IReadOnlyList<ReceiptLineInput>? Lines);

public record ReceiveDespatchIntoStockRequest(
    Guid WarehouseId,
    DateTime? ReceiptDate,
    IReadOnlyList<IncomingDespatchReceiptLine> Lines,
    bool AutoPost = true,
    string? Notes = null);
