using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.Tenants.Common;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Features.Tenants.Commands.ResetTenantFeatures;

public class ResetTenantFeaturesCommandHandler : ICommandHandler<ResetTenantFeaturesCommand, bool>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ICurrentUserService _user;

    public ResetTenantFeaturesCommandHandler(ITenantManagementDbContext db, ICurrentUserService user)
    {
        _db = db;
        _user = user;
    }

    public async Task<bool> Handle(ResetTenantFeaturesCommand request, CancellationToken cancellationToken)
    {
        _user.RequireSuperAdmin();
        await _db.GetTenantAsync(request.TenantId, cancellationToken);

        var rows = await _db.TenantFeatures.Where(f => f.TenantId == request.TenantId).ToListAsync(cancellationToken);
        if (rows.Count > 0)
        {
            _db.TenantFeatures.RemoveRange(rows);
            _db.TenantLicenseEvents.Add(TenantLicenseEvent.Create(
                request.TenantId, "FeaturesReset", "Tüm modül ayarları plan varsayılanına sıfırlandı.",
                oldValue: $"{rows.Count} özel ayar", newValue: "Plan varsayılanı",
                note: null, performedByUserId: _user.UserId));
            await _db.SaveChangesAsync(cancellationToken);
        }

        return true;
    }
}
