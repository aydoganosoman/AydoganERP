using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using Shared.Application.Abstractions;
using Shared.Application.Features.Tags.Dtos;

namespace Shared.Application.Features.Tags.Queries.ListTags;

public class ListTagsQueryHandler(ISharedDbContext db) : IQueryHandler<ListTagsQuery, IReadOnlyList<TagDto>>
{
    public async Task<IReadOnlyList<TagDto>> Handle(ListTagsQuery request, CancellationToken cancellationToken)
    {
        var query = db.Tags.AsNoTracking();

        if (request.TagGroupId.HasValue)
            query = query.Where(t => t.TagGroupId == request.TagGroupId.Value);

        return await query
            .OrderBy(t => t.Name)
            .Select(t => new TagDto(t.Id, t.Name, t.Color, t.TagGroupId))
            .ToListAsync(cancellationToken);
    }
}
