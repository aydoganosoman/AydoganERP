using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using Shared.Application.Abstractions;
using Shared.Application.Features.TagGroups.Dtos;
using Shared.Domain.Entities;
using Shared.Domain.Enums;

namespace Shared.Application.Features.TagGroups.Queries.ListTagGroups;

public class ListTagGroupsQueryHandler(ISharedDbContext db) : IQueryHandler<ListTagGroupsQuery, IReadOnlyList<TagGroupDto>>
{
    public async Task<IReadOnlyList<TagGroupDto>> Handle(ListTagGroupsQuery request, CancellationToken cancellationToken)
    {
        var query = db.TagGroups.AsNoTracking();
        if (request.Active.HasValue)
        {
            query = query.Where(tg => tg.IsActive == request.Active.Value);
        }

        if (request.Usage is { } usage and not UsageArea.None)
        {
            query = query.Where(tg => tg.UsageArea == UsageArea.None || (tg.UsageArea & usage) != 0);
        }

        var tagGroups = await query
            .Include(tg => tg.Tags)
            .OrderBy(tg => tg.Name)
            .ToListAsync(cancellationToken);

        return tagGroups.Select(TagGroupDto.From).ToList();
    }
}
