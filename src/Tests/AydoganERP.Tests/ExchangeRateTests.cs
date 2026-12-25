using BuildingBlocks.Domain.Common;
using SystemReference.Domain.Entities;
using SystemReference.Infrastructure.Services;

namespace AydoganERP.Tests;

public class ExchangeRateTests
{
    private const string SampleTcmbXml = """
        <?xml version="1.0" encoding="UTF-8"?>
        <Tarih_Date Tarih="25.12.2026" Date="12/25/2026" Bulten_No="2026/245">
          <Currency CrossOrder="0" Kod="USD" CurrencyCode="USD">
            <Unit>1</Unit>
            <Isim>ABD DOLARI</Isim>
            <ForexBuying>35.1000</ForexBuying>
            <ForexSelling>35.1632</ForexSelling>
            <BanknoteBuying>35.0754</BanknoteBuying>
            <BanknoteSelling>35.2160</BanknoteSelling>
          </Currency>
          <Currency CrossOrder="1" Kod="JPY" CurrencyCode="JPY">
            <Unit>100</Unit>
            <Isim>JAPON YENI</Isim>
            <ForexBuying>22.4500</ForexBuying>
            <ForexSelling>22.5988</ForexSelling>
            <BanknoteBuying></BanknoteBuying>
            <BanknoteSelling></BanknoteSelling>
          </Currency>
          <Currency CrossOrder="2" Kod="XDR" CurrencyCode="XDR">
            <Unit>1</Unit>
            <ForexBuying></ForexBuying>
            <ForexSelling></ForexSelling>
          </Currency>
        </Tarih_Date>
        """;

    [Fact]
    public void TcmbXmlParser_ParsesRatesAndPerUnitValues()
    {
        var fetchedAt = new DateTime(2026, 12, 25, 13, 0, 0, DateTimeKind.Utc);
        var (rateDate, rates) = TcmbXmlParser.Parse(SampleTcmbXml, fetchedAt);

        Assert.Equal(new DateOnly(2026, 12, 25), rateDate);
        Assert.Equal(2, rates.Count);

        var usd = Assert.Single(rates, r => r.CurrencyCode == "USD");
        Assert.Equal(1, usd.Unit);
        Assert.Equal(35.1000m, usd.ForexBuying);
        Assert.Equal(35.1632m, usd.ForexSelling);
        Assert.Equal(35.1632m, usd.PerUnitForexSelling);
        Assert.Equal("TCMB", usd.Source);

        var jpy = Assert.Single(rates, r => r.CurrencyCode == "JPY");
        Assert.Equal(100, jpy.Unit);
        Assert.Equal(0.2245m, jpy.PerUnitForexBuying);
        Assert.Equal(0.225988m, jpy.PerUnitForexSelling);
        Assert.Null(jpy.BanknoteBuying);
        Assert.Null(jpy.PerUnitBanknoteSelling);
    }

    [Fact]
    public void TcmbXmlParser_FallsBackToTurkishDateAttribute()
    {
        const string xml = """
            <Tarih_Date Tarih="24.12.2026">
              <Currency CurrencyCode="EUR">
                <Unit>1</Unit>
                <ForexBuying>36.50</ForexBuying>
                <ForexSelling>36.57</ForexSelling>
              </Currency>
            </Tarih_Date>
            """;

        var (rateDate, rates) = TcmbXmlParser.Parse(xml, DateTime.UtcNow);
        Assert.Equal(new DateOnly(2026, 12, 24), rateDate);
        Assert.Single(rates);
    }

    [Fact]
    public void ExchangeRate_CreateAndUpdateRates_EnforcesInvariants()
    {
        var rate = ExchangeRate.Create(new DateOnly(2026, 12, 25), "eur", 1, 36.1m, 36.2m, null, null);
        Assert.Equal("EUR", rate.CurrencyCode);
        Assert.Equal(36.2m, rate.ForexSelling);

        var updatedAt = new DateTime(2026, 12, 25, 16, 0, 0, DateTimeKind.Utc);
        rate.UpdateRates(1, 36.3m, 36.4m, 36.25m, 36.5m, updatedAt);
        Assert.Equal(36.4m, rate.ForexSelling);
        Assert.Equal(36.5m, rate.BanknoteSelling);
        Assert.Equal(updatedAt, rate.FetchedAtUtc);

        Assert.Throws<DomainException>(() => ExchangeRate.Create(new DateOnly(2026, 12, 25), "USD", 0, 1m, 1m, null, null));
        Assert.Throws<DomainException>(() => ExchangeRate.Create(new DateOnly(2026, 12, 25), "USD", 1, -1m, 1m, null, null));
    }
}
