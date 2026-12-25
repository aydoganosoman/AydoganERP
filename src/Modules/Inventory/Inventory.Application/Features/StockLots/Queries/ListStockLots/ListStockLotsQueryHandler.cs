using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockLots.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.StockLots.Queries.ListStockLots;

public class ListStockLotsQueryHandler(IInventoryDbContext db)
    : IQueryHandler<ListStockLotsQuery, PagedResult<StockLotDto>>
{
    public async Task<PagedResult<StockLotDto>> Handle(ListStockLotsQuery request, CancellationToken cancellationToken)
    {
        var page = request.Page > 0 ? request.Page : 1;
        var pageSize = request.PageSize is > 0 and <= 200 ? request.PageSize : 50;
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(3));

        var query = db.StockLots.AsNoTracking();

        if (request.WarehouseId.HasValue)
            query = query.Where(l => l.WarehouseId == request.WarehouseId.Value);

        if (request.ProductId.HasValue)
            query = query.Where(l => l.ProductId == request.ProductId.Value);

        if (request.LocationId.HasValue)
            query = query.Where(l => l.LocationId == request.LocationId.Value);

        if (request.NonZeroOnly == true)
            query = query.Where(l => l.OnHandQuantity > 0);

        if (!request.IncludeExpired)
            query = query.Where(l => !l.ExpiryDate.HasValue || l.ExpiryDate.Value >= today);

        if (request.ExpiringWithinDays is > 0)
        {
            var limit = today.AddDays(request.ExpiringWithinDays.Value);
            query = query.Where(l => l.ExpiryDate.HasValue && l.ExpiryDate.Value <= limit);
        }

        if (!string.IsNullOrWhiteSpace(request.Q))
        {
            var term = request.Q.Trim().ToLower();
            query = query.Where(l => l.LotNumber.ToLower().Contains(term));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(l => l.ExpiryDate.HasValue ? 0 : 1)
            .ThenBy(l => l.ExpiryDate)
            .ThenBy(l => l.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(l => new StockLotDto(
                l.Id, l.ProductId, l.WarehouseId, l.LocationId, l.LotNumber,
                l.ManufactureDate, l.ExpiryDate, l.OnHandQuantity, l.ReservedQuantity,
                l.OnHandQuantity - l.ReservedQuantity, l.UnitCost, l.Notes, l.IsQuarantined,
                l.ExpiryDate.HasValue && l.ExpiryDate.Value < today, l.CreatedAt, l.UpdatedAt))
            .ToListAsync(cancellationToken);

        return new PagedResult<StockLotDto>(items, page, pageSize, total);
    }
}
