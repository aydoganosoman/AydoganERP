using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using Shared.Application.Abstractions;
using Shared.Application.Features.Folders.Dtos;

namespace Shared.Application.Features.Folders.Queries.GetFolderById;

public class GetFolderByIdQueryHandler(ISharedDbContext db) : IQueryHandler<GetFolderByIdQuery, FolderDto>
{
    public async Task<FolderDto> Handle(GetFolderByIdQuery request, CancellationToken cancellationToken)
    {
        var entity = await db.Folders.AsNoTracking()
            .FirstOrDefaultAsync(f => f.Id == request.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı klasör bulunamadı.");
        return FolderDto.From(entity);
    }
}
