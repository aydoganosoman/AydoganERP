using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SystemReference.Application.Abstractions;
using SystemReference.Infrastructure.Options;

namespace SystemReference.Infrastructure.Services;

public sealed class TcmbRateSyncBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ExchangeRatesOptions _options;
    private readonly ILogger<TcmbRateSyncBackgroundService> _logger;

    public TcmbRateSyncBackgroundService(
        IServiceScopeFactory scopeFactory,
        IOptions<ExchangeRatesOptions> options,
        ILogger<TcmbRateSyncBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("TCMB exchange rate sync background service is disabled.");
            return;
        }

        // Wait briefly so database migrations finish on startup.
        await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);

        var interval = TimeSpan.FromMinutes(Math.Max(15, _options.SyncIntervalMinutes));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var syncService = scope.ServiceProvider.GetRequiredService<ITcmbRateSyncService>();
                var result = await syncService.SyncTodayAsync(stoppingToken);
                _logger.LogInformation(
                    "Synced {Count} TCMB exchange rates for {RateDate}.",
                    result.UpsertedCount,
                    result.RateDate);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to sync TCMB exchange rates; will retry after {Interval}.", interval);
            }

            try
            {
                await Task.Delay(interval, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }
}
