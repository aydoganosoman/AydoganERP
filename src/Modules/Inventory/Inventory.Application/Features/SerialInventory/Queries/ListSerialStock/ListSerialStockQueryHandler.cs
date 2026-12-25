using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.SerialInventory.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.SerialInventory.Queries.ListSerialStock;

public class ListSerialStockQueryHandler(IInventoryDbContext db)
    : IQueryHandler<ListSerialStockQuery, IReadOnlyList<SerialStockDto>>
{
    public async Task<IReadOnlyList<SerialStockDto>> Handle(ListSerialStockQuery request, CancellationToken cancellationToken) =>
        await db.Products.AsNoTracking()
            .Where(p => p.TrackSerial && (request.ProductId == null || p.Id == request.ProductId))
            .OrderBy(p => p.Name)
            .Select(p => new SerialStockDto(
                p.Id, p.Sku, p.Name, p.StockQuantity,
                db.SerialInventories.Count(s => s.ProductId == p.Id && s.Status != SerialStatus.Sold)))
            .ToListAsync(cancellationToken);
}
