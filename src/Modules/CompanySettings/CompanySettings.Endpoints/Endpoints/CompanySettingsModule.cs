using System;
using System.Threading;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using CompanySettings.Application;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace CompanySettings.Endpoints.Endpoints;

/// <summary>Every route here acts on the company in the caller's token.</summary>
public class CompanySettingsModule : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var accounts = app.MapGroup("/api/company-settings/bank-accounts");
        accounts.MapGet("/", async (ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new ListBankAccountsQuery(), ct)))
            .RequirePermission("company.read");
        accounts.MapPost("/", async (CreateBankAccountCommand command, ISender sender, CancellationToken ct) =>
        {
            var account = await sender.Send(command, ct);
            return Results.Created($"/api/company-settings/bank-accounts/{account.Id}", account);
        }).RequirePermission("company.update");
        accounts.MapPut("/{id:guid}", async (Guid id, UpdateBankAccountCommand command, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequirePermission("company.update");
        accounts.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new DeleteBankAccountCommand(id), ct);
            return Results.NoContent();
        }).RequirePermission("company.update");

        var series = app.MapGroup("/api/company-settings/document-series");
        series.MapGet("/", async (ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new ListDocumentSeriesQuery(), ct)))
            .RequirePermission("company.read");
        series.MapPost("/", async (CreateDocumentSeriesCommand command, ISender sender, CancellationToken ct) =>
        {
            var created = await sender.Send(command, ct);
            return Results.Created($"/api/company-settings/document-series/{created.Id}", created);
        }).RequirePermission("company.update");
        series.MapPut("/{id:guid}", async (Guid id, UpdateDocumentSeriesCommand command, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequirePermission("company.update");
        series.MapPut("/{id:guid}/next-number", async (Guid id, SetNextDocumentNumberCommand command, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequirePermission("company.update");
        series.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new DeleteDocumentSeriesCommand(id), ct);
            return Results.NoContent();
        }).RequirePermission("company.update");
    }
}
