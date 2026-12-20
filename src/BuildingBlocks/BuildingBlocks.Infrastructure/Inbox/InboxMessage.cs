using System;

namespace BuildingBlocks.Infrastructure.Inbox;

/// <summary>
/// Records a message handled by a consumer so redeliveries are skipped inside the same transaction
/// as the consumer's state changes.
/// </summary>
public class InboxMessage
{
    public Guid MessageId { get; private set; }
    public string Consumer { get; private set; } = null!;
    public DateTime ProcessedOn { get; private set; }

    // EF Core constructor
    private InboxMessage() { }

    public static InboxMessage Create(Guid messageId, string consumer)
    {
        return new InboxMessage
        {
            MessageId = messageId,
            Consumer = consumer,
            ProcessedOn = DateTime.UtcNow
        };
    }
}
