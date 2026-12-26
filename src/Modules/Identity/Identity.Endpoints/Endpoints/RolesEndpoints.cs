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
            .WithTags("Identity - Roles")
            .WithSummary("Sistem izin kataloğunu listele")
            .WithDescription("Rol oluşturma ve düzenleme ekranlarında atanabilir tüm sistem yetki anahtarlarını döndürür.");

        var roles = app.MapGroup("/api/roles").WithTags("Identity - Roles");
        roles.MapGet("/", async (ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListRolesQuery(), ct)))
            .RequirePermission("role.read")
            .WithSummary("Rolleri listele")
            .WithDescription("Aktif kiracıya tanımlı sistem ve özel rolleri izin listeleriyle birlikte döndürür.");

        roles.MapPost("/", async (CreateRoleCommand command, ISender sender, CancellationToken ct) =>
        {
            var role = await sender.Send(command, ct);
            return TypedResults.Created($"/api/roles/{role.Id}", role);
        }).RequirePermission("role.manage")
            .WithSummary("Yeni rol oluştur")
            .WithDescription("Aktif kiracı içinde belirtilen ad ve izin kümesiyle yeni bir özel rol tanımlar.");

        roles.MapPut("/{id:guid}", async (Guid id, RoleRequest request, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new UpdateRolePermissionsCommand(id, request.Name, request.Permissions), ct)))
            .RequirePermission("role.manage")
            .WithSummary("Rol adını ve izinlerini güncelle")
            .WithDescription("Belirtilen özel rolün adını ve sahip olduğu izin listesini günceller.");

        roles.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new DeleteRoleCommand(id), ct);
            return TypedResults.NoContent();
        }).RequirePermission("role.manage")
            .WithSummary("Rolü sil")
            .WithDescription("Belirtilen özel rol tanımını kaldırır. Kullanımda olan veya sistem rolü silinemeyebilir.");
    }
}

public record RoleRequest(string Name, IReadOnlyList<string> Permissions);
