namespace CompanySettings.Application.Features.VatRates.Dtos;

public sealed record VatRateBroadcastResultDto(
    int CompaniesProcessed,
    int RatesInserted,
    int RatesUpdated,
    int RatesSkipped);
