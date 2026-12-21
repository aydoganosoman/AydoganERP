using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.TenantBilling.Dtos;
using TenantManagement.Application.Features.Tenants.Common;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Features.TenantBilling.Commands.CopyBillingFromCompany;

public class CopyBillingFromCompanyCommandHandler : ICommandHandler<CopyBillingFromCompanyCommand, TenantBillingProfileDto>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ICurrentUserService _user;

    public CopyBillingFromCompanyCommandHandler(ITenantManagementDbContext db, ICurrentUserService user)
    {
        _db = db;
        _user = user;
    }

    public async Task<TenantBillingProfileDto> Handle(CopyBillingFromCompanyCommand request, CancellationToken cancellationToken)
    {
        _user.RequireSuperAdmin();

        var tenant = await _db.GetTenantAsync(request.TenantId, cancellationToken);
        var company = await _db.Companies.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == request.CompanyId && c.TenantId == tenant.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Company), request.CompanyId);

        var profile = tenant.BillingProfile;
        if (profile is null)
        {
            profile = new TenantBillingProfile(tenant.Id);
            _db.TenantBillingProfiles.Add(profile);
        }

        profile.CopyFromCompany(company);
        await _db.SaveChangesAsync(cancellationToken);
        return TenantBillingProfileDto.From(profile);
    }
}
