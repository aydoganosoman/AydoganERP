namespace SystemReference.Application.Abstractions;

public sealed record SyncExchangeRatesResult(
    DateOnly RateDate,
    int UpsertedCount,
    string Source,
    DateTime FetchedAtUtc);

public interface ITcmbRateSyncService
{
    Task<SyncExchangeRatesResult> SyncTodayAsync(CancellationToken cancellationToken = default);
}
