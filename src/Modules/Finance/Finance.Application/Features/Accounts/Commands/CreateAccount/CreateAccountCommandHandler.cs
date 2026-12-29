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
using Finance.Domain.Enums;
using TenantManagement.Contracts;

namespace Finance.Application.Features.Accounts.Commands.CreateAccount;

public sealed class CreateAccountCommandHandler(
    IFinanceDbContext db,
    ITenantContext context,
    ICurrentUserService user,
    IBranchDirectory branches,
    ICompanyBankAccountReader? bankAccountReader = null) : ICommandHandler<CreateAccountCommand, FinancialAccountDto>
{
    public async Task<FinancialAccountDto> Handle(CreateAccountCommand request, CancellationToken cancellationToken)
    {
        var branchId = await BranchScopeResolver.ResolveOptionalBranchAsync(
            context, user, branches, request.BranchId, cancellationToken);

        var normalizedCode = string.IsNullOrWhiteSpace(request.Code) ? null : request.Code.Trim().ToUpperInvariant();
        if (normalizedCode is not null)
        {
            var codeExists = await db.FinancialAccounts
                .AsNoTracking()
                .AnyAsync(a => a.Code == normalizedCode, cancellationToken);
            Guard.Against(codeExists, $"'{normalizedCode}' hesap kodu zaten kullanılıyor.");
        }

        if (request.SettlementAccountId is { } settlementId)
        {
            var settlement = await db.FinancialAccounts
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == settlementId, cancellationToken);
            Guard.Against(settlement is null, "Seçilen takas (settlement) hesabı bulunamadı.");
            Guard.Against(settlement!.AccountType != FinancialAccountType.Bank, "Takas hesabı bir banka hesabı olmalıdır.");
        }

        var account = FinancialAccount.Create(
            request.Name,
            request.AccountType,
            request.Currency,
            request.OpeningBalance,
            normalizedCode,
            request.Description,
            request.CompanyBankAccountId,
            request.BankCode,
            request.AcquirerId,
            request.TerminalSlotIndex,
            request.SettlementAccountId,
            request.CommissionRate,
            request.SettlementDays,
            request.BankProfileId);
        account.BranchId = branchId;

        db.FinancialAccounts.Add(account);
        await db.SaveChangesAsync(cancellationToken);

        CompanyBankAccountSummary? bank = null;
        if (bankAccountReader is not null && account.CompanyBankAccountId is { } bankId)
        {
            var map = await bankAccountReader.GetByIdsAsync([bankId], cancellationToken);
            map.TryGetValue(bankId, out bank);
        }

        string? branchCode = null;
        string? branchName = null;
        if (account.BranchId is { } resolvedBranchId)
        {
            var snap = await db.BranchSnapshots.AsNoTracking()
                .Where(b => b.Id == resolvedBranchId)
                .Select(b => new { b.Code, b.Name })
                .FirstOrDefaultAsync(cancellationToken);
            branchCode = snap?.Code;
            branchName = snap?.Name;
        }

        return FinancialAccountDto.From(account, bank, branchCode, branchName, hasMovements: false, canDelete: true);
    }
}
