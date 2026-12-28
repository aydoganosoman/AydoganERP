using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.Branches.Common;
using TenantManagement.Application.Features.Branches.Dtos;
using TenantManagement.Domain.Entities;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;

namespace TenantManagement.Application.Features.Branches.Commands.CreateBranch;

public sealed class CreateBranchCommandHandler(
    ITenantManagementDbContext db,
    ITenantContext context,
    ICurrentUserService user) : ICommandHandler<CreateBranchCommand, BranchDto>
{
    public async Task<BranchDto> Handle(CreateBranchCommand request, CancellationToken cancellationToken)
    {
        BranchAccess.RequireCompanyWideAccess(user);
        var (tenantId, companyId) = BranchAccess.RequireTenantAndCompany(context);

        var normalizedCode = Branch.NormalizeCode(request.Code);
        var exists = await db.Branches.AsNoTracking()
            .AnyAsync(b => b.TenantId == tenantId && b.CompanyId == companyId && b.Code == normalizedCode, cancellationToken);
        if (exists)
        {
            throw new ValidationException([new ValidationFailure(nameof(request.Code), $"'{normalizedCode}' kodlu şube zaten mevcut.")]);
        }

        var branch = Branch.Create(
            Guid.NewGuid(),
            tenantId,
            companyId,
            normalizedCode,
            new BranchData(
                request.Name,
                request.Type,
                request.CityId,
                request.DistrictId,
                request.AddressLine,
                request.Phone,
                request.Email,
                request.ManagerName,
                request.DefaultCashAccountId));

        db.Branches.Add(branch);
        db.EnqueueOutboxMessage(BranchAccess.ToCreatedEvent(branch));
        await db.SaveChangesAsync(cancellationToken);

        return BranchDto.From(branch);
    }
}
