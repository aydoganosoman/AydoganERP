using BuildingBlocks.Application.Messaging;
using Inventory.Application.Features.StockVouchers.Commands.CreateStockVoucher;
using Inventory.Application.Features.StockVouchers.Commands.PostStockVoucher;
using Inventory.Application.Features.StockVouchers.Common;
using Inventory.Contracts;
using Inventory.Domain.Entities;
using Inventory.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Inventory.Domain.Enums;

namespace Inventory.Infrastructure.Services;

/// <summary>Creates (and optionally posts) a receipt voucher from a received e-despatch.</summary>
public class StockReceiptImporter(InventoryDbContext db, ISender sender) : IStockReceiptImporter
{
    public async Task<IncomingDespatchReceiptResult> ImportAsync(
        IncomingDespatchReceiptRequest request,
        CancellationToken cancellationToken = default)
    {
        var ownTransaction = db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync(cancellationToken)
            : null;
        try
        {
            var reference = request.DocumentNumber.Trim();
            var existing = await db.StockVouchers.AsNoTracking()
                .FirstOrDefaultAsync(v =>
                    v.VoucherType == StockVoucherType.Receipt &&
                    v.ReferenceDocument == reference &&
                    v.Status != StockVoucherStatus.Cancelled,
                    cancellationToken);

            if (existing is not null)
            {
                return new IncomingDespatchReceiptResult(
                    existing.Id, existing.VoucherNumber, existing.Status == StockVoucherStatus.Posted, []);
            }
        }
        finally
        {
            if (ownTransaction is not null)
            {
                await ownTransaction.DisposeAsync();
            }
        }

        var lines = request.Lines.Select(l => new StockVoucherLineInput(
            l.ProductId,
            l.Quantity,
            l.UnitCode,
            UnitCost: null,
            l.Notes,
            l.LocationId,
            TargetLocationId: null,
            l.LotNumber,
            l.ExpiryDate,
            l.SerialNumbers)).ToList();

        var created = await sender.Send(new CreateStockVoucherCommand(
            StockVoucherType.Receipt,
            request.WarehouseId,
            request.ReceiptDate,
            lines,
            ReasonCode: "EIRSALIYE",
            ReferenceDocument: request.DocumentNumber.Trim(),
            Notes: request.Notes ?? $"Gelen e-irsaliye {request.DocumentNumber}"),
            cancellationToken);

        if (!request.AutoPost)
        {
            return new IncomingDespatchReceiptResult(created.Id, created.VoucherNumber, Posted: false, []);
        }

        var posted = await sender.Send(new PostStockVoucherCommand(created.Id), cancellationToken);
        return new IncomingDespatchReceiptResult(
            posted.Id, posted.VoucherNumber, posted.Status == StockVoucherStatus.Posted, posted.Warnings ?? []);
    }
}
