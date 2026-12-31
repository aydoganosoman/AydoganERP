namespace Orders.Domain.Enums;

public enum QuoteStatus
{
    Draft = 0,
    PendingApproval = 1,
    Approved = 2,
    Rejected = 3,
    Sent = 4,
    CustomerAccepted = 5,
    CustomerRejected = 6,
    Converted = 7,
    Expired = 8,
    Cancelled = 9
}
