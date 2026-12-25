using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using Shared.Application.Abstractions;
using Shared.Application.Features.Groups.Dtos;
using Shared.Domain.Entities;
using Shared.Domain.Enums;

namespace Shared.Application.Features.Groups.Queries.ListGroups;

public class ListGroupsQueryHandler(ISharedDbContext db) : IQueryHandler<ListGroupsQuery, IReadOnlyList<GroupDto>>
{
    public async Task<IReadOnlyList<GroupDto>> Handle(ListGroupsQuery request, CancellationToken cancellationToken)
    {
        var query = db.Groups.AsNoTracking();
        if (request.Active.HasValue)
        {
            query = query.Where(g => g.IsActive == request.Active.Value);
        }

        if (request.Usage is { } usage and not UsageArea.None)
        {
            query = query.Where(g => g.UsageArea == UsageArea.None || (g.UsageArea & usage) != 0);
        }

        return await query
            .OrderBy(g => g.Name)
            .Select(g => new GroupDto(g.Id, g.Name, g.Description, g.UsageArea, g.IsActive))
            .ToListAsync(cancellationToken);
    }
}
