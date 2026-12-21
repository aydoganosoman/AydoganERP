using BuildingBlocks.Application.Messaging;
using Shared.Application.Abstractions;
using Shared.Application.Features.Folders.Dtos;

namespace Shared.Application.Features.Folders.Queries.ListFolders;

/// <param name="Active">Only active (true) or only passive (false) folders; all when null.</param>
public record ListFoldersQuery(bool? Active = null) : IQuery<IReadOnlyList<FolderDto>>, ISharedRequest;
