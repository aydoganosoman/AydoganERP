using BuildingBlocks.Domain.Common;
using Inventory.Application.Common.Helpers;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;

namespace AydoganERP.Tests;

public class StockLotAndFefoTests
{
    [Fact]
    public void StockLot_ValidatesDatesBalancesAndExpiry()
    {
        var today = new DateOnly(2026, 12, 25);
        var productId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();

        Assert.Throws<DomainException>(() => StockLot.Create(
            Guid.NewGuid(), productId, warehouseId, "LOT-1",
            manufactureDate: new DateOnly(2026, 12, 30), expiryDate: new DateOnly(2026, 12, 1)));

        var lot = StockLot.Create(
            Guid.NewGuid(), productId, warehouseId, " lot-001 ",
            onHandQuantity: 10m, expiryDate: new DateOnly(2026, 12, 20));
        Assert.Equal("LOT-001", lot.LotNumber);
        Assert.True(lot.IsExpired(today));

        lot.AdjustReserved(3m);
        Assert.Equal(7m, lot.AvailableQuantity);
        Assert.Throws<DomainException>(() => lot.AdjustReserved(-4m));
        Assert.Throws<DomainException>(() => lot.AdjustOnHand(-11m));

        lot.UpdateDetails(new DateOnly(2026, 1, 1), new DateOnly(2027, 6, 1), null, true, "İncelemede");
        Assert.False(lot.IsExpired(today));
        Assert.True(lot.IsQuarantined);
    }

    [Fact]
    public void LotAllocationService_SupportsFefoAndFifo_SkippingExpiredAndQuarantined()
    {
        var today = new DateOnly(2026, 12, 25);
        var productId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();

        var expired = StockLot.Create(Guid.NewGuid(), productId, warehouseId, "EXP", 10m, expiryDate: today.AddDays(-1));
        var quarantined = StockLot.Create(Guid.NewGuid(), productId, warehouseId, "QUA", 10m, expiryDate: today.AddDays(5), isQuarantined: true);
        var laterExpiry = StockLot.Create(Guid.NewGuid(), productId, warehouseId, "LATE", 6m, expiryDate: today.AddDays(60));
        Thread.Sleep(5);
        var soonerExpiry = StockLot.Create(Guid.NewGuid(), productId, warehouseId, "SOON", 5m, expiryDate: today.AddDays(15));
        Thread.Sleep(5);
        var noExpiry = StockLot.Create(Guid.NewGuid(), productId, warehouseId, "NOEXP", 4m, expiryDate: null);

        var lots = new[] { expired, quarantined, laterExpiry, soonerExpiry, noExpiry };

        // FEFO picks SOON (5) then LATE (6) -> total 11, leaves NOEXP last.
        var fefo = LotAllocationService.Suggest(lots, 8m, LotAllocationStrategy.Fefo, today);
        Assert.Equal(8m, fefo.AllocatedQuantity);
        Assert.Equal(0m, fefo.ShortfallQuantity);
        Assert.Equal(["SOON", "LATE"], fefo.Picks.Select(p => p.LotNumber).ToArray());
        Assert.Equal([5m, 3m], fefo.Picks.Select(p => p.AllocatedQuantity).ToArray());

        // FIFO picks in creation order: LATE (6) then SOON (5).
        var fifo = LotAllocationService.Suggest(lots, 8m, LotAllocationStrategy.Fifo, today);
        Assert.Equal(["LATE", "SOON"], fifo.Picks.Select(p => p.LotNumber).ToArray());
        Assert.Equal([6m, 2m], fifo.Picks.Select(p => p.AllocatedQuantity).ToArray());

        // Shortfall when requested exceeds available eligible stock (5 + 6 + 4 = 15).
        var partial = LotAllocationService.Suggest(lots, 20m, LotAllocationStrategy.Fefo, today);
        Assert.Equal(15m, partial.AllocatedQuantity);
        Assert.Equal(5m, partial.ShortfallQuantity);
        Assert.Equal(["SOON", "LATE", "NOEXP"], partial.Picks.Select(p => p.LotNumber).ToArray());
    }
}
