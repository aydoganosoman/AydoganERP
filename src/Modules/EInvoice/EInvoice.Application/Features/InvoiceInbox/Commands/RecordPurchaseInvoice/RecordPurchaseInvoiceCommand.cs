using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Features.InvoiceInbox.Dtos;
using Finance.Contracts;

namespace EInvoice.Application.Features.InvoiceInbox.Commands.RecordPurchaseInvoice;

/// <summary>Records a received invoice as the company's purchase invoice, once.</summary>
public record RecordPurchaseInvoiceCommand(
    Guid Id,
    Guid? CustomerId = null,
    IReadOnlyList<PurchaseLineChoice>? Lines = null,
    Guid? WarehouseId = null)
    : ICommand<PurchaseRecordResult>;
