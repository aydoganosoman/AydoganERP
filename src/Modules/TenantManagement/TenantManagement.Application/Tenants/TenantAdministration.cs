using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Abstractions;
using TenantManagement.Contracts;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Tenants;

// Tenant administration is for the global SuperAdmin only. The endpoints require it; the handlers check it
// again so that no other caller of ISender can reach every tenant's data.

public record TenantSummaryDto(
    Guid Id, string Name, string Subdomain, string? CustomDomain, string Plan, bool IsActive, DateTime CreatedAt,
    int UserCount, int CompanyCount, int? UserLimit);

public record TenantCompanyDto(Guid Id, string Name, bool IsDefault, CompanyStatus Status, string? TaxNumber);

public record TenantDetailDto(
    Guid Id, string Name, string Subdomain, string? CustomDomain, string Plan, bool IsActive, DateTime CreatedAt,
    int? UserLimit, int? UserLimitOverride,
    IReadOnlyList<TenantCompanyDto> Companies, IReadOnlyList<TenantMember> Users, IReadOnlyList<PendingInvitation> PendingInvitations);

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
        await db.Tenants.FirstOrDefaultAsync(t => t.Id == id, cancellationToken)
        ?? throw new NotFoundException(nameof(Tenant), id);
}

public record ListTenantsQuery(string? Search = null, bool? IsActive = null, int Page = 1, int PageSize = 20)
    : IRequest<PagedResult<TenantSummaryDto>>;

public class ListTenantsValidator : AbstractValidator<ListTenantsQuery>
{
    public ListTenantsValidator()
    {
        RuleFor(q => q.Page).GreaterThanOrEqualTo(1);
        RuleFor(q => q.PageSize).InclusiveBetween(1, 100);
        RuleFor(q => q.Search).MaximumLength(150);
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

        var tenants = _db.Tenants.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim().ToLower();
            tenants = tenants.Where(t => t.Name.ToLower().Contains(term)
                || t.Subdomain.Contains(term)
                || (t.CustomDomain != null && t.CustomDomain.Contains(term)));
        }

        if (request.IsActive.HasValue)
        {
            tenants = tenants.Where(t => t.IsActive == request.IsActive.Value);
        }

        var total = await tenants.CountAsync(cancellationToken);
        var page = await tenants
            .OrderByDescending(t => t.CreatedAt).ThenBy(t => t.Name)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(t => new
            {
                t.Id, t.Name, t.Subdomain, t.CustomDomain, t.Plan, t.IsActive, t.CreatedAt, t.UserLimitOverride,
                CompanyCount = _db.Companies.Count(c => c.TenantId == t.Id)
            })
            .ToListAsync(cancellationToken);

        var userCounts = await _members.CountMembersAsync(page.Select(t => t.Id).ToList(), cancellationToken);

        var items = page.Select(t => new TenantSummaryDto(t.Id, t.Name, t.Subdomain, t.CustomDomain, t.Plan, t.IsActive,
            t.CreatedAt, userCounts.GetValueOrDefault(t.Id), t.CompanyCount, EffectiveLimit(t.Plan, t.UserLimitOverride))).ToList();

        return new PagedResult<TenantSummaryDto>(items, request.Page, request.PageSize, total);
    }

    private static int? EffectiveLimit(string plan, int? limitOverride) => limitOverride switch
    {
        null => TenantPlans.UserLimit(plan),
        0 => null,
        var limit => limit
    };
}

public record GetTenantQuery(Guid Id) : IRequest<TenantDetailDto>;

public class GetTenantHandler : IRequestHandler<GetTenantQuery, TenantDetailDto>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ITenantMemberDirectory _members;
    private readonly ICurrentUserService _user;

    public GetTenantHandler(ITenantManagementDbContext db, ITenantMemberDirectory members, ICurrentUserService user)
    {
        _db = db;
        _members = members;
        _user = user;
    }

    public async Task<TenantDetailDto> Handle(GetTenantQuery request, CancellationToken cancellationToken)
    {
        _user.RequireSuperAdmin();

        var tenant = await _db.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Tenant), request.Id);

        var companies = await _db.Companies.AsNoTracking()
            .Where(c => c.TenantId == tenant.Id)
            .OrderByDescending(c => c.IsDefault).ThenBy(c => c.Name)
            .Select(c => new TenantCompanyDto(c.Id, c.Name, c.IsDefault, c.Status, c.TaxNumber))
            .ToListAsync(cancellationToken);

        var users = await _members.GetMembersAsync(tenant.Id, cancellationToken);
        var invitations = await _members.GetPendingInvitationsAsync(tenant.Id, cancellationToken);

        return new TenantDetailDto(tenant.Id, tenant.Name, tenant.Subdomain, tenant.CustomDomain, tenant.Plan, tenant.IsActive,
            tenant.CreatedAt, tenant.UserLimit, tenant.UserLimitOverride, companies, users, invitations);
    }
}

/// <summary>Suspends or reactivates a tenant. A suspended tenant's users can neither get nor use a tenant token.</summary>
public record SetTenantActiveCommand(Guid Id, bool IsActive) : IRequest<bool>;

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
        }
        else
        {
            tenant.Deactivate();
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
        tenant.UpdatePlan(request.Plan);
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

/// <summary>Opens a tenant together with its first TenantAdmin, given by e-mail address.</summary>
public record CreateTenantCommand(string Name, string Subdomain, string? CustomDomain, string Plan, string AdminEmail)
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
    }
}

public class CreateTenantHandler : IRequestHandler<CreateTenantCommand, OnboardedTenant?>
{
    private readonly ITenantAdminOnboarding _onboarding;
    private readonly ICurrentUserService _user;

    public CreateTenantHandler(ITenantAdminOnboarding onboarding, ICurrentUserService user)
    {
        _onboarding = onboarding;
        _user = user;
    }

    public Task<OnboardedTenant?> Handle(CreateTenantCommand request, CancellationToken cancellationToken)
    {
        _user.RequireSuperAdmin();

        var tenant = new NewTenant(request.Name.Trim(), request.Subdomain, NullIfBlank(request.CustomDomain), request.Plan,
            OwnerUserId: null);
        return _onboarding.CreateTenantAsync(tenant, request.AdminEmail, _user.UserId!.Value, cancellationToken);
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
