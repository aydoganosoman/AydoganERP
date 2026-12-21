using BuildingBlocks.Application.Messaging;
using Shared.Application.Abstractions;
using Shared.Application.Features.Folders.Dtos;

namespace Shared.Application.Features.Folders.Commands.UpdateFolder;

public record UpdateFolderCommand(Guid Id, string Name, Guid? ParentId, bool IsActive = true) : ICommand<FolderDto>, ISharedRequest;
