using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using Shared.Application.Abstractions;
using Shared.Application.Models;
using Shared.Domain.Entities;

namespace Shared.Application.Groups;

/// <param name="Active">Only active (true) or only passive (false) groups; all when null.</param>
/// <param name="Usage">Only groups offered there: unmarked ones and those marked for it.</param>
public record ListGroupsQuery(bool? Active = null, UsageArea? Usage = null) : IRequest<IReadOnlyList<GroupDto>>, ISharedRequest;

public record GetGroupByIdQuery(Guid Id) : IRequest<GroupDto>, ISharedRequest;

public class ListGroupsHandler(ISharedDbContext db) : IRequestHandler<ListGroupsQuery, IReadOnlyList<GroupDto>>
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

public class GetGroupByIdHandler(ISharedDbContext db) : IRequestHandler<GetGroupByIdQuery, GroupDto>
{
    public async Task<GroupDto> Handle(GetGroupByIdQuery request, CancellationToken cancellationToken)
    {
        var entity =
            await db.Groups.AsNoTracking().FirstOrDefaultAsync(g => g.Id == request.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı grup bulunamadı.");
        return GroupDto.From(entity);
    }
}
