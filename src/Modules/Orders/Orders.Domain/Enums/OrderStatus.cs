namespace Orders.Domain.Enums;

public enum OrderStatus
{
    Draft = 0,
    PendingApproval = 1,
    Approved = 2,
    Rejected = 3,
    PartiallyFulfilled = 4,
    Completed = 5,
    Cancelled = 6,
    Closed = 7
}
