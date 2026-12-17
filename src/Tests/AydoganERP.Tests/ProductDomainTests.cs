using BuildingBlocks.Domain.Common;
using Inventory.Domain.Entities;

namespace AydoganERP.Tests;

public class ProductDomainTests
{
    private static Product Create(ProductData? data = null, string sku = "p-1", int stock = 0) =>
        new(Guid.NewGuid(), sku, data ?? new ProductData("Ürün"), stock);

    [Fact]
    public void New_UsesGibDefaults_AndNormalisesCodes()
    {
        var product = Create(new ProductData("  Vida  ", UnitCode: " kgm ", Gtip: "7318.15.00.00.00", Brand: " "), sku: " ab-1 ");

        Assert.Equal("AB-1", product.Sku);
        Assert.Equal("Vida", product.Name);
        Assert.Equal("KGM", product.UnitCode);
        Assert.Equal("731815000000", product.Gtip);
        Assert.Null(product.Brand);
        Assert.Equal(20, product.SalesVatRate);
        Assert.Equal(20, product.PurchaseVatRate);
        Assert.Equal(CurrencyCode.Try, product.Currency);
        Assert.True(product.IsActive);
    }

    [Fact]
    public void New_WithoutUnitCode_IsPiece()
    {
        Assert.Equal(Product.DefaultUnitCode, Create(new ProductData("Ürün", UnitCode: "")).UnitCode);
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -0.01)]
    public void NegativePrice_IsRejected(decimal purchase, decimal sales)
    {
        Assert.Throws<DomainException>(() => Create(new ProductData("Ürün", PurchasePrice: purchase, SalesPrice: sales)));
    }

    [Theory]
    [InlineData(-1, 20)]
    [InlineData(20, 101)]
    [InlineData(100.5, 0)]
    public void VatRateOutsideZeroToHundred_IsRejected(decimal purchaseVat, decimal salesVat)
    {
        Assert.Throws<DomainException>(
            () => Create(new ProductData("Ürün", PurchaseVatRate: purchaseVat, SalesVatRate: salesVat))
        );
    }

    [Fact]
    public void VatExemptionCode_OnlyWithZeroSalesVat()
    {
        Assert.Throws<DomainException>(() => Create(new ProductData("Ürün", SalesVatRate: 20, VatExemptionCode: "301")));

        var exempt = Create(new ProductData("Ürün", SalesVatRate: 0, VatExemptionCode: "301"));
        Assert.Equal("301", exempt.VatExemptionCode);
    }

    [Theory]
    [InlineData("30", null)]
    [InlineData("ABC", null)]
    [InlineData(null, "6011")]
    public void TaxCodes_MustBeThreeDigits(string? exemption, string? withholding)
    {
        Assert.Throws<DomainException>(
            () => Create(new ProductData("Ürün", SalesVatRate: 0, VatExemptionCode: exemption, WithholdingCode: withholding))
        );
    }

    [Theory]
    [InlineData("12345678901234")]
    [InlineData("84A1")]
    public void InvalidGtip_IsRejected(string gtip)
    {
        Assert.Throws<DomainException>(() => Create(new ProductData("Ürün", Gtip: gtip)));
    }

    [Fact]
    public void Service_CannotTrackSerialOrLot()
    {
        Assert.Throws<DomainException>(
            () => Create(new ProductData("Danışmanlık", ProductType: ProductType.Service, TrackSerial: true))
        );
        Assert.Throws<DomainException>(
            () => Create(new ProductData("Danışmanlık", ProductType: ProductType.Service, TrackLot: true))
        );
    }

    [Theory]
    [InlineData("", "SKU")]
    [InlineData("Ürün", " ")]
    public void EmptyNameOrSku_IsRejected(string name, string sku)
    {
        Assert.Throws<DomainException>(() => Create(new ProductData(name), sku));
    }

    [Fact]
    public void NegativeOpeningStock_IsRejected()
    {
        Assert.Throws<DomainException>(() => Create(stock: -1));
    }

    [Fact]
    public void Update_ReplacesCardFields_ButKeepsCodeAndStock()
    {
        var product = Create(sku: "K-1", stock: 5);

        product.Update(
            new ProductData(
                "Yeni ad",
                "LTR",
                SalesPrice: 12.5m,
                PurchasePrice: 8,
                Currency: CurrencyCode.Eur,
                PriceIncludesVat: true,
                SalesVatRate: 10,
                WithholdingCode: "601",
                TrackSerial: true
            )
        );

        Assert.Equal("K-1", product.Sku);
        Assert.Equal(5, product.StockQuantity);
        Assert.Equal("Yeni ad", product.Name);
        Assert.Equal("LTR", product.UnitCode);
        Assert.Equal(12.5m, product.SalesPrice);
        Assert.Equal(8, product.PurchasePrice);
        Assert.Equal(CurrencyCode.Eur, product.Currency);
        Assert.True(product.PriceIncludesVat);
        Assert.Equal(10, product.SalesVatRate);
        Assert.Equal("601", product.WithholdingCode);
        Assert.True(product.TrackSerial);
    }

    [Fact]
    public void UpdatePrice_RejectsNegative()
    {
        var product = Create();
        Assert.Throws<DomainException>(() => product.UpdatePrice(-5));
        product.UpdatePrice(7);
        Assert.Equal(7, product.SalesPrice);
    }
}
