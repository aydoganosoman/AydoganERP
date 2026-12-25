namespace Finance.Domain.Enums;

public enum LedgerSourceType : short
{
    OpeningBalance = 1,
    Invoice = 2,
    InvoiceCancellation = 3,
    Collection = 4,
    Payment = 5,
    TransactionReversal = 6,
    CheckReceived = 7,
    CheckIssued = 8,
    CheckEndorsed = 9,
    CheckBounced = 10,
    CheckCancelled = 11
}
