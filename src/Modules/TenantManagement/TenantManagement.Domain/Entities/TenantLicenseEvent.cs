using System;

namespace TenantManagement.Domain.Entities;

/// <summary>Immutable audit entry recording a license, plan, quota, billing, or status change on a tenant.</summary>
public class TenantLicenseEvent
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public string EventType { get; private set; } = null!;
    public string Summary { get; private set; } = null!;
    public string? OldValue { get; private set; }
    public string? NewValue { get; private set; }
    public string? Note { get; private set; }
    public Guid? PerformedByUserId { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private TenantLicenseEvent() { }

    public static TenantLicenseEvent Create(
        Guid tenantId,
        string eventType,
        string summary,
        string? oldValue = null,
        string? newValue = null,
        string? note = null,
        Guid? performedByUserId = null)
    {
        return new TenantLicenseEvent
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            EventType = eventType,
            Summary = summary.Length > 300 ? summary[..300] : summary,
            OldValue = oldValue?.Length > 250 ? oldValue[..250] : oldValue,
            NewValue = newValue?.Length > 250 ? newValue[..250] : newValue,
            Note = string.IsNullOrWhiteSpace(note) ? null : (note.Trim().Length > 500 ? note.Trim()[..500] : note.Trim()),
            PerformedByUserId = performedByUserId,
            CreatedAt = DateTime.UtcNow
        };
    }
}
