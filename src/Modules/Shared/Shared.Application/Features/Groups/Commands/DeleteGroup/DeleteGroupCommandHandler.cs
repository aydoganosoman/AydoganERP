using BuildingBlocks.Application.Messaging;
using Shared.Application.Abstractions;

namespace Shared.Application.Features.Groups.Commands.DeleteGroup;

/// <summary>The group's categories are left without a group (the database sets it to null).</summary>
public class DeleteGroupCommandHandler(ISharedDbContext db) : ICommandHandler<DeleteGroupCommand, bool>
{
    public async Task<bool> Handle(DeleteGroupCommand request, CancellationToken cancellationToken)
    {
        var entity =
            await db.Groups.FindAsync([request.Id], cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı grup bulunamadı.");
        db.Groups.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
