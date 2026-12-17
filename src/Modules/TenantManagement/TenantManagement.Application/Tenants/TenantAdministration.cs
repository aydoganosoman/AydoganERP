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
    int UserCount, int CompanyCount);

public record TenantCompanyDto(Guid Id, string Name, bool IsDefault, CompanyStatus Status, string? TaxNumber);

public record TenantDetailDto(
    Guid Id, string Name, string Subdomain, string? CustomDomain, string Plan, bool IsActive, DateTime CreatedAt,
    IReadOnlyList<TenantCompanyDto> Companies, IReadOnlyList<TenantMember> Users);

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
                t.Id, t.Name, t.Subdomain, t.CustomDomain, t.Plan, t.IsActive, t.CreatedAt,
                CompanyCount = _db.Companies.Count(c => c.TenantId == t.Id)
            })
            .ToListAsync(cancellationToken);

        var userCounts = await _members.CountMembersAsync(page.Select(t => t.Id).ToList(), cancellationToken);

        var items = page.Select(t => new TenantSummaryDto(t.Id, t.Name, t.Subdomain, t.CustomDomain, t.Plan, t.IsActive,
            t.CreatedAt, userCounts.GetValueOrDefault(t.Id), t.CompanyCount)).ToList();

        return new PagedResult<TenantSummaryDto>(items, request.Page, request.PageSize, total);
    }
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

        return new TenantDetailDto(tenant.Id, tenant.Name, tenant.Subdomain, tenant.CustomDomain, tenant.Plan, tenant.IsActive,
            tenant.CreatedAt, companies, users);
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
