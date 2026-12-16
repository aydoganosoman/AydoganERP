using System;
using System.Collections.Generic;
using System.Threading;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Identity.Application.Access;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Identity.Endpoints.Endpoints;

public class AccessModule : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/permissions", async (ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new ListPermissionsQuery(), ct)))
            .RequirePermission("role.read");

        var roles = app.MapGroup("/api/roles");
        roles.MapGet("/", async (ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new ListRolesQuery(), ct)))
            .RequirePermission("role.read");
        roles.MapPost("/", async (CreateRoleCommand command, ISender sender, CancellationToken ct) =>
        {
            var role = await sender.Send(command, ct);
            return Results.Created($"/api/roles/{role.Id}", role);
        }).RequirePermission("role.manage");
        roles.MapPut("/{id:guid}", async (Guid id, RoleRequest request, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new UpdateRolePermissionsCommand(id, request.Name, request.Permissions), ct)))
            .RequirePermission("role.manage");
        roles.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new DeleteRoleCommand(id), ct);
            return Results.NoContent();
        }).RequirePermission("role.manage");

        var users = app.MapGroup("/api/users");
        users.MapGet("/", async (ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new ListUsersQuery(), ct)))
            .RequirePermission("user.read");
        users.MapPut("/{userId:guid}/assignments", async (Guid userId, AssignmentsRequest request, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new SetUserAssignmentsCommand(userId, request.Assignments), ct);
            return Results.NoContent();
        }).RequirePermission("user.manage");
        users.MapPatch("/{userId:guid}/status", async (Guid userId, UserStatusRequest request, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new ChangeUserStatusCommand(userId, request.Status), ct);
            return Results.NoContent();
        }).RequirePermission("user.manage");

        var invitations = app.MapGroup("/api/invitations");
        invitations.MapGet("/", async (ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new ListInvitationsQuery(), ct)))
            .RequirePermission("user.read");
        invitations.MapPost("/", async (InviteUserCommand command, ISender sender, CancellationToken ct) =>
        {
            var invitation = await sender.Send(command, ct);
            return Results.Created($"/api/invitations/{invitation.Id}", invitation);
        }).RequirePermission("user.invite");
        invitations.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new RevokeInvitationCommand(id), ct);
            return Results.NoContent();
        }).RequirePermission("user.invite");
        invitations.MapPost("/accept", async (AcceptInvitationCommand command, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(command, ct)))
            .AllowAnonymous();
    }
}

public record RoleRequest(string Name, IReadOnlyList<string> Permissions);
public record AssignmentsRequest(IReadOnlyList<RoleAssignment> Assignments);
public record UserStatusRequest(string Status);
