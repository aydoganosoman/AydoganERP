using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.Navigation.Dtos;
using TenantManagement.Application.Features.Tenants.Common;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Features.Navigation.Commands.UpdateTenantNavigationOverrides;

public sealed class UpdateTenantNavigationOverridesCommandHandler
    : ICommandHandler<UpdateTenantNavigationOverridesCommand, IReadOnlyList<TenantNavigationOverrideDto>>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ICurrentUserService _user;

    public UpdateTenantNavigationOverridesCommandHandler(ITenantManagementDbContext db, ICurrentUserService user)
    {
        _db = db;
        _user = user;
    }

    public async Task<IReadOnlyList<TenantNavigationOverrideDto>> Handle(
        UpdateTenantNavigationOverridesCommand request,
        CancellationToken cancellationToken)
    {
        _user.RequireSuperAdmin();
        _ = await _db.GetTenantAsync(request.TenantId, cancellationToken);

        var overrideInputs = request.Overrides ?? [];
        var updatedBy = !string.IsNullOrWhiteSpace(_user.UserEmail)
            ? _user.UserEmail
            : _user.UserId?.ToString();

        var dbGroupKeys = await _db.NavigationGroups
            .AsNoTracking()
            .Select(g => g.Key)
            .ToListAsync(cancellationToken);
        var dbModuleKeys = await _db.NavigationModules
            .AsNoTracking()
            .Select(m => m.Key)
            .ToListAsync(cancellationToken);

        var useDefaults = dbGroupKeys.Count == 0 && dbModuleKeys.Count == 0;
        var validGroupKeys = (useDefaults
            ? NavigationCatalogDefaults.CreateDefaultGroups().Select(g => g.Key)
            : dbGroupKeys).ToHashSet(StringComparer.Ordinal);
        var validModuleKeys = (useDefaults
            ? NavigationCatalogDefaults.CreateDefaultModules().Select(m => m.Key)
            : dbModuleKeys).ToHashSet(StringComparer.Ordinal);

        var normalizedInputs = new List<(string ModuleKey, string? GroupKey, TenantNavigationOverrideInput Input)>(overrideInputs.Count);
        var seenModules = new HashSet<string>(StringComparer.Ordinal);

        foreach (var item in overrideInputs)
        {
            var moduleKey = NavigationKeys.Normalize(item.ModuleKey, "Alt modül");
            Guard.Against(!seenModules.Add(moduleKey), $"Yinelenen alt modül geçersiz kılma anahtarı: '{moduleKey}'.");
            Guard.Against(!validModuleKeys.Contains(moduleKey), $"Tanımsız alt modül anahtarı: '{moduleKey}'.");

            string? groupKey = null;
            if (!string.IsNullOrWhiteSpace(item.GroupKey))
            {
                groupKey = NavigationKeys.Normalize(item.GroupKey, "Modül grubu");
                Guard.Against(!validGroupKeys.Contains(groupKey), $"Tanımsız modül grubu anahtarı: '{groupKey}'.");
            }

            normalizedInputs.Add((moduleKey, groupKey, item));
        }

        var existingOverrides = await _db.TenantNavigationOverrides
            .Where(o => o.TenantId == request.TenantId)
            .ToDictionaryAsync(o => o.ModuleKey, StringComparer.Ordinal, cancellationToken);

        var keptModuleKeys = new HashSet<string>(StringComparer.Ordinal);
        var surviving = new List<TenantNavigationOverride>();

        foreach (var (moduleKey, groupKey, input) in normalizedInputs)
        {
            var isEmpty = input.IsVisible is null && input.DisplayOrder is null && groupKey is null;
            if (isEmpty)
            {
                continue;
            }

            keptModuleKeys.Add(moduleKey);

            if (existingOverrides.TryGetValue(moduleKey, out var existing))
            {
                existing.Update(input.IsVisible, input.DisplayOrder, groupKey, updatedBy);
                surviving.Add(existing);
            }
            else
            {
                var created = TenantNavigationOverride.Create(
                    request.TenantId,
                    moduleKey,
                    input.IsVisible,
                    input.DisplayOrder,
                    groupKey,
                    updatedBy);
                _db.TenantNavigationOverrides.Add(created);
                surviving.Add(created);
            }
        }

        foreach (var (moduleKey, existing) in existingOverrides)
        {
            if (!keptModuleKeys.Contains(moduleKey))
            {
                _db.TenantNavigationOverrides.Remove(existing);
            }
        }

        await _db.SaveChangesAsync(cancellationToken);

        return surviving
            .OrderBy(o => o.ModuleKey, StringComparer.Ordinal)
            .Select(TenantNavigationOverrideDto.From)
            .ToList();
    }
}
