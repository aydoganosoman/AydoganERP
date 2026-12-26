using BuildingBlocks.Domain.Interfaces;
using Inventory.Domain.Enums;

namespace Inventory.Domain.Entities;

public class SerialInventory : IBranchEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public Guid ProductId { get; private set; }
    public Guid? WarehouseId { get; private set; }
    public Guid? LocationId { get; private set; }
    public Guid? LotId { get; private set; }
    public string SerialNumber { get; private set; } = null!;
    public SerialStatus Status { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private SerialInventory() { }

    public SerialInventory(Guid id, Guid productId, string serialNumber, Guid? warehouseId = null, Guid? locationId = null, Guid? lotId = null)
    {
        if (string.IsNullOrWhiteSpace(serialNumber))
            throw new ArgumentException("Serial number is required.", nameof(serialNumber));

        Id = id;
        ProductId = productId;
        WarehouseId = warehouseId;
        LocationId = locationId;
        LotId = lotId;
        SerialNumber = Normalize(serialNumber);
        Status = SerialStatus.Available;
        UpdatedAt = DateTime.UtcNow;
    }

    public void MoveToWarehouse(Guid? warehouseId)
    {
        WarehouseId = warehouseId;
        UpdatedAt = DateTime.UtcNow;
    }

    public void MoveToLocation(Guid? locationId)
    {
        LocationId = locationId;
        UpdatedAt = DateTime.UtcNow;
    }

    public void AssignLot(Guid? lotId)
    {
        LotId = lotId;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>Serial numbers are kept trimmed and upper case, so the same number cannot be registered twice in another spelling.</summary>
    public static string Normalize(string serialNumber) => serialNumber.Trim().ToUpperInvariant();

    public void UpdateStatus(SerialStatus status)
    {
        Status = status;
        UpdatedAt = DateTime.UtcNow;
    }
}
