using BuildingBlocks.Application.Messaging;
using Shared.Application.Abstractions;
using Shared.Application.Features.Folders.Dtos;
using Shared.Domain.Entities;

namespace Shared.Application.Features.Folders.Commands.CreateFolder;

public class CreateFolderCommandHandler(ISharedDbContext db) : ICommandHandler<CreateFolderCommand, FolderDto>
{
    public async Task<FolderDto> Handle(CreateFolderCommand request, CancellationToken cancellationToken)
    {
        var entity = new Folder(Guid.NewGuid(), request.Name, request.ParentId, request.IsActive);
        db.Folders.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        return FolderDto.From(entity);
    }
}
