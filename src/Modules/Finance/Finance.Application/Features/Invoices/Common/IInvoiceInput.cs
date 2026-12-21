using BuildingBlocks.Domain.Common;
using Finance.Domain.Entities;

namespace Finance.Application.Features.Invoices.Common;

/// <summary>The fields shared by create and update.</summary>
public interface IInvoiceInput
{
    DateTime InvoiceDate { get; }
    Guid? CustomerId { get; }
    InvoicePartyInput? Party { get; }
    EDocumentType DocumentType { get; }
    InvoiceScenario? Scenario { get; }
    InvoiceKind Kind { get; }
    CurrencyCode Currency { get; }
    decimal ExchangeRate { get; }
    DateTime? DueDate { get; }
    string? Notes { get; }
    string? ReturnInvoiceNumber { get; }
    DateTime? ReturnInvoiceDate { get; }
    string? PaymentIban { get; }
    decimal? InvoiceDiscountRate { get; }
    decimal? InvoiceDiscountAmount { get; }
    decimal RoundingAmount { get; }
    TimeOnly? IssueTime { get; }
    bool ReplacesDespatch { get; }
    Guid? DocumentSeriesId { get; }
    string? PaymentMeansCode { get; }
    DateTime? PaymentDueDate { get; }
    string? PaymentNote { get; }
    IReadOnlyList<DocumentReferenceInput>? DespatchReferences { get; }
    string? OrderNumber { get; }
    DateTime? OrderDate { get; }
    string? IncotermsCode { get; }
    string? TransportModeCode { get; }
    IReadOnlyList<InvoiceLineItem>? Lines { get; }
}
