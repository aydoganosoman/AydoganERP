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
    public int RetryCount { get; private set; }
    public string? Error { get; private set; }

    // EF Core Constructor
    private OutboxMessage() { }

    public static OutboxMessage Create<TEvent>(TEvent integrationEvent) where TEvent : class
    {
        return new OutboxMessage
        {
            Id = Guid.NewGuid(),
            EventType = typeof(TEvent).AssemblyQualifiedName!,
            Payload = JsonSerializer.Serialize(integrationEvent),
            OccurredOn = DateTime.UtcNow
        };
    }

    public void MarkProcessed() => ProcessedOn = DateTime.UtcNow;

    public void MarkAttemptFailed(string error)
    {
        RetryCount++;
        Error = error;
        if (RetryCount >= MaxAttempts)
        {
            FailedOn = DateTime.UtcNow;
        }
    }
}
