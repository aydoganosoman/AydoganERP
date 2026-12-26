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

    public Guid? BranchId { get; private set; }

    public bool IsAllBranchesScope { get; private set; } = true;

    public void SetCompany(Guid companyId)
    {
        CompanyId = companyId;
    }

    public void SetTenant(Guid tenantId)
    {
        TenantId = tenantId;
        CompanyId = tenantId;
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

    [Fact]
    public async Task EFCore_QueryFilter_Isolates_Strict_Optional_And_CrossBranch_Entities()
    {
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var branchA = Guid.NewGuid();
        var branchB = Guid.NewGuid();
        var branchC = Guid.NewGuid();

        var invOptions = new DbContextOptionsBuilder<InventoryDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var csOptions = new DbContextOptionsBuilder<CompanySettings.Infrastructure.Data.CompanySettingsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var ctx = new FakeTenantContext();
        ctx.SetTenant(tenantId);
        ctx.SetCompany(companyId);
        ctx.SetAllBranchesScope();

        var whA = Inventory.Domain.Entities.Warehouse.Create(Guid.NewGuid(), "WHA", new Inventory.Domain.Entities.WarehouseData("Depo A"), isDefault: true);
        whA.BranchId = branchA;
        var whB = Inventory.Domain.Entities.Warehouse.Create(Guid.NewGuid(), "WHB", new Inventory.Domain.Entities.WarehouseData("Depo B"), isDefault: true);
        whB.BranchId = branchB;
        var transfer = Inventory.Domain.Entities.StockVoucher.Create(
            Guid.NewGuid(), "TRF-2026-000001", Inventory.Domain.Enums.StockVoucherType.Transfer,
            whA.Id, whB.Id, autoReceive: false, DateTime.UtcNow);
        transfer.BranchId = branchA;
        transfer.TargetBranchId = branchB;

        await using (var seed = new InventoryDbContext(invOptions, ctx))
        {
            seed.Warehouses.AddRange(whA, whB);
            seed.StockVouchers.Add(transfer);
            await seed.SaveChangesAsync();
        }

        await using (var seedCs = new CompanySettings.Infrastructure.Data.CompanySettingsDbContext(csOptions, ctx))
        {
            var sharedSeries = new CompanySettings.Domain.Entities.DocumentSeries(Guid.NewGuid(), CompanySettings.Contracts.Enums.DocumentType.EInvoice, "SHR");
            var branchASeries = new CompanySettings.Domain.Entities.DocumentSeries(Guid.NewGuid(), CompanySettings.Contracts.Enums.DocumentType.EInvoice, "BRA") { BranchId = branchA };
            var branchBSeries = new CompanySettings.Domain.Entities.DocumentSeries(Guid.NewGuid(), CompanySettings.Contracts.Enums.DocumentType.EInvoice, "BRB") { BranchId = branchB };
            seedCs.DocumentSeries.AddRange(sharedSeries, branchASeries, branchBSeries);
            await seedCs.SaveChangesAsync();
        }

        // Branch A sees only whA, transfer (source), shared + BRA series.
        ctx.SetBranch(branchA);
        await using (var dbA = new InventoryDbContext(invOptions, ctx))
        {
            Assert.Equal([whA.Id], (await dbA.Warehouses.ToListAsync()).Select(w => w.Id));
            Assert.Single(await dbA.StockVouchers.ToListAsync());
        }
        await using (var csA = new CompanySettings.Infrastructure.Data.CompanySettingsDbContext(csOptions, ctx))
        {
            var prefixes = (await csA.DocumentSeries.ToListAsync()).Select(s => s.Prefix).OrderBy(x => x).ToArray();
            Assert.Equal(["BRA", "SHR"], prefixes);
        }

        // Branch B sees only whB, AND transfer (target!).
        ctx.SetBranch(branchB);
        await using (var dbB = new InventoryDbContext(invOptions, ctx))
        {
            Assert.Equal([whB.Id], (await dbB.Warehouses.ToListAsync()).Select(w => w.Id));
            Assert.Single(await dbB.StockVouchers.ToListAsync());
        }

        // Branch C sees no warehouse and no transfer between A and B.
        ctx.SetBranch(branchC);
        await using (var dbC = new InventoryDbContext(invOptions, ctx))
        {
            Assert.Empty(await dbC.Warehouses.ToListAsync());
            Assert.Empty(await dbC.StockVouchers.ToListAsync());
        }

        // All-branches scope sees both warehouses and all 3 series.
        ctx.SetAllBranchesScope();
        await using (var dbAll = new InventoryDbContext(invOptions, ctx))
        {
            Assert.Equal(2, (await dbAll.Warehouses.ToListAsync()).Count);
        }
        await using (var csAll = new CompanySettings.Infrastructure.Data.CompanySettingsDbContext(csOptions, ctx))
        {
            Assert.Equal(3, (await csAll.DocumentSeries.ToListAsync()).Count);
        }
    }
}
