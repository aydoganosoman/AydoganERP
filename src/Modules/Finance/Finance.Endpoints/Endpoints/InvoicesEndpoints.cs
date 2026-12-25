using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Finance.Application.Features.Classification.Common;
using Finance.Application.Features.Invoices.Commands.CancelInvoice;
using Finance.Application.Features.Invoices.Commands.CreateInvoice;
using Finance.Application.Features.Invoices.Commands.IssueInvoice;
using Finance.Application.Features.Invoices.Commands.UpdateInvoice;
using Finance.Application.Features.Invoices.Common;
using Finance.Application.Features.Invoices.Queries.ExportInvoices;
using Finance.Application.Features.Invoices.Queries.GetInvoiceById;
using Finance.Application.Features.Invoices.Queries.GetNextInvoiceNumber;
using Finance.Application.Features.Invoices.Queries.ListInvoices;
using Finance.Domain.Entities;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Finance.Domain.Enums;

namespace Finance.Endpoints.Endpoints;

public class InvoicesEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/finance/invoices")
            .RequireFeature(FeatureKeys.Finance)
            .WithTags("Finance - Invoices");

        // Filters: invoiceType (or type), from/to (invoice days, both included), q (number, party, tax number),
        // status, eDocumentStatus, documentType, scenario, kind, currency, minTotal/maxTotal, categoryId, folderId and
        // tagIds (comma-separated; any of them).
        group.MapGet("/", async ([AsParameters] InvoiceListParameters filter, ISender sender, CancellationToken ct,
                int page = 1, int pageSize = 20) =>
            TypedResults.Ok(await sender.Send(new ListInvoicesQuery(filter.ToFilter(), page, pageSize), ct)))
            .RequirePermission("finance.read");

        // The same filters, every matching invoice, as CSV for Excel.
        group.MapGet("/export", async ([AsParameters] InvoiceListParameters filter, ISender sender, CancellationToken ct) =>
        {
            var file = await sender.Send(new ExportInvoicesQuery(filter.ToFilter()), ct);
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequirePermission("finance.read")
            .Produces<byte[]>(StatusCodes.Status200OK, contentType: "text/csv");

        group.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetInvoiceByIdQuery(id), ct)))
            .RequirePermission("finance.read");

        // What an outgoing draft would be numbered if issued now; nothing is taken.
        group.MapGet("/next-number", async (ISender sender, CancellationToken ct, InvoiceType invoiceType = InvoiceType.Outgoing,
                EDocumentType documentType = EDocumentType.EInvoice, Guid? seriesId = null, DateTime? invoiceDate = null) =>
            TypedResults.Ok(await sender.Send(new GetNextInvoiceNumberQuery(invoiceType, documentType, seriesId, invoiceDate), ct)))
            .RequirePermission("finance.read");

        group.MapPost("/", async (CreateInvoiceCommand command, ISender sender, CancellationToken ct) =>
        {
            var invoice = await sender.Send(command, ct);
            return TypedResults.Created($"/api/finance/invoices/{invoice.Id}", invoice);
        }).RequirePermission("finance.create");

        group.MapPut("/{id:guid}", async (Guid id, UpdateInvoiceCommand command, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequirePermission("finance.update");

        // The body is optional: only incoming invoices carry the supplier's number.
        group.MapPost("/{id:guid}/issue", async (Guid id, [FromBody] IssueInvoiceRequest? body, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new IssueInvoiceCommand(id, body?.DocumentNumber), ct)))
            .RequirePermission("finance.update");

        group.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new CancelInvoiceCommand(id), ct);
            return TypedResults.NoContent();
        }).RequirePermission("finance.update");
    }
}

public record IssueInvoiceRequest(string? DocumentNumber);

/// <summary>The invoice list's query string. <c>type</c> is the older name of <c>invoiceType</c>.</summary>
public record InvoiceListParameters(
    InvoiceType? InvoiceType,
    InvoiceType? Type,
    DateOnly? From,
    DateOnly? To,
    string? Q,
    InvoiceStatus? Status,
    EDocumentFilter? EDocumentStatus,
    EDocumentType? DocumentType,
    InvoiceScenario? Scenario,
    InvoiceKind? Kind,
    string? Currency,
    decimal? MinTotal,
    decimal? MaxTotal,
    Guid? CategoryId,
    Guid? FolderId,
    string? TagIds,
    bool? IsReturn = null)
{
    public InvoiceListFilter ToFilter() =>
        new(InvoiceType ?? Type, From, To, Q, Status, EDocumentStatus, DocumentType, Scenario, Kind, Currency, MinTotal, MaxTotal,
            CategoryId, FolderId, Classifications.ParseIds(TagIds, "tagIds"), IsReturn);
}
