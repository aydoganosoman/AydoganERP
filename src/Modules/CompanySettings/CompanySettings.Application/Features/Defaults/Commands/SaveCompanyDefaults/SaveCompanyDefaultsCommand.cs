using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.Defaults.Dtos;
using CompanySettings.Contracts;
using CompanySettings.Domain.Entities;

namespace CompanySettings.Application.Features.Defaults.Commands.SaveCompanyDefaults;

public record SaveCompanyDefaultsCommand(
    decimal DefaultVatRate = CompanyDefaults.StandardVatRate,
    bool DefaultPriceIncludesVat = false,
    string DefaultUnitCode = CompanyDefaults.StandardUnitCode,
    CurrencyCode DefaultCurrency = CurrencyCode.Try,
    DefaultInvoiceScenario DefaultInvoiceScenario = DefaultInvoiceScenario.Basic,
    int? DefaultSalesDueDays = null,
    bool StockFollowsDocuments = true,
    string? Ean13Prefix = null) : ICommand<CompanyDefaultsDto>, ICompanySettingsRequest;
