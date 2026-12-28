using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Features.Navigation.Commands.UpdateNavigationCatalog;
using TenantManagement.Application.Features.Navigation.Commands.UpdateTenantNavigationOverrides;
using TenantManagement.Application.Features.Navigation.Queries.GetErpNavigationMenu;
using TenantManagement.Application.Features.Navigation.Queries.GetNavigationCatalog;
using TenantManagement.Application.Features.Navigation.Queries.GetTenantNavigationOverrides;
using TenantManagement.Domain.Entities;
using TenantManagement.Infrastructure.Data;
using TenantManagement.Infrastructure.Services;

namespace AydoganERP.Tests;

public class Phase5RequirementsTests
{
    [Fact]
    public async Task GetNavigationCatalog_FallsBackToDefaults_FiltersByVisibilityAndParent_AndRejectsNonSuperAdmin()
    {
        await using var db = CreateMasterDb();
        var superAdmin = StubUser.SuperAdmin();
        var regularUser = StubUser.TenantUser(["finance.read"]);

        var handler = new GetNavigationCatalogQueryHandler(db, superAdmin);

        // Non-SuperAdmin rejected
        var forbiddenHandler = new GetNavigationCatalogQueryHandler(db, regularUser);
        await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
            forbiddenHandler.Handle(new GetNavigationCatalogQuery(), CancellationToken.None));

        // Empty DB falls back to canonical defaults
        var defaults = await handler.Handle(new GetNavigationCatalogQuery(), CancellationToken.None);
        Assert.Equal(NavigationCatalogDefaults.CreateDefaultGroups().Count, defaults.Groups.Count);
        Assert.Equal(NavigationCatalogDefaults.CreateDefaultModules().Count, defaults.Modules.Count);

        // Seed customized catalog with one hidden group and one hidden module
        var updateHandler = new UpdateNavigationCatalogCommandHandler(db, superAdmin);
        await updateHandler.Handle(new UpdateNavigationCatalogCommand(
            Groups:
            [
                new NavigationGroupInput("sales_documents", "Satış & Belgeler", "file-text", 10, IsVisible: true),
                new NavigationGroupInput("finance", "Finans", "wallet", 20, IsVisible: false)
            ],
            Modules:
            [
                new NavigationModuleInput("documents.invoices", "sales_documents", "Faturalar", "/app/invoices", "file-text", 10, IsVisible: true, FeatureKeys.Finance, "finance.read"),
                new NavigationModuleInput("documents.despatches", "sales_documents", "İrsaliyeler", "/app/despatches", "truck", 20, IsVisible: false, FeatureKeys.Finance, "finance.read"),
                new NavigationModuleInput("finance.accounts", "finance", "Hesaplar", "/app/finance/accounts", "landmark", 10, IsVisible: true, FeatureKeys.Finance, "finance.accounts.read")
            ]),
            CancellationToken.None);

        // Filter IsVisible = true (without ParentModuleKey -> filters both groups and modules; modules ordered by GroupKey, DisplayOrder, Key)
        var visibleOnly = await handler.Handle(new GetNavigationCatalogQuery(IsVisible: true), CancellationToken.None);
        Assert.Equal(["sales_documents"], visibleOnly.Groups.Select(g => g.Key).ToArray());
        Assert.Equal(["finance.accounts", "documents.invoices"], visibleOnly.Modules.Select(m => m.Key).ToArray());

        // Filter ParentModuleKey (case-insensitive) + IsVisible = false (keeps groups unfiltered by IsVisible)
        var hiddenInSales = await handler.Handle(
            new GetNavigationCatalogQuery(IsVisible: false, ParentModuleKey: "SALES_DOCUMENTS"),
            CancellationToken.None);
        Assert.Equal(2, hiddenInSales.Groups.Count);
        Assert.Equal(["documents.despatches"], hiddenInSales.Modules.Select(m => m.Key).ToArray());
    }

    [Fact]
    public async Task UpdateNavigationCatalog_ReordersGroupsMovesModule_ValidatesKeysAndCleansUpOrphanOverrides()
    {
        await using var db = CreateMasterDb();
        var superAdmin = StubUser.SuperAdmin();
        var tenant = new Tenant(Guid.NewGuid(), "Katalog A.Ş.", "katalog-as", null, TenantPlans.Standard);
        db.Tenants.Add(tenant);
        await db.SaveChangesAsync();

        var handler = new UpdateNavigationCatalogCommandHandler(db, superAdmin);

        // Initial catalog where documents.despatches is under finance + an extra legacy module
        await handler.Handle(new UpdateNavigationCatalogCommand(
            Groups:
            [
                new NavigationGroupInput("finance", "Finans", "wallet", 10),
                new NavigationGroupInput("sales_documents", "Satış & Belgeler", "file-text", 20),
                new NavigationGroupInput("legacy_group", "Eski Grup", "archive", 30)
            ],
            Modules:
            [
                new NavigationModuleInput("finance.accounts", "finance", "Hesaplar", "/app/finance/accounts", "landmark", 10, true, FeatureKeys.Finance, "finance.accounts.read"),
                new NavigationModuleInput("documents.despatches", "finance", "İrsaliyeler", "/app/despatches", "truck", 20, true, FeatureKeys.Finance, "finance.read"),
                new NavigationModuleInput("legacy.item", "legacy_group", "Eski Ekran", "/app/legacy", "box", 10)
            ]),
            CancellationToken.None);

        // Attach tenant overrides: one for legacy.item (to be removed), one moving finance.accounts to legacy_group (group to be removed), and one on documents.despatches
        var overrideHandler = new UpdateTenantNavigationOverridesCommandHandler(db, superAdmin);
        await overrideHandler.Handle(new UpdateTenantNavigationOverridesCommand(
            tenant.Id,
            [
                new TenantNavigationOverrideInput("legacy.item", IsVisible: false),
                new TenantNavigationOverrideInput("finance.accounts", GroupKey: "legacy_group"),
                new TenantNavigationOverrideInput("documents.despatches", DisplayOrder: 5)
            ]),
            CancellationToken.None);

        // Unknown GroupKey rejected
        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(
            new UpdateNavigationCatalogCommand(
                Groups: [new NavigationGroupInput("finance", "Finans")],
                Modules: [new NavigationModuleInput("documents.despatches", "missing_group", "İrsaliyeler")]),
            CancellationToken.None));

        // Unknown RequiredFeatureKey rejected
        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(
            new UpdateNavigationCatalogCommand(
                Groups: [new NavigationGroupInput("finance", "Finans")],
                Modules: [new NavigationModuleInput("documents.despatches", "finance", "İrsaliyeler", RequiredFeatureKey: "module.nonexistent")]),
            CancellationToken.None));

        // Reorder groups (sales_documents before finance), move documents.despatches from finance -> sales_documents, and remove legacy_group & legacy.item
        var updated = await handler.Handle(new UpdateNavigationCatalogCommand(
            Groups:
            [
                new NavigationGroupInput("sales_documents", "Satış & Belgeler", "file-text", 5),
                new NavigationGroupInput("finance", "Finans", "wallet", 15)
            ],
            Modules:
            [
                new NavigationModuleInput("documents.despatches", "sales_documents", "İrsaliyeler", "/app/despatches", "truck", 10, true, FeatureKeys.Finance, "finance.read"),
                new NavigationModuleInput("finance.accounts", "finance", "Kasa & Banka", "/app/finance/accounts", "landmark", 10, true, FeatureKeys.Finance, "finance.accounts.read")
            ]),
            CancellationToken.None);

        Assert.Equal(["sales_documents", "finance"], updated.Groups.Select(g => g.Key).ToArray());
        var despatchDto = Assert.Single(updated.Modules, m => m.Key == "documents.despatches");
        Assert.Equal("sales_documents", despatchDto.GroupKey);

        // Overrides for removed module (legacy.item) and removed target group (legacy_group) were cleaned up; valid override remains
        var remainingOverrides = await db.TenantNavigationOverrides.AsNoTracking().ToListAsync();
        var survivingOverride = Assert.Single(remainingOverrides);
        Assert.Equal("documents.despatches", survivingOverride.ModuleKey);
        Assert.Equal(5, survivingOverride.DisplayOrder);
    }

    [Fact]
    public async Task TenantNavigationOverrides_UpsertQueryAndRemoveEmptyAllNullRows()
    {
        await using var db = CreateMasterDb();
        await NavigationCatalogSeeder.SeedIfEmptyAsync(db);
        // Second call is idempotent
        await NavigationCatalogSeeder.SeedIfEmptyAsync(db);

        var superAdmin = StubUser.SuperAdmin();
        var tenant = new Tenant(Guid.NewGuid(), "Özel Menü Ltd.", "ozel-menu", null, TenantPlans.Basic);
        db.Tenants.Add(tenant);
        await db.SaveChangesAsync();

        var update = new UpdateTenantNavigationOverridesCommandHandler(db, superAdmin);
        var query = new GetTenantNavigationOverridesQueryHandler(db, superAdmin);

        var saved = await update.Handle(new UpdateTenantNavigationOverridesCommand(
            tenant.Id,
            [
                new TenantNavigationOverrideInput("documents.despatches", IsVisible: true, DisplayOrder: 1, GroupKey: "finance"),
                new TenantNavigationOverrideInput("inventory.counts", IsVisible: false),
                new TenantNavigationOverrideInput("dashboard", IsVisible: null, DisplayOrder: null, GroupKey: null)
            ]),
            CancellationToken.None);

        Assert.Equal(2, saved.Count);
        Assert.Equal(["documents.despatches", "inventory.counts"], saved.Select(o => o.ModuleKey).ToArray());
        Assert.Equal("finance", saved[0].GroupKey);
        Assert.Equal(1, saved[0].DisplayOrder);
        Assert.False(saved[1].IsVisible);

        var fetched = await query.Handle(new GetTenantNavigationOverridesQuery(tenant.Id), CancellationToken.None);
        Assert.Equal(2, fetched.Count);

        // Submitting all-null removes existing override row
        var afterClear = await update.Handle(new UpdateTenantNavigationOverridesCommand(
            tenant.Id,
            [
                new TenantNavigationOverrideInput("documents.despatches", null, null, null),
                new TenantNavigationOverrideInput("inventory.counts", IsVisible: false)
            ]),
            CancellationToken.None);

        var single = Assert.Single(afterClear);
        Assert.Equal("inventory.counts", single.ModuleKey);
    }

    [Fact]
    public async Task GetErpNavigationMenu_LiveMergesCatalogOverridesFeaturesAndPermissions_AndDropsEmptyGroups()
    {
        await using var db = CreateMasterDb();
        await NavigationCatalogSeeder.SeedIfEmptyAsync(db);

        var superAdmin = StubUser.SuperAdmin();
        var tenant = new Tenant(Guid.NewGuid(), "Canlı Menü A.Ş.", "canli-menu", null, TenantPlans.Basic);
        db.Tenants.Add(tenant);

        // Disable E-Invoice feature for this tenant (Basic enables Inventory, Finance, EInvoice, MultiBranch by default)
        db.TenantFeatures.Add(new TenantFeature(tenant.Id, FeatureKeys.EInvoice, isEnabled: false, "admin@test.local"));
        await db.SaveChangesAsync();

        // Hide settings group globally so all settings.* items disappear
        var catalogDefaults = await new GetNavigationCatalogQueryHandler(db, superAdmin)
            .Handle(new GetNavigationCatalogQuery(), CancellationToken.None);
        var updatedGroups = catalogDefaults.Groups
            .Select(g => new NavigationGroupInput(g.Key, g.Name, g.Icon, g.DisplayOrder, g.Key != "settings"))
            .ToList();
        var updatedModules = catalogDefaults.Modules
            .Select(m => new NavigationModuleInput(
                m.Key, m.GroupKey, m.Name, m.Route, m.Icon, m.DisplayOrder,
                IsVisible: m.Key != "documents.receipts", // hide receipts globally
                m.RequiredFeatureKey, m.RequiredPermission))
            .ToList();
        await new UpdateNavigationCatalogCommandHandler(db, superAdmin)
            .Handle(new UpdateNavigationCatalogCommand(updatedGroups, updatedModules), CancellationToken.None);

        // Tenant override: move documents.despatches into finance at order 5, re-enable documents.receipts, and hide customers.list
        await new UpdateTenantNavigationOverridesCommandHandler(db, superAdmin)
            .Handle(new UpdateTenantNavigationOverridesCommand(
                tenant.Id,
                [
                    new TenantNavigationOverrideInput("documents.despatches", DisplayOrder: 5, GroupKey: "finance"),
                    new TenantNavigationOverrideInput("documents.receipts", IsVisible: true, DisplayOrder: 15),
                    new TenantNavigationOverrideInput("customers.list", IsVisible: false)
                ]),
                CancellationToken.None);

        var directory = new TenantDirectory(db);
        var tenantContext = new StubTenantContext(tenant.Id);

        // User only has finance.read (company permission) and finance.receipts.read (tenant permission) + einvoice.read (feature disabled!)
        // Does NOT have product.read / inventory.* or finance.accounts.read
        var user = StubUser.TenantUser(
            permissions: ["finance.read", "einvoice.read", "company.read", "customer.read"],
            tenantPermissions: ["finance.receipts.read"]);

        var menuHandler = new GetErpNavigationMenuQueryHandler(db, tenantContext, user, directory);
        var menu = await menuHandler.Handle(new GetErpNavigationMenuQuery(), CancellationToken.None);

        Assert.DoesNotContain(FeatureKeys.EInvoice, menu.EnabledFeatures);
        Assert.Contains(FeatureKeys.Finance, menu.EnabledFeatures);

        // Expected surviving groups:
        // - overview (dashboard requires no feature & no permission)
        // - sales_documents (documents.invoices + re-enabled documents.receipts)
        // - finance (documents.despatches moved here at order 5; finance.accounts etc. hidden due to missing permission)
        // Dropped groups:
        // - customers (customers.list hidden by tenant override -> empty group dropped)
        // - inventory (no inventory/product permissions -> empty group dropped)
        // - einvoice (FeatureKeys.EInvoice disabled -> empty group dropped)
        // - settings (group globally IsVisible = false)
        Assert.Equal(["overview", "sales_documents", "finance"], menu.Groups.Select(g => g.Key).ToArray());

        var salesGroup = menu.Groups.Single(g => g.Key == "sales_documents");
        Assert.Equal(["documents.invoices", "documents.receipts"], salesGroup.Items.Select(i => i.Key).ToArray());

        var financeGroup = menu.Groups.Single(g => g.Key == "finance");
        var movedDespatch = Assert.Single(financeGroup.Items);
        Assert.Equal("documents.despatches", movedDespatch.Key);
        Assert.Equal("finance", movedDespatch.GroupKey);
        Assert.Equal(5, movedDespatch.DisplayOrder);

        // SuperAdmin without tenant context gets all visible catalog items and all FeatureCatalog keys
        var emptyTenantContext = new StubTenantContext(null);
        var superAdminMenu = await new GetErpNavigationMenuQueryHandler(db, emptyTenantContext, superAdmin, directory)
            .Handle(new GetErpNavigationMenuQuery(), CancellationToken.None);
        Assert.Equal(FeatureCatalog.All.Count, superAdminMenu.EnabledFeatures.Count);
        Assert.DoesNotContain(superAdminMenu.Groups, g => g.Key == "settings");

        // Regular user without tenant context is rejected
        await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
            new GetErpNavigationMenuQueryHandler(db, emptyTenantContext, user, directory)
                .Handle(new GetErpNavigationMenuQuery(), CancellationToken.None));
    }

    private static MasterDbContext CreateMasterDb() =>
        new(new DbContextOptionsBuilder<MasterDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private sealed class StubTenantContext(Guid? tenantId) : ITenantContext
    {
        public Guid? TenantId { get; private set; } = tenantId;
        public Guid? CompanyId { get; private set; } = tenantId is null ? null : Guid.NewGuid();
        public Guid? BranchId { get; private set; }
        public bool IsAllBranchesScope { get; private set; } = true;

        public void SetTenant(Guid id) => TenantId = id;
        public void SetCompany(Guid id) => CompanyId = id;
        public void SetBranch(Guid id) { BranchId = id; IsAllBranchesScope = false; }
        public void SetAllBranchesScope() { BranchId = null; IsAllBranchesScope = true; }
    }

    private sealed class StubUser : ICurrentUserService
    {
        public string Ip => "127.0.0.1";
        public string UserEmail { get; init; } = "user@test.local";
        public Guid? UserId { get; init; } = Guid.NewGuid();
        public bool IsSuperAdmin { get; init; }
        public IReadOnlySet<string> Permissions { get; init; } = new HashSet<string>(StringComparer.Ordinal);
        public IReadOnlySet<string> TenantPermissions { get; init; } = new HashSet<string>(StringComparer.Ordinal);
        public bool CanAccessAllBranches => true;

        public static StubUser SuperAdmin() => new()
        {
            UserEmail = "superadmin@aydogan.local",
            IsSuperAdmin = true
        };

        public static StubUser TenantUser(
            IEnumerable<string>? permissions = null,
            IEnumerable<string>? tenantPermissions = null) => new()
        {
            IsSuperAdmin = false,
            Permissions = (permissions ?? []).ToHashSet(StringComparer.Ordinal),
            TenantPermissions = (tenantPermissions ?? []).ToHashSet(StringComparer.Ordinal)
        };
    }
}
