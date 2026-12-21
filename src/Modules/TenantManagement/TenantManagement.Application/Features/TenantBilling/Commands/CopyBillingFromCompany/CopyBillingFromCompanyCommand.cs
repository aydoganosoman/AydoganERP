using BuildingBlocks.Application.Messaging;
using TenantManagement.Application.Features.TenantBilling.Dtos;

namespace TenantManagement.Application.Features.TenantBilling.Commands.CopyBillingFromCompany;

public record CopyBillingFromCompanyCommand(Guid TenantId, Guid CompanyId) : ICommand<TenantBillingProfileDto>;
