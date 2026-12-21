using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Inventory.Application.Features.StockMovements.Commands.CreateStockMovement;
using Inventory.Application.Features.StockMovements.Queries.ListStockMovements;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Inventory.Endpoints.Endpoints;

public class StockMovementsEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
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
    }
}
