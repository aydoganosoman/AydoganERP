using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Domain.Interfaces;
using CompanySettings.Application.Common.Helpers;
using TenantManagement.Contracts;

namespace CompanySettings.Application.Common.Helpers;

internal static class OptionalBranchGuard
{
    public static void EnsureCanMutate(ICurrentUserService user, ITenantContext context, Guid? entityBranchId)
    {
        if (entityBranchId is null)
        {
            if (!user.CanAccessAllBranches)
            {
                throw new ForbiddenAccessException();
            }
            return;
        }

        if (!user.CanAccessAllBranches && context.BranchId != entityBranchId)
        {
            throw new ForbiddenAccessException();
        }
    }

    public static async Task<Guid?> ResolveForCreateAsync(
        ICurrentUserService user,
        ITenantContext context,
        IBranchDirectory branches,
        Guid? requestedBranchId,
        CancellationToken cancellationToken)
    {
        if (!user.CanAccessAllBranches)
        {
            var activeBranchId = context.BranchId ?? throw new ForbiddenAccessException();
            if (requestedBranchId.HasValue && requestedBranchId.Value != activeBranchId)
            {
                throw new ForbiddenAccessException();
            }

            return activeBranchId;
        }

        var effective = requestedBranchId ?? (context.IsAllBranchesScope ? null : context.BranchId);
        if (!effective.HasValue)
        {
            return null;
        }

        var tenantId = context.TenantId ?? throw new ForbiddenAccessException();
        var companyId = context.CompanyId ?? throw new ForbiddenAccessException();
        var map = await branches.GetByIdsAsync(tenantId, companyId, [effective.Value], cancellationToken);
        if (!map.TryGetValue(effective.Value, out var branch) || !branch.IsActive)
        {
            throw Rejection.Of("BranchId", "Seçilen şube geçersiz veya aktif değil.");
        }

        return effective.Value;
    }
}
