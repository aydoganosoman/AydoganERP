using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using EInvoice.Abstractions;
using EInvoice.Application.Features.Submissions.Commands.BulkSendInvoices;
using EInvoice.Application.Features.Submissions.Commands.CancelEArchive;
using EInvoice.Application.Features.Submissions.Commands.RefreshDespatchAnswers;
using EInvoice.Application.Features.Submissions.Commands.RefreshSubmission;
using EInvoice.Application.Features.Submissions.Commands.RetrySubmission;
using EInvoice.Application.Features.Submissions.Commands.SendDespatch;
using EInvoice.Application.Features.Submissions.Commands.SendInvoice;
using EInvoice.Application.Features.Submissions.Dtos;
using EInvoice.Application.Features.Submissions.Queries.BulkDocumentPdf;
using EInvoice.Application.Features.Submissions.Queries.FindTaxpayer;
using EInvoice.Application.Features.Submissions.Queries.GetDespatchAnswers;
using EInvoice.Application.Features.Submissions.Queries.GetDocumentPdf;
using EInvoice.Application.Features.Submissions.Queries.GetSubmission;
using EInvoice.Application.Features.Submissions.Queries.ListSubmissions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

namespace EInvoice.Endpoints;

public class SubmissionsEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var invoices = app.MapGroup("/api/einvoice/invoices/{invoiceId:guid}")
            .RequireFeature(FeatureKeys.EInvoice)
            .WithTags("EInvoice - Submissions");

        // Sending runs in the background; the answer is the queued submission.
        invoices.MapPost("/send", async (Guid invoiceId, ISender sender, CancellationToken ct) =>
        {
            var submission = await sender.Send(new SendInvoiceCommand(invoiceId), ct);
            return TypedResults.Accepted($"/api/einvoice/invoices/{invoiceId}", submission);
        }).RequirePermission("einvoice.send");

        invoices.MapPost("/retry", async (Guid invoiceId, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new RetrySubmissionCommand(invoiceId), ct)))
            .RequirePermission("einvoice.send");

        invoices.MapGet("/", async Task<Results<Ok<SubmissionDto>, NoContent>> (Guid invoiceId, ISender sender, CancellationToken ct) =>
            await sender.Send(new GetSubmissionQuery(invoiceId), ct) is { } submission
                ? TypedResults.Ok(submission)
                : TypedResults.NoContent())
            .RequirePermission("einvoice.read");

        invoices.MapPost("/refresh", async (Guid invoiceId, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new RefreshSubmissionCommand(invoiceId), ct)))
            .RequirePermission("einvoice.read");

        invoices.MapPost("/cancel", async (Guid invoiceId, CancelEArchiveRequest? body, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new CancelEArchiveCommand(invoiceId, body?.Reason), ct)))
            .RequirePermission("einvoice.send");

        invoices.MapGet("/pdf", async (Guid invoiceId, ISender sender, CancellationToken ct) =>
        {
            var file = await sender.Send(new GetDocumentPdfQuery(invoiceId), ct);
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequirePermission("einvoice.read")
            .Produces<byte[]>(StatusCodes.Status200OK, contentType: "application/pdf");

        // E-despatch advices (e-irsaliye) go through the same queue; their submission is keyed by the despatch's id.
        var despatches = app.MapGroup("/api/einvoice/despatches/{despatchId:guid}")
            .RequireFeature(FeatureKeys.EInvoice)
            .WithTags("EInvoice - Submissions");

        despatches.MapPost("/send", async (Guid despatchId, ISender sender, CancellationToken ct) =>
        {
            var submission = await sender.Send(new SendDespatchCommand(despatchId), ct);
            return TypedResults.Accepted($"/api/einvoice/despatches/{despatchId}", submission);
        }).RequirePermission("einvoice.send");

        despatches.MapPost("/retry", async (Guid despatchId, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new RetrySubmissionCommand(despatchId), ct)))
            .RequirePermission("einvoice.send");

        despatches.MapGet("/", async Task<Results<Ok<SubmissionDto>, NoContent>> (Guid despatchId, ISender sender, CancellationToken ct) =>
            await sender.Send(new GetSubmissionQuery(despatchId), ct) is { } submission
                ? TypedResults.Ok(submission)
                : TypedResults.NoContent())
            .RequirePermission("einvoice.read");

        despatches.MapPost("/refresh", async (Guid despatchId, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new RefreshSubmissionCommand(despatchId), ct)))
            .RequirePermission("einvoice.read");

        despatches.MapGet("/pdf", async (Guid despatchId, ISender sender, CancellationToken ct) =>
        {
            var file = await sender.Send(new GetDocumentPdfQuery(despatchId), ct);
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequirePermission("einvoice.read")
            .Produces<byte[]>(StatusCodes.Status200OK, contentType: "application/pdf");

        // The receiver's answer (irsaliye yanıtı): GET shows what is kept, refresh asks the integrator again.
        despatches.MapGet("/answers", async (Guid despatchId, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetDespatchAnswersQuery(despatchId), ct)))
            .RequirePermission("einvoice.read");

        despatches.MapPost("/answers/refresh", async (Guid despatchId, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new RefreshDespatchAnswersCommand(despatchId), ct)))
            .RequirePermission("einvoice.read");

        // Selected invoices at once; each is queued or skipped on its own, with the reason.
        app.MapPost("/api/einvoice/invoices/bulk-send", async (BulkDocumentsRequest body, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new BulkSendInvoicesCommand(body.Ids ?? []), ct)))
            .RequirePermission("einvoice.send")
            .WithTags("EInvoice - Submissions");

        // The PDFs of the selected sent documents (invoices or despatches) in one zip.
        app.MapPost("/api/einvoice/documents/bulk-pdf", async (BulkDocumentsRequest body, ISender sender, CancellationToken ct) =>
        {
            var file = await sender.Send(new BulkDocumentPdfQuery(body.Ids ?? []), ct);
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequirePermission("einvoice.read")
            .Produces<byte[]>(StatusCodes.Status200OK, contentType: "application/zip")
            .WithTags("EInvoice - Submissions");

        // from/to are queue days in Turkey's calendar, both included; search matches the number or the receiver;
        // status is one status or several separated by commas (e.g. 6,5 for failed or rejected).
        app.MapGet("/api/einvoice/submissions", async (ISender sender, CancellationToken ct,
                string? status = null, int page = 1, int pageSize = 20, DateOnly? from = null, DateOnly? to = null,
                string? search = null) =>
            TypedResults.Ok(await sender.Send(new ListSubmissionsQuery(ListSubmissionsQuery.ParseStatuses(status), page, pageSize, from,
                to, search), ct)))
            .RequirePermission("einvoice.read")
            .WithTags("EInvoice - Submissions");

        app.MapGet("/api/einvoice/taxpayers/{taxNumber}", async Task<Results<Ok<TaxpayerInfo>, NoContent>> (string taxNumber, ISender sender, CancellationToken ct) =>
            await sender.Send(new FindTaxpayerQuery(taxNumber), ct) is { } taxpayer
                ? TypedResults.Ok(taxpayer)
                : TypedResults.NoContent())
            .RequirePermission("einvoice.read")
            .WithTags("EInvoice - Submissions");
    }
}

public record CancelEArchiveRequest(string? Reason);

public record BulkDocumentsRequest(IReadOnlyList<Guid>? Ids);
