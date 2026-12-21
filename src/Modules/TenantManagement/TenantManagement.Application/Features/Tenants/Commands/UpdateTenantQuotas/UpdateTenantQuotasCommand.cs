using BuildingBlocks.Application.Messaging;
using TenantManagement.Application.Features.Tenants.Dtos;

namespace TenantManagement.Application.Features.Tenants.Commands.UpdateTenantQuotas;

/// <summary>Replaces all quota overrides at once. Null follows the plan; 0 means unlimited.</summary>
public record UpdateTenantQuotasCommand(
    Guid Id,
    int? UserLimitOverride,
    int? CompanyLimitOverride,
    int? StorageQuotaMbOverride,
    int? MonthlyEInvoiceLimitOverride) : ICommand<TenantQuotasDto>;
