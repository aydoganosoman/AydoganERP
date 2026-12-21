namespace TenantManagement.Application.Features.TenantBilling.Dtos;

public record TenantLicenseEventDto(
    Guid Id,
    string EventType,
    string Summary,
    string? OldValue,
    string? NewValue,
    string? Note,
    Guid? PerformedByUserId,
    DateTime CreatedAt);
