using Finance.Contracts.Enums;

namespace Finance.Contracts;

/// <summary>A line of a received invoice, as its seller wrote it.</summary>
public record PurchaseInvoiceLine(
    string Description,
    string? ProductCode,
    string UnitCode,
    decimal Quantity,
    decimal UnitPrice,
    decimal DiscountRate,
    decimal VatRate,
    string? VatExemptionCode,
    string? VatExemptionReason,
    string? WithholdingCode,
    decimal? WithholdingRate);

/// <summary>
/// A received e-invoice read from its UBL, to be recorded as the company's purchase invoice. The totals are the
/// seller's; the purchase invoice is issued only when its own calculation comes to the same.
/// </summary>
public record PurchaseInvoiceDraft(
    Guid Ettn,
    string DocumentNumber,
    EDocumentKind DocumentKind,
    DocumentScenario? Scenario,
    DocumentInvoiceKind Kind,
    DateTime IssueDateUtc,
    string CurrencyCode,
    decimal ExchangeRate,
    InvoiceDocumentParty Seller,
    string? Notes,
    string? ReturnInvoiceNumber,
    DateTime? ReturnInvoiceDate,
    decimal TaxExclusiveAmount,
    decimal VatTotal,
    decimal PayableTotal,
    IReadOnlyList<PurchaseInvoiceLine> Lines);

/// <param name="Issued">False when it was kept as a draft; <paramref name="Problems"/> then says why.</param>
public record PurchaseInvoiceImportResult(Guid InvoiceId, bool Issued, IReadOnlyList<string> Problems);

/// <summary>What the user said about a line, numbered from 1 as on the invoice: its product, or that it has none.</summary>
public record PurchaseLineChoice(int LineNumber, Guid? ProductId, bool NoProduct = false);

/// <summary>Records received e-invoices as purchase invoices of the current company.</summary>
public interface IPurchaseInvoiceImporter
{
    /// <summary>What is already known about the lines from the supplier's earlier invoices; unknown lines are left out.</summary>
    Task<IReadOnlyList<PurchaseLineChoice>> MatchAsync(PurchaseInvoiceDraft draft, CancellationToken cancellationToken = default);

    /// <param name="choices">Override what was remembered and are remembered in turn.</param>
    Task<PurchaseInvoiceImportResult> ImportAsync(PurchaseInvoiceDraft draft, Guid? customerId = null,
        IReadOnlyList<PurchaseLineChoice>? choices = null, CancellationToken cancellationToken = default,
        Guid? warehouseId = null);
}
