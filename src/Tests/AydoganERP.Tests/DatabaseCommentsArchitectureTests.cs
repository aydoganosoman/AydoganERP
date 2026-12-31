using BuildingBlocks.Domain.Interfaces;
using Approvals.Infrastructure.Data;
using Orders.Infrastructure.Data;
using BuildingBlocks.Infrastructure.Idempotency;
using CompanySettings.Infrastructure.Data;
using Customers.Infrastructure.Data;
using EInvoice.Infrastructure.Data;
using Finance.Infrastructure.Data;
using Identity.Infrastructure.Data;
using Inventory.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Shared.Infrastructure.Data;
using SystemReference.Infrastructure.Data;
using TenantManagement.Infrastructure.Data;

namespace AydoganERP.Tests;

public class DatabaseCommentsArchitectureTests
{
    public static TheoryData<string, Func<DbContext>> AllDbContexts =>
        new()
        {
            {
                nameof(IdempotencyDbContext),
                () => new IdempotencyDbContext(BuildOptions<IdempotencyDbContext>())
            },
            {
                nameof(MasterDbContext),
                () => new MasterDbContext(BuildOptions<MasterDbContext>())
            },
            {
                nameof(IdentityDbContext),
                () => new IdentityDbContext(BuildOptions<IdentityDbContext>())
            },
            {
                nameof(SystemReferenceDbContext),
                () => new SystemReferenceDbContext(BuildOptions<SystemReferenceDbContext>())
            },
            {
                nameof(CompanySettingsDbContext),
                () => new CompanySettingsDbContext(BuildOptions<CompanySettingsDbContext>(), new StubTenantContext())
            },
            {
                nameof(CustomerDbContext),
                () => new CustomerDbContext(BuildOptions<CustomerDbContext>(), new StubTenantContext())
            },
            {
                nameof(SharedDbContext),
                () => new SharedDbContext(BuildOptions<SharedDbContext>(), new StubTenantContext())
            },
            {
                nameof(ApprovalsDbContext),
                () => new ApprovalsDbContext(BuildOptions<ApprovalsDbContext>(), new StubTenantContext())
            },
            {
                nameof(OrdersDbContext),
                () => new OrdersDbContext(BuildOptions<OrdersDbContext>(), new StubTenantContext())
            },
            {
                nameof(EInvoiceDbContext),
                () => new EInvoiceDbContext(BuildOptions<EInvoiceDbContext>(), new StubTenantContext())
            },
            {
                nameof(InventoryDbContext),
                () => new InventoryDbContext(BuildOptions<InventoryDbContext>(), new StubTenantContext())
            },
            {
                nameof(FinanceDbContext),
                () => new FinanceDbContext(BuildOptions<FinanceDbContext>(), new StubTenantContext())
            }
        };

    [Theory]
    [MemberData(nameof(AllDbContexts))]
    public void AllTablesAndColumns_MustHaveComments(string contextName, Func<DbContext> factory)
    {
        using var db = factory();
        var missing = new List<string>();

        var model = db.GetService<IDesignTimeModel>().Model;

        foreach (var entityType in model.GetEntityTypes())
        {
            if (entityType.IsTableExcludedFromMigrations() || entityType.IsMappedToJson())
            {
                continue;
            }

            var tableName = entityType.GetTableName();
            if (tableName is null)
            {
                continue;
            }

            var schema = entityType.GetSchema() ?? "public";
            var fullTable = $"{schema}.{tableName}";

            if (!entityType.IsOwned() && string.IsNullOrWhiteSpace(entityType.GetComment()))
            {
                missing.Add($"TABLE {fullTable} ({entityType.ClrType.Name})");
            }

            foreach (var property in entityType.GetProperties())
            {
                if (entityType.IsOwned() && property.IsPrimaryKey())
                {
                    continue;
                }

                if (string.IsNullOrWhiteSpace(property.GetComment()))
                {
                    missing.Add($"COLUMN {fullTable}.{property.Name}");
                }
            }

            CheckComplexProperties(entityType, fullTable, missing);
        }

        Assert.True(
            missing.Count == 0,
            $"{contextName} has {missing.Count} missing database comment(s):\n" + string.Join("\n", missing)
        );
    }

    private static void CheckComplexProperties(ITypeBase typeBase, string fullTable, List<string> missing)
    {
        foreach (var complexProperty in typeBase.GetComplexProperties())
        {
            var complexType = complexProperty.ComplexType;
            foreach (var property in complexType.GetProperties())
            {
                if (string.IsNullOrWhiteSpace(property.GetComment()))
                {
                    missing.Add($"COMPLEX COLUMN {fullTable}.{complexProperty.Name}.{property.Name}");
                }
            }

            CheckComplexProperties(complexType, fullTable, missing);
        }
    }

    private static DbContextOptions<TContext> BuildOptions<TContext>()
        where TContext : DbContext =>
        new DbContextOptionsBuilder<TContext>()
            .UseNpgsql("Host=localhost;Database=design_time")
            .Options;

    private sealed class StubTenantContext : ITenantContext
    {
        public Guid? TenantId { get; private set; } = Guid.Empty;
        public Guid? CompanyId { get; private set; } = Guid.Empty;
        public Guid? BranchId { get; private set; }
        public bool IsAllBranchesScope { get; private set; } = true;

        public void SetTenant(Guid tenantId) => TenantId = tenantId;

        public void SetCompany(Guid companyId) => CompanyId = companyId;

        public void SetBranch(Guid branchId) { BranchId = branchId; IsAllBranchesScope = false; }

        public void SetAllBranchesScope() { BranchId = null; IsAllBranchesScope = true; }
    }
}
