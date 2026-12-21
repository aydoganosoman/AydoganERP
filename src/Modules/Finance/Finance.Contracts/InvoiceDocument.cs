namespace Finance.Contracts;

/// <summary>Values match Finance.Domain's enums so they can be cast across.</summary>
public enum EDocumentKind
{
    EInvoice = 1,
    EArchive = 2,
    /// <summary>An e-despatch advice (e-irsaliye); see <see cref="DespatchDocument"/>.</summary>
    EDespatch = 3
}

public enum DocumentScenario
{
    Basic = 1,
    Commercial = 2,
    PassengerAccompanied = 3,
    Export = 4,
    Public = 6,
    EArchive = 7
}

public enum DocumentInvoiceKind
{
    Sale = 1,
    Return = 2,
    Withholding = 3,
    Exception = 4,
    SpecialBase = 5,
    ExportRegistered = 6
}

public record InvoiceDocumentParty(
    string TaxNumber,
    string Name,
    string? TaxOffice,
    string Country,
    string City,
    string District,
    string? AddressLine,
    string? Email,
    string? Phone,
    string? PkAlias);

public record InvoiceDocumentLine(
    int LineNumber,
    string? ProductCode,
    string Description,
    string UnitCode,
    decimal Quantity,
    decimal UnitPrice,
    decimal DiscountRate,
    decimal GrossAmount,
    decimal DiscountAmount,
    decimal NetAmount,
    decimal VatRate,
    decimal VatAmount,
    string? VatExemptionCode,
    string? VatExemptionReason,
    string? WithholdingCode,
    decimal? WithholdingRate,
    decimal WithholdingAmount,
    decimal LineTotal,
    decimal InvoiceDiscountShare = 0,
    string? Note = null,
    string? CustomsCode = null,
    string? Barcode = null);

/// <summary>
/// What an export (IHRACAT) invoice adds. The document is addressed to the customs administration, which is its
/// <see cref="InvoiceDocument.Buyer"/>; the customer abroad and how the goods reach them are here.
/// </summary>
public record InvoiceDocumentExport(InvoiceDocumentParty ForeignBuyer, string IncotermsCode, string TransportModeCode);

/// <summary>A despatch advice or order the invoice refers to.</summary>
public record InvoiceDocumentReference(string Number, DateTime Date);

/// <summary>
/// An issued outgoing e-document as it must be sent: numbered, with its ETTN, the buyer copy taken at
/// issue time and amounts already rounded per line. Integrators map it, they never recalculate it. A line's
/// NetAmount already takes off its share of the invoice-level discount, and DiscountTotal counts both discounts.
/// </summary>
public record InvoiceDocument(
    Guid InvoiceId,
    string DocumentNumber,
    Guid Ettn,
    EDocumentKind DocumentKind,
    DocumentScenario Scenario,
    DocumentInvoiceKind Kind,
    DateTime IssueDateUtc,
    string CurrencyCode,
    decimal ExchangeRate,
    InvoiceDocumentParty Buyer,
    string? Notes,
    string? ReturnInvoiceNumber,
    DateTime? ReturnInvoiceDate,
    decimal SubTotal,
    decimal DiscountTotal,
    decimal VatTotal,
    decimal WithholdingTotal,
    decimal Total,
    decimal PayableTotal,
    IReadOnlyList<InvoiceDocumentLine> Lines,
    string? PaymentIban = null,
    decimal RoundingAmount = 0,
    TimeOnly? IssueTime = null,
    bool ReplacesDespatch = false,
    string? PaymentMeansCode = null,
    DateTime? PaymentDueDate = null,
    string? PaymentNote = null,
    IReadOnlyList<InvoiceDocumentReference>? DespatchReferences = null,
    InvoiceDocumentReference? OrderReference = null,
    InvoiceDocumentExport? Export = null);

/// <summary>Read access to issued e-documents for the module that sends them. Runs under the current company.</summary>
public interface IInvoiceDocumentReader
{
    /// <summary>
    /// Returns the invoice when it is an issued outgoing e-invoice or e-archive invoice of the current company,
    /// otherwise null.
    /// </summary>
    Task<InvoiceDocument?> GetIssuedEDocumentAsync(Guid invoiceId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks an issued e-document of the current company cancelled after GİB cancelled it. Does nothing when it
    /// already is; throws when it is not an issued or cancelled e-document of the company.
    /// </summary>
    Task MarkCancelledAsync(Guid invoiceId, CancellationToken cancellationToken = default);
}
