using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Despatches.Dtos;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Orders.Contracts;
using Orders.Contracts.Enums;

namespace Finance.Application.Features.Despatches.Queries.GetDespatchById;

public class GetDespatchByIdQueryHandler : IQueryHandler<GetDespatchByIdQuery, DespatchDto>
{
    private readonly IFinanceDbContext _db;
    private readonly IOrderLinkReader? _orderLinks;

    public GetDespatchByIdQueryHandler(IFinanceDbContext db, IOrderLinkReader? orderLinks = null)
    {
        _db = db;
        _orderLinks = orderLinks;
    }

    public async Task<DespatchDto> Handle(GetDespatchByIdQuery request, CancellationToken cancellationToken)
    {
        var despatch = await _db.Despatches.AsNoTracking()
            .Include(d => d.Lines)
            .FirstOrDefaultAsync(d => d.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Despatch), request.Id);

        var invoiceNumber = despatch.InvoiceId is { } invoiceId
            ? await _db.Invoices.AsNoTracking()
                .Where(i => i.Id == invoiceId)
                .Select(i => i.DocumentNumber)
                .FirstOrDefaultAsync(cancellationToken)
            : null;

        var linkedOrders = _orderLinks is not null
            ? await _orderLinks.GetLinkedOrdersForDocumentAsync(OrderTargetDocumentType.Despatch, despatch.Id, cancellationToken)
            : null;

        return DespatchDto.From(despatch, invoiceNumber, linkedOrders);
    }
}
