using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Inventory.Application.Features.StockLots.Commands.CreateStockLot;
using Inventory.Application.Features.StockLots.Commands.UpdateStockLot;
using Inventory.Application.Features.StockLots.Queries.ListStockLots;
using Inventory.Application.Features.StockLots.Queries.SuggestLotAllocation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Inventory.Domain.Enums;

namespace Inventory.Endpoints.Endpoints;

public class StockLotsEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var lots = app.MapGroup("/api/stock-lots")
            .RequireFeature(FeatureKeys.InventorySerialTracking)
            .WithTags("Inventory - Stock Lots");

        lots.MapGet("/", async (
            Guid? warehouseId, Guid? productId, Guid? locationId, bool? nonZeroOnly,
            int? expiringWithinDays, bool? includeExpired, string? q, int? page, int? pageSize,
            ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(
                new ListStockLotsQuery(warehouseId, productId, locationId, nonZeroOnly,
                    expiringWithinDays, includeExpired ?? true, q,
                    page is > 0 ? page.Value : 1, pageSize is > 0 ? pageSize.Value : 50), ct)))
            .RequireAnyPermission("product.read", "inventory.warehouses.read", "inventory.lots.manage");

        lots.MapGet("/suggest-allocation", async (
            Guid warehouseId, Guid productId, decimal quantity, LotAllocationStrategy? strategy,
            ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(
                new SuggestLotAllocationQuery(warehouseId, productId, quantity, strategy ?? LotAllocationStrategy.Fefo), ct)))
            .RequireAnyPermission("product.read", "inventory.warehouses.read", "inventory.lots.manage");

        lots.MapPost("/", async (CreateStockLotCommand command, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command, ct);
            return TypedResults.Created($"/api/stock-lots/{result.Id}", result);
        }).RequireAnyPermission("product.update", "inventory.lots.manage");

        lots.MapPut("/{id:guid}", async (Guid id, UpdateStockLotCommand command, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequireAnyPermission("product.update", "inventory.lots.manage");
    }
}
