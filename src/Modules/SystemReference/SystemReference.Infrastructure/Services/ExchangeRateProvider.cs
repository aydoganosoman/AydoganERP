using BuildingBlocks.Domain.Common;
using Microsoft.EntityFrameworkCore;
using SystemReference.Contracts;
using SystemReference.Domain.Entities;
using SystemReference.Infrastructure.Data;

namespace SystemReference.Infrastructure.Services;

public sealed class ExchangeRateProvider : IExchangeRateProvider
{
    private readonly SystemReferenceDbContext _db;

    public ExchangeRateProvider(SystemReferenceDbContext db)
    {
        _db = db;
    }

    public async Task<ExchangeRateInfo?> GetRateAsync(
        string currencyCode,
        DateOnly? asOf = null,
        CancellationToken cancellationToken = default)
    {
        var code = CurrencyCodes.Normalize(currencyCode);
        var targetDate = asOf ?? DateOnly.FromDateTime(DateTime.UtcNow.AddHours(3));

        if (CurrencyCodes.IsLocal(code))
        {
            return new ExchangeRateInfo(targetDate, code, 1, 1m, 1m, 1m, 1m, 1m, ExchangeRate.DefaultSource);
        }

        var rate = await _db.ExchangeRates
            .AsNoTracking()
            .Where(r => r.CurrencyCode == code && r.RateDate <= targetDate)
            .OrderByDescending(r => r.RateDate)
            .ThenByDescending(r => r.FetchedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        return rate is null
            ? null
            : new ExchangeRateInfo(
                rate.RateDate,
                rate.CurrencyCode,
                rate.Unit,
                rate.ForexBuying,
                rate.ForexSelling,
                rate.BanknoteBuying,
                rate.BanknoteSelling,
                rate.PerUnitForexSelling,
                rate.Source);
    }
}
