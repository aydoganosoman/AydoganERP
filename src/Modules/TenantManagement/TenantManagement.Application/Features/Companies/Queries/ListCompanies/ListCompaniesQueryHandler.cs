using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.Companies.Common;
using TenantManagement.Application.Features.Companies.Dtos;

namespace TenantManagement.Application.Features.Companies.Queries.ListCompanies;

public class ListCompaniesQueryHandler : IQueryHandler<ListCompaniesQuery, IReadOnlyList<CompanyDto>>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ITenantContext _context;
    private readonly ICurrentUserService _user;

    public ListCompaniesQueryHandler(ITenantManagementDbContext db, ITenantContext context, ICurrentUserService user)
    {
        _db = db;
        _context = context;
        _user = user;
    }

    public async Task<IReadOnlyList<CompanyDto>> Handle(ListCompaniesQuery request, CancellationToken cancellationToken)
    {
        var tenantId = _context.RequireTenant();
        var seesAll = _user.HasTenantPermission("company.read");
        var activeCompany = _context.CompanyId;
        var companies = await _db.Companies.AsNoTracking()
            .Where(c => c.TenantId == tenantId && (seesAll || c.Id == activeCompany))
            .OrderByDescending(c => c.IsDefault).ThenBy(c => c.Name)
            .ToListAsync(cancellationToken);

        return companies.Select(CompanyDto.From).ToList();
    }
}
