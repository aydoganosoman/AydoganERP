using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Shared.Application.Features.Folders.Commands.CreateFolder;
using Shared.Application.Features.Folders.Commands.DeleteFolder;
using Shared.Application.Features.Folders.Commands.UpdateFolder;
using Shared.Application.Features.Folders.Queries.GetFolderById;
using Shared.Application.Features.Folders.Queries.ListFolders;

namespace Shared.Endpoints.Endpoints;

public class FoldersEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var folders = app.MapGroup("/api/shared/folders").WithTags("Shared - Folders");

        folders.MapGet("/", async (ISender sender, CancellationToken ct, bool? active = null) =>
            TypedResults.Ok(await sender.Send(new ListFoldersQuery(active), ct)))
            .RequirePermission("shared.folders.read")
            .WithSummary("Klasörleri listele")
            .WithDescription("Belgeleri gruplamak için kullanılan klasör ağacını listeler. İsteğe bağlı olarak aktiflik (`active`) durumuna göre filtrelenebilir.");

        folders.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetFolderByIdQuery(id), ct)))
            .RequirePermission("shared.folders.read")
            .WithSummary("Klasör detayını getir")
            .WithDescription("Kimliği (`id`) verilen klasör kaydının üst klasör ve aktiflik bilgilerini döndürür.");

        folders.MapPost("/", async (CreateFolderCommand cmd, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(cmd, ct);
            return TypedResults.Created($"/api/shared/folders/{result.Id}", result);
        }).RequirePermission("shared.folders.write")
            .WithSummary("Yeni klasör oluştur")
            .WithDescription("Fatura, irsaliye ve diğer kayıtların arşivlenmesi için yeni bir klasör tanımlar.");

        folders.MapPut("/{id:guid}", async (Guid id, UpdateFolderCommand cmd, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(cmd with { Id = id }, ct)))
            .RequirePermission("shared.folders.write")
            .WithSummary("Klasörü güncelle")
            .WithDescription("Belirtilen klasörün ad, üst klasör ve aktiflik bilgilerini günceller.");

        folders.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new DeleteFolderCommand(id), ct);
            return TypedResults.NoContent();
        }).RequirePermission("shared.folders.write")
            .WithSummary("Klasörü sil")
            .WithDescription("Belirtilen klasör tanımını kaldırır.");
    }
}
