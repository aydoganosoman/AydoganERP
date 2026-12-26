using System.ComponentModel.DataAnnotations.Schema;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;

namespace Inventory.Domain.Entities;

/// <summary>Materialized stock balance per warehouse and product, kept in the product's base unit.</summary>
public class WarehouseStock : IBranchEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public Guid WarehouseId { get; private set; }
    public Guid ProductId { get; private set; }
    public decimal OnHandQuantity { get; private set; }
    public decimal ReservedQuantity { get; private set; }
    public decimal InTransitInQuantity { get; private set; }
    public decimal? MinStockLevel { get; private set; }
    public decimal? MaxStockLevel { get; private set; }
    public decimal AverageUnitCost { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    [NotMapped]
    public decimal AvailableQuantity => OnHandQuantity - ReservedQuantity;

    [NotMapped]
    public bool IsBelowMinimum => MinStockLevel.HasValue && OnHandQuantity < MinStockLevel.Value;

    [NotMapped]
    public bool HasActiveBalance => OnHandQuantity != 0 || ReservedQuantity != 0 || InTransitInQuantity != 0;

    private WarehouseStock() { }

    public WarehouseStock(Guid id, Guid warehouseId, Guid productId, decimal onHandQuantity = 0, decimal averageUnitCost = 0)
    {
        Guard.Against(warehouseId == Guid.Empty, "Depo gerekli.");
        Guard.Against(productId == Guid.Empty, "Ürün gerekli.");
        Guard.Against(averageUnitCost < 0, "Ortalama birim maliyet negatif olamaz.");

        Id = id;
        WarehouseId = warehouseId;
        ProductId = productId;
        OnHandQuantity = onHandQuantity;
        AverageUnitCost = averageUnitCost;
        UpdatedAt = DateTime.UtcNow;
    }

    public void AdjustOnHand(decimal delta)
    {
        OnHandQuantity += delta;
        UpdatedAt = DateTime.UtcNow;
    }

    public void AdjustInTransitIn(decimal delta)
    {
        Guard.Against(InTransitInQuantity + delta < 0, "Yoldaki stok miktarı negatif olamaz.");
        InTransitInQuantity += delta;
        UpdatedAt = DateTime.UtcNow;
    }

    public void AdjustReserved(decimal delta)
    {
        Guard.Against(ReservedQuantity + delta < 0, "Rezerve miktar negatif olamaz.");
        ReservedQuantity += delta;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Updates moving weighted average cost for an incoming movement. Must be called BEFORE <see cref="AdjustOnHand"/>.
    /// </summary>
    public void ApplyWeightedAverageCost(decimal incomingQuantity, decimal incomingUnitCost)
    {
        Guard.Against(incomingQuantity <= 0, "Giriş miktarı pozitif olmalıdır.");
        Guard.Against(incomingUnitCost < 0, "Birim maliyet negatif olamaz.");

        if (OnHandQuantity <= 0)
        {
            AverageUnitCost = Math.Round(incomingUnitCost, 6, MidpointRounding.AwayFromZero);
        }
        else
        {
            var totalValue = (OnHandQuantity * AverageUnitCost) + (incomingQuantity * incomingUnitCost);
            AverageUnitCost = Math.Round(totalValue / (OnHandQuantity + incomingQuantity), 6, MidpointRounding.AwayFromZero);
        }

        UpdatedAt = DateTime.UtcNow;
    }

    public void SetThresholds(decimal? minLevel, decimal? maxLevel)
    {
        Guard.Against(minLevel < 0, "Minimum stok seviyesi negatif olamaz.");
        Guard.Against(maxLevel < 0, "Maksimum stok seviyesi negatif olamaz.");
        Guard.Against(minLevel.HasValue && maxLevel.HasValue && minLevel.Value > maxLevel.Value,
            "Minimum stok seviyesi maksimum stok seviyesinden büyük olamaz.");

        MinStockLevel = minLevel;
        MaxStockLevel = maxLevel;
        UpdatedAt = DateTime.UtcNow;
    }
}
