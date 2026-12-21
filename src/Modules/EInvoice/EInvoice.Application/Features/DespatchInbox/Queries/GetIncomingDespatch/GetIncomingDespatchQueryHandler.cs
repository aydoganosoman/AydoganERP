using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Abstractions;
using EInvoice.Application.Features.DespatchInbox.Dtos;
using EInvoice.Domain;
using Microsoft.EntityFrameworkCore;

namespace EInvoice.Application.Features.DespatchInbox.Queries.GetIncomingDespatch;

public class GetIncomingDespatchQueryHandler : IQueryHandler<GetIncomingDespatchQuery, IncomingDespatchDto>
{
    private readonly IEInvoiceDbContext _db;
    private readonly TimeProvider _time;

    public GetIncomingDespatchQueryHandler(IEInvoiceDbContext db, TimeProvider time)
    {
        _db = db;
        _time = time;
    }

    public async Task<IncomingDespatchDto> Handle(GetIncomingDespatchQuery request, CancellationToken cancellationToken)
    {
        var despatch = await _db.IncomingDespatches.AsNoTracking().FirstOrDefaultAsync(d => d.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(IncomingDespatch), request.Id);
        return IncomingDespatchDto.From(despatch, _time.GetUtcNow().UtcDateTime);
    }
}
