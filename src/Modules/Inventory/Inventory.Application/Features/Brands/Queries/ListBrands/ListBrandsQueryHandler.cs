using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Brands.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.Brands.Queries.ListBrands;

public sealed class ListBrandsQueryHandler(IInventoryDbContext db)
    : IQueryHandler<ListBrandsQuery, IReadOnlyList<BrandDto>>
{
    public async Task<IReadOnlyList<BrandDto>> Handle(ListBrandsQuery request, CancellationToken cancellationToken)
    {
        var query = db.Brands.AsNoTracking();

        if (request.IsActive.HasValue)
        {
            query = query.Where(b => b.IsActive == request.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Q))
        {
            var term = request.Q.Trim().ToLowerInvariant();
            query = query.Where(b =>
                b.Name.ToLower().Contains(term)
                || (b.Code != null && b.Code.ToLower().Contains(term)));
        }

        query = request.SortDesc
            ? query.OrderByDescending(b => b.Name)
            : query.OrderBy(b => b.Name);

        var items = await query.ToListAsync(cancellationToken);
        return items.Select(BrandDto.From).ToList();
    }
}
