using System;
using System.Linq;
using System.Threading.Tasks;
using BuildingBlocks.Domain.Interfaces;
using Inventory.Domain.Entities;
using Inventory.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AydoganERP.Tests;

public class FakeTenantContext : ITenantContext
{
    public Guid? TenantId { get; private set; }

    public Guid? CompanyId { get; private set; }

    public void SetCompany(Guid companyId)
    {
        CompanyId = companyId;
    }

    public void SetTenant(Guid tenantId)
    {
        TenantId = tenantId;
        CompanyId = tenantId;
    }
}

public class MultiTenantFilterTests
{
    [Fact]
    public async Task EFCore_QueryFilter_Isolates_TenantData()
    {
        // Arrange
        var tenantContext = new FakeTenantContext();
        var options = new DbContextOptionsBuilder<InventoryDbContext>()
            .UseInMemoryDatabase(databaseName: "MultiTenantFilterTests_QueryFilter")
            .Options;

        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();

        // Seed database
        using (var seedDb = new InventoryDbContext(options, tenantContext))
        {
            // Seed Tenant A Products
            tenantContext.SetTenant(tenantA);
            seedDb.Products.Add(new Product(Guid.NewGuid(), "Tenant A Item 1", "T_A_1", 100m, 10));
            seedDb.Products.Add(new Product(Guid.NewGuid(), "Tenant A Item 2", "T_A_2", 200m, 20));
            await seedDb.SaveChangesAsync();

            // Seed Tenant B Products
            tenantContext.SetTenant(tenantB);
            seedDb.Products.Add(new Product(Guid.NewGuid(), "Tenant B Item 1", "T_B_1", 150m, 5));
            await seedDb.SaveChangesAsync();
        }

        // Act & Assert for Tenant A
        using (var testDb = new InventoryDbContext(options, tenantContext))
        {
            tenantContext.SetTenant(tenantA);
            var tenantAProducts = await testDb.Products.ToListAsync();

            Assert.Equal(2, tenantAProducts.Count);
            Assert.All(tenantAProducts, p => Assert.Equal(tenantA, p.TenantId));
        }

        // Act & Assert for Tenant B
        using (var testDb = new InventoryDbContext(options, tenantContext))
        {
            tenantContext.SetTenant(tenantB);
            var tenantBProducts = await testDb.Products.ToListAsync();

            Assert.Single(tenantBProducts);
            Assert.Equal(tenantB, tenantBProducts[0].TenantId);
        }
    }

    [Fact]
    public async Task EFCore_QueryFilter_Isolates_CompaniesInsideTenant()
    {
        var tenantContext = new FakeTenantContext();
        var tenantId = Guid.NewGuid();
        var companyA = Guid.NewGuid();
        var companyB = Guid.NewGuid();
        var options = new DbContextOptionsBuilder<InventoryDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        tenantContext.SetTenant(tenantId);
        tenantContext.SetCompany(companyA);
        await using (var seed = new InventoryDbContext(options, tenantContext))
        {
            seed.Products.Add(new Product(Guid.NewGuid(), "Company A Item", "C_A_1", 100m, 10));
            await seed.SaveChangesAsync();
        }

        tenantContext.SetCompany(companyB);
        await using (var other = new InventoryDbContext(options, tenantContext))
        {
            Assert.Empty(await other.Products.ToListAsync());
        }

        tenantContext.SetCompany(companyA);
        await using (var owner = new InventoryDbContext(options, tenantContext))
        {
            var product = Assert.Single(await owner.Products.ToListAsync());
            Assert.Equal(companyA, product.CompanyId);
        }
    }

    [Fact]
    public async Task SaveChangesAsync_AutoAssigns_TenantId_WhenEmpty()
    {
        // Arrange
        var tenantContext = new FakeTenantContext();
        var options = new DbContextOptionsBuilder<InventoryDbContext>()
            .UseInMemoryDatabase(databaseName: "MultiTenantFilterTests_AutoAssign")
            .Options;

        var tenantId = Guid.NewGuid();
        tenantContext.SetTenant(tenantId);

        using (var db = new InventoryDbContext(options, tenantContext))
        {
            // Act: Add product without explicitly setting TenantId (leave as Guid.Empty)
            var product = new Product(Guid.NewGuid(), "Auto Assigned Product", "AUTO_1", 50m, 5);
            db.Products.Add(product);
            await db.SaveChangesAsync();

            // Assert
            Assert.Equal(tenantId, product.TenantId);
        }
    }
}
