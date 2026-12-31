using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Idempotency;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Orders.Application.Features.Quotes.Commands.CancelQuote;
using Orders.Application.Features.Quotes.Commands.ConvertQuoteToOrder;
using Orders.Application.Features.Quotes.Commands.CreateQuote;
using Orders.Application.Features.Quotes.Commands.SubmitQuoteForApproval;
using Orders.Application.Features.Quotes.Commands.UpdateQuote;
using Orders.Application.Features.Quotes.Queries.GetQuoteById;
using Orders.Application.Features.Quotes.Queries.ListQuotes;
using Orders.Contracts.Enums;
using Orders.Domain.Enums;

namespace Orders.Endpoints.Endpoints;

public sealed class QuotesEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var quotes = app.MapGroup("/api/quotes").WithTags("Orders - Quotes");

        quotes.MapGet("/", async (
                OrderDirection? direction,
                QuoteStatus? status,
                Guid? customerId,
                string? q,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListQuotesQuery(direction, status, customerId, q), ct)))
            .RequirePermission("quotes.read")
            .WithSummary("Teklifleri listele")
            .WithDescription("Aktif şirketin alınan ve verilen tekliflerini `direction`, `status`, `customerId` ve metin araması (`q`) filtreleriyle listeler.");

        quotes.MapGet("/{id:guid}", async (
                Guid id,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetQuoteByIdQuery(id), ct)))
            .RequirePermission("quotes.read")
            .WithSummary("Teklif detayını getir")
            .WithDescription("Belirtilen teklifin başlık bilgilerini ve tüm satırlarını döndürür.");

        quotes.MapPost("/", async (
                CreateQuoteCommand command,
                ISender sender,
                CancellationToken ct) =>
            {
                var quote = await sender.Send(command, ct);
                return TypedResults.Created($"/api/quotes/{quote.Id}", quote);
            })
            .RequirePermission("quotes.manage")
            .RequireIdempotencyKey()
            .WithSummary("Yeni teklif oluştur")
            .WithDescription("Kayıtlı cari veya serbest müşteri (prospect) bilgileriyle taslak durumunda yeni bir teklif oluşturur. `Idempotency-Key` zorunludur.");

        quotes.MapPut("/{id:guid}", async (
                Guid id,
                UpdateQuoteCommand command,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequirePermission("quotes.manage")
            .WithSummary("Teklifi güncelle")
            .WithDescription("Taslak veya reddedilmiş durumdaki bir teklifin detaylarını ve satırlarını günceller.");

        quotes.MapPost("/{id:guid}/submit-approval", async (
                Guid id,
                [FromBody] SubmitQuoteApprovalBody? body,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new SubmitQuoteForApprovalCommand(id, body?.Summary), ct)))
            .RequirePermission("quotes.manage")
            .RequireIdempotencyKey()
            .WithSummary("Teklifi onaya gönder")
            .WithDescription("Taslak veya reddedilmiş teklifi merkezi Approvals modülüne gönderir ve durumunu `PendingApproval` olarak günceller. `Idempotency-Key` zorunludur.");

        quotes.MapPost("/{id:guid}/convert-to-order", async (
                Guid id,
                [FromBody] ConvertQuoteToOrderBody? body,
                ISender sender,
                CancellationToken ct) =>
            {
                var order = await sender.Send(
                    new ConvertQuoteToOrderCommand(
                        id,
                        body?.OrderDocumentNumber,
                        body?.OrderDate,
                        body?.ExpectedDeliveryDate,
                        body?.WarehouseId,
                        body?.ReserveStockOnApproval ?? false),
                    ct);
                return TypedResults.Created($"/api/orders/{order.Id}", order);
            })
            .RequirePermission("orders.manage")
            .RequireIdempotencyKey()
            .WithSummary("Teklifi siparişe dönüştür")
            .WithDescription("Onaylanmış (`Approved` veya `CustomerAccepted`) teklifi yeni bir siparişe dönüştürür ve teklif durumunu `Converted` yapar. `Idempotency-Key` zorunludur.");

        quotes.MapPost("/{id:guid}/cancel", async (
                Guid id,
                [FromBody] CancelQuoteBody? body,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new CancelQuoteCommand(id, body?.Reason), ct)))
            .RequirePermission("quotes.manage")
            .RequireIdempotencyKey()
            .WithSummary("Teklifi iptal et")
            .WithDescription("Teklifi iptal durumuna alır ve varsa bekleyen onay talebini Approvals modülünde iptal eder. `Idempotency-Key` zorunludur.");
    }
}

public sealed record SubmitQuoteApprovalBody(string? Summary = null);
public sealed record ConvertQuoteToOrderBody(
    string? OrderDocumentNumber = null,
    DateTime? OrderDate = null,
    DateTime? ExpectedDeliveryDate = null,
    Guid? WarehouseId = null,
    bool ReserveStockOnApproval = false);
public sealed record CancelQuoteBody(string? Reason = null);
