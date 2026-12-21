using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.Tenants.Common;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Features.Tenants.Commands.SetTenantActive;

public class SetTenantActiveCommandHandler : ICommandHandler<SetTenantActiveCommand, bool>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ICurrentUserService _user;

    public SetTenantActiveCommandHandler(ITenantManagementDbContext db, ICurrentUserService user)
    {
        _db = db;
        _user = user;
    }

    public async Task<bool> Handle(SetTenantActiveCommand request, CancellationToken cancellationToken)
    {
        _user.RequireSuperAdmin();

        var tenant = await _db.GetTenantAsync(request.Id, cancellationToken);
        if (request.IsActive)
        {
            tenant.Activate();
            _db.TenantLicenseEvents.Add(TenantLicenseEvent.Create(
                tenant.Id, "Reactivated", "Kiracı yeniden etkinleştirildi.",
                oldValue: "Suspended", newValue: tenant.LicenseStatus.ToString(),
                note: null, performedByUserId: _user.UserId));
        }
        else
        {
            var prev = tenant.LicenseStatus.ToString();
            tenant.Deactivate(request.Reason);
            _db.TenantLicenseEvents.Add(TenantLicenseEvent.Create(
                tenant.Id, "Suspended", "Kiracı askıya alındı.",
                oldValue: prev, newValue: "Suspended",
                note: request.Reason, performedByUserId: _user.UserId));
        }

        await _db.SaveChangesAsync(cancellationToken);
        return tenant.IsActive;
    }
}
