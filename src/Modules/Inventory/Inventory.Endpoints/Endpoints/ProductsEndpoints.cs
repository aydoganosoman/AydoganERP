using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Infrastructure.Security;
using BuildingBlocks.Infrastructure.Storage;
using Carter;
using Inventory.Application.Features.ProductImages.Commands.DeleteProductImage;
using Inventory.Application.Features.ProductImages.Commands.SetPrimaryProductImage;
using Inventory.Application.Features.ProductImages.Commands.UploadProductImage;
using Inventory.Application.Features.ProductImages.Queries.DownloadProductImage;
using Inventory.Application.Features.ProductImages.Queries.ListProductImages;
using Inventory.Application.Features.Products.Commands.CreateProduct;
using Inventory.Application.Features.Products.Commands.UpdateProduct;
using Inventory.Application.Features.Products.Queries.GetProductById;
using Inventory.Application.Features.Products.Queries.ListProducts;
using Inventory.Application.Features.Products.Queries.LookupProducts;
using Inventory.Application.Features.Products.Queries.ScanProduct;
using Inventory.Application.Features.Warehouses.Queries.GetProductStocksByWarehouse;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Inventory.Endpoints.Endpoints;

public class ProductsEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var products = app.MapGroup("/api/products")
            .RequireFeature(FeatureKeys.Inventory)
            .WithTags("Inventory - Products");

        products.MapGet("/", async (string? q, bool? isActive, bool? trackSerial, Guid? categoryId, ISender sender, CancellationToken ct,
                int page = 1, int pageSize = 20) =>
            TypedResults.Ok(await sender.Send(new ListProductsQuery(q, isActive, trackSerial, page, pageSize, categoryId), ct)))
            .RequirePermission("product.read");

        // For invoice and despatch line pickers: active products only, at most 20.
        products.MapGet("/lookup", async (string? q, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new LookupProductsQuery(q), ct)))
            .RequirePermission("product.read");

        // A scanned barcode: the product and the unit it belongs to, 404 when no active product has it.
        products.MapGet("/scan", async (string code, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ScanProductQuery(code), ct)))
            .RequirePermission("product.read");

        products.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetProductByIdQuery(id), ct)))
            .RequirePermission("product.read");

        products.MapGet("/{id:guid}/stocks", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetProductStocksByWarehouseQuery(id), ct)))
            .RequireAnyPermission("product.read", "inventory.warehouses.read", "inventory.reports.read");

        products.MapPost("/", async (CreateProductCommand command, ISender sender, CancellationToken ct) =>
        {
            var product = await sender.Send(command, ct);
            return TypedResults.Created($"/api/products/{product.Id}", product);
        }).RequirePermission("product.create");

        products.MapPut("/{id:guid}", async (Guid id, UpdateProductCommand command, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequirePermission("product.update");

        // ── Product Images ───────────────────────────────────────────
        products.MapGet("/{productId:guid}/images", async (Guid productId, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListProductImagesQuery(productId), ct)))
            .RequirePermission("product.read");

        products.MapPost("/{productId:guid}/images", async (Guid productId, IFormFile file, ISender sender, CancellationToken ct) =>
        {
            await using var stream = file.OpenReadStream();
            var image = await sender.Send(
                new UploadProductImageCommand(productId, stream, file.FileName, file.ContentType, file.Length),
                ct);
            return TypedResults.Created($"/api/products/{productId}/images/{image.Id}", image);
        })
        .RequirePermission("product.update")
        .DisableAntiforgery();

        products.MapGet("/{productId:guid}/images/{imageId:guid}", async (
            Guid productId, Guid imageId, HttpContext httpContext, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new DownloadProductImageQuery(productId, imageId), ct);
            return StoredFileHttpResults.FromDownload(httpContext, result.File, result.Meta.OriginalFileName, inline: true);
        }).RequirePermission("product.read")
            .Produces<byte[]>(StatusCodes.Status200OK, contentType: "application/octet-stream");

        products.MapPatch("/{productId:guid}/images/{imageId:guid}/primary", async (
            Guid productId, Guid imageId, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new SetPrimaryProductImageCommand(productId, imageId), ct)))
            .RequirePermission("product.update");

        products.MapDelete("/{productId:guid}/images/{imageId:guid}", async (
            Guid productId, Guid imageId, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new DeleteProductImageCommand(productId, imageId), ct);
            return TypedResults.NoContent();
        }).RequirePermission("product.update");
    }
}
