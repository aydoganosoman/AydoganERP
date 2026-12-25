using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using EInvoice.Application.Abstractions;
using EInvoice.Domain;
using Inventory.Contracts;
using Microsoft.EntityFrameworkCore;
using EInvoice.Domain.Enums;

namespace EInvoice.Application.Features.DespatchInbox.Commands.ReceiveDespatchIntoStock;

public class ReceiveDespatchIntoStockCommandHandler(IEInvoiceDbContext db, IStockReceiptImporter importer)
    : ICommandHandler<ReceiveDespatchIntoStockCommand, IncomingDespatchReceiptResult>
{
    public async Task<IncomingDespatchReceiptResult> Handle(
        ReceiveDespatchIntoStockCommand request,
        CancellationToken cancellationToken)
    {
        var ownTransaction = db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync(cancellationToken)
            : null;
        try
        {
            var despatch = await db.IncomingDespatches
                .FirstOrDefaultAsync(d => d.Id == request.IncomingDespatchId, cancellationToken)
                ?? throw new KeyNotFoundException($"{request.IncomingDespatchId} numaralı gelen irsaliye bulunamadı.");

            if (despatch.StockVoucherId is { } existingVoucherId)
            {
                return new IncomingDespatchReceiptResult(existingVoucherId, despatch.DocumentNumber, true, []);
            }

            Guard.Against(despatch.Status == IncomingDespatchStatus.Cancelled,
                "İptal edilmiş irsaliyeden mal kabul yapılamaz.");

            var result = await importer.ImportAsync(
                new IncomingDespatchReceiptRequest(
                    despatch.Id,
                    despatch.DocumentNumber,
                    request.ReceiptDate ?? DateTime.UtcNow,
                    request.WarehouseId,
                    request.Lines,
                    request.AutoPost,
                    request.Notes),
                cancellationToken);

            despatch.LinkStockReceipt(result.VoucherId);
            await db.SaveChangesAsync(cancellationToken);

            if (ownTransaction is not null)
            {
                await ownTransaction.CommitAsync(cancellationToken);
            }

            return result;
        }
        finally
        {
            if (ownTransaction is not null)
            {
                await ownTransaction.DisposeAsync();
            }
        }
    }
}
