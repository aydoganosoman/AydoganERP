using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Abstractions;
using EInvoice.Application.Features.InvoiceInbox.Dtos;
using EInvoice.Domain;
using Microsoft.EntityFrameworkCore;

namespace EInvoice.Application.Features.InvoiceInbox.Queries.GetIncomingInvoice;

public class GetIncomingInvoiceQueryHandler : IQueryHandler<GetIncomingInvoiceQuery, IncomingInvoiceDto>
{
    private readonly IEInvoiceDbContext _db;
    private readonly TimeProvider _time;

    public GetIncomingInvoiceQueryHandler(IEInvoiceDbContext db, TimeProvider time)
    {
        _db = db;
        _time = time;
    }

    public async Task<IncomingInvoiceDto> Handle(GetIncomingInvoiceQuery request, CancellationToken cancellationToken)
    {
        var invoice = await _db.IncomingInvoices.AsNoTracking().FirstOrDefaultAsync(i => i.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(IncomingInvoice), request.Id);
        return IncomingInvoiceDto.From(invoice, _time.GetUtcNow().UtcDateTime);
    }
}
