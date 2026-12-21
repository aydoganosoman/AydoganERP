using Shared.Domain.Entities;

namespace Shared.Application.Features.Folders.Dtos;

public record FolderDto(Guid Id, string Name, Guid? ParentId, bool IsActive)
{
    public static FolderDto From(Folder f) => new(f.Id, f.Name, f.ParentId, f.IsActive);
}
