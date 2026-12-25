using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Allocations.Common;

namespace Finance.Application.Features.Allocations.Commands.RemoveAllocation;

public sealed class RemoveAllocationCommandHandler : ICommandHandler<RemoveAllocationCommand, bool>
{
    private readonly IFinanceDbContext _db;

    public RemoveAllocationCommandHandler(IFinanceDbContext db)
    {
        _db = db;
    }

    public async Task<bool> Handle(RemoveAllocationCommand request, CancellationToken cancellationToken)
    {
        await PaymentAllocationService.RemoveAllocationAsync(_db, request.AllocationId, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
