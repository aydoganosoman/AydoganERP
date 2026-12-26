using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.Branches.Common;
using TenantManagement.Application.Features.Branches.Dtos;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Features.Branches.Queries.GetBranchById;

public sealed class GetBranchByIdQueryHandler(
    ITenantManagementDbContext db,
    ITenantContext context,
    ICurrentUserService user) : IQueryHandler<GetBranchByIdQuery, BranchDto>
{
    public async Task<BranchDto> Handle(GetBranchByIdQuery request, CancellationToken cancellationToken)
    {
        var (tenantId, companyId) = BranchAccess.RequireTenantAndCompany(context);

        if (!user.CanAccessAllBranches && context.BranchId != request.Id)
        {
            throw new ForbiddenAccessException();
        }

        var branch = await db.Branches.AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == request.Id && b.TenantId == tenantId && b.CompanyId == companyId, cancellationToken)
            ?? throw new NotFoundException(nameof(Branch), request.Id);

        return BranchDto.From(branch);
    }
}
