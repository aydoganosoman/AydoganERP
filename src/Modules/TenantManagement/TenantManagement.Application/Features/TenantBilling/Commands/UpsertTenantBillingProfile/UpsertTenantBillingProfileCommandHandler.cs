using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.TenantBilling.Dtos;
using TenantManagement.Application.Features.Tenants.Common;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Features.TenantBilling.Commands.UpsertTenantBillingProfile;

public class UpsertTenantBillingProfileCommandHandler : ICommandHandler<UpsertTenantBillingProfileCommand, TenantBillingProfileDto>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ICurrentUserService _user;

    public UpsertTenantBillingProfileCommandHandler(ITenantManagementDbContext db, ICurrentUserService user)
    {
        _db = db;
        _user = user;
    }

    public async Task<TenantBillingProfileDto> Handle(UpsertTenantBillingProfileCommand request, CancellationToken cancellationToken)
    {
        _user.RequireSuperAdmin();

        var tenant = await _db.GetTenantAsync(request.TenantId, cancellationToken);
        var profile = tenant.BillingProfile;
        if (profile is null)
        {
            profile = new TenantBillingProfile(tenant.Id);
            _db.TenantBillingProfiles.Add(profile);
        }

        profile.Update(
            request.CustomerType, request.LegalTitle, request.TaxNumber, request.TaxOffice, request.MersisNo,
            request.TradeRegisterNo, request.IsEInvoiceTaxpayer, request.EInvoiceAlias, request.Country,
            request.CityId, request.DistrictId, request.PostalCode, request.AddressLine, request.ContactName,
            request.BillingEmail, request.Phone, request.BillingCurrency, request.BillingCycle,
            request.ContractNo, request.AdminNotes);

        _db.TenantLicenseEvents.Add(TenantLicenseEvent.Create(
            tenant.Id,
            "BillingUpdated",
            "Müşteri fatura bilgileri güncellendi.",
            oldValue: null,
            newValue: $"{profile.LegalTitle} ({profile.TaxNumber ?? "-"})",
            note: null,
            performedByUserId: _user.UserId));

        await _db.SaveChangesAsync(cancellationToken);
        return TenantBillingProfileDto.From(profile);
    }
}
