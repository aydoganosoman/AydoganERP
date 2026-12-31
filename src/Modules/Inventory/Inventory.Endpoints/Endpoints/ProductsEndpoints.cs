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
using Inventory.Application.Features.Products.Queries.GetNextProductCode;
using Inventory.Application.Features.Products.Queries.GetProductById;
using Inventory.Application.Features.Products.Queries.ListProducts;
using Inventory.Application.Features.Products.Queries.LookupProducts;
using Inventory.Application.Features.Products.Queries.ScanProduct;
using Inventory.Application.Features.Warehouses.Queries.GetProductStocksByWarehouse;
using Inventory.Domain.Enums;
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

        products.MapGet("/", async (string? q, bool? isActive, bool? trackSerial, Guid? categoryId,
                ProductType? productType, string? brand, Guid? brandId, string? unitCode, string? stockState, bool? trackLot,
                string? originCountryCode, string? sortBy, ISender sender, CancellationToken ct,
                bool sortDesc = false, int page = 1, int pageSize = 20) =>
            TypedResults.Ok(await sender.Send(new ListProductsQuery(
                q, isActive, trackSerial, page, pageSize, categoryId,
                productType, brand, unitCode, stockState, trackLot, sortBy, sortDesc, brandId, originCountryCode), ct)))
            .RequirePermission("product.read")
            .WithSummary("Ürün ve hizmetleri listele")
            .WithDescription("Ürün/hizmet kartlarını sayfalı olarak listeler. Arama metni (`q`), aktiflik, seri takibi (`trackSerial`), lot takibi (`trackLot`), kategori (`categoryId`), ürün türü (`productType`), marka (`brand` / `brandId`), birim kodu (`unitCode`), menşei ülke kodu (`originCountryCode`) ve stok durumu (`stockState`: `instock`|`outstock`) ile filtrelenebilir; `sortBy` (`sku`, `name`, `brand`, `stockQuantity`, `salesPrice`, `purchasePrice`, `isActive`) ve `sortDesc` ile sıralanabilir.");

        products.MapGet("/next-code", async (ISender sender, CancellationToken ct, string? prefix = null) =>
            TypedResults.Ok(new NextProductCodeResponse(await sender.Send(new GetNextProductCodeQuery(prefix), ct))))
            .RequirePermission("product.read")
            .WithSummary("Sıradaki stok kodunu öner")
            .WithDescription("Şirketin stok kod sayacına veya verilen öneke (`prefix`) göre kullanılabilecek bir sonraki stok kodunu (SKU) hesaplar.");

        // For invoice and despatch line pickers: active products only, at most 20.
        products.MapGet("/lookup", async (string? q, Guid? priceListId, PriceDirection? direction, string? currency, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new LookupProductsQuery(q, priceListId, direction, currency), ct)))
            .RequirePermission("product.read")
            .WithSummary("Ürün seçim listesi (lookup) getir")
            .WithDescription("Fatura ve irsaliye satır seçicileri için yalnızca aktif ürünleri (en fazla 20 kayıt) birimler, barkodlar ve opsiyonel fiyat listesi/yön/döviz filtresine göre birim bazlı adlandırılmış fiyatlarla (`prices`) döndürür.");

        // A scanned barcode: the product and the unit it belongs to, 404 when no active product has it.
        products.MapGet("/scan", async (string code, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ScanProductQuery(code), ct)))
            .RequirePermission("product.read")
            .WithSummary("Barkod okutarak ürün bul")
            .WithDescription("Okutulan barkoda (`code`) karşılık gelen aktif ürünü ve barkodun ait olduğu birimi döndürür. Eşleşen aktif ürün yoksa `404 Not Found` döner.");

        products.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetProductByIdQuery(id), ct)))
            .RequirePermission("product.read")
            .WithSummary("Ürün detayını getir")
            .WithDescription("Kimliği (`id`) verilen ürün/hizmet kartının birimler, barkodlar, fiyat ve stok ayarları dahil tüm detaylarını döndürür.");

        products.MapGet("/{id:guid}/stocks", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetProductStocksByWarehouseQuery(id), ct)))
            .RequireAnyPermission("product.read", "inventory.warehouses.read", "inventory.reports.read")
            .WithSummary("Ürünün depo bazlı stoklarını getir")
            .WithDescription("Belirtilen ürünün tüm depolardaki mevcut miktar, rezerve ve kullanılabilir stok dağılımını döndürür.");

        products.MapPost("/", async (CreateProductCommand command, ISender sender, CancellationToken ct) =>
        {
            var product = await sender.Send(command, ct);
            return TypedResults.Created($"/api/products/{product.Id}", product);
        }).RequirePermission("product.create")
            .WithSummary("Yeni ürün veya hizmet kartı oluştur")
            .WithDescription("Kod, ad, birim, KDV, fiyat, barkod ve stok takip tercihleriyle yeni bir ürün veya hizmet kartı kaydeder.");

        products.MapPut("/{id:guid}", async (Guid id, UpdateProductCommand command, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequirePermission("product.update")
            .WithSummary("Ürün kartını güncelle")
            .WithDescription("Belirtilen ürün/hizmet kartının tanım, fiyat, birim, barkod ve stok takip bilgilerini günceller.");

        // ── Product Images ───────────────────────────────────────────
        products.MapGet("/{productId:guid}/images", async (Guid productId, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListProductImagesQuery(productId), ct)))
            .RequirePermission("product.read")
            .WithSummary("Ürün görsellerini listele")
            .WithDescription("Belirtilen ürüne yüklenmiş görsellerin üst verilerini ve birincil (kapak) görsel durumunu döndürür.");

        products.MapPost("/{productId:guid}/images", async (Guid productId, IFormFile file, ISender sender, CancellationToken ct) =>
        {
            await using var stream = file.OpenReadStream();
            var image = await sender.Send(
                new UploadProductImageCommand(productId, stream, file.FileName, file.ContentType, file.Length),
                ct);
            return TypedResults.Created($"/api/products/{productId}/images/{image.Id}", image);
        })
        .RequirePermission("product.update")
        .DisableAntiforgery()
        .WithSummary("Ürün görseli yükle")
        .WithDescription("`multipart/form-data` ile ürüne yeni görsel yükler ve MinIO depolamasına kaydeder.");

        products.MapGet("/{productId:guid}/images/{imageId:guid}", async (
            Guid productId, Guid imageId, HttpContext httpContext, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new DownloadProductImageQuery(productId, imageId), ct);
            return StoredFileHttpResults.FromDownload(httpContext, result.File, result.Meta.OriginalFileName, inline: true);
        }).RequirePermission("product.read")
            .Produces<byte[]>(StatusCodes.Status200OK, contentType: "application/octet-stream")
            .WithSummary("Ürün görselini görüntüle veya indir")
            .WithDescription("Belirtilen ürün görselinin ikili dosya içeriğini `inline` olarak döndürür.");

        products.MapPatch("/{productId:guid}/images/{imageId:guid}/primary", async (
            Guid productId, Guid imageId, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new SetPrimaryProductImageCommand(productId, imageId), ct)))
            .RequirePermission("product.update")
            .WithSummary("Birincil ürün görselini belirle")
            .WithDescription("Belirtilen görseli ürünün ana/kapak görseli olarak işaretler.");

        products.MapDelete("/{productId:guid}/images/{imageId:guid}", async (
            Guid productId, Guid imageId, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new DeleteProductImageCommand(productId, imageId), ct);
            return TypedResults.NoContent();
        }).RequirePermission("product.update")
            .WithSummary("Ürün görselini sil")
            .WithDescription("Belirtilen ürün görselinin kaydını ve depolama dosyasını kaldırır.");
    }
}

public sealed record NextProductCodeResponse(string Code);
