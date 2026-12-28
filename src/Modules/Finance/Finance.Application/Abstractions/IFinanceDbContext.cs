using System.Data.Common;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Finance.Application.Abstractions;

public interface IFinanceDbContext
{
    DbSet<Invoice> Invoices { get; }
    DbSet<InvoiceLine> InvoiceLines { get; }
    DbSet<Despatch> Despatches { get; }
    DbSet<DespatchLine> DespatchLines { get; }
    DbSet<Driver> Drivers { get; }
    DbSet<Vehicle> Vehicles { get; }
    DbSet<SupplierProduct> SupplierProducts { get; }
    DbSet<CompanyBank> CompanyBanks { get; }
    DbSet<FinancialAccount> FinancialAccounts { get; }
    DbSet<CustomerLedgerEntry> CustomerLedgerEntries { get; }
    DbSet<CustomerBalance> CustomerBalances { get; }
    DbSet<FinancialTransaction> FinancialTransactions { get; }
    DbSet<AccountMovement> AccountMovements { get; }
    DbSet<PaymentAllocation> PaymentAllocations { get; }
    DbSet<CheckNote> CheckNotes { get; }
    DbSet<CheckNoteHistory> CheckNoteHistories { get; }
    DbSet<CommercialReceipt> CommercialReceipts { get; }
    DbSet<CommercialReceiptLine> CommercialReceiptLines { get; }
    DbSet<CommercialReceiptPayment> CommercialReceiptPayments { get; }
    DbSet<CommercialReceiptSequence> CommercialReceiptSequences { get; }
    DbSet<BranchSnapshot> BranchSnapshots { get; }
    DatabaseFacade Database { get; }
    Task<T> ExecuteWithCompanyBranchScopeAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken = default);
    Task ExecuteWithCompanyBranchScopeAsync(Func<Task> action, CancellationToken cancellationToken = default);

    /// <summary>The open request transaction, for services that must write inside it (document numbering).</summary>
    DbTransaction? CurrentDbTransaction { get; }

    /// <summary>Acquires row-level FOR UPDATE locks on the given accounts in deterministic ID order.</summary>
    Task LockAccountsAsync(Guid[] accountIds, CancellationToken cancellationToken);

    /// <summary>Acquires a row-level FOR UPDATE lock on a customer's per-currency balance row.</summary>
    Task LockCustomerBalanceAsync(Guid customerId, string currency, CancellationToken cancellationToken);

    /// <summary>Atomically allocates the next yearly sequence number for a commercial or retail receipt.</summary>
    Task<string> NextReceiptNumberAsync(string prefix, int year, CancellationToken cancellationToken);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
