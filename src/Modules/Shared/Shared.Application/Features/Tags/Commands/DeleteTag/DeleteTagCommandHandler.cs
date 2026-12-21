using BuildingBlocks.Application.Messaging;
using Shared.Application.Abstractions;

namespace Shared.Application.Features.Tags.Commands.DeleteTag;

public class DeleteTagCommandHandler(ISharedDbContext db) : ICommandHandler<DeleteTagCommand, bool>
{
    public async Task<bool> Handle(DeleteTagCommand request, CancellationToken cancellationToken)
    {
        var entity = await db.Tags.FindAsync([request.Id], cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı etiket bulunamadı.");
        db.Tags.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
