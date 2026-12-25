using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BuildingBlocks.Infrastructure.Idempotency;

/// <summary>
/// Periodically purges expired HTTP idempotency records older than <see cref="IdempotencyOptions.RetentionHours"/>.
/// </summary>
public sealed class IdempotencyCleanupService : BackgroundService
{
    private static readonly TimeSpan StartupDelay = TimeSpan.FromMinutes(1);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IdempotencyOptions _options;
    private readonly ILogger<IdempotencyCleanupService> _logger;

    public IdempotencyCleanupService(
        IServiceScopeFactory scopeFactory,
        IOptions<IdempotencyOptions> options,
        ILogger<IdempotencyCleanupService> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (_options.RetentionHours <= 0)
        {
            return;
        }

        await DelayQuietlyAsync(StartupDelay, stoppingToken);

        var interval = TimeSpan.FromMinutes(Math.Max(1, _options.CleanupIntervalMinutes));
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CleanupOnceAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Idempotency cleanup failed.");
            }

            await DelayQuietlyAsync(interval, stoppingToken);
        }
    }

    public async Task<int> CleanupOnceAsync(CancellationToken ct = default)
    {
        var batchSize = Math.Max(1, _options.CleanupBatchSize);
        var totalDeleted = 0;

        await using var scope = _scopeFactory.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<IIdempotencyStore>();

        while (!ct.IsCancellationRequested)
        {
            var deleted = await store.CleanupExpiredAsync(batchSize, ct);
            totalDeleted += deleted;
            if (deleted < batchSize)
            {
                break;
            }
        }

        if (totalDeleted > 0)
        {
            _logger.LogInformation("Purged {DeletedCount} expired idempotency record(s).", totalDeleted);
        }

        return totalDeleted;
    }

    private static Task DelayQuietlyAsync(TimeSpan delay, CancellationToken ct) =>
        Task.Delay(delay, ct).ContinueWith(_ => { }, CancellationToken.None);
}
