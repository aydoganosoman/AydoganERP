using BuildingBlocks.Application.Messaging;
using Shared.Application.Abstractions;
using Shared.Application.Features.Groups.Dtos;

namespace Shared.Application.Features.Groups.Commands.UpdateGroup;

public class UpdateGroupCommandHandler(ISharedDbContext db) : ICommandHandler<UpdateGroupCommand, GroupDto>
{
    public async Task<GroupDto> Handle(UpdateGroupCommand request, CancellationToken cancellationToken)
    {
        var entity =
            await db.Groups.FindAsync([request.Id], cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı grup bulunamadı.");
        entity.Update(request.Name, request.Description, request.UsageArea, request.IsActive);
        await db.SaveChangesAsync(cancellationToken);
        return GroupDto.From(entity);
    }
}
