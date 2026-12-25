namespace Finance.Contracts.Enums;

/// <summary>Where an issued document is on its way to GİB. Values match EInvoice.Domain.Enums.SubmissionStatus.</summary>
public enum EDocumentSubmissionStatus
{
    Queued = 1,
    Processing = 2,
    Delivered = 3,
    Accepted = 4,
    Rejected = 5,
    Failed = 6,
    Cancelled = 7
}
