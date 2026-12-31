using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Customers.Application.Features.Customers.Dtos;
using Customers.Domain.Entities;
using Customers.Domain.Enums;
using Customers.Domain.ValueObjects;
using Inventory.Application.Features.Brands.Commands.CreateBrand;
using Inventory.Application.Features.Brands.Commands.DeleteBrand;
using Inventory.Application.Features.Brands.Commands.UpdateBrand;
using Inventory.Application.Features.Brands.Queries.ListBrands;
using Inventory.Application.Features.PriceLists.Commands.CreatePriceList;
using Inventory.Application.Features.PriceLists.Commands.DeletePriceList;
using Inventory.Application.Features.PriceLists.Commands.UpdatePriceList;
using Inventory.Application.Features.PriceLists.Queries.ListPriceLists;
using Inventory.Application.Features.Products.Commands.CreateProduct;
using Inventory.Application.Features.Products.Commands.UpdateProduct;
using Inventory.Application.Features.Products.Queries.ListProducts;
using Inventory.Application.Features.Products.Queries.LookupProducts;
using Inventory.Application.Features.Products.Queries.ScanProduct;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;
using Inventory.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using SystemReference.Contracts;
using SystemReference.Infrastructure.Data;
using SystemReference.Infrastructure.Data.Seed;
using SystemReference.Infrastructure.Services;

namespace AydoganERP.Tests;

public class Phase4RequirementsTests
{
    [Fact]
    public async Task Brands_CrudFiltersSortingAndDeleteClearsProductBrandId()
    {
        var tenant = new FixedTenantContext();
        await using var db = CreateInventoryDb(tenant);

        var create = new CreateBrandCommandHandler(db);
        var faber = await create.Handle(new CreateBrandCommand("Faber-Castell", "fbc"), CancellationToken.None);
        var rotring = await create.Handle(new CreateBrandCommand("Rotring", "rtr", IsActive: false), CancellationToken.None);
        Assert.Equal("FBC", faber.Code);

        // Duplicate name (case-insensitive) and duplicate code rejected.
        await Assert.ThrowsAsync<DomainException>(() =>
            create.Handle(new CreateBrandCommand("faber-castell"), CancellationToken.None));
        await Assert.ThrowsAsync<DomainException>(() =>
            create.Handle(new CreateBrandCommand("Diğer", "FBC"), CancellationToken.None));

        var update = new UpdateBrandCommandHandler(db);
        var updated = await update.Handle(new UpdateBrandCommand(faber.Id, "Faber", "FBR", true), CancellationToken.None);
        Assert.Equal("Faber", updated.Name);
        Assert.Equal("FBR", updated.Code);

        var list = new ListBrandsQueryHandler(db);
        var active = await list.Handle(new ListBrandsQuery(IsActive: true), CancellationToken.None);
        Assert.Single(active);
        Assert.Equal(faber.Id, active[0].Id);

        var byQuery = await list.Handle(new ListBrandsQuery(Q: "rtr"), CancellationToken.None);
        Assert.Single(byQuery);
        Assert.Equal(rotring.Id, byQuery[0].Id);

        var desc = await list.Handle(new ListBrandsQuery(SortDesc: true), CancellationToken.None);
        Assert.Equal(["Rotring", "Faber"], desc.Select(b => b.Name).ToArray());

        var product = new Product(Guid.NewGuid(), "SKU-B1", new ProductData("Kalem", Brand: "Faber", BrandId: faber.Id));
        db.Products.Add(product);
        await db.SaveChangesAsync();

        var delete = new DeleteBrandCommandHandler(db);
        await delete.Handle(new DeleteBrandCommand(faber.Id), CancellationToken.None);

        var reloaded = await db.Products.AsNoTracking().SingleAsync(p => p.Id == product.Id);
        Assert.Null(reloaded.BrandId);
        Assert.Equal("Faber", reloaded.Brand);
    }

    [Fact]
    public async Task PriceLists_CrudEnforcesSingleDefault_AndDeleteDetachesProductPrices()
    {
        var tenant = new FixedTenantContext();
        await using var db = CreateInventoryDb(tenant);

        var create = new CreatePriceListCommandHandler(db);
        var retail = await create.Handle(new CreatePriceListCommand("prk", "Perakende", PriceDirection.Sales, "TRY", true, true, true, 1), CancellationToken.None);
        var wholesale = await create.Handle(new CreatePriceListCommand("tpt", "Toptan", PriceDirection.Sales, "TRY", false, true, true, 2), CancellationToken.None);
        var purchaseUsd = await create.Handle(new CreatePriceListCommand("als", "Alış USD", PriceDirection.Purchase, "USD", false, true, true, 3), CancellationToken.None);

        Assert.Equal("PRK", retail.Code);
        Assert.False((await db.PriceLists.FindAsync(retail.Id))!.IsDefault);
        Assert.True((await db.PriceLists.FindAsync(wholesale.Id))!.IsDefault);
        Assert.True((await db.PriceLists.FindAsync(purchaseUsd.Id))!.IsDefault);

        // Duplicate code & passive default rejected.
        await Assert.ThrowsAsync<DomainException>(() =>
            create.Handle(new CreatePriceListCommand("PRK", "Tekrar"), CancellationToken.None));
        await Assert.ThrowsAsync<DomainException>(() =>
            create.Handle(new CreatePriceListCommand("PAS", "Pasif", IsDefault: true, IsActive: false), CancellationToken.None));

        var update = new UpdatePriceListCommandHandler(db);
        await update.Handle(new UpdatePriceListCommand(retail.Id, "PRK", "Perakende Liste", PriceDirection.Sales, "TRY", true, true, true, 0), CancellationToken.None);
        Assert.True((await db.PriceLists.FindAsync(retail.Id))!.IsDefault);
        Assert.False((await db.PriceLists.FindAsync(wholesale.Id))!.IsDefault);

        var list = new ListPriceListsQueryHandler(db);
        var salesOnly = await list.Handle(new ListPriceListsQuery(Direction: PriceDirection.Sales, Currency: "TRY", SortBy: "sortOrder"), CancellationToken.None);
        Assert.Equal(["PRK", "TPT"], salesOnly.Select(p => p.Code).ToArray());

        var byNameDesc = await list.Handle(new ListPriceListsQuery(SortBy: "name", SortDesc: true), CancellationToken.None);
        Assert.Equal("TPT", byNameDesc[0].Code);

        // Attach a product price pointing to wholesale, then delete wholesale -> price row stays with PriceListId = null.
        await using var sysDb = CreateSystemReferenceDb();
        var countryDirectory = new CountryDirectory(sysDb);
        var prodHandler = new CreateProductCommandHandler(db, new StubTaxCodeDirectory(), countryDirectory);
        var product = await prodHandler.Handle(new CreateProductCommand(
            "Ürün 1",
            Sku: "SKU-PL-1",
            Prices: [new ProductPriceInput(null, null, null, wholesale.Id, null, Amount: 120m, IsDefault: true)],
            OriginCountryCode: "TR"),
            CancellationToken.None);
        Assert.NotNull(product.Prices);
        var priceId = Assert.Single(product.Prices!).Id;
        Assert.Equal("Toptan", product.Prices![0].PriceName);

        var delete = new DeletePriceListCommandHandler(db);
        await delete.Handle(new DeletePriceListCommand(wholesale.Id), CancellationToken.None);

        var detachedPrice = await db.ProductPrices.AsNoTracking().SingleAsync(p => p.Id == priceId);
        Assert.Null(detachedPrice.PriceListId);
        Assert.Equal("Toptan", detachedPrice.PriceName);
        Assert.Equal(120m, detachedPrice.Amount);
    }

    [Fact]
    public async Task Products_BrandIdAndPerUnitPrices_WorkAcrossCreateUpdateLookupAndScan()
    {
        var tenant = new FixedTenantContext();
        await using var db = CreateInventoryDb(tenant);
        var taxCodes = new StubTaxCodeDirectory();

        var brand = Brand.Create("Bosch", "BSH");
        var retailList = PriceList.Create("PRK", "Perakende", PriceDirection.Sales, "TRY", priceIncludesVat: true, isDefault: true);
        var dealerList = PriceList.Create("BYI", "Bayi", PriceDirection.Sales, "USD", priceIncludesVat: false);
        var buyList = PriceList.Create("ALS", "Alış", PriceDirection.Purchase, "TRY", priceIncludesVat: false);
        db.Brands.Add(brand);
        db.PriceLists.AddRange(retailList, dealerList, buyList);
        await db.SaveChangesAsync();

        var boxUnitId = Guid.NewGuid();
        await using var sysDb = CreateSystemReferenceDb();
        var countryDirectory = new CountryDirectory(sysDb);
        var create = new CreateProductCommandHandler(db, taxCodes, countryDirectory);
        var created = await create.Handle(new CreateProductCommand(
            "Matkap",
            Sku: "SKU-M1",
            UnitCode: "C62",
            SalesPrice: 1000m,
            PurchasePrice: 700m,
            Barcode: "8690000000011",
            BrandId: brand.Id,
            Units: [new ProductUnitInput(boxUnitId, "BX", 6m, 5500m, 4000m)],
            Prices:
            [
                new ProductPriceInput(null, null, null, retailList.Id, null, Amount: 1000m, IsDefault: true),
                new ProductPriceInput(null, null, "C62", dealerList.Id, "Bayi Özel", Amount: 25m, IsDefault: true),
                new ProductPriceInput(null, boxUnitId, null, retailList.Id, "Koli Perakende", Amount: 5400m, IsDefault: true, MinQuantity: 2m),
                new ProductPriceInput(null, boxUnitId, null, buyList.Id, null, Amount: 3900m)
            ]),
            CancellationToken.None);

        Assert.Equal(brand.Id, created.BrandId);
        Assert.Equal("Bosch", created.Brand);
        Assert.Equal(4, created.Prices!.Count);
        Assert.Equal(2, created.Units.Single().Prices!.Count);

        // ListProducts filters by BrandId.
        var listHandler = new ListProductsQueryHandler(db);
        var byBrand = await listHandler.Handle(new ListProductsQuery(BrandId: brand.Id), CancellationToken.None);
        Assert.Single(byBrand.Items);
        Assert.Equal(4, byBrand.Items[0].Prices!.Count);

        // LookupProducts groups prices per unit and supports optional priceListId/direction/currency filters.
        var lookupHandler = new LookupProductsQueryHandler(db);
        var lookupAll = await lookupHandler.Handle(new LookupProductsQuery("Matkap"), CancellationToken.None);
        Assert.Single(lookupAll);
        Assert.Equal(4, lookupAll[0].Prices!.Count);
        Assert.Equal(2, lookupAll[0].Units.First(u => u.UnitCode == "C62").Prices!.Count);
        Assert.Equal(2, lookupAll[0].Units.First(u => u.UnitCode == "BX").Prices!.Count);

        var lookupDealer = await lookupHandler.Handle(new LookupProductsQuery("Matkap", PriceListId: dealerList.Id, Direction: PriceDirection.Sales, Currency: "usd"), CancellationToken.None);
        Assert.Single(lookupDealer[0].Prices!);
        Assert.Equal("Bayi Özel", lookupDealer[0].Prices![0].PriceName);

        // ScanProduct returns prices.
        var scanHandler = new ScanProductQueryHandler(db);
        var scanned = await scanHandler.Handle(new ScanProductQuery("8690000000011"), CancellationToken.None);
        Assert.Equal(4, scanned.Prices!.Count);

        // Validation guards: duplicate default per (UnitCode, Direction, Currency) and ValidTo < ValidFrom.
        var update = new UpdateProductCommandHandler(db, taxCodes, countryDirectory);
        await Assert.ThrowsAsync<DomainException>(() => update.Handle(new UpdateProductCommand(
            created.Id,
            "Matkap",
            Prices:
            [
                new ProductPriceInput(null, null, "C62", retailList.Id, "A", Amount: 100m, IsDefault: true),
                new ProductPriceInput(null, null, "C62", null, "B", Direction: PriceDirection.Sales, Currency: "TRY", Amount: 90m, IsDefault: true)
            ]), CancellationToken.None));

        await Assert.ThrowsAsync<DomainException>(() => update.Handle(new UpdateProductCommand(
            created.Id,
            "Matkap",
            Prices:
            [
                new ProductPriceInput(null, null, "C62", null, "Tarih Hatası", Amount: 100m, ValidFrom: new DateOnly(2026, 12, 31), ValidTo: new DateOnly(2026, 12, 1))
            ]), CancellationToken.None));

        // Simulate transaction rollback for the rejected updates above (InMemory keeps tracked mutations).
        db.ChangeTracker.Clear();

        // Removing the BX unit cascades removal of BX prices.
        var updated = await update.Handle(new UpdateProductCommand(
            created.Id,
            "Matkap Pro",
            BrandId: brand.Id,
            Units: [],
            Prices: created.Prices.Where(p => p.UnitId is null).Select(p => new ProductPriceInput(p.Id, null, p.UnitCode, p.PriceListId, p.PriceName, p.Direction, p.Amount, p.Currency, p.PriceIncludesVat, p.IsDefault, p.MinQuantity, p.ValidFrom, p.ValidTo)).ToList()),
            CancellationToken.None);
        Assert.Empty(updated.Units);
        Assert.Equal(2, updated.Prices!.Count);
    }

    [Fact]
    public void Customer_SetPriceList_MapsThroughCustomerDto()
    {
        var priceListId = Guid.NewGuid();
        var customer = new Customer(
            Guid.NewGuid(),
            "C-PL-1",
            "Örnek A.Ş.",
            null,
            null,
            CustomerType.Customer,
            PartyType.Entity,
            TaxInfo.Empty,
            ContactInfo.Empty,
            Address.Empty);

        Assert.Null(customer.PriceListId);
        customer.SetPriceList(priceListId);
        Assert.Equal(priceListId, CustomerDto.From(customer).PriceListId);

        customer.SetPriceList(Guid.Empty);
        Assert.Null(customer.PriceListId);
    }

    private static InventoryDbContext CreateInventoryDb(ITenantContext tenant) =>
        new(new DbContextOptionsBuilder<InventoryDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options, tenant);

    private static SystemReferenceDbContext CreateSystemReferenceDb()
    {
        var db = new SystemReferenceDbContext(
            new DbContextOptionsBuilder<SystemReferenceDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Countries.AddRange(CountrySeed.All());
        db.Gs1CountryPrefixes.AddRange(Gs1CountryPrefixSeed.All());
        db.SaveChanges();
        return db;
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

    private sealed class StubTaxCodeDirectory : ITaxCodeDirectory
    {
        public Task<string?> FindProblemAsync(IEnumerable<string?> exemptionCodes, IEnumerable<string?> withholdingCodes, CancellationToken cancellationToken = default) =>
            Task.FromResult<string?>(null);
    }
}
