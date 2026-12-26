using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Invoices.Common;
using Finance.Application.Features.Invoices.Dtos;
using Finance.Contracts;
using Microsoft.EntityFrameworkCore;
using Shared.Contracts;

namespace Finance.Application.Features.Invoices.Queries.ListInvoices;

public class ListInvoicesQueryHandler : IQueryHandler<ListInvoicesQuery, PagedResult<InvoiceSummaryDto>>
{
    private readonly IFinanceDbContext _db;
    private readonly IEDocumentStates? _eDocuments;
    private readonly IClassificationDirectory? _classifications;

    public ListInvoicesQueryHandler(IFinanceDbContext db, IEnumerable<IEDocumentStates> eDocuments,
        IEnumerable<IClassificationDirectory> classifications)
    {
        _db = db;
        _eDocuments = eDocuments.FirstOrDefault();
        _classifications = classifications.FirstOrDefault();
    }

    public async Task<PagedResult<InvoiceSummaryDto>> Handle(ListInvoicesQuery request, CancellationToken cancellationToken)
    {
        var query = await InvoiceList.FilterAsync(_db, _eDocuments, request.Filter, cancellationToken);

        var total = await query.CountAsync(cancellationToken);
        var invoices = await InvoiceList.Order(query)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        var items = await InvoiceList.ToSummariesAsync(_db, _eDocuments, _classifications, invoices, cancellationToken);
        return new PagedResult<InvoiceSummaryDto>(items, request.Page, request.PageSize, total);
    }
}
