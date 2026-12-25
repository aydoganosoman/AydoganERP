namespace EInvoice.Abstractions.Enums;

public enum DocumentState
{
    /// <summary>Accepted by the integrator, not yet through GİB.</summary>
    Processing = 1,

    /// <summary>Delivered to GİB, or for e-archive reported; the buyer may still answer.</summary>
    Delivered = 2,

    /// <summary>The buyer accepted a commercial invoice.</summary>
    Accepted = 3,

    /// <summary>The buyer or GİB rejected it.</summary>
    Rejected = 4,

    /// <summary>The integrator or GİB failed it; it needs attention.</summary>
    Failed = 5,

    Cancelled = 6
}
