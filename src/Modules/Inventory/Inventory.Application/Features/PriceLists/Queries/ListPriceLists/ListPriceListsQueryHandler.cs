using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.PriceLists.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.PriceLists.Queries.ListPriceLists;

public sealed class ListPriceListsQueryHandler(IInventoryDbContext db)
    : IQueryHandler<ListPriceListsQuery, IReadOnlyList<PriceListDto>>
{
    public async Task<IReadOnlyList<PriceListDto>> Handle(ListPriceListsQuery request, CancellationToken cancellationToken)
    {
        var query = db.PriceLists.AsNoTracking();

        if (request.Direction.HasValue)
        {
            query = query.Where(p => p.Direction == request.Direction.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Currency))
        {
            var currency = request.Currency.Trim().ToUpperInvariant();
            query = query.Where(p => p.Currency == currency);
        }

        if (request.IsActive.HasValue)
        {
            query = query.Where(p => p.IsActive == request.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Q))
        {
            var term = request.Q.Trim().ToLowerInvariant();
            query = query.Where(p => p.Name.ToLower().Contains(term) || p.Code.ToLower().Contains(term));
        }

        query = (request.SortBy?.Trim().ToLowerInvariant(), request.SortDesc) switch
        {
            ("name" or "pricename", false) => query.OrderBy(p => p.Name).ThenBy(p => p.Code),
            ("name" or "pricename", true) => query.OrderByDescending(p => p.Name).ThenBy(p => p.Code),
            ("code", false) => query.OrderBy(p => p.Code),
            ("code", true) => query.OrderByDescending(p => p.Code),
            ("currency", false) => query.OrderBy(p => p.Currency).ThenBy(p => p.SortOrder),
            ("currency", true) => query.OrderByDescending(p => p.Currency).ThenBy(p => p.SortOrder),
            ("sortorder", true) => query.OrderByDescending(p => p.SortOrder).ThenBy(p => p.Name),
            _ => query.OrderBy(p => p.SortOrder).ThenBy(p => p.Name)
        };

        var items = await query.ToListAsync(cancellationToken);
        return items.Select(PriceListDto.From).ToList();
    }
}
