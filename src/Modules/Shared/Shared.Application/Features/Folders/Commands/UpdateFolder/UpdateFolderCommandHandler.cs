using BuildingBlocks.Application.Messaging;
using Shared.Application.Abstractions;
using Shared.Application.Features.Folders.Dtos;

namespace Shared.Application.Features.Folders.Commands.UpdateFolder;

public class UpdateFolderCommandHandler(ISharedDbContext db) : ICommandHandler<UpdateFolderCommand, FolderDto>
{
    public async Task<FolderDto> Handle(UpdateFolderCommand request, CancellationToken cancellationToken)
    {
        var entity = await db.Folders.FindAsync([request.Id], cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı klasör bulunamadı.");
        entity.Update(request.Name, request.ParentId, request.IsActive);
        await db.SaveChangesAsync(cancellationToken);
        return FolderDto.From(entity);
    }
}
