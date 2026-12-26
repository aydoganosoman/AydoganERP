using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Shared.Application.Features.TagGroups.Commands.CreateTagGroup;
using Shared.Application.Features.TagGroups.Commands.DeleteTagGroup;
using Shared.Application.Features.TagGroups.Commands.UpdateTagGroup;
using Shared.Application.Features.TagGroups.Queries.GetTagGroupById;
using Shared.Application.Features.TagGroups.Queries.ListTagGroups;
using Shared.Application.Features.Tags.Commands.CreateTag;
using Shared.Application.Features.Tags.Commands.DeleteTag;
using Shared.Application.Features.Tags.Commands.UpdateTag;
using Shared.Application.Features.Tags.Queries.ListTags;
using Shared.Domain.Entities;
using Shared.Domain.Enums;

namespace Shared.Endpoints.Endpoints;

public class TagsEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var tagGroups = app.MapGroup("/api/shared/tag-groups").WithTags("Shared - Tags");

        tagGroups.MapGet("/", async (ISender sender, CancellationToken ct, bool? active = null, UsageArea? usage = null) =>
            TypedResults.Ok(await sender.Send(new ListTagGroupsQuery(active, usage), ct)))
            .RequirePermission("shared.tags.read")
            .WithSummary("Etiket gruplarını listele")
            .WithDescription("Etiketlerin bağlandığı grup tanımlarını listeler. İsteğe bağlı olarak aktiflik (`active`) ve kullanım alanı (`usage`) ile filtrelenebilir.");

        tagGroups.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetTagGroupByIdQuery(id), ct)))
            .RequirePermission("shared.tags.read")
            .WithSummary("Etiket grubu detayını getir")
            .WithDescription("Kimliği (`id`) verilen etiket grubunun ayrıntılarını döndürür.");

        tagGroups.MapPost("/", async (CreateTagGroupCommand cmd, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(cmd, ct);
            return TypedResults.Created($"/api/shared/tag-groups/{result.Id}", result);
        }).RequirePermission("shared.tags.write")
            .WithSummary("Yeni etiket grubu oluştur")
            .WithDescription("Kayıtları ve belgeleri etiketlemek amacıyla yeni bir etiket grubu tanımlar.");

        tagGroups.MapPut("/{id:guid}", async (Guid id, UpdateTagGroupCommand cmd, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(cmd with { Id = id }, ct)))
            .RequirePermission("shared.tags.write")
            .WithSummary("Etiket grubunu güncelle")
            .WithDescription("Belirtilen etiket grubunun ad, kullanım alanı ve aktiflik bilgilerini günceller.");

        tagGroups.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new DeleteTagGroupCommand(id), ct);
            return TypedResults.NoContent();
        }).RequirePermission("shared.tags.write")
            .WithSummary("Etiket grubunu sil")
            .WithDescription("Belirtilen etiket grubunu kaldırır.");

        var tags = app.MapGroup("/api/shared/tags").WithTags("Shared - Tags");

        tags.MapGet("/", async (Guid? tagGroupId, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListTagsQuery(tagGroupId), ct)))
            .RequirePermission("shared.tags.read")
            .WithSummary("Etiketleri listele")
            .WithDescription("Tanımlı etiketleri döndürür; isteğe bağlı olarak `tagGroupId` ile belirli bir etiket grubuna göre filtrelenebilir.");

        tags.MapPost("/", async (CreateTagCommand cmd, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(cmd, ct);
            return TypedResults.Created($"/api/shared/tags/{result.Id}", result);
        }).RequirePermission("shared.tags.write")
            .WithSummary("Yeni etiket oluştur")
            .WithDescription("Belirtilen etiket grubu altında yeni bir etiket kaydı ekler.");

        tags.MapPut("/{id:guid}", async (Guid id, UpdateTagCommand cmd, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(cmd with { Id = id }, ct)))
            .RequirePermission("shared.tags.write")
            .WithSummary("Etiketi güncelle")
            .WithDescription("Belirtilen etiketin adını, rengini ve aktiflik durumunu günceller.");

        tags.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new DeleteTagCommand(id), ct);
            return TypedResults.NoContent();
        }).RequirePermission("shared.tags.write")
            .WithSummary("Etiketi sil")
            .WithDescription("Belirtilen etiket tanımını kaldırır.");
    }
}
