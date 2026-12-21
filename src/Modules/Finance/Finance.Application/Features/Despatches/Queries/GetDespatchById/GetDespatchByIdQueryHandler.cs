using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Despatches.Dtos;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.Despatches.Queries.GetDespatchById;

public class GetDespatchByIdQueryHandler : IQueryHandler<GetDespatchByIdQuery, DespatchDto>
{
    private readonly IFinanceDbContext _db;

    public GetDespatchByIdQueryHandler(IFinanceDbContext db) => _db = db;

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
        return DespatchDto.From(despatch, invoiceNumber);
    }
}
