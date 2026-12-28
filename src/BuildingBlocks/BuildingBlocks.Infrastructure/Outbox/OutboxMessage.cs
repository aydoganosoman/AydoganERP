using System;
using System.Text.Json;

namespace BuildingBlocks.Infrastructure.Outbox;

/// <summary>An integration event stored in the same transaction as the change that raised it.</summary>
public class OutboxMessage
{
    public const int MaxAttempts = 5;

    public Guid Id { get; private set; }
    public string EventType { get; private set; } = null!;
    public string Payload { get; private set; } = null!;
    public DateTime OccurredOn { get; private set; }
    public DateTime? ProcessedOn { get; private set; }
    public DateTime? FailedOn { get; private set; }
    public DateTime? LockedUntil { get; private set; }
    public int RetryCount { get; private set; }
    public string? Error { get; private set; }

    // EF Core Constructor
    private OutboxMessage() { }

    public static OutboxMessage Create<TEvent>(TEvent integrationEvent) where TEvent : class
    {
        var runtimeType = integrationEvent.GetType();
        return new OutboxMessage
        {
            Id = Guid.NewGuid(),
            EventType = runtimeType.AssemblyQualifiedName!,
            Payload = JsonSerializer.Serialize(integrationEvent, runtimeType),
            OccurredOn = DateTime.UtcNow
        };
    }

    public void Claim(DateTime lockedUntil) => LockedUntil = lockedUntil;

    public void ReleaseLock() => LockedUntil = null;

    public void MarkProcessed()
    {
        ProcessedOn = DateTime.UtcNow;
        LockedUntil = null;
    }

    public void MarkAttemptFailed(string error)
    {
        RetryCount++;
        Error = error;
        LockedUntil = null;
        if (RetryCount >= MaxAttempts)
        {
            FailedOn = DateTime.UtcNow;
        }
    }

    public void Requeue()
    {
        RetryCount = 0;
        Error = null;
        FailedOn = null;
        ProcessedOn = null;
        LockedUntil = null;
    }
}
