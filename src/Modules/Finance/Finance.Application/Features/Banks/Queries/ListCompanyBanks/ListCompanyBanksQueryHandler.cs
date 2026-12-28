using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Banks.Dtos;
using Finance.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.Banks.Queries.ListCompanyBanks;

public sealed class ListCompanyBanksQueryHandler(IFinanceDbContext db)
    : IQueryHandler<ListCompanyBanksQuery, IReadOnlyList<CompanyBankDto>>
{
    public async Task<IReadOnlyList<CompanyBankDto>> Handle(
        ListCompanyBanksQuery request,
        CancellationToken cancellationToken)
    {
        var query = db.CompanyBanks.AsNoTracking();

        if (request.IsActive.HasValue)
        {
            query = query.Where(b => b.IsActive == request.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Q))
        {
            var term = request.Q.Trim().ToLowerInvariant();
            query = query.Where(b =>
                b.BankName.ToLower().Contains(term)
                || b.BankCode.ToLower().Contains(term)
                || (b.BranchName != null && b.BranchName.ToLower().Contains(term))
                || (b.OfficerName != null && b.OfficerName.ToLower().Contains(term)));
        }

        query = (request.SortBy?.Trim().ToLowerInvariant(), request.SortDesc) switch
        {
            ("bankcode", false) => query.OrderBy(b => b.BankCode),
            ("bankcode", true) => query.OrderByDescending(b => b.BankCode),
            ("bankname", true) => query.OrderByDescending(b => b.BankName).ThenBy(b => b.BankCode),
            _ => query.OrderBy(b => b.BankName).ThenBy(b => b.BankCode)
        };

        var banks = await query.ToListAsync(cancellationToken);
        if (banks.Count == 0)
        {
            return [];
        }

        var bankIds = banks.Select(b => b.Id).ToHashSet();
        var bankCodes = banks.Select(b => b.BankCode).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var accounts = await db.FinancialAccounts
            .AsNoTracking()
            .Where(a => (a.BankProfileId.HasValue && bankIds.Contains(a.BankProfileId.Value))
                || (!a.BankProfileId.HasValue && a.BankCode != null && bankCodes.Contains(a.BankCode)))
            .Select(a => new { a.BankProfileId, a.BankCode, a.AccountType })
            .ToListAsync(cancellationToken);

        return banks.Select(bank =>
        {
            var matching = accounts.Where(a =>
                a.BankProfileId == bank.Id
                || (!a.BankProfileId.HasValue && string.Equals(a.BankCode, bank.BankCode, StringComparison.OrdinalIgnoreCase)))
                .ToList();

            return CompanyBankDto.From(
                bank,
                bankAccountCount: matching.Count(a => a.AccountType == FinancialAccountType.Bank),
                posCount: matching.Count(a => a.AccountType == FinancialAccountType.Pos),
                creditCardCount: matching.Count(a => a.AccountType == FinancialAccountType.CreditCard),
                checkAccountCount: matching.Count(a => a.AccountType is FinancialAccountType.CheckCollection or FinancialAccountType.CheckCollateral));
        }).ToList();
    }
}
