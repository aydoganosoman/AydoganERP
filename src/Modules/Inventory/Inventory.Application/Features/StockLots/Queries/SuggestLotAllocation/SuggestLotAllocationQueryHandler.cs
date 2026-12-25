using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Common.Helpers;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.StockLots.Queries.SuggestLotAllocation;

public class SuggestLotAllocationQueryHandler(IInventoryDbContext db)
    : IQueryHandler<SuggestLotAllocationQuery, LotAllocationPlan>
{
    public async Task<LotAllocationPlan> Handle(SuggestLotAllocationQuery request, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(3));
        var lots = await db.StockLots.AsNoTracking()
            .Where(l => l.WarehouseId == request.WarehouseId && l.ProductId == request.ProductId && l.OnHandQuantity > 0)
            .ToListAsync(cancellationToken);

        return LotAllocationService.Suggest(lots, request.Quantity, request.Strategy, today);
    }
}
