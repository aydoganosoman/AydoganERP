using BuildingBlocks.Application.Messaging;
using Shared.Application.Abstractions;

namespace Shared.Application.Features.Categories.Commands.DeleteCategory;

public class DeleteCategoryCommandHandler(ISharedDbContext db) : ICommandHandler<DeleteCategoryCommand, bool>
{
    public async Task<bool> Handle(DeleteCategoryCommand request, CancellationToken cancellationToken)
    {
        var entity =
            await db.Categories.FindAsync([request.Id], cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı kategori bulunamadı.");
        db.Categories.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
