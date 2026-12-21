using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using Shared.Application.Abstractions;
using Shared.Application.Features.Groups.Dtos;

namespace Shared.Application.Features.Groups.Queries.GetGroupById;

public class GetGroupByIdQueryHandler(ISharedDbContext db) : IQueryHandler<GetGroupByIdQuery, GroupDto>
{
    public async Task<GroupDto> Handle(GetGroupByIdQuery request, CancellationToken cancellationToken)
    {
        var entity =
            await db.Groups.AsNoTracking().FirstOrDefaultAsync(g => g.Id == request.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı grup bulunamadı.");
        return GroupDto.From(entity);
    }
}
