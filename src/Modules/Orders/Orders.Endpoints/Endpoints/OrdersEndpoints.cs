using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Idempotency;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Orders.Application.Features.Orders.Commands.CancelOrder;
using Orders.Application.Features.Orders.Commands.ConvertOrdersToDespatch;
using Orders.Application.Features.Orders.Commands.ConvertOrdersToInvoice;
using Orders.Application.Features.Orders.Commands.CreateOrder;
using Orders.Application.Features.Orders.Commands.ReleaseOrderStock;
using Orders.Application.Features.Orders.Commands.ReserveOrderStock;
using Orders.Application.Features.Orders.Commands.SubmitOrderForApproval;
using Orders.Application.Features.Orders.Commands.UpdateOrder;
using Orders.Application.Features.Orders.Queries.GetOrderById;
using Orders.Application.Features.Orders.Queries.ListOrders;
using Orders.Contracts.Enums;
using Orders.Domain.Enums;

namespace Orders.Endpoints.Endpoints;

public sealed class OrdersEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var orders = app.MapGroup("/api/orders").WithTags("Orders - Orders");

        orders.MapGet("/", async (
                OrderDirection? direction,
                OrderStatus? status,
                Guid? customerId,
                OrderSourceChannel? sourceChannel,
                string? q,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListOrdersQuery(direction, status, customerId, sourceChannel, q), ct)))
            .RequirePermission("orders.read")
            .WithSummary("Siparişleri listele")
            .WithDescription("Aktif şirketin alınan ve verilen siparişlerini `direction`, `status`, `customerId`, `sourceChannel` ve metin araması (`q`) filtreleriyle listeler.");

        orders.MapGet("/{id:guid}", async (
                Guid id,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetOrderByIdQuery(id), ct)))
            .RequirePermission("orders.read")
            .WithSummary("Sipariş detayını getir")
            .WithDescription("Belirtilen siparişin detaylarını, satırlarını ve bağlı irsaliye/fatura kayıtlarını döndürür.");

        orders.MapPost("/", async (
                CreateOrderCommand command,
                ISender sender,
                CancellationToken ct) =>
            {
                var order = await sender.Send(command, ct);
                return TypedResults.Created($"/api/orders/{order.Id}", order);
            })
            .RequirePermission("orders.manage")
            .RequireIdempotencyKey()
            .WithSummary("Yeni sipariş oluştur")
            .WithDescription("Manuel veya e-ticaret kanal bilgileriyle taslak durumunda yeni bir sipariş oluşturur. `Idempotency-Key` zorunludur.");

        orders.MapPut("/{id:guid}", async (
                Guid id,
                UpdateOrderCommand command,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequirePermission("orders.manage")
            .WithSummary("Siparişi güncelle")
            .WithDescription("Taslak veya reddedilmiş durumdaki bir siparişin detaylarını ve satırlarını günceller.");

        orders.MapPost("/{id:guid}/submit-approval", async (
                Guid id,
                [FromBody] SubmitOrderApprovalBody? body,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new SubmitOrderForApprovalCommand(id, body?.Summary), ct)))
            .RequirePermission("orders.manage")
            .RequireIdempotencyKey()
            .WithSummary("Siparişi onaya gönder")
            .WithDescription("Taslak veya reddedilmiş siparişi merkezi Approvals modülüne gönderir ve durumunu `PendingApproval` olarak günceller. `Idempotency-Key` zorunludur.");

        orders.MapPost("/{id:guid}/cancel", async (
                Guid id,
                [FromBody] CancelOrderBody? body,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new CancelOrderCommand(id, body?.Reason), ct)))
            .RequirePermission("orders.manage")
            .RequireIdempotencyKey()
            .WithSummary("Siparişi iptal et")
            .WithDescription("Henüz sevk veya faturalanmamış siparişi iptal durumuna alır ve varsa bekleyen onay talebini Approvals modülünde iptal eder. `Idempotency-Key` zorunludur.");

        orders.MapPost("/{id:guid}/reserve-stock", async (
                Guid id,
                [FromBody] ReserveOrderStockBody? body,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(
                new ReserveOrderStockCommand(id, body?.WarehouseId, body?.ExpiresAtUtc, body?.Notes), ct)))
            .RequirePermission("orders.manage")
            .RequireIdempotencyKey()
            .WithSummary("Sipariş için stok rezerve et")
            .WithDescription("Onaylanmış veya kısmen karşılanmış satış siparişi satırları için Inventory modülünde stok rezervasyonu oluşturur. `Idempotency-Key` zorunludur.");

        orders.MapPost("/{id:guid}/release-stock", async (
                Guid id,
                [FromBody] ReleaseOrderStockBody? body,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ReleaseOrderStockCommand(id, body?.Notes), ct)))
            .RequirePermission("orders.manage")
            .RequireIdempotencyKey()
            .WithSummary("Sipariş stok rezervasyonunu serbest bırak")
            .WithDescription("Siparişe bağlı aktif Inventory stok rezervasyonlarını serbest bırakır. `Idempotency-Key` zorunludur.");

        orders.MapPost("/convert-to-invoice", async (
                ConvertOrdersToInvoiceCommand command,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command, ct)))
            .RequirePermission("orders.convert")
            .RequireIdempotencyKey()
            .WithSummary("Siparişleri taslak faturaya dönüştür")
            .WithDescription("Aynı yön, para birimi ve cariye ait bir veya birden fazla onaylanmış siparişi (kısmi veya tam) tek bir taslak faturaya dönüştürür. `Idempotency-Key` zorunludur.");

        orders.MapPost("/convert-to-despatch", async (
                ConvertOrdersToDespatchCommand command,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command, ct)))
            .RequirePermission("orders.convert")
            .RequireIdempotencyKey()
            .WithSummary("Siparişleri taslak irsaliyeye dönüştür")
            .WithDescription("Aynı yön, para birimi ve cariye ait bir veya birden fazla onaylanmış siparişi (kısmi veya tam) tek bir taslak irsaliyeye dönüştürür. `Idempotency-Key` zorunludur.");
    }
}

public sealed record SubmitOrderApprovalBody(string? Summary = null);
public sealed record CancelOrderBody(string? Reason = null);
public sealed record ReserveOrderStockBody(Guid? WarehouseId = null, DateTime? ExpiresAtUtc = null, string? Notes = null);
public sealed record ReleaseOrderStockBody(string? Notes = null);
