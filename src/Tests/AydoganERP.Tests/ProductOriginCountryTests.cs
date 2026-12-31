using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Inventory.Application.Common.Helpers;
using Inventory.Application.Features.Products.Commands.CreateProduct;
using Inventory.Application.Features.Products.Commands.UpdateProduct;
using Inventory.Application.Features.Products.Queries.ListProducts;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;
using Inventory.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using SystemReference.Contracts;
using SystemReference.Infrastructure.Data;
using SystemReference.Infrastructure.Data.Seed;
using SystemReference.Infrastructure.Services;

namespace AydoganERP.Tests;

public class ProductOriginCountryTests
{
    [Fact]
    public async Task CreateGoods_WithTurkishGs1BarcodeAndNoOrigin_AutoFillsTrTurkey()
    {
        await using var db = CreateInventoryDb();
        await using var sysDb = CreateSystemReferenceDb();
        var handler = new CreateProductCommandHandler(db, new StubTaxCodeDirectory(), new CountryDirectory(sysDb));

        var result = await handler.Handle(
            new CreateProductCommand("Türk Çayı", Sku: "SKU-TR-1", Barcode: "8690000000011"),
            CancellationToken.None
        );

        Assert.Equal("TR", result.OriginCountryCode);
        Assert.Equal("Türkiye", result.OriginCountryName);

        var saved = await db.Products.AsNoTracking().SingleAsync(p => p.Id == result.Id);
        Assert.Equal("TR", saved.OriginCountryCode);
        Assert.Equal("Türkiye", saved.OriginCountryName);
    }

    [Fact]
    public async Task CreateGoods_WithGermanBarcodeAndExplicitChinaOrigin_KeepsManualOverride()
    {
        await using var db = CreateInventoryDb();
        await using var sysDb = CreateSystemReferenceDb();
        var handler = new CreateProductCommandHandler(db, new StubTaxCodeDirectory(), new CountryDirectory(sysDb));

        var result = await handler.Handle(
            new CreateProductCommand("Matkap", Sku: "SKU-CN-1", Barcode: "4006381333931", OriginCountryCode: "cn"),
            CancellationToken.None
        );

        Assert.Equal("CN", result.OriginCountryCode);
        Assert.Equal("Çin", result.OriginCountryName);
    }

    [Fact]
    public async Task CreateGoods_WithInStoreBarcodeAndNoOrigin_FailsValidationWithTurkishMessage()
    {
        await using var db = CreateInventoryDb();
        await using var sysDb = CreateSystemReferenceDb();
        var handler = new CreateProductCommandHandler(db, new StubTaxCodeDirectory(), new CountryDirectory(sysDb));

        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            handler.Handle(new CreateProductCommand("Manav Ürünü", Sku: "SKU-INSTORE-1", Barcode: "2001234567890"), CancellationToken.None)
        );

        Assert.Contains(
            ex.Errors["OriginCountryCode"],
            msg => msg == OriginCountryResolver.RequiredOriginMessage
        );
    }

    [Fact]
    public async Task CreateGoods_WithNoBarcodeAndNoOrigin_FailsValidation()
    {
        await using var db = CreateInventoryDb();
        await using var sysDb = CreateSystemReferenceDb();
        var handler = new CreateProductCommandHandler(db, new StubTaxCodeDirectory(), new CountryDirectory(sysDb));

        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            handler.Handle(new CreateProductCommand("Barkodsuz Ürün", Sku: "SKU-NO-BC-1"), CancellationToken.None)
        );

        Assert.Contains(
            ex.Errors["OriginCountryCode"],
            msg => msg == OriginCountryResolver.RequiredOriginMessage
        );
    }

    [Fact]
    public async Task CreateGoods_WithInvalidExplicitOriginCode_FailsValidation()
    {
        await using var db = CreateInventoryDb();
        await using var sysDb = CreateSystemReferenceDb();
        var handler = new CreateProductCommandHandler(db, new StubTaxCodeDirectory(), new CountryDirectory(sysDb));

        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            handler.Handle(new CreateProductCommand("Ürün", Sku: "SKU-BAD-1", OriginCountryCode: "ZZ"), CancellationToken.None)
        );

        Assert.Contains(
            ex.Errors["OriginCountryCode"],
            msg => msg == OriginCountryResolver.InvalidCountryMessage
        );
    }

    [Fact]
    public async Task CreateGoods_PrefersPrimaryBarcode_AndFallsBackToSecondaryGs1Barcode()
    {
        await using var db = CreateInventoryDb();
        await using var sysDb = CreateSystemReferenceDb();
        var handler = new CreateProductCommandHandler(db, new StubTaxCodeDirectory(), new CountryDirectory(sysDb));

        var primaryWins = await handler.Handle(
            new CreateProductCommand(
                "Çok Barkodlu 1",
                Sku: "SKU-MULTI-1",
                Barcodes:
                [
                    new ProductBarcodeInput(null, "4006381333931", BarcodeSymbology.Ean13, IsPrimary: false),
                    new ProductBarcodeInput(null, "8690000000011", BarcodeSymbology.Ean13, IsPrimary: true),
                ]
            ),
            CancellationToken.None
        );
        Assert.Equal("TR", primaryWins.OriginCountryCode);
        Assert.Equal("Türkiye", primaryWins.OriginCountryName);

        var secondaryFallback = await handler.Handle(
            new CreateProductCommand(
                "Çok Barkodlu 2",
                Sku: "SKU-MULTI-2",
                Barcodes:
                [
                    new ProductBarcodeInput(null, "2001234567890", BarcodeSymbology.Ean13, IsPrimary: true),
                    new ProductBarcodeInput(null, "4006381333931", BarcodeSymbology.Ean13, IsPrimary: false),
                ]
            ),
            CancellationToken.None
        );
        Assert.Equal("DE", secondaryFallback.OriginCountryCode);
        Assert.Equal("Almanya", secondaryFallback.OriginCountryName);
    }

    [Fact]
    public async Task CreateService_WithNoOriginOrWithExplicitOrigin_SucceedsWithNullOrigin()
    {
        await using var db = CreateInventoryDb();
        await using var sysDb = CreateSystemReferenceDb();
        var handler = new CreateProductCommandHandler(db, new StubTaxCodeDirectory(), new CountryDirectory(sysDb));

        var service1 = await handler.Handle(
            new CreateProductCommand("Danışmanlık", Sku: "SRV-1", ProductType: ProductType.Service),
            CancellationToken.None
        );
        Assert.Null(service1.OriginCountryCode);
        Assert.Null(service1.OriginCountryName);

        var service2 = await handler.Handle(
            new CreateProductCommand("Eğitim", Sku: "SRV-2", ProductType: ProductType.Service, OriginCountryCode: "TR"),
            CancellationToken.None
        );
        Assert.Null(service2.OriginCountryCode);
        Assert.Null(service2.OriginCountryName);
    }

    [Fact]
    public async Task UpdateGoods_SupportsExplicitOverrideAndGs1AutoResolution_AndListFilterWorks()
    {
        await using var db = CreateInventoryDb();
        await using var sysDb = CreateSystemReferenceDb();
        var countryDirectory = new CountryDirectory(sysDb);
        var taxCodes = new StubTaxCodeDirectory();

        var create = new CreateProductCommandHandler(db, taxCodes, countryDirectory);
        var update = new UpdateProductCommandHandler(db, taxCodes, countryDirectory);
        var list = new ListProductsQueryHandler(db);

        var created = await create.Handle(
            new CreateProductCommand("Ürün", Sku: "SKU-UPD-1", Barcode: "8690000000011"),
            CancellationToken.None
        );
        Assert.Equal("TR", created.OriginCountryCode);

        // Explicit override to DE.
        var overridden = await update.Handle(
            new UpdateProductCommand(created.Id, "Ürün", Barcode: "8690000000011", OriginCountryCode: "DE"),
            CancellationToken.None
        );
        Assert.Equal("DE", overridden.OriginCountryCode);
        Assert.Equal("Almanya", overridden.OriginCountryName);

        // Auto-resolve from updated GS1 barcode (CN).
        var autoResolved = await update.Handle(
            new UpdateProductCommand(created.Id, "Ürün", Barcode: "6901234567890"),
            CancellationToken.None
        );
        Assert.Equal("CN", autoResolved.OriginCountryCode);
        Assert.Equal("Çin", autoResolved.OriginCountryName);

        // ListProducts filters by originCountryCode case-insensitively.
        var chinaOnly = await list.Handle(new ListProductsQuery(OriginCountryCode: "cn"), CancellationToken.None);
        Assert.Single(chinaOnly.Items);
        Assert.Equal(created.Id, chinaOnly.Items[0].Id);

        var trOnly = await list.Handle(new ListProductsQuery(OriginCountryCode: "TR"), CancellationToken.None);
        Assert.Empty(trOnly.Items);
    }

    [Fact]
    public void ProductDomain_EnforcesTwoLetterIsoOriginAndClearsForService()
    {
        Assert.Throws<DomainException>(() =>
            new Product(Guid.NewGuid(), "SKU-1", new ProductData("Ürün", OriginCountryCode: "TUR"))
        );
        Assert.Throws<DomainException>(() =>
            new Product(Guid.NewGuid(), "SKU-2", new ProductData("Ürün", OriginCountryCode: "T1"))
        );

        var service = new Product(
            Guid.NewGuid(),
            "SRV-1",
            new ProductData("Hizmet", ProductType: ProductType.Service, OriginCountryCode: "TUR", OriginCountryName: "Türkiye")
        );
        Assert.Null(service.OriginCountryCode);
        Assert.Null(service.OriginCountryName);

        var goods = new Product(
            Guid.NewGuid(),
            "SKU-3",
            new ProductData("Ürün", OriginCountryCode: " tr ", OriginCountryName: " Türkiye ")
        );
        Assert.Equal("TR", goods.OriginCountryCode);
        Assert.Equal("Türkiye", goods.OriginCountryName);

        goods.SetOriginCountry(null, "Türkiye");
        Assert.Null(goods.OriginCountryCode);
        Assert.Null(goods.OriginCountryName);
    }

    private static InventoryDbContext CreateInventoryDb() =>
        new(
            new DbContextOptionsBuilder<InventoryDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options,
            new FixedTenantContext()
        );

    private static SystemReferenceDbContext CreateSystemReferenceDb()
    {
        var db = new SystemReferenceDbContext(
            new DbContextOptionsBuilder<SystemReferenceDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options
        );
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
        public Task<string?> FindProblemAsync(
            IEnumerable<string?> exemptionCodes,
            IEnumerable<string?> withholdingCodes,
            CancellationToken cancellationToken = default
        ) => Task.FromResult<string?>(null);
    }
}
