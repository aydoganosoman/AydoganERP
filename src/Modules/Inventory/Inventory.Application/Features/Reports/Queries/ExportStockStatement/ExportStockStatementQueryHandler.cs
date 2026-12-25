using System.Globalization;
using BuildingBlocks.Application.Common.Export;
using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Reports.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.Reports.Queries.ExportStockStatement;

public class ExportStockStatementQueryHandler(IInventoryDbContext db)
    : IQueryHandler<ExportStockStatementQuery, FileExportResult>
{
    private sealed record Row(
        DateTime MovedAt,
        string WarehouseCode,
        string ProductSku,
        string ProductName,
        StockMovementType MovementType,
        decimal Quantity,
        decimal? BalanceAfter,
        decimal? UnitCost,
        string? ReferenceDocument,
        string? ReasonCode,
        string? Notes);

    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    private static readonly IReadOnlyList<CsvColumn<Row>> Columns =
    [
        new("Tarih", r => r.MovedAt.AddHours(3).ToString("dd.MM.yyyy HH:mm", Tr)),
        new("Depo", r => r.WarehouseCode),
        new("Stok Kodu", r => r.ProductSku),
        new("Ürün Adı", r => r.ProductName),
        new("Hareket Türü", r => r.MovementType.ToString()),
        new("Miktar", r => r.Quantity.ToString("0.####", Tr), false),
        new("Kalan Bakiye", r => r.BalanceAfter?.ToString("0.####", Tr) ?? "", false),
        new("Birim Maliyet", r => r.UnitCost.HasValue ? CsvExport.Amount(r.UnitCost.Value) : "", false),
        new("Belge No", r => r.ReferenceDocument ?? ""),
        new("Neden Kodu", r => r.ReasonCode ?? ""),
        new("Not", r => r.Notes ?? "")
    ];

    public async Task<FileExportResult> Handle(ExportStockStatementQuery request, CancellationToken cancellationToken)
    {
        var query =
            from m in db.StockMovements.AsNoTracking()
            join w in db.Warehouses.AsNoTracking() on m.WarehouseId equals w.Id
            join p in db.Products.AsNoTracking() on m.ProductId equals p.Id
            select new { m, w, p };

        if (request.WarehouseId.HasValue)
            query = query.Where(x => x.m.WarehouseId == request.WarehouseId.Value);

        if (request.ProductId.HasValue)
            query = query.Where(x => x.m.ProductId == request.ProductId.Value);

        if (request.From.HasValue)
            query = query.Where(x => x.m.MovedAt >= DateTime.SpecifyKind(request.From.Value, DateTimeKind.Utc));

        if (request.To.HasValue)
            query = query.Where(x => x.m.MovedAt <= DateTime.SpecifyKind(request.To.Value, DateTimeKind.Utc));

        var rows = await query
            .OrderByDescending(x => x.m.MovedAt)
            .Take(10000)
            .Select(x => new Row(
                x.m.MovedAt, x.w.Code, x.p.Sku, x.p.Name, x.m.MovementType, x.m.Quantity,
                x.m.BalanceAfter, x.m.UnitCost, x.m.ReferenceDocument, x.m.ReasonCode, x.m.Notes))
            .ToListAsync(cancellationToken);

        var bytes = CsvExport.Write(rows, Columns);
        return new FileExportResult(bytes, CsvExport.ContentType, $"stok-ekstresi-{DateTime.UtcNow:yyyyMMdd}.csv");
    }
}
