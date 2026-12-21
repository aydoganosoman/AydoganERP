using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.Companies.Common;
using TenantManagement.Application.Features.Companies.Dtos;

namespace TenantManagement.Application.Features.Companies.Queries.GetCompanyById;

public class GetCompanyByIdQueryHandler : IQueryHandler<GetCompanyByIdQuery, CompanyDto>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ITenantContext _context;
    private readonly ICurrentUserService _user;

    public GetCompanyByIdQueryHandler(ITenantManagementDbContext db, ITenantContext context, ICurrentUserService user)
    {
        _db = db;
        _context = context;
        _user = user;
    }

    public async Task<CompanyDto> Handle(GetCompanyByIdQuery request, CancellationToken cancellationToken)
    {
        var company = await _db.GetOwnedReadOnlyAsync(_context, request.Id, cancellationToken);
        _user.RequireAuthorityOver(_context, company.Id, "company.read");
        return CompanyDto.From(company);
    }
}
