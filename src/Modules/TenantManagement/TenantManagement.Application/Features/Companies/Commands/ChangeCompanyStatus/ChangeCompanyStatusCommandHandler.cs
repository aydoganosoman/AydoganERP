using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using FluentValidation.Results;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.Companies.Common;
using TenantManagement.Domain.Entities;
using TenantManagement.Domain.Enums;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;

namespace TenantManagement.Application.Features.Companies.Commands.ChangeCompanyStatus;

public class ChangeCompanyStatusCommandHandler : ICommandHandler<ChangeCompanyStatusCommand, bool>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ITenantContext _context;
    private readonly ICurrentUserService _user;

    public ChangeCompanyStatusCommandHandler(ITenantManagementDbContext db, ITenantContext context, ICurrentUserService user)
    {
        _db = db;
        _context = context;
        _user = user;
    }

    public async Task<bool> Handle(ChangeCompanyStatusCommand request, CancellationToken cancellationToken)
    {
        var company = await _db.GetOwnedAsync(_context, request.Id, cancellationToken);
        _user.RequireAuthorityOver(_context, company.Id, "company.update");

        if (request.Status == CompanyStatus.Active)
        {
            company.Activate();
        }
        else if (company.CanBeSuspended)
        {
            company.Suspend();
        }
        else
        {
            throw new ValidationException([new ValidationFailure(nameof(request.Status), "Varsayılan firma askıya alınamaz.")]);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
