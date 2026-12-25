using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Warehouses.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.Warehouses.Commands.CreateWarehouse;

public class CreateWarehouseCommandHandler(IInventoryDbContext db)
    : ICommandHandler<CreateWarehouseCommand, WarehouseDto>
{
    public async Task<WarehouseDto> Handle(CreateWarehouseCommand request, CancellationToken cancellationToken)
    {
        var code = Warehouse.NormalizeCode(request.Code);
        Guard.Against(
            await db.Warehouses.AnyAsync(w => w.Code == code, cancellationToken),
            $"'{code}' kodlu depo zaten mevcut.");

        var hasAny = await db.Warehouses.AnyAsync(cancellationToken);
        var makeDefault = !hasAny || request.IsDefault;

        if (makeDefault && hasAny)
        {
            var currentDefaults = await db.Warehouses.Where(w => w.IsDefault).ToListAsync(cancellationToken);
            if (currentDefaults.Count > 0)
            {
                foreach (var current in currentDefaults)
                {
                    current.SetDefault(false);
                }

                // Clear the previous default before inserting the new one to satisfy the partial unique index.
                await db.SaveChangesAsync(cancellationToken);
            }
        }

        var warehouse = Warehouse.Create(Guid.NewGuid(), code, request.ToData(), makeDefault);
        db.Warehouses.Add(warehouse);
        await db.SaveChangesAsync(cancellationToken);

        return WarehouseDto.From(warehouse);
    }
}
