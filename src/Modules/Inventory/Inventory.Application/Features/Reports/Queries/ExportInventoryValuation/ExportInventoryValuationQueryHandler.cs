using BuildingBlocks.Application.Common.Export;
using BuildingBlocks.Application.Messaging;
using Inventory.Application.Features.Reports.Dtos;
using Inventory.Application.Features.Reports.Queries.GetInventoryValuationReport;

namespace Inventory.Application.Features.Reports.Queries.ExportInventoryValuation;

public class ExportInventoryValuationQueryHandler(ISender sender)
    : IQueryHandler<ExportInventoryValuationQuery, FileExportResult>
{
    private static readonly IReadOnlyList<CsvColumn<InventoryValuationItemDto>> Columns =
    [
        new("Depo Kodu", r => r.WarehouseCode),
        new("Depo Adı", r => r.WarehouseName),
        new("Stok Kodu", r => r.ProductSku),
        new("Ürün Adı", r => r.ProductName),
        new("Birim", r => r.UnitCode),
        new("Eldeki Miktar", r => r.OnHandQuantity.ToString("0.####", System.Globalization.CultureInfo.GetCultureInfo("tr-TR")), false),
        new("Rezerve Miktar", r => r.ReservedQuantity.ToString("0.####", System.Globalization.CultureInfo.GetCultureInfo("tr-TR")), false),
        new("Kullanılabilir Miktar", r => r.AvailableQuantity.ToString("0.####", System.Globalization.CultureInfo.GetCultureInfo("tr-TR")), false),
        new("Yoldaki Miktar", r => r.InTransitInQuantity.ToString("0.####", System.Globalization.CultureInfo.GetCultureInfo("tr-TR")), false),
        new("Ortalama Birim Maliyet", r => CsvExport.Amount(r.AverageUnitCost), false),
        new("Toplam Değer (TRY)", r => CsvExport.Amount(r.TotalValue), false)
    ];

    public async Task<FileExportResult> Handle(ExportInventoryValuationQuery request, CancellationToken cancellationToken)
    {
        var report = await sender.Send(
            new GetInventoryValuationReportQuery(request.WarehouseId, request.CategoryId, request.NonZeroOnly),
            cancellationToken);

        var bytes = CsvExport.Write(report.Items, Columns);
        return new FileExportResult(bytes, CsvExport.ContentType, $"stok-degerleme-{DateTime.UtcNow:yyyyMMdd}.csv");
    }
}
