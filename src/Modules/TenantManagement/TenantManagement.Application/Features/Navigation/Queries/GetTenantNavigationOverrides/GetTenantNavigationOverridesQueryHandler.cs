using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.Navigation.Dtos;
using TenantManagement.Application.Features.Tenants.Common;

namespace TenantManagement.Application.Features.Navigation.Queries.GetTenantNavigationOverrides;

public sealed class GetTenantNavigationOverridesQueryHandler
    : IQueryHandler<GetTenantNavigationOverridesQuery, IReadOnlyList<TenantNavigationOverrideDto>>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ICurrentUserService _user;

    public GetTenantNavigationOverridesQueryHandler(ITenantManagementDbContext db, ICurrentUserService user)
    {
        _db = db;
        _user = user;
    }

    public async Task<IReadOnlyList<TenantNavigationOverrideDto>> Handle(
        GetTenantNavigationOverridesQuery request,
        CancellationToken cancellationToken)
    {
        _user.RequireSuperAdmin();
        _ = await _db.GetTenantAsync(request.TenantId, cancellationToken);

        var items = await _db.TenantNavigationOverrides
            .AsNoTracking()
            .Where(o => o.TenantId == request.TenantId)
            .OrderBy(o => o.ModuleKey)
            .ToListAsync(cancellationToken);

        return items.Select(TenantNavigationOverrideDto.From).ToList();
    }
}
