using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Inventory.Domain.Enums;

namespace Inventory.Domain.Entities;

/// <summary>Holds warehouse stock against an order, draft document, or manual reservation.</summary>
public class StockReservation : IBranchEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public Guid WarehouseId { get; private set; }
    public Guid ProductId { get; private set; }
    public decimal Quantity { get; private set; }
    public StockReservationStatus Status { get; private set; }
    public string? ReferenceType { get; private set; }
    public Guid? ReferenceId { get; private set; }
    public string? ReferenceNumber { get; private set; }
    public DateTime? ExpiresAt { get; private set; }
    public string? Notes { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public DateTime? ResolvedAt { get; private set; }

    private StockReservation() { }

    public static StockReservation Create(
        Guid id,
        Guid warehouseId,
        Guid productId,
        decimal quantity,
        string? referenceType = null,
        Guid? referenceId = null,
        string? referenceNumber = null,
        DateTime? expiresAt = null,
        string? notes = null)
    {
        Guard.Against(warehouseId == Guid.Empty, "Depo seçimi zorunludur.");
        Guard.Against(productId == Guid.Empty, "Ürün seçimi zorunludur.");
        Guard.Against(quantity <= 0, "Rezervasyon miktarı pozitif olmalıdır.");

        var now = DateTime.UtcNow;
        return new StockReservation
        {
            Id = id,
            WarehouseId = warehouseId,
            ProductId = productId,
            Quantity = quantity,
            Status = StockReservationStatus.Active,
            ReferenceType = Clean(referenceType),
            ReferenceId = referenceId,
            ReferenceNumber = Clean(referenceNumber),
            ExpiresAt = expiresAt.HasValue ? ToUtc(expiresAt.Value) : null,
            Notes = Clean(notes),
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public void Consume(DateTime atUtc)
    {
        EnsureActive("tüketilemez");
        var utc = ToUtc(atUtc);
        Status = StockReservationStatus.Consumed;
        ResolvedAt = utc;
        UpdatedAt = utc;
    }

    public void Release(DateTime atUtc, string? notes = null)
    {
        EnsureActive("serbest bırakılamaz");
        var utc = ToUtc(atUtc);
        Status = StockReservationStatus.Released;
        if (!string.IsNullOrWhiteSpace(notes))
        {
            Notes = notes.Trim();
        }
        ResolvedAt = utc;
        UpdatedAt = utc;
    }

    public void Expire(DateTime atUtc)
    {
        EnsureActive("süre dolumu işaretlenemez");
        var utc = ToUtc(atUtc);
        Status = StockReservationStatus.Expired;
        ResolvedAt = utc;
        UpdatedAt = utc;
    }

    private void EnsureActive(string action) =>
        Guard.Against(Status != StockReservationStatus.Active, $"Yalnızca aktif rezervasyonlar {action}.");

    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
