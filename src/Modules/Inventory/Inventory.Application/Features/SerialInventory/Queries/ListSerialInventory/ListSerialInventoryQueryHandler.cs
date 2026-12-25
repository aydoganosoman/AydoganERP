using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.SerialInventory.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.SerialInventory.Queries.ListSerialInventory;

public class ListSerialInventoryQueryHandler(IInventoryDbContext db)
    : IQueryHandler<ListSerialInventoryQuery, IReadOnlyList<SerialInventoryDto>>
{
    public async Task<IReadOnlyList<SerialInventoryDto>> Handle(ListSerialInventoryQuery request, CancellationToken cancellationToken)
    {
        var query = db.SerialInventories.AsNoTracking();

        if (request.ProductId.HasValue)
            query = query.Where(s => s.ProductId == request.ProductId.Value);

        if (request.Status.HasValue)
            query = query.Where(s => s.Status == request.Status.Value);

        if (request.WarehouseId.HasValue)
            query = query.Where(s => s.WarehouseId == request.WarehouseId.Value);

        return await query
            .OrderBy(s => s.SerialNumber)
            .Select(s => new SerialInventoryDto(s.Id, s.ProductId, s.SerialNumber, s.Status, s.UpdatedAt, s.WarehouseId, s.LocationId, s.LotId))
            .ToListAsync(cancellationToken);
    }
}
