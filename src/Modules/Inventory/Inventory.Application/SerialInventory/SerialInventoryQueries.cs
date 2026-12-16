using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.SerialInventory;

public record ListSerialInventoryQuery(Guid? ProductId = null, SerialStatus? Status = null)
    : IRequest<IReadOnlyList<SerialInventoryDto>>, IInventoryRequest;

public class ListSerialInventoryHandler(IInventoryDbContext db) : IRequestHandler<ListSerialInventoryQuery, IReadOnlyList<SerialInventoryDto>>
{
    public async Task<IReadOnlyList<SerialInventoryDto>> Handle(ListSerialInventoryQuery request, CancellationToken cancellationToken)
    {
        var query = db.SerialInventories.AsNoTracking();

        if (request.ProductId.HasValue)
            query = query.Where(s => s.ProductId == request.ProductId.Value);

        if (request.Status.HasValue)
            query = query.Where(s => s.Status == request.Status.Value);

        return await query
            .OrderBy(s => s.SerialNumber)
            .Select(s => new SerialInventoryDto(s.Id, s.ProductId, s.SerialNumber, s.Status, s.UpdatedAt))
            .ToListAsync(cancellationToken);
    }
}
