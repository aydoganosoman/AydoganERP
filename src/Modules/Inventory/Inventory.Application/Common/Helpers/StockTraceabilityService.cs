using BuildingBlocks.Domain.Common;
using Inventory.Application.Abstractions;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Inventory.Domain.Enums;

namespace Inventory.Application.Common.Helpers;

/// <summary>Validates and updates warehouse locations, lots, and serial numbers during stock operations.</summary>
internal static class StockTraceabilityService
{
    public static async Task ValidateLocationAsync(
        IInventoryDbContext db,
        Guid warehouseId,
        Guid? locationId,
        CancellationToken cancellationToken)
    {
        if (!locationId.HasValue || locationId.Value == Guid.Empty)
        {
            return;
        }

        var location = db.WarehouseLocations.Local.FirstOrDefault(l => l.Id == locationId.Value)
            ?? await db.WarehouseLocations.AsNoTracking()
                .FirstOrDefaultAsync(l => l.Id == locationId.Value, cancellationToken)
            ?? throw new KeyNotFoundException($"{locationId} numaralı lokasyon bulunamadı.");

        Guard.Against(location.WarehouseId != warehouseId, "Seçilen lokasyon ilgili depoya ait değil.");
        Guard.Against(!location.IsActive, $"'{location.Code}' lokasyonu pasif durumda.");
    }

    public static async Task<Guid?> ApplyLotAsync(
        IInventoryDbContext db,
        Product product,
        Guid warehouseId,
        Guid? locationId,
        string? lotNumber,
        DateOnly? expiryDate,
        decimal signedBaseQuantity,
        decimal? unitCost,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(lotNumber))
        {
            return null;
        }

        Guard.Against(!product.TrackLot, $"'{product.Sku}' ürün kartında lot takibi açık değil.");
        var normalizedLot = StockLot.NormalizeLotNumber(lotNumber);

        var lot = db.StockLots.Local.FirstOrDefault(l =>
                l.WarehouseId == warehouseId && l.ProductId == product.Id && l.LotNumber == normalizedLot)
            ?? await db.StockLots.FirstOrDefaultAsync(l =>
                l.WarehouseId == warehouseId && l.ProductId == product.Id && l.LotNumber == normalizedLot,
                cancellationToken);

        if (signedBaseQuantity > 0)
        {
            if (lot is null)
            {
                var branchId = db.Warehouses.Local.FirstOrDefault(w => w.Id == warehouseId)?.BranchId
                    ?? await db.Warehouses.AsNoTracking().Where(w => w.Id == warehouseId).Select(w => w.BranchId).FirstOrDefaultAsync(cancellationToken);
                lot = StockLot.Create(
                    Guid.NewGuid(),
                    product.Id,
                    warehouseId,
                    normalizedLot,
                    onHandQuantity: 0m,
                    locationId: locationId,
                    expiryDate: expiryDate,
                    unitCost: unitCost ?? 0m);
                lot.BranchId = branchId;
                db.StockLots.Add(lot);
            }

            lot.AdjustOnHand(signedBaseQuantity);
            return lot.Id;
        }

        if (lot is null)
        {
            throw new DomainException($"{product.Sku}: '{normalizedLot}' lotu belirtilen depoda bulunamadı.");
        }

        Guard.Against(lot.IsQuarantined, $"'{normalizedLot}' lotu karantinada olduğu için çıkış yapılamaz.");
        lot.AdjustOnHand(signedBaseQuantity);
        return lot.Id;
    }

    public static async Task ApplySerialsForReceiptAsync(
        IInventoryDbContext db,
        Product product,
        Guid warehouseId,
        Guid? locationId,
        Guid? lotId,
        decimal quantity,
        IReadOnlyList<string> serialNumbers,
        CancellationToken cancellationToken)
    {
        if (serialNumbers.Count == 0)
        {
            return;
        }

        ValidateSerialCount(product, quantity, serialNumbers);
        var normalized = NormalizeSerials(serialNumbers);
        var existing = await db.SerialInventories
            .Where(s => normalized.Contains(s.SerialNumber))
            .Select(s => s.SerialNumber)
            .FirstOrDefaultAsync(cancellationToken);
        Guard.Against(existing is not null, $"'{existing}' seri numarası zaten kayıtlı.");

        var branchId = db.Warehouses.Local.FirstOrDefault(w => w.Id == warehouseId)?.BranchId
            ?? await db.Warehouses.AsNoTracking().Where(w => w.Id == warehouseId).Select(w => w.BranchId).FirstOrDefaultAsync(cancellationToken);

        foreach (var serial in normalized)
        {
            db.SerialInventories.Add(new Domain.Entities.SerialInventory(
                Guid.NewGuid(), product.Id, serial, warehouseId, locationId, lotId)
            {
                BranchId = branchId
            });
        }
    }

    public static async Task ApplySerialsForIssueAsync(
        IInventoryDbContext db,
        Product product,
        Guid warehouseId,
        decimal quantity,
        IReadOnlyList<string> serialNumbers,
        CancellationToken cancellationToken)
    {
        if (serialNumbers.Count == 0)
        {
            return;
        }

        ValidateSerialCount(product, quantity, serialNumbers);
        var normalized = NormalizeSerials(serialNumbers);
        var records = await LoadRequiredSerialsAsync(db, product.Id, normalized, cancellationToken);

        foreach (var serial in records)
        {
            Guard.Against(serial.WarehouseId != warehouseId, $"'{serial.SerialNumber}' seri numarası kaynak depoda değil.");
            Guard.Against(serial.Status != SerialStatus.Available, $"'{serial.SerialNumber}' seri numarası çıkışa uygun değil.");
            serial.UpdateStatus(SerialStatus.Sold);
        }
    }

    public static async Task ApplySerialsForOneStepTransferAsync(
        IInventoryDbContext db,
        Product product,
        Guid sourceWarehouseId,
        Guid targetWarehouseId,
        Guid? targetLocationId,
        Guid? targetLotId,
        decimal quantity,
        IReadOnlyList<string> serialNumbers,
        CancellationToken cancellationToken)
    {
        if (serialNumbers.Count == 0)
        {
            return;
        }

        ValidateSerialCount(product, quantity, serialNumbers);
        var normalized = NormalizeSerials(serialNumbers);
        var records = await LoadRequiredSerialsAsync(db, product.Id, normalized, cancellationToken);

        var targetBranchId = db.Warehouses.Local.FirstOrDefault(w => w.Id == targetWarehouseId)?.BranchId
            ?? await db.Warehouses.AsNoTracking().Where(w => w.Id == targetWarehouseId).Select(w => w.BranchId).FirstOrDefaultAsync(cancellationToken);

        foreach (var serial in records)
        {
            Guard.Against(serial.WarehouseId != sourceWarehouseId, $"'{serial.SerialNumber}' seri numarası kaynak depoda değil.");
            Guard.Against(serial.Status != SerialStatus.Available, $"'{serial.SerialNumber}' seri numarası transfere uygun değil.");
            serial.MoveToWarehouse(targetWarehouseId);
            if (targetBranchId != Guid.Empty) serial.BranchId = targetBranchId;
            serial.MoveToLocation(targetLocationId);
            if (targetLotId.HasValue)
            {
                serial.AssignLot(targetLotId);
            }
        }
    }

    public static async Task ApplySerialsForDispatchAsync(
        IInventoryDbContext db,
        Product product,
        Guid sourceWarehouseId,
        decimal quantity,
        IReadOnlyList<string> serialNumbers,
        CancellationToken cancellationToken)
    {
        if (serialNumbers.Count == 0)
        {
            return;
        }

        ValidateSerialCount(product, quantity, serialNumbers);
        var normalized = NormalizeSerials(serialNumbers);
        var records = await LoadRequiredSerialsAsync(db, product.Id, normalized, cancellationToken);

        foreach (var serial in records)
        {
            Guard.Against(serial.WarehouseId != sourceWarehouseId, $"'{serial.SerialNumber}' seri numarası kaynak depoda değil.");
            Guard.Against(serial.Status != SerialStatus.Available, $"'{serial.SerialNumber}' seri numarası sevk edilmeye uygun değil.");
            serial.UpdateStatus(SerialStatus.Reserved);
        }
    }

    public static async Task ApplySerialsForReceiveAsync(
        IInventoryDbContext db,
        Product product,
        Guid targetWarehouseId,
        Guid? targetLocationId,
        Guid? targetLotId,
        IReadOnlyList<string> serialNumbers,
        CancellationToken cancellationToken)
    {
        if (serialNumbers.Count == 0)
        {
            return;
        }

        var normalized = NormalizeSerials(serialNumbers);
        var records = await LoadRequiredSerialsAsync(db, product.Id, normalized, cancellationToken);

        var targetBranchId = db.Warehouses.Local.FirstOrDefault(w => w.Id == targetWarehouseId)?.BranchId
            ?? await db.Warehouses.AsNoTracking().Where(w => w.Id == targetWarehouseId).Select(w => w.BranchId).FirstOrDefaultAsync(cancellationToken);

        foreach (var serial in records)
        {
            Guard.Against(serial.Status != SerialStatus.Reserved, $"'{serial.SerialNumber}' seri numarası yolda (Reserved) durumunda değil.");
            serial.MoveToWarehouse(targetWarehouseId);
            if (targetBranchId != Guid.Empty) serial.BranchId = targetBranchId;
            serial.MoveToLocation(targetLocationId);
            if (targetLotId.HasValue)
            {
                serial.AssignLot(targetLotId);
            }
            serial.UpdateStatus(SerialStatus.Available);
        }
    }

    public static async Task ReleaseSerialsForInTransitCancelAsync(
        IInventoryDbContext db,
        IReadOnlyList<string> serialNumbers,
        CancellationToken cancellationToken)
    {
        if (serialNumbers.Count == 0)
        {
            return;
        }

        var normalized = NormalizeSerials(serialNumbers);
        var records = await db.SerialInventories
            .Where(s => normalized.Contains(s.SerialNumber))
            .ToListAsync(cancellationToken);

        foreach (var serial in records.Where(s => s.Status == SerialStatus.Reserved))
        {
            serial.UpdateStatus(SerialStatus.Available);
        }
    }

    private static void ValidateSerialCount(Product product, decimal baseQuantity, IReadOnlyList<string> serialNumbers)
    {
        Guard.Against(!product.TrackSerial, $"'{product.Sku}' ürün kartında seri takibi açık değil.");
        var absQty = Math.Abs(baseQuantity);
        Guard.Against(absQty != Math.Truncate(absQty) || serialNumbers.Count != (int)absQty,
            $"'{product.Sku}': seri numarası sayısı hareket miktarına eşit olmalıdır (miktar {absQty:0.####}, seri {serialNumbers.Count}).");
    }

    private static List<string> NormalizeSerials(IReadOnlyList<string> serialNumbers)
    {
        var normalized = serialNumbers
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(Domain.Entities.SerialInventory.Normalize)
            .ToList();
        var dup = normalized.GroupBy(s => s).FirstOrDefault(g => g.Count() > 1)?.Key;
        Guard.Against(dup is not null, $"'{dup}' seri numarası birden fazla kez girilmiş.");
        return normalized;
    }

    private static async Task<List<Domain.Entities.SerialInventory>> LoadRequiredSerialsAsync(
        IInventoryDbContext db,
        Guid productId,
        List<string> normalized,
        CancellationToken cancellationToken)
    {
        var records = await db.SerialInventories
            .Where(s => s.ProductId == productId && normalized.Contains(s.SerialNumber))
            .ToListAsync(cancellationToken);

        var missing = normalized.FirstOrDefault(n => records.All(r => r.SerialNumber != n));
        Guard.Against(missing is not null, $"'{missing}' seri numarası bu ürün için bulunamadı.");
        return records;
    }
}
