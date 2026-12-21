using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.Tenants.Common;
using TenantManagement.Contracts;

namespace TenantManagement.Application.Features.Tenants.Commands.GrantTenantAdmin;

public class GrantTenantAdminCommandHandler : ICommandHandler<GrantTenantAdminCommand, TenantAdminGrant>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ITenantAdminOnboarding _onboarding;
    private readonly ICurrentUserService _user;

    public GrantTenantAdminCommandHandler(ITenantManagementDbContext db, ITenantAdminOnboarding onboarding, ICurrentUserService user)
    {
        _db = db;
        _onboarding = onboarding;
        _user = user;
    }

    public async Task<TenantAdminGrant> Handle(GrantTenantAdminCommand request, CancellationToken cancellationToken)
    {
        _user.RequireSuperAdmin();
        await _db.GetTenantAsync(request.TenantId, cancellationToken);

        return await _onboarding.GrantAdminAsync(request.TenantId, request.Email, _user.UserId!.Value, cancellationToken);
    }
}
