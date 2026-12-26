using BuildingBlocks.Application.Messaging;
using CompanySettings.Contracts;
using Inventory.Application.Abstractions;
using Inventory.Application.Common.Helpers;
using Inventory.Application.Features.StockVouchers.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using CompanySettings.Contracts.Enums;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.StockVouchers.Commands.CancelStockVoucher;

public class CancelStockVoucherCommandHandler(IInventoryDbContext db)
    : ICommandHandler<CancelStockVoucherCommand, StockVoucherDto>
{
    public async Task<StockVoucherDto> Handle(CancelStockVoucherCommand request, CancellationToken cancellationToken)
    {
        await db.LockDocumentAsync(request.Id, cancellationToken);
        var voucher = await db.StockVouchers.Include(v => v.Lines)
            .FirstOrDefaultAsync(v => v.Id == request.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı stok fişi bulunamadı.");

        var previousStatus = voucher.Status;
        var now = DateTime.UtcNow;

        var isCrossBranch = voucher.TargetBranchId.HasValue && voucher.TargetBranchId.Value != voucher.BranchId;

        async Task CancelCoreAsync()
        {
            if (previousStatus is StockVoucherStatus.InTransit or StockVoucherStatus.Posted)
            {
                var originals = await db.StockMovements.AsNoTracking()
                    .Where(m => m.SourceType == StockMovement.SourceVoucher && m.SourceId == voucher.Id)
                    .ToListAsync(cancellationToken);

                var reversedPairs = (await db.StockMovements
                    .Where(m => m.SourceType == StockMovement.SourceVoucherCancellation && m.SourceId == voucher.Id)
                    .Select(m => new { m.WarehouseId, m.ProductId })
                    .ToListAsync(cancellationToken))
                    .Select(x => (x.WarehouseId, x.ProductId))
                    .ToHashSet();

                var open = originals.Where(m => !reversedPairs.Contains((m.WarehouseId, m.ProductId))).ToList();
                var productIds = open.Select(m => m.ProductId).Distinct().OrderBy(id => id).ToArray();
                var warehouseIds = open.Select(m => m.WarehouseId)
                    .Concat(previousStatus == StockVoucherStatus.InTransit && voucher.TargetWarehouseId.HasValue
                        ? [voucher.TargetWarehouseId.Value]
                        : [])
                    .Distinct()
                    .OrderBy(id => id)
                    .ToArray();

                if (productIds.Length > 0)
                {
                    await db.LockProductsAsync(productIds, cancellationToken);
                    await db.LockWarehouseStocksAsync(warehouseIds, productIds, cancellationToken);

                    var products = await db.Products.Where(p => productIds.Contains(p.Id))
                        .ToDictionaryAsync(p => p.Id, cancellationToken);
                    var warehouses = await db.Warehouses.Where(w => warehouseIds.Contains(w.Id))
                        .ToDictionaryAsync(w => w.Id, cancellationToken);

                    var reference = voucher.ReferenceDocument ?? voucher.VoucherNumber;
                    foreach (var original in open.Where(m => products.ContainsKey(m.ProductId) && warehouses.ContainsKey(m.WarehouseId)))
                    {
                        await StockLedgerService.ApplyMovementAsync(
                            db,
                            products[original.ProductId],
                            warehouses[original.WarehouseId],
                            -original.Quantity,
                            StockMovementType.Adjustment,
                            NegativeStockPolicy.Allow,
                            throwOnBlock: false,
                            referenceDocument: reference,
                            notes: request.Reason ?? $"{voucher.VoucherNumber} fiş iptali",
                            unitCode: original.UnitCode,
                            unitQuantity: original.UnitQuantity.HasValue ? -original.UnitQuantity.Value : null,
                            movedAt: now,
                            sourceType: StockMovement.SourceVoucherCancellation,
                            sourceId: voucher.Id,
                            counterWarehouseId: original.CounterWarehouseId,
                            voucherId: voucher.Id,
                            unitCost: original.UnitCost,
                            reasonCode: original.ReasonCode,
                            cancellationToken: cancellationToken);
                    }

                    if (previousStatus == StockVoucherStatus.InTransit && voucher.TargetWarehouseId.HasValue)
                    {
                        foreach (var outMovement in open.Where(m => m.WarehouseId == voucher.WarehouseId))
                        {
                            var targetStock = await StockLedgerService.GetOrCreateWarehouseStockAsync(
                                db, voucher.TargetWarehouseId.Value, outMovement.ProductId, cancellationToken, voucher.TargetBranchId);
                            targetStock.AdjustInTransitIn(-Math.Abs(outMovement.Quantity));
                        }

                        var reservedSerials = voucher.Lines.SelectMany(l => l.SerialNumbers).ToList();
                        await StockTraceabilityService.ReleaseSerialsForInTransitCancelAsync(db, reservedSerials, cancellationToken);
                    }
                }
            }

            voucher.MarkCancelled(now, request.Reason);
            await db.SaveChangesAsync(cancellationToken);
        }

        if (isCrossBranch)
        {
            await db.ExecuteWithCompanyBranchScopeAsync(CancelCoreAsync, cancellationToken);
        }
        else
        {
            await CancelCoreAsync();
        }

        return StockVoucherDto.From(voucher);
    }
}
