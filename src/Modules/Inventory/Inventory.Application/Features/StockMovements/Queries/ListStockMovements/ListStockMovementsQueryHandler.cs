using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockMovements.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.StockMovements.Queries.ListStockMovements;

public class ListStockMovementsQueryHandler(IInventoryDbContext db)
    : IQueryHandler<ListStockMovementsQuery, IReadOnlyList<StockMovementDto>>
{
    public async Task<IReadOnlyList<StockMovementDto>> Handle(ListStockMovementsQuery request, CancellationToken cancellationToken)
    {
        var query = db.StockMovements.AsNoTracking();

        if (request.ProductId.HasValue)
            query = query.Where(sm => sm.ProductId == request.ProductId.Value);

        if (request.WarehouseId.HasValue)
            query = query.Where(sm => sm.WarehouseId == request.WarehouseId.Value);

        if (request.MovementType.HasValue)
            query = query.Where(sm => sm.MovementType == request.MovementType.Value);

        if (request.From.HasValue)
            query = query.Where(sm => sm.MovedAt >= DateTime.SpecifyKind(request.From.Value, DateTimeKind.Utc));

        if (request.To.HasValue)
            query = query.Where(sm => sm.MovedAt <= DateTime.SpecifyKind(request.To.Value, DateTimeKind.Utc));

        if (request.VoucherId.HasValue)
            query = query.Where(sm => sm.VoucherId == request.VoucherId.Value);

        if (request.BranchId.HasValue)
            query = query.Where(sm => sm.BranchId == request.BranchId.Value);

        return await (
            from sm in query
            join b in db.BranchSnapshots.AsNoTracking() on sm.BranchId equals b.Id into branches
            from branch in branches.DefaultIfEmpty()
            orderby sm.MovedAt descending
            select new StockMovementDto(
                sm.Id, sm.ProductId, sm.Quantity, sm.MovementType, sm.ReferenceDocument, sm.Notes, sm.MovedAt,
                sm.UnitCode, sm.UnitQuantity, sm.WarehouseId, sm.CounterWarehouseId, sm.VoucherId,
                sm.UnitCost, sm.ReasonCode, sm.BalanceAfter, sm.LocationId, sm.LotId, sm.SerialNumber,
                sm.BranchId,
                branch != null ? branch.Code : null,
                branch != null ? branch.Name : null))
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);
    }
}
