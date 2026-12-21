using BuildingBlocks.Application.Messaging;
using Shared.Application.Abstractions;
using Shared.Application.Features.Tags.Dtos;
using Shared.Domain.Entities;

namespace Shared.Application.Features.Tags.Commands.CreateTag;

public class CreateTagCommandHandler(ISharedDbContext db) : ICommandHandler<CreateTagCommand, TagDto>
{
    public async Task<TagDto> Handle(CreateTagCommand request, CancellationToken cancellationToken)
    {
        _ = await db.TagGroups.FindAsync([request.TagGroupId], cancellationToken)
            ?? throw new KeyNotFoundException($"{request.TagGroupId} numaralı etiket grubu bulunamadı.");

        var entity = new Tag(Guid.NewGuid(), request.Name, request.TagGroupId, request.Color);
        db.Tags.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        return TagDto.From(entity);
    }
}
