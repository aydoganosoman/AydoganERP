using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Common.Helpers;
using Inventory.Application.Features.StockReservations.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.StockReservations.Commands.ReleaseStockReservation;

public class ReleaseStockReservationCommandHandler(IInventoryDbContext db)
    : ICommandHandler<ReleaseStockReservationCommand, StockReservationDto>
{
    public async Task<StockReservationDto> Handle(ReleaseStockReservationCommand request, CancellationToken cancellationToken)
    {
        await db.LockDocumentAsync(request.Id, cancellationToken);
        var reservation = await db.StockReservations.FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı stok rezervasyonu bulunamadı.");

        await db.LockWarehouseStocksAsync([reservation.WarehouseId], [reservation.ProductId], cancellationToken);
        var stock = await StockLedgerService.GetOrCreateWarehouseStockAsync(
            db, reservation.WarehouseId, reservation.ProductId, cancellationToken);

        reservation.Release(DateTime.UtcNow, request.Notes);
        stock.AdjustReserved(-reservation.Quantity);
        await db.SaveChangesAsync(cancellationToken);

        return StockReservationDto.From(reservation);
    }
}
