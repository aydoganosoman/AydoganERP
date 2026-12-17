using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using Shared.Application.Abstractions;
using Shared.Application.Models;

namespace Shared.Application.Folders;

public record ListFoldersQuery : IRequest<IReadOnlyList<FolderDto>>, ISharedRequest;
public record GetFolderByIdQuery(Guid Id) : IRequest<FolderDto>, ISharedRequest;

public class ListFoldersHandler(ISharedDbContext db) : IRequestHandler<ListFoldersQuery, IReadOnlyList<FolderDto>>
{
    public async Task<IReadOnlyList<FolderDto>> Handle(ListFoldersQuery request, CancellationToken cancellationToken)
    {
        return await db.Folders
            .AsNoTracking()
            .OrderBy(f => f.Name)
            .Select(f => new FolderDto(f.Id, f.Name, f.ParentId))
            .ToListAsync(cancellationToken);
    }
}

public class GetFolderByIdHandler(ISharedDbContext db) : IRequestHandler<GetFolderByIdQuery, FolderDto>
{
    public async Task<FolderDto> Handle(GetFolderByIdQuery request, CancellationToken cancellationToken)
    {
        var entity = await db.Folders.AsNoTracking()
            .FirstOrDefaultAsync(f => f.Id == request.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı klasör bulunamadı.");
        return FolderDto.From(entity);
    }
}
