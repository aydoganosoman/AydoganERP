namespace Finance.Application.Features.Invoices.Common;

/// <summary>
/// Where an invoice is on its way to GİB, as the list filters it. <see cref="Sent"/> covers documents the
/// integrator holds or delivered that await nothing else.
/// </summary>
public enum EDocumentFilter
{
    NotSent = 0,
    Queued = 1,
    Sent = 2,
    Accepted = 3,
    Rejected = 4,
    Failed = 5,
    Cancelled = 6
}
