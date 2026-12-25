using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Warehouses.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.Warehouses.Commands.ToggleWarehouseActive;

public class ToggleWarehouseActiveCommandHandler(IInventoryDbContext db)
    : ICommandHandler<ToggleWarehouseActiveCommand, WarehouseDto>
{
    public async Task<WarehouseDto> Handle(ToggleWarehouseActiveCommand request, CancellationToken cancellationToken)
    {
        var warehouse = await db.Warehouses.FirstOrDefaultAsync(w => w.Id == request.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı depo bulunamadı.");

        if (request.IsActive)
        {
            warehouse.Activate();
        }
        else
        {
            var hasBalance = await db.WarehouseStocks.AnyAsync(
                s => s.WarehouseId == warehouse.Id && (s.OnHandQuantity != 0 || s.ReservedQuantity != 0 || s.InTransitInQuantity != 0),
                cancellationToken);
            Guard.Against(hasBalance,
                $"'{warehouse.Code}' deposunda aktif stok, rezervasyon veya yoldaki bakiye bulunduğu için pasife alınamaz.");
            warehouse.Deactivate();
        }

        await db.SaveChangesAsync(cancellationToken);
        return WarehouseDto.From(warehouse);
    }
}
