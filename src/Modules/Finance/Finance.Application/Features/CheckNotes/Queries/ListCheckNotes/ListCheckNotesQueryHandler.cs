using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.CheckNotes.Dtos;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.CheckNotes.Queries.ListCheckNotes;

public sealed class ListCheckNotesQueryHandler : IQueryHandler<ListCheckNotesQuery, PagedResult<CheckNoteDto>>
{
    private readonly IFinanceDbContext _db;

    public ListCheckNotesQueryHandler(IFinanceDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<CheckNoteDto>> Handle(ListCheckNotesQuery request, CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 200);

        var query = _db.CheckNotes.AsNoTracking();

        if (request.Kind.HasValue)
        {
            query = query.Where(c => c.Kind == request.Kind.Value);
        }

        if (request.Direction.HasValue)
        {
            query = query.Where(c => c.Direction == request.Direction.Value);
        }

        if (request.Status.HasValue)
        {
            query = query.Where(c => c.Status == request.Status.Value);
        }

        if (request.CustomerId is { } customerId)
        {
            query = query.Where(c => c.CustomerId == customerId || c.EndorsedToCustomerId == customerId);
        }

        if (request.BranchId is { } branchId)
        {
            query = query.Where(c => c.BranchId == branchId);
        }

        if (!string.IsNullOrWhiteSpace(request.BankCode))
        {
            var bankCode = request.BankCode.Trim().ToUpperInvariant();
            query = query.Where(c => c.BankCode == bankCode);
        }

        if (request.BankAccountId is { } bankAccountId)
        {
            query = query.Where(c => c.BankAccountId == bankAccountId);
        }

        if (!string.IsNullOrWhiteSpace(request.Currency))
        {
            var currency = request.Currency.Trim().ToUpperInvariant();
            query = query.Where(c => c.Currency == currency);
        }

        if (request.DueFrom is { } dueFrom)
        {
            var fromUtc = dueFrom.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(c => c.DueDate >= fromUtc);
        }

        if (request.DueTo is { } dueTo)
        {
            var toExclusiveUtc = dueTo.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(c => c.DueDate < toExclusiveUtc);
        }

        if (!string.IsNullOrWhiteSpace(request.Q))
        {
            var term = request.Q.Trim().ToLowerInvariant();
            query = query.Where(c =>
                c.DocumentNumber.ToLower().Contains(term)
                || (c.PortfolioNumber != null && c.PortfolioNumber.ToLower().Contains(term))
                || (c.BankName != null && c.BankName.ToLower().Contains(term))
                || (c.DrawerName != null && c.DrawerName.ToLower().Contains(term))
                || (c.Notes != null && c.Notes.ToLower().Contains(term))
            );
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(c => c.DueDate)
            .ThenByDescending(c => c.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<CheckNoteDto>(items.Select(CheckNoteDto.From).ToList(), page, pageSize, total);
    }
}
