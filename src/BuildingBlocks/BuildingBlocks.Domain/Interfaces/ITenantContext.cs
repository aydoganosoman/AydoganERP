using System;

namespace BuildingBlocks.Domain.Interfaces;

public interface ITenantContext
{
    Guid? TenantId { get; }
    Guid? CompanyId { get; }
    Guid? BranchId { get; }
    bool IsAllBranchesScope { get; }
    void SetTenant(Guid tenantId);
    void SetCompany(Guid companyId);
    void SetBranch(Guid branchId);
    void SetAllBranchesScope();
}
