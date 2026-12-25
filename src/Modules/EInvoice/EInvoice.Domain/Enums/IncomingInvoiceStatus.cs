namespace EInvoice.Domain.Enums;

public enum IncomingInvoiceStatus
{
    /// <summary>Received; nothing is expected from the company.</summary>
    Received = 1,

    /// <summary>A commercial invoice the company has yet to accept or reject.</summary>
    AwaitingAnswer = 2,

    Accepted = 3,
    Rejected = 4,

    /// <summary>The seller cancelled it, or GİB did.</summary>
    Cancelled = 5
}
