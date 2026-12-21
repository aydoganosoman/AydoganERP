using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using Shared.Application.Abstractions;
using Shared.Application.Features.TagGroups.Dtos;

namespace Shared.Application.Features.TagGroups.Queries.GetTagGroupById;

public class GetTagGroupByIdQueryHandler(ISharedDbContext db) : IQueryHandler<GetTagGroupByIdQuery, TagGroupDto>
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
