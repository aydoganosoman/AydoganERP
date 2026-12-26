using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Domain.Interfaces;
using TenantManagement.Contracts.Events;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Features.Branches.Common;

internal static class BranchAccess
{
    public static (Guid TenantId, Guid CompanyId) RequireTenantAndCompany(ITenantContext context)
    {
        var tenantId = context.TenantId ?? throw new ForbiddenAccessException();
        var companyId = context.CompanyId ?? throw new ForbiddenAccessException();
        return (tenantId, companyId);
    }

    public static void RequireCompanyWideAccess(ICurrentUserService user)
    {
        if (!user.CanAccessAllBranches)
        {
            throw new ForbiddenAccessException();
        }
    }

    public static BranchCreatedIntegrationEvent ToCreatedEvent(Branch b) => new(
        b.TenantId, b.CompanyId, b.Id, b.Code, b.Name, b.IsDefault, b.IsActive, b.Version, b.UpdatedAt);

    public static BranchUpdatedIntegrationEvent ToUpdatedEvent(Branch b) => new(
        b.TenantId, b.CompanyId, b.Id, b.Code, b.Name, b.IsDefault, b.IsActive, b.Version, b.UpdatedAt);
}
