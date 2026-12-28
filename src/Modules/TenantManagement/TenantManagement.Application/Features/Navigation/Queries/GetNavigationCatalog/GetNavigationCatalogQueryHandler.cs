using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.Navigation.Dtos;
using TenantManagement.Application.Features.Tenants.Common;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Features.Navigation.Queries.GetNavigationCatalog;

public sealed class GetNavigationCatalogQueryHandler
    : IQueryHandler<GetNavigationCatalogQuery, NavigationCatalogDto>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ICurrentUserService _user;

    public GetNavigationCatalogQueryHandler(ITenantManagementDbContext db, ICurrentUserService user)
    {
        _db = db;
        _user = user;
    }

    public async Task<NavigationCatalogDto> Handle(GetNavigationCatalogQuery request, CancellationToken cancellationToken)
    {
        _user.RequireSuperAdmin();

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

        var parentKey = string.IsNullOrWhiteSpace(request.ParentModuleKey)
            ? null
            : request.ParentModuleKey.Trim().ToLowerInvariant();

        IEnumerable<NavigationGroup> filteredGroups = groups;
        IEnumerable<NavigationModule> filteredModules = modules;

        if (request.IsVisible is { } isVisible)
        {
            filteredModules = filteredModules.Where(m => m.IsVisible == isVisible);
            if (parentKey is null)
            {
                filteredGroups = filteredGroups.Where(g => g.IsVisible == isVisible);
            }
        }

        if (parentKey is not null)
        {
            filteredModules = filteredModules.Where(m => m.GroupKey == parentKey);
        }

        var orderedGroups = filteredGroups
            .OrderBy(g => g.DisplayOrder)
            .ThenBy(g => g.Key, StringComparer.Ordinal)
            .Select(NavigationGroupDto.From)
            .ToList();

        var orderedModules = filteredModules
            .OrderBy(m => m.GroupKey, StringComparer.Ordinal)
            .ThenBy(m => m.DisplayOrder)
            .ThenBy(m => m.Key, StringComparer.Ordinal)
            .Select(NavigationModuleDto.From)
            .ToList();

        return new NavigationCatalogDto(orderedGroups, orderedModules);
    }
}
