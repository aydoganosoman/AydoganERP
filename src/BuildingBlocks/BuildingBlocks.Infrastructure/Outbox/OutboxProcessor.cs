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

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

#pragma warning disable EF1002 // The table name comes from the EF model, not from user input.
        var messages = await db.OutboxMessages
            .FromSqlRaw($"""
                SELECT * FROM {table}
                WHERE "ProcessedOn" IS NULL AND "FailedOn" IS NULL
                ORDER BY "OccurredOn"
                LIMIT {BatchSize}
                FOR UPDATE SKIP LOCKED
                """)
            .ToListAsync(cancellationToken);
#pragma warning restore EF1002

        var brokerAvailable = true;
        foreach (var message in messages)
        {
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
                await publisher.Publish(integrationEvent, eventType, publishTimeout.Token);
                message.MarkProcessed();
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                // A broker outage says nothing about the message: keep it and all later ones pending.
                _logger.LogWarning(exception, "Outbox publish failed; retrying when the broker is available");
                brokerAvailable = false;
                break;
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return brokerAvailable ? messages.Count : 0;
    }
}
