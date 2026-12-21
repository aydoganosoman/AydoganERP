using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.Tenants.Common;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Features.Tenants.Commands.UpdateTenantLicense;

public class UpdateTenantLicenseCommandHandler : ICommandHandler<UpdateTenantLicenseCommand, string>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ICurrentUserService _user;

    public UpdateTenantLicenseCommandHandler(ITenantManagementDbContext db, ICurrentUserService user)
    {
        _db = db;
        _user = user;
    }

    public async Task<string> Handle(UpdateTenantLicenseCommand request, CancellationToken cancellationToken)
    {
        _user.RequireSuperAdmin();

        var tenant = await _db.GetTenantAsync(request.Id, cancellationToken);
        var oldSummary = $"{tenant.LicenseStatus} / {(tenant.LicenseEndsAt?.ToString("dd.MM.yyyy") ?? "Süresiz")}";
        tenant.UpdateLicense(request.LicenseStatus, request.LicenseStartsAt, request.LicenseEndsAt, request.TrialEndsAt, request.GracePeriodDays);
        var newEffective = tenant.GetEffectiveLicenseStatus(DateTime.UtcNow).ToString();
        var newSummary = $"{newEffective} / {(tenant.LicenseEndsAt?.ToString("dd.MM.yyyy") ?? "Süresiz")}";

        _db.TenantLicenseEvents.Add(TenantLicenseEvent.Create(
            tenant.Id,
            "LicenseUpdated",
            "Lisans durumu / süresi güncellendi.",
            oldValue: oldSummary,
            newValue: newSummary,
            note: null,
            performedByUserId: _user.UserId));

        await _db.SaveChangesAsync(cancellationToken);
        return newEffective;
    }
}
