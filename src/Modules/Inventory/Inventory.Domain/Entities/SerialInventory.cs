using BuildingBlocks.Domain.Interfaces;

namespace Inventory.Domain.Entities;

public enum SerialStatus
{
    Available = 0,
    Reserved = 1,
    Sold = 2,
    Returned = 3,
    Damaged = 4
}

public class SerialInventory : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid ProductId { get; private set; }
    public string SerialNumber { get; private set; } = null!;
    public SerialStatus Status { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private SerialInventory() { }

    public SerialInventory(Guid id, Guid productId, string serialNumber)
    {
        if (string.IsNullOrWhiteSpace(serialNumber))
            throw new ArgumentException("Serial number is required.", nameof(serialNumber));

        Id = id;
        ProductId = productId;
        SerialNumber = Normalize(serialNumber);
        Status = SerialStatus.Available;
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
