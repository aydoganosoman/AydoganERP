using TenantManagement.Application.Features.TenantBilling.Dtos;
using TenantManagement.Contracts;
using TenantManagement.Domain.Entities;
using TenantManagement.Domain.Enums;

namespace TenantManagement.Application.Features.Tenants.Dtos;

public record TenantDetailDto(
    Guid Id,
    string Name,
    string Subdomain,
    string? CustomDomain,
    string Plan,
    bool IsActive,
    LicenseStatus LicenseStatus,
    string EffectiveLicenseStatus,
    DateTime? LicenseStartsAt,
    DateTime? LicenseEndsAt,
    DateTime? TrialEndsAt,
    int GracePeriodDays,
    int? RemainingDays,
    string? SuspensionReason,
    DateTime CreatedAt,
    int? UserLimit,
    int? UserLimitOverride,
    TenantQuotasDto Quotas,
    IReadOnlyList<TenantFeatureStateDto> Features,
    TenantBillingProfileDto? BillingProfile,
    IReadOnlyList<TenantCompanyDto> Companies,
    IReadOnlyList<TenantMember> Users,
    IReadOnlyList<PendingInvitation> PendingInvitations);
