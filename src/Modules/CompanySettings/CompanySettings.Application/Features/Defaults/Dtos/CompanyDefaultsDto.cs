using CompanySettings.Contracts;
using CompanySettings.Domain.Entities;
using CompanySettings.Contracts.Enums;

namespace CompanySettings.Application.Features.Defaults.Dtos;

public record CompanyDefaultsDto(
    decimal DefaultVatRate,
    bool DefaultPriceIncludesVat,
    string DefaultUnitCode,
    string DefaultCurrency,
    DefaultInvoiceScenario DefaultInvoiceScenario,
    int? DefaultSalesDueDays,
    bool StockFollowsDocuments,
    string? Ean13Prefix,
    NegativeStockPolicy NegativeStockPolicy = NegativeStockPolicy.Warn)
{
    public static CompanyDefaultsDto From(CompanyDefaults d) =>
        new(d.VatRate, d.PriceIncludesVat, d.UnitCode, d.Currency, d.InvoiceScenario, d.SalesDueDays, d.StockFollowsDocuments, d.Ean13Prefix, d.NegativeStockPolicy);
}
