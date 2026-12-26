using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Identity.Application.Common;
using Identity.Application.Features.Users.Commands.ChangeUserStatus;
using Identity.Application.Features.Users.Commands.SetUserAssignments;
using Identity.Application.Features.Users.Queries.GetUserLoginHistory;
using Identity.Application.Features.Users.Queries.ListUsers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Identity.Endpoints.Endpoints;

public class UsersEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var users = app.MapGroup("/api/users").WithTags("Identity - Users");

        users.MapGet("/", async (ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListUsersQuery(), ct)))
            .RequirePermission("user.read")
            .WithSummary("Kiracı kullanıcılarını listele")
            .WithDescription("Aktif kiracıya bağlı kullanıcıları, durumlarını ve şirket/rol atamalarını döndürür.");

        users.MapPut("/{userId:guid}/assignments", async (Guid userId, AssignmentsRequest request, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new SetUserAssignmentsCommand(userId, request.Assignments), ct);
            return TypedResults.NoContent();
        }).RequirePermission("user.manage")
            .WithSummary("Kullanıcı rol ve şirket atamalarını güncelle")
            .WithDescription("Belirtilen kullanıcının şirket bazlı rol atamalarını gönderilen listeyle değiştirir.");

        users.MapPatch("/{userId:guid}/status", async (Guid userId, UserStatusRequest request, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new ChangeUserStatusCommand(userId, request.Status), ct);
            return TypedResults.NoContent();
        }).RequirePermission("user.manage")
            .WithSummary("Kullanıcı durumunu değiştir")
            .WithDescription("Belirtilen kullanıcının kiracı üyelik durumunu (ör. aktif veya askıya alınmış) günceller.");

        users.MapGet("/{userId:guid}/login-history", async (Guid userId, ISender sender, int limit = 50, CancellationToken ct = default) =>
            TypedResults.Ok(await sender.Send(new GetUserLoginHistoryQuery(userId, limit), ct)))
            .RequirePermission("user.read")
            .WithSummary("Kullanıcının giriş geçmişini getir")
            .WithDescription("Aktif kiracıya üye belirtilen kullanıcının başarılı ve başarısız giriş denemelerini listeler.");
    }
}

public record AssignmentsRequest(IReadOnlyList<RoleAssignment> Assignments);
public record UserStatusRequest(string Status);
