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

    protected TenantDbContext(DbContextOptions options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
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
                // Dynamic Filter: e => e.TenantId == TenantId
                var method = typeof(TenantDbContext)
                    .GetMethod(nameof(ConfigureTenantFilter), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    ?.MakeGenericMethod(entityType.ClrType);
                
                method?.Invoke(this, new object[] { modelBuilder });

                // Configure Composite Index: (TenantId, PrimaryKeyColumns...)
                var tenantIdProp = entityType.FindProperty("TenantId");
                var pkProps = entityType.FindPrimaryKey()?.Properties;
                if (tenantIdProp != null && pkProps != null)
                {
                    var indexProps = new List<IMutableProperty> { tenantIdProp };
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
        return base.SaveChangesAsync(cancellationToken);
    }
}
