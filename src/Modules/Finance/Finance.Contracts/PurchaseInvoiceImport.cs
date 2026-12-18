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

/// <summary>Records received e-invoices as purchase invoices of the current company.</summary>
public interface IPurchaseInvoiceImporter
{
    Task<PurchaseInvoiceImportResult> ImportAsync(PurchaseInvoiceDraft draft, CancellationToken cancellationToken = default);
}
