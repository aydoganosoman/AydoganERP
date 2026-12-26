using BuildingBlocks.Domain.Interfaces;
using Inventory.Domain.Enums;

namespace Inventory.Domain.Entities;

public static class StockMovementTypes
{
    /// <summary>
    /// The way a movement type moves stock: +1 in, -1 out, null when the person says (an adjustment or a transfer may be either).
    /// The sign is part of the type, so a sale cannot be entered as stock coming in.
    /// </summary>
    public static int? Direction(this StockMovementType type) => type switch
    {
        StockMovementType.Purchase or StockMovementType.ReturnFromCustomer or StockMovementType.Opening => 1,
        StockMovementType.Sale or StockMovementType.ReturnToSupplier => -1,
        _ => null
    };

    /// <summary>The entered quantity with the direction the type implies; adjustments and transfers keep the sign that was entered.</summary>
    public static decimal Signed(this StockMovementType type, decimal entered) =>
        type.Direction() is { } direction ? Math.Abs(entered) * direction : entered;
}

public class StockMovement : IBranchEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public Guid ProductId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public Guid? LocationId { get; private set; }
    public Guid? LotId { get; private set; }
    public string? SerialNumber { get; private set; }
    /// <summary>The other warehouse involved in a transfer movement.</summary>
    public Guid? CounterWarehouseId { get; private set; }
    public Guid? VoucherId { get; private set; }
    /// <summary>Change of stock in the product's base unit.</summary>
    public decimal Quantity { get; private set; }

    /// <summary>The unit the quantity was entered in; null when it was the base unit.</summary>
    public string? UnitCode { get; private set; }

    /// <summary>The quantity as entered, in <see cref="UnitCode"/>; null when it was the base unit.</summary>
    public decimal? UnitQuantity { get; private set; }
    public StockMovementType MovementType { get; private set; }
    public decimal? UnitCost { get; private set; }
    public string? ReasonCode { get; private set; }
    /// <summary>Warehouse on-hand balance in base unit immediately after this movement.</summary>
    public decimal? BalanceAfter { get; private set; }
    public string? ReferenceDocument { get; private set; }
    public string? Notes { get; private set; }
    public DateTime MovedAt { get; private set; }

    /// <summary>What produced the movement: a document type (e.g. <see cref="SourceInvoice"/>) or null for a manual one.</summary>
    public string? SourceType { get; private set; }

    /// <summary>The document the movement came from; with <see cref="SourceType"/>, <see cref="WarehouseId"/> and the product it is unique.</summary>
    public Guid? SourceId { get; private set; }

    public const string SourceInvoice = "Invoice";
    public const string SourceInvoiceCancellation = "InvoiceCancellation";
    public const string SourceDespatch = "Despatch";
    public const string SourceVoucher = "StockVoucher";
    public const string SourceVoucherCancellation = "StockVoucherCancellation";
    public const string SourceCommercialReceipt = "CommercialReceipt";
    public const string SourceCommercialReceiptCancellation = "CommercialReceiptCancellation";

    private StockMovement() { }

    public StockMovement(Guid id, Guid productId, decimal quantity, StockMovementType movementType,
        string? referenceDocument = null, string? notes = null, string? unitCode = null, decimal? unitQuantity = null, DateTime? movedAt = null,
        string? sourceType = null, Guid? sourceId = null, Guid warehouseId = default, Guid? counterWarehouseId = null,
        Guid? voucherId = null, decimal? unitCost = null, string? reasonCode = null, decimal? balanceAfter = null,
        Guid? locationId = null, Guid? lotId = null, string? serialNumber = null)
    {
        if (quantity == 0) throw new ArgumentException("Quantity cannot be zero.", nameof(quantity));

        Id = id;
        ProductId = productId;
        WarehouseId = warehouseId;
        LocationId = locationId;
        LotId = lotId;
        SerialNumber = string.IsNullOrWhiteSpace(serialNumber) ? null : serialNumber.Trim().ToUpperInvariant();
        CounterWarehouseId = counterWarehouseId;
        VoucherId = voucherId;
        Quantity = quantity;
        MovementType = movementType;
        UnitCost = unitCost;
        ReasonCode = string.IsNullOrWhiteSpace(reasonCode) ? null : reasonCode.Trim();
        BalanceAfter = balanceAfter;
        ReferenceDocument = referenceDocument?.Trim();
        Notes = notes?.Trim();
        UnitCode = unitCode;
        UnitQuantity = unitQuantity;
        MovedAt = DateTime.SpecifyKind(movedAt ?? DateTime.UtcNow, DateTimeKind.Utc);
        SourceType = sourceType;
        SourceId = sourceId;
    }
}
