using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Identity.Application.Features.Roles.Commands.CreateRole;
using Identity.Application.Features.Roles.Commands.DeleteRole;
using Identity.Application.Features.Roles.Commands.UpdateRolePermissions;
using Identity.Application.Features.Roles.Queries.ListPermissions;
using Identity.Application.Features.Roles.Queries.ListRoles;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Identity.Endpoints.Endpoints;

public class RolesEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/permissions", async (ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListPermissionsQuery(), ct)))
            .RequirePermission("role.read")
            .WithTags("Identity - Roles");

        var roles = app.MapGroup("/api/roles").WithTags("Identity - Roles");
        roles.MapGet("/", async (ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListRolesQuery(), ct)))
            .RequirePermission("role.read");

        roles.MapPost("/", async (CreateRoleCommand command, ISender sender, CancellationToken ct) =>
        {
            var role = await sender.Send(command, ct);
            return TypedResults.Created($"/api/roles/{role.Id}", role);
        }).RequirePermission("role.manage");

        roles.MapPut("/{id:guid}", async (Guid id, RoleRequest request, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new UpdateRolePermissionsCommand(id, request.Name, request.Permissions), ct)))
            .RequirePermission("role.manage");

        roles.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new DeleteRoleCommand(id), ct);
            return TypedResults.NoContent();
        }).RequirePermission("role.manage");
    }
}

public record RoleRequest(string Name, IReadOnlyList<string> Permissions);
