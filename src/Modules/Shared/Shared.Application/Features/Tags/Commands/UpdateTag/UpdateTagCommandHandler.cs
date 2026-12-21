using BuildingBlocks.Application.Messaging;
using Shared.Application.Abstractions;
using Shared.Application.Features.Tags.Dtos;

namespace Shared.Application.Features.Tags.Commands.UpdateTag;

public class UpdateTagCommandHandler(ISharedDbContext db) : ICommandHandler<UpdateTagCommand, TagDto>
{
    public async Task<TagDto> Handle(UpdateTagCommand request, CancellationToken cancellationToken)
    {
        var entity = await db.Tags.FindAsync([request.Id], cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı etiket bulunamadı.");
        entity.Update(request.Name, request.Color);
        await db.SaveChangesAsync(cancellationToken);
        return TagDto.From(entity);
    }
}
