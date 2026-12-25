using BuildingBlocks.Domain.Common;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;

namespace AydoganERP.Tests;

public class WarehouseDomainTests
{
    [Fact]
    public void Create_NormalizesCode_AndSetsDefaults()
    {
        var warehouse = Warehouse.Create(
            Guid.NewGuid(),
            "  ist-01 ",
            new WarehouseData("İstanbul Depo", WarehouseType.Store, City: "İstanbul", UseLocations: true, AllowNegativeStock: false));

        Assert.Equal("IST-01", warehouse.Code);
        Assert.Equal("İstanbul Depo", warehouse.Name);
        Assert.Equal(WarehouseType.Store, warehouse.Type);
        Assert.Equal("İstanbul", warehouse.City);
        Assert.True(warehouse.UseLocations);
        Assert.False(warehouse.AllowNegativeStock);
        Assert.True(warehouse.IsActive);
        Assert.False(warehouse.IsDefault);
    }

    [Fact]
    public void CreateDefault_UsesCanonicalCodeAndName()
    {
        var warehouse = Warehouse.CreateDefault(Guid.NewGuid());

        Assert.Equal(Warehouse.DefaultCode, warehouse.Code);
        Assert.Equal(Warehouse.DefaultName, warehouse.Name);
        Assert.True(warehouse.IsDefault);
        Assert.True(warehouse.IsActive);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("depo 1")]
    [InlineData("DEPO@01")]
    [InlineData("ABCDEFGHIJKLMNOPQRSTU")]
    public void Create_RejectsInvalidCode(string invalidCode)
    {
        Assert.Throws<DomainException>(() =>
            Warehouse.Create(Guid.NewGuid(), invalidCode, new WarehouseData("Test Depo")));
    }

    [Fact]
    public void DefaultAndActiveRules_AreEnforced()
    {
        var warehouse = Warehouse.CreateDefault(Guid.NewGuid());

        Assert.Throws<DomainException>(() => warehouse.Deactivate());

        warehouse.SetDefault(false);
        warehouse.Deactivate();
        Assert.False(warehouse.IsActive);

        Assert.Throws<DomainException>(() => warehouse.SetDefault(true));

        warehouse.Activate();
        warehouse.SetDefault(true);
        Assert.True(warehouse.IsActive);
        Assert.True(warehouse.IsDefault);
    }

    [Fact]
    public void WarehouseStock_TracksBalancesThresholdsAndInTransit()
    {
        var stock = new WarehouseStock(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), onHandQuantity: 10m, averageUnitCost: 5m);

        Assert.Equal(10m, stock.AvailableQuantity);
        Assert.True(stock.HasActiveBalance);

        stock.AdjustOnHand(-4m);
        Assert.Equal(6m, stock.OnHandQuantity);

        stock.AdjustInTransitIn(12m);
        Assert.Equal(12m, stock.InTransitInQuantity);
        Assert.Throws<DomainException>(() => stock.AdjustInTransitIn(-13m));
        stock.AdjustInTransitIn(-12m);
        Assert.Equal(0m, stock.InTransitInQuantity);

        stock.SetThresholds(minLevel: 8m, maxLevel: 20m);
        Assert.True(stock.IsBelowMinimum);

        stock.AdjustOnHand(2m);
        Assert.False(stock.IsBelowMinimum);

        Assert.Throws<DomainException>(() => stock.SetThresholds(-1m, 10m));
        Assert.Throws<DomainException>(() => stock.SetThresholds(0m, -5m));
        Assert.Throws<DomainException>(() => stock.SetThresholds(15m, 10m));

        stock.AdjustOnHand(-8m);
        Assert.False(stock.HasActiveBalance);
    }
}
