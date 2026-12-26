namespace Finance.Application.Features.CustomerLedger.Common;

/// <summary>Filters customer ledger balances and statements between official invoices and non-official receipts.</summary>
public enum LedgerDocumentScope : short
{
    All = 0,
    OfficialOnly = 1,
    ReceiptsOnly = 2
}
