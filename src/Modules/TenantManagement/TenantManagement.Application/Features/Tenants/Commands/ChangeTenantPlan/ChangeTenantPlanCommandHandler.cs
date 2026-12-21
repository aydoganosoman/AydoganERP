using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.Tenants.Common;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Features.Tenants.Commands.ChangeTenantPlan;

public class ChangeTenantPlanCommandHandler : ICommandHandler<ChangeTenantPlanCommand, string>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ICurrentUserService _user;

    public ChangeTenantPlanCommandHandler(ITenantManagementDbContext db, ICurrentUserService user)
    {
        _db = db;
        _user = user;
    }

    public async Task<string> Handle(ChangeTenantPlanCommand request, CancellationToken cancellationToken)
    {
        _user.RequireSuperAdmin();

        var tenant = await _db.GetTenantAsync(request.Id, cancellationToken);
        var oldPlan = tenant.Plan;
        tenant.UpdatePlan(request.Plan);
        _db.TenantLicenseEvents.Add(TenantLicenseEvent.Create(
            tenant.Id, "PlanChanged", $"Plan {oldPlan} → {tenant.Plan} olarak değiştirildi.",
            oldValue: oldPlan, newValue: tenant.Plan,
            note: null, performedByUserId: _user.UserId));
        await _db.SaveChangesAsync(cancellationToken);
        return tenant.Plan;
    }
}
