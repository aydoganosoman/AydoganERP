using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Despatches.Common;

namespace Finance.Application.Features.Despatches.Commands.DeleteDespatch;

public class DeleteDespatchCommandHandler : ICommandHandler<DeleteDespatchCommand, bool>
{
    private readonly IFinanceDbContext _db;

    public DeleteDespatchCommandHandler(IFinanceDbContext db) => _db = db;

    public async Task<bool> Handle(DeleteDespatchCommand request, CancellationToken cancellationToken)
    {
        var despatch = await DespatchQueries.LoadAsync(_db, request.Id, cancellationToken);
        despatch.EnsureCanDelete();
        _db.Despatches.Remove(despatch);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
