using Finance.Contracts;

namespace EInvoice.Application.Features.Dashboard.Dtos;

/// <param name="ExpiringSoon">Of those, how many have less than <see cref="Queries.GetDashboardSummary.GetDashboardSummaryQueryHandler.ExpiryWarning"/> left to answer.</param>
public record AwaitingAnswerDto(int Count, int ExpiringSoon);

public record PeriodTotalsDto(int Count, decimal TotalTry, IReadOnlyList<FinanceCurrencyTotal> ByCurrency);

public record MonthlyCountsDto(int Month, int SalesInvoices, int PurchaseInvoices, int OutgoingDespatches);

public static class RecentDocumentKinds
{
    public const string OutgoingInvoice = "outgoingInvoice";
    public const string IncomingInvoice = "incomingInvoice";
    public const string OutgoingDespatch = "outgoingDespatch";
    public const string IncomingDespatch = "incomingDespatch";
}

/// <param name="Kind">One of <see cref="RecentDocumentKinds"/>.</param>
/// <param name="Status">The document's own status in its module: Finance's for outgoing, the inbox's for incoming.</param>
/// <param name="SubmissionStatus">For an outgoing document sent as an e-document, its <see cref="Domain.SubmissionStatus"/>.</param>
/// <param name="DocumentType">For an outgoing invoice: 0 paper, 1 e-invoice, 2 e-archive.</param>
public record RecentDocumentDto(
    Guid Id,
    string Kind,
    string? DocumentNumber,
    string? Counterparty,
    DateTime Date,
    int Status,
    int? SubmissionStatus,
    int? DocumentType
);

/// <summary>
/// What the dashboard shows. A section the user may not see is null (counters) or empty (lists): finance.read
/// gives the invoice and despatch figures, einvoice.read the inbox and submission ones.
/// </summary>
public record DashboardSummaryDto(
    AwaitingAnswerDto? IncomingInvoicesAwaitingAnswer,
    int? IncomingDespatchesAwaitingAnswer,
    int? FailedSubmissions,
    int? DraftInvoices,
    PeriodTotalsDto? ThisMonthSales,
    PeriodTotalsDto? ThisMonthPurchases,
    IReadOnlyList<MonthlyCountsDto> Monthly,
    IReadOnlyList<RecentDocumentDto> Recent,
    FinanceCashOverview? CashOverview = null
);
