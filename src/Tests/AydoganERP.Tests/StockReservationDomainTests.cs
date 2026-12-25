using BuildingBlocks.Domain.Common;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;

namespace AydoganERP.Tests;

public class StockReservationDomainTests
{
    [Fact]
    public void Create_RejectsZeroOrNegativeQuantity_AndEmptyIds()
    {
        Assert.Throws<DomainException>(() =>
            StockReservation.Create(Guid.NewGuid(), Guid.Empty, Guid.NewGuid(), 1m));
        Assert.Throws<DomainException>(() =>
            StockReservation.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.Empty, 1m));
        Assert.Throws<DomainException>(() =>
            StockReservation.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 0m));
        Assert.Throws<DomainException>(() =>
            StockReservation.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), -5m));
    }

    [Fact]
    public void Transitions_OnlyAllowFromActiveState()
    {
        var r1 = StockReservation.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 4m, "Order", Guid.NewGuid(), "SIP-1");
        Assert.Equal(StockReservationStatus.Active, r1.Status);
        r1.Consume(DateTime.UtcNow);
        Assert.Equal(StockReservationStatus.Consumed, r1.Status);
        Assert.NotNull(r1.ResolvedAt);
        Assert.Throws<DomainException>(() => r1.Release(DateTime.UtcNow));
        Assert.Throws<DomainException>(() => r1.Expire(DateTime.UtcNow));

        var r2 = StockReservation.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 2m);
        r2.Release(DateTime.UtcNow, "İptal edildi");
        Assert.Equal(StockReservationStatus.Released, r2.Status);
        Assert.Equal("İptal edildi", r2.Notes);
        Assert.Throws<DomainException>(() => r2.Consume(DateTime.UtcNow));

        var r3 = StockReservation.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1m, expiresAt: DateTime.UtcNow.AddMinutes(-1));
        r3.Expire(DateTime.UtcNow);
        Assert.Equal(StockReservationStatus.Expired, r3.Status);
        Assert.Throws<DomainException>(() => r3.Release(DateTime.UtcNow));
    }

    [Fact]
    public void WarehouseStock_ReservedAdjustment_UpdatesAvailableQuantity()
    {
        var stock = new WarehouseStock(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), onHandQuantity: 20m);
        stock.AdjustReserved(7m);
        Assert.Equal(7m, stock.ReservedQuantity);
        Assert.Equal(13m, stock.AvailableQuantity);

        Assert.Throws<DomainException>(() => stock.AdjustReserved(-8m));
        stock.AdjustReserved(-7m);
        Assert.Equal(0m, stock.ReservedQuantity);
        Assert.Equal(20m, stock.AvailableQuantity);
    }
}
