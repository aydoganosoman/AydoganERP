using BuildingBlocks.Domain.Common;
using CompanySettings.Contracts;
using CompanySettings.Domain.Entities;

namespace CompanySettings.Application.Features.Defaults.Dtos;

public record CompanyDefaultsDto(
    decimal DefaultVatRate,
    bool DefaultPriceIncludesVat,
    string DefaultUnitCode,
    CurrencyCode DefaultCurrency,
    DefaultInvoiceScenario DefaultInvoiceScenario,
    int? DefaultSalesDueDays,
    bool StockFollowsDocuments,
    string? Ean13Prefix)
{
    public static CompanyDefaultsDto From(CompanyDefaults d) =>
        new(d.VatRate, d.PriceIncludesVat, d.UnitCode, d.Currency, d.InvoiceScenario, d.SalesDueDays, d.StockFollowsDocuments, d.Ean13Prefix);
}
