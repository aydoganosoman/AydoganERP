using System.Data.Common;
using System.Globalization;
using BuildingBlocks.Domain.Common;
using CompanySettings.Contracts;
using Inventory.Application.Abstractions;
using Inventory.Contracts.Events;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using CompanySettings.Contracts.Enums;
using Inventory.Domain.Enums;

namespace Inventory.Application.Common.Helpers;

/// <summary>Shared warehouse resolution, locking, policy enforcement, and ledger posting logic.</summary>
internal static class StockLedgerService
{
    public sealed record MovementResult(StockMovement? Movement, string? Warning, bool Blocked);

    public static async Task<Warehouse> ResolveDefaultWarehouseAsync(IInventoryDbContext db, CancellationToken cancellationToken)
    {
        var localDefault = db.Warehouses.Local.FirstOrDefault(w => w.IsDefault && w.IsActive)
            ?? db.Warehouses.Local.FirstOrDefault(w => w.IsActive);
        if (localDefault is not null)
        {
            return localDefault;
        }

        var warehouse = await db.Warehouses.FirstOrDefaultAsync(w => w.IsDefault && w.IsActive, cancellationToken)
            ?? await db.Warehouses.OrderBy(w => w.CreatedAt).FirstOrDefaultAsync(w => w.IsActive, cancellationToken);
        if (warehouse is not null)
        {
            return warehouse;
        }

        // Guard against concurrent lazy default-warehouse creation inside the same branch.
        warehouse = Warehouse.CreateDefault(Guid.NewGuid());
        if (db.CurrentBranchId.HasValue)
        {
            warehouse.BranchId = db.CurrentBranchId.Value;
        }
        db.Warehouses.Add(warehouse);
        return warehouse;
    }

    public static async Task<Warehouse> ResolveActiveWarehouseAsync(
        IInventoryDbContext db,
        Guid? warehouseId,
        CancellationToken cancellationToken)
    {
        if (!warehouseId.HasValue || warehouseId.Value == Guid.Empty)
        {
            return await ResolveDefaultWarehouseAsync(db, cancellationToken);
        }

        var warehouse = db.Warehouses.Local.FirstOrDefault(w => w.Id == warehouseId.Value)
            ?? await db.Warehouses.FirstOrDefaultAsync(w => w.Id == warehouseId.Value, cancellationToken)
            ?? throw new KeyNotFoundException($"{warehouseId} numaralı depo bulunamadı.");

        Guard.Against(!warehouse.IsActive, $"'{warehouse.Code}' deposu pasif durumda.");
        return warehouse;
    }

    public static async Task<WarehouseStock> GetOrCreateWarehouseStockAsync(
        IInventoryDbContext db,
        Guid warehouseId,
        Guid productId,
        CancellationToken cancellationToken,
        Guid? branchId = null)
    {
        var stock = db.WarehouseStocks.Local.FirstOrDefault(s => s.WarehouseId == warehouseId && s.ProductId == productId)
            ?? await db.WarehouseStocks.FirstOrDefaultAsync(
                s => s.WarehouseId == warehouseId && s.ProductId == productId, cancellationToken);
        if (stock is not null)
        {
            return stock;
        }

        var resolvedBranchId = branchId
            ?? db.Warehouses.Local.FirstOrDefault(w => w.Id == warehouseId)?.BranchId
            ?? await db.Warehouses.AsNoTracking().Where(w => w.Id == warehouseId).Select(w => w.BranchId).FirstOrDefaultAsync(cancellationToken);

        stock = new WarehouseStock(Guid.NewGuid(), warehouseId, productId)
        {
            BranchId = resolvedBranchId
        };
        db.WarehouseStocks.Add(stock);
        return stock;
    }

    public static async Task<NegativeStockPolicy> ResolveNegativeStockPolicyAsync(
        Warehouse warehouse,
        IStockSettings? settings,
        DbTransaction? transaction,
        CancellationToken cancellationToken)
    {
        if (warehouse.AllowNegativeStock.HasValue)
        {
            return warehouse.AllowNegativeStock.Value ? NegativeStockPolicy.Allow : NegativeStockPolicy.Block;
        }

        if (settings is not null && transaction is not null)
        {
            return await settings.NegativeStockPolicyAsync(transaction, cancellationToken);
        }

        return NegativeStockPolicy.Warn;
    }

    public static async Task<MovementResult> ApplyMovementAsync(
        IInventoryDbContext db,
        Product product,
        Warehouse warehouse,
        decimal baseQuantity,
        StockMovementType movementType,
        NegativeStockPolicy policy,
        bool throwOnBlock,
        string? referenceDocument = null,
        string? notes = null,
        string? unitCode = null,
        decimal? unitQuantity = null,
        DateTime? movedAt = null,
        string? sourceType = null,
        Guid? sourceId = null,
        Guid? counterWarehouseId = null,
        Guid? voucherId = null,
        decimal? unitCost = null,
        string? reasonCode = null,
        Guid? locationId = null,
        Guid? lotId = null,
        string? serialNumber = null,
        CancellationToken cancellationToken = default)
    {
        var warehouseStock = await GetOrCreateWarehouseStockAsync(db, warehouse.Id, product.Id, cancellationToken, warehouse.BranchId);
        var projectedBalance = warehouseStock.OnHandQuantity + baseQuantity;
        string? warning = null;

        if (baseQuantity < 0 && projectedBalance < 0)
        {
            if (policy == NegativeStockPolicy.Block)
            {
                var message =
                    $"{product.Sku} ({product.Name}) [{warehouse.Code}]: yetersiz stok (mevcut " +
                    $"{warehouseStock.OnHandQuantity.ToString("0.####", CultureInfo.InvariantCulture)}, " +
                    $"çıkış {Math.Abs(baseQuantity).ToString("0.####", CultureInfo.InvariantCulture)}).";
                if (throwOnBlock)
                {
                    throw new DomainException(message);
                }

                return new MovementResult(null, message + " Eksi stok politikası nedeniyle hareket oluşturulmadı.", Blocked: true);
            }

            if (policy == NegativeStockPolicy.Warn)
            {
                warning =
                    $"{product.Sku} ({product.Name}) [{warehouse.Code}]: stok " +
                    $"{projectedBalance.ToString("0.####", CultureInfo.InvariantCulture)} oldu (eksi bakiye).";
            }
        }

        decimal? effectiveUnitCost = unitCost;
        if (baseQuantity > 0)
        {
            if (effectiveUnitCost.HasValue || movementType is StockMovementType.Purchase or StockMovementType.Opening or StockMovementType.ReturnFromCustomer)
            {
                effectiveUnitCost ??= product.PurchasePrice > 0 ? product.PurchasePrice : null;
                if (effectiveUnitCost.HasValue)
                {
                    warehouseStock.ApplyWeightedAverageCost(baseQuantity, effectiveUnitCost.Value);
                }
            }
        }
        else
        {
            effectiveUnitCost ??= warehouseStock.AverageUnitCost > 0 ? warehouseStock.AverageUnitCost : null;
        }

        warehouseStock.AdjustOnHand(baseQuantity);
        product.AdjustStock(baseQuantity);

        var movement = new StockMovement(
            Guid.NewGuid(),
            product.Id,
            baseQuantity,
            movementType,
            referenceDocument,
            notes,
            unitCode,
            unitQuantity,
            movedAt,
            sourceType,
            sourceId,
            warehouse.Id,
            counterWarehouseId,
            voucherId,
            effectiveUnitCost,
            reasonCode,
            warehouseStock.OnHandQuantity,
            locationId,
            lotId,
            serialNumber)
        {
            BranchId = warehouse.BranchId
        };

        db.StockMovements.Add(movement);

        if (db.CurrentTenantId is { } tenantId && db.CurrentCompanyId is { } companyId)
        {
            db.AddOutboxEvent(new StockMovementPostedIntegrationEvent(
                tenantId,
                companyId,
                movement.Id,
                warehouse.Id,
                product.Id,
                movement.Quantity,
                (int)movement.MovementType,
                movement.UnitCost,
                movement.BalanceAfter,
                movement.MovedAt,
                movement.SourceType,
                movement.SourceId,
                movement.VoucherId));

            if (baseQuantity < 0 && warehouseStock.IsBelowMinimum && warehouseStock.MinStockLevel.HasValue)
            {
                db.AddOutboxEvent(new StockLevelBelowMinimumIntegrationEvent(
                    tenantId,
                    companyId,
                    warehouse.Id,
                    warehouse.Code,
                    product.Id,
                    product.Sku,
                    product.Name,
                    warehouseStock.OnHandQuantity,
                    warehouseStock.MinStockLevel.Value,
                    DateTime.UtcNow));
            }
        }

        return new MovementResult(movement, warning, Blocked: false);
    }
}
