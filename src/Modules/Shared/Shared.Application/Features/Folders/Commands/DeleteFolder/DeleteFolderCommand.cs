using BuildingBlocks.Application.Messaging;
using Shared.Application.Abstractions;

namespace Shared.Application.Features.Folders.Commands.DeleteFolder;

public record DeleteFolderCommand(Guid Id) : ICommand<bool>, ISharedRequest;
