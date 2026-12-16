using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Models;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Invoices;

public record ListInvoicesQuery(
    int Page = 1,
    int PageSize = 20,
    InvoiceType? Type = null,
    InvoiceStatus? Status = null)
    : IRequest<PagedResult<InvoiceSummaryDto>>, IFinanceRequest;

public class ListInvoicesHandler : IRequestHandler<ListInvoicesQuery, PagedResult<InvoiceSummaryDto>>
{
    private readonly IFinanceDbContext _db;

    public ListInvoicesHandler(IFinanceDbContext db) => _db = db;

    public async Task<PagedResult<InvoiceSummaryDto>> Handle(ListInvoicesQuery request, CancellationToken cancellationToken)
    {
        var query = _db.Invoices.AsNoTracking().AsQueryable();

        if (request.Type.HasValue)
            query = query.Where(i => i.InvoiceType == request.Type.Value);

        if (request.Status.HasValue)
            query = query.Where(i => i.Status == request.Status.Value);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(i => i.InvoiceDate)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<InvoiceSummaryDto>(
            items.Select(InvoiceSummaryDto.From).ToList(),
            request.Page, request.PageSize, total);
    }
}

public record GetInvoiceByIdQuery(Guid Id) : IRequest<InvoiceDto>, IFinanceRequest;

public class GetInvoiceByIdHandler : IRequestHandler<GetInvoiceByIdQuery, InvoiceDto>
{
    private readonly IFinanceDbContext _db;

    public GetInvoiceByIdHandler(IFinanceDbContext db) => _db = db;

    public async Task<InvoiceDto> Handle(GetInvoiceByIdQuery request, CancellationToken cancellationToken)
    {
        var invoice = await _db.Invoices.AsNoTracking()
            .Include(i => i.Lines)
            .FirstOrDefaultAsync(i => i.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Invoice), request.Id);

        return InvoiceDto.From(invoice);
    }
}
