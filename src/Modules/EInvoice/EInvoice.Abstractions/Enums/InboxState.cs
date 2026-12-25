namespace EInvoice.Abstractions.Enums;

public enum InboxState
{
    /// <summary>Received; nothing is expected from the company.</summary>
    Received = 1,

    /// <summary>A commercial invoice waiting for the company to accept or reject it.</summary>
    AwaitingAnswer = 2,

    Accepted = 3,
    Rejected = 4,
    Cancelled = 5
}
