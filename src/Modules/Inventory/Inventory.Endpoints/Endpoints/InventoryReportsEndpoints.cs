using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Inventory.Application.Features.Reports.Queries.ExportInventoryValuation;
using Inventory.Application.Features.Reports.Queries.ExportStockStatement;
using Inventory.Application.Features.Reports.Queries.GetIdleStockReport;
using Inventory.Application.Features.Reports.Queries.GetInventoryValuationReport;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Inventory.Endpoints.Endpoints;

public class InventoryReportsEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var reports = app.MapGroup("/api/inventory/reports")
            .RequireFeature(FeatureKeys.Inventory)
            .WithTags("Inventory - Reports");

        reports.MapGet("/valuation", async (
            Guid? warehouseId, Guid? categoryId, bool? nonZeroOnly, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(
                new GetInventoryValuationReportQuery(warehouseId, categoryId, nonZeroOnly ?? true), ct)))
            .RequireAnyPermission("inventory.reports.read", "inventory.warehouses.read", "product.read")
            .WithSummary("Stok değerleme raporunu getir")
            .WithDescription("Depo ve kategori bazında mevcut stokların birim maliyet ve toplam envanter değerini hesaplar. Varsayılan olarak sıfır olmayan stokları (`nonZeroOnly=true`) getirir.");

        reports.MapGet("/valuation/export", async (
            Guid? warehouseId, Guid? categoryId, bool? nonZeroOnly, ISender sender, CancellationToken ct) =>
        {
            var file = await sender.Send(
                new ExportInventoryValuationQuery(warehouseId, categoryId, nonZeroOnly ?? true), ct);
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequireAnyPermission("inventory.reports.read", "inventory.warehouses.read", "product.read")
            .Produces<byte[]>(StatusCodes.Status200OK, contentType: "text/csv")
            .WithSummary("Stok değerleme raporunu CSV olarak dışa aktar")
            .WithDescription("Filtrelenmiş envanter değerleme raporunu Excel uyumlu CSV dosyası olarak indirir.");

        reports.MapGet("/idle-stock", async (
            Guid? warehouseId, int? idleDays, DateTime? from, DateTime? to, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(
                new GetIdleStockReportQuery(warehouseId, idleDays ?? 90, from, to), ct)))
            .RequireAnyPermission("inventory.reports.read", "inventory.warehouses.read", "product.read")
            .WithSummary("Hareketsiz (atıl) stok raporunu getir")
            .WithDescription("Belirtilen gün sayısından (`idleDays`, varsayılan: 90) uzun süredir hareket görmeyen stokları depo bazında listeler.");

        reports.MapGet("/movements/export", async (
            Guid? warehouseId, Guid? productId, DateTime? from, DateTime? to, ISender sender, CancellationToken ct) =>
        {
            var file = await sender.Send(
                new ExportStockStatementQuery(warehouseId, productId, from, to), ct);
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequireAnyPermission("inventory.reports.read", "inventory.warehouses.read", "product.read")
            .Produces<byte[]>(StatusCodes.Status200OK, contentType: "text/csv")
            .WithSummary("Stok hareket ekstresini CSV olarak dışa aktar")
            .WithDescription("Seçilen depo, ürün ve tarih aralığına ait stok hareket ekstresini CSV dosyası olarak indirir.");
    }
}
