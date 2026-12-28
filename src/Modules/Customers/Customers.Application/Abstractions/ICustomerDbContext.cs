using System.Data.Common;
using Customers.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Customers.Application.Abstractions;

public interface ICustomerDbContext
{
    DbSet<Customer> Customers { get; }
    DbSet<CustomerDocument> Documents { get; }
    DbSet<CustomerBalanceSnapshot> BalanceSnapshots { get; }
    DatabaseFacade Database { get; }
    DbTransaction? CurrentDbTransaction { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

/// <summary>Marks a request that runs inside a tenant-scoped Customers transaction.</summary>
public interface ICustomerRequest;
