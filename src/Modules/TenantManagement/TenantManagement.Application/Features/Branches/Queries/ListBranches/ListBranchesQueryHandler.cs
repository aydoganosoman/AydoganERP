using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.Branches.Common;
using TenantManagement.Application.Features.Branches.Dtos;

namespace TenantManagement.Application.Features.Branches.Queries.ListBranches;

public sealed class ListBranchesQueryHandler(
    ITenantManagementDbContext db,
    ITenantContext context,
    ICurrentUserService user) : IQueryHandler<ListBranchesQuery, IReadOnlyList<BranchDto>>
{
    public async Task<IReadOnlyList<BranchDto>> Handle(ListBranchesQuery request, CancellationToken cancellationToken)
    {
        var (tenantId, companyId) = BranchAccess.RequireTenantAndCompany(context);

        var query = db.Branches.AsNoTracking()
            .Where(b => b.TenantId == tenantId && b.CompanyId == companyId);

        if (!user.CanAccessAllBranches && context.BranchId.HasValue)
        {
            var branchId = context.BranchId.Value;
            query = query.Where(b => b.Id == branchId);
        }

        if (request.Status.HasValue)
        {
            query = query.Where(b => b.Status == request.Status.Value);
        }

        if (request.Type.HasValue)
        {
            query = query.Where(b => b.Type == request.Type.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Q))
        {
            var term = request.Q.Trim().ToLower();
            query = query.Where(b => b.Code.ToLower().Contains(term) || b.Name.ToLower().Contains(term));
        }

        var branches = await query
            .OrderByDescending(b => b.IsDefault)
            .ThenBy(b => b.Code)
            .ToListAsync(cancellationToken);

        return branches.Select(BranchDto.From).ToList();
    }
}
