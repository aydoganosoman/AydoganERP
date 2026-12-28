using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Inventory.Application.Abstractions;
using Inventory.Application.Common.Helpers;
using Inventory.Application.Features.WarehouseLocations.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.WarehouseLocations.Commands.UpdateWarehouseLocation;

public class UpdateWarehouseLocationCommandHandler(IInventoryDbContext db)
    : ICommandHandler<UpdateWarehouseLocationCommand, WarehouseLocationDto>
{
    public async Task<WarehouseLocationDto> Handle(UpdateWarehouseLocationCommand request, CancellationToken cancellationToken)
    {
        var location = await db.WarehouseLocations
            .FirstOrDefaultAsync(l => l.Id == request.LocationId && l.WarehouseId == request.WarehouseId, cancellationToken)
            ?? throw new KeyNotFoundException($"{request.LocationId} numaralı lokasyon bulunamadı.");

        if (request.ParentLocationId.HasValue)
        {
            await StockTraceabilityService.ValidateLocationAsync(db, request.WarehouseId, request.ParentLocationId, cancellationToken);
        }

        if (!string.IsNullOrWhiteSpace(request.Barcode))
        {
            var barcode = request.Barcode.Trim().ToUpperInvariant();
            Guard.Against(
                await db.WarehouseLocations.AnyAsync(l => l.Barcode == barcode && l.Id != location.Id, cancellationToken),
                $"'{barcode}' barkodlu lokasyon zaten mevcut.");
        }

        location.Update(request.Name, request.Type, request.ParentLocationId, request.Barcode, request.IsPickable,
            request.Latitude, request.Longitude);
        await db.SaveChangesAsync(cancellationToken);

        return WarehouseLocationDto.From(location);
    }
}
