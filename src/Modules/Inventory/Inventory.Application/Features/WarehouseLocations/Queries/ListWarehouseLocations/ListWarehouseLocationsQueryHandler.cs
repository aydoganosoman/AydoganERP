using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.WarehouseLocations.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.WarehouseLocations.Queries.ListWarehouseLocations;

public class ListWarehouseLocationsQueryHandler(IInventoryDbContext db)
    : IQueryHandler<ListWarehouseLocationsQuery, IReadOnlyList<WarehouseLocationDto>>
{
    public async Task<IReadOnlyList<WarehouseLocationDto>> Handle(
        ListWarehouseLocationsQuery request,
        CancellationToken cancellationToken)
    {
        var query = db.WarehouseLocations.AsNoTracking()
            .Where(l => l.WarehouseId == request.WarehouseId);

        if (request.IsActive.HasValue)
            query = query.Where(l => l.IsActive == request.IsActive.Value);

        if (!string.IsNullOrWhiteSpace(request.Q))
        {
            var term = request.Q.Trim().ToLower();
            query = query.Where(l =>
                l.Code.ToLower().Contains(term) ||
                l.Name.ToLower().Contains(term) ||
                (l.Barcode != null && l.Barcode.ToLower().Contains(term)));
        }

        return await query
            .OrderBy(l => l.Code)
            .Select(l => new WarehouseLocationDto(
                l.Id, l.WarehouseId, l.ParentLocationId, l.Code, l.Name, l.Type,
                l.Barcode, l.IsPickable, l.IsActive, l.CreatedAt, l.UpdatedAt,
                l.Latitude, l.Longitude))
            .ToListAsync(cancellationToken);
    }
}
