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

/// <summary>A serial-tracked product's stock beside the serials not yet sold; the two differ when stock moved without them.</summary>
public record SerialStockDto(Guid ProductId, string Sku, string Name, decimal StockQuantity, int SerialCount);

public record ListSerialStockQuery(Guid? ProductId = null) : IRequest<IReadOnlyList<SerialStockDto>>, IInventoryRequest;

public class ListSerialStockHandler(IInventoryDbContext db) : IRequestHandler<ListSerialStockQuery, IReadOnlyList<SerialStockDto>>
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
