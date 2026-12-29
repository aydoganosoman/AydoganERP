using Microsoft.EntityFrameworkCore;
using TenantManagement.Contracts;
using TenantManagement.Domain.Enums;
using TenantManagement.Infrastructure.Data;

namespace TenantManagement.Infrastructure.Services;

public sealed class BranchDirectory(MasterDbContext db) : IBranchDirectory
{
    public async Task<IReadOnlyList<BranchInfo>> GetActiveBranchesAsync(
        Guid tenantId,
        Guid companyId,
        CancellationToken cancellationToken = default) =>
        await db.Branches.AsNoTracking()
            .Where(b => b.TenantId == tenantId && b.CompanyId == companyId && b.Status == BranchStatus.Active)
            .OrderByDescending(b => b.IsDefault)
            .ThenBy(b => b.Code)
            .Select(b => new BranchInfo(b.Id, b.CompanyId, b.Code, b.Name, b.IsDefault, true, b.DefaultCashAccountId))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<BranchInfo>> GetActiveBranchesForTenantAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default) =>
        await db.Branches.AsNoTracking()
            .Where(b => b.TenantId == tenantId && b.Status == BranchStatus.Active)
            .OrderByDescending(b => b.IsDefault)
            .ThenBy(b => b.Code)
            .Select(b => new BranchInfo(b.Id, b.CompanyId, b.Code, b.Name, b.IsDefault, true, b.DefaultCashAccountId))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, BranchInfo>> GetByIdsAsync(
        Guid tenantId,
        Guid companyId,
        IReadOnlyCollection<Guid> branchIds,
        CancellationToken cancellationToken = default)
    {
        if (branchIds.Count == 0)
        {
            return new Dictionary<Guid, BranchInfo>();
        }

        var ids = branchIds.Distinct().ToList();
        return await db.Branches.AsNoTracking()
            .Where(b => b.TenantId == tenantId && b.CompanyId == companyId && ids.Contains(b.Id))
            .Select(b => new BranchInfo(b.Id, b.CompanyId, b.Code, b.Name, b.IsDefault, b.Status == BranchStatus.Active, b.DefaultCashAccountId))
            .ToDictionaryAsync(b => b.Id, cancellationToken);
    }

    public Task<BranchInfo?> GetDefaultBranchAsync(
        Guid tenantId,
        Guid companyId,
        CancellationToken cancellationToken = default) =>
        db.Branches.AsNoTracking()
            .Where(b => b.TenantId == tenantId && b.CompanyId == companyId && b.IsDefault && b.Status == BranchStatus.Active)
            .Select(b => new BranchInfo(b.Id, b.CompanyId, b.Code, b.Name, b.IsDefault, true, b.DefaultCashAccountId))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlySet<Guid>> GetDefaultCashAccountIdsAsync(
        Guid tenantId,
        Guid companyId,
        CancellationToken cancellationToken = default)
    {
        var ids = await db.Branches.AsNoTracking()
            .Where(b => b.TenantId == tenantId && b.CompanyId == companyId && b.DefaultCashAccountId != null)
            .Select(b => b.DefaultCashAccountId!.Value)
            .Distinct()
            .ToListAsync(cancellationToken);
        return ids.ToHashSet();
    }
}
