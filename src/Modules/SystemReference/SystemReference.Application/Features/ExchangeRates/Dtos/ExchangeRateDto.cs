using SystemReference.Domain.Entities;

namespace SystemReference.Application.Features.ExchangeRates.Dtos;

public sealed record ExchangeRateDto(
    DateOnly RateDate,
    string CurrencyCode,
    int Unit,
    decimal? ForexBuying,
    decimal? ForexSelling,
    decimal? BanknoteBuying,
    decimal? BanknoteSelling,
    decimal? PerUnitForexBuying,
    decimal? PerUnitForexSelling,
    decimal? PerUnitBanknoteBuying,
    decimal? PerUnitBanknoteSelling,
    string Source,
    DateTime FetchedAtUtc)
{
    public static ExchangeRateDto From(ExchangeRate rate) =>
        new(
            rate.RateDate,
            rate.CurrencyCode,
            rate.Unit,
            rate.ForexBuying,
            rate.ForexSelling,
            rate.BanknoteBuying,
            rate.BanknoteSelling,
            rate.PerUnitForexBuying,
            rate.PerUnitForexSelling,
            rate.PerUnitBanknoteBuying,
            rate.PerUnitBanknoteSelling,
            rate.Source,
            rate.FetchedAtUtc);
}
