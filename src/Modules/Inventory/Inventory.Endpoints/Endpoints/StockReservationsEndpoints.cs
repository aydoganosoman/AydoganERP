using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Infrastructure.Idempotency;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Inventory.Application.Features.StockReservations.Commands.ConsumeStockReservation;
using Inventory.Application.Features.StockReservations.Commands.CreateStockReservation;
using Inventory.Application.Features.StockReservations.Commands.ExpireStockReservations;
using Inventory.Application.Features.StockReservations.Commands.ReleaseStockReservation;
using Inventory.Application.Features.StockReservations.Queries.ListStockReservations;
using Inventory.Domain.Entities;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Inventory.Domain.Enums;

namespace Inventory.Endpoints.Endpoints;

public class StockReservationsEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var reservations = app.MapGroup("/api/stock-reservations")
            .RequireFeature(FeatureKeys.Inventory)
            .WithTags("Inventory - Stock Reservations");

        reservations.MapGet("/", async (
            Guid? warehouseId, Guid? productId, StockReservationStatus? status,
            string? referenceType, Guid? referenceId, int? page, int? pageSize,
            ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(
                new ListStockReservationsQuery(warehouseId, productId, status, referenceType, referenceId,
                    page is > 0 ? page.Value : 1, pageSize is > 0 ? pageSize.Value : 50), ct)))
            .RequireAnyPermission("product.read", "inventory.warehouses.read", "inventory.reservations.manage")
            .WithSummary("Stok rezervasyonlarını listele")
            .WithDescription("Depo ve ürün bazında ayrılmış (rezerve) stok kayıtlarını sayfalı olarak listeler. Depo, ürün, durum ve referans belge bilgileriyle filtrelenebilir.");

        reservations.MapPost("/", async (CreateStockReservationCommand command, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command, ct);
            return TypedResults.Created($"/api/stock-reservations/{result.Id}", result);
        })
        .RequireAnyPermission("product.update", "inventory.reservations.manage")
        .RequireIdempotencyKey()
        .WithSummary("Yeni stok rezervasyonu oluştur")
        .WithDescription("Belirtilen depo ve ürün miktarını sipariş/işlem için ayırarak kullanılabilir stoktan düşer. `Idempotency-Key` zorunludur.");

        reservations.MapPost("/{id:guid}/release", async (
            Guid id, [FromBody] ReleaseStockReservationRequest? body, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ReleaseStockReservationCommand(id, body?.Notes), ct)))
            .RequireAnyPermission("product.update", "inventory.reservations.manage")
            .RequireIdempotencyKey()
            .WithSummary("Stok rezervasyonunu serbest bırak")
            .WithDescription("Rezerve edilmiş miktarı iptal edip yeniden kullanılabilir stoğa döndürür. `Idempotency-Key` zorunludur.");

        reservations.MapPost("/{id:guid}/consume", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ConsumeStockReservationCommand(id), ct)))
            .RequireAnyPermission("product.update", "inventory.reservations.manage")
            .RequireIdempotencyKey()
            .WithSummary("Stok rezervasyonunu tüket")
            .WithDescription("Rezerve edilen stok miktarını tüketildi (kullanıldı) olarak kapatır. `Idempotency-Key` zorunludur.");

        reservations.MapPost("/expire-overdue", async (ISender sender, CancellationToken ct) =>
            TypedResults.Ok(new ExpireStockReservationsResponse(await sender.Send(new ExpireStockReservationsCommand(), ct))))
            .RequireAnyPermission("product.update", "inventory.reservations.manage")
            .RequireIdempotencyKey()
            .WithSummary("Süresi dolan rezervasyonları kapat")
            .WithDescription("Son geçerlilik tarihi geçmiş tüm aktif stok rezervasyonlarını otomatik olarak sonlandırıp etkilenen kayıt sayısını döndürür. `Idempotency-Key` zorunludur.");
    }
}

public record ReleaseStockReservationRequest(string? Notes = null);
public record ExpireStockReservationsResponse(int ExpiredCount);
