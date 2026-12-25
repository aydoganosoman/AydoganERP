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
    DbSet<FinancialAccount> FinancialAccounts { get; }
    DbSet<CustomerLedgerEntry> CustomerLedgerEntries { get; }
    DbSet<CustomerBalance> CustomerBalances { get; }
    DbSet<FinancialTransaction> FinancialTransactions { get; }
    DbSet<AccountMovement> AccountMovements { get; }
    DbSet<PaymentAllocation> PaymentAllocations { get; }
    DbSet<CheckNote> CheckNotes { get; }
    DbSet<CheckNoteHistory> CheckNoteHistories { get; }
    DatabaseFacade Database { get; }

    /// <summary>The open request transaction, for services that must write inside it (document numbering).</summary>
    DbTransaction? CurrentDbTransaction { get; }

    /// <summary>Acquires row-level FOR UPDATE locks on the given accounts in deterministic ID order.</summary>
    Task LockAccountsAsync(Guid[] accountIds, CancellationToken cancellationToken);

    /// <summary>Acquires a row-level FOR UPDATE lock on a customer's per-currency balance row.</summary>
    Task LockCustomerBalanceAsync(Guid customerId, string currency, CancellationToken cancellationToken);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
