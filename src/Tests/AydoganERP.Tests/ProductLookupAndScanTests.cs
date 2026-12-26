using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Domain.Interfaces;
using Inventory.Application.Features.Products.Dtos;
using Inventory.Application.Features.Products.Queries.LookupProducts;
using Inventory.Application.Features.Products.Queries.ScanProduct;
using Inventory.Domain.Entities;
using Inventory.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Inventory.Domain.Enums;

namespace AydoganERP.Tests;

public class ProductLookupAndScanTests
{
    private sealed class TestTenantContext(Guid tenantId, Guid companyId) : ITenantContext
    {
        public Guid? TenantId { get; private set; } = tenantId;
        public Guid? CompanyId { get; private set; } = companyId;
        public Guid? BranchId { get; private set; }
        public bool IsAllBranchesScope { get; private set; } = true;
        public void SetTenant(Guid tenantId) => TenantId = tenantId;
        public void SetCompany(Guid companyId) => CompanyId = companyId;
        public void SetBranch(Guid branchId) { BranchId = branchId; IsAllBranchesScope = false; }
        public void SetAllBranchesScope() { BranchId = null; IsAllBranchesScope = true; }
    }

    private static InventoryDbContext CreateDbContext()
    {
        var tenantId = Guid.NewGuid();
        var options = new DbContextOptionsBuilder<InventoryDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new InventoryDbContext(options, new TestTenantContext(tenantId, tenantId));
    }

    private static Product CreateProductWithMultiBarcodes()
    {
        var product = new Product(
            Guid.NewGuid(),
            "SKU-001",
            new ProductData("Çay 1 Kg", UnitCode: "C62", SalesPrice: 120m, PurchasePrice: 90m),
            stockQuantity: 42.5m
        );
        var boxId = Guid.NewGuid();
        var packId = Guid.NewGuid();
        product.ReplaceUnits([
            new ProductUnitInput(packId, "PA", 6m, 690m, 510m),
            new ProductUnitInput(boxId, "BX", 24m, 2600m, 1950m),
        ]);
        product.ReplaceBarcodes([
            new ProductBarcodeInput(null, "8690000000028", BarcodeSymbology.Ean13, false),
            new ProductBarcodeInput(null, "8690000000011", BarcodeSymbology.Ean13, true),
            new ProductBarcodeInput(boxId, "18690000000018", BarcodeSymbology.Itf14, true),
            new ProductBarcodeInput(packId, "28690000000015", BarcodeSymbology.Itf14, true),
            new ProductBarcodeInput(packId, "28690000000022", BarcodeSymbology.Code128, false),
        ]);
        return product;
    }

    [Fact]
    public async Task LookupProducts_ReturnsAllBarcodesOrderedByPrimaryDescThenValueAsc_WithMappedUnitCodes()
    {
        await using var db = CreateDbContext();
        var active = CreateProductWithMultiBarcodes();
        var inactive = new Product(Guid.NewGuid(), "SKU-999", new ProductData("Pasif Ürün"));
        inactive.SetActive(false);
        db.Products.AddRange(active, inactive);
        await db.SaveChangesAsync();

        var handler = new LookupProductsQueryHandler(db);
        var results = await handler.Handle(new LookupProductsQuery("SKU-001"), CancellationToken.None);

        var dto = Assert.Single(results);
        Assert.Equal(active.Id, dto.Id);
        Assert.Equal("8690000000011", dto.Barcode);
        Assert.Equal(42.5m, dto.StockQuantity);
        Assert.Equal("C62", dto.UnitCode);
        Assert.Equal(["C62", "PA", "BX"], dto.Units.Select(u => u.UnitCode));
        Assert.Equal(
            [
                new ProductBarcodeLookupDto("18690000000018", "BX", true),
                new ProductBarcodeLookupDto("28690000000015", "PA", true),
                new ProductBarcodeLookupDto("8690000000011", "C62", true),
                new ProductBarcodeLookupDto("28690000000022", "PA", false),
                new ProductBarcodeLookupDto("8690000000028", "C62", false),
            ],
            dto.Barcodes
        );
    }

    [Fact]
    public async Task ScanProduct_WithUnitBarcode_SwitchesTopLevelUnitAndPrices_AndReturnsAllBarcodes()
    {
        await using var db = CreateDbContext();
        var product = CreateProductWithMultiBarcodes();
        db.Products.Add(product);
        await db.SaveChangesAsync();

        var handler = new ScanProductQueryHandler(db);
        var dto = await handler.Handle(new ScanProductQuery(" 18690000000018 "), CancellationToken.None);

        Assert.Equal(product.Id, dto.Id);
        Assert.Equal("18690000000018", dto.Barcode);
        Assert.Equal("BX", dto.UnitCode);
        Assert.Equal(2600m, dto.SalesPrice);
        Assert.Equal(1950m, dto.PurchasePrice);
        Assert.Equal(42.5m, dto.StockQuantity);
        Assert.Equal(
            [
                new ProductBarcodeLookupDto("18690000000018", "BX", true),
                new ProductBarcodeLookupDto("28690000000015", "PA", true),
                new ProductBarcodeLookupDto("8690000000011", "C62", true),
                new ProductBarcodeLookupDto("28690000000022", "PA", false),
                new ProductBarcodeLookupDto("8690000000028", "C62", false),
            ],
            dto.Barcodes
        );
    }

    [Fact]
    public async Task ScanProduct_WithBaseSecondaryBarcode_KeepsBaseUnitAndReturnsMatchedBarcode()
    {
        await using var db = CreateDbContext();
        var product = CreateProductWithMultiBarcodes();
        db.Products.Add(product);
        await db.SaveChangesAsync();

        var handler = new ScanProductQueryHandler(db);
        var dto = await handler.Handle(new ScanProductQuery("8690000000028"), CancellationToken.None);

        Assert.Equal("8690000000028", dto.Barcode);
        Assert.Equal("C62", dto.UnitCode);
        Assert.Equal(120m, dto.SalesPrice);
        Assert.Equal(90m, dto.PurchasePrice);
        Assert.Equal(5, dto.Barcodes.Count);
    }

    [Fact]
    public async Task ScanProduct_UnknownBarcode_ThrowsNotFound()
    {
        await using var db = CreateDbContext();
        var handler = new ScanProductQueryHandler(db);

        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(new ScanProductQuery("NOPE"), CancellationToken.None));
    }
}
