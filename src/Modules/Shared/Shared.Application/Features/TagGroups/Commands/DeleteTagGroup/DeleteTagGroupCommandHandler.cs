using BuildingBlocks.Application.Messaging;
using Shared.Application.Abstractions;

namespace Shared.Application.Features.TagGroups.Commands.DeleteTagGroup;

public class DeleteTagGroupCommandHandler(ISharedDbContext db) : ICommandHandler<DeleteTagGroupCommand, bool>
{
    public async Task<bool> Handle(DeleteTagGroupCommand request, CancellationToken cancellationToken)
    {
        var entity = await db.TagGroups.FindAsync([request.Id], cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı etiket grubu bulunamadı.");
        db.TagGroups.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
