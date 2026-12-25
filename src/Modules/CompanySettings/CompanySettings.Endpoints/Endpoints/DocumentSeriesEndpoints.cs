using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using CompanySettings.Application.Features.DocumentSeries.Commands.CreateDocumentSeries;
using CompanySettings.Application.Features.DocumentSeries.Commands.DeleteDocumentSeries;
using CompanySettings.Application.Features.DocumentSeries.Commands.SetNextDocumentNumber;
using CompanySettings.Application.Features.DocumentSeries.Commands.UpdateDocumentSeries;
using CompanySettings.Application.Features.DocumentSeries.Queries.ListDocumentSeries;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace CompanySettings.Endpoints.Endpoints;

public class DocumentSeriesEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var series = app.MapGroup("/api/company-settings/document-series").WithTags("CompanySettings - Document Series");

        series.MapGet("/", async (ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListDocumentSeriesQuery(), ct)))
            .RequirePermission("company.read");

        series.MapPost("/", async (CreateDocumentSeriesCommand command, ISender sender, CancellationToken ct) =>
        {
            var created = await sender.Send(command, ct);
            return TypedResults.Created($"/api/company-settings/document-series/{created.Id}", created);
        }).RequirePermission("company.update");

        series.MapPut("/{id:guid}", async (Guid id, UpdateDocumentSeriesCommand command, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequirePermission("company.update");

        series.MapPut("/{id:guid}/next-number", async (Guid id, SetNextDocumentNumberCommand command, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequirePermission("company.update");

        series.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new DeleteDocumentSeriesCommand(id), ct);
            return TypedResults.NoContent();
        }).RequirePermission("company.update");
    }
}
