namespace TenantManagement.Contracts.Events;

/// <summary>Published via Outbox when a branch's metadata, default flag, or status changes.</summary>
public sealed record BranchUpdatedIntegrationEvent(
    Guid TenantId,
    Guid CompanyId,
    Guid BranchId,
    string Code,
    string Name,
    bool IsDefault,
    bool IsActive,
    long Version,
    DateTime OccurredAtUtc);
