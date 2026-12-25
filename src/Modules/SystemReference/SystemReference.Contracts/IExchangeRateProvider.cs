namespace SystemReference.Contracts;

public sealed record ExchangeRateInfo(
    DateOnly RateDate,
    string CurrencyCode,
    int Unit,
    decimal? ForexBuying,
    decimal? ForexSelling,
    decimal? BanknoteBuying,
    decimal? BanknoteSelling,
    decimal? PerUnitForexSelling,
    string Source);

public interface IExchangeRateProvider
{
    Task<ExchangeRateInfo?> GetRateAsync(
        string currencyCode,
        DateOnly? asOf = null,
        CancellationToken cancellationToken = default);
}
