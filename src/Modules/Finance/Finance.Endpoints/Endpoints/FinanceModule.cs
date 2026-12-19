using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using BuildingBlocks.Domain.Common;
using Carter;
using Finance.Application.Classification;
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
        // status, eDocumentStatus, documentType, scenario, kind, currency, minTotal/maxTotal, categoryId, folderId and
        // tagIds (comma-separated; any of them).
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

        // Category, folder and tags: internal, so they change on an issued or cancelled invoice too.
        group.MapPut("/{id:guid}/classification", async (Guid id, ClassificationRequest body, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new SetInvoiceClassificationCommand(id, body.CategoryId, body.FolderId, body.TagIds), ct)))
            .RequirePermission("finance.update");

        // Classifies up to 200 selected invoices at once.
        group.MapPost("/classify", async (BulkClassificationRequest body, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(body.ToCommand(ClassifiedDocumentKind.Invoice), ct)))
            .RequirePermission("finance.update");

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

        group.MapPost("/{id:guid}/stock", async (Guid id, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new CompleteInvoiceStockCommand(id), ct)))
            .RequirePermission("finance.update");

        group.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new CancelInvoiceCommand(id), ct);
            return Results.NoContent();
        }).RequirePermission("finance.update");

        // Despatch advices (e-irsaliye): drafts are edited, issued ones are sent by the e-document module.
        var despatches = app.MapGroup("/api/finance/despatches");

        // tagIds is comma-separated; a despatch with any of them matches.
        despatches.MapGet("/", async (ISender sender, CancellationToken ct, int page = 1, int pageSize = 20,
                DespatchStatus? status = null, string? search = null, DateOnly? from = null, DateOnly? to = null,
                bool? invoiced = null, Guid? categoryId = null, Guid? folderId = null, string? tagIds = null) =>
            Results.Ok(await sender.Send(new ListDespatchesQuery(page, pageSize, status, search, from, to, invoiced, categoryId,
                folderId, Classifications.ParseIds(tagIds, "tagIds")), ct)))
            .RequirePermission("finance.read");

        despatches.MapPut("/{id:guid}/classification", async (Guid id, ClassificationRequest body, ISender sender,
                CancellationToken ct) =>
            Results.Ok(await sender.Send(new SetDespatchClassificationCommand(id, body.CategoryId, body.FolderId, body.TagIds), ct)))
            .RequirePermission("finance.update");

        despatches.MapPost("/classify", async (BulkClassificationRequest body, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(body.ToCommand(ClassifiedDocumentKind.Despatch), ct)))
            .RequirePermission("finance.update");

        // The categories (of groups for documents), folders and tags (of tag groups for documents) offered on invoices and
        // despatches, with their paths, passive ones included.
        app.MapGet("/api/finance/classification-options", async (ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new GetDocumentClassificationOptionsQuery(), ct)))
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

        despatches.MapPost("/{id:guid}/stock", async (Guid id, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new CompleteDespatchStockCommand(id), ct)))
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
    decimal? MaxTotal,
    Guid? CategoryId,
    Guid? FolderId,
    string? TagIds)
{
    public InvoiceListFilter ToFilter() =>
        new(InvoiceType ?? Type, From, To, Q, Status, EDocumentStatus, DocumentType, Scenario, Kind, Currency, MinTotal, MaxTotal,
            CategoryId, FolderId, Classifications.ParseIds(TagIds, "tagIds"));
}

public record ClassificationRequest(Guid? CategoryId, Guid? FolderId, IReadOnlyList<Guid>? TagIds);

/// <summary>
/// setCategory / setFolder say whether to change them (a null id then clears it); addTagIds and removeTagIds change the
/// tags and keep the rest.
/// </summary>
public record BulkClassificationRequest(
    IReadOnlyList<Guid> Ids,
    bool SetCategory = false,
    Guid? CategoryId = null,
    bool SetFolder = false,
    Guid? FolderId = null,
    IReadOnlyList<Guid>? AddTagIds = null,
    IReadOnlyList<Guid>? RemoveTagIds = null)
{
    public ClassifyDocumentsCommand ToCommand(ClassifiedDocumentKind kind) =>
        new(kind, Ids ?? [], SetCategory, CategoryId, SetFolder, FolderId, AddTagIds, RemoveTagIds);
}
