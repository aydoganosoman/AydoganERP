using BuildingBlocks.Domain.Common;
using Inventory.Contracts;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;
using Inventory.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Services;

/// <summary>Creates, consumes (full or partial), and releases stock reservations tied to external references.</summary>
public sealed class StockReservationService(InventoryDbContext db) : IStockReservationService
{
    public async Task ReserveForReferenceAsync(
        string referenceType,
        Guid referenceId,
        string referenceNumber,
        Guid warehouseId,
        IReadOnlyList<StockReservationLineInput> items,
        DateTime? expiresAtUtc = null,
        string? notes = null,
        CancellationToken ct = default)
    {
        Guard.Against(string.IsNullOrWhiteSpace(referenceType), "Referans türü zorunludur.");
        Guard.Against(referenceId == Guid.Empty, "Referans kimliği zorunludur.");
        Guard.Against(warehouseId == Guid.Empty, "Depo seçimi zorunludur.");

        var aggregated = items
            .Where(i => i.ProductId != Guid.Empty && i.Quantity > 0)
            .GroupBy(i => i.ProductId)
            .Select(g => new StockReservationLineInput(
                g.Key,
                Math.Round(g.Sum(x => x.Quantity), 4, MidpointRounding.AwayFromZero)))
            .Where(i => i.Quantity > 0)
            .ToList();

        if (aggregated.Count == 0)
        {
            return;
        }

        var normalizedRefType = referenceType.Trim();
        var normalizedRefNumber = string.IsNullOrWhiteSpace(referenceNumber) ? null : referenceNumber.Trim();

        await InTransactionAsync(async () =>
        {
            var productIds = aggregated.Select(i => i.ProductId).ToArray();
            if (db.Database.IsRelational())
            {
                await db.LockDocumentAsync(referenceId, ct);
                await db.LockProductsAsync(productIds, ct);
                await db.LockWarehouseStocksAsync([warehouseId], productIds, ct);
            }

            var branchId = db.Warehouses.Local.FirstOrDefault(w => w.Id == warehouseId)?.BranchId
                ?? await db.Warehouses.AsNoTracking()
                    .Where(w => w.Id == warehouseId)
                    .Select(w => (Guid?)w.BranchId)
                    .FirstOrDefaultAsync(ct)
                ?? db.CurrentBranchId
                ?? Guid.Empty;

            foreach (var item in aggregated)
            {
                var stock = await GetOrCreateWarehouseStockAsync(warehouseId, item.ProductId, branchId, ct);

                stock.AdjustReserved(item.Quantity);

                var reservation = StockReservation.Create(
                    Guid.NewGuid(),
                    warehouseId,
                    item.ProductId,
                    item.Quantity,
                    normalizedRefType,
                    referenceId,
                    normalizedRefNumber,
                    expiresAtUtc,
                    notes);
                reservation.BranchId = stock.BranchId != Guid.Empty ? stock.BranchId : branchId;

                db.StockReservations.Add(reservation);
            }

            await db.SaveChangesAsync(ct);
        }, ct);
    }

    public async Task ConsumeForReferenceAsync(
        string referenceType,
        Guid referenceId,
        IReadOnlyList<StockReservationLineInput>? items = null,
        CancellationToken ct = default)
    {
        Guard.Against(string.IsNullOrWhiteSpace(referenceType), "Referans türü zorunludur.");
        Guard.Against(referenceId == Guid.Empty, "Referans kimliği zorunludur.");

        var normalizedRefType = referenceType.Trim();

        await InTransactionAsync(async () =>
        {
            if (db.Database.IsRelational())
            {
                await db.LockDocumentAsync(referenceId, ct);
            }

            var active = await db.StockReservations
                .Where(r => r.ReferenceType == normalizedRefType
                    && r.ReferenceId == referenceId
                    && r.Status == StockReservationStatus.Active)
                .OrderBy(r => r.CreatedAt)
                .ThenBy(r => r.Id)
                .ToListAsync(ct);

            if (active.Count == 0)
            {
                return;
            }

            if (db.Database.IsRelational())
            {
                var warehouseIds = active.Select(r => r.WarehouseId).Distinct().ToArray();
                var productIds = active.Select(r => r.ProductId).Distinct().ToArray();
                await db.LockWarehouseStocksAsync(warehouseIds, productIds, ct);
            }

            var nowUtc = DateTime.UtcNow;

            if (items is null)
            {
                foreach (var res in active)
                {
                    await ConsumeWholeAsync(res, nowUtc, ct);
                }
            }
            else
            {
                var remainingByProduct = items
                    .Where(i => i.ProductId != Guid.Empty && i.Quantity > 0)
                    .GroupBy(i => i.ProductId)
                    .ToDictionary(
                        g => g.Key,
                        g => Math.Round(g.Sum(x => x.Quantity), 4, MidpointRounding.AwayFromZero));

                if (remainingByProduct.Count == 0)
                {
                    return;
                }

                foreach (var res in active)
                {
                    if (!remainingByProduct.TryGetValue(res.ProductId, out var remaining) || remaining <= 0)
                    {
                        continue;
                    }

                    if (res.Quantity <= remaining)
                    {
                        await ConsumeWholeAsync(res, nowUtc, ct);
                        remainingByProduct[res.ProductId] = Math.Round(remaining - res.Quantity, 4, MidpointRounding.AwayFromZero);
                    }
                    else
                    {
                        // Split the reservation: record consumed portion and keep the remainder active.
                        var splitRemainder = Math.Round(res.Quantity - remaining, 4, MidpointRounding.AwayFromZero);
                        var stock = await GetOrCreateWarehouseStockAsync(res.WarehouseId, res.ProductId, res.BranchId, ct);

                        res.Release(nowUtc, "Kısmi tüketim nedeniyle bölündü.");

                        var consumedSplit = StockReservation.Create(
                            Guid.NewGuid(),
                            res.WarehouseId,
                            res.ProductId,
                            remaining,
                            res.ReferenceType,
                            res.ReferenceId,
                            res.ReferenceNumber,
                            res.ExpiresAt,
                            res.Notes);
                        consumedSplit.BranchId = res.BranchId;
                        consumedSplit.Consume(nowUtc);

                        var remainderSplit = StockReservation.Create(
                            Guid.NewGuid(),
                            res.WarehouseId,
                            res.ProductId,
                            splitRemainder,
                            res.ReferenceType,
                            res.ReferenceId,
                            res.ReferenceNumber,
                            res.ExpiresAt,
                            res.Notes);
                        remainderSplit.BranchId = res.BranchId;

                        db.StockReservations.Add(consumedSplit);
                        db.StockReservations.Add(remainderSplit);

                        var delta = Math.Min(remaining, stock.ReservedQuantity);
                        if (delta > 0)
                        {
                            stock.AdjustReserved(-delta);
                        }

                        remainingByProduct[res.ProductId] = 0;
                    }
                }
            }

            await db.SaveChangesAsync(ct);
        }, ct);
    }

    public async Task ReleaseForReferenceAsync(
        string referenceType,
        Guid referenceId,
        string? notes = null,
        CancellationToken ct = default)
    {
        Guard.Against(string.IsNullOrWhiteSpace(referenceType), "Referans türü zorunludur.");
        Guard.Against(referenceId == Guid.Empty, "Referans kimliği zorunludur.");

        var normalizedRefType = referenceType.Trim();

        await InTransactionAsync(async () =>
        {
            if (db.Database.IsRelational())
            {
                await db.LockDocumentAsync(referenceId, ct);
            }

            var active = await db.StockReservations
                .Where(r => r.ReferenceType == normalizedRefType
                    && r.ReferenceId == referenceId
                    && r.Status == StockReservationStatus.Active)
                .ToListAsync(ct);

            if (active.Count == 0)
            {
                return;
            }

            if (db.Database.IsRelational())
            {
                var warehouseIds = active.Select(r => r.WarehouseId).Distinct().ToArray();
                var productIds = active.Select(r => r.ProductId).Distinct().ToArray();
                await db.LockWarehouseStocksAsync(warehouseIds, productIds, ct);
            }

            var nowUtc = DateTime.UtcNow;
            foreach (var res in active)
            {
                res.Release(nowUtc, notes);
                var stock = await GetOrCreateWarehouseStockAsync(res.WarehouseId, res.ProductId, res.BranchId, ct);

                var delta = Math.Min(res.Quantity, stock.ReservedQuantity);
                if (delta > 0)
                {
                    stock.AdjustReserved(-delta);
                }
            }

            await db.SaveChangesAsync(ct);
        }, ct);
    }

    private async Task ConsumeWholeAsync(StockReservation res, DateTime nowUtc, CancellationToken ct)
    {
        res.Consume(nowUtc);
        var stock = await GetOrCreateWarehouseStockAsync(res.WarehouseId, res.ProductId, res.BranchId, ct);

        var delta = Math.Min(res.Quantity, stock.ReservedQuantity);
        if (delta > 0)
        {
            stock.AdjustReserved(-delta);
        }
    }

    private async Task<WarehouseStock> GetOrCreateWarehouseStockAsync(
        Guid warehouseId,
        Guid productId,
        Guid? branchId,
        CancellationToken ct)
    {
        var stock = db.WarehouseStocks.Local.FirstOrDefault(s => s.WarehouseId == warehouseId && s.ProductId == productId)
            ?? await db.WarehouseStocks.FirstOrDefaultAsync(
                s => s.WarehouseId == warehouseId && s.ProductId == productId, ct);
        if (stock is not null)
        {
            return stock;
        }

        var resolvedBranchId = branchId is { } b && b != Guid.Empty
            ? b
            : db.Warehouses.Local.FirstOrDefault(w => w.Id == warehouseId)?.BranchId
                ?? await db.Warehouses.AsNoTracking()
                    .Where(w => w.Id == warehouseId)
                    .Select(w => w.BranchId)
                    .FirstOrDefaultAsync(ct);

        stock = new WarehouseStock(Guid.NewGuid(), warehouseId, productId)
        {
            BranchId = resolvedBranchId
        };
        db.WarehouseStocks.Add(stock);
        return stock;
    }

    private async Task InTransactionAsync(Func<Task> work, CancellationToken ct)
    {
        var ownTransaction = db.Database.IsRelational() && db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync(ct)
            : null;
        try
        {
            await work();
            if (ownTransaction is not null)
            {
                await ownTransaction.CommitAsync(ct);
            }
        }
        finally
        {
            if (ownTransaction is not null)
            {
                await ownTransaction.DisposeAsync();
            }
        }
    }
}
