using BuildingBlocks.Domain.Common;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;

namespace AydoganERP.Tests;

public class StockVoucherDomainTests
{
    [Fact]
    public void OneStepTransfer_DraftToPostedToCancelled_SetsReceivedQuantity()
    {
        var sourceId = Guid.NewGuid();
        var targetId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        var voucher = StockVoucher.Create(
            Guid.NewGuid(), "trf-2026-000001", StockVoucherType.Transfer,
            sourceId, targetId, autoReceive: true, DateTime.UtcNow);
        voucher.ReplaceLines([new StockVoucherLineData(productId, 5m, "C62", 10m)]);

        Assert.Equal("TRF-2026-000001", voucher.VoucherNumber);
        Assert.Equal(StockVoucherStatus.Draft, voucher.Status);
        Assert.Throws<DomainException>(() => voucher.MarkDispatched(DateTime.UtcNow));

        voucher.MarkPosted(DateTime.UtcNow);
        Assert.Equal(StockVoucherStatus.Posted, voucher.Status);
        Assert.Equal(5m, Assert.Single(voucher.Lines).ReceivedQuantity);
        Assert.Throws<DomainException>(() => voucher.EnsureCanDelete());
        Assert.Throws<DomainException>(() => voucher.ReplaceLines([new StockVoucherLineData(productId, 2m)]));

        voucher.MarkCancelled(DateTime.UtcNow, "Hatalı fiş");
        Assert.Equal(StockVoucherStatus.Cancelled, voucher.Status);
        Assert.Equal("Hatalı fiş", voucher.CancellationReason);
        Assert.Throws<DomainException>(() => voucher.MarkCancelled(DateTime.UtcNow));
    }

    [Fact]
    public void TwoStepTransfer_RequiresDispatchBeforeReceive_AndSupportsInTransitCancel()
    {
        var sourceId = Guid.NewGuid();
        var targetId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        var voucher = StockVoucher.Create(
            Guid.NewGuid(), "TRF-2026-000002", StockVoucherType.Transfer,
            sourceId, targetId, autoReceive: false, DateTime.UtcNow);
        voucher.ReplaceLines([new StockVoucherLineData(productId, 8m)]);

        Assert.Throws<DomainException>(() => voucher.MarkPosted(DateTime.UtcNow));

        voucher.MarkDispatched(DateTime.UtcNow);
        Assert.Equal(StockVoucherStatus.InTransit, voucher.Status);
        Assert.NotNull(voucher.DispatchedAt);
        Assert.Null(Assert.Single(voucher.Lines).ReceivedQuantity);

        voucher.MarkPosted(DateTime.UtcNow);
        Assert.Equal(StockVoucherStatus.Posted, voucher.Status);
        Assert.NotNull(voucher.PostedAt);
        Assert.Equal(8m, Assert.Single(voucher.Lines).ReceivedQuantity);

        var cancelledInTransit = StockVoucher.Create(
            Guid.NewGuid(), "TRF-2026-000003", StockVoucherType.Transfer,
            sourceId, targetId, autoReceive: false, DateTime.UtcNow);
        cancelledInTransit.ReplaceLines([new StockVoucherLineData(productId, 3m)]);
        cancelledInTransit.MarkDispatched(DateTime.UtcNow);
        cancelledInTransit.MarkCancelled(DateTime.UtcNow, "Araç arızası");

        Assert.Equal(StockVoucherStatus.Cancelled, cancelledInTransit.Status);
    }

    [Fact]
    public void VoucherValidation_RejectsInvalidWarehousesDuplicatesAndQuantities()
    {
        var warehouseId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        // Same warehouse transfer is rejected.
        Assert.Throws<DomainException>(() => StockVoucher.Create(
            Guid.NewGuid(), "TRF-1", StockVoucherType.Transfer, warehouseId, warehouseId, true, DateTime.UtcNow));

        // Transfer requires target warehouse.
        Assert.Throws<DomainException>(() => StockVoucher.Create(
            Guid.NewGuid(), "TRF-2", StockVoucherType.Transfer, warehouseId, null, true, DateTime.UtcNow));

        // Non-transfer rejects target warehouse.
        Assert.Throws<DomainException>(() => StockVoucher.Create(
            Guid.NewGuid(), "GMY-1", StockVoucherType.Receipt, warehouseId, Guid.NewGuid(), true, DateTime.UtcNow));

        var receipt = StockVoucher.Create(
            Guid.NewGuid(), "GMY-2", StockVoucherType.Receipt, warehouseId, null, true, DateTime.UtcNow);

        // Duplicate product in same voucher is rejected.
        Assert.Throws<DomainException>(() => receipt.ReplaceLines([
            new StockVoucherLineData(productId, 2m),
            new StockVoucherLineData(productId, 3m)
        ]));

        // Non-adjustment requires positive quantity.
        Assert.Throws<DomainException>(() => receipt.ReplaceLines([new StockVoucherLineData(productId, -1m)]));

        // Adjustment allows negative but rejects zero.
        var adjustment = StockVoucher.Create(
            Guid.NewGuid(), "DUZ-1", StockVoucherType.Adjustment, warehouseId, null, true, DateTime.UtcNow);
        adjustment.ReplaceLines([new StockVoucherLineData(productId, -4m)]);
        Assert.Equal(-4m, Assert.Single(adjustment.Lines).Quantity);
        Assert.Throws<DomainException>(() => adjustment.ReplaceLines([new StockVoucherLineData(productId, 0m)]));
    }

    [Fact]
    public void VoucherPrefixes_AndOpeningIssueWorkflows_Work()
    {
        Assert.Equal("GMY", StockVoucherPrefixes.For(StockVoucherType.Receipt));
        Assert.Equal("CMY", StockVoucherPrefixes.For(StockVoucherType.Issue));
        Assert.Equal("TRF", StockVoucherPrefixes.For(StockVoucherType.Transfer));
        Assert.Equal("DUZ", StockVoucherPrefixes.For(StockVoucherType.Adjustment));
        Assert.Equal("ACL", StockVoucherPrefixes.For(StockVoucherType.Opening));

        var opening = StockVoucher.Create(
            Guid.NewGuid(), "ACL-2026-000001", StockVoucherType.Opening, Guid.NewGuid(), null, true, DateTime.UtcNow);
        opening.ReplaceLines([new StockVoucherLineData(Guid.NewGuid(), 10m)]);
        opening.EnsureCanDelete();
        opening.MarkPosted(DateTime.UtcNow);
        Assert.Equal(StockVoucherStatus.Posted, opening.Status);

        var issue = StockVoucher.Create(
            Guid.NewGuid(), "CMY-2026-000001", StockVoucherType.Issue, Guid.NewGuid(), null, true, DateTime.UtcNow);
        issue.ReplaceLines([new StockVoucherLineData(Guid.NewGuid(), 2m)]);
        issue.MarkPosted(DateTime.UtcNow);
        Assert.Equal(StockVoucherStatus.Posted, issue.Status);
    }
}
