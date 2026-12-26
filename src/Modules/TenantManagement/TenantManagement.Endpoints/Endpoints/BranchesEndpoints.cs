using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using TenantManagement.Application.Features.Branches.Commands.ChangeBranchStatus;
using TenantManagement.Application.Features.Branches.Commands.CreateBranch;
using TenantManagement.Application.Features.Branches.Commands.SetDefaultBranch;
using TenantManagement.Application.Features.Branches.Commands.UpdateBranch;
using TenantManagement.Application.Features.Branches.Queries.GetBranchById;
using TenantManagement.Application.Features.Branches.Queries.ListBranches;
using TenantManagement.Domain.Enums;

namespace TenantManagement.Endpoints.Endpoints;

public sealed class BranchesEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var branches = app.MapGroup("/api/branches")
            .RequireFeature(FeatureKeys.MultiBranch)
            .WithTags("TenantManagement - Branches");

        branches.MapGet("/", async (BranchStatus? status, BranchType? type, string? q, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListBranchesQuery(status, type, q), ct)))
            .RequirePermission("branch.read")
            .WithSummary("Şubeleri listele")
            .WithDescription("Aktif şirkete ait şube/işyeri tanımlarını listeler. Şube kısıtlı kullanıcılar yalnızca kendi şubesini görür; durum, tür ve arama metni (`q`) ile filtrelenebilir.");

        branches.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetBranchByIdQuery(id), ct)))
            .RequirePermission("branch.read")
            .WithSummary("Şube detayını getir")
            .WithDescription("Kimliği (`id`) verilen şubenin temel, adres, iletişim ve durum bilgilerini döndürür.");

        branches.MapPost("/", async (CreateBranchCommand command, ISender sender, CancellationToken ct) =>
        {
            var branch = await sender.Send(command, ct);
            return TypedResults.Created($"/api/branches/{branch.Id}", branch);
        }).RequirePermission("branch.create")
            .WithSummary("Yeni şube oluştur")
            .WithDescription("Aktif şirket altında kod, ad, tür, adres ve iletişim bilgileriyle yeni bir şube/işyeri kaydı ekler.");

        branches.MapPut("/{id:guid}", async (Guid id, UpdateBranchCommand command, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequirePermission("branch.update")
            .WithSummary("Şube bilgilerini güncelle")
            .WithDescription("Belirtilen şubenin ad, tür, adres, iletişim ve sorumlu bilgilerini günceller.");

        branches.MapPost("/{id:guid}/set-default", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new SetDefaultBranchCommand(id), ct)))
            .RequirePermission("branch.update")
            .WithSummary("Varsayılan şubeyi ayarla")
            .WithDescription("Belirtilen aktif şubeyi şirket için varsayılan şube olarak işaretler.");

        branches.MapPatch("/{id:guid}/status", async (
            Guid id, ChangeBranchStatusRequest request, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ChangeBranchStatusCommand(id, request.Status), ct)))
            .RequirePermission("branch.update")
            .WithSummary("Şube durumunu değiştir")
            .WithDescription("Şubeyi aktif veya pasif duruma getirir. Varsayılan şube pasife alınamaz.");
    }
}

public sealed record ChangeBranchStatusRequest(BranchStatus Status);
