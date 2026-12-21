using BuildingBlocks.Application.Messaging;
using Shared.Application.Abstractions;
using Shared.Application.Features.Folders.Dtos;

namespace Shared.Application.Features.Folders.Queries.GetFolderById;

public record GetFolderByIdQuery(Guid Id) : IQuery<FolderDto>, ISharedRequest;
