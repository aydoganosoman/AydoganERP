using BuildingBlocks.Application.Messaging;
using Shared.Application.Abstractions;

namespace Shared.Application.Features.Folders.Commands.DeleteFolder;

public class DeleteFolderCommandHandler(ISharedDbContext db) : ICommandHandler<DeleteFolderCommand, bool>
{
    public async Task<bool> Handle(DeleteFolderCommand request, CancellationToken cancellationToken)
    {
        var entity = await db.Folders.FindAsync([request.Id], cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı klasör bulunamadı.");
        db.Folders.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
