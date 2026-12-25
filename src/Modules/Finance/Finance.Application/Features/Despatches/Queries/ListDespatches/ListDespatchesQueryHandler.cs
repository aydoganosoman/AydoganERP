using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Classification.Common;
using Finance.Application.Features.Despatches.Dtos;
using Finance.Application.Features.Invoices.Dtos;
using Finance.Contracts;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Shared.Contracts;
using Finance.Domain.Enums;

namespace Finance.Application.Features.Despatches.Queries.ListDespatches;

public class ListDespatchesQueryHandler : IQueryHandler<ListDespatchesQuery, PagedResult<DespatchSummaryDto>>
{
    private readonly IFinanceDbContext _db;
    private readonly IEDocumentStates? _eDocuments;
    private readonly IClassificationDirectory? _classifications;

    public ListDespatchesQueryHandler(IFinanceDbContext db, IEnumerable<IEDocumentStates> eDocuments,
        IEnumerable<IClassificationDirectory> classifications)
    {
        _db = db;
        _eDocuments = eDocuments.FirstOrDefault();
        _classifications = classifications.FirstOrDefault();
    }

    public async Task<PagedResult<DespatchSummaryDto>> Handle(ListDespatchesQuery request, CancellationToken cancellationToken)
    {
        var query = _db.Despatches.AsNoTracking().AsQueryable();
        if (request.Status.HasValue)
        {
            query = query.Where(d => d.Status == request.Status.Value);
        }

        if (request.Invoiced.HasValue)
        {
            query = request.Invoiced.Value ? query.Where(d => d.InvoiceId != null) : query.Where(d => d.InvoiceId == null);
        }

        if (request.CategoryId.HasValue)
        {
            query = query.Where(d => d.CategoryId == request.CategoryId.Value);
        }

        if (request.FolderId.HasValue)
        {
            query = query.Where(d => d.FolderId == request.FolderId.Value);
        }

        if (request.TagIds is { Count: > 0 })
        {
            var tagIds = request.TagIds.ToList();
            query = query.Where(d => d.TagIds.Any(t => tagIds.Contains(t)));
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var pattern = "%" + request.Search.Trim().ToLowerInvariant().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            query = query.Where(d => EF.Functions.Like((d.CustomerName ?? "").ToLower(), pattern, "\\")
                                     || EF.Functions.Like((d.DocumentNumber ?? "").ToLower(), pattern, "\\")
                                     || EF.Functions.Like(d.Party.TaxNumber ?? "", pattern, "\\"));
        }

        var from = TurkeyDateRange.StartUtc(request.From);
        if (from.HasValue)
        {
            query = query.Where(d => d.DespatchDate >= from.Value);
        }

        var to = TurkeyDateRange.EndUtcExclusive(request.To);
        if (to.HasValue)
        {
            query = query.Where(d => d.DespatchDate < to.Value);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(d => d.DespatchDate)
            .ThenByDescending(d => d.DocumentNumber)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(d => new DespatchSummaryDto(d.Id, d.DocumentNumber, d.Status, d.Ettn, d.DespatchDate, d.ShipmentDate,
                d.CustomerId, d.CustomerName, d.Party.TaxNumber, d.Lines.Count, d.InvoiceId,
                _db.Invoices.Where(i => i.Id == d.InvoiceId).Select(i => i.DocumentNumber).FirstOrDefault(), null,
                d.CategoryId, d.FolderId, d.TagIds, null))
            .ToListAsync(cancellationToken);

        var labeler = await Classifications.LabelerAsync(_classifications,
            items.Any(d => d.CategoryId.HasValue || d.FolderId.HasValue || d.TagIds.Count > 0), cancellationToken);
        if (labeler is not null)
        {
            items = items.Select(d => d with { Classification = labeler.Label(d.CategoryId, d.FolderId, d.TagIds) }).ToList();
        }

        // Only issued despatches can have been sent.
        var issued = items.Where(d => d.Status == DespatchStatus.Issued).Select(d => d.Id).ToList();
        if (_eDocuments is not null && issued.Count > 0)
        {
            var states = (await _eDocuments.GetAsync(issued, cancellationToken)).ToDictionary(s => s.DocumentId);
            items = items.Select(d => states.TryGetValue(d.Id, out var state)
                    ? d with
                    {
                        EDocument = new InvoiceEDocumentDto(state.Status, state.ProviderStatus, state.Detail, state.QueuedAt,
                            state.SentAt)
                    }
                    : d)
                .ToList();
        }

        return new PagedResult<DespatchSummaryDto>(items, request.Page, request.PageSize, total);
    }
}
