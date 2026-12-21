using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.Companies.Common;
using TenantManagement.Application.Features.Companies.Dtos;

namespace TenantManagement.Application.Features.Companies.Commands.UpdateCompany;

public class UpdateCompanyCommandHandler : ICommandHandler<UpdateCompanyCommand, CompanyDto>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ITenantContext _context;
    private readonly ICurrentUserService _user;

    public UpdateCompanyCommandHandler(ITenantManagementDbContext db, ITenantContext context, ICurrentUserService user)
    {
        _db = db;
        _context = context;
        _user = user;
    }

    public async Task<CompanyDto> Handle(UpdateCompanyCommand request, CancellationToken cancellationToken)
    {
        var company = await _db.GetOwnedAsync(_context, request.Id, cancellationToken);
        _user.RequireAuthorityOver(_context, company.Id, "company.update");

        company.Rename(request.Name);
        company.Apply(request);
        await _db.SaveChangesAsync(cancellationToken);

        return CompanyDto.From(company);
    }
}
