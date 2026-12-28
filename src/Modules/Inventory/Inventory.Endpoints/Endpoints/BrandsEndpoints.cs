using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Inventory.Application.Features.Brands.Commands.CreateBrand;
using Inventory.Application.Features.Brands.Commands.DeleteBrand;
using Inventory.Application.Features.Brands.Commands.UpdateBrand;
using Inventory.Application.Features.Brands.Queries.GetBrandById;
using Inventory.Application.Features.Brands.Queries.ListBrands;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Inventory.Endpoints.Endpoints;

public class BrandsEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var brands = app.MapGroup("/api/brands")
            .RequireFeature(FeatureKeys.Inventory)
            .WithTags("Inventory - Brands");

        brands.MapGet("/", async (string? q, bool? isActive, ISender sender, CancellationToken ct, bool sortDesc = false) =>
            TypedResults.Ok(await sender.Send(new ListBrandsQuery(q, isActive, sortDesc), ct)))
            .RequirePermission("product.read")
            .WithSummary("Marka kataloğunu listele")
            .WithDescription("Şirketin merkezi marka kataloğunu listeler. Arama metni (`q`), aktiflik (`isActive`) ve ada göre sıralama yönü (`sortDesc`) desteklenir.");

        brands.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetBrandByIdQuery(id), ct)))
            .RequirePermission("product.read")
            .WithSummary("Marka detayını getir")
            .WithDescription("Kimliği (`id`) verilen marka kaydının detaylarını döndürür.");

        brands.MapPost("/", async (CreateBrandCommand command, ISender sender, CancellationToken ct) =>
        {
            var created = await sender.Send(command, ct);
            return TypedResults.Created($"/api/brands/{created.Id}", created);
        }).RequirePermission("product.update")
            .WithSummary("Yeni marka oluştur")
            .WithDescription("Merkezi marka kataloğuna şirket içinde benzersiz ad/kod ile yeni marka ekler.");

        brands.MapPut("/{id:guid}", async (Guid id, UpdateBrandCommand command, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequirePermission("product.update")
            .WithSummary("Marka bilgisini güncelle")
            .WithDescription("Belirtilen markanın adını, kodunu ve aktiflik durumunu günceller.");

        brands.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new DeleteBrandCommand(id), ct);
            return TypedResults.NoContent();
        }).RequirePermission("product.update")
            .WithSummary("Markayı sil")
            .WithDescription("Marka kaydını katalogdan kaldırır; bağlı ürün kartlarındaki `brandId` alanı temizlenir, metin tabanlı marka adı korunur.");
    }
}
