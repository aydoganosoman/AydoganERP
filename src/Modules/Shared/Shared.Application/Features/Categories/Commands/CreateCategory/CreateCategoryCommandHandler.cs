using BuildingBlocks.Application.Messaging;
using Shared.Application.Abstractions;
using Shared.Application.Features.Categories.Common;
using Shared.Application.Features.Categories.Dtos;
using Shared.Domain.Entities;

namespace Shared.Application.Features.Categories.Commands.CreateCategory;

public class CreateCategoryCommandHandler(ISharedDbContext db) : ICommandHandler<CreateCategoryCommand, CategoryDto>
{
    public async Task<CategoryDto> Handle(CreateCategoryCommand request, CancellationToken cancellationToken)
    {
        await CategoryGroups.EnsureExistsAsync(db, request.GroupId, cancellationToken);
        var entity = new Category(
            Guid.NewGuid(),
            request.Name,
            request.Description,
            request.ParentId,
            request.GroupId,
            request.IsActive);
        db.Categories.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        return CategoryDto.From(entity);
    }
}
