using BuildingBlocks.Application.Messaging;
using Shared.Application.Abstractions;
using Shared.Application.Features.Categories.Common;
using Shared.Application.Features.Categories.Dtos;

namespace Shared.Application.Features.Categories.Commands.UpdateCategory;

public class UpdateCategoryCommandHandler(ISharedDbContext db) : ICommandHandler<UpdateCategoryCommand, CategoryDto>
{
    public async Task<CategoryDto> Handle(UpdateCategoryCommand request, CancellationToken cancellationToken)
    {
        var entity =
            await db.Categories.FindAsync([request.Id], cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı kategori bulunamadı.");
        await CategoryGroups.EnsureExistsAsync(db, request.GroupId, cancellationToken);
        entity.Update(request.Name, request.Description, request.ParentId, request.GroupId, request.IsActive);
        await db.SaveChangesAsync(cancellationToken);
        return CategoryDto.From(entity);
    }
}
