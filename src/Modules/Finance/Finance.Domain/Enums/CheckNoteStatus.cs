namespace Finance.Domain.Enums;

public enum CheckNoteStatus : short
{
    InPortfolio = 1,
    DepositedToBank = 2,
    Collected = 3,
    Endorsed = 4,
    Paid = 5,
    Bounced = 6,
    Returned = 7,
    Cancelled = 8
}
