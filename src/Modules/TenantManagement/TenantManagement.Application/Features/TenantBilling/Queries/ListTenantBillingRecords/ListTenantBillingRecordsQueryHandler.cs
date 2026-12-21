using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.TenantBilling.Dtos;
using TenantManagement.Application.Features.Tenants.Common;

namespace TenantManagement.Application.Features.TenantBilling.Queries.ListTenantBillingRecords;

public class ListTenantBillingRecordsQueryHandler : IQueryHandler<ListTenantBillingRecordsQuery, IReadOnlyList<TenantBillingRecordDto>>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ICurrentUserService _user;

    public ListTenantBillingRecordsQueryHandler(ITenantManagementDbContext db, ICurrentUserService user)
    {
        _db = db;
        _user = user;
    }

    public async Task<IReadOnlyList<TenantBillingRecordDto>> Handle(ListTenantBillingRecordsQuery request, CancellationToken cancellationToken)
    {
        _user.RequireSuperAdmin();

        var records = await _db.TenantBillingRecords.AsNoTracking()
            .Where(r => r.TenantId == request.TenantId)
            .OrderByDescending(r => r.PeriodEnd)
            .ThenByDescending(r => r.CreatedAt)
            .ToListAsync(cancellationToken);

        return records.Select(TenantBillingRecordDto.From).ToList();
    }
}
