using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Invoices.Dtos;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Orders.Contracts;
using Orders.Contracts.Enums;

namespace Finance.Application.Features.Invoices.Queries.GetInvoiceById;

public class GetInvoiceByIdQueryHandler : IQueryHandler<GetInvoiceByIdQuery, InvoiceDto>
{
    private readonly IFinanceDbContext _db;
    private readonly IOrderLinkReader? _orderLinks;

    public GetInvoiceByIdQueryHandler(IFinanceDbContext db, IOrderLinkReader? orderLinks = null)
    {
        _db = db;
        _orderLinks = orderLinks;
    }

    public async Task<InvoiceDto> Handle(GetInvoiceByIdQuery request, CancellationToken cancellationToken)
    {
        var invoice = await _db.Invoices.AsNoTracking()
            .Include(i => i.Lines)
            .FirstOrDefaultAsync(i => i.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Invoice), request.Id);

        var linkedOrders = _orderLinks is not null
            ? await _orderLinks.GetLinkedOrdersForDocumentAsync(OrderTargetDocumentType.Invoice, invoice.Id, cancellationToken)
            : null;

        return InvoiceDto.From(invoice, linkedOrders);
    }
}
