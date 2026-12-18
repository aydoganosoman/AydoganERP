using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using Shared.Application.Abstractions;
using Shared.Application.Models;
using Shared.Domain.Entities;

namespace Shared.Application.Categories;

/// <param name="Active">Only active (true) or only passive (false) categories; all when null.</param>
/// <param name="Usage">
/// Only categories offered there: those without a group, or whose group is unmarked or marked for it.
/// </param>
public record ListCategoriesQuery(bool? Active = null, UsageArea? Usage = null)
    : IRequest<IReadOnlyList<CategoryDto>>,
        ISharedRequest;

public record GetCategoryByIdQuery(Guid Id) : IRequest<CategoryDto>, ISharedRequest;

public class ListCategoriesHandler(ISharedDbContext db) : IRequestHandler<ListCategoriesQuery, IReadOnlyList<CategoryDto>>
{
    public async Task<IReadOnlyList<CategoryDto>> Handle(ListCategoriesQuery request, CancellationToken cancellationToken)
    {
        var query = db.Categories.AsNoTracking();
        if (request.Active.HasValue)
        {
            query = query.Where(c => c.IsActive == request.Active.Value);
        }

        if (request.Usage is { } usage and not UsageArea.None)
        {
            query = query.Where(c =>
                c.GroupId == null
                || db.Groups.Any(g => g.Id == c.GroupId && (g.UsageArea == UsageArea.None || (g.UsageArea & usage) != 0))
            );
        }

        return await query
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto(c.Id, c.Name, c.Description, c.ParentId, c.GroupId, c.IsActive))
            .ToListAsync(cancellationToken);
    }
}

public class GetCategoryByIdHandler(ISharedDbContext db) : IRequestHandler<GetCategoryByIdQuery, CategoryDto>
{
    public async Task<CategoryDto> Handle(GetCategoryByIdQuery request, CancellationToken cancellationToken)
    {
        var entity =
            await db.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı kategori bulunamadı.");
        return CategoryDto.From(entity);
    }
}
