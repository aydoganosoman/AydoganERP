using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Abstractions;
using EInvoice.Application.Features.InvoiceInbox.Dtos;
using Microsoft.EntityFrameworkCore;

namespace EInvoice.Application.Features.InvoiceInbox.Queries.ListIncomingInvoices;

public class ListIncomingInvoicesQueryHandler : IQueryHandler<ListIncomingInvoicesQuery, PagedResult<IncomingInvoiceDto>>
{
    private readonly IEInvoiceDbContext _db;
    private readonly TimeProvider _time;

    public ListIncomingInvoicesQueryHandler(IEInvoiceDbContext db, TimeProvider time)
    {
        _db = db;
        _time = time;
    }

    public async Task<PagedResult<IncomingInvoiceDto>> Handle(ListIncomingInvoicesQuery request, CancellationToken cancellationToken)
    {
        var query = _db.IncomingInvoices.AsNoTracking();
        if (request.Status.HasValue)
        {
            query = query.Where(i => i.Status == request.Status.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var pattern = "%" + request.Search.Trim().ToLowerInvariant()
                .Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            query = query.Where(i => EF.Functions.Like(i.DocumentNumber.ToLower(), pattern, "\\")
                                     || EF.Functions.Like(i.SenderName.ToLower(), pattern, "\\")
                                     || EF.Functions.Like(i.SenderTaxNumber, pattern, "\\"));
        }

        if (request.ReceivedFrom.HasValue)
        {
            query = query.Where(i => i.ReceivedAt >= request.ReceivedFrom.Value);
        }

        if (request.ReceivedTo.HasValue)
        {
            query = query.Where(i => i.ReceivedAt < request.ReceivedTo.Value);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(i => i.ReceivedAt).ThenByDescending(i => i.Id)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        var now = _time.GetUtcNow().UtcDateTime;
        return new PagedResult<IncomingInvoiceDto>(items.Select(i => IncomingInvoiceDto.From(i, now)).ToList(),
            request.Page, request.PageSize, total);
    }
}
