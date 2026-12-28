using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Inventory.Application.Abstractions;
using Inventory.Application.Common.Helpers;
using Inventory.Application.Features.WarehouseLocations.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.WarehouseLocations.Commands.CreateWarehouseLocation;

public class CreateWarehouseLocationCommandHandler(IInventoryDbContext db)
    : ICommandHandler<CreateWarehouseLocationCommand, WarehouseLocationDto>
{
    public async Task<WarehouseLocationDto> Handle(CreateWarehouseLocationCommand request, CancellationToken cancellationToken)
    {
        var warehouse = await StockLedgerService.ResolveActiveWarehouseAsync(db, request.WarehouseId, cancellationToken);
        var code = WarehouseLocation.NormalizeCode(request.Code);

        Guard.Against(
            await db.WarehouseLocations.AnyAsync(l => l.WarehouseId == warehouse.Id && l.Code == code, cancellationToken),
            $"'{code}' kodlu lokasyon bu depoda zaten mevcut.");

        if (request.ParentLocationId.HasValue)
        {
            await StockTraceabilityService.ValidateLocationAsync(db, warehouse.Id, request.ParentLocationId, cancellationToken);
        }

        if (!string.IsNullOrWhiteSpace(request.Barcode))
        {
            var barcode = request.Barcode.Trim().ToUpperInvariant();
            Guard.Against(
                await db.WarehouseLocations.AnyAsync(l => l.Barcode == barcode, cancellationToken),
                $"'{barcode}' barkodlu lokasyon zaten mevcut.");
        }

        var location = WarehouseLocation.Create(
            Guid.NewGuid(), warehouse.Id, code, request.Name, request.Type,
            request.ParentLocationId, request.Barcode, request.IsPickable,
            request.Latitude, request.Longitude);
        location.BranchId = warehouse.BranchId;

        db.WarehouseLocations.Add(location);
        await db.SaveChangesAsync(cancellationToken);

        return WarehouseLocationDto.From(location);
    }
}
