namespace EInvoice.Domain.Enums;

public enum IncomingDespatchStatus
{
    /// <summary>The goods are on their way or arrived; the company has not sent its receipt advice yet.</summary>
    AwaitingReceipt = 1,

    /// <summary>A receipt advice (irsaliye yanıtı) went back to the sender.</summary>
    Answered = 2,

    /// <summary>The sender cancelled it, or GİB did.</summary>
    Cancelled = 3
}
