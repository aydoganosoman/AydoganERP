using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Warehouses.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.Warehouses.Queries.ListTransferTargetWarehouses;

public sealed class ListTransferTargetWarehousesQueryHandler(IInventoryDbContext db)
    : IQueryHandler<ListTransferTargetWarehousesQuery, IReadOnlyList<TransferTargetWarehouseDto>>
{
    public Task<IReadOnlyList<TransferTargetWarehouseDto>> Handle(
        ListTransferTargetWarehousesQuery request,
        CancellationToken cancellationToken) =>
        db.ExecuteWithCompanyBranchScopeAsync<IReadOnlyList<TransferTargetWarehouseDto>>(async () =>
        {
            var query = db.Warehouses.AsNoTracking().Where(w => w.IsActive);
            if (!string.IsNullOrWhiteSpace(request.Q))
            {
                var term = request.Q.Trim().ToLower();
                query = query.Where(w => w.Code.ToLower().Contains(term) || w.Name.ToLower().Contains(term));
            }

            return await (
                from w in query
                join b in db.BranchSnapshots.AsNoTracking() on w.BranchId equals b.Id into branches
                from branch in branches.DefaultIfEmpty()
                orderby w.Code
                select new TransferTargetWarehouseDto(
                    w.Id,
                    w.Code,
                    w.Name,
                    w.BranchId,
                    branch != null ? branch.Code : null,
                    branch != null ? branch.Name : null))
                .ToListAsync(cancellationToken);
        }, cancellationToken);
}
