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
            .RequirePermission("einvoice.read");

        despatchInbox.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetIncomingDespatchQuery(id), ct)))
            .RequirePermission("einvoice.read");

        despatchInbox.MapGet("/{id:guid}/lines", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetIncomingDespatchLinesQuery(id), ct)))
            .RequirePermission("einvoice.read");

        despatchInbox.MapGet("/{id:guid}/pdf", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            var file = await sender.Send(new GetIncomingDespatchPdfQuery(id), ct);
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequirePermission("einvoice.read")
            .Produces<byte[]>(StatusCodes.Status200OK, contentType: "application/pdf");

        despatchInbox.MapGet("/{id:guid}/xml", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            var file = await sender.Send(new GetIncomingDespatchUblQuery(id), ct);
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequirePermission("einvoice.read")
            .Produces<byte[]>(StatusCodes.Status200OK, contentType: "application/xml");

        despatchInbox.MapPost("/{id:guid}/receipt", async (Guid id, ReceiptAdviceRequest body, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new SendReceiptAdviceCommand(id, body.DeliveredAt, body.Note, body.Lines), ct)))
            .RequirePermission("einvoice.answer");

        despatchInbox.MapPost("/{id:guid}/receive-stock", async (
            Guid id, ReceiveDespatchIntoStockRequest body, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(
                new ReceiveDespatchIntoStockCommand(id, body.WarehouseId, body.ReceiptDate, body.Lines, body.AutoPost, body.Notes), ct)))
            .RequirePermission("einvoice.read")
            .RequireAnyPermission("product.update", "inventory.movements.create")
            .RequireIdempotencyKey();
    }
}

public record ReceiptAdviceRequest(DateTime DeliveredAt, string? Note, IReadOnlyList<ReceiptLineInput>? Lines);

public record ReceiveDespatchIntoStockRequest(
    Guid WarehouseId,
    DateTime? ReceiptDate,
    IReadOnlyList<IncomingDespatchReceiptLine> Lines,
    bool AutoPost = true,
    string? Notes = null);
