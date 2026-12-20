using System;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace BuildingBlocks.Infrastructure.Outbox;

/// <summary>
/// Publishes stored events. Delivery is at-least-once, so consumers must be idempotent.
/// SKIP LOCKED lets several API instances share the work without publishing the same batch.
/// </summary>
public class OutboxProcessor<TContext> : BackgroundService
    where TContext : DbContext, IOutboxDbContext
{
    private const int BatchSize = 50;
    private static readonly TimeSpan IdleDelay = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan PublishTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan LeaseDuration = TimeSpan.FromMinutes(2);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OutboxProcessor<TContext>> _logger;

    public OutboxProcessor(IServiceScopeFactory scopeFactory, ILogger<OutboxProcessor<TContext>> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var handled = 0;
            try
            {
                handled = await ProcessBatchAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Outbox batch failed for {Context}", typeof(TContext).Name);
            }

            if (handled == 0)
            {
                await Task.Delay(IdleDelay, stoppingToken).ContinueWith(_ => { }, CancellationToken.None);
            }
        }
    }

    private async Task<int> ProcessBatchAsync(CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TContext>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublishEndpoint>();

        var entity = db.Model.FindEntityType(typeof(OutboxMessage))!;
        var table = $"\"{entity.GetSchema()}\".\"{entity.GetTableName()}\"";
        var now = DateTime.UtcNow;
        var leaseUntil = now.Add(LeaseDuration);

        // Phase 1: Short transaction to claim a batch with a time-bounded lease so no DB locks are held during broker I/O.
        List<OutboxMessage> messages;
        await using (var transaction = await db.Database.BeginTransactionAsync(cancellationToken))
        {
#pragma warning disable EF1002 // The table name comes from the EF model, not from user input.
            messages = await db.OutboxMessages
                .FromSqlRaw(
                    $$"""
                    SELECT * FROM {{table}}
                    WHERE "ProcessedOn" IS NULL
                      AND "FailedOn" IS NULL
                      AND ("LockedUntil" IS NULL OR "LockedUntil" <= {0})
                    ORDER BY "OccurredOn"
                    LIMIT {1}
                    FOR UPDATE SKIP LOCKED
                    """,
                    now,
                    BatchSize)
                .ToListAsync(cancellationToken);
#pragma warning restore EF1002

            if (messages.Count == 0)
            {
                return 0;
            }

            foreach (var message in messages)
            {
                message.Claim(leaseUntil);
            }

            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        // Phase 2: Publish to RabbitMQ outside any database transaction.
        var brokerAvailable = true;
        for (var i = 0; i < messages.Count; i++)
        {
            var message = messages[i];
            Type eventType;
            object integrationEvent;
            try
            {
                eventType = Type.GetType(message.EventType, throwOnError: true)!;
                integrationEvent = JsonSerializer.Deserialize(message.Payload, eventType)!;
            }
            catch (Exception exception)
            {
                // A message that cannot be read will never succeed, so it spends its attempts.
                message.MarkAttemptFailed(exception.Message);
                _logger.LogError(exception, "Outbox message {MessageId} is invalid (attempt {Attempt})", message.Id, message.RetryCount);
                continue;
            }

            try
            {
                using var publishTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                publishTimeout.CancelAfter(PublishTimeout);
                await publisher.Publish(integrationEvent, eventType, sendContext =>
                {
                    sendContext.MessageId = message.Id;
                }, publishTimeout.Token);
                message.MarkProcessed();
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                // A broker outage says nothing about the message: release the lease on it and all later ones so they retry immediately.
                _logger.LogWarning(exception, "Outbox publish failed; retrying when the broker is available");
                brokerAvailable = false;
                for (var remaining = i; remaining < messages.Count; remaining++)
                {
                    messages[remaining].ReleaseLock();
                }

                break;
            }
        }

        // Phase 3: Persist processed/failed/released state in a short update.
        await db.SaveChangesAsync(cancellationToken);
        return brokerAvailable ? messages.Count : 0;
    }
}
