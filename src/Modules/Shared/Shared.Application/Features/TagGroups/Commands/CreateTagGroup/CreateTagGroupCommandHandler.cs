using BuildingBlocks.Application.Messaging;
using Shared.Application.Abstractions;
using Shared.Application.Features.TagGroups.Dtos;
using Shared.Domain.Entities;

namespace Shared.Application.Features.TagGroups.Commands.CreateTagGroup;

public class CreateTagGroupCommandHandler(ISharedDbContext db) : ICommandHandler<CreateTagGroupCommand, TagGroupDto>
{
    public async Task<TagGroupDto> Handle(CreateTagGroupCommand request, CancellationToken cancellationToken)
    {
        var entity = new TagGroup(Guid.NewGuid(), request.Name, request.UsageArea, request.IsActive);
        db.TagGroups.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        return TagGroupDto.From(entity);
    }
}
