using System.Text;
using BuildingBlocks.Application.Common.Export;
using BuildingBlocks.Domain.Common;
using Inventory.Domain.Entities;

namespace AydoganERP.Tests;

public class InventoryValuationAndCostingTests
{
    [Fact]
    public void WeightedAverageCost_ComputesAccurately_ForPositiveZeroAndNegativeOpeningBalances()
    {
        var stock = new WarehouseStock(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), onHandQuantity: 10m, averageUnitCost: 100m);

        // 10 * 100 + 10 * 140 = 2400 / 20 = 120
        stock.ApplyWeightedAverageCost(10m, 140m);
        stock.AdjustOnHand(10m);
        Assert.Equal(120m, stock.AverageUnitCost);

        // 20 * 120 + 5 * 170 = 3250 / 25 = 130
        stock.ApplyWeightedAverageCost(5m, 170m);
        stock.AdjustOnHand(5m);
        Assert.Equal(130m, stock.AverageUnitCost);

        // From zero balance, new incoming cost becomes the average cost directly.
        var empty = new WarehouseStock(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), onHandQuantity: 0m, averageUnitCost: 50m);
        empty.ApplyWeightedAverageCost(4m, 80.123456m);
        Assert.Equal(80.123456m, empty.AverageUnitCost);

        // From negative balance, new incoming cost replaces average cost cleanly.
        var negative = new WarehouseStock(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), onHandQuantity: -3m, averageUnitCost: 50m);
        negative.ApplyWeightedAverageCost(5m, 95m);
        Assert.Equal(95m, negative.AverageUnitCost);

        Assert.Throws<DomainException>(() => stock.ApplyWeightedAverageCost(0m, 10m));
        Assert.Throws<DomainException>(() => stock.ApplyWeightedAverageCost(1m, -1m));
    }

    [Fact]
    public void InventoryCsvExport_FormatsTurkishHeadersAndAmountsWithBom()
    {
        var rows = new[]
        {
            new { Warehouse = "MERKEZ", Sku = "URUN-1", Qty = 12.5m, Value = 1500.25m }
        };
        var columns = new List<CsvColumn<dynamic>>
        {
            new("Depo", r => (string)r.Warehouse),
            new("Stok Kodu", r => (string)r.Sku),
            new("Toplam Değer (TRY)", r => CsvExport.Amount((decimal)r.Value), false)
        };

        var bytes = CsvExport.Write(rows.Cast<dynamic>().ToList(), columns);
        Assert.Equal([0xEF, 0xBB, 0xBF], bytes[..3]);
        var text = Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        Assert.Contains("Depo;Stok Kodu;Toplam Değer (TRY)", text);
        Assert.Contains("MERKEZ;URUN-1;1500,25", text);
    }
}
