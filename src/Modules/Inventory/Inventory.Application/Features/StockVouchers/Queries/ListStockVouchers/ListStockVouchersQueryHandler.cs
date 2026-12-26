using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockVouchers.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.StockVouchers.Queries.ListStockVouchers;

public class ListStockVouchersQueryHandler(IInventoryDbContext db)
    : IQueryHandler<ListStockVouchersQuery, PagedResult<StockVoucherListItemDto>>
{
    public async Task<PagedResult<StockVoucherListItemDto>> Handle(
        ListStockVouchersQuery request,
        CancellationToken cancellationToken)
    {
        var page = request.Page > 0 ? request.Page : 1;
        var pageSize = request.PageSize is > 0 and <= 200 ? request.PageSize : 50;

        var query = db.StockVouchers.AsNoTracking();

        if (request.VoucherType.HasValue)
            query = query.Where(v => v.VoucherType == request.VoucherType.Value);

        if (request.Status.HasValue)
            query = query.Where(v => v.Status == request.Status.Value);

        if (request.WarehouseId.HasValue)
            query = query.Where(v => v.WarehouseId == request.WarehouseId.Value || v.TargetWarehouseId == request.WarehouseId.Value);

        if (request.BranchId.HasValue)
            query = query.Where(v => v.BranchId == request.BranchId.Value || v.TargetBranchId == request.BranchId.Value);

        if (request.From.HasValue)
            query = query.Where(v => v.VoucherDate >= DateTime.SpecifyKind(request.From.Value, DateTimeKind.Utc));

        if (request.To.HasValue)
            query = query.Where(v => v.VoucherDate <= DateTime.SpecifyKind(request.To.Value, DateTimeKind.Utc));

        if (!string.IsNullOrWhiteSpace(request.Q))
        {
            var term = request.Q.Trim().ToLower();
            query = query.Where(v =>
                v.VoucherNumber.ToLower().Contains(term) ||
                (v.ReferenceDocument != null && v.ReferenceDocument.ToLower().Contains(term)) ||
                (v.ReasonCode != null && v.ReasonCode.ToLower().Contains(term)));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await (
            from v in query
            join b in db.BranchSnapshots.AsNoTracking() on v.BranchId equals b.Id into branches
            from branch in branches.DefaultIfEmpty()
            orderby v.VoucherDate descending, v.CreatedAt descending
            select new StockVoucherListItemDto(
                v.Id,
                v.VoucherNumber,
                v.VoucherType,
                v.Status,
                v.WarehouseId,
                v.TargetWarehouseId,
                v.AutoReceive,
                v.VoucherDate,
                v.ReasonCode,
                v.ReferenceDocument,
                v.Lines.Count,
                v.DispatchedAt,
                v.PostedAt,
                v.CancelledAt,
                v.BranchId,
                branch != null ? branch.Code : null,
                branch != null ? branch.Name : null,
                v.TargetBranchId))
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<StockVoucherListItemDto>(items, page, pageSize, total);
    }
}
