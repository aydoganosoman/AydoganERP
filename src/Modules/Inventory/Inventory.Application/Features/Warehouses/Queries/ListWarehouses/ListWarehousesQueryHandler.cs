using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Warehouses.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.Warehouses.Queries.ListWarehouses;

public class ListWarehousesQueryHandler(IInventoryDbContext db)
    : IQueryHandler<ListWarehousesQuery, IReadOnlyList<WarehouseDto>>
{
    public async Task<IReadOnlyList<WarehouseDto>> Handle(ListWarehousesQuery request, CancellationToken cancellationToken)
    {
        var query = db.Warehouses.AsNoTracking();

        if (request.IsActive.HasValue)
            query = query.Where(w => w.IsActive == request.IsActive.Value);

        if (request.Type.HasValue)
            query = query.Where(w => w.Type == request.Type.Value);

        if (!string.IsNullOrWhiteSpace(request.Q))
        {
            var term = request.Q.Trim().ToLower();
            query = query.Where(w => w.Code.ToLower().Contains(term) || w.Name.ToLower().Contains(term));
        }

        return await query
            .OrderByDescending(w => w.IsDefault)
            .ThenBy(w => w.Code)
            .Select(w => new WarehouseDto(
                w.Id, w.Code, w.Name, w.Type, w.Description, w.City, w.District, w.AddressLine,
                w.PostalCode, w.ManagerName, w.Phone, w.IsDefault, w.UseLocations, w.AllowNegativeStock,
                w.IsActive, w.CreatedAt, w.UpdatedAt))
            .ToListAsync(cancellationToken);
    }
}
