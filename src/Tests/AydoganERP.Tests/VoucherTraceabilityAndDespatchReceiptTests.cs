using BuildingBlocks.Domain.Common;
using EInvoice.Domain;
using Inventory.Domain.Entities;
using EInvoice.Domain.Enums;
using Inventory.Domain.Enums;

namespace AydoganERP.Tests;

public class VoucherTraceabilityAndDespatchReceiptTests
{
    [Fact]
    public void StockVoucherLine_PreservesLocationLotExpiryAndNormalizedSerials()
    {
        var sourceId = Guid.NewGuid();
        var locationId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var expiry = new DateOnly(2027, 8, 15);

        var voucher = StockVoucher.Create(
            Guid.NewGuid(), "GMY-2026-000100", StockVoucherType.Receipt,
            sourceId, null, true, DateTime.UtcNow);
        voucher.ReplaceLines([
            new StockVoucherLineData(
                productId, 2m, "C62", 50m, "Mal kabul",
                LocationId: locationId, LotNumber: " lot-99 ", ExpiryDate: expiry,
                SerialNumbers: [" sn-001 ", "sn-002"])
        ]);

        var line = Assert.Single(voucher.Lines);
        Assert.Equal(locationId, line.LocationId);
        Assert.Equal("LOT-99", line.LotNumber);
        Assert.Equal(expiry, line.ExpiryDate);
        Assert.Equal(["SN-001", "SN-002"], line.SerialNumbers);

        Assert.Throws<DomainException>(() => voucher.ReplaceLines([
            new StockVoucherLineData(productId, 2m, SerialNumbers: ["SN-1", "sn-1"])
        ]));
    }

    [Fact]
    public void IncomingDespatch_LinksStockReceipt_AndRejectsCancelled()
    {
        var awaiting = IncomingDespatch.Receive(
            "mysoft", Guid.NewGuid(), "IRS2026000000001", new DateOnly(2026, 12, 25),
            DateTime.UtcNow, "1234567890", "Tedarikçi A.Ş.", IncomingDespatchStatus.AwaitingReceipt, null, DateTime.UtcNow);

        var voucherId = Guid.NewGuid();
        awaiting.LinkStockReceipt(voucherId);
        Assert.Equal(voucherId, awaiting.StockVoucherId);

        Assert.Throws<DomainException>(() => awaiting.LinkStockReceipt(Guid.Empty));

        var cancelled = IncomingDespatch.Receive(
            "mysoft", Guid.NewGuid(), "IRS2026000000002", new DateOnly(2026, 12, 25),
            DateTime.UtcNow, "1234567890", "Tedarikçi A.Ş.", IncomingDespatchStatus.Cancelled, null, DateTime.UtcNow);
        Assert.Throws<DomainException>(() => cancelled.LinkStockReceipt(Guid.NewGuid()));
    }
}
