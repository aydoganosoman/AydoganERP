using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Allocations.Common;
using Finance.Application.Features.CommercialReceipts.Common;
using Finance.Application.Features.CustomerLedger.Common;
using Finance.Application.Features.Despatches.Common;
using Finance.Domain.Entities;
using Finance.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.Invoices.Commands.CancelInvoice;

public class CancelInvoiceCommandHandler : ICommandHandler<CancelInvoiceCommand, bool>
{
    private readonly IFinanceDbContext _db;

    public CancelInvoiceCommandHandler(IFinanceDbContext db)
    {
        _db = db;
    }

    public async Task<bool> Handle(CancelInvoiceCommand request, CancellationToken cancellationToken)
    {
        var invoice = await _db.Invoices
            .FirstOrDefaultAsync(i => i.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Invoice), request.Id);

        var wasDraft = invoice.Status == InvoiceStatus.Draft;
        await PaymentAllocationService.ReleaseByInvoiceAsync(_db, invoice.Id, cancellationToken);
        invoice.Cancel();
        await CustomerLedgerPoster.PostInvoiceCancelledAsync(_db, invoice, cancellationToken);
        await DespatchInvoiceLinks.ReleaseAsync(_db, invoice.Id, cancellationToken);
        if (wasDraft)
        {
            await CommercialReceiptInvoiceLinks.ReleaseAsync(_db, invoice.Id, cancellationToken);
        }
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
