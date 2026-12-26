using System.Text.Json;
using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Infrastructure.Services;
using Identity.Application.Features.Preferences.Commands.DeleteUserPreference;
using Identity.Application.Features.Preferences.Commands.SaveUserPreference;
using Identity.Application.Features.Preferences.Queries.ListUserPreferences;
using Identity.Domain.Entities;
using Identity.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AydoganERP.Tests;

public class UserPreferenceTests
{
    private sealed class FakeCurrentUserService : ICurrentUserService
    {
        public FakeCurrentUserService(Guid? userId)
        {
            UserId = userId;
        }

        public string Ip => "127.0.0.1";
        public string UserEmail => "user@example.com";
        public Guid? UserId { get; }
        public bool IsSuperAdmin => false;
        public IReadOnlySet<string> Permissions { get; } = new HashSet<string>();
        public IReadOnlySet<string> TenantPermissions { get; } = new HashSet<string>();
        public bool CanAccessAllBranches => true;
    }

    private static IdentityDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<IdentityDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static JsonElement JsonOf(string rawJson)
    {
        using var doc = JsonDocument.Parse(rawJson);
        return doc.RootElement.Clone();
    }

    // --- Domain tests ---

    [Fact]
    public void Create_TrimsKey_AndSetsProperties()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var companyId = Guid.NewGuid();

        var pref = UserPreference.Create(tenantId, userId, companyId, "  ui.grid-columns_1  ", " {\"size\":25} ");

        Assert.NotEqual(Guid.Empty, pref.Id);
        Assert.Equal(tenantId, pref.TenantId);
        Assert.Equal(userId, pref.UserId);
        Assert.Equal(companyId, pref.CompanyId);
        Assert.Equal("ui.grid-columns_1", pref.Key);
        Assert.Equal("{\"size\":25}", pref.Value);
        Assert.True(pref.UpdatedAt <= DateTime.UtcNow);
    }

    [Fact]
    public void Create_RejectsEmptyIdentifiers()
    {
        Assert.Throws<DomainException>(() => UserPreference.Create(Guid.Empty, Guid.NewGuid(), null, "ui.theme", "\"dark\""));
        Assert.Throws<DomainException>(() => UserPreference.Create(Guid.NewGuid(), Guid.Empty, null, "ui.theme", "\"dark\""));
        Assert.Throws<DomainException>(() => UserPreference.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.Empty, "ui.theme", "\"dark\""));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("has space")]
    [InlineData("bad/slash")]
    [InlineData("bad:colon")]
    [InlineData("bad*star")]
    public void Create_RejectsInvalidKey(string key)
    {
        Assert.Throws<DomainException>(() =>
            UserPreference.Create(Guid.NewGuid(), Guid.NewGuid(), null, key, "\"dark\""));
    }

    [Fact]
    public void Create_RejectsKeyLongerThan120Characters()
    {
        var key = new string('a', UserPreference.MaxKeyLength + 1);

        Assert.Throws<DomainException>(() =>
            UserPreference.Create(Guid.NewGuid(), Guid.NewGuid(), null, key, "\"dark\""));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("{invalid")]
    [InlineData("undefined")]
    public void Create_RejectsInvalidJsonValue(string json)
    {
        Assert.Throws<DomainException>(() =>
            UserPreference.Create(Guid.NewGuid(), Guid.NewGuid(), null, "ui.theme", json));
    }

    [Fact]
    public void Create_RejectsValueExceeding64Kb()
    {
        var oversized = "\"" + new string('x', UserPreference.MaxValueBytes) + "\"";

        Assert.Throws<DomainException>(() =>
            UserPreference.Create(Guid.NewGuid(), Guid.NewGuid(), null, "ui.theme", oversized));
    }

    [Fact]
    public void UpdateValue_UpdatesValueAndTimestamp_AndValidatesJson()
    {
        var pref = UserPreference.Create(Guid.NewGuid(), Guid.NewGuid(), null, "ui.theme", "\"light\"");
        var originalUpdatedAt = pref.UpdatedAt;

        pref.UpdateValue("{\"theme\":\"dark\"}");

        Assert.Equal("{\"theme\":\"dark\"}", pref.Value);
        Assert.True(pref.UpdatedAt >= originalUpdatedAt);
        Assert.Throws<DomainException>(() => pref.UpdateValue("{broken"));
    }

    // --- Validator tests ---

    [Fact]
    public void SaveValidator_ValidatesKeyAndValue()
    {
        var validator = new SaveUserPreferenceCommandValidator();

        Assert.True(validator.Validate(new SaveUserPreferenceCommand("ui.theme", JsonOf("\"dark\""))).IsValid);
        Assert.False(validator.Validate(new SaveUserPreferenceCommand("bad key", JsonOf("\"dark\""))).IsValid);
        Assert.False(validator.Validate(new SaveUserPreferenceCommand("ui.theme", default)).IsValid);

        var oversized = JsonOf("\"" + new string('x', UserPreference.MaxValueBytes) + "\"");
        Assert.False(validator.Validate(new SaveUserPreferenceCommand("ui.theme", oversized)).IsValid);
    }

    [Fact]
    public void DeleteValidator_ValidatesKey()
    {
        var validator = new DeleteUserPreferenceCommandValidator();

        Assert.True(validator.Validate(new DeleteUserPreferenceCommand("ui.theme")).IsValid);
        Assert.False(validator.Validate(new DeleteUserPreferenceCommand("")).IsValid);
        Assert.False(validator.Validate(new DeleteUserPreferenceCommand("invalid/key")).IsValid);
    }

    // --- Handler tests ---

    [Fact]
    public async Task SaveHandler_UpsertsCompanyAndGlobalSeparately()
    {
        await using var db = CreateDbContext();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var tenantContext = new TenantContext();
        tenantContext.SetTenant(tenantId);
        tenantContext.SetCompany(companyId);

        var handler = new SaveUserPreferenceCommandHandler(db, new FakeCurrentUserService(userId), tenantContext);

        var createdCompany = await handler.Handle(
            new SaveUserPreferenceCommand("  ui.theme  ", JsonOf("\"dark\""), IsGlobal: false),
            CancellationToken.None);
        var createdGlobal = await handler.Handle(
            new SaveUserPreferenceCommand("ui.theme", JsonOf("\"light\""), IsGlobal: true),
            CancellationToken.None);
        var updatedCompany = await handler.Handle(
            new SaveUserPreferenceCommand("ui.theme", JsonOf("\"solarized\""), IsGlobal: false),
            CancellationToken.None);

        Assert.False(createdCompany.IsGlobal);
        Assert.True(createdGlobal.IsGlobal);
        Assert.Equal("ui.theme", updatedCompany.Key);
        Assert.Equal("solarized", updatedCompany.Value.GetString());

        var rows = await db.UserPreferences.OrderBy(p => p.CompanyId).ToListAsync();
        Assert.Equal(2, rows.Count);
        Assert.Equal(1, rows.Count(r => r.CompanyId == null));
        Assert.Equal(1, rows.Count(r => r.CompanyId == companyId));
    }

    [Fact]
    public async Task Handlers_ThrowForbidden_WhenUserOrTenantIsMissing()
    {
        await using var db = CreateDbContext();
        var tenantOnly = new TenantContext();
        tenantOnly.SetTenant(Guid.NewGuid());

        var listNoUser = new ListUserPreferencesQueryHandler(db, new FakeCurrentUserService(null), tenantOnly);
        await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
            listNoUser.Handle(new ListUserPreferencesQuery(), CancellationToken.None));

        var saveNoTenant = new SaveUserPreferenceCommandHandler(db, new FakeCurrentUserService(Guid.NewGuid()), new TenantContext());
        await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
            saveNoTenant.Handle(new SaveUserPreferenceCommand("ui.theme", JsonOf("\"dark\"")), CancellationToken.None));

        var deleteNoUser = new DeleteUserPreferenceCommandHandler(db, new FakeCurrentUserService(null), tenantOnly);
        await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
            deleteNoUser.Handle(new DeleteUserPreferenceCommand("ui.theme"), CancellationToken.None));
    }

    [Fact]
    public async Task ListHandler_ResolvesCompanyOverGlobal_FiltersByPrefix_AndIsolatesUsersAndTenants()
    {
        await using var db = CreateDbContext();
        var tenantId = Guid.NewGuid();
        var otherTenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        var companyA = Guid.NewGuid();
        var companyB = Guid.NewGuid();

        db.UserPreferences.AddRange(
            UserPreference.Create(tenantId, userId, null, "ui.theme", "\"light\""),
            UserPreference.Create(tenantId, userId, companyA, "ui.theme", "\"dark\""),
            UserPreference.Create(tenantId, userId, null, "ui.language", "\"tr\""),
            UserPreference.Create(tenantId, userId, companyA, "grid.invoices", "{\"pageSize\":50}"),
            UserPreference.Create(tenantId, userId, companyB, "grid.otherCompany", "{\"pageSize\":10}"),
            UserPreference.Create(tenantId, otherUserId, companyA, "ui.otherUser", "true"),
            UserPreference.Create(otherTenantId, userId, companyA, "ui.otherTenant", "true"));
        await db.SaveChangesAsync();

        var tenantContext = new TenantContext();
        tenantContext.SetTenant(tenantId);
        tenantContext.SetCompany(companyA);

        var handler = new ListUserPreferencesQueryHandler(db, new FakeCurrentUserService(userId), tenantContext);

        var all = await handler.Handle(new ListUserPreferencesQuery(), CancellationToken.None);
        Assert.Equal(3, all.Count);
        Assert.Collection(all,
            first =>
            {
                Assert.Equal("grid.invoices", first.Key);
                Assert.False(first.IsGlobal);
                Assert.Equal(50, first.Value.GetProperty("pageSize").GetInt32());
            },
            second =>
            {
                Assert.Equal("ui.language", second.Key);
                Assert.True(second.IsGlobal);
                Assert.Equal("tr", second.Value.GetString());
            },
            third =>
            {
                Assert.Equal("ui.theme", third.Key);
                Assert.False(third.IsGlobal);
                Assert.Equal("dark", third.Value.GetString());
            });

        var uiOnly = await handler.Handle(new ListUserPreferencesQuery(Prefix: "ui."), CancellationToken.None);
        Assert.Equal(2, uiOnly.Count);
        Assert.All(uiOnly, p => Assert.StartsWith("ui.", p.Key));

        var globalOnly = await handler.Handle(new ListUserPreferencesQuery(GlobalOnly: true), CancellationToken.None);
        Assert.Equal(2, globalOnly.Count);
        Assert.All(globalOnly, p => Assert.True(p.IsGlobal));
        Assert.Equal("light", globalOnly.Single(p => p.Key == "ui.theme").Value.GetString());
    }

    [Fact]
    public async Task DeleteHandler_DeletesOnlyRequestedScope_AndIsNoOpWhenMissing()
    {
        await using var db = CreateDbContext();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var companyId = Guid.NewGuid();

        db.UserPreferences.AddRange(
            UserPreference.Create(tenantId, userId, null, "ui.theme", "\"light\""),
            UserPreference.Create(tenantId, userId, companyId, "ui.theme", "\"dark\""));
        await db.SaveChangesAsync();

        var tenantContext = new TenantContext();
        tenantContext.SetTenant(tenantId);
        tenantContext.SetCompany(companyId);

        var handler = new DeleteUserPreferenceCommandHandler(db, new FakeCurrentUserService(userId), tenantContext);

        // Deletes company-scoped preference only
        Assert.True(await handler.Handle(new DeleteUserPreferenceCommand("ui.theme", IsGlobal: false), CancellationToken.None));
        var remaining = await db.UserPreferences.ToListAsync();
        Assert.Single(remaining);
        Assert.Null(remaining[0].CompanyId);

        // Deleting missing key is a no-op
        Assert.True(await handler.Handle(new DeleteUserPreferenceCommand("non.existent", IsGlobal: false), CancellationToken.None));

        // Deletes global preference
        Assert.True(await handler.Handle(new DeleteUserPreferenceCommand("ui.theme", IsGlobal: true), CancellationToken.None));
        Assert.Empty(await db.UserPreferences.ToListAsync());
    }
}
