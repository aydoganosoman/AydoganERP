using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using Shared.Application.Abstractions;
using Shared.Application.Models;

namespace Shared.Application.Categories;

public record ListCategoriesQuery : IRequest<IReadOnlyList<CategoryDto>>, ISharedRequest;
public record GetCategoryByIdQuery(Guid Id) : IRequest<CategoryDto>, ISharedRequest;

public class ListCategoriesHandler(ISharedDbContext db) : IRequestHandler<ListCategoriesQuery, IReadOnlyList<CategoryDto>>
{
    public async Task<IReadOnlyList<CategoryDto>> Handle(ListCategoriesQuery request, CancellationToken cancellationToken)
    {
        return await db.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto(c.Id, c.Name, c.Description, c.ParentId))
            .ToListAsync(cancellationToken);
    }
}

public class GetCategoryByIdHandler(ISharedDbContext db) : IRequestHandler<GetCategoryByIdQuery, CategoryDto>
{
    public async Task<CategoryDto> Handle(GetCategoryByIdQuery request, CancellationToken cancellationToken)
    {
        var entity = await db.Categories.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı kategori bulunamadı.");
        return CategoryDto.From(entity);
    }
}
