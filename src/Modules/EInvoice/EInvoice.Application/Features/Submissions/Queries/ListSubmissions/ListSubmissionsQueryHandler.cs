using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Abstractions;
using EInvoice.Application.Features.Submissions.Dtos;
using Finance.Contracts;
using Microsoft.EntityFrameworkCore;

namespace EInvoice.Application.Features.Submissions.Queries.ListSubmissions;

public class ListSubmissionsQueryHandler : IQueryHandler<ListSubmissionsQuery, PagedResult<SubmissionDto>>
{
    private readonly IEInvoiceDbContext _db;
    private readonly IDocumentPartyDirectory? _parties;

    public ListSubmissionsQueryHandler(IEInvoiceDbContext db, IEnumerable<IDocumentPartyDirectory> parties)
    {
        _db = db;
        _parties = parties.FirstOrDefault();
    }

    public async Task<PagedResult<SubmissionDto>> Handle(ListSubmissionsQuery request, CancellationToken cancellationToken)
    {
        var query = _db.Submissions.AsNoTracking();
        if (request.Statuses is { Count: > 0 })
        {
            var statuses = request.Statuses.ToList();
            query = query.Where(s => statuses.Contains(s.Status));
        }

        var from = TurkeyDateRange.StartUtc(request.From);
        if (from.HasValue)
        {
            query = query.Where(s => s.QueuedAt >= from.Value);
        }

        var to = TurkeyDateRange.EndUtcExclusive(request.To);
        if (to.HasValue)
        {
            query = query.Where(s => s.QueuedAt < to.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var text = request.Search.Trim();
            var pattern = "%" + text.ToLowerInvariant().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            var byParty = _parties is null ? [] : (await _parties.FindAsync(text, cancellationToken)).ToList();
            query = query.Where(s => EF.Functions.Like(s.DocumentNumber.ToLower(), pattern, "\\") || byParty.Contains(s.InvoiceId));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(s => s.QueuedAt).ThenByDescending(s => s.Id)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        var names = _parties is null || items.Count == 0
            ? new Dictionary<Guid, DocumentPartyName>()
            : await _parties.GetAsync(items.Select(s => s.InvoiceId).ToList(), cancellationToken);

        var dtos = items.Select(s => names.TryGetValue(s.InvoiceId, out var party)
            ? SubmissionDto.From(s) with { ReceiverName = party.Name, ReceiverTaxNumber = party.TaxNumber }
            : SubmissionDto.From(s)).ToList();
        return new PagedResult<SubmissionDto>(dtos, request.Page, request.PageSize, total);
    }
}
