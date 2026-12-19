using BuildingBlocks.Domain.Common;
using Finance.Application.Classification;
using Finance.Contracts;
using Finance.Domain.Entities;

namespace Finance.Application.Models;

public record InvoicePartyDto(
    string? TaxNumber,
    string? Name,
    string? TaxOffice,
    string? Country,
    string? City,
    string? District,
    string? AddressLine,
    string? Email,
    string? Phone,
    string? PkAlias)
{
    public static InvoicePartyDto From(InvoiceParty party) =>
        new(party.TaxNumber, party.Name, party.TaxOffice, party.Country, party.City, party.District,
            party.AddressLine, party.Email, party.Phone, party.PkAlias);
}

public record InvoiceLineDto(
    Guid Id,
    int LineNumber,
    Guid? ProductId,
    string? ProductCode,
    string Description,
    string UnitCode,
    decimal Quantity,
    decimal UnitPrice,
    decimal DiscountRate,
    decimal VatRate,
    string? VatExemptionCode,
    string? VatExemptionReason,
    string? WithholdingCode,
    decimal? WithholdingRate,
    decimal GrossAmount,
    decimal DiscountAmount,
    decimal NetAmount,
    decimal VatAmount,
    decimal WithholdingAmount,
    decimal LineTotal,
    decimal InvoiceDiscountShare,
    string? Note)
{
    public static InvoiceLineDto From(InvoiceLine line) =>
        new(line.Id, line.LineNumber, line.ProductId, line.ProductCode, line.Description, line.UnitCode, line.Quantity,
            line.UnitPrice, line.DiscountRate, line.VatRate, line.VatExemptionCode, line.VatExemptionReason,
            line.WithholdingCode, line.WithholdingRate, line.GrossAmount, line.DiscountAmount, line.NetAmount,
            line.VatAmount, line.WithholdingAmount, line.LineTotal, line.InvoiceDiscountShare, line.Note);
}

public record DocumentReferenceDto(string Number, DateTime Date);

/// <summary>The number an outgoing invoice would take if issued now; null when it takes none or no series fits.</summary>
public record NextInvoiceNumberDto(string? DocumentNumber);

public record InvoiceDto(
    Guid Id,
    string? DocumentNumber,
    InvoiceType InvoiceType,
    InvoiceStatus Status,
    EDocumentType DocumentType,
    InvoiceScenario? Scenario,
    InvoiceKind Kind,
    Guid? Ettn,
    Guid? CustomerId,
    string? CustomerName,
    InvoicePartyDto Party,
    DateTime InvoiceDate,
    DateTime? DueDate,
    CurrencyCode Currency,
    decimal ExchangeRate,
    string? ReturnInvoiceNumber,
    DateTime? ReturnInvoiceDate,
    decimal SubTotal,
    decimal DiscountTotal,
    decimal VatTotal,
    decimal WithholdingTotal,
    decimal Total,
    decimal PayableTotal,
    string? Notes,
    IReadOnlyList<InvoiceLineDto> Lines,
    IReadOnlyList<string> IssueProblems,
    string? PaymentIban,
    decimal? InvoiceDiscountRate,
    decimal InvoiceDiscountAmount,
    decimal RoundingAmount,
    TimeOnly? IssueTime,
    bool ReplacesDespatch,
    Guid? DocumentSeriesId,
    string? PaymentMeansCode,
    DateTime? PaymentDueDate,
    string? PaymentNote,
    IReadOnlyList<DocumentReferenceDto> DespatchReferences,
    string? OrderNumber,
    DateTime? OrderDate,
    Guid? CategoryId,
    Guid? FolderId,
    IReadOnlyList<Guid> TagIds)
{
    /// <summary>IssueProblems lets the screen show, before issuing, what a draft still lacks.</summary>
    /// <summary>What issuing or cancelling did to stock that needs a look: shortages, units the product card lacks. Only set on that response.</summary>
    public IReadOnlyList<string> StockWarnings { get; init; } = [];

    public static InvoiceDto From(Invoice invoice) =>
        new(invoice.Id, invoice.DocumentNumber, invoice.InvoiceType, invoice.Status, invoice.DocumentType,
            invoice.Scenario, invoice.Kind, invoice.Ettn, invoice.CustomerId, invoice.CustomerName,
            InvoicePartyDto.From(invoice.Party), invoice.InvoiceDate, invoice.DueDate, invoice.Currency,
            invoice.ExchangeRate, invoice.ReturnInvoiceNumber, invoice.ReturnInvoiceDate, invoice.SubTotal,
            invoice.DiscountTotal, invoice.VatTotal, invoice.WithholdingTotal, invoice.Total, invoice.PayableTotal,
            invoice.Notes, invoice.Lines.OrderBy(l => l.LineNumber).Select(InvoiceLineDto.From).ToList(),
            invoice.Status == InvoiceStatus.Draft ? invoice.GetIssueProblems() : [], invoice.PaymentIban,
            invoice.InvoiceDiscountRate, invoice.InvoiceDiscountAmount, invoice.RoundingAmount, invoice.IssueTime,
            invoice.ReplacesDespatch, invoice.DocumentSeriesId, invoice.PaymentMeansCode, invoice.PaymentDueDate,
            invoice.PaymentNote, invoice.DespatchReferences.Select(r => new DocumentReferenceDto(r.Number, r.Date)).ToList(),
            invoice.OrderNumber, invoice.OrderDate, invoice.CategoryId, invoice.FolderId, invoice.TagIds.ToList());
}

/// <summary>An invoice's e-document journey as the list shows it; null when it was never sent.</summary>
public record InvoiceEDocumentDto(EDocumentSubmissionStatus Status, string? ProviderStatus, string? Detail, DateTime QueuedAt,
    DateTime? SentAt);

public record InvoiceSummaryDto(
    Guid Id,
    string? DocumentNumber,
    InvoiceType InvoiceType,
    InvoiceStatus Status,
    EDocumentType DocumentType,
    InvoiceScenario? Scenario,
    InvoiceKind Kind,
    Guid? Ettn,
    Guid? CustomerId,
    string? CustomerName,
    string? TaxNumber,
    DateTime InvoiceDate,
    DateTime? DueDate,
    CurrencyCode Currency,
    decimal Total,
    decimal PayableTotal,
    InvoiceEDocumentDto? EDocument,
    Guid? CategoryId,
    Guid? FolderId,
    IReadOnlyList<Guid> TagIds,
    ClassificationLabelsDto? Classification)
{
    public static InvoiceSummaryDto From(Invoice invoice, EDocumentState? eDocument = null,
        ClassificationLabeler? labeler = null) =>
        new(invoice.Id, invoice.DocumentNumber, invoice.InvoiceType, invoice.Status, invoice.DocumentType,
            invoice.Scenario, invoice.Kind, invoice.Ettn, invoice.CustomerId, invoice.CustomerName ?? invoice.Party.Name,
            invoice.Party.TaxNumber, invoice.InvoiceDate, invoice.DueDate, invoice.Currency, invoice.Total,
            invoice.PayableTotal,
            eDocument is null
                ? null
                : new InvoiceEDocumentDto(eDocument.Status, eDocument.ProviderStatus, eDocument.Detail, eDocument.QueuedAt,
                    eDocument.SentAt),
            invoice.CategoryId, invoice.FolderId, invoice.TagIds,
            labeler?.Label(invoice.CategoryId, invoice.FolderId, invoice.TagIds));
}
