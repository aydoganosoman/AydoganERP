using System.Reflection;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.VatRates.Commands.BroadcastVatRate;
using CompanySettings.Application.Features.VatRates.Commands.SyncDefaultVatRates;
using CompanySettings.Application.Features.VatRates.Dtos;
using CompanySettings.Domain.Entities;
using CompanySettings.Infrastructure.Consumers;
using CompanySettings.Infrastructure.Data;
using CompanySettings.Infrastructure.Services;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using TenantManagement.Contracts;
using TenantManagement.Contracts.Events;
using TenantManagement.Domain.Entities;
using TenantManagement.Infrastructure.Data;
using TenantManagement.Infrastructure.Services;

namespace AydoganERP.Tests;

public class VatRateBroadcastAndBackfillTests
{
    [Fact]
    public async Task ProvisioningConsumer_WhenOnlyKdv0Exists_BackfillsRemainingDefaultsAndSetsKdv20Default()
    {
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var tenant = new MutableTenantContext();
        tenant.SetTenant(tenantId);
        tenant.SetCompany(companyId);

        await using var db = CreateSettingsDb(Guid.NewGuid().ToString(), tenant);
        db.VatRates.Add(new CompanyVatRate(Guid.NewGuid(), "KDV0", "%0 KDV", 0m, okcDepartmentNo: 1, isDefault: false, sortOrder: 1));
        await db.SaveChangesAsync();

        var consumer = new CompanySettingsProvisioningConsumer(db, tenant);
        var context = CreateConsumeContext(
            new CompanyCreatedIntegrationEvent(tenantId, companyId, "Test A.Ş."));

        await consumer.Consume(context);

        var rates = await db.VatRates.OrderBy(v => v.Rate).ToListAsync();
        Assert.Equal(["KDV0", "KDV1", "KDV10", "KDV20"], rates.Select(r => r.Code).ToArray());
        Assert.Single(rates, r => r.IsDefault);
        Assert.Equal("KDV20", rates.Single(r => r.IsDefault).Code);
    }

    [Fact]
    public async Task ProvisioningConsumer_WhenCustomDefaultExists_PreservesExistingDefaultWhileBackfilling()
    {
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var tenant = new MutableTenantContext();
        tenant.SetTenant(tenantId);
        tenant.SetCompany(companyId);

        await using var db = CreateSettingsDb(Guid.NewGuid().ToString(), tenant);
        db.VatRates.Add(new CompanyVatRate(Guid.NewGuid(), "KDV18", "%18 Özel", 18m, okcDepartmentNo: 5, isDefault: true, sortOrder: 5));
        await db.SaveChangesAsync();

        var consumer = new CompanySettingsProvisioningConsumer(db, tenant);
        var context = CreateConsumeContext(
            new CompanyCreatedIntegrationEvent(tenantId, companyId, "Test A.Ş."));

        await consumer.Consume(context);

        var rates = await db.VatRates.OrderBy(v => v.Rate).ToListAsync();
        Assert.Equal(["KDV0", "KDV1", "KDV10", "KDV18", "KDV20"], rates.Select(r => r.Code).ToArray());
        Assert.Single(rates, r => r.IsDefault);
        Assert.Equal("KDV18", rates.Single(r => r.IsDefault).Code);
    }

    [Fact]
    public async Task Broadcaster_SyncDefaults_BackfillsMissingRatesAndSupportsTenantFilter()
    {
        var tenantA = Guid.NewGuid();
        var companyA1 = Guid.NewGuid();
        var companyA2 = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var companyB1 = Guid.NewGuid();

        var dbName = Guid.NewGuid().ToString();
        var directory = new FakeTenantDirectory([
            new TenantCompanyRef(tenantA, companyA1),
            new TenantCompanyRef(tenantA, companyA2),
            new TenantCompanyRef(tenantB, companyB1)
        ]);

        var services = new ServiceCollection();
        services.AddScoped<ITenantContext, MutableTenantContext>();
        services.AddScoped(sp => CreateSettingsDb(dbName, sp.GetRequiredService<ITenantContext>()));
        services.AddScoped<ICompanySettingsDbContext>(sp => sp.GetRequiredService<CompanySettingsDbContext>());
        await using var provider = services.BuildServiceProvider();

        // Seed companyA1 with only KDV0 (no default), companyA2 with custom default KDV18.
        await SeedVatRatesAsync(provider, tenantA, companyA1,
            new CompanyVatRate(Guid.NewGuid(), "KDV0", "%0 KDV", 0m, 1, isDefault: false, sortOrder: 1));
        await SeedVatRatesAsync(provider, tenantA, companyA2,
            new CompanyVatRate(Guid.NewGuid(), "KDV18", "%18 Özel", 18m, 5, isDefault: true, sortOrder: 5));

        var broadcaster = new CompanyVatRateBroadcaster(directory, provider.GetRequiredService<IServiceScopeFactory>());

        // Sync only tenantA.
        var resultA = await broadcaster.SyncDefaultsToAllCompaniesAsync(tenantA);
        Assert.Equal(2, resultA.CompaniesProcessed);
        Assert.Equal(7, resultA.RatesInserted); // 3 for A1 + 4 for A2
        Assert.Equal(0, resultA.RatesUpdated);
        Assert.Equal(1, resultA.RatesSkipped); // KDV0 in A1

        // Verify A1 got KDV20 as default and A2 kept KDV18 as default.
        var ratesA1 = await GetVatRatesAsync(provider, tenantA, companyA1);
        Assert.Equal(4, ratesA1.Count);
        Assert.Equal("KDV20", ratesA1.Single(r => r.IsDefault).Code);

        var ratesA2 = await GetVatRatesAsync(provider, tenantA, companyA2);
        Assert.Equal(5, ratesA2.Count);
        Assert.Equal("KDV18", ratesA2.Single(r => r.IsDefault).Code);

        // TenantB was untouched.
        Assert.Empty(await GetVatRatesAsync(provider, tenantB, companyB1));

        // Second full sync adds only tenantB's 4 defaults and skips A1/A2 existing defaults.
        var resultAll = await broadcaster.SyncDefaultsToAllCompaniesAsync(null);
        Assert.Equal(3, resultAll.CompaniesProcessed);
        Assert.Equal(4, resultAll.RatesInserted);
        Assert.Equal(8, resultAll.RatesSkipped);
    }

    [Fact]
    public async Task Broadcaster_BroadcastVatRate_HandlesSkipOverwriteAndDefaultReplacement()
    {
        var tenantId = Guid.NewGuid();
        var company1 = Guid.NewGuid();
        var company2 = Guid.NewGuid();
        var dbName = Guid.NewGuid().ToString();
        var directory = new FakeTenantDirectory([
            new TenantCompanyRef(tenantId, company1),
            new TenantCompanyRef(tenantId, company2)
        ]);

        var services = new ServiceCollection();
        services.AddScoped<ITenantContext, MutableTenantContext>();
        services.AddScoped(sp => CreateSettingsDb(dbName, sp.GetRequiredService<ITenantContext>()));
        services.AddScoped<ICompanySettingsDbContext>(sp => sp.GetRequiredService<CompanySettingsDbContext>());
        await using var provider = services.BuildServiceProvider();

        // company1 already has KDV20 (default); company2 already has KDV18 (default) and KDV20 (non-default).
        await SeedVatRatesAsync(provider, tenantId, company1,
            new CompanyVatRate(Guid.NewGuid(), "KDV20", "%20 Eski", 20m, 4, isDefault: true, sortOrder: 4));
        await SeedVatRatesAsync(provider, tenantId, company2,
            new CompanyVatRate(Guid.NewGuid(), "KDV18", "%18 Özel", 18m, 5, isDefault: true, sortOrder: 5),
            new CompanyVatRate(Guid.NewGuid(), "KDV20", "%20 KDV", 20m, 4, isDefault: false, sortOrder: 4));

        var broadcaster = new CompanyVatRateBroadcaster(directory, provider.GetRequiredService<IServiceScopeFactory>());

        // Insert new rate KDV8 with IsDefault=true, OverwriteExisting=false -> keeps each company's existing default.
        var insertResult = await broadcaster.BroadcastVatRateAsync(
            new BroadcastVatRateRequest("kdv8", "%8 Özel", 8m, OkcDepartmentNo: 6, IsDefault: true, SortOrder: 6, OverwriteExisting: false));
        Assert.Equal(2, insertResult.CompaniesProcessed);
        Assert.Equal(2, insertResult.RatesInserted);
        Assert.Equal(0, insertResult.RatesUpdated);
        Assert.Equal(0, insertResult.RatesSkipped);

        var c1Rates = await GetVatRatesAsync(provider, tenantId, company1);
        Assert.False(c1Rates.Single(r => r.Code == "KDV8").IsDefault);
        Assert.True(c1Rates.Single(r => r.Code == "KDV20").IsDefault);

        // Repeat with OverwriteExisting=false -> skips both companies.
        var skipResult = await broadcaster.BroadcastVatRateAsync(
            new BroadcastVatRateRequest("KDV8", "%8 Yeni Ad", 8m, OkcDepartmentNo: 6, IsDefault: false, SortOrder: 6, OverwriteExisting: false));
        Assert.Equal(0, skipResult.RatesInserted);
        Assert.Equal(0, skipResult.RatesUpdated);
        Assert.Equal(2, skipResult.RatesSkipped);

        // Broadcast with OverwriteExisting=true and IsDefault=true -> updates both and moves default safely.
        var overwriteResult = await broadcaster.BroadcastVatRateAsync(
            new BroadcastVatRateRequest("kdv8", "%8 Güncel", 8m, OkcDepartmentNo: 7, IsDefault: true, SortOrder: 7, OverwriteExisting: true));
        Assert.Equal(0, overwriteResult.RatesInserted);
        Assert.Equal(2, overwriteResult.RatesUpdated);
        Assert.Equal(0, overwriteResult.RatesSkipped);

        foreach (var companyId in new[] { company1, company2 })
        {
            var rates = await GetVatRatesAsync(provider, tenantId, companyId);
            Assert.Single(rates, r => r.IsDefault);
            var kdv8 = rates.Single(r => r.Code == "KDV8");
            Assert.True(kdv8.IsDefault);
            Assert.Equal("%8 Güncel", kdv8.Name);
            Assert.Equal(7, kdv8.OkcDepartmentNo);
        }

        // Invalid request (inactive default) throws before touching any company.
        await Assert.ThrowsAsync<DomainException>(() => broadcaster.BroadcastVatRateAsync(
            new BroadcastVatRateRequest("KDV5", "%5 Pasif", 5m, IsDefault: true, IsActive: false)));
    }

    [Fact]
    public async Task CommandHandlers_AndValidator_DelegateAndValidateProperly()
    {
        var stub = new StubVatRateBroadcaster();
        var tenantId = Guid.NewGuid();

        var syncHandler = new SyncDefaultVatRatesCommandHandler(stub);
        var syncResult = await syncHandler.Handle(new SyncDefaultVatRatesCommand(tenantId), CancellationToken.None);
        Assert.Equal(new VatRateBroadcastResultDto(3, 6, 0, 6), syncResult);
        Assert.Equal(tenantId, stub.LastSyncTenantId);

        var broadcastHandler = new BroadcastVatRateCommandHandler(stub);
        var broadcastResult = await broadcastHandler.Handle(
            new BroadcastVatRateCommand("KDV15", "%15 KDV", 15m, OkcDepartmentNo: 8, IsDefault: true, IsActive: true, SortOrder: 8, OverwriteExisting: true, TenantId: tenantId),
            CancellationToken.None);
        Assert.Equal(new VatRateBroadcastResultDto(3, 1, 2, 0), broadcastResult);
        Assert.NotNull(stub.LastBroadcastRequest);
        Assert.Equal("KDV15", stub.LastBroadcastRequest!.Code);
        Assert.True(stub.LastBroadcastRequest.OverwriteExisting);

        var validator = new BroadcastVatRateCommandValidator();
        Assert.True(validator.Validate(new BroadcastVatRateCommand("KDV15", "%15 KDV", 15m, OkcDepartmentNo: 8)).IsValid);
        Assert.False(validator.Validate(new BroadcastVatRateCommand("", "%15 KDV", 15m)).IsValid);
        Assert.False(validator.Validate(new BroadcastVatRateCommand("KDV15", "%15 KDV", 120m)).IsValid);
        Assert.False(validator.Validate(new BroadcastVatRateCommand("KDV15", "%15 KDV", 15m, OkcDepartmentNo: 0)).IsValid);
        Assert.False(validator.Validate(new BroadcastVatRateCommand("KDV15", "%15 KDV", 15m, IsDefault: true, IsActive: false)).IsValid);
    }

    [Fact]
    public async Task TenantDirectory_GetAllActiveCompaniesAsync_ExcludesSuspendedCompaniesAndInactiveTenants()
    {
        await using var db = new MasterDbContext(
            new DbContextOptionsBuilder<MasterDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

        var activeTenant = new Tenant(Guid.NewGuid(), "Active Tenant", "active", null, TenantPlans.Standard);
        var suspendedTenant = new Tenant(Guid.NewGuid(), "Suspended Tenant", "suspended", null, TenantPlans.Standard);
        suspendedTenant.Deactivate("test");

        var activeDefaultCompany = new Company(Guid.NewGuid(), activeTenant.Id, "Active Default", isDefault: true);
        var activeExtraCompany = new Company(Guid.NewGuid(), activeTenant.Id, "Active Extra", isDefault: false);
        var suspendedCompany = new Company(Guid.NewGuid(), activeTenant.Id, "Suspended Company", isDefault: false);
        suspendedCompany.Suspend();
        var inactiveTenantCompany = new Company(Guid.NewGuid(), suspendedTenant.Id, "Inactive Tenant Company", isDefault: true);

        db.Tenants.AddRange(activeTenant, suspendedTenant);
        db.Companies.AddRange(activeDefaultCompany, activeExtraCompany, suspendedCompany, inactiveTenantCompany);
        await db.SaveChangesAsync();

        var directory = new TenantDirectory(db);
        var result = await directory.GetAllActiveCompaniesAsync();

        Assert.Equal(2, result.Count);
        Assert.Contains(new TenantCompanyRef(activeTenant.Id, activeDefaultCompany.Id), result);
        Assert.Contains(new TenantCompanyRef(activeTenant.Id, activeExtraCompany.Id), result);
        Assert.DoesNotContain(new TenantCompanyRef(activeTenant.Id, suspendedCompany.Id), result);
        Assert.DoesNotContain(new TenantCompanyRef(suspendedTenant.Id, inactiveTenantCompany.Id), result);
    }

    private static CompanySettingsDbContext CreateSettingsDb(string dbName, ITenantContext tenant) =>
        new(
            new DbContextOptionsBuilder<CompanySettingsDbContext>()
                .UseInMemoryDatabase(dbName)
                .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options,
            tenant);

    private static async Task SeedVatRatesAsync(
        IServiceProvider provider,
        Guid tenantId,
        Guid companyId,
        params CompanyVatRate[] rates)
    {
        await using var scope = provider.CreateAsyncScope();
        var tenant = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        tenant.SetTenant(tenantId);
        tenant.SetCompany(companyId);

        var db = scope.ServiceProvider.GetRequiredService<CompanySettingsDbContext>();
        db.VatRates.AddRange(rates);
        await db.SaveChangesAsync();
    }

    private static async Task<List<CompanyVatRate>> GetVatRatesAsync(
        IServiceProvider provider,
        Guid tenantId,
        Guid companyId)
    {
        await using var scope = provider.CreateAsyncScope();
        var tenant = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        tenant.SetTenant(tenantId);
        tenant.SetCompany(companyId);

        var db = scope.ServiceProvider.GetRequiredService<CompanySettingsDbContext>();
        return await db.VatRates.AsNoTracking().OrderBy(v => v.Rate).ToListAsync();
    }

    private static ConsumeContext<T> CreateConsumeContext<T>(T message) where T : class
    {
        var proxy = DispatchProxy.Create<ConsumeContext<T>, ConsumeContextProxy<T>>();
        var inner = (ConsumeContextProxy<T>)(object)proxy;
        inner.Message = message;
        inner.MessageId = Guid.NewGuid();
        return proxy;
    }

    private class ConsumeContextProxy<T> : DispatchProxy where T : class
    {
        public T Message { get; set; } = null!;
        public Guid? MessageId { get; set; }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) =>
            targetMethod?.Name switch
            {
                "get_Message" => Message,
                "get_MessageId" => MessageId,
                "get_CancellationToken" => CancellationToken.None,
                _ => throw new NotSupportedException($"Unexpected ConsumeContext member: {targetMethod?.Name}")
            };
    }

    private sealed class MutableTenantContext : ITenantContext
    {
        public Guid? TenantId { get; private set; }
        public Guid? CompanyId { get; private set; }
        public Guid? BranchId { get; private set; }
        public bool IsAllBranchesScope { get; private set; }
        public void SetTenant(Guid tenantId) => TenantId = tenantId;
        public void SetCompany(Guid companyId) => CompanyId = companyId;
        public void SetBranch(Guid branchId) { BranchId = branchId; IsAllBranchesScope = false; }
        public void SetAllBranchesScope() { BranchId = null; IsAllBranchesScope = true; }
    }

    private sealed class FakeTenantDirectory(IReadOnlyList<TenantCompanyRef> companies) : ITenantDirectory
    {
        public Task<bool> IsTenantActiveAsync(Guid tenantId, CancellationToken cancellationToken = default) => Task.FromResult(true);
        public Task<TenantLicenseAccess?> GetLicenseAccessAsync(Guid tenantId, CancellationToken cancellationToken = default) => Task.FromResult<TenantLicenseAccess?>(null);
        public Task<int?> GetUserLimitAsync(Guid tenantId, CancellationToken cancellationToken = default) => Task.FromResult<int?>(null);
        public Task<int?> GetCompanyLimitAsync(Guid tenantId, CancellationToken cancellationToken = default) => Task.FromResult<int?>(null);
        public Task<int?> GetStorageQuotaMbAsync(Guid tenantId, CancellationToken cancellationToken = default) => Task.FromResult<int?>(null);
        public Task<int?> GetMonthlyEInvoiceLimitAsync(Guid tenantId, CancellationToken cancellationToken = default) => Task.FromResult<int?>(null);
        public Task<IReadOnlyList<string>> GetEnabledFeaturesAsync(Guid tenantId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<string>>([]);
        public Task<IReadOnlyList<CompanyInfo>> GetActiveCompaniesAsync(Guid tenantId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<CompanyInfo>>([]);
        public Task<IReadOnlyList<TenantCompanyRef>> GetAllActiveCompaniesAsync(CancellationToken cancellationToken = default) => Task.FromResult(companies);
        public Task<CompanyProfile?> GetCompanyProfileAsync(Guid tenantId, Guid companyId, CancellationToken cancellationToken = default) => Task.FromResult<CompanyProfile?>(null);
    }

    private sealed class StubVatRateBroadcaster : ICompanyVatRateBroadcaster
    {
        public Guid? LastSyncTenantId { get; private set; }
        public BroadcastVatRateRequest? LastBroadcastRequest { get; private set; }

        public Task<VatRateBroadcastResultDto> SyncDefaultsToAllCompaniesAsync(Guid? tenantId, CancellationToken cancellationToken = default)
        {
            LastSyncTenantId = tenantId;
            return Task.FromResult(new VatRateBroadcastResultDto(3, 6, 0, 6));
        }

        public Task<VatRateBroadcastResultDto> BroadcastVatRateAsync(BroadcastVatRateRequest request, CancellationToken cancellationToken = default)
        {
            LastBroadcastRequest = request;
            return Task.FromResult(new VatRateBroadcastResultDto(3, 1, 2, 0));
        }
    }
}
