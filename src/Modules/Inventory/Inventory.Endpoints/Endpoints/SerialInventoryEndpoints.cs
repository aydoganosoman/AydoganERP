using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Inventory.Application.Features.SerialInventory.Commands.RegisterSerial;
using Inventory.Application.Features.SerialInventory.Commands.UpdateSerialStatus;
using Inventory.Application.Features.SerialInventory.Queries.ListSerialInventory;
using Inventory.Application.Features.SerialInventory.Queries.ListSerialStock;
using Inventory.Domain.Entities;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Inventory.Domain.Enums;

namespace Inventory.Endpoints.Endpoints;

public class SerialInventoryEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var serials = app.MapGroup("/api/serial-inventory")
            .RequireFeature(FeatureKeys.InventorySerialTracking)
            .WithTags("Inventory - Serial Inventory");

        serials.MapGet("/", async (Guid? productId, SerialStatus? status, Guid? warehouseId, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListSerialInventoryQuery(productId, status, warehouseId), ct)))
            .RequirePermission("product.read")
            .WithSummary("Seri numaralı envanteri listele")
            .WithDescription("Seri numarası takibi yapılan ürünlerin kayıtlarını listeler. Ürün, seri durumu (`status`) ve depo ile filtrelenebilir.");

        serials.MapGet("/stock", async (Guid? productId, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListSerialStockQuery(productId), ct)))
            .RequirePermission("product.read")
            .WithSummary("Seri numaralı stok özetini getir")
            .WithDescription("Seri takibi yapılan ürünlerin mevcut stok adet özetini ürün bazında döndürür.");

        serials.MapPost("/", async (RegisterSerialCommand command, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command, ct);
            return TypedResults.Created($"/api/serial-inventory/{result.Id}", result);
        }).RequirePermission("product.update")
            .WithSummary("Yeni seri numarası kaydet")
            .WithDescription("Seri takipli bir ürün için yeni seri/IMEI numarasını belirtilen depoda envantere ekler.");

        serials.MapPut("/{id:guid}/status", async (Guid id, UpdateSerialStatusCommand command, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequirePermission("product.update")
            .WithSummary("Seri numarası durumunu güncelle")
            .WithDescription("Belirtilen seri kaydının stok/satış/servis durumunu ve konumunu günceller.");
    }
}
