using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockReservations.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.StockReservations.Queries.ListStockReservations;

public class ListStockReservationsQueryHandler(IInventoryDbContext db)
    : IQueryHandler<ListStockReservationsQuery, PagedResult<StockReservationDto>>
{
    public async Task<PagedResult<StockReservationDto>> Handle(
        ListStockReservationsQuery request,
        CancellationToken cancellationToken)
    {
        var page = request.Page > 0 ? request.Page : 1;
        var pageSize = request.PageSize is > 0 and <= 200 ? request.PageSize : 50;

        var query = db.StockReservations.AsNoTracking();

        if (request.WarehouseId.HasValue)
            query = query.Where(r => r.WarehouseId == request.WarehouseId.Value);

        if (request.ProductId.HasValue)
            query = query.Where(r => r.ProductId == request.ProductId.Value);

        if (request.Status.HasValue)
            query = query.Where(r => r.Status == request.Status.Value);

        if (!string.IsNullOrWhiteSpace(request.ReferenceType))
            query = query.Where(r => r.ReferenceType == request.ReferenceType.Trim());

        if (request.ReferenceId.HasValue)
            query = query.Where(r => r.ReferenceId == request.ReferenceId.Value);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new StockReservationDto(
                r.Id, r.WarehouseId, r.ProductId, r.Quantity, r.Status,
                r.ReferenceType, r.ReferenceId, r.ReferenceNumber, r.ExpiresAt,
                r.Notes, r.CreatedAt, r.UpdatedAt, r.ResolvedAt))
            .ToListAsync(cancellationToken);

        return new PagedResult<StockReservationDto>(items, page, pageSize, total);
    }
}
