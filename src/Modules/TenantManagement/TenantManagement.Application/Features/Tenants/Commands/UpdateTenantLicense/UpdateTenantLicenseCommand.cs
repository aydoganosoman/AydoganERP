using BuildingBlocks.Application.Messaging;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Features.Tenants.Commands.UpdateTenantLicense;

public record UpdateTenantLicenseCommand(
    Guid Id,
    LicenseStatus LicenseStatus,
    DateTime? LicenseStartsAt,
    DateTime? LicenseEndsAt,
    DateTime? TrialEndsAt,
    int GracePeriodDays) : ICommand<string>;
