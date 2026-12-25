namespace EInvoice.Domain.Enums;

public enum SubmissionStatus
{
    /// <summary>Waiting to be sent, or to be sent again after a temporary failure.</summary>
    Queued = 1,

    /// <summary>The integrator has it; GİB has not confirmed it yet.</summary>
    Processing = 2,

    Delivered = 3,
    Accepted = 4,
    Rejected = 5,

    /// <summary>The integrator or GİB refused it, or sending kept failing. Needs a person.</summary>
    Failed = 6,

    Cancelled = 7
}
