using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.VatRates.Dtos;

namespace CompanySettings.Application.Features.VatRates.Queries.ListVatRates;

public sealed record ListVatRatesQuery(bool? IsActive = null)
    : IQuery<IReadOnlyList<CompanyVatRateDto>>, ICompanySettingsRequest;
