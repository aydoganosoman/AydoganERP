using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockCounts.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.StockCounts.Queries.ListStockCounts;

public class ListStockCountsQueryHandler(IInventoryDbContext db)
    : IQueryHandler<ListStockCountsQuery, PagedResult<StockCountListItemDto>>
{
    public async Task<PagedResult<StockCountListItemDto>> Handle(
        ListStockCountsQuery request,
        CancellationToken cancellationToken)
    {
        var page = request.Page > 0 ? request.Page : 1;
        var pageSize = request.PageSize is > 0 and <= 200 ? request.PageSize : 50;

        var query = db.StockCounts.AsNoTracking();

        if (request.WarehouseId.HasValue)
            query = query.Where(c => c.WarehouseId == request.WarehouseId.Value);

        if (request.Status.HasValue)
            query = query.Where(c => c.Status == request.Status.Value);

        if (request.From.HasValue)
            query = query.Where(c => c.CountDate >= DateTime.SpecifyKind(request.From.Value, DateTimeKind.Utc));

        if (request.To.HasValue)
            query = query.Where(c => c.CountDate <= DateTime.SpecifyKind(request.To.Value, DateTimeKind.Utc));

        if (!string.IsNullOrWhiteSpace(request.Q))
        {
            var term = request.Q.Trim().ToLower();
            query = query.Where(c => c.CountNumber.ToLower().Contains(term));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(c => c.CountDate)
            .ThenByDescending(c => c.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new StockCountListItemDto(
                c.Id,
                c.CountNumber,
                c.WarehouseId,
                c.Status,
                c.CountDate,
                c.Lines.Count,
                c.Lines.Count(l => l.CountedQuantity.HasValue),
                c.AdjustmentVoucherId,
                c.PostedAt,
                c.CancelledAt))
            .ToListAsync(cancellationToken);

        return new PagedResult<StockCountListItemDto>(items, page, pageSize, total);
    }
}
