using Microsoft.EntityFrameworkCore;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Abstractions;

public interface ITenantManagementDbContext
{
    DbSet<Tenant> Tenants { get; }
    DbSet<TenantBillingProfile> TenantBillingProfiles { get; }
    DbSet<TenantFeature> TenantFeatures { get; }
    DbSet<TenantLicenseEvent> TenantLicenseEvents { get; }
    DbSet<TenantBillingRecord> TenantBillingRecords { get; }
    DbSet<Company> Companies { get; }
    DbSet<Branch> Branches { get; }
    DbSet<CompanyEInvoiceSettings> EInvoiceSettings { get; }
    void EnqueueOutboxMessage<TMessage>(TMessage message) where TMessage : class;
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
