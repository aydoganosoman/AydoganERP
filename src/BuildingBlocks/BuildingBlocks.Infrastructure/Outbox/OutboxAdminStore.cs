using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace BuildingBlocks.Infrastructure.Outbox;

public sealed record OutboxSourceSummary(string Source, long PendingCount, long FailedCount);

public sealed record DeadLetterOutboxDto(
    string Source,
    Guid Id,
    string EventType,
    string Payload,
    DateTime OccurredOn,
    DateTime FailedOn,
    int RetryCount,
    string? Error);

/// <summary>
/// Read/requeue administration facade over a single module's outbox table.
/// </summary>
public interface IOutboxSource
{
    string Name { get; }
    Task<OutboxSourceSummary> GetSummaryAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DeadLetterOutboxDto>> GetDeadLettersAsync(int limit, CancellationToken cancellationToken = default);
    Task<bool> RequeueAsync(Guid id, CancellationToken cancellationToken = default);
}

public sealed class OutboxSource<TContext> : IOutboxSource
    where TContext : DbContext, IOutboxDbContext
{
    private readonly TContext _db;

    public string Name { get; }

    public OutboxSource(string name, TContext db)
    {
        Name = name;
        _db = db;
    }

    public async Task<OutboxSourceSummary> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        var pending = await _db.OutboxMessages.AsNoTracking()
            .LongCountAsync(m => m.ProcessedOn == null && m.FailedOn == null, cancellationToken);
        var failed = await _db.OutboxMessages.AsNoTracking()
            .LongCountAsync(m => m.FailedOn != null, cancellationToken);

        return new OutboxSourceSummary(Name, pending, failed);
    }

    public async Task<IReadOnlyList<DeadLetterOutboxDto>> GetDeadLettersAsync(int limit, CancellationToken cancellationToken = default)
    {
        var clamped = Math.Clamp(limit, 1, 500);
        return await _db.OutboxMessages.AsNoTracking()
            .Where(m => m.FailedOn != null)
            .OrderByDescending(m => m.FailedOn)
            .Take(clamped)
            .Select(m => new DeadLetterOutboxDto(
                Name,
                m.Id,
                m.EventType,
                m.Payload,
                m.OccurredOn,
                m.FailedOn!.Value,
                m.RetryCount,
                m.Error))
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> RequeueAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var message = await _db.OutboxMessages
            .FirstOrDefaultAsync(m => m.Id == id && m.FailedOn != null, cancellationToken);
        if (message is null)
        {
            return false;
        }

        message.Requeue();
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
