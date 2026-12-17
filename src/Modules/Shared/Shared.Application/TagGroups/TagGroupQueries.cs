using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using Shared.Application.Abstractions;
using Shared.Application.Models;

namespace Shared.Application.TagGroups;

public record ListTagGroupsQuery : IRequest<IReadOnlyList<TagGroupDto>>, ISharedRequest;
public record GetTagGroupByIdQuery(Guid Id) : IRequest<TagGroupDto>, ISharedRequest;

public class ListTagGroupsHandler(ISharedDbContext db) : IRequestHandler<ListTagGroupsQuery, IReadOnlyList<TagGroupDto>>
{
    public async Task<IReadOnlyList<TagGroupDto>> Handle(ListTagGroupsQuery request, CancellationToken cancellationToken)
    {
        var tagGroups = await db.TagGroups
            .AsNoTracking()
            .Include(tg => tg.Tags)
            .OrderBy(tg => tg.Name)
            .ToListAsync(cancellationToken);

        return tagGroups.Select(TagGroupDto.From).ToList();
    }
}

public class GetTagGroupByIdHandler(ISharedDbContext db) : IRequestHandler<GetTagGroupByIdQuery, TagGroupDto>
{
    public async Task<TagGroupDto> Handle(GetTagGroupByIdQuery request, CancellationToken cancellationToken)
    {
        var entity = await db.TagGroups
            .AsNoTracking()
            .Include(tg => tg.Tags)
            .FirstOrDefaultAsync(tg => tg.Id == request.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı etiket grubu bulunamadı.");
        return TagGroupDto.From(entity);
    }
}
