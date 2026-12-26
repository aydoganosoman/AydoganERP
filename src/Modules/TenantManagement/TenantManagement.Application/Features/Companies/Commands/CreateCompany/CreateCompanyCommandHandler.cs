using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.Companies.Common;
using TenantManagement.Application.Features.Companies.Dtos;
using TenantManagement.Contracts.Events;
using TenantManagement.Domain.Entities;
using TenantManagement.Domain.Enums;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;

namespace TenantManagement.Application.Features.Companies.Commands.CreateCompany;

public class CreateCompanyCommandHandler : ICommandHandler<CreateCompanyCommand, CompanyDto>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ITenantContext _context;
    private readonly ICurrentUserService _user;

    public CreateCompanyCommandHandler(ITenantManagementDbContext db, ITenantContext context, ICurrentUserService user)
    {
        _db = db;
        _context = context;
        _user = user;
    }

    public async Task<CompanyDto> Handle(CreateCompanyCommand request, CancellationToken cancellationToken)
    {
        // A new company is outside every existing company, so only a tenant-wide role may add one.
        if (!_user.HasTenantPermission("company.create"))
        {
            throw new ForbiddenAccessException();
        }

        var tenantId = _context.RequireTenant();
        var tenant = await _db.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);
        if (tenant?.CompanyLimit is { } companyLimit)
        {
            var activeCompanies = await _db.Companies.AsNoTracking()
                .CountAsync(c => c.TenantId == tenantId && c.Status == CompanyStatus.Active, cancellationToken);
            if (activeCompanies >= companyLimit)
            {
                throw new ValidationException([new ValidationFailure(nameof(request.Name),
                    $"Planınızın izin verdiği en fazla aktif firma sayısına ({companyLimit}) ulaşıldı. Yeni firma eklemek için planınızı yükseltin veya yöneticiyle iletişime geçin.")]);
            }
        }

        var company = new Company(Guid.NewGuid(), tenantId, request.Name);
        company.Apply(request);

        var defaultBranch = Branch.CreateDefault(Guid.NewGuid(), tenantId, company.Id);

        _db.Companies.Add(company);
        _db.Branches.Add(defaultBranch);
        _db.EnqueueOutboxMessage(new CompanyCreatedIntegrationEvent(company.TenantId, company.Id, company.Name));
        _db.EnqueueOutboxMessage(new BranchCreatedIntegrationEvent(
            defaultBranch.TenantId,
            defaultBranch.CompanyId,
            defaultBranch.Id,
            defaultBranch.Code,
            defaultBranch.Name,
            defaultBranch.IsDefault,
            defaultBranch.IsActive,
            defaultBranch.Version,
            defaultBranch.UpdatedAt));
        await _db.SaveChangesAsync(cancellationToken);

        return CompanyDto.From(company);
    }
}
