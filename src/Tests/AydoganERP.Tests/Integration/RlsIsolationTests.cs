using BuildingBlocks.Domain.Interfaces;
using Inventory.Domain.Entities;
using Inventory.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AydoganERP.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class RlsIsolationTests
{
    private readonly PostgresFixture _fixture;

    public RlsIsolationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task AppRole_CannotBypassRls()
    {
        await using var connection = new NpgsqlConnection(_fixture.AppConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            "SELECT rolsuper OR rolbypassrls FROM pg_roles WHERE rolname = current_user", connection);

        Assert.False((bool)(await command.ExecuteScalarAsync())!);
    }

    [Fact]
    public async Task ProductsTable_HasForcedRls()
    {
        await using var connection = new NpgsqlConnection(_fixture.AppAdminConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            "SELECT relrowsecurity AND relforcerowsecurity FROM pg_class WHERE oid = 'inventory.products'::regclass",
            connection);

        Assert.True((bool)(await command.ExecuteScalarAsync())!);
    }

    /// <summary>Catches a module whose migration forgets the policy: every tenant-scoped table must be isolated.</summary>
    [Fact]
    public async Task EveryTenantScopedTable_HasForcedRlsAndPolicy()
    {
        await using var connection = new NpgsqlConnection(_fixture.AppAdminConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("""
            SELECT n.nspname || '.' || c.relname
            FROM pg_class c
            JOIN pg_namespace n ON n.oid = c.relnamespace
            WHERE c.relkind = 'r'
              AND n.nspname NOT IN ('pg_catalog', 'information_schema')
              AND EXISTS (SELECT 1 FROM pg_attribute a
                          WHERE a.attrelid = c.oid AND a.attname = 'TenantId' AND NOT a.attisdropped)
              AND NOT (c.relrowsecurity AND c.relforcerowsecurity
                       AND EXISTS (SELECT 1 FROM pg_policy p WHERE p.polrelid = c.oid))
            ORDER BY 1
            """, connection);

        var unprotected = new List<string>();
        await using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                unprotected.Add(reader.GetString(0));
            }
        }

        Assert.Empty(unprotected);
    }

    [Fact]
    public async Task RawSql_WithoutTenant_ReturnsNoRows()
    {
        var tenantId = Guid.NewGuid();
        await SeedProductAsync(tenantId);

        await using var connection = new NpgsqlConnection(_fixture.AppConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            $"SELECT count(*) FROM inventory.products WHERE \"TenantId\" = '{tenantId}'", connection);

        Assert.Equal(0L, await command.ExecuteScalarAsync());
    }

    [Fact]
    public async Task Interceptor_IsolatesTenants_WhenQueryFilterIsDisabled()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var productA = await SeedProductAsync(tenantA);
        var productB = await SeedProductAsync(tenantB);

        await using var db = CreateContext(tenantA);
        await using var transaction = await db.Database.BeginTransactionAsync();

        var visible = await db.Products.IgnoreQueryFilters()
            .Where(p => p.Id == productA || p.Id == productB)
            .Select(p => p.Id)
            .ToListAsync();

        Assert.Equal(new[] { productA }, visible);
    }

    [Fact]
    public async Task Interceptor_IsolatesCompaniesInsideTenant_WhenQueryFilterIsDisabled()
    {
        var tenantId = Guid.NewGuid();
        var companyA = Guid.NewGuid();
        var companyB = Guid.NewGuid();
        var productA = await SeedProductAsync(tenantId, companyA);
        var productB = await SeedProductAsync(tenantId, companyB);

        await using var db = CreateContext(tenantId, companyA);
        await using var transaction = await db.Database.BeginTransactionAsync();

        var visible = await db.Products.IgnoreQueryFilters()
            .Where(p => p.Id == productA || p.Id == productB)
            .Select(p => p.Id)
            .ToListAsync();

        Assert.Equal(new[] { productA }, visible);
    }

    [Fact]
    public async Task Insert_ForAnotherCompany_IsRejectedByDatabase()
    {
        var tenantId = Guid.NewGuid();
        var product = new Product(Guid.NewGuid(), "Urun", "SKU-1", 10m, 1) { TenantId = tenantId, CompanyId = Guid.NewGuid() };

        await using var db = CreateContext(tenantId, Guid.NewGuid());
        db.Products.Add(product);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, ((PostgresException)exception.InnerException!).SqlState);
    }

    [Fact]
    public async Task Query_OutsideTransaction_FailsClosed()
    {
        var tenantId = Guid.NewGuid();
        var productId = await SeedProductAsync(tenantId);

        await using var db = CreateContext(tenantId);

        Assert.False(await db.Products.AnyAsync(p => p.Id == productId));
    }

    [Fact]
    public async Task SingleInsert_RunsInsideTenantTransaction()
    {
        var tenantId = Guid.NewGuid();
        var product = new Product(Guid.NewGuid(), "Urun", "SKU-1", 10m, 1);

        await using (var db = CreateContext(tenantId))
        {
            db.Products.Add(product);
            await db.SaveChangesAsync();
        }

        await using var verify = CreateContext(tenantId);
        await using var transaction = await verify.Database.BeginTransactionAsync();
        Assert.True(await verify.Products.AnyAsync(p => p.Id == product.Id));
    }

    [Fact]
    public async Task Insert_ForAnotherTenant_IsRejectedByDatabase()
    {
        var product = new Product(Guid.NewGuid(), "Urun", "SKU-1", 10m, 1) { TenantId = Guid.NewGuid() };

        await using var db = CreateContext(Guid.NewGuid());
        db.Products.Add(product);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, ((PostgresException)exception.InnerException!).SqlState);
    }

    [Fact]
    public async Task Update_OfAnotherTenantsRow_AffectsNothing()
    {
        var tenantB = Guid.NewGuid();
        var productB = await SeedProductAsync(tenantB);

        await using var db = CreateContext(Guid.NewGuid());
        await using var transaction = await db.Database.BeginTransactionAsync();
        var affected = await db.Database.ExecuteSqlRawAsync(
            $"UPDATE inventory.products SET \"Name\" = 'hacked' WHERE \"Id\" = '{productB}'");

        Assert.Equal(0, affected);
    }

    [Fact]
    public async Task TenantSetting_DoesNotLeakThroughPooledConnection()
    {
        var tenantId = Guid.NewGuid();
        var productId = await SeedProductAsync(tenantId);
        var singleConnectionPool = new NpgsqlConnectionStringBuilder(_fixture.AppConnection)
        {
            MaxPoolSize = 1,
            ApplicationName = "rls-leak-test",
            NoResetOnClose = true
        }.ConnectionString;

        var options = new DbContextOptionsBuilder<InventoryDbContext>().UseNpgsql(singleConnectionPool).Options;
        await using (var db = new InventoryDbContext(options, new FixedTenantContext(tenantId)))
        {
            await using var transaction = await db.Database.BeginTransactionAsync();
            Assert.True(await db.Products.AnyAsync(p => p.Id == productId));
            await transaction.CommitAsync();
        }

        await using var connection = new NpgsqlConnection(singleConnectionPool);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            $"SELECT count(*) FROM inventory.products WHERE \"Id\" = '{productId}'", connection);

        Assert.Equal(0L, await command.ExecuteScalarAsync());
    }

    private InventoryDbContext CreateContext(Guid tenantId, Guid? companyId = null)
    {
        var options = new DbContextOptionsBuilder<InventoryDbContext>().UseNpgsql(_fixture.AppConnection).Options;
        return new InventoryDbContext(options, new FixedTenantContext(tenantId, companyId));
    }

    private async Task<Guid> SeedProductAsync(Guid tenantId, Guid? companyId = null)
    {
        var id = Guid.NewGuid();
        await PostgresFixture.ExecuteAsync(_fixture.AppAdminConnection, $"""
            INSERT INTO inventory.products ("Id", "TenantId", "CompanyId", "Name", "Sku", "SalesPrice", "StockQuantity")
            VALUES ('{id}', '{tenantId}', '{companyId ?? tenantId}', 'Seed', '{id}', 1, 1)
            """);
        return id;
    }

    private sealed class FixedTenantContext : ITenantContext
    {
        public FixedTenantContext(Guid tenantId, Guid? companyId = null)
        {
            TenantId = tenantId;
            CompanyId = companyId ?? tenantId;
        }

        public Guid? TenantId { get; private set; }
        public Guid? CompanyId { get; private set; }
        public Guid? BranchId { get; private set; }
        public bool IsAllBranchesScope { get; private set; } = true;

        public void SetTenant(Guid tenantId)
        {
            TenantId = tenantId;
        }

        public void SetCompany(Guid companyId)
        {
            CompanyId = companyId;
        }

        public void SetBranch(Guid branchId)
        {
            BranchId = branchId;
            IsAllBranchesScope = false;
        }

        public void SetAllBranchesScope()
        {
            BranchId = null;
            IsAllBranchesScope = true;
        }
    }
}
