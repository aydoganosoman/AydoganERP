using BuildingBlocks.Domain.Interfaces;
using Finance.Application.Abstractions;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Contracts;

namespace Finance.Application.Features.Accounts.Common;

internal static class FinancialAccountUsageChecker
{
    public static async Task<FinancialAccountUsage> GetUsageAsync(
        IFinanceDbContext db,
        IBranchDirectory? branches,
        ITenantContext? tenantContext,
        FinancialAccount account,
        CancellationToken cancellationToken = default)
    {
        var map = await GetUsageMapAsync(db, branches, tenantContext, [account], cancellationToken);
        return map[account.Id];
    }

    public static async Task<IReadOnlyDictionary<Guid, FinancialAccountUsage>> GetUsageMapAsync(
        IFinanceDbContext db,
        IBranchDirectory? branches,
        ITenantContext? tenantContext,
        IReadOnlyCollection<FinancialAccount> accounts,
        CancellationToken cancellationToken = default)
    {
        if (accounts.Count == 0)
        {
            return new Dictionary<Guid, FinancialAccountUsage>();
        }

        IReadOnlySet<Guid> branchDefaultAccountIds = new HashSet<Guid>();
        if (branches is not null
            && tenantContext?.TenantId is { } tenantId
            && tenantContext.CompanyId is { } companyId)
        {
            branchDefaultAccountIds = await branches.GetDefaultCashAccountIdsAsync(
                tenantId,
                companyId,
                cancellationToken);
        }

        var ids = accounts.Select(a => a.Id).Distinct().ToList();

        var (movementIds, checkNoteIds, childSettlementIds) = await db.ExecuteWithCompanyBranchScopeAsync(
            async () =>
            {
                var movementAccountIds = await db.AccountMovements
                    .AsNoTracking()
                    .Where(m => ids.Contains(m.AccountId))
                    .Select(m => m.AccountId)
                    .Distinct()
                    .ToListAsync(cancellationToken);

                var txAccountIds = await db.FinancialTransactions
                    .AsNoTracking()
                    .Where(t => ids.Contains(t.AccountId))
                    .Select(t => t.AccountId)
                    .Distinct()
                    .ToListAsync(cancellationToken);

                var txCounterAccountIds = await db.FinancialTransactions
                    .AsNoTracking()
                    .Where(t => t.CounterAccountId != null && ids.Contains(t.CounterAccountId.Value))
                    .Select(t => t.CounterAccountId!.Value)
                    .Distinct()
                    .ToListAsync(cancellationToken);

                var receiptPaymentAccountIds = await db.CommercialReceiptPayments
                    .AsNoTracking()
                    .Where(p => ids.Contains(p.AccountId))
                    .Select(p => p.AccountId)
                    .Distinct()
                    .ToListAsync(cancellationToken);

                var checkNoteBankIds = await db.CheckNotes
                    .AsNoTracking()
                    .Where(c => c.BankAccountId != null && ids.Contains(c.BankAccountId.Value))
                    .Select(c => c.BankAccountId!.Value)
                    .Distinct()
                    .ToListAsync(cancellationToken);

                var checkNoteHistoryAccountIds = await db.CheckNoteHistories
                    .AsNoTracking()
                    .Where(h => h.AccountId != null && ids.Contains(h.AccountId.Value))
                    .Select(h => h.AccountId!.Value)
                    .Distinct()
                    .ToListAsync(cancellationToken);

                var settlementParentIds = await db.FinancialAccounts
                    .AsNoTracking()
                    .Where(a => a.SettlementAccountId != null
                        && ids.Contains(a.SettlementAccountId.Value)
                        && a.Id != a.SettlementAccountId.Value)
                    .Select(a => a.SettlementAccountId!.Value)
                    .Distinct()
                    .ToListAsync(cancellationToken);

                var movements = new HashSet<Guid>(movementAccountIds);
                movements.UnionWith(txAccountIds);
                movements.UnionWith(txCounterAccountIds);
                movements.UnionWith(receiptPaymentAccountIds);

                var checkNotes = new HashSet<Guid>(checkNoteBankIds);
                checkNotes.UnionWith(checkNoteHistoryAccountIds);

                var childSettlements = new HashSet<Guid>(settlementParentIds);

                return (movements, checkNotes, childSettlements);
            },
            cancellationToken);

        var result = new Dictionary<Guid, FinancialAccountUsage>(accounts.Count);
        foreach (var account in accounts)
        {
            result[account.Id] = new FinancialAccountUsage(
                HasMovements: movementIds.Contains(account.Id),
                HasCheckNotes: checkNoteIds.Contains(account.Id),
                HasChildSettlementAccounts: childSettlementIds.Contains(account.Id),
                IsBranchDefault: account.IsDefault || branchDefaultAccountIds.Contains(account.Id));
        }

        return result;
    }
}
