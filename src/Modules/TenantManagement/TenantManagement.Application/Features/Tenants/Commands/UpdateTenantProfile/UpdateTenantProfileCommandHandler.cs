using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.Tenants.Common;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;

namespace TenantManagement.Application.Features.Tenants.Commands.UpdateTenantProfile;

public class UpdateTenantProfileCommandHandler : ICommandHandler<UpdateTenantProfileCommand, bool>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ICurrentUserService _user;

    public UpdateTenantProfileCommandHandler(ITenantManagementDbContext db, ICurrentUserService user)
    {
        _db = db;
        _user = user;
    }

    public async Task<bool> Handle(UpdateTenantProfileCommand request, CancellationToken cancellationToken)
    {
        _user.RequireSuperAdmin();

        var tenant = await _db.GetTenantAsync(request.Id, cancellationToken);
        var normalizedDomain = string.IsNullOrWhiteSpace(request.CustomDomain)
            ? null
            : request.CustomDomain.Trim().ToLowerInvariant();

        if (normalizedDomain is not null && normalizedDomain != tenant.CustomDomain)
        {
            var domainTaken = await _db.Tenants.AsNoTracking()
                .AnyAsync(t => t.Id != tenant.Id && t.CustomDomain == normalizedDomain, cancellationToken);
            if (domainTaken)
            {
                throw new ValidationException([new ValidationFailure(nameof(request.CustomDomain),
                    "Bu özel alan adı başka bir kiracı tarafından kullanılıyor.")]);
            }
        }

        tenant.UpdateProfile(request.Name, normalizedDomain);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
