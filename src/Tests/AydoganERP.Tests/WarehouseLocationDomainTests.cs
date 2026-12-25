using BuildingBlocks.Domain.Common;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;

namespace AydoganERP.Tests;

public class WarehouseLocationDomainTests
{
    [Fact]
    public void Create_NormalizesCodeAndBarcode_AndSupportsHierarchy()
    {
        var warehouseId = Guid.NewGuid();
        var zone = WarehouseLocation.Create(
            Guid.NewGuid(), warehouseId, " a-01 ", "A Bölgesi", LocationType.Standard, barcode: "loc-a01");
        var bin = WarehouseLocation.Create(
            Guid.NewGuid(), warehouseId, "a-01/r1/g2", "Raf 1 Göz 2", LocationType.Receiving, zone.Id, "loc-a01-r1-g2");

        Assert.Equal("A-01", zone.Code);
        Assert.Equal("LOC-A01", zone.Barcode);
        Assert.True(zone.IsActive);
        Assert.True(zone.IsPickable);
        Assert.Equal(zone.Id, bin.ParentLocationId);
        Assert.Equal("A-01/R1/G2", bin.Code);
    }

    [Fact]
    public void SelfParent_InvalidCode_AndActiveToggle_AreEnforced()
    {
        var id = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();

        Assert.Throws<DomainException>(() =>
            WarehouseLocation.Create(id, warehouseId, "A-01", "A Bölgesi", parentLocationId: id));
        Assert.Throws<DomainException>(() =>
            WarehouseLocation.Create(Guid.NewGuid(), warehouseId, "A 01", "Boşluklu"));
        Assert.Throws<DomainException>(() =>
            WarehouseLocation.Create(Guid.NewGuid(), warehouseId, "A@01", "Geçersiz"));

        var location = WarehouseLocation.Create(id, warehouseId, "A-01", "A Bölgesi");
        Assert.Throws<DomainException>(() =>
            location.Update("A Bölgesi", LocationType.Standard, id, null, true));

        location.Deactivate();
        Assert.False(location.IsActive);
        location.Activate();
        Assert.True(location.IsActive);
    }
}
