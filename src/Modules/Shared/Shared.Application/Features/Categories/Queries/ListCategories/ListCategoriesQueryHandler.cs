using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using Shared.Application.Abstractions;
using Shared.Application.Features.Categories.Dtos;
using Shared.Domain.Entities;
using Shared.Domain.Enums;

namespace Shared.Application.Features.Categories.Queries.ListCategories;

public class ListCategoriesQueryHandler(ISharedDbContext db)
    : IQueryHandler<ListCategoriesQuery, IReadOnlyList<CategoryDto>>
{
    public async Task<IReadOnlyList<CategoryDto>> Handle(ListCategoriesQuery request, CancellationToken cancellationToken)
    {
        var query = db.Categories.AsNoTracking();
        if (request.Active.HasValue)
        {
            query = query.Where(c => c.IsActive == request.Active.Value);
        }

        if (request.Usage is { } usage and not UsageArea.None)
        {
            query = query.Where(c =>
                c.GroupId == null
                || db.Groups.Any(g => g.Id == c.GroupId && (g.UsageArea == UsageArea.None || (g.UsageArea & usage) != 0)));
        }

        return await query
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto(c.Id, c.Name, c.Description, c.ParentId, c.GroupId, c.IsActive))
            .ToListAsync(cancellationToken);
    }
}
