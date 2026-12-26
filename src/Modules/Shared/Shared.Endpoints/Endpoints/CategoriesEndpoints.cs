using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Shared.Application.Features.Categories.Commands.CreateCategory;
using Shared.Application.Features.Categories.Commands.DeleteCategory;
using Shared.Application.Features.Categories.Commands.UpdateCategory;
using Shared.Application.Features.Categories.Queries.GetCategoryById;
using Shared.Application.Features.Categories.Queries.ListCategories;
using Shared.Domain.Entities;
using Shared.Domain.Enums;

namespace Shared.Endpoints.Endpoints;

public class CategoriesEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var categories = app.MapGroup("/api/shared/categories").WithTags("Shared - Categories");

        categories.MapGet("/", async (ISender sender, CancellationToken ct, bool? active = null, UsageArea? usage = null) =>
            TypedResults.Ok(await sender.Send(new ListCategoriesQuery(active, usage), ct)))
            .RequirePermission("shared.categories.read")
            .WithSummary("Kategorileri listele")
            .WithDescription("Ortak sınıflandırma kategorilerini hiyerarşik yapıda listeler. İsteğe bağlı olarak aktiflik (`active`) ve kullanım alanı (`usage`) ile filtrelenebilir.");

        categories.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetCategoryByIdQuery(id), ct)))
            .RequirePermission("shared.categories.read")
            .WithSummary("Kategori detayını getir")
            .WithDescription("Kimliği (`id`) verilen kategori tanımını ve bağlı grup bilgilerini döndürür.");

        categories.MapPost("/", async (CreateCategoryCommand cmd, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(cmd, ct);
            return TypedResults.Created($"/api/shared/categories/{result.Id}", result);
        }).RequirePermission("shared.categories.write")
            .WithSummary("Yeni kategori oluştur")
            .WithDescription("Belirtilen grup altında yeni bir sınıflandırma kategorisi ekler.");

        categories.MapPut("/{id:guid}", async (Guid id, UpdateCategoryCommand cmd, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(cmd with { Id = id }, ct)))
            .RequirePermission("shared.categories.write")
            .WithSummary("Kategoriyi güncelle")
            .WithDescription("Belirtilen kategorinin ad, üst kategori, renk ve aktiflik bilgilerini günceller.");

        categories.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new DeleteCategoryCommand(id), ct);
            return TypedResults.NoContent();
        }).RequirePermission("shared.categories.write")
            .WithSummary("Kategoriyi sil")
            .WithDescription("Belirtilen kategori tanımını kaldırır.");
    }
}
