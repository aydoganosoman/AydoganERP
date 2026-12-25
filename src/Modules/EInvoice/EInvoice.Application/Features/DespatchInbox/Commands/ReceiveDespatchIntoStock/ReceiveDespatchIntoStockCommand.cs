using BuildingBlocks.Application.Messaging;
using Inventory.Contracts;

namespace EInvoice.Application.Features.DespatchInbox.Commands.ReceiveDespatchIntoStock;

public record ReceiveDespatchIntoStockCommand(
    Guid IncomingDespatchId,
    Guid WarehouseId,
    DateTime? ReceiptDate,
    IReadOnlyList<IncomingDespatchReceiptLine> Lines,
    bool AutoPost = true,
    string? Notes = null)
    : ICommand<IncomingDespatchReceiptResult>;
