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
            .RequireAnyPermission("product.read", "inventory.warehouses.read", "inventory.locations.manage");

        locations.MapPost("/", async (
            Guid warehouseId, CreateWarehouseLocationRequest body, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(
                new CreateWarehouseLocationCommand(warehouseId, body.Code, body.Name, body.Type, body.ParentLocationId, body.Barcode, body.IsPickable),
                ct);
            return TypedResults.Created($"/api/warehouses/{warehouseId}/locations/{result.Id}", result);
        }).RequireAnyPermission("product.update", "inventory.warehouses.manage", "inventory.locations.manage");

        locations.MapPut("/{locationId:guid}", async (
            Guid warehouseId, Guid locationId, UpdateWarehouseLocationRequest body, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(
                new UpdateWarehouseLocationCommand(warehouseId, locationId, body.Name, body.Type, body.ParentLocationId, body.Barcode, body.IsPickable),
                ct)))
            .RequireAnyPermission("product.update", "inventory.warehouses.manage", "inventory.locations.manage");

        locations.MapPost("/{locationId:guid}/toggle-active", async (
            Guid warehouseId, Guid locationId, ToggleWarehouseLocationActiveRequest body, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ToggleWarehouseLocationActiveCommand(warehouseId, locationId, body.IsActive), ct)))
            .RequireAnyPermission("product.update", "inventory.warehouses.manage", "inventory.locations.manage");
    }
}

public record CreateWarehouseLocationRequest(
    string Code,
    string Name,
    LocationType Type = LocationType.Standard,
    Guid? ParentLocationId = null,
    string? Barcode = null,
    bool IsPickable = true);

public record UpdateWarehouseLocationRequest(
    string Name,
    LocationType Type = LocationType.Standard,
    Guid? ParentLocationId = null,
    string? Barcode = null,
    bool IsPickable = true);

public record ToggleWarehouseLocationActiveRequest(bool IsActive);
