using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using Orders.Application.Abstractions;
using Orders.Application.Features.Quotes.Dtos;

namespace Orders.Application.Features.Quotes.Queries.ListQuotes;

public sealed class ListQuotesQueryHandler(IOrdersDbContext db)
    : IQueryHandler<ListQuotesQuery, IReadOnlyList<QuoteDto>>
{
    public async Task<IReadOnlyList<QuoteDto>> Handle(ListQuotesQuery request, CancellationToken cancellationToken)
    {
        var query = db.Quotes.AsNoTracking();

        if (request.Direction.HasValue)
        {
            query = query.Where(q => q.Direction == request.Direction.Value);
        }

        if (request.Status.HasValue)
        {
            query = query.Where(q => q.Status == request.Status.Value);
        }

        if (request.CustomerId.HasValue)
        {
            query = query.Where(q => q.CustomerId == request.CustomerId.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Q))
        {
            var term = request.Q.Trim().ToLowerInvariant();
            query = query.Where(q =>
                q.DocumentNumber.ToLower().Contains(term)
                || (q.ProspectName != null && q.ProspectName.ToLower().Contains(term))
                || (q.Notes != null && q.Notes.ToLower().Contains(term)));
        }

        var items = await query
            .OrderByDescending(q => q.QuoteDate)
            .ThenByDescending(q => q.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return items.Select(QuoteMapping.ToDto).ToList();
    }
}
