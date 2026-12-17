using System;
using System.Threading;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Customers.Application.Commands;
using Customers.Application.Queries;
using Customers.Domain.Entities;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Customers.Endpoints.Endpoints;

public class CustomerModule : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/customers");

        group
            .MapGet(
                "/",
                async (
                    ISender sender,
                    CancellationToken cancellationToken,
                    int page = 1,
                    int pageSize = 20,
                    string? q = null,
                    CustomerType? type = null,
                    CustomerStatus? status = null
                ) => Results.Ok(await sender.Send(new ListCustomersQuery(page, pageSize, q, type, status), cancellationToken))
            )
            .RequirePermission("customer.read");

        // For invoice and despatch forms: active customers with addresses, aliases and branches, at most 20.
        group
            .MapGet(
                "/lookup",
                async (
                    ISender sender,
                    CancellationToken cancellationToken,
                    string? q = null,
                    Guid? id = null,
                    CustomerType? type = null
                ) => Results.Ok(await sender.Send(new LookupCustomersQuery(q, id, type), cancellationToken))
            )
            .RequirePermission("customer.read");

        group
            .MapGet(
                "/check-code",
                async (string code, Guid? excludeCustomerId, ISender sender, CancellationToken cancellationToken) =>
                    Results.Ok(await sender.Send(new CheckCustomerCodeQuery(code, excludeCustomerId), cancellationToken))
            )
            .RequirePermission("customer.read");

        group
            .MapGet(
                "/next-code",
                async (ISender sender, CancellationToken cancellationToken, string prefix = "CRI") =>
                    Results.Ok(new { Code = await sender.Send(new GetNextCustomerCodeQuery(prefix), cancellationToken) })
            )
            .RequirePermission("customer.read");

        group
            .MapGet(
                "/{id:guid}",
                async (Guid id, ISender sender, CancellationToken cancellationToken) =>
                    Results.Ok(await sender.Send(new GetCustomerByIdQuery(id), cancellationToken))
            )
            .RequirePermission("customer.read");

        group
            .MapPost(
                "/",
                async (CreateCustomerCommand command, ISender sender, CancellationToken cancellationToken) =>
                {
                    var customer = await sender.Send(command, cancellationToken);
                    return Results.Created($"/api/customers/{customer.Id}", customer);
                }
            )
            .RequirePermission("customer.create");

        group
            .MapPut(
                "/{id:guid}",
                async (Guid id, UpdateCustomerCommand command, ISender sender, CancellationToken cancellationToken) =>
                    Results.Ok(await sender.Send(command with { Id = id }, cancellationToken))
            )
            .RequirePermission("customer.update");

        group
            .MapPatch(
                "/{id:guid}/status",
                async (Guid id, ChangeStatusRequest request, ISender sender, CancellationToken cancellationToken) =>
                {
                    await sender.Send(new ChangeCustomerStatusCommand(id, request.Status), cancellationToken);
                    return Results.NoContent();
                }
            )
            .RequirePermission("customer.update");
    }
}

public record ChangeStatusRequest(CustomerStatus Status);
