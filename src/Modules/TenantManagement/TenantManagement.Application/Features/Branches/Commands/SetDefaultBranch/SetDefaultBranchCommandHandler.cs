using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.Branches.Common;
using TenantManagement.Application.Features.Branches.Dtos;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Features.Branches.Commands.SetDefaultBranch;

public sealed class SetDefaultBranchCommandHandler(
    ITenantManagementDbContext db,
    ITenantContext context,
    ICurrentUserService user) : ICommandHandler<SetDefaultBranchCommand, BranchDto>
{
    public async Task<BranchDto> Handle(SetDefaultBranchCommand request, CancellationToken cancellationToken)
    {
        BranchAccess.RequireCompanyWideAccess(user);
        var (tenantId, companyId) = BranchAccess.RequireTenantAndCompany(context);

        var branch = await db.Branches
            .FirstOrDefaultAsync(b => b.Id == request.Id && b.TenantId == tenantId && b.CompanyId == companyId, cancellationToken)
            ?? throw new NotFoundException(nameof(Branch), request.Id);

        if (branch.IsDefault)
        {
            return BranchDto.From(branch);
        }

        var previousDefaults = await db.Branches
            .Where(b => b.TenantId == tenantId && b.CompanyId == companyId && b.IsDefault && b.Id != branch.Id)
            .ToListAsync(cancellationToken);

        foreach (var prev in previousDefaults)
        {
            prev.SetDefault(false);
            db.EnqueueOutboxMessage(BranchAccess.ToUpdatedEvent(prev));
        }

        // Flush unsetting previous default first so the partial unique index (IsDefault = true) stays satisfied.
        if (previousDefaults.Count > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        branch.SetDefault(true);
        db.EnqueueOutboxMessage(BranchAccess.ToUpdatedEvent(branch));
        await db.SaveChangesAsync(cancellationToken);

        return BranchDto.From(branch);
    }
}
