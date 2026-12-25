namespace EInvoice.Integrators.AydoganGateway.Enums;

/// <summary>Matches SaasGateway.Adapter.Contracts.Models.EInvoiceStatus.</summary>
internal enum GatewayEInvoiceStatus
{
    Unknown = 0,
    NotPrepared = 1,
    NotSent = 2,
    Draft = 3,
    Cancelled = 4,
    Queued = 5,
    Processing = 6,
    SentToGib = 7,
    Delivered = 8,
    WaitingForAcceptance = 9,
    PendingAnswer = 10,
    Accepted = 11,
    Rejected = 12,
    Returned = 13,
    Error = 14,
    EArchiveCancelled = 15
}
