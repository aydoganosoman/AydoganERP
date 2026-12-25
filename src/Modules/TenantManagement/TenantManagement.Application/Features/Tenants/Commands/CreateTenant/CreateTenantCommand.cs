using BuildingBlocks.Application.Messaging;
using TenantManagement.Application.Features.Tenants.Dtos;
using TenantManagement.Contracts;
using TenantManagement.Domain.Entities;
using TenantManagement.Domain.Enums;

namespace TenantManagement.Application.Features.Tenants.Commands.CreateTenant;

/// <summary>Opens a tenant together with its first TenantAdmin, given by e-mail address.</summary>
public record CreateTenantCommand(
    string Name,
    string Subdomain,
    string? CustomDomain,
    string Plan,
    string AdminEmail,
    LicenseStatus? LicenseStatus = null,
    DateTime? LicenseEndsAt = null,
    DateTime? TrialEndsAt = null,
    int? GracePeriodDays = null,
    InitialBillingInput? Billing = null)
    : ICommand<OnboardedTenant?>;
