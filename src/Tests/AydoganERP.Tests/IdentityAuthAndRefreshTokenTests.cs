using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using Identity.Application.Abstractions;
using Identity.Application.Common;
using Identity.Application.Features.Auth.Commands.LoginUser;
using Identity.Application.Features.Auth.Commands.RefreshToken;
using Identity.Application.Features.Auth.Commands.RevokeAllRefreshTokens;
using Identity.Application.Features.Auth.Commands.RevokeRefreshToken;
using Identity.Application.Features.Auth.Commands.RevokeSession;
using Identity.Application.Features.Auth.Queries.GetActiveSessions;
using Identity.Application.Features.Auth.Queries.GetMyLoginHistory;
using Identity.Application.Features.Users.Commands.ChangeUserStatus;
using Identity.Application.Features.Users.Queries.GetUserLoginHistory;
using Identity.Application.Features.Users.Queries.ListUsers;
using Identity.Domain.Entities;
using Identity.Domain.Interfaces;
using Identity.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using TenantManagement.Contracts;

namespace AydoganERP.Tests;

public sealed class IdentityAuthAndRefreshTokenTests
{
    [Fact]
    public async Task Login_Success_CreatesRefreshToken_UpdatesLastLogin_AndWritesHistory()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        await using var db = CreateDb(tenantId, userId, out var user, out _);

        var handler = new LoginUserCommandHandler(db, new StubPasswordHasher(), new StubJwtTokenService());
        const string ua = "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/537.36 Chrome/131.0.0.0 Safari/537.36";

        var response = await handler.Handle(
            new LoginUserCommand("USER@DEMO.LOCAL", "correct", "::ffff:192.168.1.10", ua),
            CancellationToken.None);

        Assert.NotNull(response);
        Assert.False(string.IsNullOrWhiteSpace(response.RefreshToken));
        Assert.True(response.RefreshTokenExpiresAt > DateTime.UtcNow.AddDays(13));
        Assert.True(response.UserTokenExpiresAt > DateTime.UtcNow.AddMinutes(50));

        var reloadedUser = await db.Users.SingleAsync(u => u.Id == userId);
        Assert.NotNull(reloadedUser.LastLoginAt);
        Assert.Equal("192.168.1.10", reloadedUser.LastLoginIp);
        Assert.Equal("Chrome · macOS", reloadedUser.LastLoginDevice);
        Assert.Equal(ua, reloadedUser.LastLoginUserAgent);

        var tokenHash = RefreshToken.HashToken(response.RefreshToken);
        var storedToken = await db.RefreshTokens.SingleAsync(rt => rt.TokenHash == tokenHash);
        Assert.Equal(userId, storedToken.UserId);
        Assert.Equal("192.168.1.10", storedToken.CreatedByIp);
        Assert.True(storedToken.IsActive);

        var history = await db.UserLoginHistories.SingleAsync();
        Assert.True(history.IsSuccess);
        Assert.Equal(userId, history.UserId);
        Assert.Equal(user.Email, history.Email);
        Assert.Equal(storedToken.Id, history.RefreshTokenId);
        Assert.Equal("192.168.1.10", history.IpAddress);
        Assert.Equal("Chrome · macOS", history.DeviceName);
    }

    [Fact]
    public async Task Login_InvalidPasswordAndUnknownEmail_RecordFailedHistoryWithoutTokens()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        await using var db = CreateDb(tenantId, userId, out _, out _);

        var handler = new LoginUserCommandHandler(db, new StubPasswordHasher(), new StubJwtTokenService());

        var badPass = await handler.Handle(
            new LoginUserCommand("user@demo.local", "wrong", "10.0.0.1", "curl/8.7.1"),
            CancellationToken.None);
        var missingUser = await handler.Handle(
            new LoginUserCommand("ghost@demo.local", "any", "10.0.0.2", "PostmanRuntime/7.40.0"),
            CancellationToken.None);

        Assert.Null(badPass);
        Assert.Null(missingUser);
        Assert.Empty(await db.RefreshTokens.ToListAsync());

        var user = await db.Users.SingleAsync(u => u.Id == userId);
        Assert.Null(user.LastLoginAt);

        var entries = await db.UserLoginHistories.OrderBy(h => h.OccurredAt).ToListAsync();
        Assert.Equal(2, entries.Count);
        Assert.False(entries[0].IsSuccess);
        Assert.Equal("InvalidCredentials", entries[0].FailureReason);
        Assert.Equal(userId, entries[0].UserId);
        Assert.False(entries[1].IsSuccess);
        Assert.Equal("UserNotFound", entries[1].FailureReason);
        Assert.Null(entries[1].UserId);
    }

    [Fact]
    public async Task Refresh_RotatesToken_ReissuesTenantAccess_AndDetectsReuse()
    {
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var branch = new BranchInfo(Guid.NewGuid(), companyId, "MERKEZ", "Merkez", true, true);
        var userId = Guid.NewGuid();
        await using var db = CreateDb(tenantId, userId, out _, out var role);
        db.UserRoles.Add(new UserRole(userId, role.Id, tenantId, null, null));
        await db.SaveChangesAsync();

        var tokenService = new StubJwtTokenService();
        var loginHandler = new LoginUserCommandHandler(db, new StubPasswordHasher(), tokenService);
        var login = await loginHandler.Handle(
            new LoginUserCommand("user@demo.local", "correct", "127.0.0.1", "Mozilla/5.0 Firefox/133.0 Linux"),
            CancellationToken.None);
        Assert.NotNull(login);

        var issuer = new TenantTokenIssuer(
            db,
            tokenService,
            new StubTenantDirectory(companyId),
            new StubBranchDirectory([branch]));
        var refreshHandler = new RefreshTokenCommandHandler(db, tokenService, issuer);

        var rotated = await refreshHandler.Handle(
            new RefreshTokenCommand(login.RefreshToken, tenantId, companyId, IpAddress: "127.0.0.2"),
            CancellationToken.None);

        Assert.Equal(RefreshTokenOutcome.Success, rotated.Outcome);
        Assert.NotNull(rotated.Response);
        Assert.NotEqual(login.RefreshToken, rotated.Response.RefreshToken);
        Assert.NotNull(rotated.Response.TenantAccess);
        Assert.Equal(tenantId, rotated.Response.TenantAccess.TenantId);
        Assert.Equal(companyId, rotated.Response.TenantAccess.CompanyId);

        // Reuse the already-rotated token -> must revoke entire family including the active successor.
        var reused = await refreshHandler.Handle(
            new RefreshTokenCommand(login.RefreshToken, IpAddress: "198.51.100.9"),
            CancellationToken.None);

        Assert.Equal(RefreshTokenOutcome.TokenReused, reused.Outcome);

        var allTokens = await db.RefreshTokens.ToListAsync();
        Assert.Equal(2, allTokens.Count);
        Assert.All(allTokens, t => Assert.NotNull(t.RevokedAt));
        Assert.Contains(allTokens, t => t.RevokedReason == "Rotated");
        Assert.Contains(allTokens, t => t.RevokedReason == "ReuseDetected");
    }

    [Fact]
    public async Task Refresh_ExpiredToken_IsRejected()
    {
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        await using var db = CreateDb(tenantId, userId, out _, out _);

        var (expired, plain) = RefreshToken.Create(
            userId,
            TimeSpan.FromMinutes(1),
            "127.0.0.1",
            "Chrome · Windows",
            "ua",
            utcNow: DateTime.UtcNow.AddMinutes(-5));
        db.RefreshTokens.Add(expired);
        await db.SaveChangesAsync();

        var tokenService = new StubJwtTokenService();
        var issuer = new TenantTokenIssuer(db, tokenService, new StubTenantDirectory(companyId), new StubBranchDirectory([]));
        var handler = new RefreshTokenCommandHandler(db, tokenService, issuer);

        var result = await handler.Handle(new RefreshTokenCommand(plain), CancellationToken.None);
        Assert.Equal(RefreshTokenOutcome.InvalidToken, result.Outcome);
    }

    [Fact]
    public async Task Logout_Sessions_AndLogoutAll_WorkAsExpected()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        await using var db = CreateDb(tenantId, userId, out _, out _);

        var (t1, p1) = RefreshToken.Create(userId, TimeSpan.FromDays(7), "1.1.1.1", "Device 1", "ua1");
        var (t2, _) = RefreshToken.Create(userId, TimeSpan.FromDays(7), "2.2.2.2", "Device 2", "ua2");
        var (t3, _) = RefreshToken.Create(userId, TimeSpan.FromDays(7), "3.3.3.3", "Device 3", "ua3");
        db.RefreshTokens.AddRange(t1, t2, t3);
        await db.SaveChangesAsync();

        var sessionsHandler = new GetActiveSessionsQueryHandler(db);
        Assert.Equal(3, (await sessionsHandler.Handle(new GetActiveSessionsQuery(userId), CancellationToken.None)).Count);

        var logoutHandler = new RevokeRefreshTokenCommandHandler(db);
        Assert.True(await logoutHandler.Handle(new RevokeRefreshTokenCommand(p1, "1.1.1.1"), CancellationToken.None));
        Assert.Equal(2, (await sessionsHandler.Handle(new GetActiveSessionsQuery(userId), CancellationToken.None)).Count);

        var revokeSessionHandler = new RevokeSessionCommandHandler(db);
        Assert.True(await revokeSessionHandler.Handle(new RevokeSessionCommand(userId, t2.Id, "2.2.2.2"), CancellationToken.None));
        Assert.False(await revokeSessionHandler.Handle(new RevokeSessionCommand(Guid.NewGuid(), t3.Id), CancellationToken.None));
        Assert.Single(await sessionsHandler.Handle(new GetActiveSessionsQuery(userId), CancellationToken.None));

        var logoutAllHandler = new RevokeAllRefreshTokensCommandHandler(db);
        Assert.Equal(1, await logoutAllHandler.Handle(new RevokeAllRefreshTokensCommand(userId, "3.3.3.3"), CancellationToken.None));
        Assert.Empty(await sessionsHandler.Handle(new GetActiveSessionsQuery(userId), CancellationToken.None));
    }

    [Fact]
    public async Task ListUsers_AndLoginHistory_ReturnMetadataAndEnforceTenantBoundary()
    {
        var tenantId = Guid.NewGuid();
        var otherTenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var outsiderId = Guid.NewGuid();

        await using var db = CreateDb(tenantId, userId, out var user, out _);
        db.Tenants.Add(new Tenant(otherTenantId, "Other", "other"));
        db.Users.Add(new User(outsiderId, "outsider@other.local", "hash"));
        db.TenantUsers.Add(new TenantUser(otherTenantId, outsiderId, TenantUserStatus.Active));

        var loggedAt = DateTime.UtcNow.AddMinutes(-10);
        user.RecordLogin(loggedAt, "203.0.113.5", "Safari · iOS", "ua");
        db.UserLoginHistories.Add(UserLoginHistory.Succeeded(userId, user.Email, loggedAt, "203.0.113.5", "Safari · iOS", "ua"));
        await db.SaveChangesAsync();

        var tenantCtx = new FakeTenantContext();
        tenantCtx.SetTenant(tenantId);
        tenantCtx.SetCompany(companyId);
        tenantCtx.SetAllBranchesScope();

        var guard = new AccessGuard(
            db,
            tenantCtx,
            new StubCurrentUser(userId, ["user.read"]),
            new StubTenantDirectory(companyId),
            new StubBranchDirectory([]));

        var listUsers = await new ListUsersQueryHandler(db, guard).Handle(new ListUsersQuery(), CancellationToken.None);
        var dto = Assert.Single(listUsers);
        Assert.Equal(loggedAt, dto.LastLoginAt);
        Assert.Equal("203.0.113.5", dto.LastLoginIp);
        Assert.Equal("Safari · iOS", dto.LastLoginDevice);

        var myHistory = await new GetMyLoginHistoryQueryHandler(db).Handle(new GetMyLoginHistoryQuery(userId), CancellationToken.None);
        Assert.Single(myHistory);

        var userHistory = await new GetUserLoginHistoryQueryHandler(db, guard)
            .Handle(new GetUserLoginHistoryQuery(userId), CancellationToken.None);
        Assert.Single(userHistory);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            new GetUserLoginHistoryQueryHandler(db, guard).Handle(new GetUserLoginHistoryQuery(outsiderId), CancellationToken.None));
    }

    [Fact]
    public async Task ChangeUserStatus_SuspendedWithNoOtherActiveTenant_RevokesActiveRefreshTokens()
    {
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var memberId = Guid.NewGuid();

        await using var db = CreateDb(tenantId, adminId, out _, out var adminRole, ignoreInMemoryTransactions: true);
        db.UserRoles.Add(new UserRole(adminId, adminRole.Id, tenantId, null, null));
        db.Users.Add(new User(memberId, "member@demo.local", "hash"));
        db.TenantUsers.Add(new TenantUser(tenantId, memberId, TenantUserStatus.Active));

        var (token, _) = RefreshToken.Create(memberId, TimeSpan.FromDays(7), "10.0.0.5", "Chrome · Windows", "ua");
        db.RefreshTokens.Add(token);
        await db.SaveChangesAsync();

        var tenantCtx = new FakeTenantContext();
        tenantCtx.SetTenant(tenantId);
        tenantCtx.SetCompany(companyId);
        tenantCtx.SetAllBranchesScope();

        var guard = new AccessGuard(
            db,
            tenantCtx,
            new StubCurrentUser(adminId, ["user.manage"], isSuperAdmin: true),
            new StubTenantDirectory(companyId),
            new StubBranchDirectory([]));

        var handler = new ChangeUserStatusCommandHandler(db, guard);
        await handler.Handle(new ChangeUserStatusCommand(memberId, TenantUserStatus.Suspended), CancellationToken.None);

        var reloaded = await db.RefreshTokens.SingleAsync(rt => rt.Id == token.Id);
        Assert.NotNull(reloaded.RevokedAt);
        Assert.Equal("AccountSuspended", reloaded.RevokedReason);
    }

    [Theory]
    [InlineData("::ffff:10.0.0.1", "10.0.0.1")]
    [InlineData(" 192.168.1.5 ", "192.168.1.5")]
    [InlineData("", null)]
    public void ClientDeviceParser_NormalizeIp_Works(string input, string? expected)
    {
        Assert.Equal(expected, ClientDeviceParser.NormalizeIp(input));
    }

    [Theory]
    [InlineData("Custom POS Terminal", "Mozilla/5.0 Chrome/131.0 Windows", "Custom POS Terminal")]
    [InlineData(null, "Mozilla/5.0 (Windows NT 10.0; Win64; x64) Edg/131.0", "Edge · Windows")]
    [InlineData(null, "Mozilla/5.0 (iPhone; CPU iPhone OS 18_0) Safari/604.1", "Safari · iOS")]
    [InlineData(null, "curl/8.7.1", "curl")]
    [InlineData(null, "", null)]
    public void ClientDeviceParser_ResolveDeviceName_Works(string? explicitName, string ua, string? expected)
    {
        Assert.Equal(expected, ClientDeviceParser.ResolveDeviceName(explicitName, ua));
    }

    private static IdentityDbContext CreateDb(
        Guid tenantId,
        Guid userId,
        out User user,
        out Role adminRole,
        bool ignoreInMemoryTransactions = false)
    {
        var builder = new DbContextOptionsBuilder<IdentityDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString());
        if (ignoreInMemoryTransactions)
        {
            builder.ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning));
        }

        var db = ignoreInMemoryTransactions
            ? new NoLockIdentityDbContext(builder.Options)
            : new IdentityDbContext(builder.Options);

        var tenant = new Tenant(tenantId, "Demo", "demo");
        user = new User(userId, "user@demo.local", "hash");
        adminRole = new Role(Guid.NewGuid(), AccessGuard.TenantAdminRole, tenantId);

        db.Tenants.Add(tenant);
        db.Users.Add(user);
        db.TenantUsers.Add(new TenantUser(tenantId, userId, TenantUserStatus.Active));
        db.Roles.Add(adminRole);
        db.SaveChanges();
        return db;
    }

    private sealed class NoLockIdentityDbContext(DbContextOptions<IdentityDbContext> options) : IdentityDbContext(options), IIdentityDbContext
    {
        async Task IIdentityDbContext.RunExclusiveAsync(Guid tenantId, Func<Task> work, CancellationToken cancellationToken) =>
            await work();
    }

    private sealed class StubPasswordHasher : IPasswordHasher
    {
        public string HashPassword(string password) => password;
        public bool VerifyPassword(string password, string passwordHash) => password == "correct";
    }

    private sealed class StubJwtTokenService : IJwtTokenService
    {
        public TimeSpan UserTokenLifetime => TimeSpan.FromMinutes(60);
        public TimeSpan TenantTokenLifetime => TimeSpan.FromMinutes(60);
        public TimeSpan RefreshTokenLifetime => TimeSpan.FromDays(14);

        public string GenerateUserToken(User user) => $"user-jwt-{user.Id:N}";

        public string GenerateTenantToken(
            User user,
            Tenant tenant,
            List<string> roles,
            List<string> permissions,
            Guid? companyId = null,
            IEnumerable<string>? tenantPermissions = null,
            Guid? branchId = null,
            bool isAllBranchesScope = false,
            bool canAccessAllBranches = false) => $"tenant-jwt-{tenant.Id:N}-{companyId:N}";
    }

    private sealed class StubCurrentUser(Guid userId, IEnumerable<string> tenantPermissions, bool isSuperAdmin = false) : ICurrentUserService
    {
        public string Ip => "127.0.0.1";
        public string UserEmail => "user@demo.local";
        public Guid? UserId => userId;
        public bool IsSuperAdmin => isSuperAdmin;
        public IReadOnlySet<string> Permissions { get; } = tenantPermissions.ToHashSet();
        public IReadOnlySet<string> TenantPermissions { get; } = tenantPermissions.ToHashSet();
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
