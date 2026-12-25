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

        warehouses.MapGet("/", async (bool? isActive, WarehouseType? type, string? q, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListWarehousesQuery(isActive, type, q), ct)))
            .RequireAnyPermission("product.read", "inventory.warehouses.read");

        warehouses.MapGet("/stocks", async (
            Guid? warehouseId, Guid? productId, bool? lowStockOnly, bool? nonZeroOnly, string? q,
            int? page, int? pageSize, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(
                new ListWarehouseStocksQuery(warehouseId, productId, lowStockOnly, nonZeroOnly, q,
                    page is > 0 ? page.Value : 1, pageSize is > 0 ? pageSize.Value : 50),
                ct)))
            .RequireAnyPermission("product.read", "inventory.warehouses.read", "inventory.reports.read");

        warehouses.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetWarehouseByIdQuery(id), ct)))
            .RequireAnyPermission("product.read", "inventory.warehouses.read");

        warehouses.MapPost("/", async (CreateWarehouseCommand command, ISender sender, CancellationToken ct) =>
        {
            var warehouse = await sender.Send(command, ct);
            return TypedResults.Created($"/api/warehouses/{warehouse.Id}", warehouse);
        }).RequireAnyPermission("product.update", "inventory.warehouses.manage");

        warehouses.MapPut("/{id:guid}", async (Guid id, UpdateWarehouseCommand command, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequireAnyPermission("product.update", "inventory.warehouses.manage");

        warehouses.MapPost("/{id:guid}/set-default", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new SetDefaultWarehouseCommand(id), ct)))
            .RequireAnyPermission("product.update", "inventory.warehouses.manage");

        warehouses.MapPost("/{id:guid}/toggle-active", async (
            Guid id, ToggleWarehouseActiveRequest body, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ToggleWarehouseActiveCommand(id, body.IsActive), ct)))
            .RequireAnyPermission("product.update", "inventory.warehouses.manage");

        warehouses.MapGet("/{id:guid}/stocks", async (
            Guid id, Guid? productId, bool? lowStockOnly, bool? nonZeroOnly, string? q,
            int? page, int? pageSize, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(
                new ListWarehouseStocksQuery(id, productId, lowStockOnly, nonZeroOnly, q,
                    page is > 0 ? page.Value : 1, pageSize is > 0 ? pageSize.Value : 50),
                ct)))
            .RequireAnyPermission("product.read", "inventory.warehouses.read", "inventory.reports.read");

        warehouses.MapPut("/{id:guid}/stocks/{productId:guid}/thresholds", async (
            Guid id, Guid productId, WarehouseStockThresholdsRequest body, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(
                new SetWarehouseStockThresholdsCommand(id, productId, body.MinStockLevel, body.MaxStockLevel), ct)))
            .RequireAnyPermission("product.update", "inventory.warehouses.manage");
    }
}

public record ToggleWarehouseActiveRequest(bool IsActive);

public record WarehouseStockThresholdsRequest(decimal? MinStockLevel, decimal? MaxStockLevel);
