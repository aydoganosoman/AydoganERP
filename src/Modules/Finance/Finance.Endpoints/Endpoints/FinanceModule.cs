using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using BuildingBlocks.Domain.Common;
using Carter;
using Finance.Application.Despatches;
using Finance.Application.Invoices;
using Finance.Application.Transport;
using Finance.Domain.Entities;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Finance.Endpoints.Endpoints;

public class FinanceModule : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/finance/invoices");

        // Filters: invoiceType (or type), from/to (invoice days, both included), q (number, party, tax number),
        // status, eDocumentStatus, documentType, scenario, kind, currency, minTotal/maxTotal.
        group.MapGet("/", async ([AsParameters] InvoiceListParameters filter, ISender sender, CancellationToken ct,
                int page = 1, int pageSize = 20) =>
            Results.Ok(await sender.Send(new ListInvoicesQuery(filter.ToFilter(), page, pageSize), ct)))
            .RequirePermission("finance.read");

        // The same filters, every matching invoice, as CSV for Excel.
        group.MapGet("/export", async ([AsParameters] InvoiceListParameters filter, ISender sender, CancellationToken ct) =>
        {
            var file = await sender.Send(new ExportInvoicesQuery(filter.ToFilter()), ct);
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequirePermission("finance.read");

        group.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new GetInvoiceByIdQuery(id), ct)))
            .RequirePermission("finance.read");

        // What an outgoing draft would be numbered if issued now; nothing is taken.
        group.MapGet("/next-number", async (ISender sender, CancellationToken ct, InvoiceType invoiceType = InvoiceType.Outgoing,
                EDocumentType documentType = EDocumentType.EInvoice, Guid? seriesId = null, DateTime? invoiceDate = null) =>
            Results.Ok(await sender.Send(new GetNextInvoiceNumberQuery(invoiceType, documentType, seriesId, invoiceDate), ct)))
            .RequirePermission("finance.read");

        group.MapPost("/", async (CreateInvoiceCommand command, ISender sender, CancellationToken ct) =>
        {
            var invoice = await sender.Send(command, ct);
            return Results.Created($"/api/finance/invoices/{invoice.Id}", invoice);
        }).RequirePermission("finance.create");

        group.MapPut("/{id:guid}", async (Guid id, UpdateInvoiceCommand command, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequirePermission("finance.update");

        // The body is optional: only incoming invoices carry the supplier's number.
        group.MapPost("/{id:guid}/issue", async (Guid id, [FromBody] IssueInvoiceRequest? body, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new IssueInvoiceCommand(id, body?.DocumentNumber), ct)))
            .RequirePermission("finance.update");

        group.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new CancelInvoiceCommand(id), ct);
            return Results.NoContent();
        }).RequirePermission("finance.update");

        // Despatch advices (e-irsaliye): drafts are edited, issued ones are sent by the e-document module.
        var despatches = app.MapGroup("/api/finance/despatches");

        despatches.MapGet("/", async (ISender sender, CancellationToken ct, int page = 1, int pageSize = 20,
                DespatchStatus? status = null, string? search = null, DateOnly? from = null, DateOnly? to = null,
                bool? invoiced = null) =>
            Results.Ok(await sender.Send(new ListDespatchesQuery(page, pageSize, status, search, from, to, invoiced), ct)))
            .RequirePermission("finance.read");

        // Bills the selected issued despatches of one receiver on a new sales invoice draft.
        despatches.MapPost("/invoice", async (InvoiceDespatchesCommand command, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command, ct);
            return Results.Created($"/api/finance/invoices/{result.InvoiceId}", result);
        }).RequirePermission("finance.create");

        despatches.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new GetDespatchByIdQuery(id), ct)))
            .RequirePermission("finance.read");

        despatches.MapPost("/", async (CreateDespatchCommand command, ISender sender, CancellationToken ct) =>
        {
            var despatch = await sender.Send(command, ct);
            return Results.Created($"/api/finance/despatches/{despatch.Id}", despatch);
        }).RequirePermission("finance.create");

        despatches.MapPut("/{id:guid}", async (Guid id, UpdateDespatchCommand command, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequirePermission("finance.update");

        despatches.MapPost("/{id:guid}/issue", async (Guid id, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new IssueDespatchCommand(id), ct)))
            .RequirePermission("finance.update");

        despatches.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new DeleteDespatchCommand(id), ct);
            return Results.NoContent();
        }).RequirePermission("finance.update");

        // The company's saved drivers and vehicles, offered on despatches.
        var drivers = app.MapGroup("/api/finance/drivers");

        drivers.MapGet("/", async (ISender sender, CancellationToken ct, bool activeOnly = false) =>
            Results.Ok(await sender.Send(new ListDriversQuery(activeOnly), ct)))
            .RequirePermission("finance.read");

        drivers.MapPost("/", async (CreateDriverCommand command, ISender sender, CancellationToken ct) =>
        {
            var driver = await sender.Send(command, ct);
            return Results.Created($"/api/finance/drivers/{driver.Id}", driver);
        }).RequirePermission("finance.create");

        drivers.MapPut("/{id:guid}", async (Guid id, UpdateDriverCommand command, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequirePermission("finance.update");

        drivers.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new DeleteDriverCommand(id), ct);
            return Results.NoContent();
        }).RequirePermission("finance.update");

        var vehicles = app.MapGroup("/api/finance/vehicles");

        vehicles.MapGet("/", async (ISender sender, CancellationToken ct, bool activeOnly = false, VehicleKind? kind = null) =>
            Results.Ok(await sender.Send(new ListVehiclesQuery(activeOnly, kind), ct)))
            .RequirePermission("finance.read");

        vehicles.MapPost("/", async (CreateVehicleCommand command, ISender sender, CancellationToken ct) =>
        {
            var vehicle = await sender.Send(command, ct);
            return Results.Created($"/api/finance/vehicles/{vehicle.Id}", vehicle);
        }).RequirePermission("finance.create");

        vehicles.MapPut("/{id:guid}", async (Guid id, UpdateVehicleCommand command, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequirePermission("finance.update");

        vehicles.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new DeleteVehicleCommand(id), ct);
            return Results.NoContent();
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
    CurrencyCode? Currency,
    decimal? MinTotal,
    decimal? MaxTotal)
{
    public InvoiceListFilter ToFilter() =>
        new(InvoiceType ?? Type, From, To, Q, Status, EDocumentStatus, DocumentType, Scenario, Kind, Currency, MinTotal, MaxTotal);
}
