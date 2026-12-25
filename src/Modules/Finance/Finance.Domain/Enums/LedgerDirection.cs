namespace Finance.Domain.Enums;

/// <summary>
/// Direction of a customer ledger entry from the company's perspective.
/// Debit increases what the customer owes us (receivable+); Credit decreases it (payment/purchase+).
/// </summary>
public enum LedgerDirection : short
{
    Debit = 1,
    Credit = 2
}
