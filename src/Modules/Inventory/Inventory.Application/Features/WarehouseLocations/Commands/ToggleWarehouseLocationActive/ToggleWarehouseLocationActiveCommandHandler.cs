using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.WarehouseLocations.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.WarehouseLocations.Commands.ToggleWarehouseLocationActive;

public class ToggleWarehouseLocationActiveCommandHandler(IInventoryDbContext db)
    : ICommandHandler<ToggleWarehouseLocationActiveCommand, WarehouseLocationDto>
{
    public async Task<WarehouseLocationDto> Handle(ToggleWarehouseLocationActiveCommand request, CancellationToken cancellationToken)
    {
        var location = await db.WarehouseLocations
            .FirstOrDefaultAsync(l => l.Id == request.LocationId && l.WarehouseId == request.WarehouseId, cancellationToken)
            ?? throw new KeyNotFoundException($"{request.LocationId} numaralı lokasyon bulunamadı.");

        if (request.IsActive)
        {
            location.Activate();
        }
        else
        {
            var hasActiveChildren = await db.WarehouseLocations.AnyAsync(
                l => l.ParentLocationId == location.Id && l.IsActive, cancellationToken);
            Guard.Against(hasActiveChildren, $"'{location.Code}' lokasyonunun aktif alt lokasyonları bulunduğu için pasife alınamaz.");

            var hasLots = await db.StockLots.AnyAsync(
                l => l.LocationId == location.Id && l.OnHandQuantity > 0, cancellationToken);
            Guard.Against(hasLots, $"'{location.Code}' lokasyonunda pozitif lot bakiyesi bulunduğu için pasife alınamaz.");

            location.Deactivate();
        }

        await db.SaveChangesAsync(cancellationToken);
        return WarehouseLocationDto.From(location);
    }
}
