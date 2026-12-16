using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BuildingBlocks.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace BuildingBlocks.Infrastructure.Data;

public abstract class TenantDbContext : DbContext
{
    protected readonly ITenantContext _tenantContext;

    protected Guid? TenantId => _tenantContext.TenantId;
    protected Guid? CompanyId => _tenantContext.CompanyId;

    protected TenantDbContext(DbContextOptions options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;

        // RLS needs a transaction; EF would otherwise skip it for single-statement saves.
        Database.AutoTransactionBehavior = AutoTransactionBehavior.Always;
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        base.OnConfiguring(optionsBuilder);
        
        // Add the Tenant RLS Interceptor
        optionsBuilder.AddInterceptors(new TenantRlsInterceptor(_tenantContext));
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(ITenantEntity).IsAssignableFrom(entityType.ClrType))
            {
                // Dynamic filter on the tenant, and on the company for company-owned data.
                var isCompanyEntity = typeof(ICompanyEntity).IsAssignableFrom(entityType.ClrType);
                var filter = isCompanyEntity ? nameof(ConfigureCompanyFilter) : nameof(ConfigureTenantFilter);
                var method = typeof(TenantDbContext)
                    .GetMethod(filter, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    ?.MakeGenericMethod(entityType.ClrType);
                
                method?.Invoke(this, new object[] { modelBuilder });

                // Configure Composite Index: (TenantId, PrimaryKeyColumns...)
                var tenantIdProp = entityType.FindProperty("TenantId");
                var pkProps = entityType.FindPrimaryKey()?.Properties;
                if (tenantIdProp != null && pkProps != null)
                {
                    var indexProps = new List<IMutableProperty> { tenantIdProp };
                    if (isCompanyEntity)
                    {
                        indexProps.Add(entityType.FindProperty("CompanyId")!);
                    }
                    indexProps.AddRange(pkProps);
                    
                    var existingIndex = entityType.FindIndex(indexProps);
                    if (existingIndex == null)
                    {
                        entityType.AddIndex(indexProps);
                    }
                }
            }
        }
    }

    private void ConfigureTenantFilter<TEntity>(ModelBuilder modelBuilder)
        where TEntity : class, ITenantEntity
    {
        modelBuilder.Entity<TEntity>().HasQueryFilter(e => e.TenantId == TenantId);
    }

    private void ConfigureCompanyFilter<TEntity>(ModelBuilder modelBuilder)
        where TEntity : class, ICompanyEntity
    {
        modelBuilder.Entity<TEntity>().HasQueryFilter(e => e.TenantId == TenantId && e.CompanyId == CompanyId);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<ITenantEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                if (entry.Entity.TenantId == Guid.Empty)
                {
                    if (_tenantContext.TenantId.HasValue)
                    {
                        entry.Entity.TenantId = _tenantContext.TenantId.Value;
                    }
                    else
                    {
                        throw new InvalidOperationException($"Tenant ID is missing and cannot be resolved for new {entry.Entity.GetType().Name} entity.");
                    }
                }
            }
        }

        foreach (var entry in ChangeTracker.Entries<ICompanyEntity>())
        {
            if (entry.State == EntityState.Added && entry.Entity.CompanyId == Guid.Empty)
            {
                entry.Entity.CompanyId = _tenantContext.CompanyId
                    ?? throw new InvalidOperationException($"Company ID is missing and cannot be resolved for new {entry.Entity.GetType().Name} entity.");
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
