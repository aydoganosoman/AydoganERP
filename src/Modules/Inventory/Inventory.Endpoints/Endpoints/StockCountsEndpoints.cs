using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Infrastructure.Idempotency;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Inventory.Application.Features.StockCounts.Commands.CancelStockCount;
using Inventory.Application.Features.StockCounts.Commands.CreateStockCount;
using Inventory.Application.Features.StockCounts.Commands.PostStockCount;
using Inventory.Application.Features.StockCounts.Commands.RecordStockCountLines;
using Inventory.Application.Features.StockCounts.Queries.GetStockCountById;
using Inventory.Application.Features.StockCounts.Queries.ListStockCounts;
using Inventory.Domain.Entities;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Inventory.Domain.Enums;

namespace Inventory.Endpoints.Endpoints;

public class StockCountsEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var counts = app.MapGroup("/api/stock-counts")
            .RequireFeature(FeatureKeys.Inventory)
            .WithTags("Inventory - Stock Counts");

        counts.MapGet("/", async (
            Guid? warehouseId, StockCountStatus? status, DateTime? from, DateTime? to, string? q,
            int? page, int? pageSize, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(
                new ListStockCountsQuery(warehouseId, status, from, to, q,
                    page is > 0 ? page.Value : 1, pageSize is > 0 ? pageSize.Value : 50), ct)))
            .RequireAnyPermission("product.read", "inventory.counts.manage", "inventory.movements.read")
            .WithSummary("Stok sayımlarını listele")
            .WithDescription("Depo sayım belgelerini sayfalı olarak listeler. Depo, durum, tarih aralığı ve arama metni (`q`) ile filtrelenebilir.");

        counts.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetStockCountByIdQuery(id), ct)))
            .RequireAnyPermission("product.read", "inventory.counts.manage", "inventory.movements.read")
            .WithSummary("Stok sayımı detayını getir")
            .WithDescription("Kimliği (`id`) verilen sayımın sistem miktarları, sayılan miktarlar ve fark satırlarını döndürür.");

        counts.MapPost("/", async (CreateStockCountCommand command, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command, ct);
            return TypedResults.Created($"/api/stock-counts/{result.Id}", result);
        })
        .RequireAnyPermission("product.update", "inventory.counts.manage")
        .RequireIdempotencyKey()
        .WithSummary("Yeni stok sayımı başlat")
        .WithDescription("Seçilen depo için anlık stok durumunu esas alan yeni bir sayım oturumu oluşturur. `Idempotency-Key` zorunludur.");

        counts.MapPut("/{id:guid}/lines", async (
            Guid id, RecordStockCountLinesRequest body, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new RecordStockCountLinesCommand(id, body.Lines), ct)))
            .RequireAnyPermission("product.update", "inventory.counts.manage")
            .WithSummary("Sayım satırlarını kaydet")
            .WithDescription("Devam eden stok sayımına fiili sayılan miktarları işler veya günceller.");

        counts.MapPost("/{id:guid}/post", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new PostStockCountCommand(id), ct)))
            .RequireAnyPermission("product.update", "inventory.counts.manage")
            .RequireIdempotencyKey()
            .WithSummary("Stok sayımını onayla ve farkları işle")
            .WithDescription("Sayımı tamamlayarak sistem ve fiili miktar farkları için otomatik düzeltme hareketleri oluşturur. `Idempotency-Key` zorunludur.");

        counts.MapPost("/{id:guid}/cancel", async (
            Guid id, [FromBody] CancelStockCountRequest? body, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new CancelStockCountCommand(id, body?.Reason), ct)))
            .RequireAnyPermission("product.update", "inventory.counts.manage")
            .RequireIdempotencyKey()
            .WithSummary("Stok sayımını iptal et")
            .WithDescription("Açık stok sayımını isteğe bağlı gerekçeyle (`reason`) iptal eder; stok bakiyelerinde değişiklik yapmaz. `Idempotency-Key` zorunludur.");
    }
}

public record RecordStockCountLinesRequest(IReadOnlyList<RecordStockCountLineItem> Lines);

public record CancelStockCountRequest(string? Reason = null);
