using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.Tenants.Common;
using TenantManagement.Application.Features.Tenants.Dtos;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Features.Tenants.Commands.UpdateTenantQuotas;

public class UpdateTenantQuotasCommandHandler : ICommandHandler<UpdateTenantQuotasCommand, TenantQuotasDto>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ICurrentUserService _user;

    public UpdateTenantQuotasCommandHandler(ITenantManagementDbContext db, ICurrentUserService user)
    {
        _db = db;
        _user = user;
    }

    public async Task<TenantQuotasDto> Handle(UpdateTenantQuotasCommand request, CancellationToken cancellationToken)
    {
        _user.RequireSuperAdmin();

        var tenant = await _db.GetTenantAsync(request.Id, cancellationToken);
        tenant.SetQuotaOverrides(
            request.UserLimitOverride,
            request.CompanyLimitOverride,
            request.StorageQuotaMbOverride,
            request.MonthlyEInvoiceLimitOverride);

        _db.TenantLicenseEvents.Add(TenantLicenseEvent.Create(
            tenant.Id, "QuotasUpdated", "Kiracı kotaları güncellendi.",
            oldValue: null,
            newValue: $"Kullanıcı:{tenant.UserLimit?.ToString() ?? "∞"}, Firma:{tenant.CompanyLimit?.ToString() ?? "∞"}, MB:{tenant.StorageQuotaMb?.ToString() ?? "∞"}, e-Belge:{tenant.MonthlyEInvoiceLimit?.ToString() ?? "∞"}",
            note: null, performedByUserId: _user.UserId));

        await _db.SaveChangesAsync(cancellationToken);

        return new TenantQuotasDto(
            tenant.UserLimit,
            tenant.UserLimitOverride,
            tenant.CompanyLimit,
            tenant.CompanyLimitOverride,
            tenant.StorageQuotaMb,
            tenant.StorageQuotaMbOverride,
            tenant.MonthlyEInvoiceLimit,
            tenant.MonthlyEInvoiceLimitOverride,
            UsedStorageBytes: 0,
            CurrentMonthEInvoiceCount: 0);
    }
}
