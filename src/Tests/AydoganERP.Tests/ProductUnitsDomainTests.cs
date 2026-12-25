using BuildingBlocks.Domain.Common;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;

namespace AydoganERP.Tests;

public class ProductUnitsDomainTests
{
    private static Product Create(string unitCode = "C62") => new(Guid.NewGuid(), "P-1", new ProductData("Ürün", UnitCode: unitCode));

    private static ProductUnitInput Carton(Guid? id = null, decimal multiplier = 12, decimal price = 100) =>
        new(id ?? Guid.NewGuid(), "bx", multiplier, price, 80);

    [Fact]
    public void Units_AreAddedUpdatedAndRemoved_ByTheirIds()
    {
        var product = Create();
        var carton = Carton();
        var pack = new ProductUnitInput(Guid.NewGuid(), "PA", 6, 55, 40);

        product.ReplaceUnits([carton, pack]);
        Assert.Equal(["BX", "PA"], product.Units.Select(u => u.UnitCode));

        product.ReplaceUnits([carton with { Multiplier = 24, SalesPrice = 190 }]);
        var kept = Assert.Single(product.Units);
        Assert.Equal(carton.Id, kept.Id);
        Assert.Equal(24, kept.Multiplier);
        Assert.Equal(190, kept.SalesPrice);
    }

    [Theory]
    [InlineData("C62")] // the base unit itself
    [InlineData("c62")]
    public void Unit_RepeatingTheBaseUnit_IsRefused(string code)
    {
        var product = Create();
        Assert.Throws<DomainException>(() => product.ReplaceUnits([Carton() with { UnitCode = code }]));
    }

    [Fact]
    public void Units_RepeatingACode_OrWithBadNumbers_AreRefused()
    {
        var product = Create();
        Assert.Throws<DomainException>(() => product.ReplaceUnits([Carton(), Carton()]));
        Assert.Throws<DomainException>(() => product.ReplaceUnits([Carton(multiplier: 0)]));
        Assert.Throws<DomainException>(() => product.ReplaceUnits([Carton(price: -1)]));
        Assert.Throws<DomainException>(() => product.ReplaceUnits([Carton() with { UnitCode = "bad code" }]));
    }

    [Fact]
    public void Barcodes_OfEachUnit_GetOnePrimary_TheFirstWhenNoneIsMarked()
    {
        var product = Create();
        var carton = Carton();
        product.ReplaceUnits([carton]);

        product.ReplaceBarcodes([
            new(null, "8690000000011", BarcodeSymbology.Ean13, false),
            new(null, "SUPPLIER-1", BarcodeSymbology.Other, false),
            new(carton.Id, "18690000000018", BarcodeSymbology.Itf14, false)
        ]);

        Assert.Equal("8690000000011", product.Barcode);
        Assert.Equal(["8690000000011", "18690000000018"], product.Barcodes.Where(b => b.IsPrimary).Select(b => b.Value));
        Assert.Equal(1, product.Barcodes.Count(b => b.ProductUnitId == carton.Id));
    }

    [Fact]
    public void Barcodes_AreUpdatedInPlace_WhenTheirValueIsKept()
    {
        var product = Create();
        product.ReplaceBarcodes([new(null, "ABC123", BarcodeSymbology.Other, true)]);
        var id = product.Barcodes.Single().Id;

        product.ReplaceBarcodes([new(null, "abc123", BarcodeSymbology.Code128, true), new(null, "XYZ", BarcodeSymbology.Code39, false)]);

        Assert.Equal(2, product.Barcodes.Count);
        Assert.Equal(BarcodeSymbology.Code128, product.Barcodes.Single(b => b.Id == id).Symbology);
    }

    [Fact]
    public void Barcodes_RepeatedTwoPrimariesOrOfAnUnknownUnit_AreRefused()
    {
        var product = Create();
        Assert.Throws<DomainException>(() => product.ReplaceBarcodes([new(null, "A", BarcodeSymbology.Other, true), new(null, "a", BarcodeSymbology.Other, false)]));
        Assert.Throws<DomainException>(() => product.ReplaceBarcodes([new(null, "A", BarcodeSymbology.Other, true), new(null, "B", BarcodeSymbology.Other, true)]));
        Assert.Throws<DomainException>(() => product.ReplaceBarcodes([new(Guid.NewGuid(), "A", BarcodeSymbology.Other, true)]));
        Assert.Throws<DomainException>(() => product.ReplaceBarcodes([new(null, "has space", BarcodeSymbology.Other, true)]));
        Assert.Throws<DomainException>(() => product.ReplaceBarcodes([new(null, new string('9', Product.MaxBarcodeLength + 1), BarcodeSymbology.Other, true)]));
    }

    [Fact]
    public void RemovingAUnit_RemovesItsBarcodes()
    {
        var product = Create();
        var carton = Carton();
        product.ReplaceUnits([carton]);
        product.ReplaceBarcodes([new(null, "A", BarcodeSymbology.Other, true), new(carton.Id, "B", BarcodeSymbology.Other, true)]);

        product.ReplaceUnits([]);

        Assert.Equal("A", Assert.Single(product.Barcodes).Value);
    }

    [Fact]
    public void ThePlainBarcode_SetsOnlyTheBaseUnit_AndNullClearsIt()
    {
        var product = Create();
        var carton = Carton();
        product.ReplaceUnits([carton]);
        product.ReplaceBarcodes([new(carton.Id, "CARTON", BarcodeSymbology.Other, true)]);

        product.ApplyUnitsAndBarcodes(null, null, "PIECE");
        Assert.Equal("PIECE", product.Barcode);
        Assert.Contains(product.Barcodes, b => b.Value == "CARTON");

        product.ApplyUnitsAndBarcodes(null, null, null);
        Assert.Null(product.Barcode);
        Assert.Contains(product.Barcodes, b => b.Value == "CARTON");
    }

    [Fact]
    public void ASaveWithUnitsButNoBarcodes_KeepsTheBarcodesItHas()
    {
        var product = Create();
        product.ReplaceBarcodes([new(null, "KEEP", BarcodeSymbology.Other, true)]);

        product.ApplyUnitsAndBarcodes([Carton()], null, null);

        Assert.Equal("KEEP", product.Barcode);
    }

    [Fact]
    public void FindUnit_ReturnsNullForTheBaseUnit_TheUnitForItsCode_AndRefusesAnUnknownCode()
    {
        var product = Create();
        var carton = Carton();
        product.ReplaceUnits([carton]);

        Assert.Null(product.FindUnit(null));
        Assert.Null(product.FindUnit(" c62 "));
        Assert.Equal(carton.Id, product.FindUnit("bx")!.Id);
        Assert.Throws<DomainException>(() => product.FindUnit("XX"));
    }

    [Fact]
    public void Stock_AllowsFractions_AndMayGoBelowZero()
    {
        var product = Create();

        product.AdjustStock(2.5m);
        product.AdjustStock(-0.25m);

        Assert.Equal(2.25m, product.StockQuantity);

        // A shortage is shown, not refused: goods are often sold before the purchase is booked.
        product.AdjustStock(-2.5m);
        Assert.Equal(-0.25m, product.StockQuantity);
    }
}
