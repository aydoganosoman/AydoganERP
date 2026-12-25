using BuildingBlocks.Domain.Common;
using TenantManagement.Domain.Entities;
using Xunit;
using TenantManagement.Domain.Enums;

namespace AydoganERP.Tests;

public class TenantLicenseDomainTests
{
    [Fact]
    public void ActiveTenant_WithoutEndDate_IsPerpetualAndAccessible()
    {
        var tenant = new Tenant(Guid.NewGuid(), "Acme", "acme", null, TenantPlans.Basic);
        var now = DateTime.UtcNow;

        Assert.Equal(LicenseStatus.Active, tenant.GetEffectiveLicenseStatus(now));
        Assert.True(tenant.IsAccessible(now));
        Assert.Null(tenant.RemainingDays(now));
    }

    [Fact]
    public void ActiveTenant_PastEndDate_EntersGracePeriod_ThenExpires()
    {
        var tenant = new Tenant(Guid.NewGuid(), "Acme", "acme", null, TenantPlans.Standard);
        var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var end = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc);
        tenant.UpdateLicense(LicenseStatus.Active, start, end, trialEndsAt: null, gracePeriodDays: 7);

        // Inside license period
        var beforeEnd = new DateTime(2026, 1, 25, 0, 0, 0, DateTimeKind.Utc);
        Assert.Equal(LicenseStatus.Active, tenant.GetEffectiveLicenseStatus(beforeEnd));
        Assert.True(tenant.IsAccessible(beforeEnd));
        Assert.Equal(7, tenant.RemainingDays(beforeEnd));

        // Inside 7-day grace period
        var inGrace = new DateTime(2026, 2, 5, 0, 0, 0, DateTimeKind.Utc);
        Assert.Equal(LicenseStatus.GracePeriod, tenant.GetEffectiveLicenseStatus(inGrace));
        Assert.True(tenant.IsAccessible(inGrace));
        Assert.Equal(3, tenant.RemainingDays(inGrace));

        // Past grace period -> Expired
        var afterGrace = new DateTime(2026, 2, 9, 0, 0, 0, DateTimeKind.Utc);
        Assert.Equal(LicenseStatus.Expired, tenant.GetEffectiveLicenseStatus(afterGrace));
        Assert.False(tenant.IsAccessible(afterGrace));
    }

    [Fact]
    public void TrialTenant_ExpiresAfterTrialAndGracePeriod()
    {
        var tenant = new Tenant(Guid.NewGuid(), "Beta", "beta", null, TenantPlans.Basic);
        var trialEnd = new DateTime(2026, 3, 15, 0, 0, 0, DateTimeKind.Utc);
        tenant.UpdateLicense(LicenseStatus.Trial, null, null, trialEndsAt: trialEnd, gracePeriodDays: 0);

        Assert.Equal(LicenseStatus.Trial, tenant.GetEffectiveLicenseStatus(new DateTime(2026, 3, 10, 0, 0, 0, DateTimeKind.Utc)));
        Assert.Equal(LicenseStatus.Expired, tenant.GetEffectiveLicenseStatus(new DateTime(2026, 3, 16, 0, 0, 0, DateTimeKind.Utc)));
        Assert.False(tenant.IsAccessible(new DateTime(2026, 3, 16, 0, 0, 0, DateTimeKind.Utc)));
    }

    [Fact]
    public void SuspendWithReason_AndReactivate_PreservesStateCorrectly()
    {
        var tenant = new Tenant(Guid.NewGuid(), "Gamma", "gamma", null, TenantPlans.Enterprise);
        tenant.Deactivate("Ödeme gecikmesi");

        Assert.False(tenant.IsActive);
        Assert.Equal(LicenseStatus.Suspended, tenant.GetEffectiveLicenseStatus(DateTime.UtcNow));
        Assert.Equal("Ödeme gecikmesi", tenant.SuspensionReason);
        Assert.False(tenant.IsAccessible(DateTime.UtcNow));

        tenant.Activate();

        Assert.True(tenant.IsActive);
        Assert.Null(tenant.SuspensionReason);
        Assert.Equal(LicenseStatus.Active, tenant.GetEffectiveLicenseStatus(DateTime.UtcNow));
        Assert.True(tenant.IsAccessible(DateTime.UtcNow));
    }

    [Fact]
    public void BillingProfile_IsComplete_EnforcesTaxOfficeForCorporateOnly()
    {
        var profile = new TenantBillingProfile(Guid.NewGuid());
        Assert.False(profile.IsComplete);

        // Corporate without TaxOffice -> incomplete
        profile.Update(CompanyType.Corporate, "Acme A.Ş.", "1234567890", null, null, null,
            false, null, "Türkiye", null, null, null, "Maslak No:1", "Ali", "muhasebe@acme.com", null,
            CurrencyCodes.Default, BillingCycle.Monthly, null, null);
        Assert.False(profile.IsComplete);

        // Corporate with TaxOffice -> complete
        profile.Update(CompanyType.Corporate, "Acme A.Ş.", "1234567890", "Maslak VD", null, null,
            true, "urn:mail:defaultpk@acme.com", "Türkiye", null, null, null, "Maslak No:1", "Ali", "muhasebe@acme.com", null,
            CurrencyCodes.Default, BillingCycle.Yearly, "SZ-2026-01", null);
        Assert.True(profile.IsComplete);

        // Individual without TaxOffice -> complete
        profile.Update(CompanyType.Individual, "Ahmet Yılmaz", "12345678901", null, null, null,
            false, "urn:should-be-cleared", "Türkiye", null, null, null, "Kadıköy No:2", null, "ahmet@ornek.com", null,
            CurrencyCodes.Default, BillingCycle.Monthly, null, null);
        Assert.True(profile.IsComplete);
        Assert.Null(profile.EInvoiceAlias);
    }

    [Fact]
    public void BillingProfile_CopyFromCompany_PopulatesFields()
    {
        var tenantId = Guid.NewGuid();
        var company = new Company(Guid.NewGuid(), tenantId, "Yıldız Makina Ltd. Şti.", isDefault: true);
        company.UpdateDetails(CompanyType.Corporate, "Yıldız", "TR-1", null, "012345678900001", null, null,
            CurrencyCodes.Default, 100000, null, "9876543210", "Kadıköy VD", "info@yildiz.com", "02165550000", null, null,
            null, null, "Moda Cad. No:10");

        var profile = new TenantBillingProfile(tenantId);
        profile.CopyFromCompany(company);

        Assert.Equal("Yıldız Makina Ltd. Şti.", profile.LegalTitle);
        Assert.Equal("9876543210", profile.TaxNumber);
        Assert.Equal("Kadıköy VD", profile.TaxOffice);
        Assert.Equal("info@yildiz.com", profile.BillingEmail);
        Assert.Equal("Moda Cad. No:10", profile.AddressLine);
        Assert.True(profile.IsComplete);
    }

    [Fact]
    public void MultiQuotas_FollowPlanDefaults_AndRespectOverridesAndUnlimitedZero()
    {
        var tenant = new Tenant(Guid.NewGuid(), "Delta", "delta", null, TenantPlans.Basic);

        // Basic plan defaults
        Assert.Equal(5, tenant.UserLimit);
        Assert.Equal(1, tenant.CompanyLimit);
        Assert.Equal(1024, tenant.StorageQuotaMb);
        Assert.Equal(100, tenant.MonthlyEInvoiceLimit);

        // Switch to Standard -> defaults update automatically
        tenant.UpdatePlan(TenantPlans.Standard);
        Assert.Equal(25, tenant.UserLimit);
        Assert.Equal(3, tenant.CompanyLimit);
        Assert.Equal(10240, tenant.StorageQuotaMb);
        Assert.Equal(1000, tenant.MonthlyEInvoiceLimit);

        // Apply custom overrides (0 = unlimited, null = follow plan)
        tenant.SetQuotaOverrides(userLimit: 40, companyLimit: 0, storageQuotaMb: 20480, monthlyEInvoiceLimit: null);
        Assert.Equal(40, tenant.UserLimit);
        Assert.Null(tenant.CompanyLimit);
        Assert.Equal(20480, tenant.StorageQuotaMb);
        Assert.Equal(1000, tenant.MonthlyEInvoiceLimit);

        // Negative values rejected
        Assert.Throws<ArgumentOutOfRangeException>(() => tenant.SetQuotaOverrides(-1, null, null, null));
    }

    [Fact]
    public void FeatureCatalog_PlanDefaults_AndTenantFeatureOverride()
    {
        var serial = FeatureCatalog.Find(FeatureKeys.InventorySerialTracking)!;
        Assert.False(serial.IsDefaultForPlan(TenantPlans.Basic));
        Assert.True(serial.IsDefaultForPlan(TenantPlans.Standard));
        Assert.True(serial.IsDefaultForPlan(TenantPlans.Enterprise));

        var einvoice = FeatureCatalog.Find(FeatureKeys.EInvoice)!;
        Assert.True(einvoice.IsDefaultForPlan(TenantPlans.Basic));

        var ov = new TenantFeature(Guid.NewGuid(), "MODULE.EINVOICE", false, "admin-1");
        Assert.Equal(FeatureKeys.EInvoice, ov.FeatureKey);
        Assert.False(ov.IsEnabled);

        ov.SetEnabled(true, "admin-2");
        Assert.True(ov.IsEnabled);
        Assert.Equal("admin-2", ov.UpdatedBy);
    }

    [Fact]
    public void BillingRecord_CalculatesVatTotal_AndUpdatesPaymentStatus()
    {
        var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var end = new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        var record = new TenantBillingRecord(
            Guid.NewGuid(), start, end, amount: 10000m, vatRate: 20m, CurrencyCodes.Default,
            BillingPaymentStatus.Pending, BillingPaymentMethod.BankTransfer, paidAt: null,
            invoiceNumber: "AYD2026000001", ettn: null, notes: "Yıllık yenileme", createdByUserId: Guid.NewGuid());

        Assert.Equal(12000m, record.TotalAmount);
        Assert.Null(record.PaidAt);

        record.UpdatePayment(BillingPaymentStatus.Paid, null, "AYD2026000001", "ettn-1", "Havale alındı");
        Assert.Equal(BillingPaymentStatus.Paid, record.PaymentStatus);
        Assert.NotNull(record.PaidAt);
        Assert.Equal("ettn-1", record.Ettn);

        // End before start throws
        Assert.Throws<ArgumentException>(() => new TenantBillingRecord(
            Guid.NewGuid(), end, start, 100m, 20m, CurrencyCodes.Default,
            BillingPaymentStatus.Pending, BillingPaymentMethod.BankTransfer, null, null, null, null, null));
    }
}
