namespace TenantManagement.Contracts;

/// <summary>Compact branch representation shared across modules.</summary>
public sealed record BranchInfo(
    Guid Id,
    Guid CompanyId,
    string Code,
    string Name,
    bool IsDefault,
    bool IsActive,
    Guid? DefaultCashAccountId = null);

/// <summary>Cross-module read directory for branches owned by TenantManagement.</summary>
public interface IBranchDirectory
{
    Task<IReadOnlyList<BranchInfo>> GetActiveBranchesAsync(
        Guid tenantId,
        Guid companyId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BranchInfo>> GetActiveBranchesForTenantAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, BranchInfo>> GetByIdsAsync(
        Guid tenantId,
        Guid companyId,
        IReadOnlyCollection<Guid> branchIds,
        CancellationToken cancellationToken = default);

    Task<BranchInfo?> GetDefaultBranchAsync(
        Guid tenantId,
        Guid companyId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlySet<Guid>> GetDefaultCashAccountIdsAsync(
        Guid tenantId,
        Guid companyId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlySet<Guid>>(new HashSet<Guid>());
}
