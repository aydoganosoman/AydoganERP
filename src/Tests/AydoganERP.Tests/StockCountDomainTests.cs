using BuildingBlocks.Domain.Common;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;

namespace AydoganERP.Tests;

public class StockCountDomainTests
{
    [Fact]
    public void SnapshotAndRecordLines_TransitionsDraftToCounting_AndComputesVariance()
    {
        var warehouseId = Guid.NewGuid();
        var product1 = Guid.NewGuid();
        var product2 = Guid.NewGuid();
        var unexpected = Guid.NewGuid();

        var count = StockCount.Create(Guid.NewGuid(), "sym-2026-000001", warehouseId, DateTime.UtcNow, "Yıl sonu sayım");
        Assert.Equal("SYM-2026-000001", count.CountNumber);
        Assert.Equal(StockCountStatus.Draft, count.Status);

        count.AddSnapshotLine(product1, 10m, 25m);
        count.AddSnapshotLine(product2, 5m, 100m);
        Assert.Throws<DomainException>(() => count.AddSnapshotLine(product1, 1m, 1m));

        // Not ready until every line has a counted quantity.
        Assert.Throws<DomainException>(() => count.EnsureReadyToPost());

        count.RecordLineCount(product1, 8m, 10m, 25m, "2 eksik", DateTime.UtcNow);
        Assert.Equal(StockCountStatus.Counting, count.Status);
        Assert.NotNull(count.StartedAt);
        Assert.Throws<DomainException>(() => count.RecordLineCount(product2, -1m, 5m, 100m, null, DateTime.UtcNow));

        count.RecordLineCount(product2, 5m, 5m, 100m, null, DateTime.UtcNow);
        // Unexpected item found during count is added dynamically.
        count.RecordLineCount(unexpected, 3m, 0m, 15m, "Raf arkasında bulundu", DateTime.UtcNow);

        Assert.Equal(3, count.Lines.Count);
        Assert.Equal(-2m, count.Lines.Single(l => l.ProductId == product1).VarianceQuantity);
        Assert.Equal(0m, count.Lines.Single(l => l.ProductId == product2).VarianceQuantity);
        Assert.Equal(3m, count.Lines.Single(l => l.ProductId == unexpected).VarianceQuantity);

        var voucherId = Guid.NewGuid();
        count.MarkPosted(DateTime.UtcNow, voucherId);
        Assert.Equal(StockCountStatus.Posted, count.Status);
        Assert.Equal(voucherId, count.AdjustmentVoucherId);
        Assert.Throws<DomainException>(() => count.MarkCancelled(DateTime.UtcNow));
        Assert.Throws<DomainException>(() => count.RecordLineCount(product1, 9m, 10m, 25m, null, DateTime.UtcNow));
    }

    [Fact]
    public void DraftOrCounting_CanBeCancelled_ButEmptyCountCannotPost()
    {
        var count = StockCount.Create(Guid.NewGuid(), "SYM-2026-000002", Guid.NewGuid(), DateTime.UtcNow);
        Assert.Throws<DomainException>(() => count.EnsureReadyToPost());

        count.MarkCancelled(DateTime.UtcNow, "Ertelendi");
        Assert.Equal(StockCountStatus.Cancelled, count.Status);
        Assert.Equal("Ertelendi", count.CancellationReason);
        Assert.Throws<DomainException>(() => count.MarkCancelled(DateTime.UtcNow));
    }
}
