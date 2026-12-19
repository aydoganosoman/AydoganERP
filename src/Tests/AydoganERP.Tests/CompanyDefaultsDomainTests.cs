using BuildingBlocks.Domain.Common;
using CompanySettings.Contracts;
using CompanySettings.Domain.Entities;

namespace AydoganERP.Tests;

public class CompanyDefaultsDomainTests
{
    [Fact]
    public void Standard_OpensWithTwentyPercentVatPiecesTryAndBasicScenario()
    {
        var defaults = CompanyDefaults.Standard();

        Assert.Equal(20m, defaults.VatRate);
        Assert.False(defaults.PriceIncludesVat);
        Assert.Equal("C62", defaults.UnitCode);
        Assert.Equal(CurrencyCode.Try, defaults.Currency);
        Assert.Equal(DefaultInvoiceScenario.Basic, defaults.InvoiceScenario);
        Assert.Null(defaults.SalesDueDays);
        Assert.True(defaults.StockFollowsDocuments);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(100, 365)]
    [InlineData(10, null)]
    public void Update_AcceptsTheEdgesOfEachRange(decimal vatRate, int? dueDays)
    {
        var defaults = new CompanyDefaults(Guid.NewGuid());

        defaults.Update(vatRate, true, " kgm ", CurrencyCode.Eur, DefaultInvoiceScenario.Commercial, dueDays);

        Assert.Equal(vatRate, defaults.VatRate);
        Assert.True(defaults.PriceIncludesVat);
        Assert.Equal("KGM", defaults.UnitCode);
        Assert.Equal(CurrencyCode.Eur, defaults.Currency);
        Assert.Equal(DefaultInvoiceScenario.Commercial, defaults.InvoiceScenario);
        Assert.Equal(dueDays, defaults.SalesDueDays);
    }

    [Theory]
    [InlineData(-0.01, 30)]
    [InlineData(100.01, 30)]
    [InlineData(20, -1)]
    [InlineData(20, 366)]
    public void Update_RejectsVatRateOrDueDaysOutOfRange(decimal vatRate, int dueDays)
    {
        var defaults = new CompanyDefaults(Guid.NewGuid());

        Assert.Throws<DomainException>(
            () => defaults.Update(vatRate, false, "C62", CurrencyCode.Try, DefaultInvoiceScenario.Basic, dueDays)
        );
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("C-62")]
    [InlineData("ABCDEFGHIJK")]
    public void Update_RejectsAMalformedUnitCode(string unitCode)
    {
        var defaults = new CompanyDefaults(Guid.NewGuid());

        Assert.Throws<DomainException>(
            () => defaults.Update(20, false, unitCode, CurrencyCode.Try, DefaultInvoiceScenario.Basic, null)
        );
    }

    [Fact]
    public void Update_RejectsAScenarioOtherThanBasicOrCommercial_AndAnUnknownCurrency()
    {
        var defaults = new CompanyDefaults(Guid.NewGuid());

        Assert.Throws<DomainException>(
            () => defaults.Update(20, false, "C62", CurrencyCode.Try, (DefaultInvoiceScenario)7, null)
        );
        Assert.Throws<DomainException>(
            () => defaults.Update(20, false, "C62", (CurrencyCode)9, DefaultInvoiceScenario.Basic, null)
        );
    }
}
