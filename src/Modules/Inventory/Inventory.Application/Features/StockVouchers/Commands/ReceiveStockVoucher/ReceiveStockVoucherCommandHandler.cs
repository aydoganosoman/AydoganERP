using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using CompanySettings.Contracts;
using Inventory.Application.Abstractions;
using Inventory.Application.Common.Helpers;
using Inventory.Application.Features.StockVouchers.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using CompanySettings.Contracts.Enums;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.StockVouchers.Commands.ReceiveStockVoucher;

public class ReceiveStockVoucherCommandHandler(IInventoryDbContext db, ITenantContext context)
    : ICommandHandler<ReceiveStockVoucherCommand, StockVoucherDto>
{
    public async Task<StockVoucherDto> Handle(ReceiveStockVoucherCommand request, CancellationToken cancellationToken)
    {
        await db.LockDocumentAsync(request.Id, cancellationToken);
        var voucher = await db.StockVouchers.Include(v => v.Lines)
            .FirstOrDefaultAsync(v => v.Id == request.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı stok fişi bulunamadı.");

        if (!context.IsAllBranchesScope && voucher.TargetBranchId.HasValue && context.BranchId != voucher.TargetBranchId.Value)
        {
            throw new ForbiddenAccessException();
        }

        Guard.Against(voucher.VoucherType != StockVoucherType.Transfer || voucher.AutoReceive,
            "Teslim alma işlemi yalnızca iki adımlı transfer fişlerinde kullanılabilir.");
        Guard.Against(voucher.Status != StockVoucherStatus.InTransit,
            "Yalnızca yolda (InTransit) durumundaki transfer fişi teslim alınabilir.");

        var targetWarehouse = await StockLedgerService.ResolveActiveWarehouseAsync(db, voucher.TargetWarehouseId!.Value, cancellationToken);
        var productIds = voucher.Lines.Select(l => l.ProductId).Distinct().OrderBy(id => id).ToArray();

        await db.LockProductsAsync(productIds, cancellationToken);
        await db.LockWarehouseStocksAsync([targetWarehouse.Id], productIds, cancellationToken);

        var products = await db.Products.Include(p => p.Units)
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var dispatchedMovements = await db.ExecuteWithCompanyBranchScopeAsync(
            () => db.StockMovements.AsNoTracking()
                .Where(m => m.SourceType == StockMovement.SourceVoucher
                    && m.SourceId == voucher.Id
                    && m.WarehouseId == voucher.WarehouseId)
                .ToDictionaryAsync(m => m.ProductId, cancellationToken),
            cancellationToken);

        var now = DateTime.UtcNow;
        var reference = voucher.ReferenceDocument ?? voucher.VoucherNumber;

        var hasCrossBranchSerials = voucher.TargetBranchId.HasValue
            && voucher.TargetBranchId.Value != voucher.BranchId
            && voucher.Lines.Any(l => l.SerialNumbers.Count > 0);

        async Task ApplyLinesAsync()
        {
            foreach (var line in voucher.Lines.OrderBy(l => l.LineNumber))
            {
                if (!products.TryGetValue(line.ProductId, out var product))
                {
                    throw new KeyNotFoundException($"{line.ProductId} numaralı ürün bulunamadı.");
                }

                var baseQty = dispatchedMovements.TryGetValue(line.ProductId, out var outMovement)
                    ? Math.Abs(outMovement.Quantity)
                    : Math.Round(line.Quantity * (product.FindUnit(line.UnitCode)?.Multiplier ?? 1m), 4, MidpointRounding.AwayFromZero);

                await StockTraceabilityService.ValidateLocationAsync(db, targetWarehouse.Id, line.TargetLocationId, cancellationToken);
                var unitCost = outMovement?.UnitCost ?? line.UnitCost;
                var targetLotId = await StockTraceabilityService.ApplyLotAsync(
                    db, product, targetWarehouse.Id, line.TargetLocationId, line.LotNumber, line.ExpiryDate, baseQty, unitCost, cancellationToken);
                await StockTraceabilityService.ApplySerialsForReceiveAsync(
                    db, product, targetWarehouse.Id, line.TargetLocationId, targetLotId, line.SerialNumbers, cancellationToken);

                var targetStock = await StockLedgerService.GetOrCreateWarehouseStockAsync(
                    db, targetWarehouse.Id, product.Id, cancellationToken, targetWarehouse.BranchId);
                targetStock.AdjustInTransitIn(-baseQty);

                await StockLedgerService.ApplyMovementAsync(
                    db, product, targetWarehouse, baseQty, StockMovementType.Transfer, NegativeStockPolicy.Allow, throwOnBlock: false,
                    referenceDocument: reference, notes: line.Notes ?? voucher.Notes,
                    unitCode: outMovement?.UnitCode,
                    unitQuantity: outMovement?.UnitQuantity.HasValue == true ? Math.Abs(outMovement.UnitQuantity.Value) : null,
                    movedAt: now, sourceType: StockMovement.SourceVoucher, sourceId: voucher.Id,
                    counterWarehouseId: voucher.WarehouseId, voucherId: voucher.Id, unitCost: unitCost,
                    reasonCode: voucher.ReasonCode, locationId: line.TargetLocationId, lotId: targetLotId,
                    serialNumber: line.SerialNumbers.Count == 1 ? line.SerialNumbers[0] : null,
                    cancellationToken: cancellationToken);
            }

            voucher.MarkPosted(now);
            await db.SaveChangesAsync(cancellationToken);
        }

        if (hasCrossBranchSerials)
        {
            await db.ExecuteWithCompanyBranchScopeAsync(ApplyLinesAsync, cancellationToken);
        }
        else
        {
            await ApplyLinesAsync();
        }

        return StockVoucherDto.From(voucher);
    }
}
