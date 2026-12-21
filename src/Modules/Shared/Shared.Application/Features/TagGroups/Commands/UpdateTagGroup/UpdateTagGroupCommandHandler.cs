using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using Shared.Application.Abstractions;
using Shared.Application.Features.TagGroups.Dtos;

namespace Shared.Application.Features.TagGroups.Commands.UpdateTagGroup;

public class UpdateTagGroupCommandHandler(ISharedDbContext db) : ICommandHandler<UpdateTagGroupCommand, TagGroupDto>
{
    public async Task<TagGroupDto> Handle(UpdateTagGroupCommand request, CancellationToken cancellationToken)
    {
        var entity = await db.TagGroups.Include(tg => tg.Tags).FirstOrDefaultAsync(tg => tg.Id == request.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı etiket grubu bulunamadı.");
        entity.Update(request.Name, request.UsageArea, request.IsActive);
        await db.SaveChangesAsync(cancellationToken);
        return TagGroupDto.From(entity);
    }
}
