using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Infrastructure.Idempotency;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Finance.Application.Features.Accounts.Commands.CreateAccount;
using Finance.Application.Features.Accounts.Commands.SetAccountActive;
using Finance.Application.Features.Accounts.Commands.UpdateAccount;
using Finance.Application.Features.Accounts.Queries.GetAccountById;
using Finance.Application.Features.Accounts.Queries.ListAccounts;
using Finance.Application.Features.Transactions.Queries.ExportAccountStatement;
using Finance.Application.Features.Transactions.Queries.GetAccountStatement;
using Finance.Domain.Entities;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Finance.Domain.Enums;

namespace Finance.Endpoints.Endpoints;

public sealed class FinancialAccountsEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/finance/accounts")
            .RequireFeature(FeatureKeys.Finance)
            .WithTags("Finance - Financial Accounts");

        group.MapGet("/", async (FinancialAccountType? accountType, string? currency, bool? isActive, string? q,
                ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListAccountsQuery(accountType, currency, isActive, q), ct)))
            .RequirePermission("finance.accounts.read");

        group.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetAccountByIdQuery(id), ct)))
            .RequirePermission("finance.accounts.read");

        group.MapPost("/", async (CreateAccountCommand command, ISender sender, CancellationToken ct) =>
        {
            var account = await sender.Send(command, ct);
            return TypedResults.Created($"/api/finance/accounts/{account.Id}", account);
        })
            .RequirePermission("finance.accounts.manage")
            .RequireIdempotencyKey();

        group.MapPut("/{id:guid}", async (Guid id, UpdateAccountCommand command, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequirePermission("finance.accounts.manage");

        group.MapPatch("/{id:guid}/active", async (Guid id, SetAccountActiveRequest body, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new SetAccountActiveCommand(id, body.IsActive), ct);
            return TypedResults.NoContent();
        })
            .RequirePermission("finance.accounts.manage");

        group.MapGet("/{id:guid}/statement", async (Guid id, ISender sender, CancellationToken ct,
                DateOnly? from = null, DateOnly? to = null) =>
            TypedResults.Ok(await sender.Send(new GetAccountStatementQuery(id, from, to), ct)))
            .RequirePermission("finance.transactions.read");

        group.MapGet("/{id:guid}/statement/export", async (Guid id, ISender sender, CancellationToken ct,
                DateOnly? from = null, DateOnly? to = null) =>
        {
            var file = await sender.Send(new ExportAccountStatementQuery(id, from, to), ct);
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequirePermission("finance.transactions.read")
            .Produces<byte[]>(StatusCodes.Status200OK, contentType: "text/csv");
    }
}

public sealed record SetAccountActiveRequest(bool IsActive);
