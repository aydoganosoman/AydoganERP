using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using Orders.Application.Abstractions;
using Orders.Application.Features.Orders.Dtos;

namespace Orders.Application.Features.Orders.Queries.ListOrders;

public sealed class ListOrdersQueryHandler(IOrdersDbContext db)
    : IQueryHandler<ListOrdersQuery, IReadOnlyList<OrderDto>>
{
    public async Task<IReadOnlyList<OrderDto>> Handle(ListOrdersQuery request, CancellationToken cancellationToken)
    {
        var query = db.Orders.AsNoTracking();

        if (request.Direction.HasValue)
        {
            query = query.Where(o => o.Direction == request.Direction.Value);
        }

        if (request.Status.HasValue)
        {
            query = query.Where(o => o.Status == request.Status.Value);
        }

        if (request.CustomerId.HasValue)
        {
            query = query.Where(o => o.CustomerId == request.CustomerId.Value);
        }

        if (request.SourceChannel.HasValue)
        {
            query = query.Where(o => o.SourceChannel == request.SourceChannel.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Q))
        {
            var term = request.Q.Trim().ToLowerInvariant();
            query = query.Where(o =>
                o.DocumentNumber.ToLower().Contains(term)
                || (o.ProspectName != null && o.ProspectName.ToLower().Contains(term))
                || (o.ExternalOrderId != null && o.ExternalOrderId.ToLower().Contains(term))
                || (o.ExternalOrderNumber != null && o.ExternalOrderNumber.ToLower().Contains(term))
                || (o.Notes != null && o.Notes.ToLower().Contains(term)));
        }

        var items = await query
            .OrderByDescending(o => o.OrderDate)
            .ThenByDescending(o => o.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return items.Select(OrderMapping.ToDto).ToList();
    }
}
