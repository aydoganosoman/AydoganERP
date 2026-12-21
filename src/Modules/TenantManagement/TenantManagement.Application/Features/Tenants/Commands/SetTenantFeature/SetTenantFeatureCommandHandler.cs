using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.Tenants.Common;
using TenantManagement.Application.Features.Tenants.Dtos;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Features.Tenants.Commands.SetTenantFeature;

public class SetTenantFeatureCommandHandler : ICommandHandler<SetTenantFeatureCommand, TenantFeatureStateDto>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ICurrentUserService _user;

    public SetTenantFeatureCommandHandler(ITenantManagementDbContext db, ICurrentUserService user)
    {
        _db = db;
        _user = user;
    }

    public async Task<TenantFeatureStateDto> Handle(SetTenantFeatureCommand request, CancellationToken cancellationToken)
    {
        _user.RequireSuperAdmin();

        var tenant = await _db.GetTenantAsync(request.TenantId, cancellationToken);
        var def = FeatureCatalog.Find(request.FeatureKey)!;
        var existing = await _db.TenantFeatures
            .FirstOrDefaultAsync(f => f.TenantId == tenant.Id && f.FeatureKey == def.Key, cancellationToken);

        if (request.IsEnabled is null)
        {
            if (existing is not null)
            {
                _db.TenantFeatures.Remove(existing);
                await _db.SaveChangesAsync(cancellationToken);
            }

            var planDef = def.IsDefaultForPlan(tenant.Plan);
            return new TenantFeatureStateDto(def.Key, def.Name, def.Description, planDef, planDef, IsOverridden: false);
        }

        if (existing is null)
        {
            _db.TenantFeatures.Add(new TenantFeature(tenant.Id, def.Key, request.IsEnabled.Value, _user.UserId?.ToString()));
        }
        else
        {
            existing.SetEnabled(request.IsEnabled.Value, _user.UserId?.ToString());
        }

        _db.TenantLicenseEvents.Add(TenantLicenseEvent.Create(
            tenant.Id, "FeatureChanged", $"Modül güncellendi: {def.Name}.",
            oldValue: null, newValue: request.IsEnabled.Value ? "Açık" : "Kapalı",
            note: def.Key, performedByUserId: _user.UserId));

        await _db.SaveChangesAsync(cancellationToken);
        return new TenantFeatureStateDto(def.Key, def.Name, def.Description, request.IsEnabled.Value,
            def.IsDefaultForPlan(tenant.Plan), IsOverridden: true);
    }
}
