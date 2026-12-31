using BuildingBlocks.Application.Enums;
using BuildingBlocks.Application.OpenApi;
using Finance.Domain.Entities;
using Finance.Domain.Enums;
using Orders.Contracts;

namespace Finance.Application.Features.Invoices.Dtos;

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
    string Currency,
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
    IReadOnlyList<Guid> TagIds,
    string? IncotermsCode = null,
    string? TransportModeCode = null,
    decimal PaidAmount = 0m,
    decimal RemainingAmount = 0m,
    InvoicePaymentStatus PaymentStatus = InvoicePaymentStatus.Unpaid,
    Guid? WarehouseId = null,
    [property: ApiField(SourceModule = "Orders", Freshness = DataFreshness.Realtime)]
    IReadOnlyList<LinkedOrderSummary>? LinkedOrders = null)
{
    /// <summary>IssueProblems lets the screen show, before issuing, what a draft still lacks.</summary>
    public static InvoiceDto From(Invoice invoice, IReadOnlyList<LinkedOrderSummary>? linkedOrders = null) =>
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
            invoice.OrderNumber, invoice.OrderDate, invoice.CategoryId, invoice.FolderId, invoice.TagIds.ToList(),
            invoice.IncotermsCode, invoice.TransportModeCode,
            invoice.PaidAmount, invoice.RemainingAmount, invoice.PaymentStatus, invoice.WarehouseId, linkedOrders);
}
