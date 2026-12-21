using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Abstractions;
using EInvoice.Application.Features.DespatchInbox.Dtos;
using Microsoft.EntityFrameworkCore;

namespace EInvoice.Application.Features.DespatchInbox.Queries.ListIncomingDespatches;

public class ListIncomingDespatchesQueryHandler : IQueryHandler<ListIncomingDespatchesQuery, PagedResult<IncomingDespatchDto>>
{
    private readonly IEInvoiceDbContext _db;
    private readonly TimeProvider _time;

    public ListIncomingDespatchesQueryHandler(IEInvoiceDbContext db, TimeProvider time)
    {
        _db = db;
        _time = time;
    }

    public async Task<PagedResult<IncomingDespatchDto>> Handle(ListIncomingDespatchesQuery request, CancellationToken cancellationToken)
    {
        var query = _db.IncomingDespatches.AsNoTracking();
        if (request.Status.HasValue)
        {
            query = query.Where(d => d.Status == request.Status.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var pattern = "%" + request.Search.Trim().ToLowerInvariant()
                .Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            query = query.Where(d => EF.Functions.Like(d.DocumentNumber.ToLower(), pattern, "\\")
                                     || EF.Functions.Like(d.SenderName.ToLower(), pattern, "\\")
                                     || EF.Functions.Like(d.SenderTaxNumber, pattern, "\\"));
        }

        if (request.ReceivedFrom.HasValue)
        {
            query = query.Where(d => d.ReceivedAt >= request.ReceivedFrom.Value);
        }

        if (request.ReceivedTo.HasValue)
        {
            query = query.Where(d => d.ReceivedAt < request.ReceivedTo.Value);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(d => d.ReceivedAt).ThenByDescending(d => d.Id)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);
        var now = _time.GetUtcNow().UtcDateTime;
        return new PagedResult<IncomingDespatchDto>(items.Select(d => IncomingDespatchDto.From(d, now)).ToList(),
            request.Page, request.PageSize, total);
    }
}
