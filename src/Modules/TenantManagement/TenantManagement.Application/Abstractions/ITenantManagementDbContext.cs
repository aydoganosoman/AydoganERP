using Microsoft.EntityFrameworkCore;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Abstractions;

public interface ITenantManagementDbContext
{
    DbSet<Tenant> Tenants { get; }
    DbSet<Company> Companies { get; }
    DbSet<CompanyEInvoiceSettings> EInvoiceSettings { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
