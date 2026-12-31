using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Inventory.Contracts;
using Microsoft.EntityFrameworkCore;
using Orders.Application.Abstractions;
using Orders.Application.Features.Orders.Dtos;
using Orders.Contracts.Enums;
using Orders.Domain.Entities;
using Orders.Domain.Enums;

namespace Orders.Application.Features.Orders.Commands.ReserveOrderStock;

public sealed class ReserveOrderStockCommandHandler(
    IOrdersDbContext db,
    IStockReservationService stockReservations) : ICommandHandler<ReserveOrderStockCommand, OrderDetailDto>
{
    public async Task<OrderDetailDto> Handle(ReserveOrderStockCommand request, CancellationToken cancellationToken)
    {
        var order = await db.Orders
            .Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Order), request.Id);

        Guard.Against(order.Direction != OrderDirection.Sales, "Stok rezervasyonu yalnızca satış siparişleri için yapılabilir.");
        Guard.Against(
            order.Status is not (OrderStatus.Approved or OrderStatus.PartiallyFulfilled),
            "Yalnızca onaylanmış veya kısmen karşılanmış siparişlerde stok rezervasyonu yapılabilir.");
        Guard.Against(order.IsStockReserved, "Bu sipariş için zaten aktif stok rezervasyonu bulunuyor.");

        var warehouseId = request.WarehouseId is { } wid && wid != Guid.Empty ? wid : order.WarehouseId;
        Guard.Against(!warehouseId.HasValue || warehouseId.Value == Guid.Empty, "Stok rezervasyonu için depo seçilmelidir.");

        var items = order.Lines
            .Where(l => l.ProductId.HasValue && l.RemainingDespatchQuantity > 0)
            .Select(l => new StockReservationLineInput(l.ProductId!.Value, l.RemainingDespatchQuantity))
            .ToList();

        Guard.Against(items.Count == 0, "Stok rezervasyonu yapılacak stoklu sipariş satırı bulunamadı.");

        await stockReservations.ReserveForReferenceAsync(
            "SalesOrder",
            order.Id,
            order.DocumentNumber,
            warehouseId!.Value,
            items,
            request.ExpiresAtUtc,
            request.Notes,
            cancellationToken);

        order.MarkStockReserved(DateTime.UtcNow);
        await db.SaveChangesAsync(cancellationToken);

        var links = await db.OrderDocumentLinks
            .AsNoTracking()
            .Where(l => l.OrderId == order.Id)
            .OrderBy(l => l.CreatedAtUtc)
            .Select(l => new OrderDocumentLinkDto(
                l.Id, l.OrderLineId, l.TargetDocumentType, l.TargetDocumentId, l.TargetDocumentNumber, l.Quantity, l.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return OrderMapping.ToDetailDto(order, links);
    }
}
