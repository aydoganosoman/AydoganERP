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
using Finance.Domain.Enums;
using TenantManagement.Contracts;

namespace Finance.Application.Features.Accounts.Commands.UpdateAccount;

public sealed class UpdateAccountCommandHandler(
    IFinanceDbContext db,
    ICurrentUserService user,
    ITenantContext context,
    ICompanyBankAccountReader? bankAccountReader = null,
    IBranchDirectory? branches = null) : ICommandHandler<UpdateAccountCommand, FinancialAccountDto>
{
    public async Task<FinancialAccountDto> Handle(UpdateAccountCommand request, CancellationToken cancellationToken)
    {
        var account = await db.FinancialAccounts
            .FirstOrDefaultAsync(a => a.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(FinancialAccount), request.Id);
        BranchScopeResolver.EnsureCanMutateOptionalBranch(user, context, account.BranchId);

        var previousBranchId = account.BranchId;
        if (request.BranchId != account.BranchId)
        {
            if (branches is not null)
            {
                account.BranchId = await BranchScopeResolver.ResolveOptionalBranchAsync(
                    context, user, branches, request.BranchId, cancellationToken);
            }
            else if (user.CanAccessAllBranches)
            {
                account.BranchId = request.BranchId;
            }
        }
        var branchChanged = account.BranchId != previousBranchId;

        var normalizedCode = string.IsNullOrWhiteSpace(request.Code) ? null : request.Code.Trim().ToUpperInvariant();
        if (normalizedCode is not null)
        {
            var codeExists = await db.FinancialAccounts
                .AsNoTracking()
                .AnyAsync(a => a.Id != account.Id && a.Code == normalizedCode, cancellationToken);
            Guard.Against(codeExists, $"'{normalizedCode}' hesap kodu zaten kullanılıyor.");
        }

        if (request.SettlementAccountId is { } settlementId)
        {
            Guard.Against(settlementId == account.Id, "POS takas hesabı kendisi olamaz.");
            var settlement = await db.FinancialAccounts
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == settlementId, cancellationToken);
            Guard.Against(settlement is null, "Seçilen takas (settlement) hesabı bulunamadı.");
            Guard.Against(settlement!.AccountType != FinancialAccountType.Bank, "Takas hesabı bir banka hesabı olmalıdır.");
        }

        account.Update(
            request.Name,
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

        if (branchChanged && user.CanAccessAllBranches)
        {
            // Moving an account between branches requires company-wide RLS scope for WITH CHECK.
            await db.ExecuteWithCompanyBranchScopeAsync(
                () => db.SaveChangesAsync(cancellationToken),
                cancellationToken);
        }
        else
        {
            await db.SaveChangesAsync(cancellationToken);
        }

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

        return FinancialAccountDto.From(account, bank, branchCode, branchName);
    }
}
