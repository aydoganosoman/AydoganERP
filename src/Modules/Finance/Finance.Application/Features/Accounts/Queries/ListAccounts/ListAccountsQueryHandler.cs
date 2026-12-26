using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Accounts.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.Accounts.Queries.ListAccounts;

public sealed class ListAccountsQueryHandler : IQueryHandler<ListAccountsQuery, IReadOnlyList<FinancialAccountDto>>
{
    private readonly IFinanceDbContext _db;

    public ListAccountsQueryHandler(IFinanceDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<FinancialAccountDto>> Handle(ListAccountsQuery request, CancellationToken cancellationToken)
    {
        var query = _db.FinancialAccounts.AsNoTracking();

        if (request.AccountType.HasValue)
        {
            query = query.Where(a => a.AccountType == request.AccountType.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Currency))
        {
            var currency = request.Currency.Trim().ToUpperInvariant();
            query = query.Where(a => a.Currency == currency);
        }

        if (request.IsActive.HasValue)
        {
            query = query.Where(a => a.IsActive == request.IsActive.Value);
        }

        if (request.BranchId.HasValue)
        {
            query = query.Where(a => a.BranchId == request.BranchId.Value || a.BranchId == null);
        }

        if (!string.IsNullOrWhiteSpace(request.Q))
        {
            var term = request.Q.Trim().ToLowerInvariant();
            query = query.Where(a =>
                a.Name.ToLower().Contains(term)
                || (a.Code != null && a.Code.ToLower().Contains(term)));
        }

        var accounts = await query
            .OrderBy(a => a.AccountType)
            .ThenBy(a => a.Currency)
            .ThenBy(a => a.Name)
            .ToListAsync(cancellationToken);

        return accounts.Select(FinancialAccountDto.From).ToList();
    }
}
