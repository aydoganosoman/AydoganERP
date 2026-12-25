using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using CompanySettings.Contracts;
using Inventory.Application.Abstractions;
using Inventory.Application.Common.Helpers;
using Inventory.Application.Features.StockVouchers.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.StockVouchers.Commands.DispatchStockVoucher;

public class DispatchStockVoucherCommandHandler(IInventoryDbContext db, IStockSettings settings)
    : ICommandHandler<DispatchStockVoucherCommand, StockVoucherDto>
{
    public async Task<StockVoucherDto> Handle(DispatchStockVoucherCommand request, CancellationToken cancellationToken)
    {
        await db.LockDocumentAsync(request.Id, cancellationToken);
        var voucher = await db.StockVouchers.Include(v => v.Lines)
            .FirstOrDefaultAsync(v => v.Id == request.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı stok fişi bulunamadı.");

        Guard.Against(voucher.VoucherType != StockVoucherType.Transfer || voucher.AutoReceive,
            "Sevk işlemi yalnızca iki adımlı transfer fişlerinde kullanılabilir.");
        Guard.Against(voucher.Status != StockVoucherStatus.Draft, "Yalnızca taslak durumundaki transfer fişi sevk edilebilir.");
        Guard.Against(voucher.Lines.Count == 0, "Fişte en az bir kalem bulunmalıdır.");

        var sourceWarehouse = await StockLedgerService.ResolveActiveWarehouseAsync(db, voucher.WarehouseId, cancellationToken);
        var targetWarehouse = await StockLedgerService.ResolveActiveWarehouseAsync(db, voucher.TargetWarehouseId!.Value, cancellationToken);

        var productIds = voucher.Lines.Select(l => l.ProductId).Distinct().OrderBy(id => id).ToArray();
        var warehouseIds = new[] { sourceWarehouse.Id, targetWarehouse.Id }.Distinct().OrderBy(id => id).ToArray();

        await db.LockProductsAsync(productIds, cancellationToken);
        await db.LockWarehouseStocksAsync(warehouseIds, productIds, cancellationToken);

        var products = await db.Products.Include(p => p.Units)
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var policy = await StockLedgerService.ResolveNegativeStockPolicyAsync(
            sourceWarehouse, settings, db.CurrentDbTransaction, cancellationToken);
        var warnings = new List<string>();
        var now = DateTime.UtcNow;
        var reference = voucher.ReferenceDocument ?? voucher.VoucherNumber;

        foreach (var line in voucher.Lines.OrderBy(l => l.LineNumber))
        {
            if (!products.TryGetValue(line.ProductId, out var product))
            {
                throw new KeyNotFoundException($"{line.ProductId} numaralı ürün bulunamadı.");
            }

            Guard.Against(product.ProductType != ProductType.Goods, $"'{product.Sku}' hizmet kartıdır; transfer edilemez.");

            var unit = product.FindUnit(line.UnitCode);
            var enteredUnitCode = string.IsNullOrWhiteSpace(line.UnitCode) ? null : line.UnitCode.Trim().ToUpperInvariant();
            if (enteredUnitCode is not null && enteredUnitCode != product.UnitCode && unit is null)
            {
                throw new DomainException($"{product.Sku}: '{enteredUnitCode}' birimi ürün kartında tanımlı değil.");
            }

            var baseQty = Math.Round(line.Quantity * (unit?.Multiplier ?? 1m), 4, MidpointRounding.AwayFromZero);
            Guard.Against(baseQty <= 0, $"{product.Sku}: sevk miktarı pozitif olmalıdır.");

            await StockTraceabilityService.ValidateLocationAsync(db, sourceWarehouse.Id, line.LocationId, cancellationToken);
            var sourceStock = await StockLedgerService.GetOrCreateWarehouseStockAsync(
                db, sourceWarehouse.Id, product.Id, cancellationToken);
            var transferUnitCost = line.UnitCost ?? (sourceStock.AverageUnitCost > 0 ? sourceStock.AverageUnitCost : null);
            var sourceLotId = await StockTraceabilityService.ApplyLotAsync(
                db, product, sourceWarehouse.Id, line.LocationId, line.LotNumber, line.ExpiryDate, -baseQty, transferUnitCost, cancellationToken);
            await StockTraceabilityService.ApplySerialsForDispatchAsync(
                db, product, sourceWarehouse.Id, baseQty, line.SerialNumbers, cancellationToken);

            var result = await StockLedgerService.ApplyMovementAsync(
                db, product, sourceWarehouse, -baseQty, StockMovementType.Transfer, policy, throwOnBlock: true,
                referenceDocument: reference, notes: line.Notes ?? voucher.Notes,
                unitCode: unit?.UnitCode, unitQuantity: unit is null ? null : -line.Quantity,
                movedAt: now, sourceType: StockMovement.SourceVoucher, sourceId: voucher.Id,
                counterWarehouseId: targetWarehouse.Id, voucherId: voucher.Id, unitCost: transferUnitCost,
                reasonCode: voucher.ReasonCode, locationId: line.LocationId, lotId: sourceLotId,
                serialNumber: line.SerialNumbers.Count == 1 ? line.SerialNumbers[0] : null,
                cancellationToken: cancellationToken);
            if (result.Warning is not null) warnings.Add(result.Warning);

            var targetStock = await StockLedgerService.GetOrCreateWarehouseStockAsync(
                db, targetWarehouse.Id, product.Id, cancellationToken);
            targetStock.AdjustInTransitIn(baseQty);
        }

        voucher.MarkDispatched(now);
        await db.SaveChangesAsync(cancellationToken);

        return StockVoucherDto.From(voucher, warnings);
    }
}
