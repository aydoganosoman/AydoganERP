using System.Data.Common;
using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Domain.Interfaces;
using Finance.Application.Abstractions;
using Finance.Application.Features.CheckNotes.Queries.ListCheckNotes;
using Finance.Application.Features.Transactions.Commands.CreateTransfer;
using Finance.Application.Features.Transactions.Commands.ReverseTransaction;
using Finance.Application.Features.Transactions.Queries.ListTransactions;
using Finance.Domain.Entities;
using Finance.Domain.Enums;
using Finance.Domain.ValueObjects;
using Finance.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using TenantManagement.Contracts;

namespace AydoganERP.Tests;

public class FinancePagedQueryHandlerTests
{
    [Fact]
    public async Task ListTransactionsQueryHandler_ReturnsPagePageSizeAndTotalCountInCorrectOrder()
    {
        await using var db = CreateDbContext();
        var accountId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var baseDate = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

        for (var i = 0; i < 5; i++)
        {
            db.FinancialTransactions.Add(
                FinancialTransaction.CreateCollection(
                    accountId,
                    customerId,
                    baseDate.AddDays(i),
                    PaymentChannel.Cash,
                    MoneyAmount.Create(100m + i, "TRY", 1m),
                    documentNumber: $"TAH-{i + 1}"
                )
            );
        }

        await db.SaveChangesAsync();

        var handler = new ListTransactionsQueryHandler(db);
        var result = await handler.Handle(new ListTransactionsQuery(Page: 2, PageSize: 2), CancellationToken.None);

        Assert.Equal(2, result.Page);
        Assert.Equal(2, result.PageSize);
        Assert.Equal(5, result.TotalCount);
        Assert.Equal(2, result.Items.Count);
    }

    [Fact]
    public async Task ListCheckNotesQueryHandler_ReturnsPagePageSizeAndTotalCountInCorrectOrder()
    {
        await using var db = CreateDbContext();
        var customerId = Guid.NewGuid();
        var issueDate = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

        for (var i = 0; i < 5; i++)
        {
            var (note, history) = CheckNote.CreateReceived(
                CheckNoteKind.Check,
                $"CHK-{i + 1}",
                customerId,
                issueDate,
                issueDate.AddDays(30 + i),
                MoneyAmount.Create(500m + i, "TRY", 1m)
            );
            db.CheckNotes.Add(note);
            db.CheckNoteHistories.Add(history);
        }

        await db.SaveChangesAsync();

        var handler = new ListCheckNotesQueryHandler(db);
        var result = await handler.Handle(new ListCheckNotesQuery(Page: 2, PageSize: 2), CancellationToken.None);

        Assert.Equal(2, result.Page);
        Assert.Equal(2, result.PageSize);
        Assert.Equal(5, result.TotalCount);
        Assert.Equal(2, result.Items.Count);
    }

    [Fact]
    public async Task CreateTransferCommandHandler_CrossBranch_SucceedsFromSource_SetsTargetBranch_AndReversesCleanly()
    {
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var branchA = Guid.NewGuid();
        var branchB = Guid.NewGuid();
        var tenant = new FixedTenantContext(tenantId, companyId);
        var options = new DbContextOptionsBuilder<FinanceDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var rawDb = new FinanceDbContext(options, tenant);
        var db = new TestFinanceDbContext(rawDb);
        var user = new TestCurrentUser();
        var branches = new EmptyBranchDirectory();

        tenant.SetBranch(branchA);
        var sourceAccount = FinancialAccount.Create("Merkez Kasa", FinancialAccountType.Cash, "TRY", 1000m);
        sourceAccount.BranchId = branchA;
        rawDb.FinancialAccounts.Add(sourceAccount);
        await rawDb.SaveChangesAsync();

        tenant.SetBranch(branchB);
        var targetAccount = FinancialAccount.Create("Ankara Kasa", FinancialAccountType.Cash, "TRY", 500m);
        targetAccount.BranchId = branchB;
        rawDb.FinancialAccounts.Add(targetAccount);
        await rawDb.SaveChangesAsync();

        // Execute transfer from branchA -> branchB account.
        tenant.SetBranch(branchA);
        var transferHandler = new CreateTransferCommandHandler(db, tenant, user, branches);
        var transfer = await transferHandler.Handle(
            new CreateTransferCommand(sourceAccount.Id, targetAccount.Id, new DateTime(2026, 12, 26, 10, 0, 0, DateTimeKind.Utc), 250m),
            CancellationToken.None);

        Assert.Equal(branchA, transfer.BranchId);
        Assert.Equal(branchB, transfer.TargetBranchId);
        Assert.Equal(branchA, tenant.BranchId);

        tenant.SetAllBranchesScope();
        var movements = await rawDb.AccountMovements.AsNoTracking().Where(m => m.TransactionId == transfer.Id).ToListAsync();
        Assert.Equal(2, movements.Count);
        Assert.Contains(movements, m => m.AccountId == sourceAccount.Id && m.BranchId == branchA && m.Direction == AccountMovementDirection.Out);
        Assert.Contains(movements, m => m.AccountId == targetAccount.Id && m.BranchId == branchB && m.Direction == AccountMovementDirection.In);
        Assert.Equal(750m, (await rawDb.FinancialAccounts.FindAsync(sourceAccount.Id))!.CurrentBalance);
        Assert.Equal(750m, (await rawDb.FinancialAccounts.FindAsync(targetAccount.Id))!.CurrentBalance);

        // Reverse cross-branch transfer from branchA.
        tenant.SetBranch(branchA);
        var reverseHandler = new ReverseTransactionCommandHandler(db);
        var reversal = await reverseHandler.Handle(new ReverseTransactionCommand(transfer.Id, Reason: "Test iptal"), CancellationToken.None);

        Assert.Equal(branchA, reversal.BranchId);
        Assert.Equal(branchB, reversal.TargetBranchId);
        Assert.Equal(branchA, tenant.BranchId);

        tenant.SetAllBranchesScope();
        Assert.Equal(1000m, (await rawDb.FinancialAccounts.FindAsync(sourceAccount.Id))!.CurrentBalance);
        Assert.Equal(500m, (await rawDb.FinancialAccounts.FindAsync(targetAccount.Id))!.CurrentBalance);
    }

    [Fact]
    public async Task CreateTransferCommandHandler_RejectsTransferFromOtherBranchSourceAccount()
    {
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var branchA = Guid.NewGuid();
        var branchB = Guid.NewGuid();
        var tenant = new FixedTenantContext(tenantId, companyId);
        var options = new DbContextOptionsBuilder<FinanceDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var rawDb = new FinanceDbContext(options, tenant);
        var db = new TestFinanceDbContext(rawDb);

        tenant.SetBranch(branchA);
        var accountA = FinancialAccount.Create("Merkez Kasa", FinancialAccountType.Cash, "TRY", 1000m);
        accountA.BranchId = branchA;
        rawDb.FinancialAccounts.Add(accountA);
        await rawDb.SaveChangesAsync();

        tenant.SetBranch(branchB);
        var accountB = FinancialAccount.Create("Ankara Kasa", FinancialAccountType.Cash, "TRY", 500m);
        accountB.BranchId = branchB;
        rawDb.FinancialAccounts.Add(accountB);
        await rawDb.SaveChangesAsync();

        // Caller is in branchA and tries to transfer FROM branchB's account.
        tenant.SetBranch(branchA);
        var handler = new CreateTransferCommandHandler(db, tenant, new TestCurrentUser(), new EmptyBranchDirectory());
        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(
            new CreateTransferCommand(accountB.Id, accountA.Id, new DateTime(2026, 12, 26, 10, 0, 0, DateTimeKind.Utc), 100m),
            CancellationToken.None));
    }

    private static FinanceDbContext CreateDbContext()
    {
        var tenant = new FixedTenantContext(Guid.NewGuid(), Guid.NewGuid());
        var options = new DbContextOptionsBuilder<FinanceDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        return new FinanceDbContext(options, tenant);
    }

    private sealed class FixedTenantContext(Guid tenantId, Guid companyId) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? CompanyId { get; } = companyId;
        public Guid? BranchId { get; private set; } = Guid.NewGuid();
        public bool IsAllBranchesScope { get; private set; }

        public void SetTenant(Guid id) { }

        public void SetCompany(Guid id) { }

        public void SetBranch(Guid id) { BranchId = id; IsAllBranchesScope = false; }

        public void SetAllBranchesScope() { BranchId = null; IsAllBranchesScope = true; }
    }

    private sealed class TestCurrentUser : ICurrentUserService
    {
        public string Ip => "127.0.0.1";
        public string UserEmail => "test@local";
        public Guid? UserId => Guid.NewGuid();
        public bool IsSuperAdmin => false;
        public IReadOnlySet<string> Permissions { get; } = new HashSet<string>();
        public IReadOnlySet<string> TenantPermissions { get; } = new HashSet<string>();
        public bool CanAccessAllBranches => false;
    }

    private sealed class EmptyBranchDirectory : IBranchDirectory
    {
        public Task<IReadOnlyList<BranchInfo>> GetActiveBranchesAsync(Guid tenantId, Guid companyId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<BranchInfo>>([]);
        public Task<IReadOnlyList<BranchInfo>> GetActiveBranchesForTenantAsync(Guid tenantId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<BranchInfo>>([]);
        public Task<IReadOnlyDictionary<Guid, BranchInfo>> GetByIdsAsync(Guid tenantId, Guid companyId, IReadOnlyCollection<Guid> branchIds, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyDictionary<Guid, BranchInfo>>(new Dictionary<Guid, BranchInfo>());
        public Task<BranchInfo?> GetDefaultBranchAsync(Guid tenantId, Guid companyId, CancellationToken ct = default) =>
            Task.FromResult<BranchInfo?>(null);
    }

    private sealed class TestFinanceDbContext(FinanceDbContext inner) : IFinanceDbContext
    {
        public DbSet<Invoice> Invoices => inner.Invoices;
        public DbSet<InvoiceLine> InvoiceLines => inner.InvoiceLines;
        public DbSet<Despatch> Despatches => inner.Despatches;
        public DbSet<DespatchLine> DespatchLines => inner.DespatchLines;
        public DbSet<Driver> Drivers => inner.Drivers;
        public DbSet<Vehicle> Vehicles => inner.Vehicles;
        public DbSet<SupplierProduct> SupplierProducts => inner.SupplierProducts;
        public DbSet<CompanyBank> CompanyBanks => inner.CompanyBanks;
        public DbSet<FinancialAccount> FinancialAccounts => inner.FinancialAccounts;
        public DbSet<CustomerLedgerEntry> CustomerLedgerEntries => inner.CustomerLedgerEntries;
        public DbSet<CustomerBalance> CustomerBalances => inner.CustomerBalances;
        public DbSet<FinancialTransaction> FinancialTransactions => inner.FinancialTransactions;
        public DbSet<AccountMovement> AccountMovements => inner.AccountMovements;
        public DbSet<PaymentAllocation> PaymentAllocations => inner.PaymentAllocations;
        public DbSet<CheckNote> CheckNotes => inner.CheckNotes;
        public DbSet<CheckNoteHistory> CheckNoteHistories => inner.CheckNoteHistories;
        public DbSet<CommercialReceipt> CommercialReceipts => inner.CommercialReceipts;
        public DbSet<CommercialReceiptLine> CommercialReceiptLines => inner.CommercialReceiptLines;
        public DbSet<CommercialReceiptPayment> CommercialReceiptPayments => inner.CommercialReceiptPayments;
        public DbSet<CommercialReceiptSequence> CommercialReceiptSequences => inner.CommercialReceiptSequences;
        public DbSet<BranchSnapshot> BranchSnapshots => inner.BranchSnapshots;
        public DatabaseFacade Database => inner.Database;
        public DbTransaction? CurrentDbTransaction => inner.CurrentDbTransaction;
        public Task<T> ExecuteWithCompanyBranchScopeAsync<T>(Func<Task<T>> action, CancellationToken ct = default) =>
            inner.ExecuteWithCompanyBranchScopeAsync(action, ct);
        public Task ExecuteWithCompanyBranchScopeAsync(Func<Task> action, CancellationToken ct = default) =>
            inner.ExecuteWithCompanyBranchScopeAsync(action, ct);
        public Task LockAccountsAsync(Guid[] accountIds, CancellationToken ct) => Task.CompletedTask;
        public Task LockCustomerBalanceAsync(Guid customerId, string currency, CancellationToken ct) => Task.CompletedTask;
        public Task<string> NextReceiptNumberAsync(string prefix, int year, CancellationToken ct) => Task.FromResult($"{prefix}-{year}-000001");
        public Task<int> SaveChangesAsync(CancellationToken ct = default) => inner.SaveChangesAsync(ct);
    }
}
