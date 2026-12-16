using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using Carter;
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
        var invoices = app.MapGroup("/api/einvoice/invoices/{invoiceId:guid}");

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
            Results.Ok(await sender.Send(new GetSubmissionQuery(invoiceId), ct)))
            .RequirePermission("einvoice.read");

        invoices.MapPost("/refresh", async (Guid invoiceId, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new RefreshSubmissionCommand(invoiceId), ct)))
            .RequirePermission("einvoice.read");

        invoices.MapGet("/pdf", async (Guid invoiceId, ISender sender, CancellationToken ct) =>
        {
            var file = await sender.Send(new GetDocumentPdfQuery(invoiceId), ct);
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequirePermission("einvoice.read");

        app.MapGet("/api/einvoice/submissions", async (ISender sender, CancellationToken ct,
                SubmissionStatus? status = null, int page = 1, int pageSize = 20) =>
            Results.Ok(await sender.Send(new ListSubmissionsQuery(status, page, pageSize), ct)))
            .RequirePermission("einvoice.read");

        app.MapGet("/api/einvoice/taxpayers/{taxNumber}", async (string taxNumber, ISender sender, CancellationToken ct) =>
            await sender.Send(new FindTaxpayerQuery(taxNumber), ct) is { } taxpayer ? Results.Ok(taxpayer) : Results.NotFound())
            .RequirePermission("einvoice.read");
    }
}
