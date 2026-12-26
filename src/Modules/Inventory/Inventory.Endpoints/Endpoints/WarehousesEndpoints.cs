using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Inventory.Application.Features.Warehouses.Commands.CreateWarehouse;
using Inventory.Application.Features.Warehouses.Commands.SetDefaultWarehouse;
using Inventory.Application.Features.Warehouses.Commands.SetWarehouseStockThresholds;
using Inventory.Application.Features.Warehouses.Commands.ToggleWarehouseActive;
using Inventory.Application.Features.Warehouses.Commands.UpdateWarehouse;
using Inventory.Application.Features.Warehouses.Queries.GetWarehouseById;
using Inventory.Application.Features.Warehouses.Queries.ListTransferTargetWarehouses;
using Inventory.Application.Features.Warehouses.Queries.ListWarehouses;
using Inventory.Application.Features.Warehouses.Queries.ListWarehouseStocks;
using Inventory.Domain.Entities;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Inventory.Domain.Enums;

namespace Inventory.Endpoints.Endpoints;

public class WarehousesEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var warehouses = app.MapGroup("/api/warehouses")
            .RequireFeature(FeatureKeys.Inventory)
            .WithTags("Inventory - Warehouses");

        warehouses.MapGet("/", async (bool? isActive, WarehouseType? type, string? q, Guid? branchId, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListWarehousesQuery(isActive, type, q, branchId), ct)))
            .RequireAnyPermission("product.read", "inventory.warehouses.read")
            .WithSummary("Depoları listele")
            .WithDescription("Aktif şirketin depo tanımlarını döndürür. Aktiflik, depo türü (`type`), şube (`branchId`) ve arama metni (`q`) ile filtrelenebilir.");

        warehouses.MapGet("/transfer-targets", async (string? q, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListTransferTargetWarehousesQuery(q), ct)))
            .RequireAnyPermission("product.read", "inventory.warehouses.read", "inventory.transfers.manage")
            .WithSummary("Transfer hedef depolarını listele")
            .WithDescription("Şubeler arası stok transferinde hedef seçimi için şirketin tüm aktif depolarını (şube bilgisiyle) döndürür.");

        warehouses.MapGet("/stocks", async (
            Guid? warehouseId, Guid? productId, bool? lowStockOnly, bool? nonZeroOnly, string? q,
            int? page, int? pageSize, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(
                new ListWarehouseStocksQuery(warehouseId, productId, lowStockOnly, nonZeroOnly, q,
                    page is > 0 ? page.Value : 1, pageSize is > 0 ? pageSize.Value : 50),
                ct)))
            .RequireAnyPermission("product.read", "inventory.warehouses.read", "inventory.reports.read")
            .WithSummary("Tüm depo stoklarını listele")
            .WithDescription("Depo ve ürün bazında güncel stok miktarlarını sayfalı olarak listeler. Depo, ürün, kritik stok (`lowStockOnly`), sıfır olmayanlar (`nonZeroOnly`) ve arama ile filtrelenebilir.");

        warehouses.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetWarehouseByIdQuery(id), ct)))
            .RequireAnyPermission("product.read", "inventory.warehouses.read")
            .WithSummary("Depo detayını getir")
            .WithDescription("Kimliği (`id`) verilen deponun adres, tür, varsayılanlık ve aktiflik bilgilerini döndürür.");

        warehouses.MapPost("/", async (CreateWarehouseCommand command, ISender sender, CancellationToken ct) =>
        {
            var warehouse = await sender.Send(command, ct);
            return TypedResults.Created($"/api/warehouses/{warehouse.Id}", warehouse);
        }).RequireAnyPermission("product.update", "inventory.warehouses.manage")
            .WithSummary("Yeni depo oluştur")
            .WithDescription("Kod, ad, depo türü ve konum bilgileriyle yeni bir depo kaydı ekler.");

        warehouses.MapPut("/{id:guid}", async (Guid id, UpdateWarehouseCommand command, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequireAnyPermission("product.update", "inventory.warehouses.manage")
            .WithSummary("Depo bilgilerini güncelle")
            .WithDescription("Belirtilen deponun ad, tür ve adres/açıklama bilgilerini günceller.");

        warehouses.MapPost("/{id:guid}/set-default", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new SetDefaultWarehouseCommand(id), ct)))
            .RequireAnyPermission("product.update", "inventory.warehouses.manage")
            .WithSummary("Varsayılan depoyu ayarla")
            .WithDescription("Belirtilen depoyu aktif şirket için varsayılan işlem deposu olarak işaretler.");

        warehouses.MapPost("/{id:guid}/toggle-active", async (
            Guid id, ToggleWarehouseActiveRequest body, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ToggleWarehouseActiveCommand(id, body.IsActive), ct)))
            .RequireAnyPermission("product.update", "inventory.warehouses.manage")
            .WithSummary("Deponun aktiflik durumunu değiştir")
            .WithDescription("Belirtilen depoyu aktif veya pasif duruma getirir.");

        warehouses.MapGet("/{id:guid}/stocks", async (
            Guid id, Guid? productId, bool? lowStockOnly, bool? nonZeroOnly, string? q,
            int? page, int? pageSize, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(
                new ListWarehouseStocksQuery(id, productId, lowStockOnly, nonZeroOnly, q,
                    page is > 0 ? page.Value : 1, pageSize is > 0 ? pageSize.Value : 50),
                ct)))
            .RequireAnyPermission("product.read", "inventory.warehouses.read", "inventory.reports.read")
            .WithSummary("Belirli deponun stoklarını listele")
            .WithDescription("Seçilen depoya (`id`) ait ürün stok bakiyelerini sayfalı olarak listeler. Ürün, kritik stok, sıfır olmayanlar ve arama ile filtrelenebilir.");

        warehouses.MapPut("/{id:guid}/stocks/{productId:guid}/thresholds", async (
            Guid id, Guid productId, WarehouseStockThresholdsRequest body, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(
                new SetWarehouseStockThresholdsCommand(id, productId, body.MinStockLevel, body.MaxStockLevel), ct)))
            .RequireAnyPermission("product.update", "inventory.warehouses.manage")
            .WithSummary("Depo-ürün stok eşiklerini ayarla")
            .WithDescription("Belirtilen depo ve ürün ikilisi için minimum ve maksimum stok seviyesi uyarı eşiklerini günceller.");
    }
}

public record ToggleWarehouseActiveRequest(bool IsActive);

public record WarehouseStockThresholdsRequest(decimal? MinStockLevel, decimal? MaxStockLevel);
