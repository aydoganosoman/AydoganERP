using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Common.Helpers;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.StockReservations.Commands.ExpireStockReservations;

public class ExpireStockReservationsCommandHandler(IInventoryDbContext db)
    : ICommandHandler<ExpireStockReservationsCommand, int>
{
    public async Task<int> Handle(ExpireStockReservationsCommand request, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var overdue = await db.StockReservations
            .Where(r => r.Status == StockReservationStatus.Active && r.ExpiresAt.HasValue && r.ExpiresAt.Value <= now)
            .ToListAsync(cancellationToken);

        if (overdue.Count == 0)
        {
            return 0;
        }

        var warehouseIds = overdue.Select(r => r.WarehouseId).Distinct().OrderBy(id => id).ToArray();
        var productIds = overdue.Select(r => r.ProductId).Distinct().OrderBy(id => id).ToArray();
        await db.LockWarehouseStocksAsync(warehouseIds, productIds, cancellationToken);

        foreach (var reservation in overdue)
        {
            var stock = await StockLedgerService.GetOrCreateWarehouseStockAsync(
                db, reservation.WarehouseId, reservation.ProductId, cancellationToken);
            reservation.Expire(now);
            stock.AdjustReserved(-reservation.Quantity);
        }

        await db.SaveChangesAsync(cancellationToken);
        return overdue.Count;
    }
}
