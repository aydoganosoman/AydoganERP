using System.Data.Common;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using BuildingBlocks.Infrastructure.Inbox;
using BuildingBlocks.Infrastructure.Outbox;
using Finance.Contracts.Events;
using Finance.Domain.Events;
using BuildingBlocks.Infrastructure.Data;
using Finance.Application.Abstractions;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using Finance.Domain.Enums;

namespace Finance.Infrastructure.Data;

public class FinanceDbContext : TenantDbContext, IFinanceDbContext, IOutboxDbContext, IInboxDbContext
{
    private const string Schema = "finance";

    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceLine> InvoiceLines => Set<InvoiceLine>();
    public DbSet<Despatch> Despatches => Set<Despatch>();
    public DbSet<DespatchLine> DespatchLines => Set<DespatchLine>();
    public DbSet<Driver> Drivers => Set<Driver>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<SupplierProduct> SupplierProducts => Set<SupplierProduct>();
    public DbSet<CompanyBank> CompanyBanks => Set<CompanyBank>();
    public DbSet<FinancialAccount> FinancialAccounts => Set<FinancialAccount>();
    public DbSet<CustomerLedgerEntry> CustomerLedgerEntries => Set<CustomerLedgerEntry>();
    public DbSet<CustomerBalance> CustomerBalances => Set<CustomerBalance>();
    public DbSet<FinancialTransaction> FinancialTransactions => Set<FinancialTransaction>();
    public DbSet<AccountMovement> AccountMovements => Set<AccountMovement>();
    public DbSet<PaymentAllocation> PaymentAllocations => Set<PaymentAllocation>();
    public DbSet<CheckNote> CheckNotes => Set<CheckNote>();
    public DbSet<CheckNoteHistory> CheckNoteHistories => Set<CheckNoteHistory>();
    public DbSet<CommercialReceipt> CommercialReceipts => Set<CommercialReceipt>();
    public DbSet<CommercialReceiptLine> CommercialReceiptLines => Set<CommercialReceiptLine>();
    public DbSet<CommercialReceiptPayment> CommercialReceiptPayments => Set<CommercialReceiptPayment>();
    public DbSet<CommercialReceiptSequence> CommercialReceiptSequences => Set<CommercialReceiptSequence>();
    public DbSet<BranchSnapshot> BranchSnapshots => Set<BranchSnapshot>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    public DbTransaction? CurrentDbTransaction => Database.CurrentTransaction?.GetDbTransaction();

    public Task LockAccountsAsync(Guid[] accountIds, CancellationToken cancellationToken)
    {
        if (accountIds.Length == 0)
        {
            return Task.CompletedTask;
        }

        var ordered = accountIds.Distinct().OrderBy(id => id).ToArray();
        return Database.ExecuteSqlInterpolatedAsync(
            $"SELECT 1 FROM finance.financial_accounts WHERE \"Id\" = ANY({ordered}) ORDER BY \"Id\" FOR UPDATE",
            cancellationToken);
    }

    public Task LockCustomerBalanceAsync(Guid customerId, string currency, CancellationToken cancellationToken) =>
        Database.ExecuteSqlInterpolatedAsync(
            $"SELECT 1 FROM finance.customer_balances WHERE \"CustomerId\" = {customerId} AND \"Currency\" = {currency} FOR UPDATE",
            cancellationToken);

    public async Task<string> NextReceiptNumberAsync(string prefix, int year, CancellationToken cancellationToken)
    {
        var transaction = CurrentDbTransaction
            ?? throw new InvalidOperationException("Receipt number allocation requires an active transaction.");
        var connection = (NpgsqlConnection)(transaction.Connection
            ?? throw new InvalidOperationException("The transaction has no open connection."));
        const string sql = """
            INSERT INTO finance.commercial_receipt_sequences AS s ("Id", "TenantId", "CompanyId", "Prefix", "Year", "LastValue")
            VALUES (gen_random_uuid(),
                    NULLIF(current_setting('app.current_tenant_id', true), '')::uuid,
                    NULLIF(current_setting('app.current_company_id', true), '')::uuid,
                    @prefix, @year, 1)
            ON CONFLICT ("TenantId", "CompanyId", "Prefix", "Year") DO UPDATE SET "LastValue" = s."LastValue" + 1
            RETURNING "LastValue"
            """;

        await using var command = new NpgsqlCommand(sql, connection, (NpgsqlTransaction)transaction);
        command.Parameters.AddWithValue("prefix", prefix);
        command.Parameters.AddWithValue("year", year);
        var next = (long)(await command.ExecuteScalarAsync(cancellationToken))!;
        return $"{prefix}-{year}-{next:D6}";
    }

    public FinanceDbContext(DbContextOptions<FinanceDbContext> options, ITenantContext tenantContext)
        : base(options, tenantContext)
    {
    }

    /// <summary>
    /// Saves, putting the integration event of every domain event raised into the outbox first, so a document and the news
    /// of it commit together.
    /// </summary>
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entity in ChangeTracker.Entries<IEntity>().Select(e => e.Entity).ToList())
        {
            while (entity.DomainEvents.TryTake(out var domainEvent))
            {
                OutboxMessages.Add(ToOutbox(domainEvent));
            }
        }

        await EnqueueCustomerBalanceSnapshotsAsync(cancellationToken);

        return await base.SaveChangesAsync(cancellationToken);
    }

    private async Task EnqueueCustomerBalanceSnapshotsAsync(CancellationToken cancellationToken)
    {
        if (_tenantContext.TenantId is not { } tenantId || _tenantContext.CompanyId is not { } companyId)
        {
            return;
        }

        var addedEntries = ChangeTracker.Entries<CustomerLedgerEntry>()
            .Where(e => e.State == EntityState.Added)
            .Select(e => e.Entity)
            .ToList();

        if (addedEntries.Count == 0)
        {
            return;
        }

        var addedIds = addedEntries.Select(e => e.Id).ToHashSet();
        var affectedCustomerIds = addedEntries.Select(e => e.CustomerId).Distinct().ToList();
        var nowUtc = DateTime.UtcNow;

        foreach (var customerId in affectedCustomerIds)
        {
            var persistedLedger = await CustomerLedgerEntries
                .AsNoTracking()
                .Where(e => e.CustomerId == customerId)
                .Select(e => new { e.Id, e.Direction, e.TryAmount })
                .ToListAsync(cancellationToken);

            var debitTotal = persistedLedger
                .Where(e => !addedIds.Contains(e.Id) && e.Direction == LedgerDirection.Debit)
                .Sum(e => e.TryAmount)
                + addedEntries
                    .Where(e => e.CustomerId == customerId && e.Direction == LedgerDirection.Debit)
                    .Sum(e => e.TryAmount);

            var creditTotal = persistedLedger
                .Where(e => !addedIds.Contains(e.Id) && e.Direction == LedgerDirection.Credit)
                .Sum(e => e.TryAmount)
                + addedEntries
                    .Where(e => e.CustomerId == customerId && e.Direction == LedgerDirection.Credit)
                    .Sum(e => e.TryAmount);

            var localBalances = ChangeTracker.Entries<CustomerBalance>()
                .Where(e => e.Entity.CustomerId == customerId && e.State != EntityState.Deleted)
                .Select(e => e.Entity)
                .ToDictionary(b => b.Currency, StringComparer.OrdinalIgnoreCase);

            var persistedBalances = await CustomerBalances
                .AsNoTracking()
                .Where(b => b.CustomerId == customerId)
                .ToListAsync(cancellationToken);

            foreach (var b in persistedBalances)
            {
                localBalances.TryAdd(b.Currency, b);
            }

            var currencyItems = localBalances.Values
                .OrderBy(b => b.Currency, StringComparer.Ordinal)
                .Select(b => new CustomerCurrencyBalanceItem(b.Currency, b.DebitTotal, b.CreditTotal, b.Balance))
                .ToList();

            debitTotal = Math.Round(debitTotal, 2, MidpointRounding.AwayFromZero);
            creditTotal = Math.Round(creditTotal, 2, MidpointRounding.AwayFromZero);

            OutboxMessages.Add(OutboxMessage.Create(new CustomerBalanceChangedIntegrationEvent(
                tenantId,
                companyId,
                customerId,
                debitTotal,
                creditTotal,
                Math.Round(debitTotal - creditTotal, 2, MidpointRounding.AwayFromZero),
                currencyItems,
                nowUtc.Ticks,
                nowUtc)));
        }
    }

    private OutboxMessage ToOutbox(IDomainEvent domainEvent)
    {
        var tenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("A document event needs a tenant.");
        var companyId = _tenantContext.CompanyId ?? throw new InvalidOperationException("A document event needs a company.");

        return domainEvent switch
        {
            InvoiceIssued(var invoice, var covered) => OutboxMessage.Create(new InvoiceIssuedIntegrationEvent(
                tenantId, companyId, invoice.Id, invoice.DocumentNumber,
                invoice.InvoiceType == InvoiceType.Incoming, invoice.Kind == InvoiceKind.Return, covered,
                TurkeyTime.InstantOf(invoice.InvoiceDate, invoice.IssueTime),
                invoice.Lines.Where(l => l.ProductId.HasValue)
                    .Select(l => new DocumentProductLine(l.ProductId!.Value, l.UnitCode, l.Quantity, l.WarehouseId ?? invoice.WarehouseId)).ToList(),
                invoice.WarehouseId, invoice.BranchId)),
            InvoiceCancelled(var invoice) => OutboxMessage.Create(new InvoiceCancelledIntegrationEvent(
                tenantId, companyId, invoice.Id, invoice.DocumentNumber, DateTime.UtcNow, invoice.BranchId)),
            DespatchIssued(var despatch) => OutboxMessage.Create(new DespatchIssuedIntegrationEvent(
                tenantId, companyId, despatch.Id, despatch.DocumentNumber,
                DateTime.SpecifyKind(despatch.DespatchDate, DateTimeKind.Utc),
                despatch.Lines.Where(l => l.ProductId.HasValue)
                    .Select(l => new DocumentProductLine(l.ProductId!.Value, l.UnitCode, l.Quantity, l.WarehouseId ?? despatch.WarehouseId)).ToList(),
                despatch.WarehouseId, despatch.BranchId)),
            FinancialTransactionPosted(var tx) => OutboxMessage.Create(new FinancialTransactionPostedIntegrationEvent(
                tenantId, companyId, tx.Id, (short)tx.TransactionType, tx.AccountId, tx.CounterAccountId,
                tx.CustomerId, tx.Amount, tx.Currency, tx.TryAmount, tx.TransactionDate)),
            FinancialTransactionReversed(var original, var reversal) => OutboxMessage.Create(
                new FinancialTransactionReversedIntegrationEvent(
                    tenantId, companyId, original.Id, reversal.Id, original.ReversedAtUtc ?? DateTime.UtcNow)),
            CommercialReceiptPosted(var receipt) => OutboxMessage.Create(new CommercialReceiptPostedIntegrationEvent(
                tenantId, companyId, receipt.Id, receipt.ReceiptNumber,
                receipt.IsPurchase, receipt.IsReturn,
                TurkeyTime.InstantOf(receipt.ReceiptDate, receipt.IssueTime),
                receipt.Lines.Where(l => l.ProductId.HasValue)
                    .Select(l => new DocumentProductLine(l.ProductId!.Value, l.UnitCode, l.Quantity, l.WarehouseId ?? receipt.WarehouseId)).ToList(),
                receipt.WarehouseId, receipt.BranchId)),
            CommercialReceiptCancelled(var receipt) => OutboxMessage.Create(new CommercialReceiptCancelledIntegrationEvent(
                tenantId, companyId, receipt.Id, receipt.ReceiptNumber, receipt.CancelledAtUtc ?? DateTime.UtcNow, receipt.BranchId)),
            _ => throw new InvalidOperationException($"No integration event for {domainEvent.GetType().Name}.")
        };
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // No tenant column and no row-level security: the background processor publishes every company's messages.
        modelBuilder.ConfigureOutbox(Schema);
        modelBuilder.ConfigureInbox(Schema);

        modelBuilder.Entity<BranchSnapshot>(entity =>
        {
            entity.ToTable("branch_snapshots", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Code).HasMaxLength(20).IsRequired();
            entity.Property(e => e.Name).HasMaxLength(150).IsRequired();
            entity.Property(e => e.IsDefault).IsRequired();
            entity.Property(e => e.IsActive).IsRequired();
            entity.Property(e => e.Version).IsRequired();
            entity.Property(e => e.UpdatedAtUtc).IsRequired();
            entity.Property(e => e.TenantId).IsRequired();
            entity.Property(e => e.CompanyId).IsRequired();

            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.Code });
        });

        modelBuilder.Entity<SupplierProduct>(entity =>
        {
            entity.ToTable("supplier_products", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.SupplierTaxNumber).HasMaxLength(20).IsRequired();
            entity.Property(e => e.SupplierKey).HasMaxLength(SupplierProduct.MaxKeyLength).IsRequired();
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.SupplierTaxNumber, e.SupplierKey }).IsUnique();
        });

        modelBuilder.Entity<Invoice>(entity =>
        {
            entity.ToTable("invoices", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.DocumentNumber).HasMaxLength(50);
            entity.Property(e => e.CustomerName).HasMaxLength(250);
            entity.Property(e => e.Notes).HasMaxLength(2000);
            entity.Property(e => e.ReturnInvoiceNumber).HasMaxLength(50);
            entity.Property(e => e.PaymentIban).HasMaxLength(34);
            entity.Property(e => e.Currency).HasMaxLength(3).IsRequired();
            entity.Property(e => e.ExchangeRate).HasColumnType("numeric(18,6)");
            entity.Property(e => e.InvoiceDiscountRate).HasColumnType("numeric(5,2)");
            entity.Property(e => e.PaymentMeansCode).HasMaxLength(4);
            entity.Property(e => e.PaymentNote).HasMaxLength(500);
            entity.Property(e => e.OrderNumber).HasMaxLength(50);
            entity.Property(e => e.IncotermsCode).HasMaxLength(3);
            entity.Property(e => e.TransportModeCode).HasMaxLength(2);
            entity.Property(e => e.WarehouseId);
            foreach (var amount in new[] { nameof(Invoice.SubTotal), nameof(Invoice.DiscountTotal), nameof(Invoice.VatTotal),
                         nameof(Invoice.WithholdingTotal), nameof(Invoice.Total), nameof(Invoice.PayableTotal),
                         nameof(Invoice.PaidAmount), nameof(Invoice.InvoiceDiscountAmount), nameof(Invoice.RoundingAmount) })
            {
                entity.Property(amount).HasColumnType("numeric(18,2)");
            }
            entity.Property(e => e.PaymentStatus)
                .HasConversion<short>()
                .HasDefaultValue(InvoicePaymentStatus.Unpaid)
                .IsRequired();
            entity.Ignore(e => e.RemainingAmount);

            // Kept with the invoice as one JSON array; they are only ever read and written with it.
            entity.OwnsMany(e => e.DespatchReferences, reference =>
            {
                reference.ToJson("DespatchReferences");
                reference.Property(r => r.Number).HasMaxLength(50);
            });

            ConfigureParty(entity.OwnsOne(e => e.Party));
            entity.Navigation(e => e.Party).IsRequired();

            // Unique per company, so an allocator bug can never print one number twice. Incoming numbers are the
            // sellers' own and two sellers may print the same one: they are unique per seller VKN, by an index the
            // IncomingNumberPerSeller migration writes in SQL, as EF cannot index the owned party's column here.
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.InvoiceType, e.DocumentNumber })
                .IsUnique()
                .HasFilter("\"DocumentNumber\" IS NOT NULL AND \"InvoiceType\" = 0");
            // Per company and direction: a sender and its buyer may both keep their books here.
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.InvoiceType, e.Ettn })
                .IsUnique()
                .HasFilter("\"Ettn\" IS NOT NULL");
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.InvoiceDate });
            // Classification: the shared module's ids, without foreign keys across modules.
            entity.Property(e => e.TagIds).HasColumnType("uuid[]");
            entity.HasIndex(e => e.TagIds).HasMethod("gin");
            entity.HasIndex(e => e.CategoryId).HasFilter("\"CategoryId\" IS NOT NULL");
            entity.HasIndex(e => e.FolderId).HasFilter("\"FolderId\" IS NOT NULL");
            entity.HasMany(e => e.Lines)
                .WithOne()
                .HasForeignKey(l => l.InvoiceId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Despatch>(entity =>
        {
            entity.ToTable("despatches", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.DocumentNumber).HasMaxLength(50);
            entity.Property(e => e.CustomerName).HasMaxLength(250);
            entity.Property(e => e.Notes).HasMaxLength(2000);
            entity.Property(e => e.DeliveryCity).HasMaxLength(100);
            entity.Property(e => e.DeliveryDistrict).HasMaxLength(100);
            entity.Property(e => e.DeliveryAddressLine).HasMaxLength(500);
            entity.Property(e => e.DeliveryPostalCode).HasMaxLength(10);
            entity.Property(e => e.WarehouseId);
            ConfigureParty(entity.OwnsOne(e => e.Party));
            entity.Navigation(e => e.Party).IsRequired();
            entity.OwnsOne(e => e.Transport, transport =>
            {
                transport.Property(t => t.CarrierTaxNumber).HasColumnName("CarrierTaxNumber").HasMaxLength(11);
                transport.Property(t => t.CarrierName).HasColumnName("CarrierName").HasMaxLength(250);
                transport.Property(t => t.DriverName).HasColumnName("DriverName").HasMaxLength(100);
                transport.Property(t => t.DriverSurname).HasColumnName("DriverSurname").HasMaxLength(100);
                transport.Property(t => t.DriverIdNumber).HasColumnName("DriverIdNumber").HasMaxLength(11);
                transport.Property(t => t.VehiclePlate).HasColumnName("VehiclePlate").HasMaxLength(20);
                transport.Property(t => t.TrailerPlate).HasColumnName("TrailerPlate").HasMaxLength(20);
                transport.Property(t => t.CarrierCity).HasColumnName("CarrierCity").HasMaxLength(100);
                transport.Property(t => t.CarrierDistrict).HasColumnName("CarrierDistrict").HasMaxLength(100);
            });
            entity.Navigation(e => e.Transport).IsRequired();

            // Unique per company, so an allocator bug can never print one number twice.
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.DocumentNumber })
                .IsUnique()
                .HasFilter("\"DocumentNumber\" IS NOT NULL");
            entity.HasIndex(e => e.Ettn).IsUnique().HasFilter("\"Ettn\" IS NOT NULL");
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.DespatchDate });
            // The despatches billed on an invoice are found by it when that invoice is cancelled.
            entity.HasIndex(e => e.InvoiceId).HasFilter("\"InvoiceId\" IS NOT NULL");
            // Classification: the shared module's ids, without foreign keys across modules.
            entity.Property(e => e.TagIds).HasColumnType("uuid[]");
            entity.HasIndex(e => e.TagIds).HasMethod("gin");
            entity.HasIndex(e => e.CategoryId).HasFilter("\"CategoryId\" IS NOT NULL");
            entity.HasIndex(e => e.FolderId).HasFilter("\"FolderId\" IS NOT NULL");
            entity.HasMany(e => e.Lines)
                .WithOne()
                .HasForeignKey(l => l.DespatchId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<DespatchLine>(entity =>
        {
            entity.ToTable("despatch_lines", Schema);
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.DespatchId, e.LineNumber }).IsUnique();
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.Id });
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Description).HasMaxLength(500).IsRequired();
            entity.Property(e => e.ProductCode).HasMaxLength(100);
            entity.Property(e => e.Barcode).HasMaxLength(100);
            entity.Property(e => e.UnitCode).HasMaxLength(10).IsRequired();
            entity.Property(e => e.WarehouseId);
            entity.Property(e => e.Quantity).HasColumnType("numeric(18,4)");
            entity.Property(e => e.UnitPrice).HasColumnType("numeric(18,4)");
            entity.Ignore(e => e.Amount);
        });

        modelBuilder.Entity<Driver>(entity =>
        {
            entity.ToTable("drivers", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.FirstName).HasMaxLength(100).IsRequired();
            entity.Property(e => e.LastName).HasMaxLength(100).IsRequired();
            entity.Property(e => e.IdNumber).HasMaxLength(11).IsRequired();
            entity.Property(e => e.Phone).HasMaxLength(50);
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.IdNumber }).IsUnique();
        });

        modelBuilder.Entity<Vehicle>(entity =>
        {
            entity.ToTable("vehicles", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.PlateNumber).HasMaxLength(20).IsRequired();
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.PlateNumber }).IsUnique();
        });

        modelBuilder.Entity<InvoiceLine>(entity =>
        {
            entity.ToTable("invoice_lines", Schema);
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.InvoiceId, e.LineNumber }).IsUnique();
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Description).HasMaxLength(500).IsRequired();
            entity.Property(e => e.ProductCode).HasMaxLength(100);
            entity.Property(e => e.Barcode).HasMaxLength(100);
            entity.Property(e => e.UnitCode).HasMaxLength(10).IsRequired();
            entity.Property(e => e.WarehouseId);
            entity.Property(e => e.VatExemptionCode).HasMaxLength(10);
            entity.Property(e => e.VatExemptionReason).HasMaxLength(250);
            entity.Property(e => e.WithholdingCode).HasMaxLength(10);
            entity.Property(e => e.Note).HasMaxLength(500);
            entity.Property(e => e.CustomsCode).HasMaxLength(12);
            entity.Property(e => e.Barcode).HasMaxLength(100);
            entity.Property(e => e.Quantity).HasColumnType("numeric(18,4)");
            entity.Property(e => e.UnitPrice).HasColumnType("numeric(18,4)");
            entity.Property(e => e.VatRate).HasColumnType("numeric(5,2)");
            entity.Property(e => e.DiscountRate).HasColumnType("numeric(5,2)");
            entity.Property(e => e.WithholdingRate).HasColumnType("numeric(5,2)");
            entity.Ignore(e => e.DiscountedAmount);
            entity.OwnsMany(e => e.Discounts, d => d.ToJson("Discounts"));
            foreach (var amount in new[] { nameof(InvoiceLine.GrossAmount), nameof(InvoiceLine.DiscountAmount), nameof(InvoiceLine.NetAmount),
                         nameof(InvoiceLine.VatAmount), nameof(InvoiceLine.WithholdingAmount), nameof(InvoiceLine.LineTotal),
                         nameof(InvoiceLine.InvoiceDiscountShare) })
            {
                entity.Property(amount).HasColumnType("numeric(18,2)");
            }
        });

        modelBuilder.Entity<CompanyBank>(entity =>
        {
            entity.ToTable("company_banks", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.BankCode).HasMaxLength(10).IsRequired();
            entity.Property(e => e.BankName).HasMaxLength(150).IsRequired();
            entity.Property(e => e.BranchName).HasMaxLength(150);
            entity.Property(e => e.BranchCode).HasMaxLength(30);
            entity.Property(e => e.OfficerName).HasMaxLength(150);
            entity.Property(e => e.Phone).HasMaxLength(50);
            entity.Property(e => e.Email).HasMaxLength(150);
            entity.Property(e => e.CreditLimit).HasColumnType("numeric(18,2)").IsRequired();
            entity.Property(e => e.PosLimit).HasColumnType("numeric(18,2)").IsRequired();
            entity.Property(e => e.Notes).HasMaxLength(1000);
            entity.Property(e => e.IsActive).IsRequired();
            entity.Property(e => e.CreatedAtUtc).IsRequired();
            entity.Property(e => e.UpdatedAtUtc).IsRequired();

            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.BankCode }).IsUnique();
        });

        modelBuilder.Entity<FinancialAccount>(entity =>
        {
            entity.ToTable("financial_accounts", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Name).HasMaxLength(150).IsRequired();
            entity.Property(e => e.Code).HasMaxLength(30);
            entity.Property(e => e.Currency).HasMaxLength(3).IsRequired();
            entity.Property(e => e.OpeningBalance).HasColumnType("numeric(18,2)");
            entity.Property(e => e.CurrentBalance).HasColumnType("numeric(18,2)");
            entity.Property(e => e.IsDefault).HasDefaultValue(false).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.BankProfileId);
            entity.Property(e => e.BankCode).HasMaxLength(10);
            entity.Property(e => e.AcquirerId).HasMaxLength(16);
            entity.Property(e => e.CommissionRate).HasColumnType("numeric(5,2)");
            entity.Property(e => e.CreatedAtUtc).IsRequired();
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.Code })
                .IsUnique()
                .HasFilter("\"Code\" IS NOT NULL");
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.AccountType, e.IsActive });
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.BranchId, e.AccountType, e.Currency })
                .IsUnique()
                .AreNullsDistinct(false)
                .HasFilter("\"IsDefault\" = true");
            entity.HasOne<CompanyBank>().WithMany().HasForeignKey(e => e.BankProfileId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<CustomerLedgerEntry>(entity =>
        {
            entity.ToTable("customer_ledger_entries", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Direction).HasConversion<short>().IsRequired();
            entity.Property(e => e.SourceType).HasConversion<short>().IsRequired();
            entity.Property(e => e.Amount).HasColumnType("numeric(18,2)");
            entity.Property(e => e.Currency).HasMaxLength(3).IsRequired();
            entity.Property(e => e.ExchangeRate).HasColumnType("numeric(18,6)");
            entity.Property(e => e.TryAmount).HasColumnType("numeric(18,2)");
            entity.Property(e => e.DocumentNumber).HasMaxLength(50);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.IsOfficial).HasDefaultValue(true).ValueGeneratedNever().IsRequired();
            entity.Property(e => e.CreatedAtUtc).IsRequired();
            entity.Ignore(e => e.SignedAmount);

            // Guarantees a single invoice or cancellation can never be posted twice into the customer ledger.
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.SourceType, e.SourceId })
                .IsUnique()
                .HasFilter("\"SourceId\" IS NOT NULL");
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.CustomerId, e.Currency, e.EntryDate });
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.CustomerId, e.Currency, e.IsOfficial, e.EntryDate });
        });

        modelBuilder.Entity<CustomerBalance>(entity =>
        {
            entity.ToTable("customer_balances", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Currency).HasMaxLength(3).IsRequired();
            entity.Property(e => e.DebitTotal).HasColumnType("numeric(18,2)");
            entity.Property(e => e.CreditTotal).HasColumnType("numeric(18,2)");
            entity.Property(e => e.Balance).HasColumnType("numeric(18,2)");
            entity.Property(e => e.UpdatedAtUtc).IsRequired();

            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.CustomerId, e.Currency })
                .IsUnique();
        });

        modelBuilder.Entity<FinancialTransaction>(entity =>
        {
            entity.ToTable("financial_transactions", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.TransactionType).HasConversion<short>().IsRequired();
            entity.Property(e => e.PaymentChannel).HasConversion<short>().IsRequired();
            entity.Property(e => e.Amount).HasColumnType("numeric(18,2)");
            entity.Property(e => e.Currency).HasMaxLength(3).IsRequired();
            entity.Property(e => e.ExchangeRate).HasColumnType("numeric(18,6)");
            entity.Property(e => e.TryAmount).HasColumnType("numeric(18,2)");
            entity.Property(e => e.CounterAmount).HasColumnType("numeric(18,2)");
            entity.Property(e => e.CounterCurrency).HasMaxLength(3);
            entity.Property(e => e.CounterExchangeRate).HasColumnType("numeric(18,6)");
            entity.Property(e => e.DocumentNumber).HasMaxLength(50);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.AcquirerId).HasMaxLength(16);
            entity.Property(e => e.ApprovalCode).HasMaxLength(32);
            entity.Property(e => e.ExternalReference).HasMaxLength(64);
            entity.Property(e => e.TagIds).HasColumnType("uuid[]");
            entity.Property(e => e.CreatedAtUtc).IsRequired();

            entity.HasIndex(e => e.TagIds).HasMethod("gin");
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.TransactionDate });
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.CustomerId, e.TransactionDate });
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.AccountId, e.TransactionDate });
        });

        modelBuilder.Entity<AccountMovement>(entity =>
        {
            entity.ToTable("account_movements", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Direction).HasConversion<short>().IsRequired();
            entity.Property(e => e.Amount).HasColumnType("numeric(18,2)");
            entity.Property(e => e.Currency).HasMaxLength(3).IsRequired();
            entity.Property(e => e.ExchangeRate).HasColumnType("numeric(18,6)");
            entity.Property(e => e.TryAmount).HasColumnType("numeric(18,2)");
            entity.Property(e => e.BalanceAfter).HasColumnType("numeric(18,2)");
            entity.Property(e => e.DocumentNumber).HasMaxLength(50);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.CreatedAtUtc).IsRequired();
            entity.Ignore(e => e.SignedAmount);

            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.AccountId, e.MovementDate });
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.TransactionId });
        });

        modelBuilder.Entity<PaymentAllocation>(entity =>
        {
            entity.ToTable("payment_allocations", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.AllocatedAmount).HasColumnType("numeric(18,2)");
            entity.Property(e => e.Currency).HasMaxLength(3).IsRequired();
            entity.Property(e => e.AllocatedAtUtc).IsRequired();

            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.InvoiceId });
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.TransactionId });
        });

        modelBuilder.Entity<CheckNote>(entity =>
        {
            entity.ToTable("check_notes", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Kind).HasConversion<short>().IsRequired();
            entity.Property(e => e.Direction).HasConversion<short>().IsRequired();
            entity.Property(e => e.Status).HasConversion<short>().IsRequired();
            entity.Property(e => e.DocumentNumber).HasMaxLength(50).IsRequired();
            entity.Property(e => e.PortfolioNumber).HasMaxLength(50);
            entity.Property(e => e.Amount).HasColumnType("numeric(18,2)");
            entity.Property(e => e.Currency).HasMaxLength(3).IsRequired();
            entity.Property(e => e.ExchangeRate).HasColumnType("numeric(18,6)");
            entity.Property(e => e.TryAmount).HasColumnType("numeric(18,2)");
            entity.Property(e => e.BankCode).HasMaxLength(10);
            entity.Property(e => e.BankName).HasMaxLength(100);
            entity.Property(e => e.BranchName).HasMaxLength(100);
            entity.Property(e => e.DrawerName).HasMaxLength(200);
            entity.Property(e => e.Notes).HasMaxLength(1000);
            entity.Property(e => e.CreatedAtUtc).IsRequired();
            entity.Property(e => e.UpdatedAtUtc).IsRequired();

            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.Direction, e.Status, e.DueDate });
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.CustomerId, e.DueDate });
        });

        modelBuilder.Entity<CheckNoteHistory>(entity =>
        {
            entity.ToTable("check_note_histories", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.FromStatus).HasConversion<short?>();
            entity.Property(e => e.ToStatus).HasConversion<short>().IsRequired();
            entity.Property(e => e.Notes).HasMaxLength(500);
            entity.Property(e => e.CreatedAtUtc).IsRequired();

            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.CheckNoteId, e.EventDate });
        });

        modelBuilder.Entity<CommercialReceipt>(entity =>
        {
            entity.ToTable("commercial_receipts", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.ReceiptNumber).HasMaxLength(32);
            entity.Property(e => e.ExternalDocumentNumber).HasMaxLength(64);
            entity.Property(e => e.ReceiptType).HasConversion<short>().IsRequired();
            entity.Property(e => e.Channel).HasConversion<short>().IsRequired();
            entity.Property(e => e.Status).HasConversion<short>().IsRequired();
            entity.Property(e => e.PriceMode).HasConversion<short>().IsRequired();
            entity.Property(e => e.PaymentStatus).HasConversion<short>().IsRequired();
            entity.Property(e => e.CustomerName).HasMaxLength(256);
            entity.Property(e => e.Currency).HasMaxLength(3).IsRequired();
            entity.Property(e => e.ExchangeRate).HasColumnType("numeric(18,6)");
            entity.Property(e => e.ReceiptDiscountRate).HasColumnType("numeric(9,4)");
            entity.Property(e => e.Notes).HasMaxLength(2000);
            entity.Property(e => e.CancellationReason).HasMaxLength(500);
            entity.Property(e => e.TagIds).HasColumnType("uuid[]");
            entity.Ignore(e => e.RemainingAmount);
            entity.Ignore(e => e.IsPurchase);
            entity.Ignore(e => e.IsReturn);
            entity.Ignore(e => e.IsMoneyIn);

            foreach (var amount in new[]
                     {
                         nameof(CommercialReceipt.ReceiptDiscountAmount),
                         nameof(CommercialReceipt.RoundingAmount),
                         nameof(CommercialReceipt.SubTotal),
                         nameof(CommercialReceipt.DiscountTotal),
                         nameof(CommercialReceipt.VatTotal),
                         nameof(CommercialReceipt.Total),
                         nameof(CommercialReceipt.PayableTotal),
                         nameof(CommercialReceipt.PaidAmount)
                     })
            {
                entity.Property(amount).HasColumnType("numeric(18,2)");
            }

            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.ReceiptNumber })
                .IsUnique()
                .HasFilter("\"ReceiptNumber\" IS NOT NULL");
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.ReceiptDate });
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.CustomerId })
                .HasFilter("\"CustomerId\" IS NOT NULL");
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.ConvertedInvoiceId })
                .HasFilter("\"ConvertedInvoiceId\" IS NOT NULL");
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.ReceiptType, e.Channel, e.Status });
            entity.HasIndex(e => e.TagIds).HasMethod("gin");
            entity.HasIndex(e => e.CategoryId).HasFilter("\"CategoryId\" IS NOT NULL");
            entity.HasIndex(e => e.FolderId).HasFilter("\"FolderId\" IS NOT NULL");

            entity.HasMany(e => e.Lines)
                .WithOne()
                .HasForeignKey(l => l.ReceiptId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(e => e.Payments)
                .WithOne()
                .HasForeignKey(p => p.ReceiptId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CommercialReceiptLine>(entity =>
        {
            entity.ToTable("commercial_receipt_lines", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.ReceiptId, e.LineNumber }).IsUnique();
            entity.Property(e => e.Description).HasMaxLength(500).IsRequired();
            entity.Property(e => e.ProductCode).HasMaxLength(100);
            entity.Property(e => e.Barcode).HasMaxLength(100);
            entity.Property(e => e.UnitCode).HasMaxLength(10).IsRequired();
            entity.Property(e => e.Note).HasMaxLength(500);
            entity.Property(e => e.Quantity).HasColumnType("numeric(18,4)");
            entity.Property(e => e.UnitPrice).HasColumnType("numeric(18,4)");
            entity.Property(e => e.VatRate).HasColumnType("numeric(5,2)");
            entity.Property(e => e.DiscountRate).HasColumnType("numeric(5,2)");
            entity.Ignore(e => e.DiscountedAmount);
            entity.OwnsMany(e => e.Discounts, d => d.ToJson("Discounts"));

            foreach (var amount in new[]
                     {
                         nameof(CommercialReceiptLine.GrossAmount),
                         nameof(CommercialReceiptLine.DiscountAmount),
                         nameof(CommercialReceiptLine.ReceiptDiscountShare),
                         nameof(CommercialReceiptLine.NetAmount),
                         nameof(CommercialReceiptLine.VatAmount),
                         nameof(CommercialReceiptLine.LineTotal)
                     })
            {
                entity.Property(amount).HasColumnType("numeric(18,2)");
            }
        });

        modelBuilder.Entity<CommercialReceiptPayment>(entity =>
        {
            entity.ToTable("commercial_receipt_payments", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.PaymentChannel).HasConversion<short>().IsRequired();
            entity.Property(e => e.Amount).HasColumnType("numeric(18,2)");
            entity.Property(e => e.TenderedAmount).HasColumnType("numeric(18,2)");
            entity.Property(e => e.ChangeAmount).HasColumnType("numeric(18,2)");
            entity.Property(e => e.Currency).HasMaxLength(3).IsRequired();
            entity.Property(e => e.ExchangeRate).HasColumnType("numeric(18,6)");
            entity.Property(e => e.PaidAtUtc).IsRequired();
            entity.Property(e => e.AcquirerId).HasMaxLength(16);
            entity.Property(e => e.ApprovalCode).HasMaxLength(32);
            entity.Property(e => e.ExternalReference).HasMaxLength(64);

            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.ReceiptId });
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.TransactionId });
        });

        modelBuilder.Entity<CommercialReceiptSequence>(entity =>
        {
            entity.ToTable("commercial_receipt_sequences", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Prefix).HasMaxLength(16).IsRequired();
            entity.Property(e => e.Year).IsRequired();
            entity.Property(e => e.LastValue).IsRequired();

            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.Prefix, e.Year }).IsUnique();
        });

        modelBuilder.ApplyFinanceDatabaseComments();
        modelBuilder.ApplyCommonColumnComments();
    }

    private static void ConfigureParty<TOwner>(OwnedNavigationBuilder<TOwner, InvoiceParty> party) where TOwner : class
    {
        party.Property(p => p.TaxNumber).HasColumnName("PartyTaxNumber").HasMaxLength(20);
        party.Property(p => p.Name).HasColumnName("PartyName").HasMaxLength(250);
        party.Property(p => p.TaxOffice).HasColumnName("PartyTaxOffice").HasMaxLength(100);
        party.Property(p => p.Country).HasColumnName("PartyCountry").HasMaxLength(100);
        party.Property(p => p.City).HasColumnName("PartyCity").HasMaxLength(100);
        party.Property(p => p.District).HasColumnName("PartyDistrict").HasMaxLength(100);
        party.Property(p => p.AddressLine).HasColumnName("PartyAddressLine").HasMaxLength(500);
        party.Property(p => p.Email).HasColumnName("PartyEmail").HasMaxLength(150);
        party.Property(p => p.Phone).HasColumnName("PartyPhone").HasMaxLength(50);
        party.Property(p => p.PkAlias).HasColumnName("PartyPkAlias").HasMaxLength(150);
    }
}
