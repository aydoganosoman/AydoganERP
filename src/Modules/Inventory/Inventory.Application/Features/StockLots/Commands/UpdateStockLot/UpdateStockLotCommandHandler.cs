using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Common.Helpers;
using Inventory.Application.Features.StockLots.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.StockLots.Commands.UpdateStockLot;

public class UpdateStockLotCommandHandler(IInventoryDbContext db)
    : ICommandHandler<UpdateStockLotCommand, StockLotDto>
{
    public async Task<StockLotDto> Handle(UpdateStockLotCommand request, CancellationToken cancellationToken)
    {
        var lot = await db.StockLots.FirstOrDefaultAsync(l => l.Id == request.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı lot bulunamadı.");

        if (request.LocationId.HasValue)
        {
            await StockTraceabilityService.ValidateLocationAsync(db, lot.WarehouseId, request.LocationId, cancellationToken);
        }

        lot.UpdateDetails(request.ManufactureDate, request.ExpiryDate, request.LocationId, request.IsQuarantined, request.Notes);
        await db.SaveChangesAsync(cancellationToken);

        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(3));
        return StockLotDto.From(lot, today);
    }
}
