using TenantManagement.Domain.Entities;
using TenantManagement.Domain.Enums;

namespace TenantManagement.Application.Features.Companies.Dtos;

/// <summary>Never carries the password: callers only learn whether one is stored.</summary>
public record EInvoiceSettingsDto(
    EInvoiceProvider Provider,
    string Username,
    bool HasPassword,
    string? ConnectorGuid,
    bool IsTestMode,
    bool IsActive,
    DateTime UpdatedAt);
