using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Inventory.Application.Features.PriceLists.Commands.CreatePriceList;
using Inventory.Application.Features.PriceLists.Commands.DeletePriceList;
using Inventory.Application.Features.PriceLists.Commands.UpdatePriceList;
using Inventory.Application.Features.PriceLists.Queries.GetPriceListById;
using Inventory.Application.Features.PriceLists.Queries.ListPriceLists;
using Inventory.Domain.Enums;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Inventory.Endpoints.Endpoints;

public class PriceListsEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var priceLists = app.MapGroup("/api/price-lists")
            .RequireFeature(FeatureKeys.Inventory)
            .WithTags("Inventory - Price Lists");

        priceLists.MapGet("/", async (
                string? q,
                PriceDirection? direction,
                string? currency,
                bool? isActive,
                string? sortBy,
                ISender sender,
                CancellationToken ct,
                bool sortDesc = false) =>
            TypedResults.Ok(await sender.Send(new ListPriceListsQuery(q, direction, currency, isActive, sortBy, sortDesc), ct)))
            .RequirePermission("product.read")
            .WithSummary("Fiyat listelerini listele")
            .WithDescription("Şirketin satış/alış fiyat listesi tanımlarını (örn. Perakende, Toptan, Bayi) listeler. `q`, `direction`, `currency`, `isActive` filtreleri ile `sortBy` (`sortOrder`, `name`, `code`, `currency`) sıralaması desteklenir.");

        priceLists.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetPriceListByIdQuery(id), ct)))
            .RequirePermission("product.read")
            .WithSummary("Fiyat listesi detayını getir")
            .WithDescription("Kimliği (`id`) verilen fiyat listesi tanımının tüm ayarlarını döndürür.");

        priceLists.MapPost("/", async (CreatePriceListCommand command, ISender sender, CancellationToken ct) =>
        {
            var created = await sender.Send(command, ct);
            return TypedResults.Created($"/api/price-lists/{created.Id}", created);
        }).RequirePermission("product.update")
            .WithSummary("Yeni fiyat listesi oluştur")
            .WithDescription("Kod, ad, yön, para birimi ve KDV dahil bilgisiyle yeni fiyat listesi oluşturur. Varsayılan işaretlendiğinde aynı yön ve dövizdeki önceki varsayılanı kapatır.");

        priceLists.MapPut("/{id:guid}", async (Guid id, UpdatePriceListCommand command, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequirePermission("product.update")
            .WithSummary("Fiyat listesini güncelle")
            .WithDescription("Belirtilen fiyat listesinin tanımını, sıralamasını ve varsayılanlık durumunu günceller.");

        priceLists.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new DeletePriceListCommand(id), ct);
            return TypedResults.NoContent();
        }).RequirePermission("product.update")
            .WithSummary("Fiyat listesini sil")
            .WithDescription("Fiyat listesi tanımını siler; ürünlerdeki mevcut fiyat satırları korunur ve yalnızca `priceListId` bağlantısı temizlenir.");
    }
}
