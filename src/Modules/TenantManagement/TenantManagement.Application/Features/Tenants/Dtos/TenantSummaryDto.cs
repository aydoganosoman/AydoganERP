namespace TenantManagement.Application.Features.Tenants.Dtos;

public record TenantSummaryDto(
    Guid Id,
    string Name,
    string Subdomain,
    string? CustomDomain,
    string Plan,
    bool IsActive,
    string LicenseStatus,
    DateTime? LicenseEndsAt,
    DateTime? TrialEndsAt,
    int? RemainingDays,
    DateTime CreatedAt,
    int UserCount,
    int CompanyCount,
    int? UserLimit,
    int? CompanyLimit,
    string? BillingLegalTitle,
    string? BillingTaxNumber,
    bool BillingProfileComplete);
