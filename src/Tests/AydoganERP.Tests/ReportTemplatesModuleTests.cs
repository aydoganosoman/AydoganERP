using System.Reflection;
using System.Text.Json;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.ReportTemplates.Commands.CloneReportTemplate;
using CompanySettings.Application.Features.ReportTemplates.Commands.CreateReportTemplate;
using CompanySettings.Application.Features.ReportTemplates.Commands.DeleteReportTemplate;
using CompanySettings.Application.Features.ReportTemplates.Commands.SetDefaultReportTemplate;
using CompanySettings.Application.Features.ReportTemplates.Commands.ToggleActiveReportTemplate;
using CompanySettings.Application.Features.ReportTemplates.Commands.UpdateReportTemplate;
using CompanySettings.Application.Features.ReportTemplates.Queries.GetDefaultReportTemplate;
using CompanySettings.Domain.Entities;
using CompanySettings.Domain.Enums;
using CompanySettings.Domain.Helpers;
using CompanySettings.Infrastructure.Consumers;
using CompanySettings.Infrastructure.Data;
using CompanySettings.Infrastructure.Data.Seed;
using CompanySettings.Infrastructure.Services;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using TenantManagement.Contracts;
using TenantManagement.Contracts.Events;

namespace AydoganERP.Tests;

public class ReportTemplatesModuleTests
{
    private const string ValidA4Json =
        """{"id":"orig-id","name":"Original","version":1,"pageSettings":{"size":"A5","widthMm":148.5,"heightMm":210,"orientation":"LANDSCAPE"},"dataSources":[],"parameters":[],"bands":[{"id":"detail","type":"detail","heightMm":20,"elements":[]}]}""";

    [Fact]
    public async Task Seeder_SeedsSixStandardTemplates_AndIsIdempotentOnSecondRun()
    {
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var dbName = Guid.NewGuid().ToString();

        await using var provider = BuildProvider(dbName);
        await SeedCatalogAsync(provider);

        var seeder = new ReportTemplateSeeder(provider.GetRequiredService<IServiceScopeFactory>());

        var firstCount = await seeder.SeedForCompanyAsync(tenantId, companyId);
        var secondCount = await seeder.SeedForCompanyAsync(tenantId, companyId);

        Assert.Equal(6, firstCount);
        Assert.Equal(0, secondCount);

        var templates = await ListAllTemplatesAsync(provider, tenantId, companyId);
        Assert.Equal(6, templates.Count);
        Assert.All(templates, t =>
        {
            Assert.True(t.IsSystem);
            Assert.True(t.IsActive);
            Assert.True(t.IsDefault);
            Assert.NotNull(t.SourceSystemTemplateId);
            Assert.Null(t.BranchId);
        });

        string[] expectedCodes =
        [
            "STD_COLLECTION_RECEIPT_A5",
            "STD_CUSTOMER_STATEMENT_A4",
            "STD_DESPATCH_A4",
            "STD_PRODUCT_BARCODE_60X40",
            "STD_SALES_INVOICE_A4",
            "STD_SHELF_LABEL_80X40"
        ];
        Assert.Equal(expectedCodes, templates.Select(t => t.Code).OrderBy(c => c, StringComparer.Ordinal).ToArray());
    }

    [Fact]
    public async Task ProvisioningConsumer_SeedsStandardReportTemplatesForNewCompany()
    {
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var dbName = Guid.NewGuid().ToString();

        var tenant = new MutableTenantContext();
        tenant.SetTenant(tenantId);
        tenant.SetCompany(companyId);

        await using var db = CreateSettingsDb(dbName, tenant);
        db.SystemReportTemplates.AddRange(SystemReportTemplateSeed.All());
        await db.SaveChangesAsync();

        var consumer = new CompanySettingsProvisioningConsumer(db, tenant);
        await consumer.Consume(CreateConsumeContext(new CompanyCreatedIntegrationEvent(tenantId, companyId, "Yeni Şirket A.Ş.")));

        var templates = await db.ReportTemplates.AsNoTracking().ToListAsync();
        Assert.Equal(6, templates.Count);
        Assert.All(templates, t => Assert.True(t.IsSystem && t.IsDefault));
    }

    [Fact]
    public async Task CloneAndUpdate_BarcodeLabel_RewritesJsonIdentityAndIncrementsVersion()
    {
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var dbName = Guid.NewGuid().ToString();
        var tenant = CreateTenantContext(tenantId, companyId);
        var user = new StubCurrentUserService(actorId);

        await using var provider = BuildProvider(dbName);
        await SeedCatalogAsync(provider);
        await new ReportTemplateSeeder(provider.GetRequiredService<IServiceScopeFactory>())
            .SeedForCompanyAsync(tenantId, companyId);

        await using var db = CreateSettingsDb(dbName, tenant);
        var source = await db.ReportTemplates
            .AsNoTracking()
            .SingleAsync(t => t.Code == "STD_PRODUCT_BARCODE_60X40");

        var cloneHandler = new CloneReportTemplateCommandHandler(db, user);
        var cloned = await cloneHandler.Handle(
            new CloneReportTemplateCommand(source.Id, "Özel Barkod 70x40", "Mağaza etiketi", null, SetAsDefault: false),
            CancellationToken.None);

        Assert.False(cloned.IsSystem);
        Assert.Equal(source.Id, cloned.ClonedFromTemplateId);
        Assert.Null(cloned.SourceSystemTemplateId);
        Assert.Equal(1, cloned.Version);
        Assert.Equal(actorId, cloned.CreatedByUserId);
        Assert.Equal(ReportDocumentType.ProductBarcodeLabel, cloned.DocumentType);
        Assert.NotNull(cloned.TemplateJson);

        using (var doc = JsonDocument.Parse(cloned.TemplateJson!))
        {
            Assert.Equal(cloned.Id.ToString(), doc.RootElement.GetProperty("id").GetString());
            Assert.Equal("Özel Barkod 70x40", doc.RootElement.GetProperty("name").GetString());
        }

        var updatedJson =
            $$"""{"id":"{{cloned.Id}}","name":"Özel Barkod 70x40 v2","version":1,"pageSettings":{"size":"Custom","widthMm":70,"heightMm":40,"orientation":"landscape"},"dataSources":[],"parameters":[],"bands":[{"id":"detail","type":"detail","heightMm":36,"elements":[]}]}""";

        var updateHandler = new UpdateReportTemplateCommandHandler(db, user);
        var updated = await updateHandler.Handle(
            new UpdateReportTemplateCommand(cloned.Id, "Özel Barkod 70x40 v2", updatedJson, "Güncel açıklama", "CUST_BARCODE"),
            CancellationToken.None);

        Assert.Equal(2, updated.Version);
        Assert.Equal(70m, updated.WidthMm);
        Assert.Equal(40m, updated.HeightMm);
        Assert.Equal("Custom", updated.PaperSize);
        Assert.Equal("landscape", updated.Orientation);
        Assert.Equal("CUST_BARCODE", updated.Code);
    }

    [Fact]
    public async Task SetDefault_AndDeleteCustomDefault_RestoresStandardSystemTemplateAsDefault()
    {
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var dbName = Guid.NewGuid().ToString();
        var tenant = CreateTenantContext(tenantId, companyId);
        var user = new StubCurrentUserService(Guid.NewGuid());

        await using var provider = BuildProvider(dbName);
        await SeedCatalogAsync(provider);
        await new ReportTemplateSeeder(provider.GetRequiredService<IServiceScopeFactory>())
            .SeedForCompanyAsync(tenantId, companyId);

        await using var db = CreateSettingsDb(dbName, tenant);
        var standard = await db.ReportTemplates
            .AsNoTracking()
            .SingleAsync(t => t.Code == "STD_PRODUCT_BARCODE_60X40");

        var cloned = await new CloneReportTemplateCommandHandler(db, user).Handle(
            new CloneReportTemplateCommand(standard.Id, "Aktif Özel Barkod"),
            CancellationToken.None);

        await new SetDefaultReportTemplateCommandHandler(db).Handle(
            new SetDefaultReportTemplateCommand(cloned.Id),
            CancellationToken.None);

        var resolvedBeforeDelete = await new GetDefaultReportTemplateQueryHandler(db).Handle(
            new GetDefaultReportTemplateQuery(ReportDocumentType.ProductBarcodeLabel),
            CancellationToken.None);
        Assert.Equal(cloned.Id, resolvedBeforeDelete.Id);
        Assert.True(resolvedBeforeDelete.IsDefault);
        Assert.NotNull(resolvedBeforeDelete.TemplateJson);

        await new DeleteReportTemplateCommandHandler(db).Handle(
            new DeleteReportTemplateCommand(cloned.Id),
            CancellationToken.None);

        var resolvedAfterDelete = await new GetDefaultReportTemplateQueryHandler(db).Handle(
            new GetDefaultReportTemplateQuery(ReportDocumentType.ProductBarcodeLabel),
            CancellationToken.None);
        Assert.Equal(standard.Id, resolvedAfterDelete.Id);
        Assert.True(resolvedAfterDelete.IsSystem);
        Assert.True(resolvedAfterDelete.IsDefault);
    }

    [Fact]
    public async Task SystemTemplate_CannotBeEditedOrDeleted_WithExactTurkishMessages()
    {
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var dbName = Guid.NewGuid().ToString();
        var tenant = CreateTenantContext(tenantId, companyId);
        var user = new StubCurrentUserService(Guid.NewGuid());

        await using var provider = BuildProvider(dbName);
        await SeedCatalogAsync(provider);
        await new ReportTemplateSeeder(provider.GetRequiredService<IServiceScopeFactory>())
            .SeedForCompanyAsync(tenantId, companyId);

        await using var db = CreateSettingsDb(dbName, tenant);
        var systemCopy = await db.ReportTemplates.SingleAsync(t => t.Code == "STD_SALES_INVOICE_A4");

        var editEx = await Assert.ThrowsAsync<DomainException>(() =>
            new UpdateReportTemplateCommandHandler(db, user).Handle(
                new UpdateReportTemplateCommand(systemCopy.Id, "Değişiklik", ValidA4Json),
                CancellationToken.None));
        Assert.Equal(
            "Standart sistem tasarımı doğrudan değiştirilemez; çoğaltarak özel tasarım oluşturabilirsiniz.",
            editEx.Message);

        var deleteEx = await Assert.ThrowsAsync<DomainException>(() =>
            new DeleteReportTemplateCommandHandler(db).Handle(
                new DeleteReportTemplateCommand(systemCopy.Id),
                CancellationToken.None));
        Assert.Equal(
            "Standart sistem tasarımı silinemez; pasife alabilirsiniz.",
            deleteEx.Message);
    }

    [Fact]
    public async Task ToggleActive_RejectsDeactivatingSoleActiveTemplate_AndTransfersDefaultWhenAnotherExists()
    {
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var dbName = Guid.NewGuid().ToString();
        var tenant = CreateTenantContext(tenantId, companyId);
        var user = new StubCurrentUserService(Guid.NewGuid());

        await using var provider = BuildProvider(dbName);
        await SeedCatalogAsync(provider);
        await new ReportTemplateSeeder(provider.GetRequiredService<IServiceScopeFactory>())
            .SeedForCompanyAsync(tenantId, companyId);

        await using var db = CreateSettingsDb(dbName, tenant);
        var standard = await db.ReportTemplates.SingleAsync(t => t.Code == "STD_SHELF_LABEL_80X40");

        var toggleHandler = new ToggleActiveReportTemplateCommandHandler(db);
        var soleEx = await Assert.ThrowsAsync<DomainException>(() =>
            toggleHandler.Handle(new ToggleActiveReportTemplateCommand(standard.Id, IsActive: false), CancellationToken.None));
        Assert.Contains("en az bir aktif", soleEx.Message, StringComparison.OrdinalIgnoreCase);

        var custom = await new CloneReportTemplateCommandHandler(db, user).Handle(
            new CloneReportTemplateCommand(standard.Id, "İkinci Raf Etiketi", SetAsDefault: true),
            CancellationToken.None);

        var deactivated = await toggleHandler.Handle(
            new ToggleActiveReportTemplateCommand(custom.Id, IsActive: false),
            CancellationToken.None);
        Assert.False(deactivated.IsActive);
        Assert.False(deactivated.IsDefault);

        var refreshedStandard = await db.ReportTemplates.AsNoTracking().SingleAsync(t => t.Id == standard.Id);
        Assert.True(refreshedStandard.IsDefault);
    }

    [Fact]
    public void TemplateJsonHelper_ValidatesSizeAndStructure_AndSyncsMetadata()
    {
        var metadata = ReportTemplateJsonHelper.ValidateAndExtract(ValidA4Json);
        Assert.Equal("A5", metadata.PaperSize);
        Assert.Equal(148.5m, metadata.WidthMm);
        Assert.Equal(210m, metadata.HeightMm);
        Assert.Equal("landscape", metadata.Orientation);

        Assert.Throws<DomainException>(() =>
            ReportTemplateJsonHelper.ValidateAndExtract("""{"bands":[]}"""));

        Assert.Throws<DomainException>(() =>
            ReportTemplateJsonHelper.ValidateAndExtract("""{"pageSettings":{"size":"A4"}}"""));

        var oversized = "{\"pageSettings\":{},\"bands\":[],\"pad\":\"" + new string('a', 1_048_577) + "\"}";
        var sizeEx = Assert.Throws<DomainException>(() =>
            ReportTemplateJsonHelper.ValidateAndExtract(oversized));
        Assert.Equal("Şablon JSON boyutu 1 MB sınırını aşamaz.", sizeEx.Message);
    }

    [Fact]
    public async Task Broadcaster_SyncDefaultsAndBroadcast_OnlyOverwritesSystemCopies()
    {
        var tenantA = Guid.NewGuid();
        var companyA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var companyB = Guid.NewGuid();
        var dbName = Guid.NewGuid().ToString();

        var directory = new FakeTenantDirectory([
            new TenantCompanyRef(tenantA, companyA),
            new TenantCompanyRef(tenantB, companyB)
        ]);

        await using var provider = BuildProvider(dbName);
        await SeedCatalogAsync(provider);

        var broadcaster = new ReportTemplateBroadcaster(directory, provider.GetRequiredService<IServiceScopeFactory>());

        var syncResult = await broadcaster.SyncDefaultsToAllCompaniesAsync(null);
        Assert.Equal(2, syncResult.CompaniesProcessed);
        Assert.Equal(12, syncResult.TemplatesCreated);
        Assert.Equal(0, syncResult.TemplatesSkipped);

        // Clone barcode label in companyA so we ensure broadcast never overwrites custom copies.
        Guid customCloneId;
        await using (var scope = provider.CreateAsyncScope())
        {
            var tenant = scope.ServiceProvider.GetRequiredService<ITenantContext>();
            tenant.SetTenant(tenantA);
            tenant.SetCompany(companyA);
            var db = scope.ServiceProvider.GetRequiredService<CompanySettingsDbContext>();
            var src = await db.ReportTemplates.AsNoTracking().SingleAsync(t => t.Code == "STD_PRODUCT_BARCODE_60X40");
            var clone = await new CloneReportTemplateCommandHandler(db, new StubCurrentUserService(Guid.NewGuid())).Handle(
                new CloneReportTemplateCommand(src.Id, "Korunacak Özel Tasarım"),
                CancellationToken.None);
            customCloneId = clone.Id;
        }

        // Update catalog template name in master table.
        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CompanySettingsDbContext>();
            var sys = await db.SystemReportTemplates.SingleAsync(t => t.Id == SystemReportTemplateSeed.ProductBarcode60x40Id);
            sys.Update(sys.Code, "Standart Ürün Barkod Etiketi v2", sys.Description, sys.DocumentType, sys.TemplateJson, 2, sys.IsDefaultForType, sys.SeedOnTenantCreate, sys.IsActive, sys.SortOrder, DateTime.UtcNow);
            await db.SaveChangesAsync();
        }

        var skipBroadcast = await broadcaster.BroadcastTemplateAsync(
            SystemReportTemplateSeed.ProductBarcode60x40Id,
            tenantIds: [tenantA],
            overwriteExistingSystemCopies: false);
        Assert.Equal(1, skipBroadcast.CompaniesProcessed);
        Assert.Equal(0, skipBroadcast.TemplatesCreated);
        Assert.Equal(0, skipBroadcast.TemplatesUpdated);
        Assert.Equal(1, skipBroadcast.TemplatesSkipped);

        var overwriteBroadcast = await broadcaster.BroadcastTemplateAsync(
            SystemReportTemplateSeed.ProductBarcode60x40Id,
            tenantIds: [tenantA],
            overwriteExistingSystemCopies: true);
        Assert.Equal(1, overwriteBroadcast.CompaniesProcessed);
        Assert.Equal(0, overwriteBroadcast.TemplatesCreated);
        Assert.Equal(1, overwriteBroadcast.TemplatesUpdated);
        Assert.Equal(0, overwriteBroadcast.TemplatesSkipped);

        var companyATemplates = await ListAllTemplatesAsync(provider, tenantA, companyA);
        Assert.Equal("Standart Ürün Barkod Etiketi v2", companyATemplates.Single(t => t.Code == "STD_PRODUCT_BARCODE_60X40").Name);
        Assert.Equal("Korunacak Özel Tasarım", companyATemplates.Single(t => t.Id == customCloneId).Name);
    }

    [Fact]
    public async Task GetDefault_ResolvesBranchDefaultBeforeCompanyDefault()
    {
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var otherBranchId = Guid.NewGuid();
        var dbName = Guid.NewGuid().ToString();
        var tenant = CreateTenantContext(tenantId, companyId);
        var user = new StubCurrentUserService(Guid.NewGuid());

        await using var provider = BuildProvider(dbName);
        await SeedCatalogAsync(provider);
        await new ReportTemplateSeeder(provider.GetRequiredService<IServiceScopeFactory>())
            .SeedForCompanyAsync(tenantId, companyId);

        await using var db = CreateSettingsDb(dbName, tenant);
        var companyDefault = await db.ReportTemplates.AsNoTracking().SingleAsync(t => t.Code == "STD_SALES_INVOICE_A4");

        var branchTemplate = await new CreateReportTemplateCommandHandler(db, user).Handle(
            new CreateReportTemplateCommand(
                "Şube Faturası",
                ReportDocumentType.SalesInvoice,
                ValidA4Json,
                BranchId: branchId,
                IsDefault: true),
            CancellationToken.None);

        var queryHandler = new GetDefaultReportTemplateQueryHandler(db);

        var forBranch = await queryHandler.Handle(new GetDefaultReportTemplateQuery(ReportDocumentType.SalesInvoice, branchId), CancellationToken.None);
        var forOtherBranch = await queryHandler.Handle(new GetDefaultReportTemplateQuery(ReportDocumentType.SalesInvoice, otherBranchId), CancellationToken.None);
        var forCompany = await queryHandler.Handle(new GetDefaultReportTemplateQuery(ReportDocumentType.SalesInvoice, null), CancellationToken.None);

        Assert.Equal(branchTemplate.Id, forBranch.Id);
        Assert.Equal(companyDefault.Id, forOtherBranch.Id);
        Assert.Equal(companyDefault.Id, forCompany.Id);
    }

    private static ServiceProvider BuildProvider(string dbName)
    {
        var services = new ServiceCollection();
        services.AddScoped<ITenantContext, MutableTenantContext>();
        services.AddScoped(sp => CreateSettingsDb(dbName, sp.GetRequiredService<ITenantContext>()));
        services.AddScoped<ICompanySettingsDbContext>(sp => sp.GetRequiredService<CompanySettingsDbContext>());
        return services.BuildServiceProvider();
    }

    private static async Task SeedCatalogAsync(IServiceProvider provider)
    {
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CompanySettingsDbContext>();
        db.SystemReportTemplates.AddRange(SystemReportTemplateSeed.All());
        await db.SaveChangesAsync();
    }

    private static async Task<List<ReportTemplate>> ListAllTemplatesAsync(
        IServiceProvider provider,
        Guid tenantId,
        Guid companyId)
    {
        await using var scope = provider.CreateAsyncScope();
        var tenant = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        tenant.SetTenant(tenantId);
        tenant.SetCompany(companyId);
        var db = scope.ServiceProvider.GetRequiredService<CompanySettingsDbContext>();
        return await db.ReportTemplates.AsNoTracking().ToListAsync();
    }

    private static CompanySettingsDbContext CreateSettingsDb(string dbName, ITenantContext tenant) =>
        new(
            new DbContextOptionsBuilder<CompanySettingsDbContext>()
                .UseInMemoryDatabase(dbName)
                .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options,
            tenant);

    private static MutableTenantContext CreateTenantContext(Guid tenantId, Guid companyId)
    {
        var tenant = new MutableTenantContext();
        tenant.SetTenant(tenantId);
        tenant.SetCompany(companyId);
        return tenant;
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
        public bool IsAllBranchesScope { get; private set; } = true;
        public void SetTenant(Guid tenantId) => TenantId = tenantId;
        public void SetCompany(Guid companyId) => CompanyId = companyId;
        public void SetBranch(Guid branchId) { BranchId = branchId; IsAllBranchesScope = false; }
        public void SetAllBranchesScope() { BranchId = null; IsAllBranchesScope = true; }
    }

    private sealed class StubCurrentUserService(Guid userId) : ICurrentUserService
    {
        public string Ip => "127.0.0.1";
        public string UserEmail => "test@aydogan.local";
        public Guid? UserId => userId;
        public bool IsSuperAdmin => false;
        public IReadOnlySet<string> Permissions { get; } = new HashSet<string>();
        public IReadOnlySet<string> TenantPermissions { get; } = new HashSet<string>();
        public bool CanAccessAllBranches => true;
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
}
