using Finance.Contracts.Enums;

namespace Finance.Contracts;

/// <summary>The issued invoices of one period: how many, their total in TRY and their totals per currency.</summary>
/// <param name="TotalTry">Each invoice's total at its own exchange rate.</param>
public record FinancePeriodTotals(int Count, decimal TotalTry, IReadOnlyList<FinanceCurrencyTotal> ByCurrency)
{
    public static readonly FinancePeriodTotals Empty = new(0, 0, []);
}

/// <param name="Currency">ISO 4217 code, e.g. TRY.</param>
public record FinanceCurrencyTotal(string Currency, int Count, decimal Total);

/// <summary>Issued documents dated in one month of the year.</summary>
public record FinanceMonthlyCounts(int Month, int SalesInvoices, int PurchaseInvoices, int OutgoingDespatches);

/// <param name="DocumentDate">The document's date and time as an instant (UTC).</param>
/// <param name="Status">The Finance status of the invoice (0 draft, 1 issued, 2 cancelled) or despatch (0 draft, 1 issued).</param>
public record OutgoingDocumentSummary(
    Guid Id,
    OutgoingDocumentKind Kind,
    string? DocumentNumber,
    string? CounterpartyName,
    DateTime DocumentDate,
    int Status,
    int DocumentType
);

/// <summary>Sum of active cash/bank/POS account balances per currency.</summary>
public record FinanceAccountCurrencyBalance(string Currency, int AccountCount, decimal TotalBalance);

/// <summary>Snapshot of liquid balances and open receivable/payable exposure for the dashboard.</summary>
public record FinanceCashOverview(
    IReadOnlyList<FinanceAccountCurrencyBalance> AccountBalancesByCurrency,
    decimal TotalReceivablesTry,
    decimal TotalPayablesTry,
    decimal OverdueReceivablesTry,
    decimal OverduePayablesTry
);

public record FinanceDashboard(
    int DraftSalesInvoices,
    FinancePeriodTotals ThisMonthSales,
    FinancePeriodTotals ThisMonthPurchases,
    IReadOnlyList<FinanceMonthlyCounts> Monthly,
    IReadOnlyList<OutgoingDocumentSummary> RecentOutgoing,
    FinanceCashOverview? CashOverview = null
);

/// <summary>Counts and totals of the current company's invoices and despatches for the dashboard.</summary>
public interface IFinanceDashboardReader
{
    /// <param name="today">Today's date in Turkey; months and the year are taken from it.</param>
    /// <param name="recentCount">How many of the latest outgoing invoices and despatches to list.</param>
    Task<FinanceDashboard> GetAsync(DateOnly today, int recentCount, CancellationToken cancellationToken = default);
}
