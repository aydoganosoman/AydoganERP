using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.Navigation.Dtos;
using TenantManagement.Contracts;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Features.Navigation.Queries.GetErpNavigationMenu;

public sealed class GetErpNavigationMenuQueryHandler : IQueryHandler<GetErpNavigationMenuQuery, ErpMenuDto>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ITenantContext _context;
    private readonly ICurrentUserService _user;
    private readonly ITenantDirectory _tenants;

    public GetErpNavigationMenuQueryHandler(
        ITenantManagementDbContext db,
        ITenantContext context,
        ICurrentUserService user,
        ITenantDirectory tenants)
    {
        _db = db;
        _context = context;
        _user = user;
        _tenants = tenants;
    }

    public async Task<ErpMenuDto> Handle(GetErpNavigationMenuQuery request, CancellationToken cancellationToken)
    {
        if (_context.TenantId is null && !_user.IsSuperAdmin)
        {
            throw new ForbiddenAccessException();
        }

        IReadOnlyList<NavigationGroup> groups = await _db.NavigationGroups
            .AsNoTracking()
            .ToListAsync(cancellationToken);
        IReadOnlyList<NavigationModule> modules = await _db.NavigationModules
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        if (groups.Count == 0 && modules.Count == 0)
        {
            groups = NavigationCatalogDefaults.CreateDefaultGroups();
            modules = NavigationCatalogDefaults.CreateDefaultModules();
        }

        Dictionary<string, TenantNavigationOverride> overrides;
        IReadOnlyList<string> enabledFeatures;

        if (_context.TenantId is { } tenantId)
        {
            overrides = await _db.TenantNavigationOverrides
                .AsNoTracking()
                .Where(o => o.TenantId == tenantId)
                .ToDictionaryAsync(o => o.ModuleKey, StringComparer.Ordinal, cancellationToken);
            enabledFeatures = await _tenants.GetEnabledFeaturesAsync(tenantId, cancellationToken);
        }
        else
        {
            overrides = new Dictionary<string, TenantNavigationOverride>(StringComparer.Ordinal);
            enabledFeatures = FeatureCatalog.All.Select(f => f.Key).ToList();
        }

        var enabledFeatureSet = enabledFeatures.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var visibleGroups = groups
            .Where(g => g.IsVisible)
            .ToDictionary(g => g.Key, StringComparer.Ordinal);

        var itemsByGroup = new Dictionary<string, List<ErpMenuItemDto>>(StringComparer.Ordinal);

        foreach (var module in modules)
        {
            overrides.TryGetValue(module.Key, out var ov);

            var effectiveVisible = ov?.IsVisible ?? module.IsVisible;
            var effectiveOrder = ov?.DisplayOrder ?? module.DisplayOrder;
            var effectiveGroupKey = ov?.GroupKey ?? module.GroupKey;

            if (!effectiveVisible || !visibleGroups.ContainsKey(effectiveGroupKey))
            {
                continue;
            }

            if (module.RequiredFeatureKey is not null && !enabledFeatureSet.Contains(module.RequiredFeatureKey))
            {
                continue;
            }

            if (!_user.IsSuperAdmin
                && module.RequiredPermission is not null
                && !_user.Permissions.Contains(module.RequiredPermission)
                && !_user.TenantPermissions.Contains(module.RequiredPermission))
            {
                continue;
            }

            if (!itemsByGroup.TryGetValue(effectiveGroupKey, out var list))
            {
                list = [];
                itemsByGroup[effectiveGroupKey] = list;
            }

            list.Add(new ErpMenuItemDto(
                module.Key,
                effectiveGroupKey,
                module.Name,
                module.Route,
                module.Icon,
                effectiveOrder,
                module.RequiredFeatureKey,
                module.RequiredPermission));
        }

        var menuGroups = visibleGroups.Values
            .Where(g => itemsByGroup.ContainsKey(g.Key))
            .OrderBy(g => g.DisplayOrder)
            .ThenBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => new ErpMenuGroupDto(
                g.Key,
                g.Name,
                g.Icon,
                g.DisplayOrder,
                itemsByGroup[g.Key]
                    .OrderBy(i => i.DisplayOrder)
                    .ThenBy(i => i.Key, StringComparer.Ordinal)
                    .ToList()))
            .ToList();

        return new ErpMenuDto(menuGroups, enabledFeatures);
    }
}
