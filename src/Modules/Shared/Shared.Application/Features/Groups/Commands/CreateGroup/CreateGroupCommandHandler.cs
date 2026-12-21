using BuildingBlocks.Application.Messaging;
using Shared.Application.Abstractions;
using Shared.Application.Features.Groups.Dtos;
using Shared.Domain.Entities;

namespace Shared.Application.Features.Groups.Commands.CreateGroup;

public class CreateGroupCommandHandler(ISharedDbContext db) : ICommandHandler<CreateGroupCommand, GroupDto>
{
    public async Task<GroupDto> Handle(CreateGroupCommand request, CancellationToken cancellationToken)
    {
        var entity = new Group(Guid.NewGuid(), request.Name, request.Description, request.UsageArea, request.IsActive);
        db.Groups.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        return GroupDto.From(entity);
    }
}
