using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.StockMovements;

public record ListStockMovementsQuery(Guid? ProductId = null, int Page = 1, int PageSize = 50)
    : IRequest<IReadOnlyList<StockMovementDto>>, IInventoryRequest;

public class ListStockMovementsHandler(IInventoryDbContext db) : IRequestHandler<ListStockMovementsQuery, IReadOnlyList<StockMovementDto>>
{
    public async Task<IReadOnlyList<StockMovementDto>> Handle(ListStockMovementsQuery request, CancellationToken cancellationToken)
    {
        var query = db.StockMovements.AsNoTracking();

        if (request.ProductId.HasValue)
            query = query.Where(sm => sm.ProductId == request.ProductId.Value);

        return await query
            .OrderByDescending(sm => sm.MovedAt)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(sm => new StockMovementDto(sm.Id, sm.ProductId, sm.Quantity,
                sm.MovementType, sm.ReferenceDocument, sm.Notes, sm.MovedAt, sm.UnitCode, sm.UnitQuantity))
            .ToListAsync(cancellationToken);
    }
}
