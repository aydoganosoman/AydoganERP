using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Identity.Application.Features.Invitations.Commands.AcceptInvitation;
using Identity.Application.Features.Invitations.Commands.InviteUser;
using Identity.Application.Features.Invitations.Commands.RevokeInvitation;
using Identity.Application.Features.Invitations.Queries.ListInvitations;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Identity.Endpoints.Endpoints;

public class InvitationsEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var invitations = app.MapGroup("/api/invitations").WithTags("Identity - Invitations");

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
