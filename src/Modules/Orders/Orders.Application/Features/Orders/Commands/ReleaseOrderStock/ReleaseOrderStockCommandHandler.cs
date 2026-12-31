using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Inventory.Contracts;
using Microsoft.EntityFrameworkCore;
using Orders.Application.Abstractions;
using Orders.Application.Features.Orders.Dtos;
using Orders.Domain.Entities;

namespace Orders.Application.Features.Orders.Commands.ReleaseOrderStock;

public sealed class ReleaseOrderStockCommandHandler(
    IOrdersDbContext db,
    IStockReservationService stockReservations) : ICommandHandler<ReleaseOrderStockCommand, OrderDetailDto>
{
    public async Task<OrderDetailDto> Handle(ReleaseOrderStockCommand request, CancellationToken cancellationToken)
    {
        var order = await db.Orders
            .Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Order), request.Id);

        Guard.Against(!order.IsStockReserved, "Bu sipariş için serbest bırakılacak aktif stok rezervasyonu bulunmuyor.");

        await stockReservations.ReleaseForReferenceAsync("SalesOrder", order.Id, request.Notes, cancellationToken);
        order.MarkStockReservationReleased(DateTime.UtcNow);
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
