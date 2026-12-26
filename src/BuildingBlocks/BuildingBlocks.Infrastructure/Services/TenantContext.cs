using System;
using BuildingBlocks.Domain.Interfaces;

namespace BuildingBlocks.Infrastructure.Services;

public class TenantContext : ITenantContext
{
    public Guid? TenantId { get; private set; }
    public Guid? CompanyId { get; private set; }
    public Guid? BranchId { get; private set; }
    public bool IsAllBranchesScope { get; private set; }

    public void SetTenant(Guid tenantId)
    {
        TenantId = tenantId;
    }

    public void SetCompany(Guid companyId)
    {
        CompanyId = companyId;
    }

    public void SetBranch(Guid branchId)
    {
        BranchId = branchId;
        IsAllBranchesScope = false;
    }

    public void SetAllBranchesScope()
    {
        BranchId = null;
        IsAllBranchesScope = true;
    }
}
