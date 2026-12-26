using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Domain.Common;
using Finance.Application.Abstractions;
using Finance.Application.Features.Allocations.Common;
using Finance.Application.Features.CustomerLedger.Common;
using Finance.Domain.Entities;
using Finance.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Finance.Domain.Enums;

namespace Finance.Application.Features.Transactions.Common;

/// <summary>
/// Coordinates double-entry posting of financial transactions into account movements, materialized account balances,
/// and customer ledger entries inside a single DB transaction using deterministic row-level FOR UPDATE locks.
/// </summary>
public static class TransactionPostingService
{
    public static async Task PostCollectionAsync(
        IFinanceDbContext db,
        FinancialTransaction tx,
        MoneyAmount money,
        CancellationToken ct,
        bool isOfficial = true)
    {
        var account = await LockAndRequireActiveAccountAsync(db, tx.AccountId, money.Currency, ct);
        if (tx.BranchId == Guid.Empty && account.BranchId.HasValue)
        {
            tx.BranchId = account.BranchId.Value;
        }
        db.FinancialTransactions.Add(tx);
        PostMovement(db, account, tx, AccountMovementDirection.In, money, tx.TransactionDate, tx.Description);

        var ledgerEntry = CustomerLedgerEntry.Create(
            tx.CustomerId!.Value,
            tx.TransactionDate,
            LedgerDirection.Credit,
            money,
            LedgerSourceType.Collection,
            tx.Id,
            tx.DocumentNumber,
            tx.Description ?? "Tahsilat",
            isOfficial: isOfficial);
        ledgerEntry.BranchId = tx.BranchId;
        await CustomerLedgerPoster.PostEntryAsync(db, ledgerEntry, ct);
    }

    public static async Task PostPaymentAsync(
        IFinanceDbContext db,
        FinancialTransaction tx,
        MoneyAmount money,
        CancellationToken ct,
        bool isOfficial = true)
    {
        var account = await LockAndRequireActiveAccountAsync(db, tx.AccountId, money.Currency, ct);
        if (tx.BranchId == Guid.Empty && account.BranchId.HasValue)
        {
            tx.BranchId = account.BranchId.Value;
        }
        db.FinancialTransactions.Add(tx);
        PostMovement(db, account, tx, AccountMovementDirection.Out, money, tx.TransactionDate, tx.Description);

        var ledgerEntry = CustomerLedgerEntry.Create(
            tx.CustomerId!.Value,
            tx.TransactionDate,
            LedgerDirection.Debit,
            money,
            LedgerSourceType.Payment,
            tx.Id,
            tx.DocumentNumber,
            tx.Description ?? "Ödeme",
            isOfficial: isOfficial);
        ledgerEntry.BranchId = tx.BranchId;
        await CustomerLedgerPoster.PostEntryAsync(db, ledgerEntry, ct);
    }

    public static async Task PostTransferAsync(
        IFinanceDbContext db,
        FinancialTransaction tx,
        MoneyAmount sourceMoney,
        MoneyAmount targetMoney,
        CancellationToken ct)
    {
        // Lock both accounts in deterministic ID order to eliminate deadlocks on concurrent opposing transfers.
        await db.LockAccountsAsync([tx.AccountId, tx.CounterAccountId!.Value], ct);

        var source = await RequireActiveAccountAsync(db, tx.AccountId, sourceMoney.Currency, ct);
        var target = await RequireActiveAccountAsync(db, tx.CounterAccountId!.Value, targetMoney.Currency, ct);

        if (tx.BranchId == Guid.Empty && source.BranchId.HasValue)
        {
            tx.BranchId = source.BranchId.Value;
        }
        tx.TargetBranchId = target.BranchId;

        db.FinancialTransactions.Add(tx);
        PostMovement(
            db, source, tx, AccountMovementDirection.Out, sourceMoney, tx.TransactionDate,
            tx.Description ?? $"Virman -> {target.Name}");
        PostMovement(
            db, target, tx, AccountMovementDirection.In, targetMoney, tx.TransactionDate,
            tx.Description ?? $"Virman <- {source.Name}");
    }

    public static async Task PostIncomeExpenseAsync(
        IFinanceDbContext db,
        FinancialTransaction tx,
        bool isIncome,
        MoneyAmount money,
        CancellationToken ct)
    {
        var account = await LockAndRequireActiveAccountAsync(db, tx.AccountId, money.Currency, ct);
        db.FinancialTransactions.Add(tx);
        var direction = isIncome ? AccountMovementDirection.In : AccountMovementDirection.Out;
        PostMovement(db, account, tx, direction, money, tx.TransactionDate, tx.Description);
    }

    public static async Task PostAccountOnlyAsync(
        IFinanceDbContext db,
        FinancialTransaction tx,
        AccountMovementDirection direction,
        MoneyAmount money,
        CancellationToken ct)
    {
        var account = await LockAndRequireActiveAccountAsync(db, tx.AccountId, money.Currency, ct);
        db.FinancialTransactions.Add(tx);
        PostMovement(db, account, tx, direction, money, tx.TransactionDate, tx.Description);
    }

    public static async Task<FinancialTransaction> PostReversalAsync(
        IFinanceDbContext db,
        FinancialTransaction original,
        DateTime reversalDate,
        string? reason,
        CancellationToken ct)
    {
        var accountIds = original.CounterAccountId is { } counterId
            ? new[] { original.AccountId, counterId }
            : [original.AccountId];

        await db.LockAccountsAsync(accountIds, ct);

        var accounts = await db.FinancialAccounts
            .Where(a => accountIds.Contains(a.Id))
            .ToDictionaryAsync(a => a.Id, ct);

        var originalMovements = await db.AccountMovements
            .AsNoTracking()
            .Where(m => m.TransactionId == original.Id)
            .ToListAsync(ct);

        var reversal = original.CreateReversal(reversalDate, reason);
        reversal.BranchId = original.BranchId;
        reversal.TargetBranchId = original.TargetBranchId;
        db.FinancialTransactions.Add(reversal);

        foreach (var mov in originalMovements)
        {
            var account = accounts[mov.AccountId];
            var money = MoneyAmount.Create(mov.Amount, mov.Currency, mov.ExchangeRate);
            var opposite = AccountMovement.Opposite(mov.Direction);
            PostMovement(
                db, account, reversal, opposite, money, reversal.TransactionDate, reversal.Description,
                reversalOfMovementId: mov.Id);
        }

        if (original.CustomerId is not null)
        {
            var originalLedger = await db.CustomerLedgerEntries
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    e => (e.SourceType == LedgerSourceType.Collection || e.SourceType == LedgerSourceType.Payment)
                        && e.SourceId == original.Id,
                    ct);

            if (originalLedger is not null)
            {
                var money = MoneyAmount.Create(originalLedger.Amount, originalLedger.Currency, originalLedger.ExchangeRate);
                var reversalEntry = CustomerLedgerEntry.Create(
                    originalLedger.CustomerId,
                    reversal.TransactionDate,
                    CustomerLedgerEntry.Opposite(originalLedger.Direction),
                    money,
                    LedgerSourceType.TransactionReversal,
                    reversal.Id,
                    reversal.DocumentNumber,
                    reversal.Description,
                    reversalOfId: originalLedger.Id,
                    isOfficial: originalLedger.IsOfficial);
                reversalEntry.BranchId = originalLedger.BranchId;
                await CustomerLedgerPoster.PostEntryAsync(db, reversalEntry, ct);
            }
        }

        if (original.TransactionType is FinancialTransactionType.Collection or FinancialTransactionType.Payment)
        {
            await PaymentAllocationService.ReleaseByTransactionAsync(db, original.Id, ct);
        }

        return reversal;
    }

    private static async Task<FinancialAccount> LockAndRequireActiveAccountAsync(
        IFinanceDbContext db,
        Guid accountId,
        string expectedCurrency,
        CancellationToken ct)
    {
        await db.LockAccountsAsync([accountId], ct);
        return await RequireActiveAccountAsync(db, accountId, expectedCurrency, ct);
    }

    private static async Task<FinancialAccount> RequireActiveAccountAsync(
        IFinanceDbContext db,
        Guid accountId,
        string expectedCurrency,
        CancellationToken ct)
    {
        var account = await db.FinancialAccounts
            .FirstOrDefaultAsync(a => a.Id == accountId, ct)
            ?? throw new NotFoundException(nameof(FinancialAccount), accountId);

        Guard.Against(!account.IsActive, $"'{account.Name}' hesabı pasif durumdadır.");
        Guard.Against(
            !string.Equals(account.Currency, expectedCurrency, StringComparison.OrdinalIgnoreCase),
            $"'{account.Name}' hesabı {account.Currency} para birimindedir; {expectedCurrency} işlem girilemez.");

        return account;
    }

    private static void PostMovement(
        IFinanceDbContext db,
        FinancialAccount account,
        FinancialTransaction tx,
        AccountMovementDirection direction,
        MoneyAmount money,
        DateTime movementDate,
        string? description,
        Guid? reversalOfMovementId = null)
    {
        var delta = direction == AccountMovementDirection.In ? money.Amount : -money.Amount;
        account.ApplyBalanceDelta(delta);

        var movement = AccountMovement.Create(
            account.Id,
            tx.Id,
            movementDate,
            direction,
            money,
            account.CurrentBalance,
            tx.DocumentNumber,
            description,
            reversalOfMovementId);
        movement.BranchId = account.BranchId ?? tx.BranchId;

        db.AccountMovements.Add(movement);
    }
}
