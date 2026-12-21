using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.Tenants.Common;

namespace TenantManagement.Application.Features.Tenants.Commands.ChangeTenantUserLimit;

public class ChangeTenantUserLimitCommandHandler : ICommandHandler<ChangeTenantUserLimitCommand, int?>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ICurrentUserService _user;

    public ChangeTenantUserLimitCommandHandler(ITenantManagementDbContext db, ICurrentUserService user)
    {
        _db = db;
        _user = user;
    }

    public async Task<int?> Handle(ChangeTenantUserLimitCommand request, CancellationToken cancellationToken)
    {
        _user.RequireSuperAdmin();

        var tenant = await _db.GetTenantAsync(request.Id, cancellationToken);
        tenant.SetUserLimitOverride(request.Limit);
        await _db.SaveChangesAsync(cancellationToken);
        return tenant.UserLimit;
    }
}
