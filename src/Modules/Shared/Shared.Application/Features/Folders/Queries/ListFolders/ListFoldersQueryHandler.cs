using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using Shared.Application.Abstractions;
using Shared.Application.Features.Folders.Dtos;

namespace Shared.Application.Features.Folders.Queries.ListFolders;

public class ListFoldersQueryHandler(ISharedDbContext db) : IQueryHandler<ListFoldersQuery, IReadOnlyList<FolderDto>>
{
    public async Task<IReadOnlyList<FolderDto>> Handle(ListFoldersQuery request, CancellationToken cancellationToken)
    {
        var query = db.Folders.AsNoTracking();
        if (request.Active.HasValue)
        {
            query = query.Where(f => f.IsActive == request.Active.Value);
        }

        return await query
            .OrderBy(f => f.Name)
            .Select(f => new FolderDto(f.Id, f.Name, f.ParentId, f.IsActive))
            .ToListAsync(cancellationToken);
    }
}
