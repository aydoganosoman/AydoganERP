using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.Branches.Common;
using TenantManagement.Application.Features.Branches.Dtos;
using TenantManagement.Domain.Entities;
using TenantManagement.Domain.Enums;

namespace TenantManagement.Application.Features.Branches.Commands.ChangeBranchStatus;

public sealed class ChangeBranchStatusCommandHandler(
    ITenantManagementDbContext db,
    ITenantContext context,
    ICurrentUserService user) : ICommandHandler<ChangeBranchStatusCommand, BranchDto>
{
    public async Task<BranchDto> Handle(ChangeBranchStatusCommand request, CancellationToken cancellationToken)
    {
        BranchAccess.RequireCompanyWideAccess(user);
        var (tenantId, companyId) = BranchAccess.RequireTenantAndCompany(context);

        var branch = await db.Branches
            .FirstOrDefaultAsync(b => b.Id == request.Id && b.TenantId == tenantId && b.CompanyId == companyId, cancellationToken)
            ?? throw new NotFoundException(nameof(Branch), request.Id);

        if (request.Status == BranchStatus.Active)
        {
            branch.Activate();
        }
        else
        {
            branch.Deactivate();
        }

        db.EnqueueOutboxMessage(BranchAccess.ToUpdatedEvent(branch));
        await db.SaveChangesAsync(cancellationToken);

        return BranchDto.From(branch);
    }
}
