using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.CommercialReceipts.Dtos;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.CommercialReceipts.Commands.ConvertReceiptsToInvoice;

public sealed class ConvertReceiptsToInvoiceCommandHandler
    : ICommandHandler<ConvertReceiptsToInvoiceCommand, ConvertReceiptsToInvoiceResult>
{
    private readonly IFinanceDbContext _db;
    private readonly TimeProvider _time;

    public ConvertReceiptsToInvoiceCommandHandler(IFinanceDbContext db, TimeProvider time)
    {
        _db = db;
        _time = time;
    }

    public async Task<ConvertReceiptsToInvoiceResult> Handle(
        ConvertReceiptsToInvoiceCommand request,
        CancellationToken cancellationToken)
    {
        var ids = request.ReceiptIds.Distinct().ToList();
        var receipts = await _db.CommercialReceipts
            .Include(r => r.Lines)
            .Where(r => ids.Contains(r.Id))
            .ToListAsync(cancellationToken);

        var missing = ids.FirstOrDefault(id => receipts.All(r => r.Id != id));
        if (missing != Guid.Empty)
        {
            throw new NotFoundException(nameof(CommercialReceipt), missing);
        }

        var first = receipts[0];
        var party = request.Party is not null
            ? request.Party.ToDomain()
            : InvoiceParty.Empty with { Name = first.CustomerName ?? "Perakende Müşteri" };

        var invoiceDate = request.InvoiceDate ?? _time.GetUtcNow().UtcDateTime;
        var invoice = CommercialReceiptInvoicing.CreateInvoice(
            receipts,
            party,
            request.CustomerId,
            request.DocumentType,
            request.Scenario,
            invoiceDate,
            request.ReturnInvoiceNumber,
            request.ReturnInvoiceDate);

        _db.Invoices.Add(invoice);
        await _db.SaveChangesAsync(cancellationToken);

        return new ConvertReceiptsToInvoiceResult(invoice.Id, receipts.Count);
    }
}
