using Inventory.Barcodes;
using Inventory.Barcodes.Enums;

namespace AydoganERP.Tests.Barcodes;

public class BarcodeRulesTests
{
    [Theory]
    [InlineData(BarcodeType.Ean13, "4006381333931")]
    [InlineData(BarcodeType.Ean13, "5901234123457")]
    [InlineData(BarcodeType.Ean8, "96385074")]
    [InlineData(BarcodeType.UpcA, "036000291452")]
    [InlineData(BarcodeType.Itf14, "15400141288763")]
    [InlineData(BarcodeType.Code128, "ABC-abc 123")]
    [InlineData(BarcodeType.Code39, "CODE 39-$/+%.")]
    [InlineData(BarcodeType.QrCode, "https://example.com/ürün?id=1")]
    [InlineData(BarcodeType.DataMatrix, "SKU-0001")]
    public void Valid_values_pass(BarcodeType type, string value) => Assert.True(BarcodeRules.IsValid(type, value));

    [Fact]
    public void Wrong_check_digit_is_reported()
    {
        var result = BarcodeRules.Validate(BarcodeType.Ean13, "4006381333932");
        Assert.False(result.IsValid);
        Assert.Equal(BarcodeValidationError.InvalidCheckDigit, result.Error);
    }

    [Theory]
    [InlineData(BarcodeType.Ean13, "400638133393", BarcodeValidationError.InvalidLength)]
    [InlineData(BarcodeType.Ean13, "40063813339X1", BarcodeValidationError.InvalidCharacters)]
    [InlineData(BarcodeType.Ean8, "9638507", BarcodeValidationError.InvalidLength)]
    [InlineData(BarcodeType.UpcA, "036000291453", BarcodeValidationError.InvalidCheckDigit)]
    [InlineData(BarcodeType.Itf14, "15400141288764", BarcodeValidationError.InvalidCheckDigit)]
    [InlineData(BarcodeType.Code39, "lower", BarcodeValidationError.InvalidCharacters)]
    [InlineData(BarcodeType.Code39, "A*B", BarcodeValidationError.InvalidCharacters)]
    [InlineData(BarcodeType.Code128, "türkçe", BarcodeValidationError.InvalidCharacters)]
    [InlineData(BarcodeType.Code128, "", BarcodeValidationError.Empty)]
    [InlineData(BarcodeType.Ean13, null, BarcodeValidationError.Empty)]
    public void Invalid_values_report_the_reason(BarcodeType type, string? value, BarcodeValidationError expected)
    {
        var result = BarcodeRules.Validate(type, value);
        Assert.False(result.IsValid);
        Assert.Equal(expected, result.Error);
    }

    [Fact]
    public void Length_limits_are_enforced()
    {
        Assert.True(BarcodeRules.IsValid(BarcodeType.Code128, new string('A', BarcodeRules.MaxCode128Length)));
        Assert.False(BarcodeRules.IsValid(BarcodeType.Code128, new string('A', BarcodeRules.MaxCode128Length + 1)));
        Assert.False(BarcodeRules.IsValid(BarcodeType.Code39, new string('A', BarcodeRules.MaxCode39Length + 1)));
        Assert.False(BarcodeRules.IsValid(BarcodeType.QrCode, new string('A', BarcodeRules.MaxQrCodeLength + 1)));
        Assert.False(BarcodeRules.IsValid(BarcodeType.DataMatrix, new string('A', BarcodeRules.MaxDataMatrixLength + 1)));
    }

    [Theory]
    [InlineData(BarcodeType.Ean13, "400638133393", '1')]
    [InlineData(BarcodeType.Ean8, "9638507", '4')]
    [InlineData(BarcodeType.UpcA, "03600029145", '2')]
    [InlineData(BarcodeType.Itf14, "1540014128876", '3')]
    public void Check_digit_is_computed(BarcodeType type, string body, char expected)
    {
        Assert.Equal(expected, BarcodeRules.ComputeCheckDigit(type, body));
        Assert.Equal(body + expected, BarcodeRules.Complete(type, body));
    }

    [Fact]
    public void Types_without_check_digit_or_with_bad_body_are_rejected()
    {
        Assert.False(BarcodeRules.HasCheckDigit(BarcodeType.Code128));
        Assert.Throws<ArgumentException>(() => BarcodeRules.ComputeCheckDigit(BarcodeType.Code128, "123"));
        Assert.Throws<ArgumentException>(() => BarcodeRules.ComputeCheckDigit(BarcodeType.Ean13, "123"));
        Assert.False(BarcodeRules.TryComputeCheckDigit(BarcodeType.Ean13, "40063813339A", out _));
    }
}
