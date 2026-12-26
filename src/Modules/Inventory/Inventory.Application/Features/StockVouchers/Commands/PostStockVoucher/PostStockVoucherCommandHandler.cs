using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using CompanySettings.Contracts;
using Inventory.Application.Abstractions;
using Inventory.Application.Common.Helpers;
using Inventory.Application.Features.StockVouchers.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using CompanySettings.Contracts.Enums;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.StockVouchers.Commands.PostStockVoucher;

public class PostStockVoucherCommandHandler(IInventoryDbContext db, IStockSettings settings, ICurrentUserService user)
    : ICommandHandler<PostStockVoucherCommand, StockVoucherDto>
{
    public async Task<StockVoucherDto> Handle(PostStockVoucherCommand request, CancellationToken cancellationToken)
    {
        await db.LockDocumentAsync(request.Id, cancellationToken);
        var voucher = await db.StockVouchers.Include(v => v.Lines)
            .FirstOrDefaultAsync(v => v.Id == request.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı stok fişi bulunamadı.");

        Guard.Against(voucher.VoucherType == StockVoucherType.Transfer && !voucher.AutoReceive,
            "İki adımlı transfer fişi önce sevk edilmeli (/dispatch), ardından teslim alınmalıdır (/receive).");
        Guard.Against(voucher.Status != StockVoucherStatus.Draft, "Yalnızca taslak durumundaki fiş onaylanabilir.");
        Guard.Against(voucher.Lines.Count == 0, "Fişte en az bir kalem bulunmalıdır.");

        var isCrossBranch = voucher.TargetBranchId.HasValue && voucher.TargetBranchId.Value != voucher.BranchId;
        if (isCrossBranch && !user.CanAccessAllBranches)
        {
            throw new ForbiddenAccessException();
        }

        var warnings = new List<string>();
        if (isCrossBranch)
        {
            await db.ExecuteWithCompanyBranchScopeAsync(async () =>
            {
                await PostCoreAsync(voucher, warnings, cancellationToken);
                await db.SaveChangesAsync(cancellationToken);
            }, cancellationToken);
        }
        else
        {
            await PostCoreAsync(voucher, warnings, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
        }

        return StockVoucherDto.From(voucher, warnings);
    }

    private async Task PostCoreAsync(StockVoucher voucher, List<string> warnings, CancellationToken cancellationToken)
    {
        var warehouse = await StockLedgerService.ResolveActiveWarehouseAsync(db, voucher.WarehouseId, cancellationToken);
        Warehouse? targetWarehouse = voucher.TargetWarehouseId.HasValue
            ? await StockLedgerService.ResolveActiveWarehouseAsync(db, voucher.TargetWarehouseId.Value, cancellationToken)
            : null;

        var productIds = voucher.Lines.Select(l => l.ProductId).Distinct().OrderBy(id => id).ToArray();
        var warehouseIds = targetWarehouse is null
            ? new[] { warehouse.Id }
            : new[] { warehouse.Id, targetWarehouse.Id }.Distinct().OrderBy(id => id).ToArray();

        await db.LockProductsAsync(productIds, cancellationToken);
        await db.LockWarehouseStocksAsync(warehouseIds, productIds, cancellationToken);

        var products = await db.Products.Include(p => p.Units)
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var sourcePolicy = await StockLedgerService.ResolveNegativeStockPolicyAsync(
            warehouse, settings, db.CurrentDbTransaction, cancellationToken);
        var targetPolicy = targetWarehouse is null
            ? NegativeStockPolicy.Allow
            : await StockLedgerService.ResolveNegativeStockPolicyAsync(
                targetWarehouse, settings, db.CurrentDbTransaction, cancellationToken);

        var movementType = MapMovementType(voucher.VoucherType);
        var reference = voucher.ReferenceDocument ?? voucher.VoucherNumber;

        foreach (var line in voucher.Lines.OrderBy(l => l.LineNumber))
        {
            if (!products.TryGetValue(line.ProductId, out var product))
            {
                throw new KeyNotFoundException($"{line.ProductId} numaralı ürün bulunamadı.");
            }

            Guard.Against(product.ProductType != ProductType.Goods, $"'{product.Sku}' hizmet kartıdır; stok hareketi oluşturulamaz.");

            var unit = product.FindUnit(line.UnitCode);
            var enteredUnitCode = string.IsNullOrWhiteSpace(line.UnitCode) ? null : line.UnitCode.Trim().ToUpperInvariant();
            if (enteredUnitCode is not null && enteredUnitCode != product.UnitCode && unit is null)
            {
                throw new DomainException($"{product.Sku}: '{enteredUnitCode}' birimi ürün kartında tanımlı değil.");
            }

            var multiplier = unit?.Multiplier ?? 1m;
            var baseQty = Math.Round(line.Quantity * multiplier, 4, MidpointRounding.AwayFromZero);
            Guard.Against(baseQty == 0, $"{product.Sku}: temel birimdeki miktar sıfır olamaz.");

            if (voucher.VoucherType == StockVoucherType.Transfer)
            {
                await StockTraceabilityService.ValidateLocationAsync(db, warehouse.Id, line.LocationId, cancellationToken);
                await StockTraceabilityService.ValidateLocationAsync(db, targetWarehouse!.Id, line.TargetLocationId, cancellationToken);

                var sourceStock = await StockLedgerService.GetOrCreateWarehouseStockAsync(
                    db, warehouse.Id, product.Id, cancellationToken, warehouse.BranchId);
                var transferUnitCost = line.UnitCost ?? (sourceStock.AverageUnitCost > 0 ? sourceStock.AverageUnitCost : null);

                var sourceLotId = await StockTraceabilityService.ApplyLotAsync(
                    db, product, warehouse.Id, line.LocationId, line.LotNumber, line.ExpiryDate, -baseQty, transferUnitCost, cancellationToken);
                var targetLotId = await StockTraceabilityService.ApplyLotAsync(
                    db, product, targetWarehouse.Id, line.TargetLocationId, line.LotNumber, line.ExpiryDate, baseQty, transferUnitCost, cancellationToken);
                await StockTraceabilityService.ApplySerialsForOneStepTransferAsync(
                    db, product, warehouse.Id, targetWarehouse.Id, line.TargetLocationId, targetLotId, baseQty, line.SerialNumbers, cancellationToken);
                var singleSerial = line.SerialNumbers.Count == 1 ? line.SerialNumbers[0] : null;

                var outResult = await StockLedgerService.ApplyMovementAsync(
                    db, product, warehouse, -baseQty, StockMovementType.Transfer, sourcePolicy, throwOnBlock: true,
                    referenceDocument: reference, notes: line.Notes ?? voucher.Notes,
                    unitCode: unit?.UnitCode, unitQuantity: unit is null ? null : -line.Quantity,
                    movedAt: voucher.VoucherDate, sourceType: StockMovement.SourceVoucher, sourceId: voucher.Id,
                    counterWarehouseId: targetWarehouse.Id, voucherId: voucher.Id, unitCost: transferUnitCost,
                    reasonCode: voucher.ReasonCode, locationId: line.LocationId, lotId: sourceLotId,
                    serialNumber: singleSerial, cancellationToken: cancellationToken);
                if (outResult.Warning is not null) warnings.Add(outResult.Warning);

                var inResult = await StockLedgerService.ApplyMovementAsync(
                    db, product, targetWarehouse, baseQty, StockMovementType.Transfer, targetPolicy, throwOnBlock: true,
                    referenceDocument: reference, notes: line.Notes ?? voucher.Notes,
                    unitCode: unit?.UnitCode, unitQuantity: unit is null ? null : line.Quantity,
                    movedAt: voucher.VoucherDate, sourceType: StockMovement.SourceVoucher, sourceId: voucher.Id,
                    counterWarehouseId: warehouse.Id, voucherId: voucher.Id, unitCost: transferUnitCost,
                    reasonCode: voucher.ReasonCode, locationId: line.TargetLocationId, lotId: targetLotId,
                    serialNumber: singleSerial, cancellationToken: cancellationToken);
                if (inResult.Warning is not null) warnings.Add(inResult.Warning);
            }
            else
            {
                await StockTraceabilityService.ValidateLocationAsync(db, warehouse.Id, line.LocationId, cancellationToken);

                var signedEntered = movementType.Signed(line.Quantity);
                var signedBase = movementType.Signed(baseQty);
                var lotId = await StockTraceabilityService.ApplyLotAsync(
                    db, product, warehouse.Id, line.LocationId, line.LotNumber, line.ExpiryDate, signedBase, line.UnitCost, cancellationToken);
                if (signedBase > 0)
                {
                    await StockTraceabilityService.ApplySerialsForReceiptAsync(
                        db, product, warehouse.Id, line.LocationId, lotId, signedBase, line.SerialNumbers, cancellationToken);
                }
                else
                {
                    await StockTraceabilityService.ApplySerialsForIssueAsync(
                        db, product, warehouse.Id, signedBase, line.SerialNumbers, cancellationToken);
                }
                var singleSerial = line.SerialNumbers.Count == 1 ? line.SerialNumbers[0] : null;

                var result = await StockLedgerService.ApplyMovementAsync(
                    db, product, warehouse, signedBase, movementType, sourcePolicy, throwOnBlock: true,
                    referenceDocument: reference, notes: line.Notes ?? voucher.Notes,
                    unitCode: unit?.UnitCode, unitQuantity: unit is null ? null : signedEntered,
                    movedAt: voucher.VoucherDate, sourceType: StockMovement.SourceVoucher, sourceId: voucher.Id,
                    voucherId: voucher.Id, unitCost: line.UnitCost, reasonCode: voucher.ReasonCode,
                    locationId: line.LocationId, lotId: lotId, serialNumber: singleSerial,
                    cancellationToken: cancellationToken);
                if (result.Warning is not null) warnings.Add(result.Warning);
            }
        }

        voucher.MarkPosted(DateTime.UtcNow);
    }

    private static StockMovementType MapMovementType(StockVoucherType voucherType) => voucherType switch
    {
        StockVoucherType.Receipt => StockMovementType.Purchase,
        StockVoucherType.Issue => StockMovementType.Sale,
        StockVoucherType.Transfer => StockMovementType.Transfer,
        StockVoucherType.Adjustment => StockMovementType.Adjustment,
        StockVoucherType.Opening => StockMovementType.Opening,
        _ => StockMovementType.Adjustment
    };
}
