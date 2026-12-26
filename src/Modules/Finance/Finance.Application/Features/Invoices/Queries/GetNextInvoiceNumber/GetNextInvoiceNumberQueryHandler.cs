using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using CompanySettings.Contracts;
using Finance.Application.Abstractions;
using Finance.Application.Features.Invoices.Common;
using Finance.Application.Features.Invoices.Dtos;
using Finance.Domain.Entities;
using Finance.Domain.Enums;

namespace Finance.Application.Features.Invoices.Queries.GetNextInvoiceNumber;

public class GetNextInvoiceNumberQueryHandler : IQueryHandler<GetNextInvoiceNumberQuery, NextInvoiceNumberDto>
{
    private readonly IFinanceDbContext _db;
    private readonly IDocumentNumberAllocator _numbers;
    private readonly ITenantContext _context;

    public GetNextInvoiceNumberQueryHandler(IFinanceDbContext db, IDocumentNumberAllocator numbers, ITenantContext context)
    {
        _db = db;
        _numbers = numbers;
        _context = context;
    }

    public async Task<NextInvoiceNumberDto> Handle(GetNextInvoiceNumberQuery request, CancellationToken cancellationToken)
    {
        if (request.InvoiceType != InvoiceType.Outgoing || InvoiceNumbering.SeriesType(request.DocumentType) is not { } type)
        {
            return new NextInvoiceNumberDto(null);
        }

        var transaction = _db.CurrentDbTransaction
            ?? throw new InvalidOperationException("The query must run inside the request transaction.");
        var date = request.InvoiceDate ?? DateTime.UtcNow;
        var year = (date.Kind == DateTimeKind.Utc ? TurkeyTime.FromUtc(date) : date).Year;
        return new NextInvoiceNumberDto(await _numbers.PeekAsync(type, year, transaction, request.SeriesId, _context.BranchId, cancellationToken));
    }
}
