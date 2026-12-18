using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Shared.Application.Categories;
using Shared.Application.Folders;
using Shared.Application.Groups;
using Shared.Application.TagGroups;
using Shared.Application.Tags;
using Shared.Domain.Entities;

namespace Shared.Endpoints.Endpoints;

public class SharedModule : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        // ── Categories ───────────────────────────────────────────────
        var categories = app.MapGroup("/api/shared/categories");

        // active: true/false for active or passive only; usage: Customer, Stock or Document (or 1, 2, 4).
        categories.MapGet("/", async (ISender sender, CancellationToken ct, bool? active = null, UsageArea? usage = null) =>
            Results.Ok(await sender.Send(new ListCategoriesQuery(active, usage), ct)))
            .RequirePermission("shared.categories.read");

        categories.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new GetCategoryByIdQuery(id), ct)))
            .RequirePermission("shared.categories.read");

        categories.MapPost("/", async (CreateCategoryCommand cmd, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(cmd, ct);
            return Results.Created($"/api/shared/categories/{result.Id}", result);
        }).RequirePermission("shared.categories.write");

        categories.MapPut("/{id:guid}", async (Guid id, UpdateCategoryCommand cmd, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(cmd with { Id = id }, ct)))
            .RequirePermission("shared.categories.write");

        categories.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new DeleteCategoryCommand(id), ct);
            return Results.NoContent();
        }).RequirePermission("shared.categories.write");

        // ── Groups ───────────────────────────────────────────────────
        var groups = app.MapGroup("/api/shared/groups");

        groups.MapGet("/", async (ISender sender, CancellationToken ct, bool? active = null, UsageArea? usage = null) =>
            Results.Ok(await sender.Send(new ListGroupsQuery(active, usage), ct)))
            .RequirePermission("shared.groups.read");

        groups.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new GetGroupByIdQuery(id), ct)))
            .RequirePermission("shared.groups.read");

        groups.MapPost("/", async (CreateGroupCommand cmd, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(cmd, ct);
            return Results.Created($"/api/shared/groups/{result.Id}", result);
        }).RequirePermission("shared.groups.write");

        groups.MapPut("/{id:guid}", async (Guid id, UpdateGroupCommand cmd, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(cmd with { Id = id }, ct)))
            .RequirePermission("shared.groups.write");

        groups.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new DeleteGroupCommand(id), ct);
            return Results.NoContent();
        }).RequirePermission("shared.groups.write");

        // ── Folders ──────────────────────────────────────────────────
        var folders = app.MapGroup("/api/shared/folders");

        folders.MapGet("/", async (ISender sender, CancellationToken ct, bool? active = null) =>
            Results.Ok(await sender.Send(new ListFoldersQuery(active), ct)))
            .RequirePermission("shared.folders.read");

        folders.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new GetFolderByIdQuery(id), ct)))
            .RequirePermission("shared.folders.read");

        folders.MapPost("/", async (CreateFolderCommand cmd, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(cmd, ct);
            return Results.Created($"/api/shared/folders/{result.Id}", result);
        }).RequirePermission("shared.folders.write");

        folders.MapPut("/{id:guid}", async (Guid id, UpdateFolderCommand cmd, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(cmd with { Id = id }, ct)))
            .RequirePermission("shared.folders.write");

        folders.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new DeleteFolderCommand(id), ct);
            return Results.NoContent();
        }).RequirePermission("shared.folders.write");

        // ── Tag Groups ───────────────────────────────────────────────
        var tagGroups = app.MapGroup("/api/shared/tag-groups");

        tagGroups.MapGet("/", async (ISender sender, CancellationToken ct, bool? active = null, UsageArea? usage = null) =>
            Results.Ok(await sender.Send(new ListTagGroupsQuery(active, usage), ct)))
            .RequirePermission("shared.tags.read");

        tagGroups.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new GetTagGroupByIdQuery(id), ct)))
            .RequirePermission("shared.tags.read");

        tagGroups.MapPost("/", async (CreateTagGroupCommand cmd, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(cmd, ct);
            return Results.Created($"/api/shared/tag-groups/{result.Id}", result);
        }).RequirePermission("shared.tags.write");

        tagGroups.MapPut("/{id:guid}", async (Guid id, UpdateTagGroupCommand cmd, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(cmd with { Id = id }, ct)))
            .RequirePermission("shared.tags.write");

        tagGroups.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new DeleteTagGroupCommand(id), ct);
            return Results.NoContent();
        }).RequirePermission("shared.tags.write");

        // ── Tags ─────────────────────────────────────────────────────
        var tags = app.MapGroup("/api/shared/tags");

        tags.MapGet("/", async (Guid? tagGroupId, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new ListTagsQuery(tagGroupId), ct)))
            .RequirePermission("shared.tags.read");

        tags.MapPost("/", async (CreateTagCommand cmd, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(cmd, ct);
            return Results.Created($"/api/shared/tags/{result.Id}", result);
        }).RequirePermission("shared.tags.write");

        tags.MapPut("/{id:guid}", async (Guid id, UpdateTagCommand cmd, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(cmd with { Id = id }, ct)))
            .RequirePermission("shared.tags.write");

        tags.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new DeleteTagCommand(id), ct);
            return Results.NoContent();
        }).RequirePermission("shared.tags.write");
    }
}
