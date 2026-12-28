using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.Branches.Common;
using TenantManagement.Application.Features.Branches.Dtos;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Features.Branches.Commands.UpdateBranch;

public sealed class UpdateBranchCommandHandler(
    ITenantManagementDbContext db,
    ITenantContext context,
    ICurrentUserService user) : ICommandHandler<UpdateBranchCommand, BranchDto>
{
    public async Task<BranchDto> Handle(UpdateBranchCommand request, CancellationToken cancellationToken)
    {
        BranchAccess.RequireCompanyWideAccess(user);
        var (tenantId, companyId) = BranchAccess.RequireTenantAndCompany(context);

        var branch = await db.Branches
            .FirstOrDefaultAsync(b => b.Id == request.Id && b.TenantId == tenantId && b.CompanyId == companyId, cancellationToken)
            ?? throw new NotFoundException(nameof(Branch), request.Id);

        branch.Update(new BranchData(
            request.Name,
            request.Type,
            request.CityId,
            request.DistrictId,
            request.AddressLine,
            request.Phone,
            request.Email,
            request.ManagerName,
            request.DefaultCashAccountId));

        db.EnqueueOutboxMessage(BranchAccess.ToUpdatedEvent(branch));
        await db.SaveChangesAsync(cancellationToken);

        return BranchDto.From(branch);
    }
}
