using BuildingBlocks.Application.Common.Email;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.Tenants.Common;
using TenantManagement.Contracts;
using TenantManagement.Domain.Entities;
using TenantManagement.Domain.Enums;

namespace TenantManagement.Application.Features.Tenants.Commands.CreateTenant;

public class CreateTenantCommandHandler : ICommandHandler<CreateTenantCommand, OnboardedTenant?>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ITenantAdminOnboarding _onboarding;
    private readonly ICurrentUserService _user;
    private readonly ITenantWelcomeEmailBuilder _welcomeEmailBuilder;
    private readonly ISecretProtector _secretProtector;

    public CreateTenantCommandHandler(
        ITenantManagementDbContext db,
        ITenantAdminOnboarding onboarding,
        ICurrentUserService user,
        ITenantWelcomeEmailBuilder welcomeEmailBuilder,
        ISecretProtector secretProtector)
    {
        _db = db;
        _onboarding = onboarding;
        _user = user;
        _welcomeEmailBuilder = welcomeEmailBuilder;
        _secretProtector = secretProtector;
    }

    public async Task<OnboardedTenant?> Handle(CreateTenantCommand request, CancellationToken cancellationToken)
    {
        _user.RequireSuperAdmin();

        var newTenant = new NewTenant(request.Name.Trim(), request.Subdomain, NullIfBlank(request.CustomDomain), request.Plan,
            OwnerUserId: null);
        var created = await _onboarding.CreateTenantAsync(newTenant, request.AdminEmail, _user.UserId!.Value, cancellationToken);
        if (created is null) return null;

        var needsLicenseUpdate = request.LicenseStatus.HasValue || request.LicenseEndsAt.HasValue
            || request.TrialEndsAt.HasValue || request.GracePeriodDays.HasValue;

        if (needsLicenseUpdate || request.Billing is not null)
        {
            var tenant = await _db.GetTenantAsync(created.TenantId, cancellationToken);
            if (needsLicenseUpdate)
            {
                tenant.UpdateLicense(
                    request.LicenseStatus ?? tenant.LicenseStatus,
                    tenant.LicenseStartsAt ?? DateTime.UtcNow,
                    request.LicenseEndsAt,
                    request.TrialEndsAt,
                    request.GracePeriodDays ?? tenant.GracePeriodDays);
            }

            if (request.Billing is not null)
            {
                var profile = new TenantBillingProfile(tenant.Id);
                profile.Update(
                    request.Billing.CustomerType,
                    request.Billing.LegalTitle,
                    request.Billing.TaxNumber,
                    request.Billing.TaxOffice,
                    mersisNo: null,
                    tradeRegisterNo: null,
                    isEInvoiceTaxpayer: false,
                    eInvoiceAlias: null,
                    country: "Türkiye",
                    cityId: null,
                    districtId: null,
                    postalCode: null,
                    request.Billing.AddressLine,
                    contactName: null,
                    request.Billing.BillingEmail ?? request.AdminEmail,
                    request.Billing.Phone,
                    CurrencyCodes.Default,
                    BillingCycle.Monthly,
                    contractNo: null,
                    adminNotes: null);
                _db.TenantBillingProfiles.Add(profile);
            }
        }

        var welcomeEmail = _welcomeEmailBuilder.Build(
            newTenant.Name,
            newTenant.Subdomain,
            newTenant.CustomDomain,
            newTenant.Plan,
            created.Admin);

        _db.EnqueueOutboxMessage(new SendEmailRequestedEvent(
            welcomeEmail.To,
            welcomeEmail.Subject,
            _secretProtector.Protect(welcomeEmail.HtmlBody, SendEmailRequestedEvent.BodyProtectionPurpose),
            welcomeEmail.TextBody is null
                ? null
                : _secretProtector.Protect(welcomeEmail.TextBody, SendEmailRequestedEvent.BodyProtectionPurpose),
            welcomeEmail.Cc,
            welcomeEmail.Bcc,
            welcomeEmail.ReplyTo,
            IsBodyProtected: true));

        await _db.SaveChangesAsync(cancellationToken);

        return created;
    }

    private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
