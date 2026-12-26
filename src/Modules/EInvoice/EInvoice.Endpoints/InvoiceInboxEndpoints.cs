using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using EInvoice.Abstractions;
using EInvoice.Application.Features.InvoiceInbox.Commands.AnswerIncomingInvoice;
using EInvoice.Application.Features.InvoiceInbox.Commands.RecordPurchaseInvoice;
using EInvoice.Application.Features.InvoiceInbox.Commands.RefreshIncomingInvoice;
using EInvoice.Application.Features.InvoiceInbox.Commands.SyncInbox;
using EInvoice.Application.Features.InvoiceInbox.Dtos;
using EInvoice.Application.Features.InvoiceInbox.Queries.GetInboxSync;
using EInvoice.Application.Features.InvoiceInbox.Queries.GetIncomingInvoice;
using EInvoice.Application.Features.InvoiceInbox.Queries.GetIncomingInvoicePdf;
using EInvoice.Application.Features.InvoiceInbox.Queries.GetIncomingInvoiceUbl;
using EInvoice.Application.Features.InvoiceInbox.Queries.ListIncomingInvoices;
using EInvoice.Application.Features.InvoiceInbox.Queries.PreviewPurchaseInvoice;
using EInvoice.Domain;
using Finance.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using EInvoice.Abstractions.Enums;
using EInvoice.Domain.Enums;

namespace EInvoice.Endpoints;

public class InvoiceInboxEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var inbox = app.MapGroup("/api/einvoice/inbox")
            .RequireFeature(FeatureKeys.EInvoice)
            .WithTags("EInvoice - Invoice Inbox");

        // from/to are days of arrival in Turkey's calendar, both included; receivedFrom/receivedTo are instants.
        inbox.MapGet("/", async (ISender sender, CancellationToken ct, IncomingInvoiceStatus? status = null, string? search = null,
                DateTime? receivedFrom = null, DateTime? receivedTo = null, DateOnly? from = null, DateOnly? to = null,
                int page = 1, int pageSize = 20) =>
            TypedResults.Ok(await sender.Send(new ListIncomingInvoicesQuery(status, search,
                receivedFrom ?? TurkeyDateRange.StartUtc(from), receivedTo ?? TurkeyDateRange.EndUtcExclusive(to), page, pageSize), ct)))
            .RequirePermission("einvoice.read")
            .WithSummary("Gelen e-faturaları listele")
            .WithDescription("Entegratörden alınan gelen e-faturaları sayfalı olarak listeler. Durum, arama metni, Türkiye takvimine göre `from`/`to` gün aralığı veya tam an (`receivedFrom`/`receivedTo`) ile filtrelenebilir.");

        // The worker reads every company's inbox on its own; this reads it now, and says if another read is running.
        inbox.MapPost("/sync", async Task<Results<Ok<InboxSyncResult>, Conflict<InboxSyncResult>>> (ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new SyncInboxCommand(), ct);
            return result.Busy ? TypedResults.Conflict(result) : TypedResults.Ok(result);
        }).RequirePermission("einvoice.read")
            .WithSummary("Gelen kutusunu hemen senkronize et")
            .WithDescription("Arka plan zamanlayıcısını beklemeden aktif şirketin gelen e-fatura ve e-irsaliye kutusunu entegratörden okur. Halihazırda çalışan bir senkronizasyon varsa `409 Conflict` döner.");

        inbox.MapGet("/sync", async (ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetInboxSyncQuery(), ct)))
            .RequirePermission("einvoice.read")
            .WithSummary("Gelen kutusu senkronizasyon durumunu getir")
            .WithDescription("Aktif şirketin gelen kutusu senkronizasyonuna ait son çalışma zamanı ve durum özetini döndürür.");

        inbox.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetIncomingInvoiceQuery(id), ct)))
            .RequirePermission("einvoice.read")
            .WithSummary("Gelen e-fatura detayını getir")
            .WithDescription("Kimliği (`id`) verilen gelen e-faturanın başlık, gönderen, tutar ve yanıt durumu bilgilerini döndürür.");

        inbox.MapPost("/{id:guid}/refresh", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new RefreshIncomingInvoiceCommand(id), ct)))
            .RequirePermission("einvoice.read")
            .WithSummary("Gelen e-faturayı entegratörden yenile")
            .WithDescription("Seçilen gelen e-faturanın güncel durum ve üst veri bilgilerini entegratörden tekrar çekerek günceller.");

        inbox.MapGet("/{id:guid}/pdf", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            var file = await sender.Send(new GetIncomingInvoicePdfQuery(id), ct);
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequirePermission("einvoice.read")
            .Produces<byte[]>(StatusCodes.Status200OK, contentType: "application/pdf")
            .WithSummary("Gelen e-fatura PDF'ini indir")
            .WithDescription("Gelen e-faturanın görsel PDF çıktısını (`application/pdf`) döndürür.");

        inbox.MapGet("/{id:guid}/xml", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            var file = await sender.Send(new GetIncomingInvoiceUblQuery(id), ct);
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequirePermission("einvoice.read")
            .Produces<byte[]>(StatusCodes.Status200OK, contentType: "application/xml")
            .WithSummary("Gelen e-fatura UBL XML'ini indir")
            .WithDescription("Gelen e-faturanın imzalı ham UBL-TR XML belgesini (`application/xml`) döndürür.");

        // It writes a Finance invoice, so it needs both modules' permission.
        inbox.MapGet("/{id:guid}/purchase", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new PreviewPurchaseInvoiceQuery(id), ct)))
            .RequirePermission("einvoice.read")
            .RequirePermission("finance.create")
            .WithSummary("Alış faturası aktarım önizlemesini getir")
            .WithDescription("Gelen e-faturayı Finans modülünde alış faturası olarak kaydetmeden önce eşleşen cari ve ürün satırı önerilerini döndürür.");

        // The body is optional: without it only what was remembered for the supplier is linked.
        inbox.MapPost("/{id:guid}/purchase", async (Guid id, [FromBody] RecordPurchaseRequest? body, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new RecordPurchaseInvoiceCommand(id, body?.CustomerId, body?.Lines, body?.WarehouseId), ct)))
            .RequirePermission("einvoice.read")
            .RequirePermission("finance.create")
            .WithSummary("Gelen e-faturayı alış faturası olarak kaydet")
            .WithDescription("Gelen e-faturadan Finans modülünde alış faturası oluşturur. İstek gövdesi isteğe bağlıdır; boş gönderildiğinde tedarikçi için hatırlanan eşleştirmeler kullanılır.");

        inbox.MapPost("/{id:guid}/accept", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new AnswerIncomingInvoiceCommand(id, InboxAnswer.Accept, null), ct)))
            .RequirePermission("einvoice.answer")
            .WithSummary("Gelen ticari e-faturayı kabul et")
            .WithDescription("Ticari senaryodaki gelen e-faturaya entegratör üzerinden kabul (ACCEPT) yanıtı gönderir.");

        inbox.MapPost("/{id:guid}/reject", async (Guid id, RejectIncomingInvoiceRequest body, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new AnswerIncomingInvoiceCommand(id, InboxAnswer.Reject, body.Reason), ct)))
            .RequirePermission("einvoice.answer")
            .WithSummary("Gelen ticari e-faturayı reddet")
            .WithDescription("Ticari senaryodaki gelen e-faturaya belirtilen gerekçeyle (`reason`) entegratör üzerinden red (REJECT) yanıtı gönderir.");
    }
}

public record RecordPurchaseRequest(Guid? CustomerId, IReadOnlyList<PurchaseLineChoice>? Lines, Guid? WarehouseId = null);

public record RejectIncomingInvoiceRequest(string? Reason);
