using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BuildingBlocks.Infrastructure.Inbox;

/// <summary>
/// Runs a consumer action inside a single database transaction together with an inbox marker.
/// Concurrent or later redeliveries with the same (MessageId, Consumer) are skipped cleanly.
/// </summary>
public static class InboxExecutor
{
    public static async Task<bool> TryExecuteInboxAsync(
        this IInboxDbContext db,
        Guid? messageId,
        string consumer,
        Func<CancellationToken, Task> handle,
        CancellationToken cancellationToken)
    {
        if (messageId is not { } id || id == Guid.Empty)
        {
            await handle(cancellationToken);
            return true;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var alreadyProcessed = await db.InboxMessages
            .AnyAsync(m => m.MessageId == id && m.Consumer == consumer, cancellationToken);
        if (alreadyProcessed)
        {
            return false;
        }

        db.InboxMessages.Add(InboxMessage.Create(id, consumer));

        try
        {
            await handle(cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } pg
                  && pg.ConstraintName?.Contains("inbox_messages", StringComparison.OrdinalIgnoreCase) == true)
        {
            db.ChangeTracker.Clear();
            return false;
        }
    }
}
