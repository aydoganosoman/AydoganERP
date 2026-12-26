using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Shared.Application.Features.Groups.Commands.CreateGroup;
using Shared.Application.Features.Groups.Commands.DeleteGroup;
using Shared.Application.Features.Groups.Commands.UpdateGroup;
using Shared.Application.Features.Groups.Queries.GetGroupById;
using Shared.Application.Features.Groups.Queries.ListGroups;
using Shared.Domain.Entities;
using Shared.Domain.Enums;

namespace Shared.Endpoints.Endpoints;

public class GroupsEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var groups = app.MapGroup("/api/shared/groups").WithTags("Shared - Groups");

        groups.MapGet("/", async (ISender sender, CancellationToken ct, bool? active = null, UsageArea? usage = null) =>
            TypedResults.Ok(await sender.Send(new ListGroupsQuery(active, usage), ct)))
            .RequirePermission("shared.groups.read")
            .WithSummary("Kategori gruplarını listele")
            .WithDescription("Kategorileri kullanım alanına göre organize eden grup tanımlarını listeler. `active` ve `usage` ile filtrelenebilir.");

        groups.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetGroupByIdQuery(id), ct)))
            .RequirePermission("shared.groups.read")
            .WithSummary("Kategori grubu detayını getir")
            .WithDescription("Kimliği (`id`) verilen kategori grubunun ayrıntılarını döndürür.");

        groups.MapPost("/", async (CreateGroupCommand cmd, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(cmd, ct);
            return TypedResults.Created($"/api/shared/groups/{result.Id}", result);
        }).RequirePermission("shared.groups.write")
            .WithSummary("Yeni kategori grubu oluştur")
            .WithDescription("Belirli modül/kayıt türleri için kategori ağacını kapsayan yeni bir grup tanımlar.");

        groups.MapPut("/{id:guid}", async (Guid id, UpdateGroupCommand cmd, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(cmd with { Id = id }, ct)))
            .RequirePermission("shared.groups.write")
            .WithSummary("Kategori grubunu güncelle")
            .WithDescription("Belirtilen kategori grubunun ad, kullanım alanı ve aktiflik bilgilerini günceller.");

        groups.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new DeleteGroupCommand(id), ct);
            return TypedResults.NoContent();
        }).RequirePermission("shared.groups.write")
            .WithSummary("Kategori grubunu sil")
            .WithDescription("Belirtilen kategori grubunu kaldırır.");
    }
}
