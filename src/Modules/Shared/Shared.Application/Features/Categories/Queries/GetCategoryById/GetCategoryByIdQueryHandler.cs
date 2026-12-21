using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using Shared.Application.Abstractions;
using Shared.Application.Features.Categories.Dtos;

namespace Shared.Application.Features.Categories.Queries.GetCategoryById;

public class GetCategoryByIdQueryHandler(ISharedDbContext db) : IQueryHandler<GetCategoryByIdQuery, CategoryDto>
{
    public async Task<CategoryDto> Handle(GetCategoryByIdQuery request, CancellationToken cancellationToken)
    {
        var entity =
            await db.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı kategori bulunamadı.");
        return CategoryDto.From(entity);
    }
}
