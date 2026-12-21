using Microsoft.AspNetCore.Mvc;
using Finance.Contracts;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using EInvoice.Abstractions;
using EInvoice.Application.Inbox;
using EInvoice.Application.Submissions;
using EInvoice.Domain;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace EInvoice.Endpoints;

public class EInvoiceModule : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var invoices = app.MapGroup("/api/einvoice/invoices/{invoiceId:guid}").RequireFeature(FeatureKeys.EInvoice);

        // Sending runs in the background; the answer is the queued submission.
        invoices.MapPost("/send", async (Guid invoiceId, ISender sender, CancellationToken ct) =>
        {
            var submission = await sender.Send(new SendInvoiceCommand(invoiceId), ct);
            return Results.Accepted($"/api/einvoice/invoices/{invoiceId}", submission);
        }).RequirePermission("einvoice.send");

        invoices.MapPost("/retry", async (Guid invoiceId, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new RetrySubmissionCommand(invoiceId), ct)))
            .RequirePermission("einvoice.send");

        invoices.MapGet("/", async (Guid invoiceId, ISender sender, CancellationToken ct) =>
            await sender.Send(new GetSubmissionQuery(invoiceId), ct) is { } submission ? Results.Ok(submission) : Results.NoContent())
            .RequirePermission("einvoice.read");

        invoices.MapPost("/refresh", async (Guid invoiceId, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new RefreshSubmissionCommand(invoiceId), ct)))
            .RequirePermission("einvoice.read");

        invoices.MapPost("/cancel", async (Guid invoiceId, CancelEArchiveRequest? body, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new CancelEArchiveCommand(invoiceId, body?.Reason), ct)))
            .RequirePermission("einvoice.send");

        invoices.MapGet("/pdf", async (Guid invoiceId, ISender sender, CancellationToken ct) =>
        {
            var file = await sender.Send(new GetDocumentPdfQuery(invoiceId), ct);
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequirePermission("einvoice.read");

        // E-despatch advices (e-irsaliye) go through the same queue; their submission is keyed by the despatch's id.
        var despatches = app.MapGroup("/api/einvoice/despatches/{despatchId:guid}").RequireFeature(FeatureKeys.EInvoice);

        despatches.MapPost("/send", async (Guid despatchId, ISender sender, CancellationToken ct) =>
        {
            var submission = await sender.Send(new SendDespatchCommand(despatchId), ct);
            return Results.Accepted($"/api/einvoice/despatches/{despatchId}", submission);
        }).RequirePermission("einvoice.send");

        despatches.MapPost("/retry", async (Guid despatchId, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new RetrySubmissionCommand(despatchId), ct)))
            .RequirePermission("einvoice.send");

        despatches.MapGet("/", async (Guid despatchId, ISender sender, CancellationToken ct) =>
            await sender.Send(new GetSubmissionQuery(despatchId), ct) is { } submission ? Results.Ok(submission) : Results.NoContent())
            .RequirePermission("einvoice.read");

        despatches.MapPost("/refresh", async (Guid despatchId, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new RefreshSubmissionCommand(despatchId), ct)))
            .RequirePermission("einvoice.read");

        despatches.MapGet("/pdf", async (Guid despatchId, ISender sender, CancellationToken ct) =>
        {
            var file = await sender.Send(new GetDocumentPdfQuery(despatchId), ct);
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequirePermission("einvoice.read");

        // The receiver's answer (irsaliye yanıtı): GET shows what is kept, refresh asks the integrator again.
        despatches.MapGet("/answers", async (Guid despatchId, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new GetDespatchAnswersQuery(despatchId), ct)))
            .RequirePermission("einvoice.read");

        despatches.MapPost("/answers/refresh", async (Guid despatchId, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new RefreshDespatchAnswersCommand(despatchId), ct)))
            .RequirePermission("einvoice.read");

        // Selected invoices at once; each is queued or skipped on its own, with the reason.
        app.MapPost("/api/einvoice/invoices/bulk-send", async (BulkDocumentsRequest body, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new BulkSendInvoicesCommand(body.Ids ?? []), ct)))
            .RequirePermission("einvoice.send");

        // The PDFs of the selected sent documents (invoices or despatches) in one zip.
        app.MapPost("/api/einvoice/documents/bulk-pdf", async (BulkDocumentsRequest body, ISender sender, CancellationToken ct) =>
        {
            var file = await sender.Send(new BulkDocumentPdfQuery(body.Ids ?? []), ct);
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequirePermission("einvoice.read");

        // from/to are queue days in Turkey's calendar, both included; search matches the number or the receiver;
        // status is one status or several separated by commas (e.g. 6,5 for failed or rejected).
        app.MapGet("/api/einvoice/submissions", async (ISender sender, CancellationToken ct,
                string? status = null, int page = 1, int pageSize = 20, DateOnly? from = null, DateOnly? to = null,
                string? search = null) =>
            Results.Ok(await sender.Send(new ListSubmissionsQuery(ListSubmissionsQuery.ParseStatuses(status), page, pageSize, from,
                to, search), ct)))
            .RequirePermission("einvoice.read");

        app.MapGet("/api/einvoice/taxpayers/{taxNumber}", async (string taxNumber, ISender sender, CancellationToken ct) =>
            await sender.Send(new FindTaxpayerQuery(taxNumber), ct) is { } taxpayer ? Results.Ok(taxpayer) : Results.NoContent())
            .RequirePermission("einvoice.read");
    
        var inbox = app.MapGroup("/api/einvoice/inbox").RequireFeature(FeatureKeys.EInvoice);

        // from/to are days of arrival in Turkey's calendar, both included; receivedFrom/receivedTo are instants.
        inbox.MapGet("/", async (ISender sender, CancellationToken ct, IncomingInvoiceStatus? status = null, string? search = null,
                DateTime? receivedFrom = null, DateTime? receivedTo = null, DateOnly? from = null, DateOnly? to = null,
                int page = 1, int pageSize = 20) =>
            Results.Ok(await sender.Send(new ListIncomingInvoicesQuery(status, search,
                receivedFrom ?? TurkeyDateRange.StartUtc(from), receivedTo ?? TurkeyDateRange.EndUtcExclusive(to), page, pageSize), ct)))
            .RequirePermission("einvoice.read");

        // The worker reads every company's inbox on its own; this reads it now, and says if another read is running.
        inbox.MapPost("/sync", async (ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new SyncInboxCommand(), ct);
            return result.Busy ? Results.Conflict(result) : Results.Ok(result);
        }).RequirePermission("einvoice.read");

        inbox.MapGet("/sync", async (ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new GetInboxSyncQuery(), ct)))
            .RequirePermission("einvoice.read");

        inbox.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new GetIncomingInvoiceQuery(id), ct)))
            .RequirePermission("einvoice.read");

        inbox.MapPost("/{id:guid}/refresh", async (Guid id, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new RefreshIncomingInvoiceCommand(id), ct)))
            .RequirePermission("einvoice.read");

        inbox.MapGet("/{id:guid}/pdf", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            var file = await sender.Send(new GetIncomingInvoicePdfQuery(id), ct);
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequirePermission("einvoice.read");

        inbox.MapGet("/{id:guid}/xml", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            var file = await sender.Send(new GetIncomingInvoiceUblQuery(id), ct);
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequirePermission("einvoice.read");

        // It writes a Finance invoice, so it needs both modules' permission.
        inbox.MapGet("/{id:guid}/purchase", async (Guid id, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new PreviewPurchaseInvoiceQuery(id), ct)))
            .RequirePermission("einvoice.read")
            .RequirePermission("finance.create");

        // The body is optional: without it only what was remembered for the supplier is linked.
        inbox.MapPost("/{id:guid}/purchase", async (Guid id, [FromBody] RecordPurchaseRequest? body, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new RecordPurchaseInvoiceCommand(id, body?.CustomerId, body?.Lines), ct)))
            .RequirePermission("einvoice.read")
            .RequirePermission("finance.create");

        inbox.MapPost("/{id:guid}/accept", async (Guid id, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new AnswerIncomingInvoiceCommand(id, InboxAnswer.Accept, null), ct)))
            .RequirePermission("einvoice.answer");

        inbox.MapPost("/{id:guid}/reject", async (Guid id, RejectIncomingInvoiceRequest body, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new AnswerIncomingInvoiceCommand(id, InboxAnswer.Reject, body.Reason), ct)))
            .RequirePermission("einvoice.answer");

        // Received e-despatches; the inbox sync reads them with the invoices.
        var despatchInbox = app.MapGroup("/api/einvoice/despatch-inbox").RequireFeature(FeatureKeys.EInvoice);

        despatchInbox.MapGet("/", async (ISender sender, CancellationToken ct, IncomingDespatchStatus? status = null,
                string? search = null, int page = 1, int pageSize = 20, DateOnly? from = null, DateOnly? to = null) =>
            Results.Ok(await sender.Send(new ListIncomingDespatchesQuery(status, search, page, pageSize,
                TurkeyDateRange.StartUtc(from), TurkeyDateRange.EndUtcExclusive(to)), ct)))
            .RequirePermission("einvoice.read");

        despatchInbox.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new GetIncomingDespatchQuery(id), ct)))
            .RequirePermission("einvoice.read");

        despatchInbox.MapGet("/{id:guid}/lines", async (Guid id, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new GetIncomingDespatchLinesQuery(id), ct)))
            .RequirePermission("einvoice.read");

        despatchInbox.MapGet("/{id:guid}/pdf", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            var file = await sender.Send(new GetIncomingDespatchPdfQuery(id), ct);
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequirePermission("einvoice.read");

        despatchInbox.MapGet("/{id:guid}/xml", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            var file = await sender.Send(new GetIncomingDespatchUblQuery(id), ct);
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequirePermission("einvoice.read");

        despatchInbox.MapPost("/{id:guid}/receipt", async (Guid id, ReceiptAdviceRequest body, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new SendReceiptAdviceCommand(id, body.DeliveredAt, body.Note, body.Lines), ct)))
            .RequirePermission("einvoice.answer");
    }
}

public record RecordPurchaseRequest(Guid? CustomerId, IReadOnlyList<PurchaseLineChoice>? Lines);
public record RejectIncomingInvoiceRequest(string? Reason);

public record ReceiptAdviceRequest(DateTime DeliveredAt, string? Note, IReadOnlyList<ReceiptLineInput>? Lines);

public record CancelEArchiveRequest(string? Reason);

public record BulkDocumentsRequest(IReadOnlyList<Guid>? Ids);
