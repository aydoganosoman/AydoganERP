using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BuildingBlocks.Infrastructure.Outbox;

/// <summary>
/// Periodically purges processed outbox rows older than <see cref="MessagingRetentionOptions.OutboxRetentionDays"/>.
/// Pending and dead-lettered rows are preserved.
/// </summary>
public sealed class OutboxCleanupService<TContext> : BackgroundService
    where TContext : DbContext, IOutboxDbContext
{
    private static readonly TimeSpan StartupDelay = TimeSpan.FromMinutes(1);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly MessagingRetentionOptions _options;
    private readonly ILogger<OutboxCleanupService<TContext>> _logger;

    public OutboxCleanupService(
        IServiceScopeFactory scopeFactory,
        IOptions<MessagingRetentionOptions> options,
        ILogger<OutboxCleanupService<TContext>> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (_options.OutboxRetentionDays <= 0)
        {
            return;
        }

        await DelayQuietlyAsync(StartupDelay, stoppingToken);

        var interval = TimeSpan.FromHours(Math.Max(1, _options.CleanupIntervalHours));
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CleanupOnceAsync(DateTime.UtcNow, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Outbox cleanup failed for {Context}", typeof(TContext).Name);
            }

            await DelayQuietlyAsync(interval, stoppingToken);
        }
    }

    public async Task<int> CleanupOnceAsync(DateTime utcNow, CancellationToken cancellationToken = default)
    {
        if (_options.OutboxRetentionDays <= 0)
        {
            return 0;
        }

        var cutoff = utcNow.AddDays(-_options.OutboxRetentionDays);
        var batchSize = Math.Max(1, _options.BatchSize);
        var totalDeleted = 0;

        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TContext>();
        var entity = db.Model.FindEntityType(typeof(OutboxMessage))!;
        var table = $"\"{entity.GetSchema()}\".\"{entity.GetTableName()}\"";

        while (!cancellationToken.IsCancellationRequested)
        {
#pragma warning disable EF1002 // Table name comes from the EF model, not user input.
            var deleted = await db.Database.ExecuteSqlRawAsync(
                $$"""
                DELETE FROM {{table}}
                WHERE ctid IN (
                    SELECT ctid FROM {{table}}
                    WHERE "ProcessedOn" IS NOT NULL AND "ProcessedOn" < {0}
                    LIMIT {1}
                )
                """,
                [cutoff, batchSize],
                cancellationToken);
#pragma warning restore EF1002

            totalDeleted += deleted;
            if (deleted < batchSize)
            {
                break;
            }
        }

        if (totalDeleted > 0)
        {
            _logger.LogInformation(
                "Purged {DeletedCount} processed outbox message(s) older than {Cutoff:O} from {Context}.",
                totalDeleted,
                cutoff,
                typeof(TContext).Name);
        }

        return totalDeleted;
    }

    private static Task DelayQuietlyAsync(TimeSpan delay, CancellationToken cancellationToken) =>
        Task.Delay(delay, cancellationToken).ContinueWith(_ => { }, CancellationToken.None);
}
