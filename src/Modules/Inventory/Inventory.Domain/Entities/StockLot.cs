using System.ComponentModel.DataAnnotations.Schema;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;

namespace Inventory.Domain.Entities;

/// <summary>Lot/batch balance per warehouse and product with optional expiry date and quarantine flag.</summary>
public class StockLot : IBranchEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public Guid ProductId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public Guid? LocationId { get; private set; }
    public string LotNumber { get; private set; } = null!;
    public DateOnly? ManufactureDate { get; private set; }
    public DateOnly? ExpiryDate { get; private set; }
    public decimal OnHandQuantity { get; private set; }
    public decimal ReservedQuantity { get; private set; }
    public decimal UnitCost { get; private set; }
    public string? Notes { get; private set; }
    public bool IsQuarantined { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    [NotMapped]
    public decimal AvailableQuantity => OnHandQuantity - ReservedQuantity;

    private StockLot() { }

    public static StockLot Create(
        Guid id,
        Guid productId,
        Guid warehouseId,
        string lotNumber,
        decimal onHandQuantity = 0,
        Guid? locationId = null,
        DateOnly? manufactureDate = null,
        DateOnly? expiryDate = null,
        decimal unitCost = 0,
        string? notes = null,
        bool isQuarantined = false)
    {
        Guard.Against(productId == Guid.Empty, "Ürün seçimi zorunludur.");
        Guard.Against(warehouseId == Guid.Empty, "Depo seçimi zorunludur.");
        Guard.Against(onHandQuantity < 0, "Lot bakiyesi negatif olamaz.");
        Guard.Against(unitCost < 0, "Birim maliyet negatif olamaz.");
        Guard.Against(manufactureDate.HasValue && expiryDate.HasValue && manufactureDate.Value > expiryDate.Value,
            "Üretim tarihi son kullanma tarihinden büyük olamaz.");

        var normalized = NormalizeLotNumber(lotNumber);
        var now = DateTime.UtcNow;
        return new StockLot
        {
            Id = id,
            ProductId = productId,
            WarehouseId = warehouseId,
            LocationId = locationId,
            LotNumber = normalized,
            ManufactureDate = manufactureDate,
            ExpiryDate = expiryDate,
            OnHandQuantity = onHandQuantity,
            UnitCost = unitCost,
            Notes = Clean(notes),
            IsQuarantined = isQuarantined,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public static string NormalizeLotNumber(string lotNumber)
    {
        Guard.Against(string.IsNullOrWhiteSpace(lotNumber), "Lot/parti numarası boş olamaz.");
        var normalized = lotNumber.Trim().ToUpperInvariant();
        Guard.Against(normalized.Length > 60, "Lot/parti numarası en fazla 60 karakter olabilir.");
        return normalized;
    }

    public bool IsExpired(DateOnly today) => ExpiryDate.HasValue && ExpiryDate.Value < today;

    public void AdjustOnHand(decimal delta)
    {
        Guard.Against(OnHandQuantity + delta < 0, $"'{LotNumber}' lot bakiyesi negatif olamaz.");
        OnHandQuantity += delta;
        UpdatedAt = DateTime.UtcNow;
    }

    public void AdjustReserved(decimal delta)
    {
        Guard.Against(ReservedQuantity + delta < 0, $"'{LotNumber}' lot rezerve miktarı negatif olamaz.");
        ReservedQuantity += delta;
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateDetails(
        DateOnly? manufactureDate,
        DateOnly? expiryDate,
        Guid? locationId,
        bool isQuarantined,
        string? notes)
    {
        Guard.Against(manufactureDate.HasValue && expiryDate.HasValue && manufactureDate.Value > expiryDate.Value,
            "Üretim tarihi son kullanma tarihinden büyük olamaz.");

        ManufactureDate = manufactureDate;
        ExpiryDate = expiryDate;
        LocationId = locationId;
        IsQuarantined = isQuarantined;
        Notes = Clean(notes);
        UpdatedAt = DateTime.UtcNow;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
