using Inventory.Barcodes;
using Inventory.Barcodes.Enums;

namespace AydoganERP.Tests.Barcodes;

public class BarcodeGeneratorTests
{
    [Fact]
    public void Ean13_uses_internal_prefix_when_none_configured()
    {
        var value = BarcodeGenerator.Next(BarcodeType.Ean13, null, 1);
        Assert.Equal(13, value.Length);
        Assert.StartsWith("20", value);
        Assert.Equal("2000000000015", value);
        Assert.True(BarcodeRules.IsValid(BarcodeType.Ean13, value));
    }

    [Fact]
    public void Ean13_uses_company_prefix_and_pads_counter()
    {
        var value = BarcodeGenerator.Next(BarcodeType.Ean13, "869123", 42);
        Assert.StartsWith("869123000042", value);
        Assert.True(BarcodeRules.IsValid(BarcodeType.Ean13, value));
    }

    [Theory]
    [InlineData(BarcodeType.Ean13)]
    [InlineData(BarcodeType.Ean8)]
    [InlineData(BarcodeType.UpcA)]
    [InlineData(BarcodeType.Itf14)]
    [InlineData(BarcodeType.Code128)]
    [InlineData(BarcodeType.Code39)]
    [InlineData(BarcodeType.QrCode)]
    [InlineData(BarcodeType.DataMatrix)]
    public void Generated_values_are_always_valid(BarcodeType type)
    {
        foreach (var counter in new long[] { 0, 1, 7, 99, 12345 })
            Assert.True(BarcodeRules.IsValid(type, BarcodeGenerator.Next(type, null, counter)), $"{type} {counter}");
    }

    [Fact]
    public void Ean8_and_upca_have_the_right_length()
    {
        Assert.Equal(8, BarcodeGenerator.Next(BarcodeType.Ean8, null, 5).Length);
        Assert.Equal(12, BarcodeGenerator.Next(BarcodeType.UpcA, null, 5).Length);
        Assert.StartsWith("4", BarcodeGenerator.Next(BarcodeType.UpcA, null, 5));
    }

    [Fact]
    public void Itf14_is_indicator_plus_ean13_body_plus_check()
    {
        var value = BarcodeGenerator.Next(BarcodeType.Itf14, "869123", 42, cartonIndicator: 2);
        Assert.Equal(14, value.Length);
        Assert.StartsWith("2869123000042", value);
        Assert.True(BarcodeRules.IsValid(BarcodeType.Itf14, value));
    }

    [Fact]
    public void Carton_number_is_derived_from_an_existing_ean13()
    {
        // GS1 example: GTIN-13 4006381333931 in a carton with indicator 1.
        var carton = BarcodeGenerator.CartonFromEan13("4006381333931");
        Assert.Equal("14006381333938", carton);
        Assert.True(BarcodeRules.IsValid(BarcodeType.Itf14, carton));
        Assert.Throws<ArgumentException>(() => BarcodeGenerator.CartonFromEan13("4006381333932"));
    }

    [Fact]
    public void Text_types_combine_prefix_and_zero_padded_counter()
    {
        Assert.Equal("SKU00000042", BarcodeGenerator.Next(BarcodeType.Code128, "SKU", 42));
        Assert.Equal("SKU00000042", BarcodeGenerator.Next(BarcodeType.Code39, "sku", 42));
        Assert.Equal("00000007", BarcodeGenerator.Next(BarcodeType.QrCode, null, 7));
    }

    [Fact]
    public void Bad_input_is_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => BarcodeGenerator.Next(BarcodeType.Ean13, null, -1));
        Assert.Throws<ArgumentException>(() => BarcodeGenerator.Next(BarcodeType.Ean13, "12AB", 1));
        Assert.Throws<ArgumentException>(() => BarcodeGenerator.Next(BarcodeType.Ean13, "123456789012", 1));
        Assert.Throws<InvalidOperationException>(() => BarcodeGenerator.Next(BarcodeType.Ean8, "2", 1_000_000));
        Assert.Throws<ArgumentException>(() => BarcodeGenerator.Next(BarcodeType.Code39, "a*b", 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => BarcodeGenerator.Next(BarcodeType.Itf14, null, 1, cartonIndicator: 10));
    }
}
