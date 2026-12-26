using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Warehouses.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.Warehouses.Commands.SetDefaultWarehouse;

public class SetDefaultWarehouseCommandHandler(IInventoryDbContext db)
    : ICommandHandler<SetDefaultWarehouseCommand, WarehouseDto>
{
    public async Task<WarehouseDto> Handle(SetDefaultWarehouseCommand request, CancellationToken cancellationToken)
    {
        var warehouse = await db.Warehouses.FirstOrDefaultAsync(w => w.Id == request.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı depo bulunamadı.");

        Guard.Against(!warehouse.IsActive, "Pasif depo varsayılan yapılamaz.");

        if (!warehouse.IsDefault)
        {
            var currentDefaults = await db.Warehouses
                .Where(w => w.BranchId == warehouse.BranchId && w.IsDefault && w.Id != warehouse.Id)
                .ToListAsync(cancellationToken);
            if (currentDefaults.Count > 0)
            {
                foreach (var current in currentDefaults)
                {
                    current.SetDefault(false);
                }

                await db.SaveChangesAsync(cancellationToken);
            }

            warehouse.SetDefault(true);
            await db.SaveChangesAsync(cancellationToken);
        }

        return WarehouseDto.From(warehouse);
    }
}
