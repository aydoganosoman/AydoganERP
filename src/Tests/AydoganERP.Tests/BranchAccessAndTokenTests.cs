using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Domain.Interfaces;
using Identity.Application.Abstractions;
using Identity.Application.Common;
using Identity.Application.Features.Auth.Commands.ExchangeTenantToken;
using Identity.Domain.Entities;
using Identity.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Contracts;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;

namespace AydoganERP.Tests;

public sealed class BranchAccessAndTokenTests
{
    [Fact]
    public async Task ExchangeTenantToken_TenantAdminGetsAllBranchesAndCanUseAllBranchesScope()
    {
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var merkez = new BranchInfo(Guid.NewGuid(), companyId, "MERKEZ", "Merkez Şube", IsDefault: true, IsActive: true);
        var istanbul = new BranchInfo(Guid.NewGuid(), companyId, "IST", "İstanbul Şube", IsDefault: false, IsActive: true);
        var userId = Guid.NewGuid();

        await using var db = CreateDb(tenantId, companyId, userId, out var adminRole);
        db.UserRoles.Add(new UserRole(userId, adminRole.Id, tenantId, companyId: null, branchId: null));
        await db.SaveChangesAsync();

        var tokenService = new RecordingJwtTokenService();
        var issuer = new TenantTokenIssuer(
            db,
            tokenService,
            new StubTenantDirectory(companyId),
            new StubBranchDirectory([merkez, istanbul]));
        var handler = new ExchangeTenantTokenCommandHandler(db, issuer);

        // Default exchange picks MERKEZ while keeping CanAccessAllBranches = true.
        var defaultRes = await handler.Handle(new ExchangeTenantTokenCommand(userId, tenantId, companyId), CancellationToken.None);
        Assert.Equal(ExchangeTenantTokenOutcome.Success, defaultRes.Outcome);
        Assert.Equal(merkez.Id, defaultRes.Response!.BranchId);
        Assert.False(defaultRes.Response.IsAllBranchesScope);
        Assert.True(defaultRes.Response.CanAccessAllBranches);
        Assert.Equal(2, defaultRes.Response.Branches!.Count);
        Assert.Equal(merkez.Id, tokenService.LastBranchId);
        Assert.True(tokenService.LastCanAccessAllBranches);

        // Switching to AllBranches = true succeeds for TenantAdmin.
        var allRes = await handler.Handle(
            new ExchangeTenantTokenCommand(userId, tenantId, companyId, AllBranches: true),
            CancellationToken.None);
        Assert.Equal(ExchangeTenantTokenOutcome.Success, allRes.Outcome);
        Assert.Null(allRes.Response!.BranchId);
        Assert.True(allRes.Response.IsAllBranchesScope);
        Assert.True(tokenService.LastIsAllBranchesScope);
    }

    [Fact]
    public async Task ExchangeTenantToken_BranchRestrictedUserCannotAccessOtherBranchOrAllBranches()
    {
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var branchA = new BranchInfo(Guid.NewGuid(), companyId, "A", "Şube A", IsDefault: true, IsActive: true);
        var branchB = new BranchInfo(Guid.NewGuid(), companyId, "B", "Şube B", IsDefault: false, IsActive: true);
        var userId = Guid.NewGuid();

        await using var db = CreateDb(tenantId, companyId, userId, out var role);
        db.UserRoles.Add(new UserRole(userId, role.Id, tenantId, companyId, branchB.Id));
        await db.SaveChangesAsync();

        var issuer = new TenantTokenIssuer(
            db,
            new RecordingJwtTokenService(),
            new StubTenantDirectory(companyId),
            new StubBranchDirectory([branchA, branchB]));
        var handler = new ExchangeTenantTokenCommandHandler(db, issuer);

        // Default exchange picks the user's only assigned branch (branchB).
        var ok = await handler.Handle(new ExchangeTenantTokenCommand(userId, tenantId, companyId), CancellationToken.None);
        Assert.Equal(ExchangeTenantTokenOutcome.Success, ok.Outcome);
        Assert.Equal(branchB.Id, ok.Response!.BranchId);
        Assert.False(ok.Response.CanAccessAllBranches);
        Assert.Single(ok.Response.Branches!);

        // Requesting AllBranches = true is forbidden.
        var forbidAll = await handler.Handle(
            new ExchangeTenantTokenCommand(userId, tenantId, companyId, AllBranches: true),
            CancellationToken.None);
        Assert.Equal(ExchangeTenantTokenOutcome.Forbid, forbidAll.Outcome);

        // Requesting unassigned branchA is forbidden.
        var forbidOther = await handler.Handle(
            new ExchangeTenantTokenCommand(userId, tenantId, companyId, BranchId: branchA.Id),
            CancellationToken.None);
        Assert.Equal(ExchangeTenantTokenOutcome.Forbid, forbidOther.Outcome);
    }

    [Fact]
    public async Task AccessGuard_RejectsBranchFromWrongCompanyAndProtectsLastTenantWideAdmin()
    {
        var tenantId = Guid.NewGuid();
        var companyA = Guid.NewGuid();
        var companyB = Guid.NewGuid();
        var branchInB = new BranchInfo(Guid.NewGuid(), companyB, "B1", "B Şubesi", IsDefault: true, IsActive: true);
        var userId = Guid.NewGuid();

        await using var db = CreateDb(tenantId, companyA, userId, out var adminRole);
        db.UserRoles.Add(new UserRole(userId, adminRole.Id, tenantId, companyA, branchInB.Id));
        await db.SaveChangesAsync();

        var tenantCtx = new FakeTenantContext();
        tenantCtx.SetTenant(tenantId);
        tenantCtx.SetCompany(companyA);
        tenantCtx.SetAllBranchesScope();

        var guard = new AccessGuard(
            db,
            tenantCtx,
            new SuperAdminUserService(userId),
            new StubTenantDirectory(companyA),
            new StubBranchDirectory([branchInB]));

        // Branch without company rejected.
        await Assert.ThrowsAsync<ValidationException>(() =>
            guard.ValidateAssignmentsAsync([new RoleAssignment(adminRole.Id, CompanyId: null, BranchId: branchInB.Id)], CancellationToken.None));

        // Branch belonging to companyB rejected when assigned to companyA.
        await Assert.ThrowsAsync<ValidationException>(() =>
            guard.ValidateAssignmentsAsync([new RoleAssignment(adminRole.Id, companyA, branchInB.Id)], CancellationToken.None));

        // Only a branch-scoped TenantAdmin exists (not tenant-wide CompanyId==null && BranchId==null).
        await Assert.ThrowsAsync<ValidationException>(() =>
            guard.EnsureAdministratorRemainsAsync(tenantId, CancellationToken.None));
    }

    private static IdentityDbContext CreateDb(Guid tenantId, Guid companyId, Guid userId, out Role adminRole)
    {
        var options = new DbContextOptionsBuilder<IdentityDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new IdentityDbContext(options);

        var tenant = new Tenant(tenantId, "Demo", "demo");
        var user = new User(userId, "user@demo.local", "hash");
        var perm = new Permission("branch.read", "Read branches");
        adminRole = new Role(Guid.NewGuid(), AccessGuard.TenantAdminRole, tenantId);

        db.Tenants.Add(tenant);
        db.Users.Add(user);
        db.TenantUsers.Add(new TenantUser(tenantId, userId, TenantUserStatus.Active));
        db.Permissions.Add(perm);
        db.Roles.Add(adminRole);
        db.RolePermissions.Add(new RolePermission(adminRole.Id, perm.Code));
        db.SaveChanges();
        return db;
    }

    private sealed class RecordingJwtTokenService : IJwtTokenService
    {
        public TimeSpan UserTokenLifetime => TimeSpan.FromMinutes(60);
        public TimeSpan TenantTokenLifetime => TimeSpan.FromMinutes(60);
        public TimeSpan RefreshTokenLifetime => TimeSpan.FromDays(14);

        public Guid? LastBranchId { get; private set; }
        public bool LastIsAllBranchesScope { get; private set; }
        public bool LastCanAccessAllBranches { get; private set; }

        public string GenerateUserToken(User user) => "user-token";

        public string GenerateTenantToken(
            User user,
            Tenant tenant,
            List<string> roles,
            List<string> permissions,
            Guid? companyId = null,
            IEnumerable<string>? tenantPermissions = null,
            Guid? branchId = null,
            bool isAllBranchesScope = false,
            bool canAccessAllBranches = false)
        {
            LastBranchId = branchId;
            LastIsAllBranchesScope = isAllBranchesScope;
            LastCanAccessAllBranches = canAccessAllBranches;
            return "tenant-token";
        }
    }

    private sealed class SuperAdminUserService(Guid userId) : ICurrentUserService
    {
        public string Ip => "127.0.0.1";
        public string UserEmail => "admin@demo.local";
        public Guid? UserId => userId;
        public bool IsSuperAdmin => true;
        public IReadOnlySet<string> Permissions { get; } = new HashSet<string>();
        public IReadOnlySet<string> TenantPermissions { get; } = new HashSet<string>();
        public bool CanAccessAllBranches => true;
    }

    private sealed class StubTenantDirectory(Guid companyId) : ITenantDirectory
    {
        public Task<bool> IsTenantActiveAsync(Guid tenantId, CancellationToken cancellationToken = default) => Task.FromResult(true);
        public Task<TenantLicenseAccess?> GetLicenseAccessAsync(Guid tenantId, CancellationToken cancellationToken = default) =>
            Task.FromResult<TenantLicenseAccess?>(new TenantLicenseAccess(true, "Active", null, null, null, null, null));
        public Task<int?> GetUserLimitAsync(Guid tenantId, CancellationToken cancellationToken = default) => Task.FromResult<int?>(null);
        public Task<int?> GetCompanyLimitAsync(Guid tenantId, CancellationToken cancellationToken = default) => Task.FromResult<int?>(null);
        public Task<int?> GetStorageQuotaMbAsync(Guid tenantId, CancellationToken cancellationToken = default) => Task.FromResult<int?>(null);
        public Task<int?> GetMonthlyEInvoiceLimitAsync(Guid tenantId, CancellationToken cancellationToken = default) => Task.FromResult<int?>(null);
        public Task<IReadOnlyList<string>> GetEnabledFeaturesAsync(Guid tenantId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<string>>([]);
        public Task<IReadOnlyList<CompanyInfo>> GetActiveCompaniesAsync(Guid tenantId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CompanyInfo>>([new CompanyInfo(companyId, "Demo A.Ş.", true)]);
        public Task<CompanyProfile?> GetCompanyProfileAsync(Guid tenantId, Guid companyId1, CancellationToken cancellationToken = default) =>
            Task.FromResult<CompanyProfile?>(null);
    }

    private sealed class StubBranchDirectory(IReadOnlyList<BranchInfo> branches) : IBranchDirectory
    {
        public Task<IReadOnlyList<BranchInfo>> GetActiveBranchesAsync(Guid tenantId, Guid companyId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<BranchInfo>>(branches.Where(b => b.CompanyId == companyId && b.IsActive).ToList());
        public Task<IReadOnlyList<BranchInfo>> GetActiveBranchesForTenantAsync(Guid tenantId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<BranchInfo>>(branches.Where(b => b.IsActive).ToList());
        public Task<IReadOnlyDictionary<Guid, BranchInfo>> GetByIdsAsync(Guid tenantId, Guid companyId, IReadOnlyCollection<Guid> branchIds, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyDictionary<Guid, BranchInfo>>(branches.Where(b => b.CompanyId == companyId && branchIds.Contains(b.Id)).ToDictionary(b => b.Id));
        public Task<BranchInfo?> GetDefaultBranchAsync(Guid tenantId, Guid companyId, CancellationToken cancellationToken = default) =>
            Task.FromResult(branches.FirstOrDefault(b => b.CompanyId == companyId && b.IsDefault && b.IsActive));
    }
}
