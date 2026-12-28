using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.Navigation.Dtos;
using TenantManagement.Application.Features.Tenants.Common;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Features.Navigation.Commands.UpdateNavigationCatalog;

public sealed class UpdateNavigationCatalogCommandHandler
    : ICommandHandler<UpdateNavigationCatalogCommand, NavigationCatalogDto>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ICurrentUserService _user;

    public UpdateNavigationCatalogCommandHandler(ITenantManagementDbContext db, ICurrentUserService user)
    {
        _db = db;
        _user = user;
    }

    public async Task<NavigationCatalogDto> Handle(UpdateNavigationCatalogCommand request, CancellationToken cancellationToken)
    {
        _user.RequireSuperAdmin();

        Guard.Against(request.Groups is null || request.Groups.Count == 0, "En az bir modül grubu tanımlanmalıdır.");
        var moduleInputs = request.Modules ?? [];

        var updatedBy = !string.IsNullOrWhiteSpace(_user.UserEmail)
            ? _user.UserEmail
            : _user.UserId?.ToString();

        var normalizedGroups = new List<(string Key, NavigationGroupInput Input)>(request.Groups!.Count);
        var groupKeySet = new HashSet<string>(StringComparer.Ordinal);
        foreach (var group in request.Groups)
        {
            var key = NavigationKeys.Normalize(group.Key, "Modül grubu");
            Guard.Against(!groupKeySet.Add(key), $"Yinelenen modül grubu anahtarı: '{key}'.");
            normalizedGroups.Add((key, group));
        }

        var normalizedModules = new List<(string Key, string GroupKey, string? FeatureKey, NavigationModuleInput Input)>(moduleInputs.Count);
        var moduleKeySet = new HashSet<string>(StringComparer.Ordinal);
        foreach (var module in moduleInputs)
        {
            var key = NavigationKeys.Normalize(module.Key, "Alt modül");
            Guard.Against(!moduleKeySet.Add(key), $"Yinelenen alt modül anahtarı: '{key}'.");

            var groupKey = NavigationKeys.Normalize(module.GroupKey, "Modül grubu");
            Guard.Against(!groupKeySet.Contains(groupKey), $"Alt modül '{key}' tanımsız bir modül grubuna ('{groupKey}') bağlı.");

            string? featureKey = null;
            if (!string.IsNullOrWhiteSpace(module.RequiredFeatureKey))
            {
                featureKey = module.RequiredFeatureKey.Trim().ToLowerInvariant();
                Guard.Against(!FeatureCatalog.IsKnown(featureKey), $"Tanımsız özellik anahtarı: '{module.RequiredFeatureKey}'.");
            }

            normalizedModules.Add((key, groupKey, featureKey, module));
        }

        var existingGroups = await _db.NavigationGroups
            .ToDictionaryAsync(g => g.Key, StringComparer.Ordinal, cancellationToken);
        var existingModules = await _db.NavigationModules
            .ToDictionaryAsync(m => m.Key, StringComparer.Ordinal, cancellationToken);

        var survivingGroups = new List<NavigationGroup>(normalizedGroups.Count);
        foreach (var (key, input) in normalizedGroups)
        {
            if (existingGroups.TryGetValue(key, out var existing))
            {
                existing.Update(input.Name, input.Icon, input.DisplayOrder, input.IsVisible, updatedBy);
                survivingGroups.Add(existing);
            }
            else
            {
                var created = NavigationGroup.Create(key, input.Name, input.Icon, input.DisplayOrder, input.IsVisible, updatedBy);
                _db.NavigationGroups.Add(created);
                survivingGroups.Add(created);
            }
        }

        var survivingModules = new List<NavigationModule>(normalizedModules.Count);
        foreach (var (key, groupKey, featureKey, input) in normalizedModules)
        {
            if (existingModules.TryGetValue(key, out var existing))
            {
                existing.Update(
                    groupKey,
                    input.Name,
                    input.Route,
                    input.Icon,
                    input.DisplayOrder,
                    input.IsVisible,
                    featureKey,
                    input.RequiredPermission,
                    updatedBy);
                survivingModules.Add(existing);
            }
            else
            {
                var created = NavigationModule.Create(
                    key,
                    groupKey,
                    input.Name,
                    input.Route,
                    input.Icon,
                    input.DisplayOrder,
                    input.IsVisible,
                    featureKey,
                    input.RequiredPermission,
                    updatedBy);
                _db.NavigationModules.Add(created);
                survivingModules.Add(created);
            }
        }

        foreach (var (key, existing) in existingModules)
        {
            if (!moduleKeySet.Contains(key))
            {
                _db.NavigationModules.Remove(existing);
            }
        }

        foreach (var (key, existing) in existingGroups)
        {
            if (!groupKeySet.Contains(key))
            {
                _db.NavigationGroups.Remove(existing);
            }
        }

        var existingOverrides = await _db.TenantNavigationOverrides.ToListAsync(cancellationToken);
        foreach (var ov in existingOverrides)
        {
            if (!moduleKeySet.Contains(ov.ModuleKey) || (ov.GroupKey is not null && !groupKeySet.Contains(ov.GroupKey)))
            {
                _db.TenantNavigationOverrides.Remove(ov);
            }
        }

        await _db.SaveChangesAsync(cancellationToken);

        var orderedGroups = survivingGroups
            .OrderBy(g => g.DisplayOrder)
            .ThenBy(g => g.Key, StringComparer.Ordinal)
            .Select(NavigationGroupDto.From)
            .ToList();

        var orderedModules = survivingModules
            .OrderBy(m => m.GroupKey, StringComparer.Ordinal)
            .ThenBy(m => m.DisplayOrder)
            .ThenBy(m => m.Key, StringComparer.Ordinal)
            .Select(NavigationModuleDto.From)
            .ToList();

        return new NavigationCatalogDto(orderedGroups, orderedModules);
    }
}
