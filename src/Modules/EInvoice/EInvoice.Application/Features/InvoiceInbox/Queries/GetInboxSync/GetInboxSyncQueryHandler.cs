using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Abstractions;
using EInvoice.Application.Features.InvoiceInbox.Dtos;
using Microsoft.EntityFrameworkCore;

namespace EInvoice.Application.Features.InvoiceInbox.Queries.GetInboxSync;

public class GetInboxSyncQueryHandler : IQueryHandler<GetInboxSyncQuery, InboxSyncDto>
{
    private readonly IEInvoiceDbContext _db;

    public GetInboxSyncQueryHandler(IEInvoiceDbContext db) => _db = db;

    public async Task<InboxSyncDto> Handle(GetInboxSyncQuery request, CancellationToken cancellationToken) =>
        InboxSyncDto.From(await _db.InboxSyncs.AsNoTracking().FirstOrDefaultAsync(cancellationToken));
}
