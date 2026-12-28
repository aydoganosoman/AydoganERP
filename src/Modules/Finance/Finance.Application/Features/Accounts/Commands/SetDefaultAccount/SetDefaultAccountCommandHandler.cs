using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using CompanySettings.Contracts;
using Finance.Application.Abstractions;
using Finance.Application.Common;
using Finance.Application.Features.Accounts.Dtos;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.Accounts.Commands.SetDefaultAccount;

public sealed class SetDefaultAccountCommandHandler(
    IFinanceDbContext db,
    ICurrentUserService user,
    ITenantContext context,
    ICompanyBankAccountReader? bankAccountReader = null) : ICommandHandler<SetDefaultAccountCommand, FinancialAccountDto>
{
    public async Task<FinancialAccountDto> Handle(SetDefaultAccountCommand request, CancellationToken cancellationToken)
    {
        var account = await db.FinancialAccounts
            .FirstOrDefaultAsync(a => a.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(FinancialAccount), request.Id);
        BranchScopeResolver.EnsureCanMutateOptionalBranch(user, context, account.BranchId);

        Guard.Against(!account.IsActive, "Pasif hesap varsayılan yapılamaz.");

        var currentDefaults = await db.FinancialAccounts
            .Where(a => a.Id != account.Id
                && a.IsDefault
                && a.BranchId == account.BranchId
                && a.AccountType == account.AccountType
                && a.Currency == account.Currency)
            .ToListAsync(cancellationToken);

        foreach (var current in currentDefaults)
        {
            current.SetDefault(false);
        }

        if (currentDefaults.Count > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        account.SetDefault(true);
        await db.SaveChangesAsync(cancellationToken);

        CompanyBankAccountSummary? bank = null;
        if (bankAccountReader is not null && account.CompanyBankAccountId is { } bankId)
        {
            var map = await bankAccountReader.GetByIdsAsync([bankId], cancellationToken);
            map.TryGetValue(bankId, out bank);
        }

        string? branchCode = null;
        string? branchName = null;
        if (account.BranchId is { } branchId)
        {
            var snap = await db.BranchSnapshots.AsNoTracking()
                .Where(b => b.Id == branchId)
                .Select(b => new { b.Code, b.Name })
                .FirstOrDefaultAsync(cancellationToken);
            branchCode = snap?.Code;
            branchName = snap?.Name;
        }

        return FinancialAccountDto.From(account, bank, branchCode, branchName);
    }
}
