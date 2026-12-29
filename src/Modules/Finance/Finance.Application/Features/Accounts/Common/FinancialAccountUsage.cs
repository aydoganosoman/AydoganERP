namespace Finance.Application.Features.Accounts.Common;

internal sealed record FinancialAccountUsage(
    bool HasMovements,
    bool HasCheckNotes,
    bool HasChildSettlementAccounts,
    bool IsBranchDefault)
{
    public bool CanDelete =>
        !HasMovements
        && !HasCheckNotes
        && !HasChildSettlementAccounts
        && !IsBranchDefault;
}
