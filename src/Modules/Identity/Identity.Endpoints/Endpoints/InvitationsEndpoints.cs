using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Identity.Application.Features.Invitations.Commands.AcceptInvitation;
using Identity.Application.Features.Invitations.Commands.ApproveInvitation;
using Identity.Application.Features.Invitations.Commands.InviteUser;
using Identity.Application.Features.Invitations.Commands.RevokeInvitation;
using Identity.Application.Features.Invitations.Queries.ListInvitations;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Identity.Endpoints.Endpoints;

public class InvitationsEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var invitations = app.MapGroup("/api/invitations").WithTags("Identity - Invitations");

        invitations.MapGet("/", async (ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListInvitationsQuery(), ct)))
            .RequirePermission("user.read")
            .WithSummary("Kullanıcı davetlerini listele")
            .WithDescription("Aktif kiracıya ait bekleyen ve geçmiş kullanıcı davet kayıtlarını listeler.");

        invitations.MapPost("/", async (InviteUserCommand command, ISender sender, CancellationToken ct) =>
        {
            var invitation = await sender.Send(command, ct);
            return TypedResults.Created($"/api/invitations/{invitation.Id}", invitation);
        }).RequirePermission("user.invite")
            .WithSummary("Kiracıya kullanıcı davet et")
            .WithDescription("Belirtilen e-posta adresi ve rol/şirket atamalarıyla yeni bir kullanıcı daveti oluşturur.");

        invitations.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new RevokeInvitationCommand(id), ct);
            return TypedResults.NoContent();
        }).RequirePermission("user.invite")
            .WithSummary("Kullanıcı davetini iptal et")
            .WithDescription("Henüz kabul edilmemiş bir kullanıcı davetini geçersiz kılar.");

        invitations.MapPost("/accept", async (AcceptInvitationCommand command, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command, ct)))
            .AllowAnonymous()
            .WithSummary("Kullanıcı davetini kabul et")
            .WithDescription("Davet belirteci ve parola bilgileriyle kullanıcının kiracıya katılımını tamamlar. Anonim olarak erişilebilir.");

        invitations.MapPost("/{id:guid}/approve", async (Guid id, [FromBody] ApproveInvitationRequest? body,
                ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ApproveInvitationCommand(id, body?.Password), ct)))
            .RequirePermission("user.invite")
            .WithSummary("Bekleyen daveti manuel onayla")
            .WithDescription("Yöneticinin davet belirteci (token) gerektirmeden bekleyen kullanıcı davetini tek çağrıda onaylayıp kullanıcıyı aktifleştirmesini sağlar. Yeni kullanıcılar için `password` zorunludur; mevcut kullanıcılarda parola gerekmez.");
    }
}

public sealed record ApproveInvitationRequest(string? Password = null);
