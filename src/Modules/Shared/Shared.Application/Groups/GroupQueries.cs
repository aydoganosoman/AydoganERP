using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using Shared.Application.Abstractions;
using Shared.Application.Models;

namespace Shared.Application.Groups;

public record ListGroupsQuery : IRequest<IReadOnlyList<GroupDto>>, ISharedRequest;
public record GetGroupByIdQuery(Guid Id) : IRequest<GroupDto>, ISharedRequest;

public class ListGroupsHandler(ISharedDbContext db) : IRequestHandler<ListGroupsQuery, IReadOnlyList<GroupDto>>
{
    public async Task<IReadOnlyList<GroupDto>> Handle(ListGroupsQuery request, CancellationToken cancellationToken)
    {
        return await db.Groups
            .AsNoTracking()
            .OrderBy(g => g.Name)
            .Select(g => new GroupDto(g.Id, g.Name, g.Description))
            .ToListAsync(cancellationToken);
    }
}

public class GetGroupByIdHandler(ISharedDbContext db) : IRequestHandler<GetGroupByIdQuery, GroupDto>
{
    public async Task<GroupDto> Handle(GetGroupByIdQuery request, CancellationToken cancellationToken)
    {
        var entity = await db.Groups.AsNoTracking()
            .FirstOrDefaultAsync(g => g.Id == request.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı grup bulunamadı.");
        return GroupDto.From(entity);
    }
}
