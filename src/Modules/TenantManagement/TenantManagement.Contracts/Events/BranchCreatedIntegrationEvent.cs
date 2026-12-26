namespace TenantManagement.Contracts.Events;

/// <summary>Published via Outbox when a new branch is created inside a company.</summary>
public sealed record BranchCreatedIntegrationEvent(
    Guid TenantId,
    Guid CompanyId,
    Guid BranchId,
    string Code,
    string Name,
    bool IsDefault,
    bool IsActive,
    long Version,
    DateTime OccurredAtUtc);
