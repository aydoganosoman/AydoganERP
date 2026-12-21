using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.TenantBilling.Dtos;
using TenantManagement.Application.Features.Tenants.Common;

namespace TenantManagement.Application.Features.TenantBilling.Queries.ListTenantLicenseEvents;

public class ListTenantLicenseEventsQueryHandler : IQueryHandler<ListTenantLicenseEventsQuery, IReadOnlyList<TenantLicenseEventDto>>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ICurrentUserService _user;

    public ListTenantLicenseEventsQueryHandler(ITenantManagementDbContext db, ICurrentUserService user)
    {
        _db = db;
        _user = user;
    }

    public async Task<IReadOnlyList<TenantLicenseEventDto>> Handle(ListTenantLicenseEventsQuery request, CancellationToken cancellationToken)
    {
        _user.RequireSuperAdmin();
        var take = Math.Clamp(request.Take, 1, 200);

        return await _db.TenantLicenseEvents.AsNoTracking()
            .Where(e => e.TenantId == request.TenantId)
            .OrderByDescending(e => e.CreatedAt)
            .Take(take)
            .Select(e => new TenantLicenseEventDto(
                e.Id, e.EventType, e.Summary, e.OldValue, e.NewValue, e.Note, e.PerformedByUserId, e.CreatedAt))
            .ToListAsync(cancellationToken);
    }
}
