using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.CommercialReceipts.Dtos;
using Finance.Application.Features.Invoices.Common;
using Finance.Domain.Enums;

namespace Finance.Application.Features.CommercialReceipts.Commands.ConvertReceiptsToInvoice;

public sealed record ConvertReceiptsToInvoiceCommand(
    IReadOnlyList<Guid> ReceiptIds,
    DateTime? InvoiceDate = null,
    EDocumentType DocumentType = EDocumentType.EArchive,
    InvoiceScenario? Scenario = null,
    Guid? CustomerId = null,
    InvoicePartyInput? Party = null,
    string? ReturnInvoiceNumber = null,
    DateTime? ReturnInvoiceDate = null)
    : ICommand<ConvertReceiptsToInvoiceResult>, IFinanceRequest;
