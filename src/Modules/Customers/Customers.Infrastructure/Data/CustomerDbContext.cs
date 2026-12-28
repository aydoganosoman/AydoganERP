using System.Data.Common;
using BuildingBlocks.Domain.Interfaces;
using BuildingBlocks.Infrastructure.Data;
using BuildingBlocks.Infrastructure.Inbox;
using Customers.Application.Abstractions;
using Customers.Domain.Entities;
using Customers.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage;

namespace Customers.Infrastructure.Data;

public class CustomerDbContext : TenantDbContext, ICustomerDbContext, IInboxDbContext
{
    private const string Schema = "customers";

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<CustomerBankAccount> BankAccounts => Set<CustomerBankAccount>();
    public DbSet<CustomerBranch> Branches => Set<CustomerBranch>();
    public DbSet<CustomerContact> Contacts => Set<CustomerContact>();
    public DbSet<CustomerNumber> Numbers => Set<CustomerNumber>();
    public DbSet<CustomerNote> Notes => Set<CustomerNote>();
    public DbSet<CustomerEInvoiceAlias> EInvoiceAliases => Set<CustomerEInvoiceAlias>();
    public DbSet<CustomerDocument> Documents => Set<CustomerDocument>();
    public DbSet<CustomerBalanceSnapshot> BalanceSnapshots => Set<CustomerBalanceSnapshot>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();

    public DbTransaction? CurrentDbTransaction => Database.CurrentTransaction?.GetDbTransaction();

    public CustomerDbContext(DbContextOptions<CustomerDbContext> options, ITenantContext tenantContext)
        : base(options, tenantContext) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ConfigureInbox(Schema);

        modelBuilder.Entity<Customer>(entity =>
        {
            entity.ToTable("customers", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Code).HasMaxLength(50).IsRequired();
            entity.Property(e => e.CustomerName).HasMaxLength(250).IsRequired();
            entity.Property(e => e.Name).HasMaxLength(100);
            entity.Property(e => e.SurName).HasMaxLength(100);
            entity
                .HasIndex(e => new
                {
                    e.TenantId,
                    e.CompanyId,
                    e.Code
                })
                .IsUnique();

            entity.ComplexProperty(
                e => e.TaxInfo,
                tax =>
                {
                    tax.Property(t => t.TaxNumber).HasColumnName("TaxNumber").HasMaxLength(20);
                    tax.Property(t => t.TaxOffice).HasColumnName("TaxOffice").HasMaxLength(100);
                    tax.Property(t => t.TaxOfficeCode).HasColumnName("TaxOfficeCode").HasMaxLength(10);
                }
            );
            entity.ComplexProperty(e => e.Contact, ConfigureContact);
            entity.ComplexProperty(e => e.Address, ConfigureAddress);

            entity.HasMany(e => e.BankAccounts).WithOne().HasForeignKey(e => e.CustomerId).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(e => e.Branches).WithOne().HasForeignKey(e => e.CustomerId).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(e => e.Contacts).WithOne().HasForeignKey(e => e.CustomerId).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(e => e.Numbers).WithOne().HasForeignKey(e => e.CustomerId).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(e => e.Notes).WithOne().HasForeignKey(e => e.CustomerId).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(e => e.EInvoiceAliases).WithOne().HasForeignKey(e => e.CustomerId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CustomerEInvoiceAlias>(entity =>
        {
            entity.ToTable("customer_einvoice_aliases", Schema);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Alias).HasMaxLength(CustomerEInvoiceAlias.MaxAliasLength).IsRequired();
            entity
                .HasIndex(e => new
                {
                    e.CustomerId,
                    e.Alias,
                    e.DocumentKind
                })
                .IsUnique();
        });

        modelBuilder.Entity<CustomerBankAccount>(entity =>
        {
            entity.ToTable("customer_bank_accounts", Schema);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Iban).HasMaxLength(34).IsRequired();
            entity.Property(e => e.BankName).HasMaxLength(150).IsRequired();
            entity.Property(e => e.CurrencyType).HasMaxLength(3).IsRequired();
        });

        modelBuilder.Entity<CustomerDocument>(entity =>
        {
            entity.ToTable("customer_documents", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.CustomerId).IsRequired();
            entity.Property(e => e.DocumentType).IsRequired();
            entity.Property(e => e.Title).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.ObjectKey).HasMaxLength(500).IsRequired();
            entity.Property(e => e.OriginalFileName).HasMaxLength(255).IsRequired();
            entity.Property(e => e.ContentType).HasMaxLength(100).IsRequired();
            entity.Property(e => e.SizeBytes).IsRequired();
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.TenantId).IsRequired();
            entity.Property(e => e.CompanyId).IsRequired();

            entity.HasOne<Customer>().WithMany().HasForeignKey(e => e.CustomerId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.CustomerId, e.CreatedAt });
        });

        modelBuilder.Entity<CustomerBranch>(entity =>
        {
            entity.ToTable("customer_branches", Schema);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Name).HasMaxLength(150).IsRequired();
            entity.ComplexProperty(e => e.Contact, ConfigureContact);
            entity.ComplexProperty(e => e.Address, ConfigureAddress);
        });

        modelBuilder.Entity<CustomerContact>(entity =>
        {
            entity.ToTable("customer_contacts", Schema);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Name).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Surname).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Title).HasMaxLength(100);
            entity.Property(e => e.Gsm).HasMaxLength(30);
            entity.Property(e => e.Email).HasMaxLength(150);
        });

        modelBuilder.Entity<CustomerNumber>(entity =>
        {
            entity.ToTable("customer_numbers", Schema);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Description).HasMaxLength(100).IsRequired();
        });

        modelBuilder.Entity<CustomerNote>(entity =>
        {
            entity.ToTable("customer_notes", Schema);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Note).HasMaxLength(2000).IsRequired();
            entity.Property(e => e.CreatedBy).HasMaxLength(256);
        });

        modelBuilder.Entity<CustomerBalanceSnapshot>(entity =>
        {
            entity.ToTable("customer_balance_snapshots", Schema);
            entity.HasKey(e => e.CustomerId);
            entity.Property(e => e.CustomerId).ValueGeneratedNever();
            entity.Property(e => e.TenantId).IsRequired();
            entity.Property(e => e.CompanyId).IsRequired();
            entity.Property(e => e.DebitTotal).HasPrecision(18, 2).IsRequired();
            entity.Property(e => e.CreditTotal).HasPrecision(18, 2).IsRequired();
            entity.Property(e => e.Balance).HasPrecision(18, 2).IsRequired();
            entity.Property(e => e.CurrencyBalancesJson).HasColumnName("CurrencyBalances").HasColumnType("jsonb").IsRequired();
            entity.Property(e => e.Version).IsRequired();
            entity.Property(e => e.UpdatedAtUtc).IsRequired();

            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.Balance });
        });

        modelBuilder.ApplyCustomerDatabaseComments();
        modelBuilder.ApplyCommonColumnComments();
    }

    private static void ConfigureContact(ComplexPropertyBuilder<ContactInfo> contact)
    {
        contact.Property(c => c.Email).HasColumnName("Email").HasMaxLength(150);
        contact.Property(c => c.Phone).HasColumnName("Phone").HasMaxLength(30);
        contact.Property(c => c.Fax).HasColumnName("Fax").HasMaxLength(30);
        contact.Property(c => c.Website).HasColumnName("Website").HasMaxLength(250);
    }

    private static void ConfigureAddress(ComplexPropertyBuilder<Address> address)
    {
        address.Property(a => a.CityId).HasColumnName("CityId");
        address.Property(a => a.DistrictId).HasColumnName("DistrictId");
        address.Property(a => a.Line).HasColumnName("AddressLine").HasMaxLength(500);
        address.Property(a => a.Neighborhood).HasColumnName("Neighborhood").HasMaxLength(150);
        address.Property(a => a.Street).HasColumnName("Street").HasMaxLength(150);
        address.Property(a => a.BuildingNumber).HasColumnName("BuildingNumber").HasMaxLength(20);
        address.Property(a => a.DoorNumber).HasColumnName("DoorNumber").HasMaxLength(20);
        address.Property(a => a.PostalCode).HasColumnName("PostalCode").HasMaxLength(5);
    }
}
