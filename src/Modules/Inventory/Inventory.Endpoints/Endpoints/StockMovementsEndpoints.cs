using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Inventory.Application.Features.StockMovements.Commands.CreateStockMovement;
using Inventory.Application.Features.StockMovements.Queries.ListStockMovements;
using Inventory.Domain.Entities;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Inventory.Domain.Enums;

namespace Inventory.Endpoints.Endpoints;

public class StockMovementsEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var movements = app.MapGroup("/api/stock-movements")
            .RequireFeature(FeatureKeys.Inventory)
            .WithTags("Inventory - Stock Movements");

        // Paging is optional: a plain GET returns the first page.
        movements.MapGet("/", async (
            Guid? productId, int? page, int? pageSize,
            Guid? warehouseId, StockMovementType? movementType, DateTime? from, DateTime? to, Guid? voucherId,
            ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(
                new ListStockMovementsQuery(productId, page is > 0 ? page.Value : 1, pageSize is > 0 ? pageSize.Value : 50,
                    warehouseId, movementType, from, to, voucherId), ct)))
            .RequireAnyPermission("product.read", "inventory.movements.read");

        movements.MapPost("/", async (CreateStockMovementCommand command, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command, ct);
            return TypedResults.Created($"/api/stock-movements/{result.Id}", result);
        }).RequireAnyPermission("product.update", "inventory.movements.create");
    }
}
