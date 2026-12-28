using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Finance.Application.Abstractions;
using Finance.Application.Features.Invoices.Common;
using Finance.Application.Features.Invoices.Dtos;
using Finance.Domain.Entities;
using Finance.Domain.Enums;

namespace Finance.Application.Features.Invoices.Commands.UpdateInvoice;

/// <summary>Replaces the header and all lines of a draft. The direction cannot change.</summary>
public record UpdateInvoiceCommand(
    Guid Id,
    DateTime InvoiceDate,
    Guid? CustomerId = null,
    InvoicePartyInput? Party = null,
    EDocumentType DocumentType = EDocumentType.None,
    InvoiceScenario? Scenario = null,
    InvoiceKind Kind = InvoiceKind.Sale,
    string Currency = CurrencyCodes.Default,
    decimal ExchangeRate = 1,
    DateTime? DueDate = null,
    string? Notes = null,
    string? ReturnInvoiceNumber = null,
    DateTime? ReturnInvoiceDate = null,
    IReadOnlyList<InvoiceLineItem>? Lines = null,
    string? PaymentIban = null,
    decimal? InvoiceDiscountRate = null,
    decimal? InvoiceDiscountAmount = null,
    decimal RoundingAmount = 0,
    TimeOnly? IssueTime = null,
    bool ReplacesDespatch = false,
    Guid? DocumentSeriesId = null,
    string? PaymentMeansCode = null,
    DateTime? PaymentDueDate = null,
    string? PaymentNote = null,
    IReadOnlyList<DocumentReferenceInput>? DespatchReferences = null,
    string? OrderNumber = null,
    DateTime? OrderDate = null,
    Guid? CategoryId = null,
    Guid? FolderId = null,
    IReadOnlyList<Guid>? TagIds = null,
    string? IncotermsCode = null,
    string? TransportModeCode = null,
    Guid? WarehouseId = null,
    string? DocumentNumber = null)
    : ICommand<InvoiceDto>, IFinanceRequest, IInvoiceInput;
