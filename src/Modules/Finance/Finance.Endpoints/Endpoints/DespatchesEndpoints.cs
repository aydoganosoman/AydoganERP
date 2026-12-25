using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Finance.Application.Features.Classification.Common;
using Finance.Application.Features.Despatches.Commands.CreateDespatch;
using Finance.Application.Features.Despatches.Commands.DeleteDespatch;
using Finance.Application.Features.Despatches.Commands.InvoiceDespatches;
using Finance.Application.Features.Despatches.Commands.IssueDespatch;
using Finance.Application.Features.Despatches.Commands.UpdateDespatch;
using Finance.Application.Features.Despatches.Queries.GetDespatchById;
using Finance.Application.Features.Despatches.Queries.ListDespatches;
using Finance.Domain.Entities;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Finance.Domain.Enums;

namespace Finance.Endpoints.Endpoints;

public class DespatchesEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        // Despatch advices (e-irsaliye): drafts are edited, issued ones are sent by the e-document module.
        var despatches = app.MapGroup("/api/finance/despatches")
            .RequireFeature(FeatureKeys.Finance)
            .WithTags("Finance - Despatches");

        // tagIds is comma-separated; a despatch with any of them matches.
        despatches.MapGet("/", async (ISender sender, CancellationToken ct, int page = 1, int pageSize = 20,
                DespatchStatus? status = null, string? search = null, DateOnly? from = null, DateOnly? to = null,
                bool? invoiced = null, Guid? categoryId = null, Guid? folderId = null, string? tagIds = null) =>
            TypedResults.Ok(await sender.Send(new ListDespatchesQuery(page, pageSize, status, search, from, to, invoiced, categoryId,
                folderId, Classifications.ParseIds(tagIds, "tagIds")), ct)))
            .RequirePermission("finance.read");

        // Bills the selected issued despatches of one receiver on a new sales invoice draft.
        despatches.MapPost("/invoice", async (InvoiceDespatchesCommand command, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command, ct);
            return TypedResults.Created($"/api/finance/invoices/{result.InvoiceId}", result);
        }).RequirePermission("finance.create");

        despatches.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetDespatchByIdQuery(id), ct)))
            .RequirePermission("finance.read");

        despatches.MapPost("/", async (CreateDespatchCommand command, ISender sender, CancellationToken ct) =>
        {
            var despatch = await sender.Send(command, ct);
            return TypedResults.Created($"/api/finance/despatches/{despatch.Id}", despatch);
        }).RequirePermission("finance.create");

        despatches.MapPut("/{id:guid}", async (Guid id, UpdateDespatchCommand command, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequirePermission("finance.update");

        despatches.MapPost("/{id:guid}/issue", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new IssueDespatchCommand(id), ct)))
            .RequirePermission("finance.update");

        despatches.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new DeleteDespatchCommand(id), ct);
            return TypedResults.NoContent();
        }).RequirePermission("finance.update");
    }
}
