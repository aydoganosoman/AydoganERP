using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using CompanySettings.Contracts;
using Finance.Application.Abstractions;
using Finance.Application.Features.Accounts.Dtos;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.Accounts.Queries.GetAccountById;

public sealed class GetAccountByIdQueryHandler : IQueryHandler<GetAccountByIdQuery, FinancialAccountDto>
{
    private readonly IFinanceDbContext _db;
    private readonly ICompanyBankAccountReader? _bankAccountReader;

    public GetAccountByIdQueryHandler(IFinanceDbContext db, ICompanyBankAccountReader? bankAccountReader = null)
    {
        _db = db;
        _bankAccountReader = bankAccountReader;
    }

    public async Task<FinancialAccountDto> Handle(GetAccountByIdQuery request, CancellationToken cancellationToken)
    {
        var account = await _db.FinancialAccounts
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(FinancialAccount), request.Id);

        CompanyBankAccountSummary? bank = null;
        if (_bankAccountReader is not null && account.CompanyBankAccountId is { } bankId)
        {
            var map = await _bankAccountReader.GetByIdsAsync([bankId], cancellationToken);
            map.TryGetValue(bankId, out bank);
        }

        string? branchCode = null;
        string? branchName = null;
        if (account.BranchId is { } branchId)
        {
            var snap = await _db.BranchSnapshots.AsNoTracking()
                .Where(b => b.Id == branchId)
                .Select(b => new { b.Code, b.Name })
                .FirstOrDefaultAsync(cancellationToken);
            branchCode = snap?.Code;
            branchName = snap?.Name;
        }

        return FinancialAccountDto.From(account, bank, branchCode, branchName);
    }
}
