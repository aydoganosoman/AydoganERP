using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using Shared.Application.Abstractions;
using Shared.Application.Models;
using Shared.Domain.Entities;

namespace Shared.Application.TagGroups;

/// <param name="Active">Only active (true) or only passive (false) tag groups; all when null.</param>
/// <param name="Usage">Only tag groups offered there: unmarked ones and those marked for it.</param>
public record ListTagGroupsQuery(bool? Active = null, UsageArea? Usage = null) : IRequest<IReadOnlyList<TagGroupDto>>, ISharedRequest;
public record GetTagGroupByIdQuery(Guid Id) : IRequest<TagGroupDto>, ISharedRequest;

public class ListTagGroupsHandler(ISharedDbContext db) : IRequestHandler<ListTagGroupsQuery, IReadOnlyList<TagGroupDto>>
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
