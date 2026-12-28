using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Domain.Interfaces;
using FluentValidation.Results;
using TenantManagement.Contracts;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;

namespace Finance.Application.Common;

internal static class BranchScopeResolver
{
    public static void EnsureCanMutateOptionalBranch(ICurrentUserService user, ITenantContext context, Guid? entityBranchId)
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

    public static async Task<Guid> ResolveRequiredBranchAsync(
        ITenantContext context,
        ICurrentUserService user,
        IBranchDirectory branches,
        Guid? requestedBranchId,
        CancellationToken cancellationToken)
    {
        if (!context.IsAllBranchesScope)
        {
            var activeBranchId = context.BranchId ?? throw new ForbiddenAccessException();
            if (requestedBranchId.HasValue && requestedBranchId.Value != activeBranchId)
            {
                throw new ForbiddenAccessException();
            }

            return activeBranchId;
        }

        if (!user.CanAccessAllBranches)
        {
            throw new ForbiddenAccessException();
        }

        if (!requestedBranchId.HasValue || requestedBranchId.Value == Guid.Empty)
        {
            throw new ValidationException([new ValidationFailure("BranchId", "Tüm şubeler görünümünde işlem oluştururken şube seçimi zorunludur.")]);
        }

        var tenantId = context.TenantId ?? throw new ForbiddenAccessException();
        var companyId = context.CompanyId ?? throw new ForbiddenAccessException();
        var map = await branches.GetByIdsAsync(tenantId, companyId, [requestedBranchId.Value], cancellationToken);
        if (!map.TryGetValue(requestedBranchId.Value, out var branch) || !branch.IsActive)
        {
            throw new ValidationException([new ValidationFailure("BranchId", "Seçilen şube geçersiz veya aktif değil.")]);
        }

        return requestedBranchId.Value;
    }

    public static async Task<Guid> ResolveRequiredOrDefaultBranchAsync(
        ITenantContext context,
        ICurrentUserService user,
        IBranchDirectory branches,
        Guid? requestedBranchId,
        CancellationToken cancellationToken)
    {
        if (!context.IsAllBranchesScope)
        {
            return await ResolveRequiredBranchAsync(context, user, branches, requestedBranchId, cancellationToken);
        }

        if (!user.CanAccessAllBranches)
        {
            throw new ForbiddenAccessException();
        }

        if (requestedBranchId.HasValue && requestedBranchId.Value != Guid.Empty)
        {
            return await ResolveRequiredBranchAsync(context, user, branches, requestedBranchId, cancellationToken);
        }

        var tenantId = context.TenantId ?? throw new ForbiddenAccessException();
        var companyId = context.CompanyId ?? throw new ForbiddenAccessException();
        var defaultBranch = await branches.GetDefaultBranchAsync(tenantId, companyId, cancellationToken);
        if (defaultBranch is { IsActive: true })
        {
            return defaultBranch.Id;
        }

        var activeBranches = await branches.GetActiveBranchesAsync(tenantId, companyId, cancellationToken);
        return activeBranches.FirstOrDefault(b => b.IsActive)?.Id
            ?? throw new ValidationException([new ValidationFailure("BranchId", "Şirkete ait aktif bir şube bulunamadı.")]);
    }

    public static async Task<Guid?> ResolveOptionalBranchAsync(
        ITenantContext context,
        ICurrentUserService user,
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
            throw new ValidationException([new ValidationFailure("BranchId", "Seçilen şube geçersiz veya aktif değil.")]);
        }

        return effective.Value;
    }
}
