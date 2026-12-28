using BuildingBlocks.Application.Messaging;
using CompanySettings.Contracts;
using Finance.Application.Abstractions;
using Finance.Application.Features.Accounts.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.Accounts.Queries.ListAccounts;

public sealed class ListAccountsQueryHandler : IQueryHandler<ListAccountsQuery, IReadOnlyList<FinancialAccountDto>>
{
    private readonly IFinanceDbContext _db;
    private readonly ICompanyBankAccountReader? _bankAccountReader;

    public ListAccountsQueryHandler(IFinanceDbContext db, ICompanyBankAccountReader? bankAccountReader = null)
    {
        _db = db;
        _bankAccountReader = bankAccountReader;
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

        if (request.IsDefault.HasValue)
        {
            query = query.Where(a => a.IsDefault == request.IsDefault.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Q))
        {
            var term = request.Q.Trim().ToLowerInvariant();
            query = query.Where(a =>
                a.Name.ToLower().Contains(term)
                || (a.Code != null && a.Code.ToLower().Contains(term)));
        }

        var rows = await (
            from a in query
            join b in _db.BranchSnapshots.AsNoTracking() on a.BranchId equals b.Id into branches
            from branch in branches.DefaultIfEmpty()
            select new
            {
                Account = a,
                BranchCode = branch != null ? branch.Code : null,
                BranchName = branch != null ? branch.Name : null
            })
            .ToListAsync(cancellationToken);

        IReadOnlyDictionary<Guid, CompanyBankAccountSummary>? bankMap = null;
        if (_bankAccountReader is not null)
        {
            var bankIds = rows
                .Where(r => r.Account.CompanyBankAccountId.HasValue)
                .Select(r => r.Account.CompanyBankAccountId!.Value)
                .Distinct()
                .ToArray();
            if (bankIds.Length > 0)
            {
                bankMap = await _bankAccountReader.GetByIdsAsync(bankIds, cancellationToken);
            }
        }

        var dtos = rows.Select(r =>
        {
            CompanyBankAccountSummary? bank = null;
            if (bankMap is not null && r.Account.CompanyBankAccountId is { } bankId)
            {
                bankMap.TryGetValue(bankId, out bank);
            }

            return FinancialAccountDto.From(r.Account, bank, r.BranchCode, r.BranchName);
        });

        var ordered = (request.SortBy?.Trim().ToLowerInvariant(), request.SortDesc) switch
        {
            ("branchname", false) => dtos.OrderBy(d => d.BranchName).ThenByDescending(d => d.IsDefault).ThenBy(d => d.Name),
            ("branchname", true) => dtos.OrderByDescending(d => d.BranchName).ThenByDescending(d => d.IsDefault).ThenBy(d => d.Name),
            ("isdefault", false) => dtos.OrderBy(d => d.IsDefault).ThenBy(d => d.Name),
            ("isdefault", true) => dtos.OrderByDescending(d => d.IsDefault).ThenBy(d => d.Name),
            ("name", false) => dtos.OrderBy(d => d.Name),
            ("name", true) => dtos.OrderByDescending(d => d.Name),
            ("currentbalance", false) => dtos.OrderBy(d => d.CurrentBalance).ThenBy(d => d.Name),
            ("currentbalance", true) => dtos.OrderByDescending(d => d.CurrentBalance).ThenBy(d => d.Name),
            _ => dtos.OrderBy(d => d.AccountType).ThenBy(d => d.Currency).ThenByDescending(d => d.IsDefault).ThenBy(d => d.Name)
        };

        return ordered.ToList();
    }
}
