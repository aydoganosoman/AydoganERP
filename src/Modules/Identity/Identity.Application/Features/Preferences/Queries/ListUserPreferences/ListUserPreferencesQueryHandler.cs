using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using Identity.Application.Abstractions;
using Identity.Application.Features.Preferences.Common;
using Identity.Application.Features.Preferences.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Identity.Application.Features.Preferences.Queries.ListUserPreferences;

public class ListUserPreferencesQueryHandler : IQueryHandler<ListUserPreferencesQuery, IReadOnlyList<UserPreferenceDto>>
{
    private readonly IIdentityDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantContext _tenantContext;

    public ListUserPreferencesQueryHandler(
        IIdentityDbContext db,
        ICurrentUserService currentUser,
        ITenantContext tenantContext)
    {
        _db = db;
        _currentUser = currentUser;
        _tenantContext = tenantContext;
    }

    public async Task<IReadOnlyList<UserPreferenceDto>> Handle(
        ListUserPreferencesQuery request,
        CancellationToken cancellationToken)
    {
        var (userId, tenantId) = PreferenceHelpers.RequireIdentity(_currentUser, _tenantContext);

        var query = _db.UserPreferences
            .AsNoTracking()
            .Where(p => p.TenantId == tenantId && p.UserId == userId);

        if (request.GlobalOnly || _tenantContext.CompanyId is not { } companyId)
        {
            query = query.Where(p => p.CompanyId == null);
        }
        else
        {
            query = query.Where(p => p.CompanyId == null || p.CompanyId == companyId);
        }

        if (!string.IsNullOrWhiteSpace(request.Prefix))
        {
            var prefix = request.Prefix.Trim();
            query = query.Where(p => p.Key.StartsWith(prefix));
        }

        var items = await query.ToListAsync(cancellationToken);

        // When both global and company-scoped entries exist for the same key, the company-scoped entry wins.
        return items
            .GroupBy(p => p.Key, StringComparer.Ordinal)
            .Select(g => g.OrderByDescending(p => p.CompanyId.HasValue).First().ToDto())
            .OrderBy(dto => dto.Key, StringComparer.Ordinal)
            .ToList();
    }
}
