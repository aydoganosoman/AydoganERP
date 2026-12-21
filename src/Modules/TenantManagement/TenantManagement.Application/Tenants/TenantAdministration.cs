using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Common.Storage;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Abstractions;
using TenantManagement.Contracts;
using TenantManagement.Domain.Entities;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;

namespace TenantManagement.Application.Tenants;

// Tenant administration is for the global SuperAdmin only. The endpoints require it; the handlers check it
// again so that no other caller of ISender can reach every tenant's data.

public record TenantBillingProfileDto(
    CompanyType CustomerType,
    string LegalTitle,
    string? TaxNumber,
    string? TaxOffice,
    string? MersisNo,
    string? TradeRegisterNo,
    bool IsEInvoiceTaxpayer,
    string? EInvoiceAlias,
    string Country,
    Guid? CityId,
    Guid? DistrictId,
    string? PostalCode,
    string? AddressLine,
    string? ContactName,
    string? BillingEmail,
    string? Phone,
    CurrencyCode BillingCurrency,
    BillingCycle BillingCycle,
    string? ContractNo,
    string? AdminNotes,
    DateTime UpdatedAt,
    bool IsComplete)
{
    public static TenantBillingProfileDto From(TenantBillingProfile b) => new(
        b.CustomerType, b.LegalTitle, b.TaxNumber, b.TaxOffice, b.MersisNo, b.TradeRegisterNo,
        b.IsEInvoiceTaxpayer, b.EInvoiceAlias, b.Country, b.CityId, b.DistrictId, b.PostalCode, b.AddressLine,
        b.ContactName, b.BillingEmail, b.Phone, b.BillingCurrency, b.BillingCycle, b.ContractNo, b.AdminNotes,
        b.UpdatedAt, b.IsComplete);
}

public record TenantFeatureStateDto(
    string Key,
    string Name,
    string Description,
    bool IsEnabled,
    bool PlanDefault,
    bool IsOverridden);

public record TenantQuotasDto(
    int? UserLimit,
    int? UserLimitOverride,
    int? CompanyLimit,
    int? CompanyLimitOverride,
    int? StorageQuotaMb,
    int? StorageQuotaMbOverride,
    int? MonthlyEInvoiceLimit,
    int? MonthlyEInvoiceLimitOverride,
    long UsedStorageBytes,
    int CurrentMonthEInvoiceCount);

public record TenantSummaryDto(
    Guid Id,
    string Name,
    string Subdomain,
    string? CustomDomain,
    string Plan,
    bool IsActive,
    string LicenseStatus,
    DateTime? LicenseEndsAt,
    DateTime? TrialEndsAt,
    int? RemainingDays,
    DateTime CreatedAt,
    int UserCount,
    int CompanyCount,
    int? UserLimit,
    int? CompanyLimit,
    string? BillingLegalTitle,
    string? BillingTaxNumber,
    bool BillingProfileComplete);

public record TenantKpiSummaryDto(
    int TotalCount,
    int ActiveCount,
    int TrialCount,
    int GracePeriodCount,
    int ExpiringSoonCount,
    int ExpiredCount,
    int SuspendedCount,
    int MissingBillingInfoCount);

public record TenantCompanyDto(Guid Id, string Name, bool IsDefault, CompanyStatus Status, string? TaxNumber);

public record TenantDetailDto(
    Guid Id,
    string Name,
    string Subdomain,
    string? CustomDomain,
    string Plan,
    bool IsActive,
    LicenseStatus LicenseStatus,
    string EffectiveLicenseStatus,
    DateTime? LicenseStartsAt,
    DateTime? LicenseEndsAt,
    DateTime? TrialEndsAt,
    int GracePeriodDays,
    int? RemainingDays,
    string? SuspensionReason,
    DateTime CreatedAt,
    int? UserLimit,
    int? UserLimitOverride,
    TenantQuotasDto Quotas,
    IReadOnlyList<TenantFeatureStateDto> Features,
    TenantBillingProfileDto? BillingProfile,
    IReadOnlyList<TenantCompanyDto> Companies,
    IReadOnlyList<TenantMember> Users,
    IReadOnlyList<PendingInvitation> PendingInvitations);

internal static class SuperAdminAccess
{
    public static void RequireSuperAdmin(this ICurrentUserService user)
    {
        if (!user.IsSuperAdmin)
        {
            throw new ForbiddenAccessException();
        }
    }

    public static async Task<Tenant> GetTenantAsync(this ITenantManagementDbContext db, Guid id, CancellationToken cancellationToken) =>
        await db.Tenants.Include(t => t.BillingProfile).FirstOrDefaultAsync(t => t.Id == id, cancellationToken)
        ?? throw new NotFoundException(nameof(Tenant), id);
}

public record GetTenantsSummaryQuery : IRequest<TenantKpiSummaryDto>;

public class GetTenantsSummaryHandler : IRequestHandler<GetTenantsSummaryQuery, TenantKpiSummaryDto>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ICurrentUserService _user;

    public GetTenantsSummaryHandler(ITenantManagementDbContext db, ICurrentUserService user)
    {
        _db = db;
        _user = user;
    }

    public async Task<TenantKpiSummaryDto> Handle(GetTenantsSummaryQuery request, CancellationToken cancellationToken)
    {
        _user.RequireSuperAdmin();

        var tenants = await _db.Tenants.AsNoTracking()
            .Include(t => t.BillingProfile)
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;
        int active = 0, trial = 0, grace = 0, expiringSoon = 0, expired = 0, suspended = 0, missingBilling = 0;

        foreach (var t in tenants)
        {
            var effective = t.GetEffectiveLicenseStatus(now);
            switch (effective)
            {
                case LicenseStatus.Active: active++; break;
                case LicenseStatus.Trial: trial++; break;
                case LicenseStatus.GracePeriod: grace++; break;
                case LicenseStatus.Expired: expired++; break;
                case LicenseStatus.Suspended: suspended++; break;
            }

            if (effective is LicenseStatus.Active or LicenseStatus.Trial or LicenseStatus.GracePeriod)
            {
                var remaining = t.RemainingDays(now);
                if (remaining.HasValue && remaining.Value <= 30)
                {
                    expiringSoon++;
                }
            }

            if (t.BillingProfile is null || !t.BillingProfile.IsComplete)
            {
                missingBilling++;
            }
        }

        return new TenantKpiSummaryDto(tenants.Count, active, trial, grace, expiringSoon, expired, suspended, missingBilling);
    }
}

public record ListTenantsQuery(
    string? Search = null,
    bool? IsActive = null,
    string? Plan = null,
    string? LicenseStatus = null,
    int? ExpiringWithinDays = null,
    bool? MissingBillingInfo = null,
    string? SortBy = null,
    bool SortDesc = true,
    int Page = 1,
    int PageSize = 20)
    : IRequest<PagedResult<TenantSummaryDto>>;

public class ListTenantsValidator : AbstractValidator<ListTenantsQuery>
{
    public ListTenantsValidator()
    {
        RuleFor(q => q.Page).GreaterThanOrEqualTo(1);
        RuleFor(q => q.PageSize).InclusiveBetween(1, 100);
        RuleFor(q => q.Search).MaximumLength(150);
        RuleFor(q => q.ExpiringWithinDays).InclusiveBetween(1, 365).When(q => q.ExpiringWithinDays.HasValue);
    }
}

public class ListTenantsHandler : IRequestHandler<ListTenantsQuery, PagedResult<TenantSummaryDto>>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ITenantMemberDirectory _members;
    private readonly ICurrentUserService _user;

    public ListTenantsHandler(ITenantManagementDbContext db, ITenantMemberDirectory members, ICurrentUserService user)
    {
        _db = db;
        _members = members;
        _user = user;
    }

    public async Task<PagedResult<TenantSummaryDto>> Handle(ListTenantsQuery request, CancellationToken cancellationToken)
    {
        _user.RequireSuperAdmin();

        var query = _db.Tenants.AsNoTracking().Include(t => t.BillingProfile).AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim().ToLower();
            query = query.Where(t => t.Name.ToLower().Contains(term)
                || t.Subdomain.Contains(term)
                || (t.CustomDomain != null && t.CustomDomain.Contains(term))
                || (t.BillingProfile != null && t.BillingProfile.LegalTitle.ToLower().Contains(term))
                || (t.BillingProfile != null && t.BillingProfile.TaxNumber != null && t.BillingProfile.TaxNumber.Contains(term)));
        }

        if (request.IsActive.HasValue)
        {
            query = query.Where(t => t.IsActive == request.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Plan))
        {
            query = query.Where(t => t.Plan == request.Plan);
        }

        var allMatching = await query.ToListAsync(cancellationToken);
        var now = DateTime.UtcNow;

        IEnumerable<Tenant> filtered = allMatching;

        if (!string.IsNullOrWhiteSpace(request.LicenseStatus)
            && Enum.TryParse<LicenseStatus>(request.LicenseStatus, ignoreCase: true, out var statusFilter))
        {
            filtered = filtered.Where(t => t.GetEffectiveLicenseStatus(now) == statusFilter);
        }

        if (request.ExpiringWithinDays.HasValue)
        {
            var days = request.ExpiringWithinDays.Value;
            filtered = filtered.Where(t =>
            {
                var eff = t.GetEffectiveLicenseStatus(now);
                if (eff is not (LicenseStatus.Active or LicenseStatus.Trial or LicenseStatus.GracePeriod)) return false;
                var rem = t.RemainingDays(now);
                return rem.HasValue && rem.Value <= days;
            });
        }

        if (request.MissingBillingInfo.HasValue)
        {
            filtered = request.MissingBillingInfo.Value
                ? filtered.Where(t => t.BillingProfile is null || !t.BillingProfile.IsComplete)
                : filtered.Where(t => t.BillingProfile is { IsComplete: true });
        }

        var filteredList = filtered.ToList();
        var total = filteredList.Count;

        var tenantIds = filteredList.Select(t => t.Id).ToList();
        var companyCounts = await _db.Companies.AsNoTracking()
            .Where(c => tenantIds.Contains(c.TenantId))
            .GroupBy(c => c.TenantId)
            .Select(g => new { TenantId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.TenantId, x => x.Count, cancellationToken);

        var userCounts = await _members.CountMembersAsync(tenantIds, cancellationToken);

        var projected = filteredList.Select(t => new TenantSummaryDto(
            t.Id,
            t.Name,
            t.Subdomain,
            t.CustomDomain,
            t.Plan,
            t.IsActive,
            t.GetEffectiveLicenseStatus(now).ToString(),
            t.LicenseEndsAt,
            t.TrialEndsAt,
            t.RemainingDays(now),
            t.CreatedAt,
            userCounts.GetValueOrDefault(t.Id),
            companyCounts.GetValueOrDefault(t.Id),
            t.UserLimit,
            t.CompanyLimit,
            t.BillingProfile?.LegalTitle,
            t.BillingProfile?.TaxNumber,
            t.BillingProfile?.IsComplete ?? false));

        var sorted = (request.SortBy?.ToLowerInvariant(), request.SortDesc) switch
        {
            ("name", false) => projected.OrderBy(t => t.Name),
            ("name", true) => projected.OrderByDescending(t => t.Name),
            ("licenseendsat", false) => projected.OrderBy(t => t.RemainingDays ?? int.MaxValue).ThenBy(t => t.Name),
            ("licenseendsat", true) => projected.OrderByDescending(t => t.RemainingDays ?? int.MinValue).ThenBy(t => t.Name),
            ("usercount", false) => projected.OrderBy(t => t.UserCount).ThenBy(t => t.Name),
            ("usercount", true) => projected.OrderByDescending(t => t.UserCount).ThenBy(t => t.Name),
            (_, false) => projected.OrderBy(t => t.CreatedAt).ThenBy(t => t.Name),
            _ => projected.OrderByDescending(t => t.CreatedAt).ThenBy(t => t.Name)
        };

        var items = sorted
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToList();

        return new PagedResult<TenantSummaryDto>(items, request.Page, request.PageSize, total);
    }
}

public record GetTenantQuery(Guid Id) : IRequest<TenantDetailDto>;

public class GetTenantHandler : IRequestHandler<GetTenantQuery, TenantDetailDto>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ITenantMemberDirectory _members;
    private readonly ICurrentUserService _user;
    private readonly IFileStorageService? _storage;
    private readonly ITenantEInvoiceUsageReader? _einvoiceUsage;

    public GetTenantHandler(
        ITenantManagementDbContext db,
        ITenantMemberDirectory members,
        ICurrentUserService user,
        IFileStorageService? storage = null,
        ITenantEInvoiceUsageReader? einvoiceUsage = null)
    {
        _db = db;
        _members = members;
        _user = user;
        _storage = storage;
        _einvoiceUsage = einvoiceUsage;
    }

    public async Task<TenantDetailDto> Handle(GetTenantQuery request, CancellationToken cancellationToken)
    {
        _user.RequireSuperAdmin();

        var tenant = await _db.Tenants.AsNoTracking()
            .Include(t => t.BillingProfile)
            .FirstOrDefaultAsync(t => t.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Tenant), request.Id);

        var companies = await _db.Companies.AsNoTracking()
            .Where(c => c.TenantId == tenant.Id)
            .OrderByDescending(c => c.IsDefault).ThenBy(c => c.Name)
            .Select(c => new TenantCompanyDto(c.Id, c.Name, c.IsDefault, c.Status, c.TaxNumber))
            .ToListAsync(cancellationToken);

        var users = await _members.GetMembersAsync(tenant.Id, cancellationToken);
        var invitations = await _members.GetPendingInvitationsAsync(tenant.Id, cancellationToken);

        long usedStorageBytes = 0;
        if (_storage is not null)
        {
            try
            {
                usedStorageBytes = await _storage.GetTenantUsageBytesAsync(tenant.Id, cancellationToken);
            }
            catch
            {
                // Storage service unavailability should not block tenant administration.
            }
        }

        int currentMonthEInvoices = 0;
        if (_einvoiceUsage is not null)
        {
            try
            {
                currentMonthEInvoices = await _einvoiceUsage.GetCurrentMonthSubmissionCountAsync(tenant.Id, cancellationToken);
            }
            catch
            {
                // Non-blocking usage metric.
            }
        }

        var quotas = new TenantQuotasDto(
            tenant.UserLimit,
            tenant.UserLimitOverride,
            tenant.CompanyLimit,
            tenant.CompanyLimitOverride,
            tenant.StorageQuotaMb,
            tenant.StorageQuotaMbOverride,
            tenant.MonthlyEInvoiceLimit,
            tenant.MonthlyEInvoiceLimitOverride,
            usedStorageBytes,
            currentMonthEInvoices);

        var featureOverrides = await _db.TenantFeatures.AsNoTracking()
            .Where(f => f.TenantId == tenant.Id)
            .ToDictionaryAsync(f => f.FeatureKey, f => f.IsEnabled, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var features = FeatureCatalog.All.Select(def =>
        {
            var planDefault = def.IsDefaultForPlan(tenant.Plan);
            var hasOverride = featureOverrides.TryGetValue(def.Key, out var overrideVal);
            return new TenantFeatureStateDto(
                def.Key,
                def.Name,
                def.Description,
                hasOverride ? overrideVal : planDefault,
                planDefault,
                hasOverride);
        }).ToList();

        var now = DateTime.UtcNow;
        return new TenantDetailDto(
            tenant.Id,
            tenant.Name,
            tenant.Subdomain,
            tenant.CustomDomain,
            tenant.Plan,
            tenant.IsActive,
            tenant.LicenseStatus,
            tenant.GetEffectiveLicenseStatus(now).ToString(),
            tenant.LicenseStartsAt,
            tenant.LicenseEndsAt,
            tenant.TrialEndsAt,
            tenant.GracePeriodDays,
            tenant.RemainingDays(now),
            tenant.SuspensionReason,
            tenant.CreatedAt,
            tenant.UserLimit,
            tenant.UserLimitOverride,
            quotas,
            features,
            tenant.BillingProfile is not null ? TenantBillingProfileDto.From(tenant.BillingProfile) : null,
            companies,
            users,
            invitations);
    }
}

public record UpdateTenantProfileCommand(Guid Id, string Name, string? CustomDomain) : IRequest<bool>;

public class UpdateTenantProfileValidator : AbstractValidator<UpdateTenantProfileCommand>
{
    public UpdateTenantProfileValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(150);
        RuleFor(c => c.CustomDomain).MaximumLength(150);
    }
}

public class UpdateTenantProfileHandler : IRequestHandler<UpdateTenantProfileCommand, bool>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ICurrentUserService _user;

    public UpdateTenantProfileHandler(ITenantManagementDbContext db, ICurrentUserService user)
    {
        _db = db;
        _user = user;
    }

    public async Task<bool> Handle(UpdateTenantProfileCommand request, CancellationToken cancellationToken)
    {
        _user.RequireSuperAdmin();

        var tenant = await _db.GetTenantAsync(request.Id, cancellationToken);
        var normalizedDomain = string.IsNullOrWhiteSpace(request.CustomDomain)
            ? null
            : request.CustomDomain.Trim().ToLowerInvariant();

        if (normalizedDomain is not null && normalizedDomain != tenant.CustomDomain)
        {
            var domainTaken = await _db.Tenants.AsNoTracking()
                .AnyAsync(t => t.Id != tenant.Id && t.CustomDomain == normalizedDomain, cancellationToken);
            if (domainTaken)
            {
                throw new ValidationException([new FluentValidation.Results.ValidationFailure(nameof(request.CustomDomain),
                    "Bu özel alan adı başka bir kiracı tarafından kullanılıyor.")]);
            }
        }

        tenant.UpdateProfile(request.Name, normalizedDomain);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}

public record UpdateTenantLicenseCommand(
    Guid Id,
    LicenseStatus LicenseStatus,
    DateTime? LicenseStartsAt,
    DateTime? LicenseEndsAt,
    DateTime? TrialEndsAt,
    int GracePeriodDays) : IRequest<string>;

public class UpdateTenantLicenseValidator : AbstractValidator<UpdateTenantLicenseCommand>
{
    public UpdateTenantLicenseValidator()
    {
        RuleFor(c => c.LicenseStatus).IsInEnum();
        RuleFor(c => c.GracePeriodDays).InclusiveBetween(0, 90);
        RuleFor(c => c.LicenseEndsAt)
            .GreaterThanOrEqualTo(c => c.LicenseStartsAt!.Value)
            .When(c => c.LicenseStartsAt.HasValue && c.LicenseEndsAt.HasValue)
            .WithMessage("Lisans bitiş tarihi başlangıç tarihinden önce olamaz.");
    }
}

public class UpdateTenantLicenseHandler : IRequestHandler<UpdateTenantLicenseCommand, string>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ICurrentUserService _user;

    public UpdateTenantLicenseHandler(ITenantManagementDbContext db, ICurrentUserService user)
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

public record UpsertTenantBillingProfileCommand(
    Guid TenantId,
    CompanyType CustomerType,
    string LegalTitle,
    string? TaxNumber,
    string? TaxOffice,
    string? MersisNo,
    string? TradeRegisterNo,
    bool IsEInvoiceTaxpayer,
    string? EInvoiceAlias,
    string? Country,
    Guid? CityId,
    Guid? DistrictId,
    string? PostalCode,
    string? AddressLine,
    string? ContactName,
    string? BillingEmail,
    string? Phone,
    CurrencyCode BillingCurrency,
    BillingCycle BillingCycle,
    string? ContractNo,
    string? AdminNotes) : IRequest<TenantBillingProfileDto>;

public class UpsertTenantBillingProfileValidator : AbstractValidator<UpsertTenantBillingProfileCommand>
{
    public UpsertTenantBillingProfileValidator()
    {
        RuleFor(c => c.CustomerType).IsInEnum();
        RuleFor(c => c.LegalTitle).NotEmpty().MaximumLength(250).WithMessage("Resmi fatura ünvanı zorunludur.");
        RuleFor(c => c.TaxNumber)
            .Matches("^[0-9]{10,11}$")
            .When(c => !string.IsNullOrWhiteSpace(c.TaxNumber))
            .WithMessage("Vergi numarası 10 haneli VKN veya 11 haneli TCKN olmalıdır.");
        RuleFor(c => c.TaxOffice).MaximumLength(100);
        RuleFor(c => c.MersisNo).MaximumLength(50);
        RuleFor(c => c.TradeRegisterNo).MaximumLength(50);
        RuleFor(c => c.EInvoiceAlias).MaximumLength(200);
        RuleFor(c => c.Country).MaximumLength(100);
        RuleFor(c => c.PostalCode).MaximumLength(20);
        RuleFor(c => c.AddressLine).MaximumLength(500);
        RuleFor(c => c.ContactName).MaximumLength(150);
        RuleFor(c => c.BillingEmail)
            .EmailAddress().MaximumLength(150)
            .When(c => !string.IsNullOrWhiteSpace(c.BillingEmail));
        RuleFor(c => c.Phone).MaximumLength(30);
        RuleFor(c => c.BillingCurrency).IsInEnum();
        RuleFor(c => c.BillingCycle).IsInEnum();
        RuleFor(c => c.ContractNo).MaximumLength(100);
        RuleFor(c => c.AdminNotes).MaximumLength(1000);
    }
}

public class UpsertTenantBillingProfileHandler : IRequestHandler<UpsertTenantBillingProfileCommand, TenantBillingProfileDto>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ICurrentUserService _user;

    public UpsertTenantBillingProfileHandler(ITenantManagementDbContext db, ICurrentUserService user)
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

public record CopyBillingFromCompanyCommand(Guid TenantId, Guid CompanyId) : IRequest<TenantBillingProfileDto>;

public class CopyBillingFromCompanyHandler : IRequestHandler<CopyBillingFromCompanyCommand, TenantBillingProfileDto>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ICurrentUserService _user;

    public CopyBillingFromCompanyHandler(ITenantManagementDbContext db, ICurrentUserService user)
    {
        _db = db;
        _user = user;
    }

    public async Task<TenantBillingProfileDto> Handle(CopyBillingFromCompanyCommand request, CancellationToken cancellationToken)
    {
        _user.RequireSuperAdmin();

        var tenant = await _db.GetTenantAsync(request.TenantId, cancellationToken);
        var company = await _db.Companies.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == request.CompanyId && c.TenantId == tenant.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Company), request.CompanyId);

        var profile = tenant.BillingProfile;
        if (profile is null)
        {
            profile = new TenantBillingProfile(tenant.Id);
            _db.TenantBillingProfiles.Add(profile);
        }

        profile.CopyFromCompany(company);
        await _db.SaveChangesAsync(cancellationToken);
        return TenantBillingProfileDto.From(profile);
    }
}

/// <summary>Suspends or reactivates a tenant. A suspended tenant's users can neither get nor use a tenant token.</summary>
public record SetTenantActiveCommand(Guid Id, bool IsActive, string? Reason = null) : IRequest<bool>;

public class SetTenantActiveHandler : IRequestHandler<SetTenantActiveCommand, bool>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ICurrentUserService _user;

    public SetTenantActiveHandler(ITenantManagementDbContext db, ICurrentUserService user)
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

public record ChangeTenantPlanCommand(Guid Id, string Plan) : IRequest<string>;

public class ChangeTenantPlanValidator : AbstractValidator<ChangeTenantPlanCommand>
{
    public ChangeTenantPlanValidator()
    {
        RuleFor(c => c.Plan)
            .NotEmpty()
            .Must(plan => TenantPlans.All.Contains(plan))
            .WithMessage($"Plan şunlardan biri olmalı: {string.Join(", ", TenantPlans.All)}.");
    }
}

public class ChangeTenantPlanHandler : IRequestHandler<ChangeTenantPlanCommand, string>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ICurrentUserService _user;

    public ChangeTenantPlanHandler(ITenantManagementDbContext db, ICurrentUserService user)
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

/// <summary>Replaces the plan's user limit by hand. Null follows the plan again; 0 means no limit.</summary>
public record ChangeTenantUserLimitCommand(Guid Id, int? Limit) : IRequest<int?>;

public class ChangeTenantUserLimitValidator : AbstractValidator<ChangeTenantUserLimitCommand>
{
    public ChangeTenantUserLimitValidator()
    {
        RuleFor(c => c.Limit).InclusiveBetween(0, 100000).When(c => c.Limit.HasValue);
    }
}

public class ChangeTenantUserLimitHandler : IRequestHandler<ChangeTenantUserLimitCommand, int?>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ICurrentUserService _user;

    public ChangeTenantUserLimitHandler(ITenantManagementDbContext db, ICurrentUserService user)
    {
        _db = db;
        _user = user;
    }

    public async Task<int?> Handle(ChangeTenantUserLimitCommand request, CancellationToken cancellationToken)
    {
        _user.RequireSuperAdmin();

        var tenant = await _db.GetTenantAsync(request.Id, cancellationToken);
        tenant.SetUserLimitOverride(request.Limit);
        await _db.SaveChangesAsync(cancellationToken);
        return tenant.UserLimit;
    }
}

/// <summary>Replaces all quota overrides at once. Null follows the plan; 0 means unlimited.</summary>
public record UpdateTenantQuotasCommand(
    Guid Id,
    int? UserLimitOverride,
    int? CompanyLimitOverride,
    int? StorageQuotaMbOverride,
    int? MonthlyEInvoiceLimitOverride) : IRequest<TenantQuotasDto>;

public class UpdateTenantQuotasValidator : AbstractValidator<UpdateTenantQuotasCommand>
{
    public UpdateTenantQuotasValidator()
    {
        RuleFor(c => c.UserLimitOverride).InclusiveBetween(0, 100000).When(c => c.UserLimitOverride.HasValue);
        RuleFor(c => c.CompanyLimitOverride).InclusiveBetween(0, 10000).When(c => c.CompanyLimitOverride.HasValue);
        RuleFor(c => c.StorageQuotaMbOverride).InclusiveBetween(0, 10_000_000).When(c => c.StorageQuotaMbOverride.HasValue);
        RuleFor(c => c.MonthlyEInvoiceLimitOverride).InclusiveBetween(0, 10_000_000).When(c => c.MonthlyEInvoiceLimitOverride.HasValue);
    }
}

public class UpdateTenantQuotasHandler : IRequestHandler<UpdateTenantQuotasCommand, TenantQuotasDto>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ICurrentUserService _user;

    public UpdateTenantQuotasHandler(ITenantManagementDbContext db, ICurrentUserService user)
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

/// <summary>Overrides a feature for a tenant; IsEnabled = null removes the override and reverts to the plan default.</summary>
public record SetTenantFeatureCommand(Guid TenantId, string FeatureKey, bool? IsEnabled) : IRequest<TenantFeatureStateDto>;

public class SetTenantFeatureValidator : AbstractValidator<SetTenantFeatureCommand>
{
    public SetTenantFeatureValidator()
    {
        RuleFor(c => c.FeatureKey)
            .NotEmpty()
            .Must(FeatureCatalog.IsKnown)
            .WithMessage("Bilinmeyen modül/özellik anahtarı.");
    }
}

public class SetTenantFeatureHandler : IRequestHandler<SetTenantFeatureCommand, TenantFeatureStateDto>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ICurrentUserService _user;

    public SetTenantFeatureHandler(ITenantManagementDbContext db, ICurrentUserService user)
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

public record ResetTenantFeaturesCommand(Guid TenantId) : IRequest<bool>;

public class ResetTenantFeaturesHandler : IRequestHandler<ResetTenantFeaturesCommand, bool>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ICurrentUserService _user;

    public ResetTenantFeaturesHandler(ITenantManagementDbContext db, ICurrentUserService user)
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

public record InitialBillingInput(
    CompanyType CustomerType,
    string LegalTitle,
    string? TaxNumber,
    string? TaxOffice,
    string? BillingEmail,
    string? Phone,
    string? AddressLine);

/// <summary>Opens a tenant together with its first TenantAdmin, given by e-mail address.</summary>
public record CreateTenantCommand(
    string Name,
    string Subdomain,
    string? CustomDomain,
    string Plan,
    string AdminEmail,
    LicenseStatus? LicenseStatus = null,
    DateTime? LicenseEndsAt = null,
    DateTime? TrialEndsAt = null,
    int? GracePeriodDays = null,
    InitialBillingInput? Billing = null)
    : IRequest<OnboardedTenant?>;

public class CreateTenantValidator : AbstractValidator<CreateTenantCommand>
{
    public CreateTenantValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(150);
        RuleFor(c => c.Subdomain)
            .NotEmpty()
            .Matches("^[a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?$")
            .WithMessage("Alt alan adı yalnızca küçük harf, rakam ve tire içerebilir; tireyle başlayamaz ya da bitemez.");
        RuleFor(c => c.CustomDomain).MaximumLength(150);
        RuleFor(c => c.Plan)
            .Must(plan => TenantPlans.All.Contains(plan))
            .WithMessage($"Plan şunlardan biri olmalı: {string.Join(", ", TenantPlans.All)}.");
        RuleFor(c => c.AdminEmail).NotEmpty().EmailAddress().MaximumLength(150);
        RuleFor(c => c.GracePeriodDays).InclusiveBetween(0, 90).When(c => c.GracePeriodDays.HasValue);
        When(c => c.Billing is not null, () =>
        {
            RuleFor(c => c.Billing!.LegalTitle).NotEmpty().MaximumLength(250);
            RuleFor(c => c.Billing!.TaxNumber)
                .Matches("^[0-9]{10,11}$")
                .When(c => !string.IsNullOrWhiteSpace(c.Billing!.TaxNumber))
                .WithMessage("Vergi numarası 10 haneli VKN veya 11 haneli TCKN olmalıdır.");
            RuleFor(c => c.Billing!.BillingEmail)
                .EmailAddress().MaximumLength(150)
                .When(c => !string.IsNullOrWhiteSpace(c.Billing!.BillingEmail));
        });
    }
}

public class CreateTenantHandler : IRequestHandler<CreateTenantCommand, OnboardedTenant?>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ITenantAdminOnboarding _onboarding;
    private readonly ICurrentUserService _user;

    public CreateTenantHandler(ITenantManagementDbContext db, ITenantAdminOnboarding onboarding, ICurrentUserService user)
    {
        _db = db;
        _onboarding = onboarding;
        _user = user;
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
                    CurrencyCode.Try,
                    BillingCycle.Monthly,
                    contractNo: null,
                    adminNotes: null);
                _db.TenantBillingProfiles.Add(profile);
            }

            await _db.SaveChangesAsync(cancellationToken);
        }

        return created;
    }

    private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

/// <summary>Makes an address a TenantAdmin: for a second administrator, or a new link when one was lost.</summary>
public record GrantTenantAdminCommand(Guid TenantId, string Email) : IRequest<TenantAdminGrant>;

public class GrantTenantAdminValidator : AbstractValidator<GrantTenantAdminCommand>
{
    public GrantTenantAdminValidator()
    {
        RuleFor(c => c.Email).NotEmpty().EmailAddress().MaximumLength(150);
    }
}

public class GrantTenantAdminHandler : IRequestHandler<GrantTenantAdminCommand, TenantAdminGrant>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ITenantAdminOnboarding _onboarding;
    private readonly ICurrentUserService _user;

    public GrantTenantAdminHandler(ITenantManagementDbContext db, ITenantAdminOnboarding onboarding, ICurrentUserService user)
    {
        _db = db;
        _onboarding = onboarding;
        _user = user;
    }

    public async Task<TenantAdminGrant> Handle(GrantTenantAdminCommand request, CancellationToken cancellationToken)
    {
        _user.RequireSuperAdmin();
        await _db.GetTenantAsync(request.TenantId, cancellationToken);

        return await _onboarding.GrantAdminAsync(request.TenantId, request.Email, _user.UserId!.Value, cancellationToken);
    }
}
