using System;
using System.Collections.Generic;
using System.Linq;

namespace TenantManagement.Domain.Entities;

/// <summary>Default quotas bundled with a plan; null means unlimited.</summary>
public record PlanDefinition(
    string Key,
    int? UserLimit,
    int? CompanyLimit,
    int? StorageQuotaMb,
    int? MonthlyEInvoiceLimit);

/// <summary>The plans a tenant can be on.</summary>
public static class TenantPlans
{
    public const string Basic = "Basic";
    public const string Standard = "Standard";
    public const string Enterprise = "Enterprise";

    public static readonly IReadOnlyList<string> All = [Basic, Standard, Enterprise];

    public static readonly IReadOnlyList<PlanDefinition> Catalog =
    [
        new PlanDefinition(Basic, UserLimit: 5, CompanyLimit: 1, StorageQuotaMb: 1024, MonthlyEInvoiceLimit: 100),
        new PlanDefinition(Standard, UserLimit: 25, CompanyLimit: 3, StorageQuotaMb: 10240, MonthlyEInvoiceLimit: 1000),
        new PlanDefinition(Enterprise, UserLimit: null, CompanyLimit: null, StorageQuotaMb: null, MonthlyEInvoiceLimit: null)
    ];

    public static PlanDefinition Get(string plan) =>
        Catalog.FirstOrDefault(p => p.Key == plan) ?? Catalog[^1];

    /// <summary>How many users a plan allows; null means no limit.</summary>
    public static int? UserLimit(string plan) => Get(plan).UserLimit;

    /// <summary>How many active companies a plan allows; null means no limit.</summary>
    public static int? CompanyLimit(string plan) => Get(plan).CompanyLimit;

    /// <summary>Storage quota in MB; null means no limit.</summary>
    public static int? StorageQuotaMb(string plan) => Get(plan).StorageQuotaMb;

    /// <summary>Monthly outgoing e-document limit; null means no limit.</summary>
    public static int? MonthlyEInvoiceLimit(string plan) => Get(plan).MonthlyEInvoiceLimit;
}

public enum LicenseStatus
{
    Trial = 0,
    Active = 1,
    GracePeriod = 2,
    Expired = 3,
    Suspended = 4
}

public class Tenant
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = null!;
    public string Subdomain { get; private set; } = null!;
    public string? CustomDomain { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public string Plan { get; private set; } = null!; // e.g. "Basic", "Standard", "Enterprise"

    /// <summary>Set by hand to replace the plan's user limit: null follows the plan, 0 means no limit.</summary>
    public int? UserLimitOverride { get; private set; }

    /// <summary>Set by hand to replace the plan's company limit: null follows the plan, 0 means no limit.</summary>
    public int? CompanyLimitOverride { get; private set; }

    /// <summary>Set by hand to replace the plan's storage quota (MB): null follows the plan, 0 means no limit.</summary>
    public int? StorageQuotaMbOverride { get; private set; }

    /// <summary>Set by hand to replace the plan's monthly e-document limit: null follows the plan, 0 means no limit.</summary>
    public int? MonthlyEInvoiceLimitOverride { get; private set; }

    public LicenseStatus LicenseStatus { get; private set; } = LicenseStatus.Active;
    public DateTime? LicenseStartsAt { get; private set; }
    public DateTime? LicenseEndsAt { get; private set; }
    public DateTime? TrialEndsAt { get; private set; }
    public int GracePeriodDays { get; private set; } = 7;
    public string? SuspensionReason { get; private set; }

    public TenantBillingProfile? BillingProfile { get; private set; }

    /// <summary>The number of users this tenant may have; null means no limit.</summary>
    public int? UserLimit => ResolveLimit(UserLimitOverride, TenantPlans.UserLimit(Plan));

    /// <summary>The number of active companies this tenant may have; null means no limit.</summary>
    public int? CompanyLimit => ResolveLimit(CompanyLimitOverride, TenantPlans.CompanyLimit(Plan));

    /// <summary>The storage quota in MB for this tenant; null means no limit.</summary>
    public int? StorageQuotaMb => ResolveLimit(StorageQuotaMbOverride, TenantPlans.StorageQuotaMb(Plan));

    /// <summary>The monthly outgoing e-document limit for this tenant; null means no limit.</summary>
    public int? MonthlyEInvoiceLimit => ResolveLimit(MonthlyEInvoiceLimitOverride, TenantPlans.MonthlyEInvoiceLimit(Plan));

    public void SetUserLimitOverride(int? limit)
    {
        if (limit < 0) throw new ArgumentOutOfRangeException(nameof(limit), "User limit cannot be negative.");
        UserLimitOverride = limit;
    }

    public void SetQuotaOverrides(int? userLimit, int? companyLimit, int? storageQuotaMb, int? monthlyEInvoiceLimit)
    {
        if (userLimit < 0) throw new ArgumentOutOfRangeException(nameof(userLimit), "User limit cannot be negative.");
        if (companyLimit < 0) throw new ArgumentOutOfRangeException(nameof(companyLimit), "Company limit cannot be negative.");
        if (storageQuotaMb < 0) throw new ArgumentOutOfRangeException(nameof(storageQuotaMb), "Storage quota cannot be negative.");
        if (monthlyEInvoiceLimit < 0) throw new ArgumentOutOfRangeException(nameof(monthlyEInvoiceLimit), "Monthly e-invoice limit cannot be negative.");

        UserLimitOverride = userLimit;
        CompanyLimitOverride = companyLimit;
        StorageQuotaMbOverride = storageQuotaMb;
        MonthlyEInvoiceLimitOverride = monthlyEInvoiceLimit;
    }

    private static int? ResolveLimit(int? overrideValue, int? planDefault) => overrideValue switch
    {
        null => planDefault,
        0 => null,
        var limit => limit
    };

    // EF Core Constructor
    private Tenant() { }

    public Tenant(Guid id, string name, string subdomain, string? customDomain, string plan)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Tenant name cannot be empty.", nameof(name));
        if (string.IsNullOrWhiteSpace(subdomain)) throw new ArgumentException("Subdomain cannot be empty.", nameof(subdomain));

        Id = id;
        Name = name.Trim();
        Subdomain = subdomain.ToLowerInvariant();
        CustomDomain = string.IsNullOrWhiteSpace(customDomain) ? null : customDomain.Trim().ToLowerInvariant();
        IsActive = true;
        LicenseStatus = LicenseStatus.Active;
        LicenseStartsAt = DateTime.UtcNow;
        GracePeriodDays = 7;
        CreatedAt = DateTime.UtcNow;
        Plan = plan;
    }

    public void UpdateProfile(string name, string? customDomain)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Tenant name cannot be empty.", nameof(name));
        Name = name.Trim();
        CustomDomain = string.IsNullOrWhiteSpace(customDomain) ? null : customDomain.Trim().ToLowerInvariant();
    }

    public void UpdateLicense(
        LicenseStatus status,
        DateTime? licenseStartsAt,
        DateTime? licenseEndsAt,
        DateTime? trialEndsAt,
        int gracePeriodDays)
    {
        if (gracePeriodDays < 0 || gracePeriodDays > 90)
            throw new ArgumentOutOfRangeException(nameof(gracePeriodDays), "Grace period must be between 0 and 90 days.");

        LicenseStatus = status;
        LicenseStartsAt = ToUtc(licenseStartsAt);
        LicenseEndsAt = ToUtc(licenseEndsAt);
        TrialEndsAt = ToUtc(trialEndsAt);
        GracePeriodDays = gracePeriodDays;

        if (status == LicenseStatus.Suspended)
        {
            IsActive = false;
        }
        else
        {
            IsActive = true;
            SuspensionReason = null;
        }
    }

    public void Activate()
    {
        IsActive = true;
        SuspensionReason = null;
        if (LicenseStatus == LicenseStatus.Suspended)
        {
            LicenseStatus = TrialEndsAt.HasValue && !LicenseEndsAt.HasValue
                ? LicenseStatus.Trial
                : LicenseStatus.Active;
        }
    }

    public void Deactivate(string? reason = null)
    {
        IsActive = false;
        LicenseStatus = LicenseStatus.Suspended;
        SuspensionReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
    }

    public void UpdatePlan(string newPlan)
    {
        if (string.IsNullOrWhiteSpace(newPlan)) throw new ArgumentException("Plan cannot be empty.", nameof(newPlan));
        Plan = newPlan;
    }

    /// <summary>Computes the live license status taking expiration and grace period into account.</summary>
    public LicenseStatus GetEffectiveLicenseStatus(DateTime utcNow)
    {
        if (!IsActive || LicenseStatus == LicenseStatus.Suspended)
            return LicenseStatus.Suspended;

        if (LicenseStatus == LicenseStatus.Expired)
            return LicenseStatus.Expired;

        var deadline = LicenseStatus == LicenseStatus.Trial ? TrialEndsAt : LicenseEndsAt;
        if (deadline.HasValue && utcNow > deadline.Value)
        {
            var graceEnd = deadline.Value.AddDays(Math.Max(0, GracePeriodDays));
            return utcNow <= graceEnd ? LicenseStatus.GracePeriod : LicenseStatus.Expired;
        }

        return LicenseStatus;
    }

    public bool IsAccessible(DateTime utcNow)
    {
        var effective = GetEffectiveLicenseStatus(utcNow);
        return effective is LicenseStatus.Trial or LicenseStatus.Active or LicenseStatus.GracePeriod;
    }

    /// <summary>Days remaining until trial/license end (or grace period end when in grace period). Null when perpetual.</summary>
    public int? RemainingDays(DateTime utcNow)
    {
        var effective = GetEffectiveLicenseStatus(utcNow);
        var deadline = effective switch
        {
            LicenseStatus.Trial => TrialEndsAt,
            LicenseStatus.Active => LicenseEndsAt,
            LicenseStatus.GracePeriod => (LicenseStatus == LicenseStatus.Trial ? TrialEndsAt : LicenseEndsAt)?.AddDays(Math.Max(0, GracePeriodDays)),
            _ => LicenseStatus == LicenseStatus.Trial ? TrialEndsAt : LicenseEndsAt
        };

        if (!deadline.HasValue) return null;
        return (int)Math.Ceiling((deadline.Value - utcNow).TotalDays);
    }

    private static DateTime? ToUtc(DateTime? dt) =>
        dt.HasValue ? DateTime.SpecifyKind(dt.Value.ToUniversalTime(), DateTimeKind.Utc) : null;
}
