using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Infrastructure.Idempotency;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Inventory.Application.Features.StockVouchers.Commands.CancelStockVoucher;
using Inventory.Application.Features.StockVouchers.Commands.CreateStockVoucher;
using Inventory.Application.Features.StockVouchers.Commands.DeleteStockVoucher;
using Inventory.Application.Features.StockVouchers.Commands.DispatchStockVoucher;
using Inventory.Application.Features.StockVouchers.Commands.PostStockVoucher;
using Inventory.Application.Features.StockVouchers.Commands.ReceiveStockVoucher;
using Inventory.Application.Features.StockVouchers.Commands.UpdateStockVoucher;
using Inventory.Application.Features.StockVouchers.Queries.GetStockVoucherById;
using Inventory.Application.Features.StockVouchers.Queries.ListStockVouchers;
using Inventory.Domain.Entities;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Inventory.Domain.Enums;

namespace Inventory.Endpoints.Endpoints;

public class StockVouchersEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var vouchers = app.MapGroup("/api/stock-vouchers")
            .RequireFeature(FeatureKeys.Inventory)
            .WithTags("Inventory - Stock Vouchers");

        vouchers.MapGet("/", async (
            StockVoucherType? voucherType, StockVoucherStatus? status, Guid? warehouseId,
            DateTime? from, DateTime? to, string? q, int? page, int? pageSize, Guid? branchId,
            ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(
                new ListStockVouchersQuery(voucherType, status, warehouseId, from, to, q,
                    page is > 0 ? page.Value : 1, pageSize is > 0 ? pageSize.Value : 50, branchId),
                ct)))
            .RequireAnyPermission("product.read", "inventory.movements.read")
            .WithSummary("Stok fişlerini listele")
            .WithDescription("Ambar, sarf, fire, devir ve transfer fişlerini sayfalı olarak listeler. Fiş türü, durum, depo, şube (`branchId`), tarih aralığı ve arama metni (`q`) ile filtrelenebilir.");

        vouchers.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetStockVoucherByIdQuery(id), ct)))
            .RequireAnyPermission("product.read", "inventory.movements.read")
            .WithSummary("Stok fişi detayını getir")
            .WithDescription("Kimliği (`id`) verilen stok fişinin başlık, depo ve satır kalemlerini döndürür.");

        vouchers.MapPost("/", async (CreateStockVoucherCommand command, ISender sender, CancellationToken ct) =>
        {
            var voucher = await sender.Send(command, ct);
            return TypedResults.Created($"/api/stock-vouchers/{voucher.Id}", voucher);
        })
        .RequireAnyPermission("product.update", "inventory.movements.create", "inventory.transfers.manage")
        .RequireIdempotencyKey()
        .WithSummary("Yeni stok fişi taslağı oluştur")
        .WithDescription("Giriş, çıkış, düzeltme veya depolar arası transfer için yeni bir taslak stok fişi oluşturur. `Idempotency-Key` zorunludur.");

        vouchers.MapPut("/{id:guid}", async (Guid id, UpdateStockVoucherCommand command, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequireAnyPermission("product.update", "inventory.movements.create", "inventory.transfers.manage")
            .WithSummary("Taslak stok fişini güncelle")
            .WithDescription("Henüz onaylanmamış (taslak) stok fişinin başlık ve satır kalemlerini günceller.");

        vouchers.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new DeleteStockVoucherCommand(id), ct);
            return TypedResults.NoContent();
        }).RequireAnyPermission("product.update", "inventory.movements.create", "inventory.transfers.manage")
            .WithSummary("Taslak stok fişini sil")
            .WithDescription("Henüz işlenmemiş taslak stok fişini kalıcı olarak siler.");

        vouchers.MapPost("/{id:guid}/post", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new PostStockVoucherCommand(id), ct)))
            .RequireAnyPermission("product.update", "inventory.movements.create", "inventory.transfers.manage")
            .RequireIdempotencyKey()
            .WithSummary("Stok fişini onayla (işle)")
            .WithDescription("Taslak stok fişini kesinleştirerek ilgili stok hareketlerini oluşturur ve depo bakiyelerini günceller. `Idempotency-Key` zorunludur.");

        vouchers.MapPost("/{id:guid}/dispatch", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new DispatchStockVoucherCommand(id), ct)))
            .RequireAnyPermission("product.update", "inventory.transfers.manage")
            .RequireIdempotencyKey()
            .WithSummary("Transfer fişini sevk et")
            .WithDescription("İki aşamalı depolar arası transferde ürünleri kaynak depodan çıkarıp yolda (in-transit) durumuna alır. `Idempotency-Key` zorunludur.");

        vouchers.MapPost("/{id:guid}/receive", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ReceiveStockVoucherCommand(id), ct)))
            .RequireAnyPermission("product.update", "inventory.transfers.manage")
            .RequireIdempotencyKey()
            .WithSummary("Transfer fişini teslim al")
            .WithDescription("Yoldaki transfer fişinin ürünlerini hedef depoya giriş yaparak transferi tamamlar. `Idempotency-Key` zorunludur.");

        vouchers.MapPost("/{id:guid}/cancel", async (
            Guid id, [FromBody] CancelStockVoucherRequest? body, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new CancelStockVoucherCommand(id, body?.Reason), ct)))
            .RequireAnyPermission("product.update", "inventory.movements.create", "inventory.transfers.manage")
            .RequireIdempotencyKey()
            .WithSummary("Stok fişini iptal et")
            .WithDescription("Stok fişini iptal durumuna alır ve varsa ilgili stok etkisini geri çevirir. `Idempotency-Key` zorunludur.");
    }
}

public record CancelStockVoucherRequest(string? Reason = null);
