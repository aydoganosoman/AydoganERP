using System.Data.Common;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using CompanySettings.Application.Features.CodeCounters.Commands.UpsertCodeCounters;
using CompanySettings.Application.Features.CodeCounters.Queries.ListCodeCounters;
using CompanySettings.Application.Features.VatRates.Commands.CreateVatRate;
using CompanySettings.Application.Features.VatRates.Commands.DeleteVatRate;
using CompanySettings.Application.Features.VatRates.Commands.UpdateVatRate;
using CompanySettings.Application.Features.VatRates.Queries.ListVatRates;
using CompanySettings.Contracts;
using CompanySettings.Contracts.Enums;
using CompanySettings.Domain.Entities;
using CompanySettings.Infrastructure.Data;
using Customers.Application.Features.Customers.Queries.GetNextCustomerCode;
using Customers.Domain.Entities;
using Customers.Domain.Enums;
using Customers.Infrastructure.Data;
using Inventory.Application.Features.Products.Queries.GetNextProductCode;
using Inventory.Application.Features.WarehouseLocations.Commands.CreateWarehouseLocation;
using Inventory.Application.Features.WarehouseLocations.Commands.UpdateWarehouseLocation;
using Inventory.Application.Features.WarehouseLocations.Queries.ListWarehouseLocations;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;
using Inventory.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using SystemReference.Application.Features.TaxOffices.Commands.CreateTaxOffice;
using SystemReference.Application.Features.TaxOffices.Commands.SyncTaxOffices;
using SystemReference.Application.Features.TaxOffices.Commands.UpdateTaxOffice;
using SystemReference.Domain.Entities;
using SystemReference.Infrastructure.Data;
using SystemReference.Infrastructure.Data.Seed;

namespace AydoganERP.Tests;

public class Phase2RequirementsTests
{
    [Fact]
    public async Task WarehouseAndLocation_StoreCoordinatesAndPlaceIds_WithValidationAndRounding()
    {
        var cityId = Guid.NewGuid();
        var districtId = Guid.NewGuid();

        var warehouse = Warehouse.Create(
            Guid.NewGuid(),
            "DEP-GPS",
            new WarehouseData(
                "Haritalı Depo",
                City: "İstanbul",
                District: "Kadıköy",
                CityId: cityId,
                DistrictId: districtId,
                Latitude: 40.9901239m,
                Longitude: 29.0298761m));

        Assert.Equal(cityId, warehouse.CityId);
        Assert.Equal(districtId, warehouse.DistrictId);
        Assert.Equal(40.990124m, warehouse.Latitude);
        Assert.Equal(29.029876m, warehouse.Longitude);

        Assert.Throws<DomainException>(() => Warehouse.Create(
            Guid.NewGuid(), "BAD1", new WarehouseData("Hatalı", Latitude: 41m, Longitude: null)));
        Assert.Throws<DomainException>(() => Warehouse.Create(
            Guid.NewGuid(), "BAD2", new WarehouseData("Hatalı", Latitude: 95m, Longitude: 29m)));
        Assert.Throws<DomainException>(() => Warehouse.Create(
            Guid.NewGuid(), "BAD3", new WarehouseData("Hatalı", Latitude: 41m, Longitude: 185m)));

        var tenant = new FixedTenantContext();
        await using var db = new InventoryDbContext(
            new DbContextOptionsBuilder<InventoryDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options,
            tenant);
        db.Warehouses.Add(warehouse);
        await db.SaveChangesAsync();

        var createLoc = new CreateWarehouseLocationCommandHandler(db);
        var loc = await createLoc.Handle(
            new CreateWarehouseLocationCommand(warehouse.Id, "A-01", "Raf 1", LocationType.Standard, Latitude: 40.9902m, Longitude: 29.0299m),
            CancellationToken.None);
        Assert.Equal(40.9902m, loc.Latitude);
        Assert.Equal(29.0299m, loc.Longitude);

        var updateLoc = new UpdateWarehouseLocationCommandHandler(db);
        var updated = await updateLoc.Handle(
            new UpdateWarehouseLocationCommand(warehouse.Id, loc.Id, "Raf 1 Yeni", LocationType.Receiving, Latitude: 40.9905m, Longitude: 29.0301m),
            CancellationToken.None);
        Assert.Equal(40.9905m, updated.Latitude);
        Assert.Equal(29.0301m, updated.Longitude);

        var listLoc = new ListWarehouseLocationsQueryHandler(db);
        var listed = await listLoc.Handle(new ListWarehouseLocationsQuery(warehouse.Id), CancellationToken.None);
        Assert.Single(listed);
        Assert.Equal(40.9905m, listed[0].Latitude);
        Assert.Equal(29.0301m, listed[0].Longitude);
    }

    [Fact]
    public async Task CompanyVatRates_SeedDefaults_AndEnforceSingleDefaultInvariant()
    {
        var defaults = CompanyVatRate.CreateDefaults();
        Assert.Equal([0m, 1m, 10m, 20m], defaults.Select(d => d.Rate).ToArray());
        Assert.Single(defaults, d => d.IsDefault);
        Assert.Equal(20m, defaults.Single(d => d.IsDefault).Rate);

        var tenant = new FixedTenantContext();
        await using var db = new CompanySettingsDbContext(
            new DbContextOptionsBuilder<CompanySettingsDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options,
            tenant);
        db.VatRates.AddRange(defaults);
        await db.SaveChangesAsync();

        var listHandler = new ListVatRatesQueryHandler(db);
        var all = await listHandler.Handle(new ListVatRatesQuery(), CancellationToken.None);
        Assert.Equal(4, all.Count);

        var createHandler = new CreateVatRateCommandHandler(db);
        var custom = await createHandler.Handle(
            new CreateVatRateCommand("kdv18", "%18 Özel", 18m, OkcDepartmentNo: 5, IsDefault: true, SortOrder: 5),
            CancellationToken.None);
        Assert.Equal("KDV18", custom.Code);
        Assert.True(custom.IsDefault);

        // Previous default (KDV20) was automatically unset.
        var kdv20 = await db.VatRates.SingleAsync(v => v.Code == "KDV20");
        Assert.False(kdv20.IsDefault);

        // Deleting default while other active rates exist is blocked.
        var deleteHandler = new DeleteVatRateCommandHandler(db);
        await Assert.ThrowsAsync<DomainException>(() =>
            deleteHandler.Handle(new DeleteVatRateCommand(custom.Id), CancellationToken.None));

        // Moving default back to KDV20 allows deleting KDV18.
        var updateHandler = new UpdateVatRateCommandHandler(db);
        await updateHandler.Handle(
            new UpdateVatRateCommand(kdv20.Id, kdv20.Code, kdv20.Name, kdv20.Rate, kdv20.OkcDepartmentNo, IsDefault: true, IsActive: true, kdv20.SortOrder),
            CancellationToken.None);
        Assert.True(await deleteHandler.Handle(new DeleteVatRateCommand(custom.Id), CancellationToken.None));
        Assert.Equal(4, (await listHandler.Handle(new ListVatRatesQuery(), CancellationToken.None)).Count);
    }

    [Fact]
    public async Task CodeCounters_UpsertPreviewAndFormat_WorkAcrossCompanySettingsInventoryAndCustomers()
    {
        Assert.Equal("STK-00001", CodeCounter.Format("STK-", 5, 1));
        Assert.True(CodeCounter.TryExtractSequence("STK-", "stk-00042", out var seq) && seq == 42);
        Assert.False(CodeCounter.TryExtractSequence("STK-", "ABC-00042", out _));

        var tenant = new FixedTenantContext();
        await using var settingsDb = new CompanySettingsDbContext(
            new DbContextOptionsBuilder<CompanySettingsDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options,
            tenant);

        // Defaults returned when no rows exist yet.
        var listHandler = new ListCodeCountersQueryHandler(settingsDb);
        var initial = await listHandler.Handle(new ListCodeCountersQuery(), CancellationToken.None);
        Assert.Equal(2, initial.Count);
        Assert.Equal("STK-00001", initial.Single(c => c.CounterType == CodeCounterType.Product).NextCodePreview);
        Assert.Equal("CRI-00001", initial.Single(c => c.CounterType == CodeCounterType.Customer).NextCodePreview);

        var upsertHandler = new UpsertCodeCountersCommandHandler(settingsDb);
        var updated = await upsertHandler.Handle(
            new UpsertCodeCountersCommand([
                new UpsertCodeCounterItem(CodeCounterType.Product, "urn-", 6, 15, true),
                new UpsertCodeCounterItem(CodeCounterType.Customer, "mus-", 4, 9, true)
            ]),
            CancellationToken.None);
        Assert.Equal("URN-000016", updated.Single(c => c.CounterType == CodeCounterType.Product).NextCodePreview);
        Assert.Equal("MUS-0010", updated.Single(c => c.CounterType == CodeCounterType.Customer).NextCodePreview);

        var stubCounter = new StubCodeCounterService(
            new CodeCounterConfig(CodeCounterType.Product, "URN-", 6, 15, true),
            new CodeCounterConfig(CodeCounterType.Customer, "MUS-", 4, 9, true));

        // Product next-code respects configured counter and higher existing SKU.
        await using var invDb = new InventoryDbContext(
            new DbContextOptionsBuilder<InventoryDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options,
            tenant);
        invDb.Products.Add(new Product(Guid.NewGuid(), "URN-000020", new ProductData("Ürün 20"), 0m));
        await invDb.SaveChangesAsync();

        var nextProductHandler = new GetNextProductCodeQueryHandler(invDb, stubCounter);
        Assert.Equal("URN-000021", await nextProductHandler.Handle(new GetNextProductCodeQuery(), CancellationToken.None));

        // Customer next-code respects configured counter and keeps explicit override backward compatible.
        await using var custDb = new CustomerDbContext(
            new DbContextOptionsBuilder<CustomerDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options,
            tenant);
        custDb.Customers.Add(new Customer(Guid.NewGuid(), "MUS-0012", "Müşteri 12", null, null, CustomerType.Customer, PartyType.Entity,
            Customers.Domain.ValueObjects.TaxInfo.Empty, Customers.Domain.ValueObjects.ContactInfo.Empty, Customers.Domain.ValueObjects.Address.Empty));
        await custDb.SaveChangesAsync();

        var nextCustomerHandler = new GetNextCustomerCodeQueryHandler(custDb, stubCounter);
        Assert.Equal("MUS-0013", await nextCustomerHandler.Handle(new GetNextCustomerCodeQuery(), CancellationToken.None));
        Assert.Equal("TED-0001", await nextCustomerHandler.Handle(new GetNextCustomerCodeQuery("TED"), CancellationToken.None));
    }

    [Fact]
    public async Task TaxOffices_CoverAll81CitiesIncludingEskisehir_AndSupportAdminCrudAndSync()
    {
        var all = TaxOfficeSeed.All().ToList();
        var plates = all.Select(t => t.CityPlateCode).Distinct().OrderBy(p => p).ToList();
        Assert.Equal(81, plates.Count);
        Assert.Contains("26", plates);
        Assert.Contains(all, t => t.Code == "026252" && t.Name == "Yunusemre" && t.CityName == "Eskişehir");

        await using var db = new SystemReferenceDbContext(
            new DbContextOptionsBuilder<SystemReferenceDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Cities.Add(new City(Guid.NewGuid(), "Eskişehir", "26"));
        await db.SaveChangesAsync();

        var createHandler = new CreateTaxOfficeCommandHandler(db);
        var created = await createHandler.Handle(new CreateTaxOfficeCommand("026299", "Yeni Test VD", "26"), CancellationToken.None);
        Assert.Equal("Eskişehir", created.CityName);

        var updateHandler = new UpdateTaxOfficeCommandHandler(db);
        var updated = await updateHandler.Handle(new UpdateTaxOfficeCommand("026299", "Güncel Test VD", "26"), CancellationToken.None);
        Assert.Equal("Güncel Test VD", updated.Name);

        var syncHandler = new SyncTaxOfficesCommandHandler(db);
        var syncResult = await syncHandler.Handle(
            new SyncTaxOfficesCommand([
                new SyncTaxOfficeItem("026299", "Senkronize VD", "26"),
                new SyncTaxOfficeItem("026300", "Eklenen VD", "26")
            ]),
            CancellationToken.None);
        Assert.Equal(1, syncResult.Added);
        Assert.Equal(1, syncResult.Updated);
    }

    private sealed class StubCodeCounterService(params CodeCounterConfig[] configs) : ICodeCounterService
    {
        private readonly Dictionary<CodeCounterType, CodeCounterConfig> _map = configs.ToDictionary(c => c.CounterType);

        public Task<CodeCounterConfig> GetConfigAsync(CodeCounterType type, DbTransaction? transaction = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(_map[type]);

        public Task<string> PeekNextCodeAsync(CodeCounterType type, string? prefixOverride = null, long? existingMaxNumber = null, DbTransaction? transaction = null, CancellationToken cancellationToken = default)
        {
            var c = _map[type];
            return Task.FromResult(CodeCounter.Format(prefixOverride ?? c.Prefix, c.DigitLength, Math.Max(c.LastNumber, existingMaxNumber ?? 0) + 1));
        }

        public Task<string> AllocateNextCodeAsync(CodeCounterType type, DbTransaction transaction, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task SyncLastNumberIfHigherAsync(CodeCounterType type, string usedCode, DbTransaction transaction, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class FixedTenantContext : ITenantContext
    {
        public Guid? TenantId { get; } = Guid.NewGuid();
        public Guid? CompanyId { get; } = Guid.NewGuid();
        public Guid? BranchId { get; private set; } = Guid.NewGuid();
        public bool IsAllBranchesScope { get; private set; }
        public void SetTenant(Guid tenantId) { }
        public void SetCompany(Guid companyId) { }
        public void SetBranch(Guid branchId) { BranchId = branchId; IsAllBranchesScope = false; }
        public void SetAllBranchesScope() { BranchId = null; IsAllBranchesScope = true; }
    }
}
