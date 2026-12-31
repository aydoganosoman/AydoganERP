using Approvals.Application.Features.Policies.Commands.CreateApprovalPolicy;
using Approvals.Application.Features.Policies.Commands.DeleteApprovalPolicy;
using Approvals.Application.Features.Policies.Commands.UpdateApprovalPolicy;
using Approvals.Application.Features.Policies.Queries.ListApprovalPolicies;
using Approvals.Application.Features.Requests.Commands.ApproveRequest;
using Approvals.Application.Features.Requests.Commands.CancelApprovalRequest;
using Approvals.Application.Features.Requests.Commands.RejectRequest;
using Approvals.Application.Features.Requests.Queries.GetApprovalRequestById;
using Approvals.Application.Features.Requests.Queries.ListApprovalRequests;
using Approvals.Contracts.Enums;
using Approvals.Domain.Enums;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Idempotency;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Approvals.Endpoints.Endpoints;

public sealed class ApprovalsEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/approvals");
        var policies = group.MapGroup("/policies").WithTags("Approvals - Policies");
        var requests = group.MapGroup("/requests").WithTags("Approvals - Requests");

        policies.MapGet("/", async (
                ApprovalDocumentType? documentType,
                bool? isActive,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListApprovalPoliciesQuery(documentType, isActive), ct)))
            .RequirePermission("approvals.policies.read")
            .WithSummary("Onay politikalarını listele")
            .WithDescription("Aktif şirketin onay politikalarını öncelik sırasına göre listeler. `documentType` ve `isActive` ile filtrelenebilir.");

        policies.MapPost("/", async (
                CreateApprovalPolicyCommand command,
                ISender sender,
                CancellationToken ct) =>
            {
                var policy = await sender.Send(command, ct);
                return TypedResults.Created($"/api/approvals/policies/{policy.Id}", policy);
            })
            .RequirePermission("approvals.policies.manage")
            .RequireIdempotencyKey()
            .WithSummary("Yeni onay politikası oluştur")
            .WithDescription("Belge türü, tutar aralığı, para birimi ve şube kriterleriyle çok adımlı yeni bir onay politikası oluşturur. `Idempotency-Key` zorunludur.");

        policies.MapPut("/{id:guid}", async (
                Guid id,
                UpdateApprovalPolicyCommand command,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequirePermission("approvals.policies.manage")
            .WithSummary("Onay politikasını güncelle")
            .WithDescription("Mevcut bir onay politikasının kriterlerini ve adımlarını günceller.");

        policies.MapDelete("/{id:guid}", async (
                Guid id,
                ISender sender,
                CancellationToken ct) =>
            {
                await sender.Send(new DeleteApprovalPolicyCommand(id), ct);
                return TypedResults.NoContent();
            })
            .RequirePermission("approvals.policies.manage")
            .WithSummary("Onay politikasını sil")
            .WithDescription("Belirtilen onay politikasını ve bağlı adımlarını siler.");

        requests.MapGet("/", async (
                ApprovalRequestStatus? status,
                ApprovalDocumentType? documentType,
                Guid? documentId,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListApprovalRequestsQuery(status, documentType, documentId), ct)))
            .RequirePermission("approvals.read")
            .WithSummary("Onay taleplerini listele")
            .WithDescription("Merkezi onay gelen kutusundaki talepleri `status`, `documentType` ve `documentId` filtreleriyle listeler.");

        requests.MapGet("/{id:guid}", async (
                Guid id,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetApprovalRequestByIdQuery(id), ct)))
            .RequirePermission("approvals.read")
            .WithSummary("Onay talebi detayını getir")
            .WithDescription("Belirtilen onay talebinin detayını ve karar geçmişini (audit log) döndürür.");

        requests.MapPost("/{id:guid}/approve", async (
                Guid id,
                [FromBody] ApproveRequestBody? body,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ApproveRequestCommand(id, body?.Comment), ct)))
            .RequirePermission("approvals.decide")
            .RequireIdempotencyKey()
            .WithSummary("Onay talebinin mevcut adımını onayla")
            .WithDescription("Bekleyen onay talebinin geçerli adımını onaylar. Son adım onaylandığında talep tamamlanır ve outbox üzerinden olay yayınlanır. `Idempotency-Key` zorunludur.");

        requests.MapPost("/{id:guid}/reject", async (
                Guid id,
                [FromBody] RejectRequestBody body,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new RejectRequestCommand(id, body.Reason), ct)))
            .RequirePermission("approvals.decide")
            .RequireIdempotencyKey()
            .WithSummary("Onay talebini reddet")
            .WithDescription("Bekleyen onay talebini gerekçesiyle reddeder ve outbox üzerinden olay yayınlar. `Idempotency-Key` zorunludur.");

        requests.MapPost("/{id:guid}/cancel", async (
                Guid id,
                [FromBody] CancelApprovalRequestBody? body,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new CancelApprovalRequestCommand(id, body?.Reason), ct)))
            .RequirePermission("approvals.decide")
            .RequireIdempotencyKey()
            .WithSummary("Onay talebini iptal et")
            .WithDescription("Bekleyen onay talebini iptal durumuna alır. `Idempotency-Key` zorunludur.");
    }
}

public sealed record ApproveRequestBody(string? Comment = null);
public sealed record RejectRequestBody(string Reason);
public sealed record CancelApprovalRequestBody(string? Reason = null);
