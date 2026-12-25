using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Allocations.Dtos;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Finance.Domain.Enums;

namespace Finance.Application.Features.Allocations.Queries.ListOpenInvoices;

public sealed class ListOpenInvoicesQueryHandler : IQueryHandler<ListOpenInvoicesQuery, IReadOnlyList<OpenInvoiceDto>>
{
    private readonly IFinanceDbContext _db;

    public ListOpenInvoicesQueryHandler(IFinanceDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<OpenInvoiceDto>> Handle(
        ListOpenInvoicesQuery request,
        CancellationToken cancellationToken)
    {
        var asOf = request.AsOf ?? DateOnly.FromDateTime(TurkeyTime.FromUtc(DateTime.UtcNow));

        var query = _db.Invoices
            .AsNoTracking()
            .Where(i => i.Status == InvoiceStatus.Issued && i.PaymentStatus != InvoicePaymentStatus.Paid);

        if (request.CustomerId is { } customerId)
        {
            query = query.Where(i => i.CustomerId == customerId);
        }

        if (request.InvoiceType.HasValue)
        {
            query = query.Where(i => i.InvoiceType == request.InvoiceType.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Currency))
        {
            var currency = request.Currency.Trim().ToUpperInvariant();
            query = query.Where(i => i.Currency == currency);
        }

        var rows = await query
            .OrderBy(i => i.DueDate ?? i.InvoiceDate)
            .ThenBy(i => i.InvoiceDate)
            .Select(i => new
            {
                i.Id,
                i.DocumentNumber,
                i.InvoiceType,
                i.CustomerId,
                CustomerName = i.CustomerName ?? i.Party.Name,
                i.InvoiceDate,
                i.DueDate,
                i.Currency,
                i.PayableTotal,
                i.PaidAmount,
                i.PaymentStatus
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(i =>
            {
                var remaining = Math.Max(0m, Math.Round(i.PayableTotal - i.PaidAmount, 2, MidpointRounding.AwayFromZero));
                var dueDate = DateOnly.FromDateTime(i.DueDate ?? i.InvoiceDate);
                var overdueDays = Math.Max(0, asOf.DayNumber - dueDate.DayNumber);
                return new OpenInvoiceDto(
                    i.Id,
                    i.DocumentNumber,
                    i.InvoiceType,
                    i.CustomerId,
                    i.CustomerName,
                    i.InvoiceDate,
                    i.DueDate,
                    i.Currency,
                    i.PayableTotal,
                    i.PaidAmount,
                    remaining,
                    i.PaymentStatus,
                    overdueDays);
            })
            .Where(i => i.RemainingAmount > 0m)
            .ToList();
    }
}
