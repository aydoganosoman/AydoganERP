using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Transactions.Dtos;
using Finance.Domain.Entities;
using Finance.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.Transactions.Queries.ListTransactions;

public sealed class ListTransactionsQueryHandler : IQueryHandler<ListTransactionsQuery, PagedResult<FinancialTransactionDto>>
{
    private readonly IFinanceDbContext _db;

    public ListTransactionsQueryHandler(IFinanceDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<FinancialTransactionDto>> Handle(
        ListTransactionsQuery request,
        CancellationToken cancellationToken
    )
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 200);

        var query = _db.FinancialTransactions.AsNoTracking();

        if (!request.IncludeReversed)
        {
            query = query.Where(t => !t.IsReversed && t.TransactionType != FinancialTransactionType.Reversal);
        }

        if (request.TransactionType.HasValue)
        {
            query = query.Where(t => t.TransactionType == request.TransactionType.Value);
        }

        if (request.AccountId is { } accountId)
        {
            query = query.Where(t => t.AccountId == accountId || t.CounterAccountId == accountId);
        }

        if (request.CustomerId is { } customerId)
        {
            query = query.Where(t => t.CustomerId == customerId);
        }

        if (request.BranchId is { } branchId)
        {
            query = query.Where(t => t.BranchId == branchId || t.TargetBranchId == branchId);
        }

        if (!string.IsNullOrWhiteSpace(request.Currency))
        {
            var currency = request.Currency.Trim().ToUpperInvariant();
            query = query.Where(t => t.Currency == currency || t.CounterCurrency == currency);
        }

        if (request.From is { } fromDate)
        {
            var fromUtc = TurkeyTime.StartOfDayUtc(fromDate);
            query = query.Where(t => t.TransactionDate >= fromUtc);
        }

        if (request.To is { } toDate)
        {
            var toExclusiveUtc = TurkeyTime.StartOfDayUtc(toDate.AddDays(1));
            query = query.Where(t => t.TransactionDate < toExclusiveUtc);
        }

        if (!string.IsNullOrWhiteSpace(request.Q))
        {
            var term = request.Q.Trim().ToLowerInvariant();
            query = query.Where(t =>
                (t.DocumentNumber != null && t.DocumentNumber.ToLower().Contains(term))
                || (t.Description != null && t.Description.ToLower().Contains(term))
                || (t.ExternalReference != null && t.ExternalReference.ToLower().Contains(term))
                || (t.ApprovalCode != null && t.ApprovalCode.ToLower().Contains(term))
            );
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(t => t.TransactionDate)
            .ThenByDescending(t => t.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<FinancialTransactionDto>(
            items.Select(FinancialTransactionDto.From).ToList(),
            page,
            pageSize,
            total
        );
    }
}
