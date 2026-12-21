using BuildingBlocks.Domain.Common;
using BuildingBlocks.Infrastructure.Security;
using BuildingBlocks.Infrastructure.Storage;
using Carter;
using Inventory.Application.Barcodes;
using Inventory.Application.Products;
using Inventory.Barcodes;
using Inventory.Application.SerialInventory;
using Inventory.Application.StockDocuments;
using Inventory.Application.StockMovements;
using BuildingBlocks.Application.Messaging;
using Inventory.Domain.Entities;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Inventory.Endpoints.Endpoints;

public class InventoryModule : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        // ── Products ─────────────────────────────────────────────────
        var products = app.MapGroup("/api/products").RequireFeature(FeatureKeys.Inventory);

        products.MapGet("/", async (string? q, bool? isActive, bool? trackSerial, Guid? categoryId, ISender sender, CancellationToken ct,
                int page = 1, int pageSize = 20) =>
            Results.Ok(await sender.Send(new ListProductsQuery(q, isActive, trackSerial, page, pageSize, categoryId), ct)))
            .RequirePermission("product.read");

        // For invoice and despatch line pickers: active products only, at most 20.
        products.MapGet("/lookup", async (string? q, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new LookupProductsQuery(q), ct)))
            .RequirePermission("product.read");

        // A scanned barcode: the product and the unit it belongs to, 404 when no active product has it.
        products.MapGet("/scan", async (string code, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new ScanProductQuery(code), ct)))
            .RequirePermission("product.read");

        products.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new GetProductByIdQuery(id), ct)))
            .RequirePermission("product.read");

        products.MapPost("/", async (CreateProductCommand command, ISender sender, CancellationToken ct) =>
        {
            var product = await sender.Send(command, ct);
            return Results.Created($"/api/products/{product.Id}", product);
        }).RequirePermission("product.create");

        products.MapPut("/{id:guid}", async (Guid id, UpdateProductCommand command, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequirePermission("product.update");

        // ── Product Images ───────────────────────────────────────────
        products.MapGet("/{productId:guid}/images", async (Guid productId, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new ListProductImagesQuery(productId), ct)))
            .RequirePermission("product.read");

        products.MapPost("/{productId:guid}/images", async (Guid productId, IFormFile file, ISender sender, CancellationToken ct) =>
        {
            await using var stream = file.OpenReadStream();
            var image = await sender.Send(
                new UploadProductImageCommand(productId, stream, file.FileName, file.ContentType, file.Length),
                ct);
            return Results.Created($"/api/products/{productId}/images/{image.Id}", image);
        })
        .RequirePermission("product.update")
        .DisableAntiforgery();

        products.MapGet("/{productId:guid}/images/{imageId:guid}", async (
            Guid productId, Guid imageId, HttpContext httpContext, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new DownloadProductImageQuery(productId, imageId), ct);
            return StoredFileHttpResults.FromDownload(httpContext, result.File, result.Meta.OriginalFileName, inline: true);
        }).RequirePermission("product.read");

        products.MapPatch("/{productId:guid}/images/{imageId:guid}/primary", async (
            Guid productId, Guid imageId, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new SetPrimaryProductImageCommand(productId, imageId), ct)))
            .RequirePermission("product.update");

        products.MapDelete("/{productId:guid}/images/{imageId:guid}", async (
            Guid productId, Guid imageId, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new DeleteProductImageCommand(productId, imageId), ct);
            return Results.NoContent();
        }).RequirePermission("product.update");

        // ── Barcodes ─────────────────────────────────────────────────
        var barcodes = app.MapGroup("/api/barcodes").RequireFeature(FeatureKeys.Inventory);

        // Takes the next free barcode of a kind, e.g. POST /api/barcodes/next?type=Ean13.
        barcodes.MapPost("/next", async (BarcodeType type, string? prefix, int? cartonIndicator, string? fromEan13, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new GenerateBarcodeCommand(type, prefix, cartonIndicator ?? 1, fromEan13), ct)))
            .RequireAnyPermission("product.create", "product.update");

        // The barcode as an SVG picture, for labels and previews.
        barcodes.MapGet("/render", (BarcodeType type, string value, bool? showText, int? moduleWidth, int? height) =>
        {
            var problem = BarcodeKinds.Problem(BarcodeKinds.ToSymbology(type), value);
            if (problem is not null)
                return Results.Problem(problem, statusCode: StatusCodes.Status400BadRequest);

            var options = new BarcodeRenderOptions(
                ModuleWidth: Math.Clamp(moduleWidth ?? 2, 1, 6),
                Height: Math.Clamp(height ?? 80, 20, 400),
                ShowText: showText ?? true
            );
            return Results.Content(BarcodeRenderer.RenderSvg(type, value, options), "image/svg+xml");
        }).RequirePermission("product.read");

        // ── Stock Movements ──────────────────────────────────────────
        var movements = app.MapGroup("/api/stock-movements").RequireFeature(FeatureKeys.Inventory);

        // Paging is optional: a plain GET returns the first page.
        movements.MapGet("/", async (Guid? productId, int? page, int? pageSize, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new ListStockMovementsQuery(productId, page is > 0 ? page.Value : 1, pageSize is > 0 ? pageSize.Value : 50), ct)))
            .RequirePermission("product.read");

        movements.MapPost("/", async (CreateStockMovementCommand command, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command, ct);
            return Results.Created($"/api/stock-movements/{result.Id}", result);
        }).RequirePermission("product.update");

        // ── Stock of documents ───────────────────────────────────────
        // What another module's issued document did to stock; sourceType is Invoice or Despatch.
        var documents = app.MapGroup("/api/stock-documents").RequireFeature(FeatureKeys.Inventory);

        documents.MapGet("/{sourceType}/{sourceId:guid}", async (string sourceType, Guid sourceId, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new GetStockDocumentQuery(sourceType, sourceId), ct)))
            .RequireAnyPermission("product.read", "finance.read");

        documents.MapPost("/{sourceType}/{sourceId:guid}/apply", async (string sourceType, Guid sourceId, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new CompleteStockDocumentCommand(sourceType, sourceId), ct)))
            .RequireAnyPermission("product.update", "finance.update");

        // ── Serial Inventory ─────────────────────────────────────────
        var serials = app.MapGroup("/api/serial-inventory").RequireFeature(FeatureKeys.InventorySerialTracking);

        serials.MapGet("/", async (Guid? productId, SerialStatus? status, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new ListSerialInventoryQuery(productId, status), ct)))
            .RequirePermission("product.read");

        serials.MapGet("/stock", async (Guid? productId, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new ListSerialStockQuery(productId), ct)))
            .RequirePermission("product.read");

        serials.MapPost("/", async (RegisterSerialCommand command, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command, ct);
            return Results.Created($"/api/serial-inventory/{result.Id}", result);
        }).RequirePermission("product.update");

        serials.MapPut("/{id:guid}/status", async (Guid id, UpdateSerialStatusCommand command, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequirePermission("product.update");
    }
}
