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
    DatabaseFacade Database { get; }

    /// <summary>The open request transaction, for services that must write inside it (document numbering).</summary>
    DbTransaction? CurrentDbTransaction { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
