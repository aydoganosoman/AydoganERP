using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using Orders.Application.Abstractions;
using Orders.Application.Features.Orders.Dtos;
using Orders.Domain.Entities;

namespace Orders.Application.Features.Orders.Queries.GetOrderById;

public sealed class GetOrderByIdQueryHandler(IOrdersDbContext db)
    : IQueryHandler<GetOrderByIdQuery, OrderDetailDto>
{
    public async Task<OrderDetailDto> Handle(GetOrderByIdQuery request, CancellationToken cancellationToken)
    {
        var order = await db.Orders
            .AsNoTracking()
            .Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Order), request.Id);

        var links = await db.OrderDocumentLinks
            .AsNoTracking()
            .Where(l => l.OrderId == order.Id)
            .OrderByDescending(l => l.CreatedAtUtc)
            .Select(l => new OrderDocumentLinkDto(
                l.Id,
                l.OrderLineId,
                l.TargetDocumentType,
                l.TargetDocumentId,
                l.TargetDocumentNumber,
                l.Quantity,
                l.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return OrderMapping.ToDetailDto(order, links);
    }
}
