using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SystemReference.Application.Abstractions;
using SystemReference.Domain.Entities;
using SystemReference.Infrastructure.Data;
using SystemReference.Infrastructure.Options;

namespace SystemReference.Infrastructure.Services;

public sealed class TcmbRateSyncService : ITcmbRateSyncService
{
    private readonly SystemReferenceDbContext _db;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ExchangeRatesOptions _options;

    public TcmbRateSyncService(
        SystemReferenceDbContext db,
        IHttpClientFactory httpClientFactory,
        IOptions<ExchangeRatesOptions> options)
    {
        _db = db;
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
    }

    public async Task<SyncExchangeRatesResult> SyncTodayAsync(CancellationToken cancellationToken = default)
    {
        var client = _httpClientFactory.CreateClient("TcmbExchangeRates");
        client.Timeout = TimeSpan.FromSeconds(Math.Clamp(_options.HttpTimeoutSeconds, 5, 120));

        var xml = await client.GetStringAsync(_options.TcmbUrl, cancellationToken);
        var fetchedAtUtc = DateTime.UtcNow;
        var (rateDate, parsedRates) = TcmbXmlParser.Parse(xml, fetchedAtUtc);

        var existing = await _db.ExchangeRates
            .Where(r => r.RateDate == rateDate && r.Source == ExchangeRate.DefaultSource)
            .ToDictionaryAsync(r => r.CurrencyCode, cancellationToken);

        foreach (var parsed in parsedRates)
        {
            if (existing.TryGetValue(parsed.CurrencyCode, out var current))
            {
                current.UpdateRates(
                    parsed.Unit,
                    parsed.ForexBuying,
                    parsed.ForexSelling,
                    parsed.BanknoteBuying,
                    parsed.BanknoteSelling,
                    fetchedAtUtc);
            }
            else
            {
                _db.ExchangeRates.Add(parsed);
            }
        }

        await _db.SaveChangesAsync(cancellationToken);

        return new SyncExchangeRatesResult(rateDate, parsedRates.Count, ExchangeRate.DefaultSource, fetchedAtUtc);
    }
}
