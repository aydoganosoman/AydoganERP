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
    protected Guid? BranchId => _tenantContext.BranchId;
    protected bool IsAllBranchesScope => _tenantContext.IsAllBranchesScope;

    /// <summary>
    /// Temporarily widens the branch scope to all branches within the CURRENT tenant and company
    /// (for audited cross-branch operations such as 2-step stock or financial transfers).
    /// Tenant and company isolation remain strictly enforced.
    /// </summary>
    public async Task<T> ExecuteWithCompanyBranchScopeAsync<T>(
        Func<Task<T>> action,
        CancellationToken cancellationToken = default)
    {
        var previousBranchId = _tenantContext.BranchId;
        var previousAll = _tenantContext.IsAllBranchesScope;
        var hasRelationalTx = Database.IsRelational() && Database.CurrentTransaction is not null;

        _tenantContext.SetAllBranchesScope();
        if (hasRelationalTx)
        {
            await Database.ExecuteSqlRawAsync(
                "SELECT set_config('app.current_branch_scope', 'all', true), set_config('app.current_branch_id', '', true);",
                cancellationToken);
        }

        try
        {
            return await action();
        }
        finally
        {
            if (previousAll)
            {
                _tenantContext.SetAllBranchesScope();
            }
            else if (previousBranchId.HasValue)
            {
                _tenantContext.SetBranch(previousBranchId.Value);
            }

            if (hasRelationalTx)
            {
                var restoreScope = previousAll
                    ? "all"
                    : previousBranchId.HasValue
                        ? "branch"
                        : string.Empty;
                var restoreBranch = previousBranchId?.ToString() ?? string.Empty;
                await Database.ExecuteSqlInterpolatedAsync(
                    $"SELECT set_config('app.current_branch_scope', {restoreScope}, true), set_config('app.current_branch_id', {restoreBranch}, true);",
                    CancellationToken.None);
            }
        }
    }

    public Task ExecuteWithCompanyBranchScopeAsync(
        Func<Task> action,
        CancellationToken cancellationToken = default) =>
        ExecuteWithCompanyBranchScopeAsync(async () =>
        {
            await action();
            return true;
        }, cancellationToken);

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
                // Dynamic filter by the most specific scope interface implemented by the entity.
                var isCrossBranch = typeof(ICrossBranchEntity).IsAssignableFrom(entityType.ClrType);
                var isBranch = !isCrossBranch && typeof(IBranchEntity).IsAssignableFrom(entityType.ClrType);
                var isOptionalBranch = !isCrossBranch && !isBranch && typeof(IOptionalBranchEntity).IsAssignableFrom(entityType.ClrType);
                var isCompanyEntity = typeof(ICompanyEntity).IsAssignableFrom(entityType.ClrType);

                var filter = isCrossBranch
                    ? nameof(ConfigureCrossBranchFilter)
                    : isBranch
                        ? nameof(ConfigureBranchFilter)
                        : isOptionalBranch
                            ? nameof(ConfigureOptionalBranchFilter)
                            : isCompanyEntity
                                ? nameof(ConfigureCompanyFilter)
                                : nameof(ConfigureTenantFilter);

                var method = typeof(TenantDbContext)
                    .GetMethod(filter, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    ?.MakeGenericMethod(entityType.ClrType);

                method?.Invoke(this, new object[] { modelBuilder });

                // Configure Composite Index: (TenantId, [CompanyId], [BranchId], PrimaryKeyColumns...)
                var tenantIdProp = entityType.FindProperty("TenantId");
                var pkProps = entityType.FindPrimaryKey()?.Properties;
                if (tenantIdProp != null && pkProps != null)
                {
                    var indexProps = new List<IMutableProperty> { tenantIdProp };
                    if (isCompanyEntity)
                    {
                        indexProps.Add(entityType.FindProperty("CompanyId")!);
                    }
                    if (isCrossBranch || isBranch || isOptionalBranch)
                    {
                        var branchIdProp = entityType.FindProperty("BranchId");
                        if (branchIdProp != null)
                        {
                            indexProps.Add(branchIdProp);
                        }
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

    private void ConfigureBranchFilter<TEntity>(ModelBuilder modelBuilder)
        where TEntity : class, IBranchEntity
    {
        modelBuilder.Entity<TEntity>().HasQueryFilter(e =>
            e.TenantId == TenantId && e.CompanyId == CompanyId && (IsAllBranchesScope || e.BranchId == BranchId));
    }

    private void ConfigureOptionalBranchFilter<TEntity>(ModelBuilder modelBuilder)
        where TEntity : class, IOptionalBranchEntity
    {
        modelBuilder.Entity<TEntity>().HasQueryFilter(e =>
            e.TenantId == TenantId && e.CompanyId == CompanyId &&
            (IsAllBranchesScope || e.BranchId == null || e.BranchId == BranchId));
    }

    private void ConfigureCrossBranchFilter<TEntity>(ModelBuilder modelBuilder)
        where TEntity : class, ICrossBranchEntity
    {
        modelBuilder.Entity<TEntity>().HasQueryFilter(e =>
            e.TenantId == TenantId && e.CompanyId == CompanyId &&
            (IsAllBranchesScope || e.BranchId == BranchId || e.TargetBranchId == BranchId));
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

        foreach (var entry in ChangeTracker.Entries<IBranchEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                if (entry.Entity.BranchId == Guid.Empty)
                {
                    entry.Entity.BranchId = _tenantContext.BranchId
                        ?? throw new InvalidOperationException($"Branch ID is missing and cannot be resolved for new {entry.Entity.GetType().Name} entity.");
                }
                else if (!_tenantContext.IsAllBranchesScope && _tenantContext.BranchId.HasValue && entry.Entity.BranchId != _tenantContext.BranchId.Value)
                {
                    throw new InvalidOperationException($"Cannot create {entry.Entity.GetType().Name} in branch {entry.Entity.BranchId} while scoped to branch {_tenantContext.BranchId}.");
                }
            }
        }

        foreach (var entry in ChangeTracker.Entries<IOptionalBranchEntity>())
        {
            if (entry.State == EntityState.Added && !_tenantContext.IsAllBranchesScope &&
                entry.Entity.BranchId.HasValue && _tenantContext.BranchId.HasValue &&
                entry.Entity.BranchId.Value != _tenantContext.BranchId.Value)
            {
                throw new InvalidOperationException($"Cannot create {entry.Entity.GetType().Name} in branch {entry.Entity.BranchId} while scoped to branch {_tenantContext.BranchId}.");
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
