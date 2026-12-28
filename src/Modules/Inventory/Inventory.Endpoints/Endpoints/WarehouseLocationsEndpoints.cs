using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Inventory.Application.Features.WarehouseLocations.Commands.CreateWarehouseLocation;
using Inventory.Application.Features.WarehouseLocations.Commands.ToggleWarehouseLocationActive;
using Inventory.Application.Features.WarehouseLocations.Commands.UpdateWarehouseLocation;
using Inventory.Application.Features.WarehouseLocations.Queries.ListWarehouseLocations;
using Inventory.Domain.Entities;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Inventory.Domain.Enums;

namespace Inventory.Endpoints.Endpoints;

public class WarehouseLocationsEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var locations = app.MapGroup("/api/warehouses/{warehouseId:guid}/locations")
            .RequireFeature(FeatureKeys.Inventory)
            .WithTags("Inventory - Warehouse Locations");

        locations.MapGet("/", async (Guid warehouseId, bool? isActive, string? q, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListWarehouseLocationsQuery(warehouseId, isActive, q), ct)))
            .RequireAnyPermission("product.read", "inventory.warehouses.read", "inventory.locations.manage")
            .WithSummary("Depo raf ve lokasyonlarını listele")
            .WithDescription("Belirtilen depodaki raf/bölge/lokasyon tanımlarını döndürür. Aktiflik (`isActive`) ve arama metni (`q`) ile filtrelenebilir.");

        locations.MapPost("/", async (
            Guid warehouseId, CreateWarehouseLocationRequest body, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(
                new CreateWarehouseLocationCommand(warehouseId, body.Code, body.Name, body.Type, body.ParentLocationId, body.Barcode, body.IsPickable, body.Latitude, body.Longitude),
                ct);
            return TypedResults.Created($"/api/warehouses/{warehouseId}/locations/{result.Id}", result);
        }).RequireAnyPermission("product.update", "inventory.warehouses.manage", "inventory.locations.manage")
            .WithSummary("Depoya yeni lokasyon ekle")
            .WithDescription("Belirtilen depo içinde kod, ad, lokasyon türü, üst lokasyon, barkod ve opsiyonel GPS koordinatlarıyla yeni raf/bölge tanımlar.");

        locations.MapPut("/{locationId:guid}", async (
            Guid warehouseId, Guid locationId, UpdateWarehouseLocationRequest body, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(
                new UpdateWarehouseLocationCommand(warehouseId, locationId, body.Name, body.Type, body.ParentLocationId, body.Barcode, body.IsPickable, body.Latitude, body.Longitude),
                ct)))
            .RequireAnyPermission("product.update", "inventory.warehouses.manage", "inventory.locations.manage")
            .WithSummary("Depo lokasyonunu güncelle")
            .WithDescription("Mevcut bir depo lokasyonunun ad, tür, üst lokasyon, barkod, GPS koordinatları ve toplanabilirlik (`isPickable`) ayarlarını günceller.");

        locations.MapPost("/{locationId:guid}/toggle-active", async (
            Guid warehouseId, Guid locationId, ToggleWarehouseLocationActiveRequest body, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ToggleWarehouseLocationActiveCommand(warehouseId, locationId, body.IsActive), ct)))
            .RequireAnyPermission("product.update", "inventory.warehouses.manage", "inventory.locations.manage")
            .WithSummary("Depo lokasyonunun aktifliğini değiştir")
            .WithDescription("Belirtilen depo raf/lokasyonunu aktif veya pasif duruma getirir.");
    }
}

public record CreateWarehouseLocationRequest(
    string Code,
    string Name,
    LocationType Type = LocationType.Standard,
    Guid? ParentLocationId = null,
    string? Barcode = null,
    bool IsPickable = true,
    decimal? Latitude = null,
    decimal? Longitude = null);

public record UpdateWarehouseLocationRequest(
    string Name,
    LocationType Type = LocationType.Standard,
    Guid? ParentLocationId = null,
    string? Barcode = null,
    bool IsPickable = true,
    decimal? Latitude = null,
    decimal? Longitude = null);

public record ToggleWarehouseLocationActiveRequest(bool IsActive);
